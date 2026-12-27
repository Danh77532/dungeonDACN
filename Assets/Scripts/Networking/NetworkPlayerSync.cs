using System.IO;
using UnityEngine;

namespace DungeonDACN.Networking
{
    /// <summary>
    /// Syncs the local player's transform, velocity, animation flags, HP, and combat actions
    /// to connected P2P peers.
    /// </summary>
    public class NetworkPlayerSync : MonoBehaviour
    {
        [SerializeField] float sendInterval = 0.04f; // 25 Hz

        PlayerMovement _movement;
        PlayerInputReader _input;
        MeleeAttack _melee;
        Health _health;
        Rigidbody2D _rb;
        float _nextSendTime;

        public bool IsDead => _health != null && _health.Current <= 0;

        void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputReader>();
            _melee = GetComponent<MeleeAttack>();
            _health = GetComponent<Health>();
            _rb = GetComponent<Rigidbody2D>();
        }

        void OnEnable()
        {
            if (_melee != null) _melee.OnAttack += HandleAttack;
            if (_input != null)
            {
                _input.DashPressed += HandleDash;
                _input.InteractPressed += HandleInteract;
            }
        }

        void OnDisable()
        {
            if (_melee != null) _melee.OnAttack -= HandleAttack;
            if (_input != null)
            {
                _input.DashPressed -= HandleDash;
                _input.InteractPressed -= HandleInteract;
            }
        }

        void Update()
        {
            var net = P2PNetworkManager.Instance;
            if (net == null || !net.IsOnline) return;

            if (Time.realtimeSinceStartup >= _nextSendTime)
            {
                _nextSendTime = Time.realtimeSinceStartup + sendInterval;
                SendState(net);
            }
        }

        void SendState(P2PNetworkManager net)
        {
            if (DungeonRun.Current && DungeonRun.Current.Loading) return;
            Vector2 pos = transform.position;
            Vector2 vel = _rb != null ? _rb.linearVelocity : Vector2.zero;
            int hp = _health != null ? _health.Current : 100;
            int maxHp = _health != null ? _health.Max : 100;

            PlayerStateFlags flags = PlayerStateFlags.None;
            if (_movement != null)
            {
                if (_movement.IsGrounded) flags |= PlayerStateFlags.IsGrounded;
                if (_movement.IsDashing) flags |= PlayerStateFlags.IsDashing;
                if (_movement.FacingDirection >= 0) flags |= PlayerStateFlags.FacingRight;
            }
            if (TowerAscentManager.Active && TowerAscentManager.Active.AtTop) flags |= PlayerStateFlags.OnSummit;
            if (hp <= 0) flags |= PlayerStateFlags.IsDead;

            byte peerId = net.LocalPeerId;
            void WriteBody(BinaryWriter bw)
            {
                bw.Write(peerId);
                bw.Write(pos.x);
                bw.Write(pos.y);
                bw.Write(vel.x);
                bw.Write(vel.y);
                bw.Write((byte)flags);
                bw.Write(hp);
                bw.Write(maxHp);
                if (DungeonRun.Current) bw.Write((byte)DungeonRun.Floor);
            }

            if (net.IsHost)
                net.BroadcastToClients(P2PPacketType.PlayerState, false, WriteBody);
            else
                net.SendToHost(P2PPacketType.PlayerState, false, WriteBody);
        }

        void HandleAttack() => SendAction(PlayerActionType.Attack);
        void HandleDash() => SendAction(PlayerActionType.Dash);
        void HandleInteract() => SendAction(PlayerActionType.Interact);

        void SendAction(PlayerActionType action)
        {
            var net = P2PNetworkManager.Instance;
            if (net == null || !net.IsOnline) return;

            byte peerId = net.LocalPeerId;
            void WriteBody(BinaryWriter bw)
            {
                bw.Write(peerId);
                bw.Write((byte)action);
            }

            if (net.IsHost)
                net.BroadcastToClients(P2PPacketType.PlayerAction, true, WriteBody);
            else
                net.SendToHost(P2PPacketType.PlayerAction, true, WriteBody);
        }

        public void ApplyRemoteDamage(int amount, Vector2 knockback)
        {
            if (_health == null) return;
            _health.TakeDamage(new DamageInfo
            {
                Amount = amount,
                Knockback = knockback,
                Source = gameObject
            });
        }
    }
}
