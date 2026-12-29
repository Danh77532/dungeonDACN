using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDACN.Networking
{
    public sealed class P2PPeerInfo
    {
        public byte PeerId;
        public string Name;
        public IPEndPoint EndPoint;
        public float LastHeardTime;
        public RemotePlayerAvatar Avatar;
    }

    /// <summary>
    /// Central P2P session manager (Host-authoritative Listen-Server over UDP).
    /// Automatically bootstraps on game start and persists across scene loads.
    /// </summary>
    public class P2PNetworkManager : MonoBehaviour
    {
        public static P2PNetworkManager Instance { get; private set; }

        [Header("P2P Settings")]
        [SerializeField] int maxPlayers = 4;
        [SerializeField] float heartbeatInterval = 1.0f;
        [SerializeField] float peerTimeoutSeconds = 6.0f;
        [SerializeField] float connectTimeoutSeconds = 6.0f;

        readonly P2PTransport _transport = new();
        readonly P2PLanDiscovery _discovery = new();
        readonly Dictionary<byte, P2PPeerInfo> _peers = new();
        readonly Dictionary<string, P2PLanRoomInfo> _lanRooms = new();

        public P2PRole Role { get; private set; } = P2PRole.Offline;
        public bool IsOnline => Role == P2PRole.Host || (Role == P2PRole.Client && IsConnected);
        public bool IsHost => Role == P2PRole.Host;
        public bool IsClient => Role == P2PRole.Client;
        public bool IsConnected { get; private set; }
        public bool IsConnecting { get; private set; }
        public byte LocalPeerId { get; private set; }
        public string LocalPlayerName { get; set; } = "Player";
        public string RoomName { get; private set; } = "Dungeon Co-op";
        public int HostPort { get; private set; } = P2PTransport.DefaultGamePort;
        public int PingMs { get; private set; }
        public string StatusMessage { get; private set; } = "Offline";
        public int MaxPlayers => maxPlayers;
        public IReadOnlyDictionary<byte, P2PPeerInfo> Peers => _peers;
        public IReadOnlyDictionary<string, P2PLanRoomInfo> LanRooms => _lanRooms;

        IPEndPoint _hostEndPoint;
        byte _nextPeerId = 2;
        float _nextConnectRetry;
        float _connectStartTime;
        float _nextHeartbeatTime;
        float _nextDiscoveryBroadcast;
        bool _isDiscoveringLan;

        NetworkPlayerSync _localPlayerSync;
        P2PWorldSync _worldSync;

        public event Action SessionStateChanged;
        public event Action<P2PPeerInfo> PeerJoined;
        public event Action<byte> PeerLeft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("P2PNetworkManager");
            go.AddComponent<P2PNetworkManager>();
            go.AddComponent<P2PLobbyUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Disconnect();
                _discovery.Dispose();
                _transport.Dispose();
                Instance = null;
            }
        }

        // Chi chu phong chot tang va cho ca nhom qua cong.
        const int CampaignPacketBytes = sizeof(int) * 2 + 2 * sizeof(byte) + sizeof(ushort) + 3 * sizeof(bool);
        readonly HashSet<byte> readyPeers = new();
        int hallId, lastState = -1, stateSerial;
        float nextState;
        internal bool LocalReady => readyPeers.Contains(LocalPeerId);
        internal bool Finished { get; private set; }

        internal void SetReady(bool ready)
        {
            if (!IsOnline || !RestHall.Active) return;
            if (ready) readyPeers.Add(LocalPeerId);
            else readyPeers.Remove(LocalPeerId);
            if (IsClient)
                SendToHost(P2PPacketType.HallReady, true, w => {
                    w.Write(hallId);
                    w.Write(ready);
                });
        }

        internal void HallChanged()
        {
            if (!IsHost) return;
            hallId++;
            readyPeers.Clear();
            nextState = 0;
        }

        void SendCampaign(float now)
        {
            var run = DungeonRun.Current;
            if (!IsHost || !run || run.Loading) return;
            if (RestHall.Active && LocalReady)
            {
                bool allReady = true;
                foreach (byte id in _peers.Keys)
                    if (!readyPeers.Contains(id)) allReady = false;
                if (allReady)
                {
                    run.hall.Close();
                    run.Advance();
                    return;
                }
            }
            if (now < nextState || _peers.Count == 0) return;
            nextState = now + .25f;
            int serial = ++stateSerial;
            BroadcastToClients(P2PPacketType.CampaignState, false, w => {
                w.Write(serial);
                w.Write((byte)DungeonRun.Floor);
                w.Write((ushort)run.Defeated);
                w.Write(run.arena.Phase);
                w.Write(run.exit && run.exit.gameObject.activeSelf);
                w.Write(hallId);
                w.Write(RestHall.Active);
                w.Write(Finished);
            });
        }

        void ReceiveCampaign(BinaryReader r)
        {
            int serial = r.ReadInt32();
            int floor = r.ReadByte();
            int kills = r.ReadUInt16();
            byte phase = r.ReadByte();
            bool cleared = r.ReadBoolean();
            int room = r.ReadInt32();
            bool inside = r.ReadBoolean();
            bool won = r.ReadBoolean();
            var run = DungeonRun.Current;
            if (!run || run.Loading || floor >= DungeonRun.Titles.Length || serial <= lastState) return;
            lastState = serial;
            if (hallId != room)
            {
                hallId = room;
                readyPeers.Clear();
            }
            if (floor != DungeonRun.Floor)
            {
                run.ChangeFloor(floor);
                return;
            }
            run.ApplyCampaign(kills, cleared, inside, phase);
            if (won && !Finished)
            {
                Finished = true;
                GameManager.Instance?.TriggerVictoryFromNetwork();
            }
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;

            if (_isDiscoveringLan)
                _discovery.DrainDiscovered(_lanRooms);

            if (Role == P2PRole.Offline) return;

            _transport.Pump(now, HandlePacket);
            if (IsHost) SendCampaign(now);

            if (Role == P2PRole.Client && IsConnecting)
            {
                if (now - _connectStartTime > connectTimeoutSeconds)
                {
                    StatusMessage = "Connection timed out.";
                    Disconnect();
                    return;
                }
                if (now >= _nextConnectRetry)
                {
                    SendConnectRequest();
                    _nextConnectRetry = now + 0.5f;
                }
            }

            if (IsConnected && now >= _nextHeartbeatTime)
            {
                SendHeartbeats(now);
                _nextHeartbeatTime = now + heartbeatInterval;
            }

            if (Role == P2PRole.Host && now >= _nextDiscoveryBroadcast)
            {
                _discovery.BroadcastRoom(
                    RoomName,
                    HostPort,
                    1 + _peers.Count,
                    maxPlayers,
                    SceneManager.GetActiveScene().name);
                _nextDiscoveryBroadcast = now + 1.5f;
            }

            CheckTimeouts(now);
        }

        #region Public Session API

        bool previousBackground;

        void BeginSession(P2PRole role)
        {
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            Role = role;
        }

        public bool HostRoom(string roomName, string playerName, int port = P2PTransport.DefaultGamePort)
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) return UnsupportedWeb();
            Disconnect();

            LocalPlayerName = string.IsNullOrWhiteSpace(playerName) ? "Host" : playerName.Trim();
            RoomName = string.IsNullOrWhiteSpace(roomName) ? $"{LocalPlayerName}'s Room" : roomName.Trim();
            HostPort = port;

            if (!_transport.StartHost(port))
            {
                StatusMessage = $"Failed to open UDP port {port}.";
                SessionStateChanged?.Invoke();
                return false;
            }

            BeginSession(P2PRole.Host);
            IsConnected = true;
            IsConnecting = false;
            LocalPeerId = 1;
            _nextPeerId = 2;
            _nextHeartbeatTime = Time.realtimeSinceStartup + heartbeatInterval;
            _nextDiscoveryBroadcast = 0f;
            StatusMessage = $"Hosting on {GetLocalIPAddress()}:{port}";

            AttachSceneNetworkComponents();
            SessionStateChanged?.Invoke();
            return true;
        }

        bool UnsupportedWeb()
        {
            StatusMessage = "Co-op UDP cần bản Windows.";
            SessionStateChanged?.Invoke();
            return false;
        }

        public bool JoinRoom(string ip, int port, string playerName)
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) return UnsupportedWeb();
            Disconnect();

            if (!IPAddress.TryParse(ip?.Trim(), out var addr))
            {
                try
                {
                    var addresses = Dns.GetHostAddresses(ip?.Trim() ?? "");
                    if (addresses.Length > 0) addr = addresses[0];
                }
                catch { }
            }

            if (addr == null)
            {
                StatusMessage = "Invalid IP address.";
                SessionStateChanged?.Invoke();
                return false;
            }

            if (!_transport.StartClient())
            {
                StatusMessage = "Failed to start UDP client.";
                SessionStateChanged?.Invoke();
                return false;
            }

            LocalPlayerName = string.IsNullOrWhiteSpace(playerName) ? "Client" : playerName.Trim();
            _hostEndPoint = new IPEndPoint(addr, port);
            HostPort = port;
            BeginSession(P2PRole.Client);
            IsConnected = false;
            IsConnecting = true;
            _connectStartTime = Time.realtimeSinceStartup;
            _nextConnectRetry = 0f;
            StatusMessage = $"Connecting to {ip}:{port}...";

            SessionStateChanged?.Invoke();
            return true;
        }

        public void Disconnect()
        {
            if (Role != P2PRole.Offline)
            {
                if (Role == P2PRole.Host)
                {
                    foreach (var kv in _peers)
                        _transport.SendUnreliable(kv.Value.EndPoint, P2PPacketType.Disconnect);
                }
                else if (Role == P2PRole.Client && _hostEndPoint != null)
                {
                    _transport.SendUnreliable(_hostEndPoint, P2PPacketType.Disconnect);
                }
            }

            _transport.Stop();
            _discovery.StopBroadcast();

            foreach (var kv in _peers)
            {
                if (kv.Value.Avatar != null)
                    Destroy(kv.Value.Avatar.gameObject);
            }
            _peers.Clear();
            readyPeers.Clear();
            Finished = false;
            lastState = -1;
            nextState = 0;

            if (_localPlayerSync != null)
            {
                Destroy(_localPlayerSync);
                _localPlayerSync = null;
            }
            if (_worldSync != null)
            {
                _worldSync.RestoreOfflineAI();
                Destroy(_worldSync);
                _worldSync = null;
            }

            if (Role != P2PRole.Offline) Application.runInBackground = previousBackground;
            Role = P2PRole.Offline;
            GameplayClock.Refresh();
            IsConnected = false;
            IsConnecting = false;
            LocalPeerId = 0;
            PingMs = 0;
            _hostEndPoint = null;
            if (StatusMessage.StartsWith("Hosting") || StatusMessage.StartsWith("Connected") || StatusMessage.StartsWith("Connecting"))
                StatusMessage = "Offline";

            SessionStateChanged?.Invoke();
        }

        public void StartLanDiscovery()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) { UnsupportedWeb(); return; }
            _lanRooms.Clear();
            _isDiscoveringLan = _discovery.StartListening();
        }

        public void StopLanDiscovery()
        {
            _isDiscoveringLan = false;
            _discovery.StopListening();
        }

        #endregion

        #region Sending Helpers

        public void SendToHost(P2PPacketType type, bool reliable, Action<BinaryWriter> writeBody)
        {
            if (Role != P2PRole.Client || !IsConnected || _hostEndPoint == null) return;
            if (reliable) _transport.SendReliable(_hostEndPoint, type, writeBody);
            else _transport.SendUnreliable(_hostEndPoint, type, writeBody);
        }

        public void SendToPeer(byte peerId, P2PPacketType type, bool reliable, Action<BinaryWriter> writeBody)
        {
            if (!_peers.TryGetValue(peerId, out var peer) || peer.EndPoint == null) return;
            if (reliable) _transport.SendReliable(peer.EndPoint, type, writeBody);
            else _transport.SendUnreliable(peer.EndPoint, type, writeBody);
        }

        public void BroadcastToClients(P2PPacketType type, bool reliable, Action<BinaryWriter> writeBody, byte exceptPeerId = 0)
        {
            if (Role != P2PRole.Host) return;
            foreach (var kv in _peers)
            {
                if (kv.Key == exceptPeerId || kv.Value.EndPoint == null) continue;
                if (reliable) _transport.SendReliable(kv.Value.EndPoint, type, writeBody);
                else _transport.SendUnreliable(kv.Value.EndPoint, type, writeBody);
            }
        }

        public void BroadcastGameStateEvent(GameStateEventType evt)
        {
            if (!IsOnline) return;
            if (Role == P2PRole.Host)
            {
                BroadcastToClients(P2PPacketType.GameStateEvent, true, bw => bw.Write((byte)evt));
            }
            else if (Role == P2PRole.Client)
            {
                SendToHost(P2PPacketType.GameStateEvent, true, bw => bw.Write((byte)evt));
            }
        }

        #endregion

        #region Packet Handling

        void SendConnectRequest()
        {
            _transport.SendUnreliable(_hostEndPoint, P2PPacketType.ConnectRequest, bw =>
            {
                bw.Write(LocalPlayerName);
            });
        }

        void SendHeartbeats(float now)
        {
            if (Role == P2PRole.Host)
            {
                foreach (var kv in _peers)
                    _transport.SendUnreliable(kv.Value.EndPoint, P2PPacketType.Ping, bw => bw.Write(now));
            }
            else if (Role == P2PRole.Client && _hostEndPoint != null)
            {
                _transport.SendUnreliable(_hostEndPoint, P2PPacketType.Ping, bw => bw.Write(now));
            }
        }

        void CheckTimeouts(float now)
        {
            if (Role == P2PRole.Host)
            {
                var timedOut = new List<byte>();
                foreach (var kv in _peers)
                {
                    if (now - kv.Value.LastHeardTime > peerTimeoutSeconds)
                        timedOut.Add(kv.Key);
                }
                foreach (byte id in timedOut)
                    RemovePeer(id, notifyOthers: true);
            }
            else if (Role == P2PRole.Client && IsConnected)
            {
                if (_peers.TryGetValue(1, out var hostPeer) && now - hostPeer.LastHeardTime > peerTimeoutSeconds)
                {
                    StatusMessage = "Host disconnected (timeout).";
                    Disconnect();
                }
            }
        }

        void HandlePacket(ReceivedPacket pkt)
        {
            float now = Time.realtimeSinceStartup;
            UpdateLastHeard(pkt.Sender, now);

            using var ms = new MemoryStream(pkt.Payload);
            using var br = new BinaryReader(ms);

            switch (pkt.Type)
            {
                case P2PPacketType.ConnectRequest:
                    if (Role == P2PRole.Host) HandleConnectRequest(pkt.Sender, br, now);
                    break;
                case P2PPacketType.ConnectAccepted:
                    if (Role == P2PRole.Client) HandleConnectAccepted(pkt.Sender, br, now);
                    break;
                case P2PPacketType.ConnectRejected:
                    if (Role == P2PRole.Client)
                    {
                        string reason = ms.Position < ms.Length ? br.ReadString() : "Room full";
                        StatusMessage = $"Rejected: {reason}";
                        Disconnect();
                    }
                    break;
                case P2PPacketType.Disconnect:
                    HandleDisconnectPacket(pkt.Sender);
                    break;
                case P2PPacketType.Ping:
                    float sentTime = br.ReadSingle();
                    _transport.SendUnreliable(pkt.Sender, P2PPacketType.Pong, bw => bw.Write(sentTime));
                    break;
                case P2PPacketType.Pong:
                    float echoTime = br.ReadSingle();
                    PingMs = Mathf.Clamp(Mathf.RoundToInt((now - echoTime) * 1000f), 1, 999);
                    break;
                case P2PPacketType.PeerJoined:
                    if (Role == P2PRole.Client) HandlePeerJoined(br, now);
                    break;
                case P2PPacketType.PeerLeft:
                    if (Role == P2PRole.Client)
                    {
                        byte leftId = br.ReadByte();
                        RemovePeer(leftId, notifyOthers: false);
                    }
                    break;
                case P2PPacketType.CampaignState:
                    if (IsClient && IsConnected && pkt.Sender.Equals(_hostEndPoint) && ms.Length == CampaignPacketBytes)
                        ReceiveCampaign(br);
                    break;
                case P2PPacketType.HallReady:
                    if (IsHost && RestHall.Active && ms.Length == sizeof(int) + sizeof(bool) && br.ReadInt32() == hallId)
                    {
                        bool ready = br.ReadBoolean();
                        foreach (var pair in _peers)
                            if (pkt.Sender.Equals(pair.Value.EndPoint))
                            {
                                if (ready) readyPeers.Add(pair.Key);
                                else readyPeers.Remove(pair.Key);
                                break;
                            }
                    }
                    break;
                case P2PPacketType.SceneSync:
                    if (IsClient && IsConnected && pkt.Sender.Equals(_hostEndPoint))
                    {
                        string sceneName = br.ReadString();
                        if (SceneManager.GetActiveScene().name != sceneName && Application.CanStreamedLevelBeLoaded(sceneName))
                        {
                            if (sceneName == MainMenuManager.Tower && DungeonRun.Current)
                                DungeonRun.Current.PrepareAscent();
                            MainMenuManager.Load(sceneName);
                        }
                    }
                    break;
                case P2PPacketType.PlayerState:
                    HandlePlayerState(pkt.Sender, br);
                    break;
                case P2PPacketType.PlayerAction:
                    HandlePlayerAction(pkt.Sender, br);
                    break;
                case P2PPacketType.PlayerDamage:
                    HandlePlayerDamage(br);
                    break;
                case P2PPacketType.PlayerRespawn:
                    HandlePlayerRespawn(br);
                    break;
                case P2PPacketType.EnemySnapshot:
                    if (Role == P2PRole.Client && _worldSync != null)
                        _worldSync.ApplyEnemySnapshot(br);
                    break;
                case P2PPacketType.EnemyHitRequest:
                    if (Role == P2PRole.Host && _worldSync != null)
                        _worldSync.HandleEnemyHitRequest(br);
                    break;
                case P2PPacketType.EnemyDamaged:
                    if (Role == P2PRole.Client && _worldSync != null)
                        _worldSync.ApplyEnemyDamaged(br);
                    break;
                case P2PPacketType.EnemyDied:
                    if (Role == P2PRole.Client && _worldSync != null)
                        _worldSync.ApplyEnemyDied(br);
                    break;
                case P2PPacketType.GameStateEvent:
                    HandleGameStateEvent(br);
                    break;
            }
        }

        void UpdateLastHeard(IPEndPoint sender, float now)
        {
            foreach (var kv in _peers)
            {
                if (kv.Value.EndPoint != null && kv.Value.EndPoint.Equals(sender))
                {
                    kv.Value.LastHeardTime = now;
                    break;
                }
            }
        }

        void HandleConnectRequest(IPEndPoint sender, BinaryReader br, float now)
        {
            string clientName = br.ReadString();

            // Check if already connected from same endpoint
            foreach (var kv in _peers)
            {
                if (kv.Value.EndPoint.Equals(sender))
                {
                    SendConnectAccepted(kv.Value);
                    return;
                }
            }

            if (1 + _peers.Count >= maxPlayers)
            {
                _transport.SendUnreliable(sender, P2PPacketType.ConnectRejected, bw => bw.Write("Room is full"));
                return;
            }

            byte newId = AllocatePeerId();
            var newPeer = new P2PPeerInfo
            {
                PeerId = newId,
                Name = string.IsNullOrWhiteSpace(clientName) ? $"Player {newId}" : clientName,
                EndPoint = sender,
                LastHeardTime = now
            };
            _peers[newId] = newPeer;

            SendConnectAccepted(newPeer);

            // Notify existing clients about the new peer
            BroadcastToClients(P2PPacketType.PeerJoined, true, bw =>
            {
                bw.Write(newPeer.PeerId);
                bw.Write(newPeer.Name);
            }, exceptPeerId: newId);

            SpawnRemoteAvatar(newPeer);
            PeerJoined?.Invoke(newPeer);
            SessionStateChanged?.Invoke();
        }

        byte AllocatePeerId()
        {
            for (int i = 0; i < 250; i++)
            {
                byte candidate = _nextPeerId++;
                if (_nextPeerId < 2) _nextPeerId = 2;
                if (candidate >= 2 && !_peers.ContainsKey(candidate))
                    return candidate;
            }
            return 2;
        }

        void SendConnectAccepted(P2PPeerInfo targetPeer)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            _transport.SendReliable(targetPeer.EndPoint, P2PPacketType.ConnectAccepted, bw =>
            {
                bw.Write(targetPeer.PeerId);
                bw.Write(sceneName);
                bw.Write(LocalPlayerName); // Host name (Peer 1)
                bw.Write((byte)_peers.Count);
                foreach (var kv in _peers)
                {
                    bw.Write(kv.Value.PeerId);
                    bw.Write(kv.Value.Name);
                }
            });
        }

        void HandleConnectAccepted(IPEndPoint sender, BinaryReader br, float now)
        {
            if (IsConnected) return;

            LocalPeerId = br.ReadByte();
            string hostScene = br.ReadString();
            string hostName = br.ReadString();
            byte peerCount = br.ReadByte();

            IsConnecting = false;
            IsConnected = true;
            _nextHeartbeatTime = now + heartbeatInterval;
            StatusMessage = $"Connected to {sender.Address}:{sender.Port} (P{LocalPeerId})";

            _peers.Clear();
            var hostPeer = new P2PPeerInfo
            {
                PeerId = 1,
                Name = hostName,
                EndPoint = sender,
                LastHeardTime = now
            };
            _peers[1] = hostPeer;

            for (int i = 0; i < peerCount; i++)
            {
                byte id = br.ReadByte();
                string name = br.ReadString();
                if (id == LocalPeerId || id == 1) continue;
                _peers[id] = new P2PPeerInfo
                {
                    PeerId = id,
                    Name = name,
                    EndPoint = sender,
                    LastHeardTime = now
                };
            }

            if (!string.IsNullOrEmpty(hostScene) && SceneManager.GetActiveScene().name != hostScene)
            {
                SceneManager.LoadScene(hostScene);
            }
            else
            {
                AttachSceneNetworkComponents();
                foreach (var kv in _peers)
                    SpawnRemoteAvatar(kv.Value);
            }

            SessionStateChanged?.Invoke();
        }

        void HandlePeerJoined(BinaryReader br, float now)
        {
            byte id = br.ReadByte();
            string name = br.ReadString();
            if (id == LocalPeerId || _peers.ContainsKey(id)) return;

            var peer = new P2PPeerInfo
            {
                PeerId = id,
                Name = name,
                EndPoint = _hostEndPoint,
                LastHeardTime = now
            };
            _peers[id] = peer;
            SpawnRemoteAvatar(peer);
            PeerJoined?.Invoke(peer);
            SessionStateChanged?.Invoke();
        }

        void HandleDisconnectPacket(IPEndPoint sender)
        {
            if (Role == P2PRole.Client)
            {
                StatusMessage = "Host closed the room.";
                Disconnect();
                return;
            }

            byte foundId = 0;
            foreach (var kv in _peers)
            {
                if (kv.Value.EndPoint.Equals(sender))
                {
                    foundId = kv.Key;
                    break;
                }
            }
            if (foundId != 0)
                RemovePeer(foundId, notifyOthers: true);
        }

        void RemovePeer(byte peerId, bool notifyOthers)
        {
            if (!_peers.TryGetValue(peerId, out var peer)) return;
            if (peer.EndPoint != null)
                _transport.ClearPendingFor(peer.EndPoint);
            if (peer.Avatar != null)
                Destroy(peer.Avatar.gameObject);
            _peers.Remove(peerId);
            readyPeers.Remove(peerId);

            if (notifyOthers && Role == P2PRole.Host)
            {
                BroadcastToClients(P2PPacketType.PeerLeft, true, bw => bw.Write(peerId));
            }

            PeerLeft?.Invoke(peerId);
            SessionStateChanged?.Invoke();
        }

        void HandlePlayerState(IPEndPoint sender, BinaryReader br)
        {
            byte peerId = br.ReadByte();
            float x = br.ReadSingle();
            float y = br.ReadSingle();
            float vx = br.ReadSingle();
            float vy = br.ReadSingle();
            var flags = (PlayerStateFlags)br.ReadByte();
            int hp = br.ReadInt32();
            int maxHp = br.ReadInt32();

            // Vi tri cu cua khach khong duoc kich hoat dau truong o tang moi.
            if (DungeonRun.Current && (DungeonRun.Current.Loading || br.BaseStream.Position >= br.BaseStream.Length ||
                br.ReadByte() != DungeonRun.Floor)) return;

            // Host relays client state to all other clients
            if (Role == P2PRole.Host)
            {
                BroadcastToClients(P2PPacketType.PlayerState, false, bw =>
                {
                    bw.Write(peerId);
                    bw.Write(x);
                    bw.Write(y);
                    bw.Write(vx);
                    bw.Write(vy);
                    bw.Write((byte)flags);
                    bw.Write(hp);
                    bw.Write(maxHp);
                    if (DungeonRun.Current) bw.Write((byte)DungeonRun.Floor);
                }, exceptPeerId: peerId);
            }

            if (peerId != LocalPeerId && _peers.TryGetValue(peerId, out var peer) && peer.Avatar != null)
            {
                peer.Avatar.ApplyNetworkState(new Vector2(x, y), new Vector2(vx, vy), flags, hp, maxHp);
            }
        }

        void HandlePlayerAction(IPEndPoint sender, BinaryReader br)
        {
            byte peerId = br.ReadByte();
            var action = (PlayerActionType)br.ReadByte();

            if (Role == P2PRole.Host)
            {
                BroadcastToClients(P2PPacketType.PlayerAction, true, bw =>
                {
                    bw.Write(peerId);
                    bw.Write((byte)action);
                }, exceptPeerId: peerId);
            }

            if (peerId != LocalPeerId && _peers.TryGetValue(peerId, out var peer) && peer.Avatar != null)
            {
                peer.Avatar.TriggerAction(action);
            }
        }

        void HandlePlayerDamage(BinaryReader br)
        {
            byte targetPeerId = br.ReadByte();
            int amount = br.ReadInt32();
            float kbX = br.ReadSingle();
            float kbY = br.ReadSingle();

            if (targetPeerId == LocalPeerId && _localPlayerSync != null)
            {
                _localPlayerSync.ApplyRemoteDamage(amount, new Vector2(kbX, kbY));
            }
            else if (Role == P2PRole.Host)
            {
                SendToPeer(targetPeerId, P2PPacketType.PlayerDamage, true, bw =>
                {
                    bw.Write(targetPeerId);
                    bw.Write(amount);
                    bw.Write(kbX);
                    bw.Write(kbY);
                });
            }
        }

        void HandlePlayerRespawn(BinaryReader br)
        {
            byte peerId = br.ReadByte();
            float x = br.ReadSingle();
            float y = br.ReadSingle();

            if (Role == P2PRole.Host)
            {
                BroadcastToClients(P2PPacketType.PlayerRespawn, true, bw =>
                {
                    bw.Write(peerId);
                    bw.Write(x);
                    bw.Write(y);
                }, exceptPeerId: peerId);
            }

            if (peerId != LocalPeerId && _peers.TryGetValue(peerId, out var peer) && peer.Avatar != null)
            {
                peer.Avatar.RespawnAt(new Vector2(x, y));
            }
        }

        void HandleGameStateEvent(BinaryReader br)
        {
            var evt = (GameStateEventType)br.ReadByte();
            if (TowerAscentManager.Active && evt == GameStateEventType.Victory)
            {
                if (IsClient) Finished = true;
                return;
            }
            if (IsHost && DungeonRun.Current && evt != GameStateEventType.GameOver) return;
            if (Role == P2PRole.Host)
                BroadcastToClients(P2PPacketType.GameStateEvent, true, bw => bw.Write((byte)evt));

            if (GameManager.Instance == null) return;
            switch (evt)
            {
                case GameStateEventType.GameOver:
                    GameManager.Instance.TriggerGameOverFromNetwork();
                    break;
                case GameStateEventType.Victory:
                    if (IsClient && DungeonRun.Current)
                    {
                        if (RestHall.Active) DungeonRun.Current.hall.Close();
                        Finished = true;
                    }
                    GameManager.Instance.TriggerVictoryFromNetwork();
                    break;
                case GameStateEventType.RestartLevel:
                    GameManager.Instance.RestartLevelFromNetwork();
                    break;
            }
        }

        #endregion

        #region Scene & Avatar Management

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Role == P2PRole.Offline) return;
            Finished = false;
            readyPeers.Clear();
            nextState = 0;
            if (IsHost) hallId++;

            if (Role == P2PRole.Host)
            {
                BroadcastToClients(P2PPacketType.SceneSync, true, bw => bw.Write(scene.name));
            }

            AttachSceneNetworkComponents();
            foreach (var kv in _peers)
                SpawnRemoteAvatar(kv.Value);
        }

        void AttachSceneNetworkComponents()
        {
            var playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                _localPlayerSync = playerObj.GetComponent<NetworkPlayerSync>();
                if (_localPlayerSync == null)
                    _localPlayerSync = playerObj.AddComponent<NetworkPlayerSync>();
            }

            _worldSync = FindAnyObjectByType<P2PWorldSync>();
            if (_worldSync == null)
            {
                var wsGo = new GameObject("P2PWorldSync");
                _worldSync = wsGo.AddComponent<P2PWorldSync>();
            }
            _worldSync.Initialize(Role);
        }

        void SpawnRemoteAvatar(P2PPeerInfo peer)
        {
            if (peer.Avatar != null) return;

            var localPlayer = GameObject.Find("Player");
            if (localPlayer == null) return;

            // Clone local player as visual/collider template, then strip local control scripts
            var clone = Instantiate(localPlayer, localPlayer.transform.position + Vector3.right * 0.8f, Quaternion.identity);
            clone.name = $"RemotePlayer_P{peer.PeerId}_{peer.Name}";

            StripComponent<PlayerInputReader>(clone);
            if (clone.TryGetComponent<PlayerMovement>(out var motor)) motor.enabled = false;
            StripComponent<PlayerDash>(clone);
            StripComponent<MeleeAttack>(clone);
            StripComponent<PlayerReaction>(clone);
            StripComponent<PlayerAnimation>(clone);
            StripComponent<OneWayDropThrough>(clone);
            StripComponent<PlayerInventory>(clone);
            StripComponent<NetworkPlayerSync>(clone);

            // Prevent remote player from colliding physically with local player
            if (clone.TryGetComponent(out Rigidbody2D rb))
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.linearVelocity = Vector2.zero;
            }
            if (clone.TryGetComponent(out Collider2D col))
            {
                col.isTrigger = true; // Still detectable by EnemyAI overlap/trigger checks, no physics push
            }

            var avatar = clone.AddComponent<RemotePlayerAvatar>();
            avatar.Initialize(peer.PeerId, peer.Name);
            peer.Avatar = avatar;
        }

        static void StripComponent<T>(GameObject go) where T : Component
        {
            var comp = go.GetComponent<T>();
            if (comp is Behaviour behaviour) behaviour.enabled = false;
            if (comp != null) Destroy(comp);
        }

        public bool AreAllPlayersDead()
        {
            if (_localPlayerSync != null && !_localPlayerSync.IsDead)
                return false;

            foreach (var kv in _peers)
            {
                if (kv.Value.Avatar != null && !kv.Value.Avatar.IsDead)
                    return false;
            }
            return true;
        }

        public static string GetLocalIPAddress()
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
                socket.Connect("8.8.8.8", 65530);
                if (socket.LocalEndPoint is IPEndPoint endPoint)
                    return endPoint.Address.ToString();
            }
            catch { }

            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                        return ip.ToString();
                }
            }
            catch { }

            return "127.0.0.1";
        }

        #endregion
    }
}
