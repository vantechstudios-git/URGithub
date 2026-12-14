using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Fair, human-like AI brain. Uses Physics2D Line-of-Sight raycasts and audible gunfire radius only.
    /// Never cheats, never sees through walls, aims with realistic reaction and tracking speed.
    /// </summary>
    public class BotController : MonoBehaviour
    {
        private CharacterEntity _entity;

        private BotState _state = BotState.Loot;
        private float _thinkTimer;
        private BotDifficulty _difficulty = BotDifficulty.Normal;
        private float _skillFactor = 0.65f;
        private float _reactionMin = 0.24f;
        private float _reactionMax = 0.38f;
        private float _jitterMax = 10f;
        private float _aimTrackSpeed = 10f;
        private float _tacticalChance = 0.45f;

        // Perception & Memory (fair, non-cheating)
        private CharacterEntity _visibleEnemy;
        private Vector2 _lastKnownEnemyPos;
        private float _lastSeenEnemyTime = -99f;
        private Vector2 _heardGunfirePos;
        private float _heardGunfireTime = -99f;
        private float _nextGrenadeAttemptTime;

        // Movement & Steering
        private Vector2 _moveTarget;
        private float _strafeSign = 1f;
        private float _strafeFlipTime;
        private Vector2 _smoothAimDir = Vector2.right;
        private float _aimNoiseSeed;
        private float _reactionReadyTime;
        private Vector2 _lastPosCheck;
        private float _stuckTimer;
        private float _lootScanTimer;
        private Vector2 _cachedCoverPos;
        private float _coverSearchCooldown;
        private Vector2 _prevVisibleEnemyPos;
        private Vector2 _observedEnemyVel;
        private CharacterEntity _lastTrackedEnemy;
        private float _nextTeamAlertTime;
        private Vector2 _cachedSteerInput;
        private Vector2 _cachedSteerResult;
        private float _steerNextRefreshTime;
        private float _healLosNextCheckTime;
        private bool _cachedInThreatLos;
        private Vector2 _cachedThreatPos;
        private float _breakPropUntilTime;
        private Vector2 _breakPropDir;
        private DestructibleProp _breakPropTarget;
        private Vector2 _buildingExitTarget;
        private float _buildingExitUntilTime;
        private float _nextExitScanTime;
        private float _coverSeekStartTime = -1f;
        private Vector2 _smoothedMoveDir;
        private float _steerPreferSign = 1f;
        private float _lootWaypointUntilTime;
        private float _zoneTargetUntilTime;
        private float _burstCycleTimer;
        private bool _burstFiring = true;

        public BotPersonality Personality { get; private set; } = BotPersonality.Confident;
        private Vector2 _campAnchor;
        private bool _hasCampAnchor;
        private float _nextDashTime;
        private float _nextKillstreakAttemptTime;
        private int _tdmLaneIndex = -1;
        private int _tdmLaneStep;
        private int _tdmLaneDir = 1;
        private int _tdmSpawnCycles;
        private int _domTargetZone = -1;
        private float _domZoneHoldUntil;

        private struct PersonalityProfile
        {
            public float fleeHpThreshold;
            public float healHpThreshold;
            public float thirdPartyMult;
            public float memoryBonus;
            public float rangeBias;
            public float rarityWeight;
            public float rushPushWeight;
            public bool prefersCamp;
            public bool stalkerWait;
            public bool earlyShield;
        }

        private static PersonalityProfile GetProfile(BotPersonality p)
        {
            return p switch
            {
                BotPersonality.Coward => new PersonalityProfile { fleeHpThreshold = 68f, healHpThreshold = 86f, thirdPartyMult = 0.08f, memoryBonus = -0.8f, rangeBias = 6.0f, rarityWeight = 1.0f, rushPushWeight = 0.35f },
                BotPersonality.Camper => new PersonalityProfile { fleeHpThreshold = 48f, healHpThreshold = 82f, thirdPartyMult = 0.18f, memoryBonus = 0.5f, rangeBias = 2.5f, rarityWeight = 1.0f, rushPushWeight = 0.30f, prefersCamp = true },
                BotPersonality.Rusher => new PersonalityProfile { fleeHpThreshold = 18f, healHpThreshold = 52f, thirdPartyMult = 1.25f, memoryBonus = 2.2f, rangeBias = -5.5f, rarityWeight = 1.0f, rushPushWeight = 1.45f },
                BotPersonality.Confident => new PersonalityProfile { fleeHpThreshold = 26f, healHpThreshold = 65f, thirdPartyMult = 1.35f, memoryBonus = 3.0f, rangeBias = -2.2f, rarityWeight = 1.1f, rushPushWeight = 1.20f },
                BotPersonality.Proud => new PersonalityProfile { fleeHpThreshold = 12f, healHpThreshold = 58f, thirdPartyMult = 1.05f, memoryBonus = 2.0f, rangeBias = -1.0f, rarityWeight = 1.6f, rushPushWeight = 1.05f },
                BotPersonality.Prepared => new PersonalityProfile { fleeHpThreshold = 45f, healHpThreshold = 90f, thirdPartyMult = 0.70f, memoryBonus = 1.0f, rangeBias = 0.5f, rarityWeight = 1.25f, rushPushWeight = 0.85f, earlyShield = true },
                BotPersonality.Stalker => new PersonalityProfile { fleeHpThreshold = 38f, healHpThreshold = 75f, thirdPartyMult = 1.40f, memoryBonus = 5.5f, rangeBias = -1.5f, rarityWeight = 1.0f, rushPushWeight = 1.0f, stalkerWait = true },
                BotPersonality.ThirdPartyLover => new PersonalityProfile { fleeHpThreshold = 35f, healHpThreshold = 72f, thirdPartyMult = 2.25f, memoryBonus = 2.5f, rangeBias = -1.8f, rarityWeight = 1.0f, rushPushWeight = 1.20f },
                BotPersonality.CloseRangeAce => new PersonalityProfile { fleeHpThreshold = 25f, healHpThreshold = 68f, thirdPartyMult = 1.20f, memoryBonus = 2.0f, rangeBias = -6.5f, rarityWeight = 1.15f, rushPushWeight = 1.40f },
                BotPersonality.MidRangeAce => new PersonalityProfile { fleeHpThreshold = 34f, healHpThreshold = 76f, thirdPartyMult = 1.10f, memoryBonus = 2.0f, rangeBias = 0.0f, rarityWeight = 1.20f, rushPushWeight = 1.0f },
                BotPersonality.LongRangeAce => new PersonalityProfile { fleeHpThreshold = 54f, healHpThreshold = 82f, thirdPartyMult = 0.85f, memoryBonus = 3.0f, rangeBias = 8.5f, rarityWeight = 1.20f, rushPushWeight = 0.55f },
                _ => new PersonalityProfile { fleeHpThreshold = 40f, healHpThreshold = 75f, thirdPartyMult = 1.0f, memoryBonus = 0f, rangeBias = 0f, rarityWeight = 1.0f, rushPushWeight = 1.0f }
            };
        }

        public static string GetPersonalityLabel(BotPersonality p)
        {
            return p switch
            {
                BotPersonality.Coward => "Feigling",
                BotPersonality.Camper => "Camper",
                BotPersonality.Rusher => "Rusher",
                BotPersonality.Confident => "Confident",
                BotPersonality.Proud => "Stolz",
                BotPersonality.Prepared => "Vorbereitet",
                BotPersonality.Stalker => "Stalker",
                BotPersonality.ThirdPartyLover => "3rd-Party",
                BotPersonality.CloseRangeAce => "Nahkampf-Ass",
                BotPersonality.MidRangeAce => "Mid-Ass",
                BotPersonality.LongRangeAce => "Sniper-Ass",
                _ => ""
            };
        }

        private static BotPersonality RollRandomPersonality()
        {
            // ~12% chance for a rare Range-Ace specialist, otherwise one of the 8 core archetypes
            float aceRoll = Random.value;
            if (aceRoll < 0.04f) return BotPersonality.CloseRangeAce;
            if (aceRoll < 0.08f) return BotPersonality.MidRangeAce;
            if (aceRoll < 0.12f) return BotPersonality.LongRangeAce;
            return (BotPersonality)Random.Range(0, 8);
        }

        private readonly RaycastHit2D[] _rayHits = new RaycastHit2D[16];
        private readonly Collider2D[] _overlapBuffer = new Collider2D[32];
        private ContactFilter2D _losFilter;
        private ContactFilter2D _solidFilter;
        private ContactFilter2D _allFilter;

        private const float NormalForwardRange = 16.5f;
        private const float ScopedForwardRange = 21.5f;
        private const float PeripheralRange = 5.5f;
        private const float ForwardFovHalfAngle = 67.5f; // 135 degree forward cone
        private const float ScopedFovHalfAngle = 27.5f;  // 55 degree scoped cone

        private void Awake()
        {
            _entity = GetComponent<CharacterEntity>();
            _aimNoiseSeed = Random.Range(0f, 100f);
            _strafeSign = Random.value < 0.5f ? 1f : -1f;
            _moveTarget = transform.position;
            _lastPosCheck = transform.position;

            int ignorePickupMask = ~(1 << GameLayers.PickupLayer);

            _losFilter = new ContactFilter2D();
            _losFilter.SetLayerMask(ignorePickupMask);
            _losFilter.useTriggers = true;

            _solidFilter = new ContactFilter2D();
            _solidFilter.SetLayerMask(ignorePickupMask);
            _solidFilter.useTriggers = false;

            _allFilter = new ContactFilter2D();
            _allFilter.NoFilter();
            _allFilter.useTriggers = true;

            SetDifficulty(BotDifficulty.Normal);
            Personality = RollRandomPersonality();
        }

        public void SetDifficulty(BotDifficulty difficulty)
        {
            _difficulty = difficulty;
            switch (difficulty)
            {
                case BotDifficulty.Entspannt:
                    _skillFactor = Random.Range(0.15f, 0.30f);
                    _reactionMin = 0.78f;
                    _reactionMax = 1.20f;
                    _jitterMax = 34f;
                    _aimTrackSpeed = Random.Range(3.0f, 4.4f);
                    _tacticalChance = 0.05f;
                    break;
                case BotDifficulty.Normal:
                    _skillFactor = Random.Range(0.50f, 0.70f);
                    _reactionMin = 0.32f;
                    _reactionMax = 0.50f;
                    _jitterMax = 13.5f;
                    _aimTrackSpeed = Random.Range(7.2f, 9.6f);
                    _tacticalChance = 0.40f;
                    break;
                case BotDifficulty.Schwitzer:
                    _skillFactor = Random.Range(0.84f, 0.95f);
                    _reactionMin = 0.15f;
                    _reactionMax = 0.24f;
                    _jitterMax = 5.0f;
                    _aimTrackSpeed = Random.Range(13.0f, 16.5f);
                    _tacticalChance = 0.84f;
                    break;
                case BotDifficulty.Pro:
                    _skillFactor = Random.Range(0.95f, 1.0f);
                    _reactionMin = 0.08f;
                    _reactionMax = 0.14f;
                    _jitterMax = 1.8f;
                    _aimTrackSpeed = Random.Range(18.5f, 23.0f);
                    _tacticalChance = 0.96f;
                    break;
            }
        }

        private Vector2 ComputeTacticalZoneTarget(StormZoneController zone)
        {
            if (zone == null) return Vector2.zero;
            float r = Mathf.Max(2f, zone.TargetRadius);
            if (_difficulty == BotDifficulty.Entspannt)
                return zone.TargetCenter + Random.insideUnitCircle * (r * 0.35f);
            if (_difficulty == BotDifficulty.Normal)
                return zone.TargetCenter + Random.insideUnitCircle * (r * 0.50f);

            // Schwitzer & Pro: Persönlichkeits- und lageabhängiges Positioning
            Vector2 fromCenter = ((Vector2)transform.position - zone.TargetCenter);
            Vector2 dir = fromCenter.sqrMagnitude > 0.1f ? fromCenter.normalized : Random.insideUnitCircle.normalized;
            if (Personality == BotPersonality.Coward || Personality == BotPersonality.Camper || Personality == BotPersonality.ThirdPartyLover)
            {
                // Edge-Play / Gatekeeping am Zonenrand
                Vector2 perp = new Vector2(-dir.y, dir.x) * Random.Range(-0.4f, 0.4f);
                return zone.TargetCenter + (dir + perp).normalized * (r * Random.Range(0.70f, 0.84f));
            }
            // Power-Positioning Richtung Innenring
            return zone.TargetCenter + Random.insideUnitCircle * (r * 0.38f);
        }

        public void ResetAfterRespawn()
        {
            _state = BotState.Loot;
            _visibleEnemy = null;
            _lastTrackedEnemy = null;
            _lastSeenEnemyTime = -99f;
            _heardGunfireTime = -99f;
            _moveTarget = transform.position;
            _lastPosCheck = transform.position;
            _stuckTimer = 0f;
            _breakPropUntilTime = 0f;
            _breakPropTarget = null;
            _buildingExitUntilTime = 0f;
            _coverSeekStartTime = -1f;
            _hasCampAnchor = false;
            _lootWaypointUntilTime = 0f;
            _zoneTargetUntilTime = 0f;
            _thinkTimer = 0f;
            _smoothedMoveDir = Vector2.zero;
            _tdmLaneIndex = -1;
            _tdmSpawnCycles++;
            _domTargetZone = -1;
            _domZoneHoldUntil = 0f;
        }

        private void Update()
        {
            if (_entity == null || !_entity.IsAlive) return;
            var gm = GameManager.Instance;
            if (gm == null || (gm.State != GameState.Playing && gm.State != GameState.Defeat)) return;
            if (!gm.IsLobbyDemo && gm.NetSession != null && gm.NetSession.Role == NetSessionRole.Client) return;

            if (_entity.IsDowned)
            {
                // Crawl slowly toward nearest alive teammate
                var mate = FindNearestTeammate(wantDowned: false, maxDist: 45f);
                Vector2 crawlDir = mate != null ? ((Vector2)mate.transform.position - (Vector2)transform.position).normalized : Vector2.zero;
                _entity.Move(crawlDir, false);
                return;
            }

            _thinkTimer -= Time.deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = _difficulty == BotDifficulty.Pro
                    ? Random.Range(0.10f, 0.16f)
                    : Random.Range(0.18f, 0.30f);
                PerceiveWorld();
                DecideState();
            }

            if (_visibleEnemy != null && _visibleEnemy.IsAlive)
            {
                if (_lastTrackedEnemy == _visibleEnemy && Time.deltaTime > 0.0001f)
                {
                    Vector2 curPos = _visibleEnemy.transform.position;
                    Vector2 instantVel = (curPos - _prevVisibleEnemyPos) / Time.deltaTime;
                    _observedEnemyVel = Vector2.Lerp(_observedEnemyVel, Vector2.ClampMagnitude(instantVel, 10f), Time.deltaTime * 12f);
                    _prevVisibleEnemyPos = curPos;
                }
                else
                {
                    _lastTrackedEnemy = _visibleEnemy;
                    _prevVisibleEnemyPos = _visibleEnemy.transform.position;
                    _observedEnemyVel = Vector2.zero;
                }
            }
            else
            {
                _lastTrackedEnemy = null;
                _observedEnemyVel = Vector2.zero;
            }

            if (gm.IsTdmMode && _entity.HasReadyKillstreak && Time.time >= _nextKillstreakAttemptTime)
            {
                _nextKillstreakAttemptTime = Time.time + Random.Range(0.8f, 1.8f);
                TryUseReadyTdmKillstreak();
            }

            ExecuteBehavior();
        }

        private void TryUseReadyTdmKillstreak()
        {
            if (_entity == null || !_entity.IsAlive || _entity.IsDropping || _entity.IsDowned || !_entity.HasReadyKillstreak)
                return;

            var streak = _entity.ReadyKillstreaks[0];
            Vector2 targetPos = (Vector2)transform.position + _entity.AimDirection.normalized * 10f;
            bool shouldTrigger = false;

            switch (streak)
            {
                case TdmKillstreakType.ReconUav:
                    shouldTrigger = true;
                    break;
                case TdmKillstreakType.CarePackage:
                    shouldTrigger = _visibleEnemy == null;
                    break;
                case TdmKillstreakType.CombatOverdrive:
                    shouldTrigger = _visibleEnemy != null || (_entity.Health + _entity.Shield) < 135f;
                    break;
                case TdmKillstreakType.MortarAirstrike:
                case TdmKillstreakType.OrbitalStrike:
                    if (_visibleEnemy != null && _visibleEnemy.IsAlive)
                    {
                        targetPos = _visibleEnemy.transform.position;
                        shouldTrigger = true;
                    }
                    else if (Time.time - _lastSeenEnemyTime < 3.5f)
                    {
                        targetPos = _lastKnownEnemyPos;
                        shouldTrigger = true;
                    }
                    break;
            }

            if (shouldTrigger)
                _entity.TryUseSpecificKillstreak(streak, targetPos);
        }

        public void OnHearGunfire(Vector2 soundPos)
        {
            if (!_entity.IsAlive) return;
            _heardGunfirePos = soundPos;
            _heardGunfireTime = Time.time;
        }

        public void OnTeamAlert(Vector2 enemyPos)
        {
            if (!_entity.IsAlive) return;
            if (_visibleEnemy == null)
            {
                _lastKnownEnemyPos = enemyPos;
                _lastSeenEnemyTime = Time.time;
                _heardGunfirePos = enemyPos;
                _heardGunfireTime = Time.time;
            }
        }

        public void OnSquadPing(Vector2 pingPos, bool isEnemy)
        {
            if (!_entity.IsAlive) return;
            if (isEnemy)
            {
                _lastKnownEnemyPos = pingPos;
                _lastSeenEnemyTime = Time.time;
                _heardGunfirePos = pingPos;
                _heardGunfireTime = Time.time;
            }
            else if (_visibleEnemy == null)
            {
                _moveTarget = pingPos;
                _thinkTimer = 0f;
            }
        }

        public void OnDamagedBy(CharacterEntity attacker)
        {
            if (!_entity.IsAlive || attacker == null || !attacker.IsAlive || _entity.IsSameTeam(attacker)) return;
            _lastKnownEnemyPos = attacker.transform.position;
            _lastSeenEnemyTime = Time.time;
            _heardGunfirePos = attacker.transform.position;
            _heardGunfireTime = Time.time;
            if (Time.time > _nextTeamAlertTime)
            {
                _nextTeamAlertTime = Time.time + 1.2f;
                GameManager.Instance?.NotifyTeamAlert(_entity, attacker.transform.position);
            }

            // Turn toward the attacker if not already fighting someone in front
            if (_visibleEnemy == null)
            {
                Vector2 dirToAttacker = ((Vector2)attacker.transform.position - (Vector2)transform.position).normalized;
                if (dirToAttacker.sqrMagnitude > 0.01f)
                {
                    _smoothAimDir = dirToAttacker;
                    _entity.AimDirection = dirToAttacker;
                    _reactionReadyTime = Time.time + Random.Range(_reactionMin, _reactionMax);
                }
            }
        }

        private void PerceiveWorld()
        {
            CharacterEntity previousTarget = _visibleEnemy;
            _visibleEnemy = null;

            var activeWeapon = GetActiveWeaponDef();
            bool hasOptic = activeWeapon != null && (activeWeapon.category == WeaponCategory.SniperRifle || activeWeapon.category == WeaponCategory.DMR);
            float maxCheckRange = hasOptic ? ScopedForwardRange : NormalForwardRange;
            float bestDist = maxCheckRange;

            var all = GameManager.Instance.AllCombatants;
            Vector2 myPos = transform.position;
            Vector2 lookDir = _entity.AimDirection.sqrMagnitude > 0.01f ? _entity.AimDirection.normalized : Vector2.right;

            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == null || other == _entity || !other.IsAlive || _entity.IsSameTeam(other)) continue;

                Vector2 delta = (Vector2)other.transform.position - myPos;
                float dist = delta.magnitude;
                if (dist > bestDist) continue;
                if (other.IsHiddenInBush(myPos)) continue;

                // Directional Field-of-View check (no 360-degree omniscience at long range!)
                if (dist > PeripheralRange)
                {
                    float angle = Vector2.Angle(lookDir, delta / dist);
                    bool inNormalCone = dist <= NormalForwardRange && angle <= ForwardFovHalfAngle;
                    bool inScopedCone = hasOptic && dist <= ScopedForwardRange && angle <= ScopedFovHalfAngle;
                    if (!inNormalCone && !inScopedCone) continue;
                }

                // Strictly obey Line-of-Sight (Walls, Obstacles, Smoke Clouds, Deployable Shields)
                if (HasLineOfSight(myPos, other.transform.position))
                {
                    bestDist = dist;
                    _visibleEnemy = other;
                }
            }

            if (_visibleEnemy != null)
            {
                _lastKnownEnemyPos = _visibleEnemy.transform.position;
                _lastSeenEnemyTime = Time.time;
                if (Time.time > _nextTeamAlertTime)
                {
                    _nextTeamAlertTime = Time.time + 1.2f;
                    GameManager.Instance?.NotifyTeamAlert(_entity, _lastKnownEnemyPos);
                }
                if (previousTarget != _visibleEnemy)
                {
                    // Human reaction delay before first shot (scaled by difficulty, never instant aimbot)
                    _reactionReadyTime = Time.time + Random.Range(_reactionMin, _reactionMax);
                }
            }
        }

        private bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            Vector2 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.25f) return true;

            int hitCount = Physics2D.Raycast(from, dir / dist, _losFilter, _rayHits, dist);
            for (int i = 0; i < hitCount; i++)
            {
                var h = _rayHits[i];
                if (h.collider == null) continue;
                if (h.collider.gameObject == gameObject) continue;
                if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                    return false;
            }
            return true;
        }

        private bool IsInEnemyLineOfSight(out Vector2 threatPos)
        {
            Vector2 myPos = transform.position;
            if (_visibleEnemy != null && _visibleEnemy.IsAlive)
            {
                threatPos = _visibleEnemy.transform.position;
                if (HasLineOfSight(myPos, threatPos))
                    return true;
            }

            // Also check recent threat position briefly so turning away doesn't immediately start an unsafe open-field heal
            if (_difficulty != BotDifficulty.Entspannt && Time.time - _lastSeenEnemyTime < 2.4f)
            {
                float distSq = (_lastKnownEnemyPos - myPos).sqrMagnitude;
                if (distSq < 20f * 20f && HasLineOfSight(myPos, _lastKnownEnemyPos))
                {
                    threatPos = _lastKnownEnemyPos;
                    return true;
                }
            }

            threatPos = Vector2.zero;
            return false;
        }

        private bool TryFindCoverPosition(Vector2 threatPos, out Vector2 coverPos)
        {
            Vector2 myPos = transform.position;
            int count = Physics2D.OverlapCircle(myPos, 11f, _solidFilter, _overlapBuffer);
            float bestScore = float.MaxValue;
            Vector2 bestPos = Vector2.zero;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null || col.isTrigger || col.gameObject == gameObject) continue;
                if (!col.CompareTag("Wall") && !col.CompareTag("Obstacle")) continue;

                Vector2 colCenter = col.bounds.center;
                Vector2 fromThreat = (colCenter - threatPos);
                if (fromThreat.sqrMagnitude < 0.1f) continue;

                float offset = Mathf.Max(col.bounds.extents.x, col.bounds.extents.y) + 1.05f;
                Vector2 candidate = colCenter + fromThreat.normalized * offset;

                if (!HasLineOfSight(candidate, threatPos))
                {
                    float d = (candidate - myPos).sqrMagnitude;
                    if (d < bestScore)
                    {
                        bestScore = d;
                        bestPos = candidate;
                        found = true;
                    }
                }
            }

            coverPos = bestPos;
            return found;
        }

        private void DecideState()
        {
            var zone = GameManager.Instance.StormZone;
            bool inStorm = zone != null && !zone.IsInsideSafeZone(transform.position);
            bool urgentRotate = zone != null && !zone.IsInsideNextZone(transform.position) && (zone.IsShrinking || zone.PhaseTimer < 14f);

            var prof = GetProfile(Personality);
            bool hasUsableWeapon = HasWeaponInInventory();
            bool hasUsableHeal = HasHealInInventory();
            bool outOfCombat = _visibleEnemy == null && (Time.time - _lastSeenEnemyTime > 2.2f);
            float ehp = _entity.Health + _entity.Shield;
            bool lowHpNeedsCrystalOrHeal = _entity.Health < prof.fleeHpThreshold
                || (_entity.Health < 55f && ehp < 110f)
                || (_entity.Shield < 25f && _entity.Health < prof.healHpThreshold);
            bool needsHeal = hasUsableHeal && (
                lowHpNeedsCrystalOrHeal ||
                (outOfCombat && (_entity.Health < 98f || _entity.Shield < 95f))
            );

            if (inStorm)
            {
                if (_entity.IsHealing && _difficulty != BotDifficulty.Entspannt)
                    _entity.CancelActiveAction();
                _coverSeekStartTime = -1f;
                _state = BotState.RotateToZone;
                if (Time.time >= _zoneTargetUntilTime || Vector2.Distance(transform.position, _moveTarget) < 2.5f)
                {
                    _moveTarget = ComputeTacticalZoneTarget(zone);
                    _zoneTargetUntilTime = Time.time + 3.2f;
                }
                return;
            }

            bool lowEhpRetreat = _entity.Health < prof.fleeHpThreshold || (_entity.Health < 45f && ehp < 75f) || (ehp < 65f && _difficulty != BotDifficulty.Entspannt);
            if (needsHeal && (_visibleEnemy == null || lowEhpRetreat))
            {
                if (_state != BotState.SeekCoverAndHeal)
                    _coverSeekStartTime = Time.time;
                _state = BotState.SeekCoverAndHeal;
                return;
            }
            _coverSeekStartTime = -1f;

            if (urgentRotate && _visibleEnemy == null)
            {
                _state = BotState.RotateToZone;
                if (Time.time >= _zoneTargetUntilTime || Vector2.Distance(transform.position, _moveTarget) < 2.5f)
                {
                    _moveTarget = ComputeTacticalZoneTarget(zone);
                    _zoneTargetUntilTime = Time.time + 3.2f;
                }
                return;
            }

            if (_visibleEnemy != null)
            {
                float enemyDist = Vector2.Distance(transform.position, _visibleEnemy.transform.position);
                if (hasUsableWeapon)
                {
                    _state = BotState.Combat;
                    SelectBestWeaponForDistance(enemyDist);
                    return;
                }
                // Only use fists in an extreme close-range emergency!
                int emptySlot = FindEmptySlot();
                if (enemyDist < 2.3f && emptySlot >= 0)
                {
                    _state = BotState.Combat;
                    _entity.Inventory.SelectSlot(emptySlot);
                    return;
                }
                // Otherwise don't charge with a knife: loot a real gun or evade!
                _state = BotState.Loot;
                PickLootOrExploreTarget();
                return;
            }

            // Recent enemy memory -> peek or flush out with grenade (Pro/Schwitzer/Normal + Stalker/Confident)
            float memTime = Mathf.Max(0.6f, (_difficulty == BotDifficulty.Pro ? 6.5f : (_difficulty == BotDifficulty.Schwitzer ? 4.8f : (_difficulty == BotDifficulty.Normal ? 2.8f : 1.0f))) + prof.memoryBonus);
            if (Time.time - _lastSeenEnemyTime < memTime && hasUsableWeapon && _entity.Health > prof.fleeHpThreshold)
            {
                _state = BotState.Combat;
                _moveTarget = _lastKnownEnemyPos;
                return;
            }

            // Investigate nearby gunfire (in TDM keep local to corridor so Nord/Süd bots don't abandon lanes for Mitte)
            var gmInst = GameManager.Instance;
            bool inTdm = gmInst != null && gmInst.IsTdmMode;
            float baseThirdParty = _difficulty == BotDifficulty.Pro ? 0.95f : (_difficulty == BotDifficulty.Schwitzer ? 0.82f : (_difficulty == BotDifficulty.Normal ? 0.45f : 0.08f));
            float thirdPartyChance = Mathf.Clamp01(baseThirdParty * prof.thirdPartyMult);
            float maxSoundDistSq = inTdm ? (15.5f * 15.5f) : float.MaxValue;
            if (hasUsableWeapon && Time.time - _heardGunfireTime < 5.0f && _entity.Health >= prof.fleeHpThreshold
                && ((Vector2)transform.position - _heardGunfirePos).sqrMagnitude <= maxSoundDistSq
                && Random.value < thirdPartyChance)
            {
                _state = BotState.InvestigateSound;
                _moveTarget = _heardGunfirePos;
                return;
            }

            // Camper holds a spot inside safe zone once armed
            if (prof.prefersCamp && hasUsableWeapon && (zone == null || zone.IsInsideNextZone(transform.position)))
            {
                if (!_hasCampAnchor || (zone != null && !zone.IsInsideNextZone(_campAnchor)))
                {
                    _campAnchor = transform.position;
                    _hasCampAnchor = true;
                }
                if (Vector2.Distance(transform.position, _campAnchor) < 16f)
                {
                    _state = BotState.Loot;
                    _moveTarget = _campAnchor;
                    return;
                }
            }

            // Revive downed teammate if safe (no visible enemy)
            if (_visibleEnemy == null)
            {
                var downedMate = FindNearestTeammate(wantDowned: true, maxDist: 35f);
                if (downedMate != null)
                {
                    float d = Vector2.Distance(transform.position, downedMate.transform.position);
                    if (d <= 2.0f)
                    {
                        _entity.Move(Vector2.zero, false);
                        downedMate.AddReviveProgress(Time.deltaTime / 3.5f);
                        return;
                    }
                    _state = BotState.RotateToZone;
                    _moveTarget = downedMate.transform.position;
                    return;
                }
            }

            // Support nearby teammates in combat before roaming/looting (tighter in TDM so flanks stay spread)
            if (hasUsableWeapon && _visibleEnemy == null && gmInst != null)
            {
                float maxSupportDist = inTdm ? 15f : 30f;
                var all = gmInst.AllCombatants;
                for (int i = 0; i < all.Count; i++)
                {
                    var mate = all[i];
                    if (mate == null || mate == _entity || !mate.IsAlive || !_entity.IsSameTeam(mate)) continue;
                    if (Vector2.Distance(transform.position, mate.transform.position) > maxSupportDist) continue;
                    if (mate.Bot != null && mate.Bot._visibleEnemy != null && mate.Bot._visibleEnemy.IsAlive)
                    {
                        _state = BotState.RotateToZone;
                        _moveTarget = mate.Bot._visibleEnemy.transform.position;
                        return;
                    }
                }
            }

            // Follow the Leader (player's AI teammates stay in formation around the human player in BR team modes)
            var leader = GameManager.Instance.LocalPlayer;
            if (!GameManager.Instance.IsTdmMode && leader != null && leader.IsAlive && _entity.IsSameTeam(leader))
            {
                float distToLeader = Vector2.Distance(transform.position, leader.transform.position);
                if (distToLeader > 9.5f)
                {
                    _state = BotState.RotateToZone;
                    _moveTarget = (Vector2)leader.transform.position + new Vector2(Mathf.Cos(_aimNoiseSeed), Mathf.Sin(_aimNoiseSeed)) * 3.4f;
                    return;
                }
            }

            _state = BotState.Loot;
            PickLootOrExploreTarget();
        }

        private void ExecuteBehavior()
        {
            Vector2 myPos = transform.position;
            Vector2 desiredMove = Vector2.zero;
            bool sprint = false;

            if (Time.time > _strafeFlipTime)
            {
                _strafeFlipTime = _difficulty switch
                {
                    BotDifficulty.Entspannt => Time.time + Random.Range(2.2f, 4.0f),
                    BotDifficulty.Normal => Time.time + Random.Range(1.4f, 2.5f),
                    BotDifficulty.Schwitzer => Time.time + Random.Range(0.85f, 1.45f),
                    _ => Time.time + Random.Range(0.55f, 1.10f)
                };
                _strafeSign = -_strafeSign;
            }

            // Clumsy burst-fire pauses for lower difficulties (makes Entspannt genuinely noob-friendly)
            _burstCycleTimer -= Time.deltaTime;
            if (_burstCycleTimer <= 0f)
            {
                if (_difficulty == BotDifficulty.Entspannt)
                {
                    _burstFiring = !_burstFiring;
                    _burstCycleTimer = _burstFiring ? Random.Range(0.32f, 0.55f) : Random.Range(0.55f, 0.95f);
                }
                else if (_difficulty == BotDifficulty.Normal)
                {
                    _burstFiring = !_burstFiring;
                    _burstCycleTimer = _burstFiring ? Random.Range(0.85f, 1.40f) : Random.Range(0.18f, 0.34f);
                }
                else
                {
                    _burstFiring = true;
                    _burstCycleTimer = 1.0f;
                }
            }

            switch (_state)
            {
                case BotState.Loot:
                case BotState.RotateToZone:
                case BotState.InvestigateSound:
                    _lootScanTimer -= Time.deltaTime;
                    if (_lootScanTimer <= 0f)
                    {
                        _lootScanTimer = 0.20f;
                        TryInteractNearbyLoot();
                    }
                    Vector2 navGoal = _moveTarget;
                    UpdateBuildingExitAssist(myPos, ref navGoal);
                    Vector2 toTarget = navGoal - myPos;
                    if (toTarget.magnitude > 0.7f)
                    {
                        desiredMove = SteerAroundObstacles(toTarget.normalized);
                        bool enemyClose = _difficulty == BotDifficulty.Pro && _visibleEnemy != null && Vector2.Distance(myPos, _visibleEnemy.transform.position) < 16f;
                        sprint = _state == BotState.RotateToZone && !enemyClose;
                    }
                    else if (_state == BotState.Loot)
                    {
                        PickLootOrExploreTarget();
                    }

                    if (desiredMove.sqrMagnitude > 0.01f)
                        SmoothAimToward(desiredMove, 8f);
                    _entity.HandleTrigger(false, false);
                    break;

                case BotState.SeekCoverAndHeal:
                    if (Time.time >= _healLosNextCheckTime)
                    {
                        _healLosNextCheckTime = Time.time + 0.12f;
                        _cachedThreatPos = Vector2.zero;
                        _cachedInThreatLos = false;
                        if (_difficulty != BotDifficulty.Entspannt)
                        {
                            _cachedInThreatLos = IsInEnemyLineOfSight(out _cachedThreatPos);
                        }
                        else if (_visibleEnemy != null && HasLineOfSight(myPos, _visibleEnemy.transform.position))
                        {
                            _cachedThreatPos = _visibleEnemy.transform.position;
                            _cachedInThreatLos = true;
                        }
                    }
                    Vector2 threatPos = _cachedThreatPos;
                    bool inThreatLos = _cachedInThreatLos;
                    bool coverTimedOut = _visibleEnemy == null && _coverSeekStartTime > 0f && (Time.time - _coverSeekStartTime > 1.85f);

                    if (inThreatLos && !coverTimedOut)
                    {
                        // Never keep healing while actively exposed to a visible/immediate enemy!
                        if (_entity.IsHealing && (_visibleEnemy != null || Time.time - _lastSeenEnemyTime < 1.6f))
                            _entity.CancelActiveAction();

                        // Deploy shield if carrying one and taking fire!
                        if (Random.value < _tacticalChance && TrySelectPlaceableShield())
                        {
                            SmoothAimToward(threatPos - myPos, 16f);
                            _entity.HandleTrigger(true, true);
                            return;
                        }

                        if (_difficulty != BotDifficulty.Entspannt)
                        {
                            if (Time.time > _coverSearchCooldown)
                            {
                                _coverSearchCooldown = Time.time + 0.45f;
                                if (!TryFindCoverPosition(threatPos, out _cachedCoverPos))
                                    _cachedCoverPos = myPos + (myPos - threatPos).normalized * 8f;
                            }
                            Vector2 coverGoal = _cachedCoverPos;
                            UpdateBuildingExitAssist(myPos, ref coverGoal);
                            Vector2 toCover = coverGoal - myPos;
                            if (toCover.sqrMagnitude > 0.35f)
                            {
                                desiredMove = SteerAroundObstacles(toCover.normalized);
                                sprint = true;
                            }
                        }
                        else
                        {
                            Vector2 away = (myPos - threatPos).normalized;
                            desiredMove = SteerAroundObstacles(away);
                            sprint = true;
                        }
                    }
                    else
                    {
                        if (!_entity.IsHealing)
                        {
                            if (SelectBestHealSlot())
                                _entity.TryStartHeal();
                        }
                        // Slowly strafe / drift behind nearby cover or away from last threat while applying heal/crystal
                        if (_entity.IsHealing)
                        {
                            if (threatPos.sqrMagnitude > 0.01f)
                                desiredMove = SteerAroundObstacles((myPos - threatPos).normalized) * 0.45f;
                            else if (Time.time - _lastSeenEnemyTime < 5f)
                                desiredMove = SteerAroundObstacles((myPos - _lastKnownEnemyPos).normalized) * 0.35f;
                        }
                    }
                    break;

                case BotState.Combat:
                    if (_visibleEnemy != null)
                    {
                        var w = GetActiveWeaponDef();
                        Vector2 enemyPos = _visibleEnemy.transform.position;
                        float dist = Vector2.Distance(myPos, enemyPos);

                        // Schwitzer (55%) & Pro (100%) lead projectiles based on observed enemy velocity
                        Vector2 aimPoint = enemyPos;
                        if ((_difficulty == BotDifficulty.Pro || _difficulty == BotDifficulty.Schwitzer) && w != null && w.projectileSpeed > 5f && dist > 2.5f)
                        {
                            float leadMult = _difficulty == BotDifficulty.Pro ? 1.0f : 0.55f;
                            float leadTime = Mathf.Clamp(dist / w.projectileSpeed, 0f, 0.55f) * leadMult;
                            aimPoint += _observedEnemyVel * leadTime;
                        }

                        Vector2 toEnemy = aimPoint - myPos;
                        Vector2 dirToEnemy = toEnemy / Mathf.Max(0.01f, toEnemy.magnitude);

                        // Humanized aim tracking + subtle slow drift (zero twitchy aimbot)
                        float noiseFreq = _difficulty == BotDifficulty.Entspannt ? 0.85f : 1.15f;
                        float jitter = (Mathf.PerlinNoise(Time.time * noiseFreq, _aimNoiseSeed) - 0.5f) * _jitterMax;
                        Vector2 noisyDir = Quaternion.Euler(0, 0, jitter) * dirToEnemy;
                        SmoothAimToward(noisyDir, _aimTrackSpeed);

                        // Swap to a loaded secondary weapon instead of reloading in close-quarters combat!
                        var activeSlot = _entity.Inventory.ActiveSlot;
                        if ((_difficulty == BotDifficulty.Schwitzer || _difficulty == BotDifficulty.Pro || (_difficulty == BotDifficulty.Normal && Random.value < 0.45f)) &&
                            activeSlot.itemType == SlotItemType.Weapon && activeSlot.ammoInMag <= 0 && !_entity.IsReloading)
                        {
                            SelectBestWeaponForDistance(dist);
                        }

                        // Movement: keep preferred weapon range + personality bias + strafe (Pro seeks cover when reloading!)
                        var profC = GetProfile(Personality);
                        float prefMin = 4f, prefMax = 14f;
                        if (w != null) { prefMin = w.botPreferredMinRange; prefMax = w.botPreferredMaxRange; }
                        prefMin = Mathf.Max(1.8f, prefMin + profC.rangeBias);
                        prefMax = Mathf.Max(prefMin + 2.5f, prefMax + profC.rangeBias);

                        // Prepared personality deploys shield early on contact
                        if (profC.earlyShield && dist > 4f && dist < 18f && TrySelectPlaceableShield())
                        {
                            SmoothAimToward(dirToEnemy, 16f);
                            _entity.HandleTrigger(true, true);
                            return;
                        }

                        // Rusher, Coward & Pro use Dash tactically in combat
                        if (Time.time >= _nextDashTime && _difficulty != BotDifficulty.Entspannt)
                        {
                            if (Personality == BotPersonality.Rusher && dist > 6f)
                            {
                                _nextDashTime = Time.time + 3.2f;
                                _entity.TriggerDash(dirToEnemy);
                            }
                            else if ((Personality == BotPersonality.Coward || _difficulty == BotDifficulty.Pro) && _entity.Health < 55f)
                            {
                                _nextDashTime = Time.time + 3.2f;
                                Vector2 dodgeDir = _difficulty == BotDifficulty.Pro
                                    ? (new Vector2(-dirToEnemy.y, dirToEnemy.x) * _strafeSign - dirToEnemy * 0.5f).normalized
                                    : -dirToEnemy;
                                _entity.TriggerDash(dodgeDir);
                            }
                        }

                        Vector2 strafe = new Vector2(-dirToEnemy.y, dirToEnemy.x) * _strafeSign;
                        Vector2 radial = _entity.IsReloading && _difficulty != BotDifficulty.Entspannt
                            ? -dirToEnemy * 0.85f
                            : (dist < prefMin ? -dirToEnemy : (dist > prefMax ? dirToEnemy * profC.rushPushWeight : Vector2.zero));

                        bool shouldSeekCombatCover = (_difficulty == BotDifficulty.Pro || _difficulty == BotDifficulty.Schwitzer)
                            && (_entity.IsReloading || (_difficulty == BotDifficulty.Pro && _entity.Health < 45f));

                        if (shouldSeekCombatCover)
                        {
                            if (Time.time > _coverSearchCooldown)
                            {
                                _coverSearchCooldown = Time.time + 0.40f;
                                if (!TryFindCoverPosition(enemyPos, out _cachedCoverPos))
                                    _cachedCoverPos = myPos - dirToEnemy * 6f;
                            }
                            Vector2 toReloadCover = _cachedCoverPos - myPos;
                            desiredMove = toReloadCover.sqrMagnitude > 0.25f
                                ? SteerAroundObstacles(toReloadCover.normalized)
                                : SteerAroundObstacles((radial * 0.7f + strafe * 0.90f).normalized);
                            sprint = true;
                        }
                        else
                        {
                            float strafeWeight = _difficulty switch
                            {
                                BotDifficulty.Entspannt => 0.14f,
                                BotDifficulty.Normal => 0.55f,
                                BotDifficulty.Schwitzer => 0.88f,
                                _ => 0.94f
                            };
                            float combatSpeedScale = _difficulty == BotDifficulty.Entspannt ? 0.72f : (_difficulty == BotDifficulty.Normal ? 0.90f : 1.0f);
                            Vector2 rawCombat = (radial * 0.7f + strafe * strafeWeight);
                            desiredMove = rawCombat.sqrMagnitude > 0.01f
                                ? SteerAroundObstacles(rawCombat.normalized) * combatSpeedScale
                                : Vector2.zero;
                        }

                        // Fire only after human reaction delay, trigger burst window & aim alignment (Stalker waits until closer/flank!)
                        bool stalkHold = profC.stalkerWait && dist > 15.5f && _entity.Health > 75f;
                        float angleTol = _difficulty == BotDifficulty.Entspannt ? 30f : (_difficulty == BotDifficulty.Normal ? 18f : (_difficulty == BotDifficulty.Pro ? 8.5f : 11f));
                        bool aimedEnough = Vector2.Angle(_entity.AimDirection, dirToEnemy) < angleTol;
                        if (!stalkHold && Time.time >= _reactionReadyTime && aimedEnough && _burstFiring)
                        {
                            _entity.HandleTrigger(true, true);
                        }
                        else
                        {
                            _entity.HandleTrigger(false, false);
                        }
                    }
                    else
                    {
                        Vector2 toLast = _moveTarget - myPos;
                        float distLast = toLast.magnitude;
                        // Schwitzer/Normal bots tactically toss a frag grenade at last known cover!
                        if (distLast > 5f && distLast < 14f && Time.time > _nextGrenadeAttemptTime && Random.value < _tacticalChance && TrySelectFragGrenade())
                        {
                            _nextGrenadeAttemptTime = Time.time + 6.5f;
                            SmoothAimToward(toLast.normalized, 18f);
                            _entity.HandleTrigger(true, true);
                        }
                        else
                        {
                            if (distLast > 1.2f)
                            {
                                Vector2 chaseDir = toLast.normalized;
                                if (_difficulty == BotDifficulty.Schwitzer || _difficulty == BotDifficulty.Pro)
                                    chaseDir = Quaternion.Euler(0, 0, (_difficulty == BotDifficulty.Pro ? 28f : 22f) * _strafeSign) * chaseDir;
                                desiredMove = SteerAroundObstacles(chaseDir);
                                SmoothAimToward(toLast.normalized, _difficulty == BotDifficulty.Pro ? 16f : 12f);
                            }
                            _entity.HandleTrigger(false, false);
                        }
                    }
                    break;
            }

            // If actively breaking through a blocking window/wall, aim at it, stay aligned, and punch/shoot until destroyed!
            if (Time.time < _breakPropUntilTime && _visibleEnemy == null && !_entity.IsHealing)
            {
                if (_breakPropTarget == null || _breakPropTarget.currentHealth <= 0f)
                {
                    _breakPropUntilTime = 0f;
                    _breakPropTarget = null;
                }
                else
                {
                    Vector2 dirToProp = ((Vector2)_breakPropTarget.transform.position - myPos);
                    if (dirToProp.sqrMagnitude > 0.01f) _breakPropDir = dirToProp.normalized;
                    SmoothAimToward(_breakPropDir, 22f);
                    _entity.PerformObstacleBreakAttack();
                    desiredMove = _breakPropDir * 0.45f;
                }
            }

            // Anti-stuck nudge: prefer doors & fragile glass windows before ever bashing solid 440 HP walls
            if (desiredMove.sqrMagnitude > 0.05f && !_entity.IsHealing)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 0.40f)
                {
                    if (Vector2.Distance(myPos, _lastPosCheck) < 0.55f)
                    {
                        Vector2 goalRef = Time.time < _buildingExitUntilTime ? _buildingExitTarget : _moveTarget;
                        Vector2 toGoal = (goalRef - myPos).sqrMagnitude > 0.1f ? (goalRef - myPos).normalized : desiredMove.normalized;
                        if (TryStartBreakingObstacle(myPos, toGoal, goalRef) || TryStartBreakingObstacle(myPos, desiredMove.normalized, goalRef))
                        {
                            _breakPropUntilTime = Time.time + (_breakPropTarget != null && _breakPropTarget.isGlassWindow ? 0.9f : 1.6f);
                        }
                        else if (Time.time >= _buildingExitUntilTime)
                        {
                            _strafeSign = -_strafeSign;
                            Vector2 escapeDir = -desiredMove.normalized;
                            for (int k = 0; k < 8; k++)
                            {
                                float ang = k * 45f * _strafeSign;
                                Vector2 cand = Quaternion.Euler(0, 0, ang) * desiredMove.normalized;
                                if (!IsBlocked(myPos, cand, 2.2f))
                                {
                                    escapeDir = cand;
                                    break;
                                }
                            }
                            _moveTarget = myPos + escapeDir * 6.5f;
                        }
                    }
                    _lastPosCheck = myPos;
                    _stuckTimer = 0f;
                }
            }

            float moveSmoothRate = desiredMove.sqrMagnitude > 0.01f ? 8.5f : 12.0f;
            _smoothedMoveDir = Vector2.Lerp(_smoothedMoveDir, desiredMove, Time.deltaTime * moveSmoothRate);
            _entity.Move(_smoothedMoveDir, sprint);
        }

        private void UpdateBuildingExitAssist(Vector2 myPos, ref Vector2 navGoal)
        {
            if (Time.time < _buildingExitUntilTime)
            {
                if (Vector2.Distance(myPos, _buildingExitTarget) > 1.05f)
                {
                    navGoal = _buildingExitTarget;
                    AutoOpenOrBreakDoorWindowOnApproach(myPos, navGoal);
                    return;
                }
                _buildingExitUntilTime = 0f;
            }

            if (Time.time < _nextExitScanTime) return;
            _nextExitScanTime = Time.time + 0.25f;

            var gm = GameManager.Instance;
            if (gm == null || gm.MapGenerator == null) return;
            var houses = gm.MapGenerator.HouseBounds;

            bool insideHouseTryingToExit = false;
            for (int i = 0; i < houses.Count; i++)
            {
                Rect r = houses[i];
                Rect expanded = new Rect(r.x - 0.55f, r.y - 0.55f, r.width + 1.1f, r.height + 1.1f);
                if (expanded.Contains(myPos) && !expanded.Contains(navGoal))
                {
                    insideHouseTryingToExit = true;
                    break;
                }
            }

            if (!insideHouseTryingToExit) return;

            // Check if direct line toward goal is blocked by a solid wall
            Vector2 dir = (navGoal - myPos);
            float dist = dir.magnitude;
            if (dist < 1.2f) return;
            if (!IsBlocked(myPos, dir / dist, Mathf.Min(dist, 5.5f))) return;

            if (TryFindBuildingExit(myPos, navGoal, out Vector2 exitPos, out DestructibleProp winTarget))
            {
                _buildingExitTarget = exitPos;
                _buildingExitUntilTime = Time.time + 2.0f;
                navGoal = exitPos;
                AutoOpenOrBreakDoorWindowOnApproach(myPos, exitPos, winTarget);
            }
        }

        private void AutoOpenOrBreakDoorWindowOnApproach(Vector2 myPos, Vector2 exitPos, DestructibleProp preferredWindow = null)
        {
            int count = Physics2D.OverlapCircle(myPos, 2.3f, _allFilter, _overlapBuffer);
            DestructibleProp closestWin = preferredWindow;
            float bestWinDist = closestWin != null ? Vector2.Distance(myPos, closestWin.transform.position) : 99f;

            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                var door = c.GetComponentInParent<HouseDoor>();
                if (door != null && !door.IsOpen)
                {
                    door.Toggle(playSound: false);
                    continue;
                }
                var dp = c.GetComponent<DestructibleProp>();
                if (dp != null && dp.isGlassWindow && dp.currentHealth > 0f && Vector2.Distance(dp.transform.position, exitPos) < 1.85f)
                {
                    float d = Vector2.Distance(myPos, dp.transform.position);
                    if (d < bestWinDist && d < 2.15f)
                    {
                        bestWinDist = d;
                        closestWin = dp;
                    }
                }
            }

            if (closestWin != null && closestWin.currentHealth > 0f && bestWinDist < 2.15f && _visibleEnemy == null && !_entity.IsHealing)
            {
                _breakPropTarget = closestWin;
                _breakPropDir = ((Vector2)closestWin.transform.position - myPos).normalized;
                _breakPropUntilTime = Time.time + 0.85f;
            }
        }

        private bool TryFindBuildingExit(Vector2 myPos, Vector2 goalPos, out Vector2 bestExitPos, out DestructibleProp bestWindowProp)
        {
            bestExitPos = Vector2.zero;
            bestWindowProp = null;
            float bestScore = float.MaxValue;

            int count = Physics2D.OverlapCircle(myPos, 11.5f, _allFilter, _overlapBuffer);
            Vector2 goalDir = (goalPos - myPos).sqrMagnitude > 0.1f ? (goalPos - myPos).normalized : Vector2.right;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;

                var door = col.GetComponentInParent<HouseDoor>();
                if (door != null)
                {
                    Vector2 doorPos = door.transform.position;
                    Vector2 toDoor = doorPos - myPos;
                    float distToDoor = toDoor.magnitude;
                    if (distToDoor < 0.25f || distToDoor > 11.5f) continue;

                    // Verify no unrelated solid wall blocks reaching this door
                    if (IsPathBlockedIgnoring(myPos, doorPos, door.gameObject)) continue;

                    // Compute a point slightly past the door toward goal so bot steps cleanly through the doorway
                    Vector2 stepDir = toDoor / distToDoor;
                    Vector2 exitPoint = doorPos + stepDir * 1.15f;
                    float distAfter = Vector2.Distance(exitPoint, goalPos);
                    float alignmentPenalty = (1f - Vector2.Dot(stepDir, goalDir)) * 1.6f;
                    float score = distToDoor + distAfter * 0.55f + alignmentPenalty; // Doors get 0 penalty!
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestExitPos = exitPoint;
                        bestWindowProp = null;
                    }
                    continue;
                }

                var dp = col.GetComponent<DestructibleProp>();
                if (dp != null && dp.isGlassWindow && dp.currentHealth > 0f)
                {
                    Vector2 winPos = dp.transform.position;
                    Vector2 toWin = winPos - myPos;
                    float distToWin = toWin.magnitude;
                    if (distToWin < 0.25f || distToWin > 11.5f) continue;

                    if (IsPathBlockedIgnoring(myPos, winPos, dp.gameObject)) continue;

                    Vector2 stepDir = toWin / distToWin;
                    Vector2 exitPoint = winPos + stepDir * 1.15f;
                    float distAfter = Vector2.Distance(exitPoint, goalPos);
                    float alignmentPenalty = (1f - Vector2.Dot(stepDir, goalDir)) * 1.6f;
                    // Slight preference for already-open doors (0 penalty) vs breaking glass window (+2.2f)
                    float score = distToWin + distAfter * 0.55f + alignmentPenalty + 2.2f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestExitPos = exitPoint;
                        bestWindowProp = dp;
                    }
                }
            }

            return bestScore < float.MaxValue;
        }

        private bool IsPathBlockedIgnoring(Vector2 from, Vector2 to, GameObject ignoreRoot)
        {
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.3f) return false;

            int hitCount = Physics2D.Raycast(from, delta / dist, _solidFilter, _rayHits, dist);
            for (int i = 0; i < hitCount; i++)
            {
                var col = _rayHits[i].collider;
                if (col == null || col.isTrigger || col.gameObject == gameObject) continue;
                if (ignoreRoot != null && (col.gameObject == ignoreRoot || col.transform.IsChildOf(ignoreRoot.transform)))
                    continue;
                if (col.CompareTag("Wall") || col.CompareTag("Obstacle"))
                    return true;
            }
            return false;
        }

        private bool TryStartBreakingObstacle(Vector2 origin, Vector2 dir, Vector2 goalRef)
        {
            int hitCount = Physics2D.Raycast(origin, dir, _solidFilter, _rayHits, 2.4f);
            for (int i = 0; i < hitCount; i++)
            {
                var col = _rayHits[i].collider;
                if (col == null || col.isTrigger || col.gameObject == gameObject) continue;

                var door = col.GetComponentInParent<HouseDoor>();
                if (door != null)
                {
                    if (!door.IsOpen) door.Toggle(playSound: false);
                    _breakPropUntilTime = 0f;
                    _breakPropTarget = null;
                    return false; // Door opened — walk straight through instead of shooting it!
                }

                var prop = col.GetComponent<DestructibleProp>();
                if (prop != null && !prop.isExplosiveBarrel)
                {
                    if (prop.maxHealth > 180f && prop.gameObject.name.IndexOf("Rock", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;

                    // If hitting a tough solid wall/furniture instead of a fragile glass window, check for nearby doors or windows first!
                    if (!prop.isGlassWindow && TryFindBuildingExit(origin, goalRef, out Vector2 exitPos, out DestructibleProp winProp))
                    {
                        float distExit = Vector2.Distance(origin, exitPos);
                        if (distExit < 10.5f)
                        {
                            _buildingExitTarget = exitPos;
                            _buildingExitUntilTime = Time.time + 2.2f;
                            _breakPropTarget = null;
                            _breakPropUntilTime = 0f;
                            AutoOpenOrBreakDoorWindowOnApproach(origin, exitPos, winProp);
                            return false;
                        }
                    }

                    _breakPropTarget = prop;
                    _breakPropDir = ((Vector2)col.bounds.center - origin).normalized;
                    return true;
                }
            }
            return false;
        }

        private void SmoothAimToward(Vector2 targetDir, float speed)
        {
            if (targetDir.sqrMagnitude < 0.001f) return;
            _smoothAimDir = Vector2.Lerp(_smoothAimDir, targetDir.normalized, Time.deltaTime * speed).normalized;
            _entity.AimDirection = _smoothAimDir;
        }

        private Vector2 SteerAroundObstacles(Vector2 desired)
        {
            if (desired.sqrMagnitude < 0.001f) return Vector2.zero;

            // Reuse recent obstacle CircleCast result if desired heading is stable
            if (Time.time < _steerNextRefreshTime && Vector2.Dot(desired, _cachedSteerInput) > 0.84f)
                return _cachedSteerResult;

            _cachedSteerInput = desired;
            _steerNextRefreshTime = Time.time + 0.14f;

            Vector2 pos = transform.position;
            float checkDist = 1.65f;

            if (!IsBlocked(pos, desired, checkDist))
            {
                _cachedSteerResult = desired;
                return desired;
            }

            // Keep hugging the same side of an obstacle rather than jittering left/right
            if (_cachedSteerResult.sqrMagnitude > 0.1f && Vector2.Dot(_cachedSteerResult, desired) > -0.15f && !IsBlocked(pos, _cachedSteerResult, checkDist))
                return _cachedSteerResult;

            float[] sideAngles = { 34f, 68f, 102f, 134f };
            // 1. Erst alle Winkel auf der bevorzugten Seite prüfen, damit die KI nicht hoch/runter oszilliert
            for (int i = 0; i < sideAngles.Length; i++)
            {
                Vector2 cand = Quaternion.Euler(0, 0, sideAngles[i] * _steerPreferSign) * desired;
                if (!IsBlocked(pos, cand, checkDist))
                {
                    _cachedSteerResult = cand;
                    return cand;
                }
            }
            // 2. Nur wenn die komplette bevorzugte Seite blockiert ist, Seite wechseln
            _steerPreferSign = -_steerPreferSign;
            for (int i = 0; i < sideAngles.Length; i++)
            {
                Vector2 cand = Quaternion.Euler(0, 0, sideAngles[i] * _steerPreferSign) * desired;
                if (!IsBlocked(pos, cand, checkDist))
                {
                    _cachedSteerResult = cand;
                    return cand;
                }
            }

            _cachedSteerResult = -desired;
            return _cachedSteerResult;
        }

        private bool IsBlocked(Vector2 origin, Vector2 dir, float dist)
        {
            // CircleCast with 0.34f radius prevents bots from clipping doorframes & house corners
            int hitCount = Physics2D.CircleCast(origin, 0.34f, dir, _solidFilter, _rayHits, dist);
            for (int i = 0; i < hitCount; i++)
            {
                var h = _rayHits[i];
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.gameObject == gameObject) continue;
                if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                    return true;
            }
            return false;
        }

        private void PickLootOrExploreTarget()
        {
            Vector2 myPos = transform.position;
            float bestScore = float.MaxValue;
            Vector2 bestPos = myPos;
            bool foundLoot = false;

            var gmLoot = GameManager.Instance;
            float scanRadius = (gmLoot != null && gmLoot.IsFfaMode && !HasWeaponInInventory()) ? 28f : 18f;
            int count = Physics2D.OverlapCircle(myPos, scanRadius, _allFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    if (!HasLineOfSight(myPos, chest.transform.position)) continue;
                    float d = Vector2.Distance(myPos, chest.transform.position);
                    if (d < bestScore)
                    {
                        bestScore = d;
                        bestPos = chest.transform.position;
                        foundLoot = true;
                    }
                    continue;
                }

                var p = c.GetComponent<PickupItem>();
                if (p != null && WantsPickup(p))
                {
                    if (!HasLineOfSight(myPos, p.transform.position)) continue;
                    float d = Vector2.Distance(myPos, p.transform.position) + 1.5f;
                    if (d < bestScore)
                    {
                        bestScore = d;
                        bestPos = p.transform.position;
                        foundLoot = true;
                    }
                }
            }

            if (foundLoot)
            {
                _moveTarget = bestPos;
                return;
            }

            // Hold current roam waypoint until reached or timer expires so bots don't spin every 0.2s
            if (Time.time < _lootWaypointUntilTime && Vector2.Distance(myPos, _moveTarget) > 2.2f)
                return;

            // Explore map waypoints biased toward safe zone (or TDM lanes/Mitte in TDM)
            var gm = GameManager.Instance;
            if (gm != null && gm.MapGenerator != null)
            {
                if (gm.IsTdmMode)
                {
                    if (gm.IsDominationMode && gm.DominationZones != null && gm.DominationZones.Length == 3)
                    {
                        // Check if already standing inside an uncaptured/contested zone -> hold & finish capture!
                        for (int z = 0; z < 3; z++)
                        {
                            var dz = gm.DominationZones[z];
                            if (Vector2.Distance(myPos, dz.position) <= GameManager.DominationZoneRadius - 0.6f && (dz.ownerTeam != _entity.TeamId || dz.contested))
                            {
                                _domTargetZone = z;
                                _domZoneHoldUntil = Time.time + 2.5f;
                                _moveTarget = dz.position + Random.insideUnitCircle * 1.8f;
                                _lootWaypointUntilTime = Time.time + 1.4f;
                                return;
                            }
                        }

                        if (_domTargetZone < 0 || Time.time >= _domZoneHoldUntil ||
                            (gm.DominationZones[_domTargetZone].ownerTeam == _entity.TeamId && !gm.DominationZones[_domTargetZone].contested && gm.DominationZones[_domTargetZone].progress >= 0.98f))
                        {
                            float bestScore = float.MinValue;
                            int bestZ = (_entity.CombatantIndex + _domTargetZone + 1) % 3;
                            for (int z = 0; z < 3; z++)
                            {
                                var dz = gm.DominationZones[z];
                                float sc = 0f;
                                if (dz.ownerTeam != _entity.TeamId) sc += 38f;
                                else if (dz.contested) sc += 28f;
                                else sc += 5f;
                                if (((_entity.CombatantIndex + _tdmSpawnCycles) % 3) == z) sc += 16f;
                                sc -= Vector2.Distance(myPos, dz.position) * 0.42f;
                                sc += Random.Range(0f, 11f);
                                if (sc > bestScore)
                                {
                                    bestScore = sc;
                                    bestZ = z;
                                }
                            }
                            _domTargetZone = bestZ;
                            _domZoneHoldUntil = Time.time + Random.Range(6.5f, 11f);
                        }

                        Vector2 goalZone = gm.DominationZones[_domTargetZone].position;
                        Vector2 stepGoal = goalZone;
                        if (!HasLineOfSight(myPos, goalZone) && gm.MapGenerator.TdmRouteNodes.Count > 0)
                        {
                            // Pick an unobstructed corridor junction that leads toward the target zone
                            float curGoalDist = Vector2.Distance(myPos, goalZone);
                            float bestNodeScore = float.MaxValue;
                            for (int n = 0; n < gm.MapGenerator.TdmRouteNodes.Count; n++)
                            {
                                Vector2 node = gm.MapGenerator.TdmRouteNodes[n];
                                float dToNode = Vector2.Distance(myPos, node);
                                if (dToNode < 2.4f) continue;
                                float dNodeToGoal = Vector2.Distance(node, goalZone);
                                if (dNodeToGoal < curGoalDist + 6f && HasLineOfSight(myPos, node))
                                {
                                    float ns = dNodeToGoal + dToNode * 0.55f;
                                    if (ns < bestNodeScore)
                                    {
                                        bestNodeScore = ns;
                                        stepGoal = node;
                                    }
                                }
                            }
                        }
                        _moveTarget = stepGoal + Random.insideUnitCircle * 1.8f;
                        _lootWaypointUntilTime = Time.time + Random.Range(1.8f, 3.0f);
                        return;
                    }

                    // Standard TDM: patrol structured corridor lanes evenly so fights happen across Nord, Mitte, Süd & Zusatzgänge
                    var lanes = gm.MapGenerator.TdmLanes;
                    if (lanes != null && lanes.Count > 0)
                    {
                        if (_tdmLaneIndex < 0 || _tdmLaneIndex >= lanes.Count)
                        {
                            _tdmLaneIndex = _tdmSpawnCycles == 0
                                ? (_entity.CombatantIndex % lanes.Count)
                                : Random.Range(0, lanes.Count);
                            var initLane = lanes[_tdmLaneIndex];
                            int bestIdx = 0;
                            float bestD = float.MaxValue;
                            for (int i = 0; i < initLane.Count; i++)
                            {
                                float d = Vector2.Distance(myPos, initLane[i]);
                                if (d < bestD) { bestD = d; bestIdx = i; }
                            }
                            _tdmLaneDir = bestIdx <= initLane.Count / 2 ? 1 : -1;
                            _tdmLaneStep = Mathf.Clamp(bestIdx + _tdmLaneDir, 0, initLane.Count - 1);
                        }

                        var lane = lanes[_tdmLaneIndex];
                        if (lane.Count > 0)
                        {
                            if (_tdmLaneStep < 0 || _tdmLaneStep >= lane.Count || Vector2.Distance(myPos, lane[_tdmLaneStep]) < 2.8f)
                            {
                                _tdmLaneStep += _tdmLaneDir;
                                if (_tdmLaneStep < 0 || _tdmLaneStep >= lane.Count)
                                {
                                    // Rotate into a fresh corridor or cross-cut lane upon reaching the end
                                    _tdmLaneIndex = (_tdmLaneIndex + Random.Range(1, lanes.Count)) % lanes.Count;
                                    var nextLane = lanes[_tdmLaneIndex];
                                    int nearIdx = 0;
                                    float bestD = float.MaxValue;
                                    for (int i = 0; i < nextLane.Count; i++)
                                    {
                                        float d = Vector2.Distance(myPos, nextLane[i]);
                                        if (d < bestD) { bestD = d; nearIdx = i; }
                                    }
                                    _tdmLaneDir = nearIdx <= nextLane.Count / 2 ? 1 : -1;
                                    _tdmLaneStep = Mathf.Clamp(nearIdx + _tdmLaneDir, 0, nextLane.Count - 1);
                                }
                            }
                            lane = lanes[_tdmLaneIndex];
                            _moveTarget = lane[_tdmLaneStep] + Random.insideUnitCircle * 1.4f;
                            _lootWaypointUntilTime = Time.time + Random.Range(2.0f, 3.4f);
                            return;
                        }
                    }

                    if (gm.MapGenerator.TdmRouteNodes.Count > 0)
                        _moveTarget = gm.MapGenerator.TdmRouteNodes[Random.Range(0, gm.MapGenerator.TdmRouteNodes.Count)] + Random.insideUnitCircle * 2.0f;
                    else
                        _moveTarget = gm.MapGenerator.TdmCenter + Random.insideUnitCircle * 6.0f;
                    _lootWaypointUntilTime = Time.time + Random.Range(2.6f, 4.5f);
                    return;
                }

                if (gm.MapGenerator.Waypoints.Count > 0)
                {
                    Vector2 wp = gm.MapGenerator.Waypoints[Random.Range(0, gm.MapGenerator.Waypoints.Count)];
                    if (gm.StormZone != null && gm.StormZone.IsInsideSafeZone(wp))
                        _moveTarget = wp;
                    else
                        _moveTarget = (gm.StormZone != null ? gm.StormZone.TargetCenter : Vector2.zero) + Random.insideUnitCircle * 18f;
                    _lootWaypointUntilTime = Time.time + Random.Range(3.5f, 6.5f);
                }
            }
        }

        private void TryInteractNearbyLoot()
        {
            int count = Physics2D.OverlapCircle(transform.position, 1.9f, _allFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    chest.Open(_entity);
                    return;
                }

                var pickup = c.GetComponent<PickupItem>();
                if (pickup != null && WantsPickup(pickup))
                {
                    bool canSwap = !_entity.Inventory.HasFreeSlot() && pickup.kind == PickupKind.Weapon && IsBetterThanWorstWeapon(pickup);
                    pickup.TryPickUp(_entity, canSwap);
                }
            }
        }

        private int FindEmptySlot()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                if (_entity.Inventory.slots[i].IsEmpty)
                    return i;
            }
            return -1;
        }

        private bool CanStackHeal(PickupItem p)
        {
            var heal = WeaponDatabase.Instance.GetHeal(p.itemId);
            if (heal == null) return false;
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Heal && s.itemId == p.itemId && s.stackCount < heal.maxStackCount)
                    return true;
            }
            return false;
        }

        private bool WantsPickup(PickupItem p)
        {
            if (p.kind == PickupKind.Ammo) return true;
            if (p.kind == PickupKind.Heal)
            {
                if (_entity.Inventory.HasFreeSlot() || CanStackHeal(p)) return true;
                // Mindestens 1 Slot für Heal freihalten/freimachen, sobald Heal gefunden wird
                bool hasAnyHeal = false;
                int wCount = 0;
                for (int i = 0; i < InventorySystem.SlotCount; i++)
                {
                    var s = _entity.Inventory.slots[i];
                    if (s.itemType == SlotItemType.Heal && s.stackCount > 0) hasAnyHeal = true;
                    else if (s.itemType == SlotItemType.Weapon) wCount++;
                }
                return (!hasAnyHeal || _entity.Health < 85f || _entity.Shield < 75f) && wCount >= 3;
            }
            if (p.kind == PickupKind.Weapon)
            {
                if (p.itemId == "melee_knife") return false;
                if (_entity.Inventory.HasFreeSlot()) return true;
                return IsBetterThanWorstWeapon(p);
            }
            return false;
        }

        private bool IsBetterThanWorstWeapon(PickupItem candidate)
        {
            if (candidate.itemId == "melee_knife") return false;
            int worstIdx = -1;
            int worstScore = int.MaxValue;
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType != SlotItemType.Weapon) continue;
                int sc;
                if (s.itemId == "melee_knife")
                {
                    sc = -100; // Always discard default starter knife when a slot is needed
                }
                else
                {
                    var wDef = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    sc = ScoreWeaponForPersonality(wDef, s.rarity);
                }
                if (sc < worstScore)
                {
                    worstScore = sc;
                    worstIdx = i;
                }
            }

            var candDef = WeaponDatabase.Instance.GetWeapon(candidate.itemId);
            int candScore = ScoreWeaponForPersonality(candDef, candidate.rarity);
            if (worstIdx >= 0 && candScore > worstScore)
            {
                _entity.Inventory.SelectSlot(worstIdx);
                return true;
            }
            return false;
        }

        private bool HasWeaponInInventory()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon)
                {
                    if (s.itemId == "melee_knife") continue; // Knife is last-resort emergency only
                    var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (def == null || def.category == WeaponCategory.Placeable) continue;
                    if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable &&
                        s.ammoInMag <= 0 && _entity.Inventory.GetAmmoReserve(def.ammoType) <= 0)
                        continue;
                    return true;
                }
            }
            return false;
        }

        private bool HasHealInInventory()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Heal && s.stackCount > 0)
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    if (h == null) continue;
                    if (h.healthRestore > 0f && _entity.Health < h.maxHealthCap) return true;
                    if (h.shieldRestore > 0f && _entity.Shield < h.maxShieldCap) return true;
                    if (h.overshieldGrant > 0f && (_entity.Overshield < h.overshieldGrant - 0.5f || _entity.OvershieldTimeLeft < h.overshieldDuration * 0.6f)) return true;
                }
            }
            return false;
        }

        private bool SelectBestHealSlot()
        {
            int bestIdx = -1;
            float bestScore = -1f;
            bool lowHp = _entity.Health < 55f;
            bool underPressure = _visibleEnemy != null || (Time.time - _lastSeenEnemyTime < 6f) || (_entity.Health + _entity.Shield < 80f);

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Heal && s.stackCount > 0)
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    if (h == null) continue;
                    float hpGain = h.healthRestore > 0f ? Mathf.Min(h.healthRestore, Mathf.Max(0f, h.maxHealthCap - _entity.Health)) : 0f;
                    float shieldGain = h.shieldRestore > 0f ? Mathf.Min(h.shieldRestore, Mathf.Max(0f, h.maxShieldCap - _entity.Shield)) : 0f;
                    float overGain = (h.overshieldGrant > 0f && (_entity.Overshield < h.overshieldGrant - 0.5f || _entity.OvershieldTimeLeft < h.overshieldDuration * 0.6f))
                        ? Mathf.Max(10f, h.overshieldGrant - _entity.Overshield)
                        : 0f;

                    if (hpGain <= 0.1f && shieldGain <= 0.1f && overGain <= 0.1f)
                        continue;

                    // When HP is low, prioritize restoring HP or fast shield crystals over slow 4s heals
                    float score = hpGain * (lowHp ? 1.55f : 1.0f)
                        + shieldGain * (lowHp && _entity.Shield < 50f ? 1.35f : 1.0f)
                        + overGain * 1.15f;

                    if (underPressure)
                        score += Mathf.Clamp(3.2f - h.castTime, 0f, 2.5f) * 18f;

                    // Slight bonus to avoid burning a huge 100-point medkit/chugjug for tiny chip damage if a small item works
                    float totalRestoreCap = h.healthRestore + h.shieldRestore + h.overshieldGrant;
                    float totalGain = hpGain + shieldGain + overGain;
                    if (totalRestoreCap > totalGain * 2.2f && totalGain < 30f)
                        score *= 0.72f;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestIdx = i;
                    }
                }
            }

            if (bestIdx >= 0)
            {
                _entity.Inventory.SelectSlot(bestIdx);
                return true;
            }
            return false;
        }

        private bool TrySelectPlaceableShield()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon && s.stackCount > 0)
                {
                    var w = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (w != null && w.category == WeaponCategory.Placeable)
                    {
                        _entity.Inventory.SelectSlot(i);
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TrySelectFragGrenade()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon && s.stackCount > 0)
                {
                    var w = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (w != null && w.category == WeaponCategory.Grenade && w.grenadeEffect == GrenadeEffectType.FragExplosion)
                    {
                        _entity.Inventory.SelectSlot(i);
                        return true;
                    }
                }
            }
            return false;
        }

        private void SelectBestWeaponForDistance(float dist)
        {
            int bestIdx = _entity.Inventory.activeSlotIndex;
            float bestScore = -999f;

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType != SlotItemType.Weapon) continue;
                var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                if (def == null || def.category == WeaponCategory.Placeable) continue;
                if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable && s.ammoInMag <= 0 && _entity.Inventory.GetAmmoReserve(def.ammoType) <= 0)
                    continue;

                float rangeFit = (dist >= def.botPreferredMinRange && dist <= def.botPreferredMaxRange) ? 25f : -Mathf.Abs(dist - (def.botPreferredMinRange + def.botPreferredMaxRange) * 0.5f);
                float aceBonus = ScoreWeaponForPersonality(def, s.rarity) * 0.65f;
                float knifePenalty = s.itemId == "melee_knife" ? -500f : (s.itemId == "melee_chainsaw" ? 18f : (def.category == WeaponCategory.Melee ? -10f : 5f));
                float score = rangeFit + aceBonus + knifePenalty;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            _entity.Inventory.SelectSlot(bestIdx);
        }

        private int ScoreWeaponForPersonality(WeaponDefinition def, ItemRarity rarity)
        {
            if (def == null) return 0;
            var prof = GetProfile(Personality);
            int baseScore = Mathf.RoundToInt((int)rarity * 10 * prof.rarityWeight) + (def.category == WeaponCategory.Pistol ? 0 : 12);
            switch (Personality)
            {
                case BotPersonality.CloseRangeAce:
                    if (def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.SMG || def.category == WeaponCategory.Flamethrower) baseScore += 50;
                    else if (def.category == WeaponCategory.SniperRifle || def.category == WeaponCategory.DMR) baseScore -= 25;
                    break;
                case BotPersonality.MidRangeAce:
                    if (def.category == WeaponCategory.AssaultRifle || def.category == WeaponCategory.LMG || def.category == WeaponCategory.Minigun) baseScore += 50;
                    break;
                case BotPersonality.LongRangeAce:
                    if (def.category == WeaponCategory.SniperRifle || def.category == WeaponCategory.DMR || def.specialEffect == WeaponSpecialEffect.PiercingLaser) baseScore += 50;
                    else if (def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.Melee) baseScore -= 25;
                    break;
                case BotPersonality.Rusher:
                    if (def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.SMG) baseScore += 18;
                    break;
            }
            return baseScore;
        }

        private CharacterEntity FindNearestTeammate(bool wantDowned, float maxDist)
        {
            if (GameManager.Instance == null) return null;
            var all = GameManager.Instance.AllCombatants;
            Vector2 myPos = transform.position;
            float bestDistSq = maxDist * maxDist;
            CharacterEntity best = null;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == _entity || !c.IsAlive || !_entity.IsSameTeam(c)) continue;
                if (c.IsDowned != wantDowned) continue;
                float dSq = ((Vector2)c.transform.position - myPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = c;
                }
            }
            return best;
        }

        private WeaponDefinition GetActiveWeaponDef()
        {
            var s = _entity.Inventory.ActiveSlot;
            return s.itemType == SlotItemType.Weapon ? WeaponDatabase.Instance.GetWeapon(s.itemId) : null;
        }
    }
}
