using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace DungeonDACN.Networking
{
    /// <summary>
    /// Low-level P2P UDP transport supporting unreliable state packets,
    /// reliable sequenced packets with ACK/retransmission, and LAN room discovery.
    /// </summary>
    public sealed class P2PTransport : IDisposable
    {
        public const int DefaultGamePort = 7777;
        public const int DiscoveryPort = 7778;
        const float ResendInterval = 0.15f;
        const int MaxRetries = 25;

        struct PendingReliable
        {
            public IPEndPoint Target;
            public ushort Seq;
            public byte[] Data;
            public float NextSendTime;
            public int Retries;
        }

        UdpClient _udp;
        Thread _recvThread;
        volatile bool _running;

        readonly ConcurrentQueue<ReceivedPacket> _incoming = new();
        readonly List<PendingReliable> _pending = new();
        readonly Dictionary<string, HashSet<ushort>> _receivedSeqs = new();
        readonly Dictionary<string, Queue<ushort>> _receivedSeqOrder = new();

        ushort _nextSeq = 1;

        public int LocalPort { get; private set; }
        public bool IsActive => _running && _udp != null;

        public bool StartHost(int port)
        {
            Stop();
            try
            {
                _udp = new UdpClient(port);
                ConfigureSocket(_udp);
                LocalPort = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                StartReceiveLoop();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[P2PTransport] Failed to bind host port {port}: {ex.Message}");
                Stop();
                return false;
            }
        }

        public bool StartClient()
        {
            Stop();
            try
            {
                _udp = new UdpClient(0);
                ConfigureSocket(_udp);
                LocalPort = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                StartReceiveLoop();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[P2PTransport] Failed to start client socket: {ex.Message}");
                Stop();
                return false;
            }
        }

        static void ConfigureSocket(UdpClient udp)
        {
            udp.Client.ReceiveBufferSize = 65536;
            udp.Client.SendBufferSize = 65536;
            // On Windows, prevent SocketException (10054 WSAECONNRESET) when a remote peer closes its UDP socket.
            if (Application.platform == RuntimePlatform.WindowsEditor ||
                Application.platform == RuntimePlatform.WindowsPlayer)
            {
                const int SIO_UDP_CONNRESET = -1744830452;
                try { udp.Client.IOControl((IOControlCode)SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null); }
                catch { /* Ignore on platforms that disallow IOControl */ }
            }
        }

        void StartReceiveLoop()
        {
            _running = true;
            _recvThread = new Thread(ReceiveLoop)
            {
                IsBackground = true,
                Name = "P2PTransportRecv"
            };
            _recvThread.Start();
        }

        void ReceiveLoop()
        {
            var anyEndPoint = new IPEndPoint(IPAddress.Any, 0);
            while (_running && _udp != null)
            {
                try
                {
                    byte[] data = _udp.Receive(ref anyEndPoint);
                    if (P2PCodec.TryDecode(data, data.Length, out var type, out bool reliable, out ushort seq, out var payload))
                    {
                        _incoming.Enqueue(new ReceivedPacket
                        {
                            Sender = new IPEndPoint(anyEndPoint.Address, anyEndPoint.Port),
                            Type = type,
                            IsReliable = reliable,
                            Sequence = seq,
                            Payload = payload
                        });
                    }
                }
                catch (SocketException)
                {
                    if (!_running) break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (_running)
                        Debug.LogWarning($"[P2PTransport] Receive error: {ex.Message}");
                }
            }
        }

        public void SendUnreliable(IPEndPoint target, P2PPacketType type, Action<BinaryWriter> writeBody = null)
        {
            if (!IsActive || target == null) return;
            byte[] packet = P2PCodec.Encode(type, false, 0, writeBody);
            SendRaw(target, packet);
        }

        public void SendReliable(IPEndPoint target, P2PPacketType type, Action<BinaryWriter> writeBody = null)
        {
            if (!IsActive || target == null) return;
            ushort seq = _nextSeq++;
            if (_nextSeq == 0) _nextSeq = 1;

            byte[] packet = P2PCodec.Encode(type, true, seq, writeBody);
            SendRaw(target, packet);

            _pending.Add(new PendingReliable
            {
                Target = target,
                Seq = seq,
                Data = packet,
                NextSendTime = Time.realtimeSinceStartup + ResendInterval,
                Retries = 0
            });
        }

        void SendRaw(IPEndPoint target, byte[] data)
        {
            try
            {
                _udp?.Send(data, data.Length, target);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[P2PTransport] Send error to {target}: {ex.Message}");
            }
        }

        public void Pump(float realtimeNow, Action<ReceivedPacket> onPacket)
        {
            while (_incoming.TryDequeue(out var pkt))
            {
                if (pkt.Type == P2PPacketType.Ack)
                {
                    HandleAck(pkt);
                    continue;
                }

                if (pkt.IsReliable)
                {
                    SendAck(pkt.Sender, pkt.Sequence);
                    if (IsDuplicateReliable(pkt.Sender, pkt.Sequence))
                        continue;
                }

                onPacket?.Invoke(pkt);
            }

            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var item = _pending[i];
                if (realtimeNow < item.NextSendTime) continue;

                if (item.Retries >= MaxRetries)
                {
                    _pending.RemoveAt(i);
                    continue;
                }

                SendRaw(item.Target, item.Data);
                item.Retries++;
                item.NextSendTime = realtimeNow + ResendInterval;
                _pending[i] = item;
            }
        }

        void SendAck(IPEndPoint target, ushort seq)
        {
            SendUnreliable(target, P2PPacketType.Ack, bw => bw.Write(seq));
        }

        void HandleAck(ReceivedPacket pkt)
        {
            if (pkt.Payload.Length < 2) return;
            ushort ackSeq = BitConverter.ToUInt16(pkt.Payload, 0);
            string senderKey = pkt.Sender.ToString();

            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i].Seq == ackSeq && _pending[i].Target.ToString() == senderKey)
                {
                    _pending.RemoveAt(i);
                }
            }
        }

        bool IsDuplicateReliable(IPEndPoint sender, ushort seq)
        {
            string key = sender.ToString();
            if (!_receivedSeqs.TryGetValue(key, out var set))
            {
                set = new HashSet<ushort>();
                _receivedSeqs[key] = set;
                _receivedSeqOrder[key] = new Queue<ushort>();
            }

            if (!set.Add(seq))
                return true;

            var q = _receivedSeqOrder[key];
            q.Enqueue(seq);
            while (q.Count > 256)
            {
                ushort old = q.Dequeue();
                set.Remove(old);
            }
            return false;
        }

        public void ClearPendingFor(IPEndPoint target)
        {
            string key = target.ToString();
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i].Target.ToString() == key)
                    _pending.RemoveAt(i);
            }
            _receivedSeqs.Remove(key);
            _receivedSeqOrder.Remove(key);
        }

        public void Stop()
        {
            _running = false;
            try { _udp?.Close(); } catch { }
            try { _udp?.Dispose(); } catch { }
            _udp = null;

            if (_recvThread != null && _recvThread.IsAlive)
            {
                _recvThread.Join(150);
            }
            _recvThread = null;

            while (_incoming.TryDequeue(out _)) { }
            _pending.Clear();
            _receivedSeqs.Clear();
            _receivedSeqOrder.Clear();
            LocalPort = 0;
        }

        public void Dispose() => Stop();
    }

    /// <summary>
    /// Broadcasts host room info on LAN and discovers active LAN rooms via UDP broadcast.
    /// </summary>
    public sealed class P2PLanDiscovery : IDisposable
    {
        const uint DiscoveryMagic = 0x444E474C; // "DNGL"

        UdpClient _broadcaster;
        UdpClient _listener;
        Thread _listenThread;
        volatile bool _listening;

        readonly ConcurrentQueue<P2PLanRoomInfo> _discovered = new();

        public void BroadcastRoom(string roomName, int gamePort, int playerCount, int maxPlayers, string sceneName)
        {
            try
            {
                _broadcaster ??= new UdpClient { EnableBroadcast = true };
                using var ms = new MemoryStream(128);
                using var bw = new BinaryWriter(ms, Encoding.UTF8);
                bw.Write(DiscoveryMagic);
                bw.Write(roomName ?? "Dungeon Room");
                bw.Write(gamePort);
                bw.Write(playerCount);
                bw.Write(maxPlayers);
                bw.Write(sceneName ?? string.Empty);
                byte[] data = ms.ToArray();

                var ep = new IPEndPoint(IPAddress.Broadcast, P2PTransport.DiscoveryPort);
                _broadcaster.Send(data, data.Length, ep);
            }
            catch
            {
                // Ignore broadcast errors on restricted networks
            }
        }

        public bool StartListening()
        {
            StopListening();
            try
            {
                _listener = new UdpClient();
                _listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _listener.Client.Bind(new IPEndPoint(IPAddress.Any, P2PTransport.DiscoveryPort));
                _listener.EnableBroadcast = true;
                _listening = true;
                _listenThread = new Thread(ListenLoop) { IsBackground = true, Name = "P2PLanDiscovery" };
                _listenThread.Start();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[P2PLanDiscovery] Cannot listen on port {P2PTransport.DiscoveryPort}: {ex.Message}");
                StopListening();
                return false;
            }
        }

        void ListenLoop()
        {
            var ep = new IPEndPoint(IPAddress.Any, 0);
            while (_listening && _listener != null)
            {
                try
                {
                    byte[] data = _listener.Receive(ref ep);
                    using var ms = new MemoryStream(data);
                    using var br = new BinaryReader(ms, Encoding.UTF8);
                    if (data.Length < 12 || br.ReadUInt32() != DiscoveryMagic) continue;

                    string roomName = br.ReadString();
                    int port = br.ReadInt32();
                    int count = br.ReadInt32();
                    int max = br.ReadInt32();
                    string scene = br.ReadString();

                    _discovered.Enqueue(new P2PLanRoomInfo
                    {
                        RoomName = roomName,
                        HostIp = ep.Address.ToString(),
                        Port = port,
                        PlayerCount = count,
                        MaxPlayers = max,
                        SceneName = scene,
                        LastSeenTime = Time.realtimeSinceStartup
                    });
                }
                catch (SocketException)
                {
                    if (!_listening) break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    // Ignore malformed discovery packets
                }
            }
        }

        public void DrainDiscovered(Dictionary<string, P2PLanRoomInfo> rooms, float expireSeconds = 4f)
        {
            float now = Time.realtimeSinceStartup;
            while (_discovered.TryDequeue(out var info))
            {
                info.LastSeenTime = now;
                rooms[$"{info.HostIp}:{info.Port}"] = info;
            }

            var expired = new List<string>();
            foreach (var kv in rooms)
            {
                if (now - kv.Value.LastSeenTime > expireSeconds)
                    expired.Add(kv.Key);
            }
            foreach (var k in expired) rooms.Remove(k);
        }

        public void StopListening()
        {
            _listening = false;
            try { _listener?.Close(); } catch { }
            try { _listener?.Dispose(); } catch { }
            _listener = null;
            if (_listenThread != null && _listenThread.IsAlive)
                _listenThread.Join(100);
            _listenThread = null;
            while (_discovered.TryDequeue(out _)) { }
        }

        public void StopBroadcast()
        {
            try { _broadcaster?.Close(); } catch { }
            try { _broadcaster?.Dispose(); } catch { }
            _broadcaster = null;
        }

        public void Dispose()
        {
            StopListening();
            StopBroadcast();
        }
    }
}
