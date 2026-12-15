using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Host-side Lag Compensation (supports up to 250ms rewind to safely absorb 200ms client latency).
    /// Records timestamped positions for every combatant and validates client hit claims against
    /// the target's rewound position at the time the client fired ("was Client tut zählt").
    /// </summary>
    public class LagCompensationSystem : MonoBehaviour
    {
        public const float MaxRewindSeconds = 0.36f; // Covers 200ms+ RTT + interpolation buffer + jitter
        private const float MaxSnapshotAge = 0.72f;
        private const float HitboxTolerance = 0.78f;

        private struct PosSnapshot
        {
            public float time;
            public Vector2 pos;
        }

        private readonly Dictionary<CharacterEntity, List<PosSnapshot>> _history = new Dictionary<CharacterEntity, List<PosSnapshot>>();
        private readonly RaycastHit2D[] _losBuffer = new RaycastHit2D[16];
        private ContactFilter2D _wallFilter;

        private void Awake()
        {
            _wallFilter = new ContactFilter2D();
            _wallFilter.NoFilter();
            _wallFilter.useTriggers = false;
        }

        public void ClearHistory()
        {
            _history.Clear();
        }

        public static float GetSyncTime()
        {
#if UNITY_RELAY_ENABLED
            if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsListening)
                return Unity.Netcode.NetworkManager.Singleton.ServerTime.TimeAsFloat;
#endif
            return Time.unscaledTime;
        }

        private void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing || gm.IsLobbyDemo) return;
            // Only the Multiplayer Host needs rewind snapshots; zero CPU cost in Singleplayer or on Clients
            if (gm.NetSession == null || gm.NetSession.Role != NetSessionRole.Host) return;

            float now = GetSyncTime();
            var all = gm.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || !c.IsAlive) continue;

                if (!_history.TryGetValue(c, out var list))
                {
                    list = new List<PosSnapshot>(32);
                    _history[c] = list;
                }

                list.Add(new PosSnapshot { time = now, pos = c.transform.position });
                while (list.Count > 2 && now - list[0].time > MaxSnapshotAge)
                    list.RemoveAt(0);
            }
        }

        public Vector2 GetRewoundPosition(CharacterEntity target, float clientShotServerTime)
        {
            if (target == null) return Vector2.zero;
            if (!_history.TryGetValue(target, out var list) || list.Count == 0)
                return target.transform.position;

            float now = GetSyncTime();
            float clampedTime = Mathf.Clamp(clientShotServerTime, now - MaxRewindSeconds, now);

            if (clampedTime <= list[0].time) return list[0].pos;
            int last = list.Count - 1;
            if (clampedTime >= list[last].time) return list[last].pos;

            for (int i = 0; i < last; i++)
            {
                if (list[i].time <= clampedTime && list[i + 1].time >= clampedTime)
                {
                    float span = Mathf.Max(0.0001f, list[i + 1].time - list[i].time);
                    float alpha = (clampedTime - list[i].time) / span;
                    return Vector2.Lerp(list[i].pos, list[i + 1].pos, alpha);
                }
            }
            return target.transform.position;
        }

        /// <summary>
        /// Validates a client's reported hit using 200ms+ lag-compensated rewind.
        /// Ensures "was Client tut zählt" while preventing shooting through solid walls.
        /// </summary>
        public bool ValidateClientHit(CharacterEntity shooter, CharacterEntity target, Vector2 clientShotOrigin, Vector2 clientShotDir, float clientShotServerTime, float maxRange, bool isExplosion = false)
        {
            if (shooter == null || !shooter.IsAlive || target == null || !target.IsAlive) return false;
            if (shooter.IsSameTeam(target)) return false;

            var shooterSlot = shooter.Inventory != null ? shooter.Inventory.ActiveSlot : null;
            var activeDef = (shooterSlot != null && shooterSlot.itemType == SlotItemType.Weapon)
                ? WeaponDatabase.Instance.GetWeapon(shooterSlot.itemId)
                : null;
            bool bypassWallCheck = activeDef != null && (activeDef.pierceWalls || activeDef.id == "relic_meteor" || activeDef.id == "relic_siegebeam");

            Vector2 targetRewound = GetRewoundPosition(target, clientShotServerTime);

            if (isExplosion)
            {
                Vector2 toTargetExp = targetRewound - clientShotOrigin;
                float expDist = toTargetExp.magnitude;
                if (expDist > maxRange + 1.25f) return false;
                if (!bypassWallCheck && expDist > 0.35f)
                {
                    int expHits = Physics2D.Raycast(clientShotOrigin, toTargetExp / expDist, _wallFilter, _losBuffer, expDist - 0.25f);
                    for (int i = 0; i < expHits; i++)
                    {
                        var col = _losBuffer[i].collider;
                        if (col == null || col.isTrigger) continue;
                        if (col.gameObject == shooter.gameObject || col.gameObject == target.gameObject) continue;
                        if (col.CompareTag("Wall")) return false;
                    }
                }
                return true;
            }

            // Sanity check shooter origin against their own rewound position (tolerates 200ms+ dash/sprint delta)
            if (activeDef == null || (activeDef.id != "relic_chakram" && activeDef.id != "relic_meteor"))
            {
                Vector2 shooterRewound = GetRewoundPosition(shooter, clientShotServerTime);
                if ((shooterRewound - clientShotOrigin).sqrMagnitude > 4.2f * 4.2f)
                    clientShotOrigin = shooterRewound;
            }

            Vector2 dir = clientShotDir.sqrMagnitude > 0.001f ? clientShotDir.normalized : (targetRewound - clientShotOrigin).normalized;

            Vector2 toTarget = targetRewound - clientShotOrigin;
            float proj = Vector2.Dot(toTarget, dir);
            if (proj < -0.75f || proj > maxRange + 1.5f) return false;

            float effTolerance = activeDef != null && activeDef.id == "relic_siegebeam"
                ? 2.25f
                : (activeDef != null && activeDef.id == "relic_chakram" ? 1.35f : HitboxTolerance);
            Vector2 closestPointOnRay = clientShotOrigin + dir * Mathf.Max(0f, proj);
            float perpDistSq = (targetRewound - closestPointOnRay).sqrMagnitude;
            if (perpDistSq > effTolerance * effTolerance) return false;

            // Check no solid Wall blocks the shot between shooter & rewound target
            float dist = toTarget.magnitude;
            if (!bypassWallCheck && dist > 0.3f)
            {
                int hits = Physics2D.Raycast(clientShotOrigin, toTarget / dist, _wallFilter, _losBuffer, dist - 0.25f);
                for (int i = 0; i < hits; i++)
                {
                    var col = _losBuffer[i].collider;
                    if (col == null || col.isTrigger) continue;
                    if (col.gameObject == shooter.gameObject || col.gameObject == target.gameObject) continue;
                    if (col.CompareTag("Wall")) return false;
                }
            }

            return true;
        }
    }
}
