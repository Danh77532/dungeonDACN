using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DungeonDACN.Networking
{
    public class NetworkEnemyTag : MonoBehaviour
    {
        public ushort NetId;
        public Health Health;
        public Rigidbody2D Rb;
        public Vector2 TargetPos;
        public int Facing = 1;
        public bool HasSnapshot;
        public bool IsClientControlled;
    }

    /// <summary>
    /// Host-authoritative synchronization for enemies, bosses, and destructible props.
    /// Assigns deterministic IDs on scene load so Host and Clients agree on every entity.
    /// </summary>
    public class P2PWorldSync : MonoBehaviour
    {
        [SerializeField] float snapshotInterval = 0.066f; // ~15 Hz
        [SerializeField] float clientLerpSpeed = 16f;

        readonly Dictionary<ushort, NetworkEnemyTag> _entities = new();
        readonly List<NetworkEnemyTag> _entityList = new();
        readonly List<MonoBehaviour> _disabledAiScripts = new();
        readonly List<Action> _unsubscribe = new();

        P2PRole _role = P2PRole.Offline;
        float _nextSnapshotTime;

        public void Initialize(P2PRole role)
        {
            RestoreOfflineAI();
            _entities.Clear();
            _entityList.Clear();
            _role = role;

            if (role == P2PRole.Offline) return;

            var candidates = new List<Health>();
            var run = DungeonRun.Current;
            if (run)
            {
                // Dung thu tu sinh linh, ke ca vi tri cua linh da chet va Boss chua xuat hien.
                candidates.AddRange(run.guards);
                if (run.lord) candidates.Add(run.lord.GetComponent<Health>());
            }
            else
            {
                foreach (var ai in FindObjectsByType<EnemyAI>())
                    if (ai.TryGetComponent(out Health h)) candidates.Add(h);
                foreach (var ai in FindObjectsByType<RangedEnemyAI>())
                    if (ai.TryGetComponent(out Health h)) candidates.Add(h);
                foreach (var boss in FindObjectsByType<BossAI>())
                    if (boss.TryGetComponent(out Health h)) candidates.Add(h);
                foreach (var dummy in FindObjectsByType<DummyEnemy>())
                    if (dummy.TryGetComponent(out Health h)) candidates.Add(h);

                // Deterministic sort across Host and Client
                candidates.Sort((a, b) =>
                {
                    int cmp = string.CompareOrdinal(a.gameObject.name, b.gameObject.name);
                    if (cmp != 0) return cmp;
                    cmp = a.transform.position.x.CompareTo(b.transform.position.x);
                    if (cmp != 0) return cmp;
                    return a.transform.position.y.CompareTo(b.transform.position.y);
                });
            }

            // Tach dai ma theo tang de bo qua goi tin con tre tu tang truoc.
            ushort id = (ushort)(run ? 1 + 32 * DungeonRun.Floor : 1);
            foreach (var h in candidates)
            {
                if (h == null) { id++; continue; }
                var tag = h.GetComponent<NetworkEnemyTag>() ?? h.gameObject.AddComponent<NetworkEnemyTag>();
                tag.NetId = id;
                tag.Health = h;
                tag.Rb = h.GetComponent<Rigidbody2D>();
                tag.TargetPos = h.transform.position;
                tag.HasSnapshot = false;
                tag.IsClientControlled = (role == P2PRole.Client);

                _entities[id] = tag;
                _entityList.Add(tag);

                if (role == P2PRole.Host)
                {
                    ushort capturedId = id;
                    void Damaged(DamageInfo info) => OnHostEnemyDamaged(capturedId, info);
                    void Died() => OnHostEnemyDied(capturedId);
                    h.Damaged += Damaged;
                    h.Died += Died;
                    _unsubscribe.Add(() =>
                    {
                        if (!h) return;
                        h.Damaged -= Damaged;
                        h.Died -= Died;
                    });
                }
                else if (role == P2PRole.Client)
                {
                    DisableAIOnClient(h.gameObject);
                    if (tag.Rb != null)
                    {
                        tag.Rb.bodyType = RigidbodyType2D.Kinematic;
                        tag.Rb.linearVelocity = Vector2.zero;
                    }
                }

                id++;
            }
        }

        void DisableAIOnClient(GameObject go)
        {
            DisableBehaviour<EnemyAI>(go);
            DisableBehaviour<RangedEnemyAI>(go);
            if (!DungeonRun.Current) DisableBehaviour<BossAI>(go);
        }

        void DisableBehaviour<T>(GameObject go) where T : MonoBehaviour
        {
            if (go.TryGetComponent(out T comp) && comp.enabled)
            {
                comp.enabled = false;
                _disabledAiScripts.Add(comp);
            }
        }

        public void RestoreOfflineAI()
        {
            foreach (var unbind in _unsubscribe) unbind();
            _unsubscribe.Clear();
            foreach (var mb in _disabledAiScripts)
            {
                if (mb != null) mb.enabled = true;
            }
            _disabledAiScripts.Clear();

            foreach (var tag in _entityList)
            {
                if (tag != null)
                {
                    tag.IsClientControlled = false;
                    if (tag.Rb != null)
                        tag.Rb.bodyType = RigidbodyType2D.Dynamic;
                }
            }
            _role = P2PRole.Offline;
        }

        void Update()
        {
            var net = P2PNetworkManager.Instance;
            if (net == null || !net.IsOnline) return;

            if (_role == P2PRole.Host && net.Peers.Count > 0)
            {
                if (Time.realtimeSinceStartup >= _nextSnapshotTime)
                {
                    _nextSnapshotTime = Time.realtimeSinceStartup + snapshotInterval;
                    BroadcastSnapshots(net);
                }
            }
            else if (_role == P2PRole.Client)
            {
                float t = 1f - Mathf.Exp(-clientLerpSpeed * Time.deltaTime);
                for (int i = 0; i < _entityList.Count; i++)
                {
                    var tag = _entityList[i];
                    if (tag == null || !tag.HasSnapshot || !tag.gameObject.activeInHierarchy) continue;

                    Vector2 cur = tag.transform.position;
                    if (Vector2.Distance(cur, tag.TargetPos) > 5f)
                        tag.transform.position = tag.TargetPos;
                    else
                        tag.transform.position = Vector2.Lerp(cur, tag.TargetPos, t);

                    Vector3 s = tag.transform.localScale;
                    float absX = Mathf.Abs(s.x);
                    if (absX > 0.001f)
                        tag.transform.localScale = new Vector3(absX * tag.Facing, s.y, s.z);
                }
            }
        }

        void BroadcastSnapshots(P2PNetworkManager net)
        {
            // Count active entities
            int count = 0;
            for (int i = 0; i < _entityList.Count; i++)
            {
                var tag = _entityList[i];
                if (tag != null && tag.gameObject.activeInHierarchy && tag.Health != null && tag.Health.Current > 0)
                    count++;
            }
            if (count == 0) return;

            net.BroadcastToClients(P2PPacketType.EnemySnapshot, false, bw =>
            {
                bw.Write((ushort)count);
                for (int i = 0; i < _entityList.Count; i++)
                {
                    var tag = _entityList[i];
                    if (tag == null || !tag.gameObject.activeInHierarchy || tag.Health == null || tag.Health.Current <= 0)
                        continue;

                    bw.Write(tag.NetId);
                    bw.Write(tag.transform.position.x);
                    bw.Write(tag.transform.position.y);
                    sbyte facing = tag.transform.localScale.x < 0 ? (sbyte)-1 : (sbyte)1;
                    bw.Write(facing);
                    bw.Write(tag.Health.Current);
                }
            });
        }

        public void ApplyEnemySnapshot(BinaryReader br)
        {
            ushort count = br.ReadUInt16();
            for (int i = 0; i < count; i++)
            {
                ushort id = br.ReadUInt16();
                float x = br.ReadSingle();
                float y = br.ReadSingle();
                sbyte facing = br.ReadSByte();
                int hp = br.ReadInt32();

                if (_entities.TryGetValue(id, out var tag) && tag != null)
                {
                    tag.TargetPos = new Vector2(x, y);
                    tag.Facing = facing >= 0 ? 1 : -1;
                    tag.HasSnapshot = true;
                    if (DungeonRun.Current && tag.Health) tag.Health.SyncHealth(hp);
                }
            }
        }

        void OnHostEnemyDamaged(ushort netId, DamageInfo info)
        {
            var net = P2PNetworkManager.Instance;
            if (net == null || !net.IsHost) return;

            net.BroadcastToClients(P2PPacketType.EnemyDamaged, true, bw =>
            {
                bw.Write(netId);
                bw.Write(DungeonRun.Current ? _entities[netId].Health.Current : info.Amount);
                bw.Write(info.Knockback.x);
                bw.Write(info.Knockback.y);
            });
        }

        void OnHostEnemyDied(ushort netId)
        {
            var net = P2PNetworkManager.Instance;
            if (net == null || !net.IsHost) return;

            net.BroadcastToClients(P2PPacketType.EnemyDied, true, bw => bw.Write(netId));
        }

        public void HandleEnemyHitRequest(BinaryReader br)
        {
            ushort netId = br.ReadUInt16();
            int amount = br.ReadInt32();
            float kbX = br.ReadSingle();
            float kbY = br.ReadSingle();

            if (_entities.TryGetValue(netId, out var tag) && tag != null && tag.Health != null && tag.gameObject.activeInHierarchy && tag.Health.Current > 0)
            {
                tag.Health.TakeDamage(new DamageInfo
                {
                    Amount = amount,
                    Knockback = new Vector2(kbX, kbY),
                    Source = gameObject
                });
            }
        }

        public void ApplyEnemyDamaged(BinaryReader br)
        {
            ushort netId = br.ReadUInt16();
            int amount = br.ReadInt32();
            float kbX = br.ReadSingle();
            float kbY = br.ReadSingle();

            if (_entities.TryGetValue(netId, out var tag) && tag != null && tag.Health != null && tag.Health.Current > 0)
            {
                if (DungeonRun.Current)
                {
                    tag.Health.SyncHealth(amount, new Vector2(kbX, kbY));
                    return;
                }
                tag.Health.TakeDamage(new DamageInfo
                {
                    Amount = amount,
                    Knockback = new Vector2(kbX, kbY),
                    Source = gameObject
                });
            }
        }

        public void ApplyEnemyDied(BinaryReader br)
        {
            ushort netId = br.ReadUInt16();
            if (_entities.TryGetValue(netId, out var tag) && tag != null && tag.Health != null && tag.Health.Current > 0)
            {
                if (DungeonRun.Current) { tag.Health.SyncHealth(0); return; }
                tag.Health.TakeDamage(new DamageInfo
                {
                    Amount = tag.Health.Current + 9999,
                    Knockback = Vector2.zero,
                    Source = gameObject
                });
            }
        }
    }
}
