using System;
using System.IO;
using System.Net;
using System.Text;

namespace DungeonDACN.Networking
{
    public enum P2PRole : byte
    {
        Offline = 0,
        Host = 1,
        Client = 2
    }

    public enum P2PPacketType : byte
    {
        // Control & Handshake
        ConnectRequest = 1,
        ConnectAccepted = 2,
        ConnectRejected = 3,
        Disconnect = 4,
        Ping = 5,
        Pong = 6,
        Ack = 7,

        // Room & Peer Lifecycle
        PeerJoined = 10,
        PeerLeft = 11,
        SceneSync = 12,

        // Player State & Actions
        PlayerState = 20,
        PlayerAction = 21,
        PlayerDamage = 22,
        PlayerRespawn = 23,

        // World & Enemy Sync (Host -> Clients, Client -> Host hit requests)
        EnemySnapshot = 30,
        EnemyHitRequest = 31,
        EnemyDamaged = 32,
        EnemyDied = 33,

        // Game Flow
        GameStateEvent = 40,
        CampaignState = 41,
        HallReady = 42
    }

    public enum PlayerActionType : byte
    {
        Attack = 1,
        Dash = 2,
        Interact = 3,
        Jump = 4
    }

    public enum GameStateEventType : byte
    {
        GameOver = 1,
        Victory = 2,
        RestartLevel = 3
    }

    [Flags]
    public enum PlayerStateFlags : byte
    {
        None = 0,
        IsGrounded = 1 << 0,
        IsDashing = 1 << 1,
        IsDead = 1 << 2,
        FacingRight = 1 << 3,
        OnSummit = 1 << 4
    }

    public struct P2PLanRoomInfo
    {
        public string RoomName;
        public string HostIp;
        public int Port;
        public int PlayerCount;
        public int MaxPlayers;
        public string SceneName;
        public float LastSeenTime;
    }

    public struct ReceivedPacket
    {
        public IPEndPoint Sender;
        public P2PPacketType Type;
        public bool IsReliable;
        public ushort Sequence;
        public byte[] Payload;
    }

    public static class P2PCodec
    {
        public const uint Magic = 0x444E4731; // "DNG1"
        public const int HeaderSize = 8; // 4 (Magic) + 1 (Type) + 1 (Flags) + 2 (Seq)

        public static byte[] Encode(P2PPacketType type, bool reliable, ushort seq, Action<BinaryWriter> writeBody)
        {
            using var ms = new MemoryStream(128);
            using var bw = new BinaryWriter(ms, Encoding.UTF8);
            bw.Write(Magic);
            bw.Write((byte)type);
            bw.Write((byte)(reliable ? 1 : 0));
            bw.Write(seq);
            writeBody?.Invoke(bw);
            return ms.ToArray();
        }

        public static bool TryDecode(byte[] data, int length, out P2PPacketType type, out bool reliable, out ushort seq, out byte[] payload)
        {
            type = 0;
            reliable = false;
            seq = 0;
            payload = Array.Empty<byte>();

            if (data == null || length < HeaderSize)
                return false;

            using var ms = new MemoryStream(data, 0, length, writable: false);
            using var br = new BinaryReader(ms, Encoding.UTF8);

            if (br.ReadUInt32() != Magic)
                return false;

            type = (P2PPacketType)br.ReadByte();
            reliable = br.ReadByte() != 0;
            seq = br.ReadUInt16();

            int bodyLen = length - HeaderSize;
            payload = bodyLen > 0 ? br.ReadBytes(bodyLen) : Array.Empty<byte>();
            return true;
        }
    }
}
