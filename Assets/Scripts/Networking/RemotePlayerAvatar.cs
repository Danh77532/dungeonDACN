using UnityEngine;

namespace DungeonDACN.Networking
{
    /// <summary>
    /// Represents a remote P2P player in the local scene: interpolates position,
    /// drives Animator state, renders a name tag, and forwards Host-side enemy hits.
    /// </summary>
    public class RemotePlayerAvatar : MonoBehaviour
    {
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int IsGroundHash = Animator.StringToHash("IsGround");
        static readonly int YVelocityHash = Animator.StringToHash("yVelocity");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int SlideHash = Animator.StringToHash("Player_Slide");

        [SerializeField] float lerpSpeed = 18f;
        [SerializeField] float snapDistance = 6f;

        public byte PeerId { get; private set; }
        public string PlayerName { get; private set; }
        public bool IsDead { get; private set; }

        Animator _animator;
        SpriteRenderer _sprite;
        Health _health;
        Vector3 _baseScale;
        Vector2 _targetPos;
        Vector2 _velocity;
        PlayerStateFlags _flags;
        HeroBlade _blade;
        internal bool OnSummit => (_flags & PlayerStateFlags.OnSummit) != 0;
        internal bool Dashing => (_flags & PlayerStateFlags.IsDashing) != 0;
        internal int Facing => (_flags & PlayerStateFlags.FacingRight) != 0 ? 1 : -1;
        internal float SpeedX => _velocity.x;
        bool _hasIsGround;
        bool _hasYVelocity;
        bool _hasInitializedPos;
        TextMesh _nameLabel;

        public void Initialize(byte peerId, string playerName)
        {
            PeerId = peerId;
            _blade = GetComponent<HeroBlade>();
            if (_blade) _blade.Remote = this;
            PlayerName = playerName;

            _baseScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
            _animator = GetComponentInChildren<Animator>();
            _sprite = GetComponentInChildren<SpriteRenderer>();
            _health = GetComponent<Health>();

            if (_animator != null)
            {
                foreach (var p in _animator.parameters)
                {
                    if (p.nameHash == IsGroundHash) _hasIsGround = true;
                    else if (p.nameHash == YVelocityHash) _hasYVelocity = true;
                }
            }

            // Slight cyan tint on remote player so players can tell each other apart
            if (_sprite != null)
                _sprite.color = new Color(0.82f, 0.96f, 1f, 1f);

            if (_health != null)
            {
                _health.Damaged += OnLocalHealthDamagedByHostAI;
            }

            CreateNameTag();
        }

        void OnDestroy()
        {
            if (_health != null)
                _health.Damaged -= OnLocalHealthDamagedByHostAI;
        }

        void CreateNameTag()
        {
            var labelGo = new GameObject("NameTag");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);

            _nameLabel = labelGo.AddComponent<TextMesh>();
            _nameLabel.text = $"P{PeerId} {PlayerName}";
            _nameLabel.alignment = TextAlignment.Center;
            _nameLabel.anchor = TextAnchor.MiddleCenter;
            _nameLabel.characterSize = 0.045f;
            _nameLabel.fontSize = 64;
            _nameLabel.color = new Color(0.45f, 0.95f, 1f, 0.95f);

            var mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null && _sprite != null)
            {
                mr.sortingLayerID = _sprite.sortingLayerID;
                mr.sortingOrder = _sprite.sortingOrder + 5;
            }
        }

        public void ApplyNetworkState(Vector2 pos, Vector2 vel, PlayerStateFlags flags, int hp, int maxHp)
        {
            _targetPos = pos;
            _velocity = vel;
            _flags = flags;
            IsDead = (flags & PlayerStateFlags.IsDead) != 0;

            if (!_hasInitializedPos)
            {
                transform.position = pos;
                _hasInitializedPos = true;
            }

            if (_health != null)
            {
                _health.SetEncounterHealth(Mathf.Max(1, maxHp));
                // Sync current HP without triggering DamageFilter/flash loops
                int diff = _health.Current - hp;
                if (diff > 0)
                {
                    // Visual-only sync: let HealthBar or IsDead reflect state
                }
            }

            if (_sprite != null)
            {
                _sprite.color = IsDead ? Color.gray : new Color(0.82f, 0.96f, 1f, 1f);
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = IsDead ? $"P{PeerId} {PlayerName} (RIP)" : $"P{PeerId} {PlayerName} [{hp}]";
            }
        }

        public void TriggerAction(PlayerActionType action)
        {
            if (action == PlayerActionType.Attack && _blade) _blade.Slash(1, Facing);
            if (_animator == null || !_animator.isActiveAndEnabled) return;
            switch (action)
            {
                case PlayerActionType.Attack:
                    _animator.SetTrigger(AttackHash);
                    break;
                case PlayerActionType.Dash:
                    if (_animator.HasState(0, SlideHash))
                        _animator.Play(SlideHash, 0, 0f);
                    break;
            }
        }

        public void RespawnAt(Vector2 pos)
        {
            IsDead = false;
            _targetPos = pos;
            transform.position = pos;
            if (_sprite != null)
                _sprite.color = new Color(0.82f, 0.96f, 1f, 1f);
        }

        void Update()
        {
            if (!_hasInitializedPos) return;

            Vector2 current = transform.position;
            float dist = Vector2.Distance(current, _targetPos);
            if (dist > snapDistance)
                transform.position = _targetPos;
            else
                transform.position = Vector2.Lerp(current, _targetPos, 1f - Mathf.Exp(-lerpSpeed * Time.deltaTime));

            int dir = Facing;
            transform.localScale = new Vector3(_baseScale.x * dir, _baseScale.y, _baseScale.z);

            if (_nameLabel != null)
            {
                // Keep name label upright regardless of parent flip
                Vector3 ls = _nameLabel.transform.localScale;
                ls.x = Mathf.Abs(ls.x) * (dir < 0 ? -1f : 1f);
                _nameLabel.transform.localScale = ls;
            }

            if (_animator != null && (_flags & PlayerStateFlags.IsDashing) == 0)
            {
                _animator.SetFloat(SpeedHash, Mathf.Abs(_velocity.x));
                if (_hasIsGround)
                    _animator.SetBool(IsGroundHash, (_flags & PlayerStateFlags.IsGrounded) != 0);
                if (_hasYVelocity)
                    _animator.SetFloat(YVelocityHash, _velocity.y);
            }
        }

        void OnLocalHealthDamagedByHostAI(DamageInfo info)
        {
            var net = P2PNetworkManager.Instance;
            if (net == null || !net.IsHost) return;

            net.SendToPeer(PeerId, P2PPacketType.PlayerDamage, true, bw =>
            {
                bw.Write(PeerId);
                bw.Write(info.Amount);
                bw.Write(info.Knockback.x);
                bw.Write(info.Knockback.y);
            });
        }
    }
}
