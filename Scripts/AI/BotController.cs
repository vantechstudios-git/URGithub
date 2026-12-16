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
        private Vector2 _domInsideOffset;
        private float _domInsidePatrolUntil;
        private Vector2 _domNavStepTarget;
        private float _domNavNextEvalTime;

        // Tactical Peeking, Barrels, Grenade Utility & Hazard Avoidance
        private Vector2 _combatPeekCoverPos;
        private Vector2 _combatPeekOutPos;
        private float _combatPeekScanUntil;
        private bool _hasCombatPeekPair;
        private DestructibleProp _combatBarrelTarget;
        private float _combatBarrelCheckUntil;
        private float _nextUtilityAttemptTime;
        private float _utilityThrowUntil;
        private int _utilityStartStack;
        private Vector2 _utilityAimPos;
        private float _nextLookScanChangeTime;
        private float _lookScanAngleOffset;
        private Vector2 _bushCheckPos;
        private float _bushCheckUntilTime;
        private Vector2 _ambushBushPos;
        private float _ambushBushUntilTime;
        private float _nextBotPingTime;
        private int _lastTrackedKills;
        private float _confidenceHotUntil;
        private bool _hasRememberedHouseTarget;
        private Vector2 _rememberedHouseEnemyPos;
        private Rect _rememberedHouseRect;
        private float _rememberedHouseUntil;

        private static int _cachedTdmGraphVersion = -1;
        private static Vector2[] _cachedTdmNodes = System.Array.Empty<Vector2>();
        private static List<int>[] _cachedTdmAdj = System.Array.Empty<List<int>>();
        private static ContactFilter2D _graphWallFilter;
        private static bool _graphFilterInit;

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
            _domInsidePatrolUntil = 0f;
            _domNavNextEvalTime = 0f;
            _hasCombatPeekPair = false;
            _combatPeekScanUntil = 0f;
            _combatBarrelTarget = null;
            _combatBarrelCheckUntil = 0f;
            _utilityThrowUntil = 0f;
            _bushCheckUntilTime = 0f;
            _ambushBushUntilTime = 0f;
            _confidenceHotUntil = 0f;
            _lastTrackedKills = _entity != null ? _entity.Kills : 0;
            _hasRememberedHouseTarget = false;
            _rememberedHouseUntil = 0f;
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

            if (_entity.Kills > _lastTrackedKills)
            {
                _lastTrackedKills = _entity.Kills;
                _confidenceHotUntil = Time.time + 22f;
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
                    if (IsDominationActive(out var domKsGm))
                    {
                        float bestZScore = float.MinValue;
                        Vector2 bestZPos = Vector2.zero;
                        bool foundHotZone = false;
                        for (int z = 0; z < 3; z++)
                        {
                            var dz = domKsGm.DominationZones[z];
                            bool enemyOwned = dz.ownerTeam >= 0 && dz.ownerTeam != _entity.TeamId;
                            if (!enemyOwned && !dz.contested) continue;
                            float zScore = (dz.contested ? 25f : 0f) + (enemyOwned ? 18f : 0f) + (dz.capturingTeam >= 0 && dz.capturingTeam != _entity.TeamId ? 16f : 0f);
                            if (zScore > bestZScore)
                            {
                                bestZScore = zScore;
                                bestZPos = dz.position;
                                foundHotZone = true;
                            }
                        }
                        if (foundHotZone && (_visibleEnemy == null || Random.value < 0.60f))
                        {
                            targetPos = bestZPos + Random.insideUnitCircle * 2.4f;
                            shouldTrigger = true;
                            break;
                        }
                    }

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
                Vector2 rawDelta = (Vector2)attacker.transform.position - (Vector2)transform.position;
                Vector2 dirToAttacker = rawDelta.normalized;
                if (dirToAttacker.sqrMagnitude > 0.01f)
                {
                    bool fromStealthBush = attacker.IsHiddenInBush(transform.position);
                    if (fromStealthBush)
                    {
                        dirToAttacker = Quaternion.Euler(0f, 0f, Random.Range(-11f, 11f)) * dirToAttacker;
                        if (rawDelta.magnitude <= 19f && _difficulty != BotDifficulty.Entspannt)
                        {
                            _bushCheckPos = (Vector2)attacker.transform.position + Random.insideUnitCircle * 0.9f;
                            _bushCheckUntilTime = Time.time + 1.35f;
                        }
                    }
                    _smoothAimDir = dirToAttacker;
                    _entity.AimDirection = dirToAttacker;
                    _reactionReadyTime = Time.time + Random.Range(_reactionMin, _reactionMax);
                }
            }

            if (!attacker.IsHiddenInBush(transform.position))
                TryRecordHouseSighting(attacker.transform.position);
        }

        private void PerceiveWorld()
        {
            CharacterEntity previousTarget = _visibleEnemy;
            _visibleEnemy = null;

            var activeWeapon = GetActiveWeaponDef();
            bool hasOptic = activeWeapon != null && (activeWeapon.category == WeaponCategory.SniperRifle || activeWeapon.category == WeaponCategory.DMR);
            float maxCheckRange = hasOptic ? ScopedForwardRange : NormalForwardRange;
            float bestEffDist = maxCheckRange + 20f;

            var gmPerc = GameManager.Instance;
            var all = gmPerc.AllCombatants;
            Vector2 myPos = transform.position;
            Vector2 lookDir = _entity.AimDirection.sqrMagnitude > 0.01f ? _entity.AimDirection.normalized : Vector2.right;

            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == null || other == _entity || !other.IsAlive || _entity.IsSameTeam(other)) continue;

                Vector2 delta = (Vector2)other.transform.position - myPos;
                float dist = delta.magnitude;
                if (dist > maxCheckRange) continue;
                if (other.IsHiddenInBush(myPos)) continue;

                // Prioritize active standing shooters over Knocked enemies!
                float effDist = dist + (other.IsDowned ? 13.5f : 0f);
                if (effDist > bestEffDist) continue;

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
                    bestEffDist = effDist;
                    _visibleEnemy = other;
                }
            }

            if (_visibleEnemy != null)
            {
                _bushCheckUntilTime = 0f;
                _lastKnownEnemyPos = _visibleEnemy.transform.position;
                _lastSeenEnemyTime = Time.time;
                if (Time.time > _nextTeamAlertTime)
                {
                    _nextTeamAlertTime = Time.time + 1.2f;
                    gmPerc?.NotifyTeamAlert(_entity, _lastKnownEnemyPos);
                }
                if (previousTarget != _visibleEnemy)
                {
                    // Human reaction delay before first shot (scaled by difficulty, never instant aimbot)
                    _reactionReadyTime = Time.time + Random.Range(_reactionMin, _reactionMax);

                    // Squad bots ping newly spotted threats for their human teammate in BR team modes
                    if (!gmPerc.IsTdmMode && gmPerc.LocalPlayer != null && gmPerc.LocalPlayer != _entity &&
                        _entity.IsSameTeam(gmPerc.LocalPlayer) && !_visibleEnemy.IsDowned && Time.time >= _nextBotPingTime)
                    {
                        bool pingAlreadyNear = false;
                        for (int p = 0; p < gmPerc.ActiveSquadPings.Count; p++)
                        {
                            var sp = gmPerc.ActiveSquadPings[p];
                            if (sp.expiresAt > Time.time && sp.teamId == _entity.TeamId &&
                                Vector2.Distance(sp.position, _visibleEnemy.transform.position) < 9.5f)
                            {
                                pingAlreadyNear = true;
                                break;
                            }
                        }
                        if (!pingAlreadyNear)
                        {
                            _nextBotPingTime = Time.time + 14f;
                            gmPerc.PlaceSquadPing(_visibleEnemy.transform.position, _entity);
                        }
                    }
                }

                TryRecordHouseSighting(_visibleEnemy.transform.position);
            }
            else if (_hasRememberedHouseTarget)
            {
                bool expired = Time.time >= _rememberedHouseUntil;
                bool unsafeInBr = !gmPerc.IsTdmMode && gmPerc.StormZone != null && !gmPerc.StormZone.IsInsideSafeZone(_rememberedHouseEnemyPos);
                Rect checkHouseExp = new Rect(_rememberedHouseRect.x - 0.35f, _rememberedHouseRect.y - 0.35f, _rememberedHouseRect.width + 0.7f, _rememberedHouseRect.height + 0.7f);
                bool clearedRoom = checkHouseExp.Contains(myPos)
                    && Vector2.Distance(myPos, _rememberedHouseEnemyPos) <= 2.6f
                    && HasLineOfSight(myPos, _rememberedHouseEnemyPos);
                if (expired || unsafeInBr || clearedRoom)
                    _hasRememberedHouseTarget = false;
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
            GetDynamicConfidence(prof, out float dynFleeHp, out _);
            bool hasUsableWeapon = HasWeaponInInventory();
            bool hasUsableHeal = HasHealInInventory();
            bool outOfCombat = _visibleEnemy == null && (Time.time - _lastSeenEnemyTime > 2.2f);
            float ehp = _entity.Health + _entity.Shield;
            bool lowHpNeedsCrystalOrHeal = _entity.Health < dynFleeHp
                || (_entity.Health < 55f && ehp < 110f)
                || (_entity.Shield < 25f && _entity.Health < prof.healHpThreshold);
            bool needsHeal = hasUsableHeal && (
                lowHpNeedsCrystalOrHeal ||
                (outOfCombat && (_entity.Health < 98f || _entity.Shield < 95f))
            );

            // Reload partially spent weapons during quiet moments just like a human player
            if (outOfCombat && Time.time >= _utilityThrowUntil && !inStorm)
                TryProactiveReload();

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

            var gmInst = GameManager.Instance;
            bool inDom = IsDominationActive(out var domGm);
            bool standDomNeedsCap = false;
            int standDomZ = inDom ? GetStandingDomZoneIndex(domGm, transform.position, out standDomNeedsCap) : -1;

            bool lowEhpRetreat = _entity.Health < dynFleeHp || (_entity.Health < 45f && ehp < 75f) || (ehp < 65f && _difficulty != BotDifficulty.Entspannt);
            bool finishNearDomCap = inDom && standDomZ >= 0 && standDomNeedsCap && _visibleEnemy == null && domGm.DominationZones[standDomZ].progress > 0.72f && ehp >= 68f;
            if (needsHeal && !finishNearDomCap && (_visibleEnemy == null || lowEhpRetreat))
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
                    if (Time.time >= _utilityThrowUntil)
                        SelectBestWeaponForDistance(enemyDist);
                    return;
                }
                // Only use fists in an extreme close-range emergency!
                int emptySlot = FindEmptySlot();
                if (enemyDist < 2.3f && emptySlot >= 0)
                {
                    _state = BotState.Combat;
                    if (Time.time >= _utilityThrowUntil)
                        _entity.Inventory.SelectSlot(emptySlot);
                    return;
                }
                // Otherwise don't charge with a knife: loot a real gun or evade!
                _state = BotState.Loot;
                PickLootOrExploreTarget();
                return;
            }

            // In Domination: when already standing inside an uncaptured/contested zone, stay on point and hold angle!
            if (inDom && standDomZ >= 0 && standDomNeedsCap)
            {
                _domTargetZone = standDomZ;
                _domZoneHoldUntil = Time.time + 3.5f;
                _state = BotState.RotateToZone;
                _moveTarget = GetInsideDomZonePatrolPoint(domGm, standDomZ);

                // Toss Smoke onto exposed contested capture points or Molotov toward recent threat
                if (_difficulty != BotDifficulty.Entspannt && Time.time >= _nextUtilityAttemptTime && Time.time >= _utilityThrowUntil)
                {
                    var standZoneData = domGm.DominationZones[standDomZ];
                    if (standZoneData.contested && Random.value < _tacticalChance * 0.7f)
                    {
                        if (!TryStartUtilityThrow(GrenadeEffectType.SmokeCloud, standZoneData.position, 9f))
                        {
                            if (Time.time - _lastSeenEnemyTime < 5f)
                                TryStartUtilityThrow(GrenadeEffectType.MolotovFire, _lastKnownEnemyPos, 8f);
                        }
                    }
                }
                return;
            }

            // Active bush-check suppressive fire when recently struck from stealth
            if (Time.time < _bushCheckUntilTime && hasUsableWeapon && _entity.Health > dynFleeHp)
            {
                _state = BotState.Combat;
                _moveTarget = _bushCheckPos;
                return;
            }

            // Recent enemy memory -> peek or flush out with grenade (tighter radius in Domination so bots don't abandon objectives)
            float memTime = Mathf.Max(0.6f, (_difficulty == BotDifficulty.Pro ? 6.5f : (_difficulty == BotDifficulty.Schwitzer ? 4.8f : (_difficulty == BotDifficulty.Normal ? 2.8f : 1.0f))) + prof.memoryBonus);
            if (inDom) memTime = Mathf.Min(memTime, 2.1f);
            float memDistSq = ((Vector2)transform.position - _lastKnownEnemyPos).sqrMagnitude;
            if (Time.time - _lastSeenEnemyTime < memTime && hasUsableWeapon && _entity.Health > dynFleeHp && (!inDom || memDistSq <= 11.5f * 11.5f))
            {
                _state = BotState.Combat;
                _moveTarget = _lastKnownEnemyPos;
                return;
            }

            // Investigate nearby gunfire (in TDM/Domination keep strictly local so bots stay on lanes & zones)
            bool inTdm = gmInst != null && gmInst.IsTdmMode;
            float baseThirdParty = _difficulty == BotDifficulty.Pro ? 0.95f : (_difficulty == BotDifficulty.Schwitzer ? 0.82f : (_difficulty == BotDifficulty.Normal ? 0.45f : 0.08f));
            float thirdPartyChance = Mathf.Clamp01(baseThirdParty * prof.thirdPartyMult);
            float maxSoundDistSq = inDom ? (11.0f * 11.0f) : (inTdm ? (15.5f * 15.5f) : float.MaxValue);
            bool allowSoundInDom = !inDom || (_domTargetZone >= 0 && Vector2.Distance(_heardGunfirePos, domGm.DominationZones[_domTargetZone].position) <= 13.5f);
            if (hasUsableWeapon && allowSoundInDom && Time.time - _heardGunfireTime < 4.5f && _entity.Health >= dynFleeHp
                && ((Vector2)transform.position - _heardGunfirePos).sqrMagnitude <= maxSoundDistSq
                && Random.value < thirdPartyChance)
            {
                _state = BotState.InvestigateSound;
                _moveTarget = _heardGunfirePos;
                return;
            }

            // Smart revive: drop smoke or pause suicidal open-field revives when killer is right on top of teammate
            if (_visibleEnemy == null)
            {
                var downedMate = FindNearestTeammate(wantDowned: true, maxDist: 35f);
                if (downedMate != null)
                {
                    Vector2 matePos = downedMate.transform.position;
                    bool immediateDanger = _difficulty != BotDifficulty.Entspannt
                        && Time.time - _lastSeenEnemyTime < 3.6f
                        && Vector2.Distance(_lastKnownEnemyPos, matePos) < 9.0f;

                    if (immediateDanger && Time.time >= _nextUtilityAttemptTime && Time.time >= _utilityThrowUntil)
                    {
                        Vector2 smokeTarget = Vector2.Lerp(matePos, _lastKnownEnemyPos, 0.35f);
                        TryStartUtilityThrow(GrenadeEffectType.SmokeCloud, smokeTarget, 10f);
                    }

                    if (immediateDanger && Time.time - _lastSeenEnemyTime < 2.2f && ehp < 120f && hasUsableWeapon)
                    {
                        _state = BotState.Combat;
                        _moveTarget = _lastKnownEnemyPos;
                        return;
                    }

                    float revDist = Vector2.Distance(transform.position, matePos);
                    if (revDist <= 2.0f)
                    {
                        _entity.Move(Vector2.zero, false);
                        downedMate.AddReviveProgress(Time.deltaTime / 3.5f);
                        return;
                    }
                    _state = BotState.RotateToZone;
                    _moveTarget = matePos;
                    return;
                }
            }

            // Dedicated Domination objective push / capture / defense (sprint via RotateToZone!)
            if (inDom && hasUsableWeapon)
            {
                // If no friendly zone is actively under attack and a remembered enemy inside a nearby house awaits, go clear them out!
                bool domEmergency = false;
                for (int dzCheckIdx = 0; dzCheckIdx < 3; dzCheckIdx++)
                {
                    var dzState = domGm.DominationZones[dzCheckIdx];
                    if (dzState.ownerTeam == _entity.TeamId && (dzState.contested || (dzState.capturingTeam >= 0 && dzState.capturingTeam != _entity.TeamId)))
                    {
                        domEmergency = true;
                        break;
                    }
                }
                if (!domEmergency && _hasRememberedHouseTarget && Time.time < _rememberedHouseUntil
                    && _entity.Health > dynFleeHp && Personality != BotPersonality.Coward
                    && Vector2.Distance(transform.position, _rememberedHouseEnemyPos) <= 22f)
                {
                    _state = BotState.Combat;
                    _moveTarget = _rememberedHouseEnemyPos;
                    return;
                }

                AssignDominationObjective(domGm, transform.position);
                _state = BotState.RotateToZone;

                // Approaching an enemy-held or contested Domination zone -> soften with Molotov / Shockwave / Frag
                if (_difficulty != BotDifficulty.Entspannt && _domTargetZone >= 0 && _domTargetZone < 3
                    && Time.time >= _nextUtilityAttemptTime && Time.time >= _utilityThrowUntil)
                {
                    var domTargetData = domGm.DominationZones[_domTargetZone];
                    float distToDomZone = Vector2.Distance(transform.position, domTargetData.position);
                    bool needsFlush = domTargetData.ownerTeam != _entity.TeamId || domTargetData.contested || (domTargetData.capturingTeam >= 0 && domTargetData.capturingTeam != _entity.TeamId);
                    if (needsFlush && distToDomZone >= 6.5f && distToDomZone <= 14.5f && Random.value < _tacticalChance * 0.55f
                        && HasLineOfSight(transform.position, domTargetData.position))
                    {
                        if (!TryStartUtilityThrow(GrenadeEffectType.MolotovFire, domTargetData.position, 8f))
                            if (!TryStartUtilityThrow(GrenadeEffectType.ShockwavePush, domTargetData.position, 8f))
                                TryStartUtilityThrow(GrenadeEffectType.FragExplosion, domTargetData.position, 8f);
                    }
                }
                return;
            }

            // Return to breach an enemy seen earlier inside a house after finishing higher-priority tasks (storm, heal, revive)
            if (_hasRememberedHouseTarget && Time.time < _rememberedHouseUntil && hasUsableWeapon
                && _entity.Health > dynFleeHp && (Personality != BotPersonality.Coward || _difficulty == BotDifficulty.Pro))
            {
                bool safeToEnter = zone == null || zone.IsInsideSafeZone(_rememberedHouseEnemyPos);
                if (safeToEnter && Vector2.Distance(transform.position, _rememberedHouseEnemyPos) <= 38f)
                {
                    _state = BotState.Combat;
                    _moveTarget = _rememberedHouseEnemyPos;
                    return;
                }
            }

            // Bush stealth ambush (Camper, Stalker, Coward or late BR endgame) inside safe zone
            bool endgameStealth = !inTdm && zone != null && zone.CurrentRadius < 34f;
            bool wantsBushAmbush = !inDom && !inTdm && hasUsableWeapon && (zone == null || zone.IsInsideNextZone(transform.position))
                && (prof.prefersCamp || Personality == BotPersonality.Stalker || Personality == BotPersonality.Coward || (endgameStealth && _difficulty != BotDifficulty.Entspannt));
            if (wantsBushAmbush)
            {
                if (Time.time < _ambushBushUntilTime && (zone == null || zone.IsInsideNextZone(_ambushBushPos)))
                {
                    _state = BotState.Loot;
                    _moveTarget = _ambushBushPos;
                    return;
                }
                if (TryFindAmbushBush(transform.position, zone, out Vector2 bushPos))
                {
                    _ambushBushPos = bushPos;
                    _ambushBushUntilTime = Time.time + Random.Range(10f, 18f);
                    _state = BotState.Loot;
                    _moveTarget = _ambushBushPos;
                    return;
                }
            }

            // Camper holds a spot inside safe zone once armed (in Domination, Campers guard actual A/B/C zones instead!)
            if (!inDom && prof.prefersCamp && hasUsableWeapon && (zone == null || zone.IsInsideNextZone(transform.position)))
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

            if (Time.time >= _nextLookScanChangeTime)
            {
                _nextLookScanChangeTime = Time.time + Random.Range(0.95f, 2.05f);
                _lookScanAngleOffset = _difficulty == BotDifficulty.Entspannt
                    ? Random.Range(-18f, 18f)
                    : Random.Range(-40f, 40f);
            }

            bool handlingUtilityThrow = Time.time < _utilityThrowUntil;
            if (handlingUtilityThrow)
            {
                var uSlot = _entity.Inventory.ActiveSlot;
                var uDef = GetActiveWeaponDef();
                if (uSlot.itemType != SlotItemType.Weapon || uDef == null || uDef.category != WeaponCategory.Grenade
                    || uSlot.stackCount <= 0 || uSlot.stackCount < _utilityStartStack)
                {
                    _utilityThrowUntil = 0f;
                    handlingUtilityThrow = false;
                    float swapDist = _visibleEnemy != null ? Vector2.Distance(myPos, _visibleEnemy.transform.position) : 10f;
                    SelectBestWeaponForDistance(swapDist);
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
                    UpdateBuildingNavAssist(myPos, ref navGoal);
                    Vector2 toTarget = navGoal - myPos;
                    if (toTarget.magnitude > 0.7f)
                    {
                        desiredMove = SteerAroundObstacles(toTarget.normalized);
                        bool enemyClose = _difficulty == BotDifficulty.Pro && _visibleEnemy != null && Vector2.Distance(myPos, _visibleEnemy.transform.position) < 16f;
                        sprint = _state == BotState.RotateToZone && !enemyClose;
                    }
                    else if (_state == BotState.Loot)
                    {
                        if (Time.time < _ambushBushUntilTime && Vector2.Distance(myPos, _ambushBushPos) < 1.25f)
                        {
                            // Hold still inside stealth bush and scan outward
                            Vector2 bushLook = Quaternion.Euler(0f, 0f, _lookScanAngleOffset * 1.4f) * (_entity.AimDirection.sqrMagnitude > 0.01f ? _entity.AimDirection.normalized : Vector2.right);
                            SmoothAimToward(bushLook, 2.6f);
                        }
                        else
                        {
                            PickLootOrExploreTarget();
                        }
                    }
                    else if (_state == BotState.RotateToZone && IsDominationActive(out var domExecZone))
                    {
                        int standZ = GetStandingDomZoneIndex(domExecZone, myPos, out _);
                        if (standZ >= 0)
                            _moveTarget = GetInsideDomZonePatrolPoint(domExecZone, standZ);
                    }

                    if (handlingUtilityThrow)
                    {
                        SmoothAimToward(_utilityAimPos - myPos, 20f);
                        _entity.HandleTrigger(true, true);
                    }
                    else
                    {
                        if (desiredMove.sqrMagnitude > 0.01f)
                        {
                            // Human "Schulterblick" / corner check glance while navigating
                            Vector2 lookVec = _state == BotState.InvestigateSound
                                ? desiredMove
                                : (Vector2)(Quaternion.Euler(0f, 0f, _lookScanAngleOffset) * desiredMove);
                            SmoothAimToward(lookVec, 7.2f);
                        }
                        else if (_state == BotState.RotateToZone && IsDominationActive(out _))
                        {
                            Vector2 lookTarget = (Time.time - _lastSeenEnemyTime < 5.5f)
                                ? _lastKnownEnemyPos
                                : (_entity.TeamId == 0 ? new Vector2(28f, Mathf.Sin(Time.time * 1.1f + _aimNoiseSeed) * 16f) : new Vector2(-28f, Mathf.Sin(Time.time * 1.1f + _aimNoiseSeed) * 16f));
                            Vector2 watchDir = lookTarget - myPos;
                            if (watchDir.sqrMagnitude > 0.04f)
                                SmoothAimToward(watchDir, 4.5f);
                        }
                        _entity.HandleTrigger(false, false);
                    }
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

                    if (handlingUtilityThrow)
                    {
                        SmoothAimToward(_utilityAimPos - myPos, 20f);
                        _entity.HandleTrigger(true, true);
                        desiredMove = SteerAroundObstacles((myPos - (threatPos.sqrMagnitude > 0.01f ? threatPos : _utilityAimPos)).normalized);
                        sprint = true;
                    }
                    else if (inThreatLos && !coverTimedOut)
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

                        // Or pop a Smoke Cloud to cut enemy LOS before healing in safety!
                        if (_difficulty != BotDifficulty.Entspannt && Time.time >= _nextUtilityAttemptTime
                            && Random.value < _tacticalChance * 0.85f
                            && TryStartUtilityThrow(GrenadeEffectType.SmokeCloud, Vector2.Lerp(myPos, threatPos, 0.35f), 9.5f))
                        {
                            SmoothAimToward(_utilityAimPos - myPos, 20f);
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
                            UpdateBuildingNavAssist(myPos, ref coverGoal);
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
                        _entity.DesiredAimDistance = dist;

                        if (handlingUtilityThrow)
                        {
                            SmoothAimToward(_utilityAimPos - myPos, 22f);
                            _entity.HandleTrigger(true, true);
                            Vector2 throwDir = (_utilityAimPos - myPos).sqrMagnitude > 0.01f ? (_utilityAimPos - myPos).normalized : Vector2.right;
                            desiredMove = SteerAroundObstacles((new Vector2(-throwDir.y, throwDir.x) * _strafeSign - throwDir * 0.35f).normalized) * 0.8f;
                            break;
                        }

                        // Explosive barrel opportunism: blow up barrels next to exposed enemies!
                        Vector2 aimPoint = enemyPos;
                        if (_difficulty != BotDifficulty.Entspannt && Time.time >= _combatBarrelCheckUntil)
                        {
                            _combatBarrelCheckUntil = Time.time + 0.30f;
                            _combatBarrelTarget = TryFindNearbyExplosiveBarrel(myPos, enemyPos);
                        }
                        if (_combatBarrelTarget != null && _combatBarrelTarget.currentHealth > 0f && _combatBarrelTarget.currentHealth <= 115f
                            && Vector2.Distance(_combatBarrelTarget.transform.position, enemyPos) <= 3.35f
                            && HasLineOfSight(myPos, _combatBarrelTarget.transform.position))
                        {
                            aimPoint = _combatBarrelTarget.transform.position;
                        }
                        else if ((_difficulty == BotDifficulty.Pro || _difficulty == BotDifficulty.Schwitzer) && w != null && w.projectileSpeed > 5f && dist > 2.5f)
                        {
                            // Schwitzer (55%) & Pro (100%) lead projectiles based on observed enemy velocity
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

                        // Movement: keep preferred weapon range + dynamic confidence push + strafe
                        var profC = GetProfile(Personality);
                        GetDynamicConfidence(profC, out float dynCombatFlee, out float dynRushWeight);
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

                        // Tactical Shockwave / Molotov during live mid-range firefights (knock off cover/storm or flush with fire)
                        if (_difficulty != BotDifficulty.Entspannt && dist >= 5.5f && dist <= 13.5f
                            && Time.time >= _nextUtilityAttemptTime && Random.value < _tacticalChance * 0.42f)
                        {
                            var stormC = GameManager.Instance != null ? GameManager.Instance.StormZone : null;
                            bool nearStormEdge = stormC != null && Vector2.Distance(enemyPos, stormC.CurrentCenter) > stormC.CurrentRadius - 7f;
                            bool threwCombatUtility = nearStormEdge && TryStartUtilityThrow(GrenadeEffectType.ShockwavePush, enemyPos, 7.5f);
                            if (!threwCombatUtility && IsDominationActive(out _))
                                threwCombatUtility = TryStartUtilityThrow(GrenadeEffectType.ShockwavePush, enemyPos, 7.5f);
                            if (!threwCombatUtility && w != null && w.category != WeaponCategory.Shotgun)
                                threwCombatUtility = TryStartUtilityThrow(GrenadeEffectType.MolotovFire, enemyPos, 8.0f);
                            if (threwCombatUtility)
                            {
                                SmoothAimToward(_utilityAimPos - myPos, 20f);
                                _entity.HandleTrigger(true, true);
                                break;
                            }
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
                            : (dist < prefMin ? -dirToEnemy : (dist > prefMax ? dirToEnemy * dynRushWeight : Vector2.zero));

                        // Jiggle-peeking beside nearby cover for Pro / Schwitzer / Normal at mid-long range!
                        bool allowCoverPeek = (_difficulty == BotDifficulty.Pro || _difficulty == BotDifficulty.Schwitzer
                            || (_difficulty == BotDifficulty.Normal && dist > 8.5f))
                            && dist > 5.2f && Personality != BotPersonality.Rusher;

                        if (allowCoverPeek && Time.time >= _combatPeekScanUntil)
                        {
                            _combatPeekScanUntil = Time.time + 0.55f;
                            _hasCombatPeekPair = TryFindCombatPeekSpots(myPos, enemyPos, out _combatPeekCoverPos, out _combatPeekOutPos);
                        }

                        bool shouldSeekCombatCover = (_difficulty == BotDifficulty.Pro || _difficulty == BotDifficulty.Schwitzer)
                            && (_entity.IsReloading || (_difficulty == BotDifficulty.Pro && _entity.Health < Mathf.Max(42f, dynCombatFlee)));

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
                        else if (_hasCombatPeekPair && allowCoverPeek && (!IsDominationActive(out _) || dist > 8f))
                        {
                            // Peek out when weapon is ready to shoot; tuck behind cover during refire cooldown!
                            bool readyToPeek = _entity.IsWeaponReadyToFire || _burstFiring;
                            Vector2 peekGoal = readyToPeek ? _combatPeekOutPos : _combatPeekCoverPos;
                            Vector2 toPeek = peekGoal - myPos;
                            Vector2 flankBias = GetTeammateLineOverlapBias(myPos, dirToEnemy);
                            if (toPeek.sqrMagnitude > 0.20f)
                                desiredMove = SteerAroundObstacles((toPeek.normalized + flankBias * 0.45f).normalized);
                            else
                                desiredMove = SteerAroundObstacles((strafe * 0.45f + flankBias * 0.55f).normalized) * 0.65f;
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
                            Vector2 flankBias = _difficulty != BotDifficulty.Entspannt ? GetTeammateLineOverlapBias(myPos, dirToEnemy) : Vector2.zero;
                            Vector2 rawCombat = (radial * 0.7f + strafe * strafeWeight + flankBias * 0.75f);

                            // Domination combat leash: stay inside/push into active objective zone instead of drifting outside while fighting
                            if (IsDominationActive(out var domCombatGm) && _entity.Health > 36f)
                            {
                                int leashZ = GetStandingDomZoneIndex(domCombatGm, myPos, out bool leashNeedsCap);
                                if (leashZ < 0 && _domTargetZone >= 0 && _domTargetZone < 3)
                                {
                                    float dGoal = Vector2.Distance(myPos, domCombatGm.DominationZones[_domTargetZone].position);
                                    if (dGoal <= GameManager.DominationZoneRadius + 2.6f)
                                    {
                                        leashZ = _domTargetZone;
                                        var dzCheck = domCombatGm.DominationZones[leashZ];
                                        leashNeedsCap = dzCheck.ownerTeam != _entity.TeamId || dzCheck.contested || dzCheck.progress < 0.98f;
                                    }
                                }
                                if (leashZ >= 0 && leashNeedsCap)
                                {
                                    Vector2 zPos = domCombatGm.DominationZones[leashZ].position;
                                    float distFromZ = Vector2.Distance(myPos, zPos);
                                    if (distFromZ > GameManager.DominationZoneRadius - 1.25f)
                                        rawCombat += (zPos - myPos).normalized * 1.15f;
                                }
                            }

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
                    else if (Time.time < _bushCheckUntilTime)
                    {
                        // Suppressive "Bush-Check" burst into suspicious bush after taking stealth damage
                        Vector2 toBush = _bushCheckPos - myPos;
                        if (toBush.sqrMagnitude > 0.25f)
                        {
                            Vector2 bushDir = toBush.normalized;
                            float bushJitter = Mathf.Sin(Time.time * 9.5f + _aimNoiseSeed) * 6.5f;
                            SmoothAimToward(Quaternion.Euler(0f, 0f, bushJitter) * bushDir, _aimTrackSpeed);
                            desiredMove = SteerAroundObstacles((new Vector2(-bushDir.y, bushDir.x) * _strafeSign * 0.7f - bushDir * 0.3f).normalized);
                            if (Time.time >= _reactionReadyTime && Vector2.Angle(_entity.AimDirection, bushDir) < 20f)
                                _entity.HandleTrigger(true, true);
                            else
                                _entity.HandleTrigger(false, false);
                        }
                    }
                    else
                    {
                        Vector2 combatChaseGoal = _moveTarget;
                        UpdateBuildingNavAssist(myPos, ref combatChaseGoal);
                        Vector2 toLast = combatChaseGoal - myPos;
                        float distLast = toLast.magnitude;
                        float rawEnemyDist = Vector2.Distance(myPos, _moveTarget);
                        if (handlingUtilityThrow)
                        {
                            SmoothAimToward(_utilityAimPos - myPos, 20f);
                            _entity.HandleTrigger(true, true);
                        }
                        else if (rawEnemyDist > 4.8f && rawEnemyDist < 13.5f && Time.time > _nextUtilityAttemptTime && Time.time > _nextGrenadeAttemptTime
                            && Random.value < _tacticalChance && HasLineOfSight(myPos, _moveTarget)
                            && (TryStartUtilityThrow(GrenadeEffectType.FragExplosion, _moveTarget, 6.5f)
                                || TryStartUtilityThrow(GrenadeEffectType.MolotovFire, _moveTarget, 7.5f)))
                        {
                            SmoothAimToward(_utilityAimPos - myPos, 20f);
                            _entity.HandleTrigger(true, true);
                        }
                        else
                        {
                            if (distLast > 1.15f)
                            {
                                Vector2 chaseDir = toLast.normalized;
                                if ((_difficulty == BotDifficulty.Schwitzer || _difficulty == BotDifficulty.Pro) && Time.time >= _buildingExitUntilTime && !_hasRememberedHouseTarget)
                                    chaseDir = Quaternion.Euler(0, 0, (_difficulty == BotDifficulty.Pro ? 28f : 22f) * _strafeSign) * chaseDir;
                                desiredMove = SteerAroundObstacles(chaseDir);
                                if (_hasRememberedHouseTarget && distLast > 2.8f)
                                    sprint = true;
                                SmoothAimToward(toLast.normalized, _difficulty == BotDifficulty.Pro ? 16f : 12f);
                            }
                            _entity.HandleTrigger(false, false);
                        }
                    }
                    break;
            }

            // If actively breaking through a blocking window/wall, aim at it, stay aligned, and punch/shoot until destroyed!
            if (Time.time < _breakPropUntilTime && _visibleEnemy == null && !_entity.IsHealing && !handlingUtilityThrow)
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

            // Active Hazard Avoidance: dodge grenades, Molotov fire, and incoming killstreak warning rings!
            if (_difficulty != BotDifficulty.Entspannt && EvaluateActiveHazardDodge(myPos, out Vector2 dodgeVec, out bool imminentDanger))
            {
                if (_entity.IsHealing) _entity.CancelActiveAction();
                desiredMove = SteerAroundObstacles(dodgeVec);
                sprint = true;
                if (imminentDanger && Time.time >= _nextDashTime && _entity.Health > 10f)
                {
                    _nextDashTime = Time.time + 3.0f;
                    _entity.TriggerDash(dodgeVec);
                }
            }

            float moveSmoothRate = desiredMove.sqrMagnitude > 0.01f ? 8.5f : 12.0f;
            _smoothedMoveDir = Vector2.Lerp(_smoothedMoveDir, desiredMove, Time.deltaTime * moveSmoothRate);
            _entity.Move(_smoothedMoveDir, sprint);
        }

        private bool TryGetEnterableHouseAt(Vector2 pos, float expandMargin, out int houseIdx, out Rect houseRect)
        {
            houseIdx = -1;
            houseRect = default;
            var gm = GameManager.Instance;
            if (gm == null || gm.MapGenerator == null) return false;

            var houses = gm.MapGenerator.HouseBounds;
            var caves = gm.MapGenerator.CaveWallRects;
            for (int i = 0; i < houses.Count; i++)
            {
                Rect r = houses[i];
                bool isCaveWall = false;
                if (caves != null)
                {
                    for (int c = 0; c < caves.Count; c++)
                    {
                        Rect cr = caves[c];
                        if (Mathf.Abs(r.x - cr.x) < 0.08f && Mathf.Abs(r.y - cr.y) < 0.08f && Mathf.Abs(r.width - cr.width) < 0.08f)
                        {
                            isCaveWall = true;
                            break;
                        }
                    }
                }
                if (isCaveWall) continue;

                Rect expanded = new Rect(r.x - expandMargin, r.y - expandMargin, r.width + expandMargin * 2f, r.height + expandMargin * 2f);
                if (expanded.Contains(pos))
                {
                    houseIdx = i;
                    houseRect = r;
                    return true;
                }
            }
            return false;
        }

        private void TryRecordHouseSighting(Vector2 enemyPos)
        {
            if (_difficulty == BotDifficulty.Entspannt) return;
            if (!TryGetEnterableHouseAt(enemyPos, 0.25f, out _, out Rect enemyHouse)) return;

            if (_difficulty == BotDifficulty.Normal)
            {
                bool sameHouse = _hasRememberedHouseTarget && Mathf.Abs(_rememberedHouseRect.x - enemyHouse.x) < 0.2f && Mathf.Abs(_rememberedHouseRect.y - enemyHouse.y) < 0.2f;
                if (!sameHouse && Random.value > 0.60f) return;
            }

            float holdDuration = _difficulty switch
            {
                BotDifficulty.Pro => 28f,
                BotDifficulty.Schwitzer => 22f,
                _ => 13f
            };
            _hasRememberedHouseTarget = true;
            _rememberedHouseEnemyPos = enemyPos;
            _rememberedHouseRect = enemyHouse;
            _rememberedHouseUntil = Time.time + holdDuration;
        }

        private void UpdateBuildingNavAssist(Vector2 myPos, ref Vector2 navGoal)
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

            bool inHouse = TryGetEnterableHouseAt(myPos, 0.55f, out _, out Rect myHouse);
            bool goalInHouse = TryGetEnterableHouseAt(navGoal, 0.40f, out int goalHouseIdx, out Rect goalHouse);
            bool sameHouse = inHouse && goalInHouse
                && Mathf.Abs(myHouse.x - goalHouse.x) < 0.1f && Mathf.Abs(myHouse.y - goalHouse.y) < 0.1f;

            if ((!inHouse && !goalInHouse) || sameHouse) return;

            Vector2 dir = navGoal - myPos;
            float dist = dir.magnitude;
            if (dist < 1.2f) return;

            float wallCheckDist = (goalInHouse && !inHouse) ? Mathf.Min(dist, 9.0f) : Mathf.Min(dist, 5.5f);
            if (!IsBlocked(myPos, dir / dist, wallCheckDist)) return;

            bool enteringGoalHouse = goalHouseIdx >= 0 && !inHouse;
            Rect portalFilterRect = enteringGoalHouse ? goalHouse : default;
            if (TryFindBuildingExit(myPos, navGoal, out Vector2 portalPos, out DestructibleProp winTarget, enteringGoalHouse ? (Rect?)portalFilterRect : null))
            {
                _buildingExitTarget = portalPos;
                _buildingExitUntilTime = Time.time + 2.0f;
                navGoal = portalPos;
                AutoOpenOrBreakDoorWindowOnApproach(myPos, portalPos, winTarget);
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

        private bool TryFindBuildingExit(Vector2 myPos, Vector2 goalPos, out Vector2 bestExitPos, out DestructibleProp bestWindowProp, Rect? targetHouseBounds = null)
        {
            bestExitPos = Vector2.zero;
            bestWindowProp = null;
            float bestScore = float.MaxValue;

            int count = Physics2D.OverlapCircle(myPos, 13.5f, _allFilter, _overlapBuffer);
            Vector2 goalDir = (goalPos - myPos).sqrMagnitude > 0.1f ? (goalPos - myPos).normalized : Vector2.right;
            Rect houseExpand = default;
            bool filterByHouse = targetHouseBounds.HasValue;
            if (filterByHouse)
            {
                Rect r = targetHouseBounds.Value;
                houseExpand = new Rect(r.x - 1.45f, r.y - 1.45f, r.width + 2.9f, r.height + 2.9f);
            }

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;

                var door = col.GetComponentInParent<HouseDoor>();
                if (door != null)
                {
                    Vector2 doorPos = door.transform.position;
                    if (filterByHouse && !houseExpand.Contains(doorPos)) continue;
                    Vector2 toDoor = doorPos - myPos;
                    float distToDoor = toDoor.magnitude;
                    if (distToDoor < 0.25f || distToDoor > 13.5f) continue;

                    // Verify no unrelated solid wall blocks reaching this door
                    if (IsPathBlockedIgnoring(myPos, doorPos, door.gameObject)) continue;

                    // Compute a point slightly past the door toward goal so bot steps cleanly through the doorway
                    Vector2 stepDir = toDoor / distToDoor;
                    Vector2 exitPoint = doorPos + stepDir * 1.20f;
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
                    if (filterByHouse && !houseExpand.Contains(winPos)) continue;
                    Vector2 toWin = winPos - myPos;
                    float distToWin = toWin.magnitude;
                    if (distToWin < 0.25f || distToWin > 13.5f) continue;

                    if (IsPathBlockedIgnoring(myPos, winPos, dp.gameObject)) continue;

                    Vector2 stepDir = toWin / distToWin;
                    Vector2 exitPoint = winPos + stepDir * 1.20f;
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

        private bool IsDominationActive(out GameManager gm)
        {
            gm = GameManager.Instance;
            return gm != null && gm.IsDominationMode && gm.DominationZones != null && gm.DominationZones.Length == 3;
        }

        private int GetStandingDomZoneIndex(GameManager gm, Vector2 pos, out bool needsCaptureOrDefense)
        {
            needsCaptureOrDefense = false;
            if (gm == null || gm.DominationZones == null || gm.DominationZones.Length < 3)
                return -1;

            float thresh = GameManager.DominationZoneRadius - 0.35f;
            float threshSq = thresh * thresh;
            for (int z = 0; z < 3; z++)
            {
                var dz = gm.DominationZones[z];
                if ((dz.position - pos).sqrMagnitude <= threshSq)
                {
                    needsCaptureOrDefense = dz.ownerTeam != _entity.TeamId
                        || dz.contested
                        || (dz.capturingTeam >= 0 && dz.capturingTeam != _entity.TeamId)
                        || dz.progress < 0.98f;
                    return z;
                }
            }
            return -1;
        }

        private Vector2 GetInsideDomZonePatrolPoint(GameManager gm, int zIdx)
        {
            Vector2 center = gm.DominationZones[Mathf.Clamp(zIdx, 0, 2)].position;
            if (Time.time >= _domInsidePatrolUntil || _domInsideOffset.sqrMagnitude < 0.05f)
            {
                _domInsidePatrolUntil = Time.time + Random.Range(2.1f, 3.4f);
                Vector2 bestOff = Vector2.zero;
                float maxRad = Mathf.Max(1.45f, GameManager.DominationZoneRadius - 1.35f);
                for (int tries = 0; tries < 8; tries++)
                {
                    float ang = _aimNoiseSeed * 1.7f + tries * 0.785f + Time.time * 0.35f + Random.Range(-0.45f, 0.45f);
                    float rad = tries < 5
                        ? Random.Range(1.10f, maxRad)
                        : Random.Range(0.55f, Mathf.Min(1.65f, maxRad));
                    Vector2 candOff = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;
                    Vector2 candPos = center + candOff;

                    int hitCount = Physics2D.OverlapCircle(candPos, 0.45f, _solidFilter, _overlapBuffer);
                    bool blocked = false;
                    for (int h = 0; h < hitCount; h++)
                    {
                        var col = _overlapBuffer[h];
                        if (col != null && (col.CompareTag("Wall") || col.CompareTag("Obstacle")))
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (!blocked && !HasSolidWallBetween(center, candPos))
                    {
                        bestOff = candOff;
                        break;
                    }
                }
                _domInsideOffset = bestOff;
            }
            return center + _domInsideOffset;
        }

        private static bool HasSolidWallBetween(Vector2 a, Vector2 b)
        {
            if (!_graphFilterInit)
            {
                _graphFilterInit = true;
                _graphWallFilter = new ContactFilter2D();
                _graphWallFilter.SetLayerMask(~(1 << GameLayers.PickupLayer));
                _graphWallFilter.useTriggers = false;
            }
            Vector2 d = b - a;
            float dist = d.magnitude;
            if (dist < 0.35f) return false;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(a, 0.30f, d / dist, dist, _graphWallFilter.layerMask);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (col.CompareTag("Wall")) return true;
            }
            return false;
        }

        private static void EnsureTdmRouteGraph(GameManager gm)
        {
            if (gm == null || gm.MapGenerator == null) return;
            int ver = gm.MapGenerator.MapGenerationVersion;
            if (_cachedTdmGraphVersion == ver && _cachedTdmNodes.Length > 0)
                return;

            _cachedTdmGraphVersion = ver;
            var src = gm.MapGenerator.TdmRouteNodes;
            var unique = new List<Vector2>(src.Count + 6);
            void TryAddUnique(Vector2 pt)
            {
                for (int i = 0; i < unique.Count; i++)
                {
                    if ((unique[i] - pt).sqrMagnitude < 0.8f * 0.8f)
                        return;
                }
                unique.Add(pt);
            }

            for (int i = 0; i < src.Count; i++) TryAddUnique(src[i]);
            if (gm.DominationZones != null)
            {
                for (int z = 0; z < gm.DominationZones.Length; z++)
                    TryAddUnique(gm.DominationZones[z].position);
            }

            int n = unique.Count;
            _cachedTdmNodes = unique.ToArray();
            _cachedTdmAdj = new List<int>[n];
            for (int i = 0; i < n; i++) _cachedTdmAdj[i] = new List<int>(6);

            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (Vector2.Distance(_cachedTdmNodes[i], _cachedTdmNodes[j]) > 25.5f) continue;
                    if (!HasSolidWallBetween(_cachedTdmNodes[i], _cachedTdmNodes[j]))
                    {
                        _cachedTdmAdj[i].Add(j);
                        _cachedTdmAdj[j].Add(i);
                    }
                }
            }
        }

        private Vector2 ComputeDominationCorridorStep(GameManager gm, Vector2 myPos, Vector2 goalZone)
        {
            if (!HasSolidWallBetween(myPos, goalZone))
                return goalZone;

            if (Time.time < _domNavNextEvalTime && _domNavStepTarget.sqrMagnitude > 0.01f && Vector2.Distance(myPos, _domNavStepTarget) > 1.85f)
                return _domNavStepTarget;

            EnsureTdmRouteGraph(gm);
            int n = _cachedTdmNodes.Length;
            if (n == 0) return goalZone;

            // Dijkstra over the ~30 prebuilt corridor nodes from myPos -> goalZone
            float[] bestDist = new float[n];
            int[] firstHop = new int[n];
            bool[] visited = new bool[n];
            for (int i = 0; i < n; i++)
            {
                bestDist[i] = float.MaxValue;
                firstHop[i] = -1;
            }

            for (int i = 0; i < n; i++)
            {
                float d = Vector2.Distance(myPos, _cachedTdmNodes[i]);
                if (d > 26f) continue;
                if (!HasSolidWallBetween(myPos, _cachedTdmNodes[i]))
                {
                    bestDist[i] = d;
                    firstHop[i] = i;
                }
            }

            for (int step = 0; step < n; step++)
            {
                int u = -1;
                float uCost = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (!visited[i] && bestDist[i] < uCost)
                    {
                        uCost = bestDist[i];
                        u = i;
                    }
                }
                if (u < 0) break;
                visited[u] = true;

                var nbrs = _cachedTdmAdj[u];
                for (int k = 0; k < nbrs.Count; k++)
                {
                    int v = nbrs[k];
                    if (visited[v]) continue;
                    float cand = uCost + Vector2.Distance(_cachedTdmNodes[u], _cachedTdmNodes[v]);
                    if (cand < bestDist[v])
                    {
                        bestDist[v] = cand;
                        firstHop[v] = firstHop[u];
                    }
                }
            }

            int chosenFirst = -1;
            float bestTotal = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (firstHop[i] < 0 || bestDist[i] >= float.MaxValue * 0.5f) continue;
                float dToGoal = Vector2.Distance(_cachedTdmNodes[i], goalZone);
                if (dToGoal > 26f) continue;
                if (dToGoal < 1.2f || !HasSolidWallBetween(_cachedTdmNodes[i], goalZone))
                {
                    float total = bestDist[i] + dToGoal;
                    if (total < bestTotal)
                    {
                        bestTotal = total;
                        chosenFirst = firstHop[i];
                    }
                }
            }

            Vector2 nextStep = chosenFirst >= 0 ? _cachedTdmNodes[chosenFirst] : goalZone;
            if (Vector2.Distance(myPos, nextStep) < 1.6f && chosenFirst >= 0)
            {
                // Already standing on first hop — look one step further toward goalZone
                var nbrs = _cachedTdmAdj[chosenFirst];
                float bestN = Vector2.Distance(nextStep, goalZone);
                for (int k = 0; k < nbrs.Count; k++)
                {
                    int nb = nbrs[k];
                    float dGoal = Vector2.Distance(_cachedTdmNodes[nb], goalZone);
                    if (dGoal < bestN)
                    {
                        bestN = dGoal;
                        nextStep = _cachedTdmNodes[nb];
                    }
                }
            }

            _domNavStepTarget = nextStep;
            _domNavNextEvalTime = Time.time + 0.55f;
            return nextStep;
        }

        private void AssignDominationObjective(GameManager gm, Vector2 myPos)
        {
            if (gm == null || gm.DominationZones == null || gm.DominationZones.Length < 3) return;

            // 1. Finish capturing/defending any zone we're already inside
            int standZ = GetStandingDomZoneIndex(gm, myPos, out bool standNeedsCap);
            if (standZ >= 0 && standNeedsCap)
            {
                _domTargetZone = standZ;
                _domZoneHoldUntil = Time.time + 3.5f;
                _moveTarget = GetInsideDomZonePatrolPoint(gm, standZ);
                return;
            }

            // 2. Gather fair allied & public scoreboard context (never reading enemy positions!)
            int[] allyTargeting = new int[3];
            int teamTotal = 1;
            var all = gm.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var mate = all[i];
                if (mate == null || mate == _entity || !mate.IsAlive || !_entity.IsSameTeam(mate)) continue;
                teamTotal++;
                int mateZ = -1;
                if (mate.Bot != null && mate.Bot._domTargetZone >= 0 && mate.Bot._domTargetZone < 3)
                {
                    mateZ = mate.Bot._domTargetZone;
                }
                else
                {
                    for (int z = 0; z < 3; z++)
                    {
                        if (((Vector2)mate.transform.position - gm.DominationZones[z].position).sqrMagnitude <= GameManager.DominationZoneRadius * GameManager.DominationZoneRadius)
                        {
                            mateZ = z;
                            break;
                        }
                    }
                }
                if (mateZ >= 0 && mateZ < 3)
                    allyTargeting[mateZ]++;
            }

            int ownedCount = 0;
            bool anyEmergencyAttacked = false;
            for (int z = 0; z < 3; z++)
            {
                var dz = gm.DominationZones[z];
                if (dz.ownerTeam == _entity.TeamId)
                {
                    ownedCount++;
                    if (dz.contested || (dz.capturingTeam >= 0 && dz.capturingTeam != _entity.TeamId) || dz.progress < 0.90f)
                        anyEmergencyAttacked = true;
                }
            }

            bool curValid = _domTargetZone >= 0 && _domTargetZone < 3;
            bool curStillNeedsAction = curValid && (
                gm.DominationZones[_domTargetZone].ownerTeam != _entity.TeamId ||
                gm.DominationZones[_domTargetZone].contested ||
                gm.DominationZones[_domTargetZone].progress < 0.98f);

            // Commit to current uncaptured/contested target until reached/captured or timeout, unless an emergency defense triggers nearby
            bool emergencySwitch = anyEmergencyAttacked && (!curValid || gm.DominationZones[_domTargetZone].ownerTeam != _entity.TeamId);
            if (!curValid || Time.time >= _domZoneHoldUntil || !curStillNeedsAction || (emergencySwitch && Random.value < 0.35f))
            {
                bool isDefender = Personality == BotPersonality.Camper || Personality == BotPersonality.Prepared ||
                                  Personality == BotPersonality.LongRangeAce || Personality == BotPersonality.Coward;
                bool isAggressor = Personality == BotPersonality.Rusher || Personality == BotPersonality.Confident ||
                                   Personality == BotPersonality.Proud || Personality == BotPersonality.Stalker ||
                                   Personality == BotPersonality.CloseRangeAce || Personality == BotPersonality.ThirdPartyLover;

                int homeZ = _entity.TeamId == 0 ? 0 : 2;
                int desiredCapSoft = Mathf.Max(2, Mathf.CeilToInt(teamTotal * 0.45f));
                int desiredDefSoft = Mathf.Max(1, Mathf.FloorToInt(teamTotal * 0.28f));

                float bestDomScore = float.MinValue;
                int bestZ = (_entity.CombatantIndex + _tdmSpawnCycles) % 3;

                for (int z = 0; z < 3; z++)
                {
                    var dz = gm.DominationZones[z];
                    float dZone = Vector2.Distance(myPos, dz.position);
                    bool isMine = dz.ownerTeam == _entity.TeamId;
                    bool attacked = isMine && (dz.contested || (dz.capturingTeam >= 0 && dz.capturingTeam != _entity.TeamId) || dz.progress < 0.92f);
                    bool friendlyCapping = !isMine && dz.capturingTeam == _entity.TeamId && dz.progress > 0.08f;

                    float sc = 0f;
                    if (attacked)
                    {
                        sc += 68f + (dz.progress < 0.55f ? 18f : 0f);
                    }
                    else if (!isMine)
                    {
                        sc += dz.ownerTeam < 0 ? 54f : 44f;
                        if (friendlyCapping) sc += 16f + dz.progress * 18f;
                        if (dz.contested) sc += 12f;
                        if (ownedCount == 0 && z == homeZ)
                            sc += allyTargeting[z] < 3 ? 28f : -24f;
                    }
                    else
                    {
                        sc += ownedCount >= 2 ? 22f : 4f;
                        if (isDefender) sc += 18f + (z == 1 ? 10f : 0f);
                        if (isAggressor) sc -= 16f;
                    }

                    int softCap = (isMine && !attacked) ? desiredDefSoft : desiredCapSoft;
                    int crowd = allyTargeting[z];
                    if (crowd >= softCap)
                        sc -= (crowd - softCap + 1) * 20f;
                    else
                        sc -= crowd * 4.5f;

                    if (((_entity.CombatantIndex + _tdmSpawnCycles) % 3) == z) sc += 7f;
                    sc -= dZone * 0.42f;
                    sc += Random.Range(0f, 5f);

                    if (sc > bestDomScore)
                    {
                        bestDomScore = sc;
                        bestZ = z;
                    }
                }

                if (bestZ != _domTargetZone)
                {
                    _domTargetZone = bestZ;
                    _domNavNextEvalTime = 0f;
                }
                _domZoneHoldUntil = Time.time + Random.Range(11f, 16f);
            }

            Vector2 targetZonePos = gm.DominationZones[_domTargetZone].position;
            if (Vector2.Distance(myPos, targetZonePos) <= GameManager.DominationZoneRadius + 1.2f)
            {
                _moveTarget = GetInsideDomZonePatrolPoint(gm, _domTargetZone);
            }
            else
            {
                Vector2 step = ComputeDominationCorridorStep(gm, myPos, targetZonePos);
                _moveTarget = Vector2.Distance(step, targetZonePos) < 1.0f
                    ? GetInsideDomZonePatrolPoint(gm, _domTargetZone)
                    : step;
            }
        }

        private void PickLootOrExploreTarget()
        {
            Vector2 myPos = transform.position;
            float bestScore = float.MaxValue;
            Vector2 bestPos = myPos;
            bool foundLoot = false;

            var gmLoot = GameManager.Instance;
            bool inGunGame = gmLoot != null && gmLoot.IsGunGameMode;
            bool inDomMode = gmLoot != null && gmLoot.IsDominationMode;
            bool hasWeapon = HasWeaponInInventory();
            bool urgentNeedHealInDom = inDomMode && _entity.Health < 55f && !HasHealInInventory();
            float scanRadius = inGunGame
                ? 0f
                : (inDomMode
                    ? (!hasWeapon ? 24f : (urgentNeedHealInDom ? 10f : 0f))
                    : ((gmLoot != null && gmLoot.IsFfaMode && !hasWeapon) ? 28f : 18f));

            int count = scanRadius > 0.1f ? Physics2D.OverlapCircle(myPos, scanRadius, _allFilter, _overlapBuffer) : 0;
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
                    if (inDomMode && hasWeapon && p.kind != PickupKind.Heal) continue;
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
            if (!inDomMode && Time.time < _lootWaypointUntilTime && Vector2.Distance(myPos, _moveTarget) > 2.2f)
                return;

            // Explore map waypoints biased toward safe zone (or TDM lanes/Mitte in TDM)
            var gm = GameManager.Instance;
            if (gm != null && gm.MapGenerator != null)
            {
                if (gm.IsTdmMode)
                {
                    if (gm.IsDominationMode && gm.DominationZones != null && gm.DominationZones.Length == 3)
                    {
                        AssignDominationObjective(gm, myPos);
                        _lootWaypointUntilTime = Time.time + 1.6f;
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
            var gmLootInt = GameManager.Instance;
            bool squadPingReady = gmLootInt != null && !gmLootInt.IsTdmMode && gmLootInt.LocalPlayer != null
                && gmLootInt.LocalPlayer != _entity && _entity.IsSameTeam(gmLootInt.LocalPlayer) && Time.time >= _nextBotPingTime;

            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    if (squadPingReady && chest.IsSupplyDrop)
                        TryPlaceSquadPingForTeam(gmLootInt, chest.transform.position, 14f);
                    chest.Open(_entity);
                    return;
                }

                var pickup = c.GetComponent<PickupItem>();
                if (pickup != null)
                {
                    if (WantsPickup(pickup))
                    {
                        bool canSwap = !_entity.Inventory.HasFreeSlot() && pickup.kind == PickupKind.Weapon && IsBetterThanWorstWeapon(pickup);
                        pickup.TryPickUp(_entity, canSwap);
                    }
                    else if (squadPingReady && pickup.kind == PickupKind.Weapon && pickup.rarity >= ItemRarity.Epic)
                    {
                        TryPlaceSquadPingForTeam(gmLootInt, pickup.transform.position, 16f);
                        squadPingReady = false;
                    }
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
            if (GameManager.Instance != null && GameManager.Instance.IsGunGameMode) return false;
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
            bool allowKnifePrimary = GameManager.Instance != null && GameManager.Instance.IsGunGameMode;
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon)
                {
                    if (s.itemId == "melee_knife" && !allowKnifePrimary) continue; // Knife is last-resort emergency outside GunGame
                    var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (def == null || def.category == WeaponCategory.Placeable || def.category == WeaponCategory.HandShield) continue;
                    if (def.UsesPercentageDurability ? s.ammoInMag <= 0 : (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable &&
                        s.ammoInMag <= 0 && _entity.Inventory.GetAmmoReserve(def.ammoType) <= 0))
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
                if (def.UsesPercentageDurability ? s.ammoInMag <= 0 : (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable && s.ammoInMag <= 0 && _entity.Inventory.GetAmmoReserve(def.ammoType) <= 0))
                    continue;

                float rangeFit = (dist >= def.botPreferredMinRange && dist <= def.botPreferredMaxRange) ? 25f : -Mathf.Abs(dist - (def.botPreferredMinRange + def.botPreferredMaxRange) * 0.5f);
                float aceBonus = ScoreWeaponForPersonality(def, s.rarity) * 0.65f;
                bool gunGameMode = GameManager.Instance != null && GameManager.Instance.IsGunGameMode;
                float knifePenalty = (!gunGameMode && s.itemId == "melee_knife") ? -500f : (def.category == WeaponCategory.HandShield ? -120f : ((s.itemId == "relic_voidkatana" || s.itemId == "relic_chakram") ? 28f : (s.itemId == "melee_chainsaw" ? 18f : ((def.category == WeaponCategory.Melee && !gunGameMode) ? -10f : 5f))));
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
            if (def.isRelic) baseScore += 65;
            if (def.specialEffect == WeaponSpecialEffect.ChronoSurge || def.specialEffect == WeaponSpecialEffect.GravityVortex) baseScore += 18;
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
                    else if (def.category == WeaponCategory.Shotgun || (def.category == WeaponCategory.Melee && !def.isRelic)) baseScore -= 25;
                    break;
                case BotPersonality.Rusher:
                    if (def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.SMG || def.isRelic) baseScore += 18;
                    break;
            }
            return baseScore;
        }

        private void GetDynamicConfidence(PersonalityProfile prof, out float effFleeHp, out float effRushWeight)
        {
            effFleeHp = prof.fleeHpThreshold;
            effRushWeight = prof.rushPushWeight;

            float ehp = _entity.Health + _entity.Shield;
            bool hotStreak = Time.time < _confidenceHotUntil;

            if (hotStreak && ehp > 85f)
            {
                effFleeHp = Mathf.Max(8f, effFleeHp - 10f);
                effRushWeight += 0.28f;
            }
            else if (_entity.Shield <= 5f && !HasHealInInventory() && _entity.Health < 70f)
            {
                effFleeHp += 12f;
                effRushWeight = Mathf.Max(0.25f, effRushWeight - 0.25f);
            }
        }

        private void TryProactiveReload()
        {
            if (_entity.IsHealing || _entity.IsReloading) return;
            var s = _entity.Inventory.ActiveSlot;
            if (s.itemType != SlotItemType.Weapon) return;
            var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
            if (def == null || def.UsesPercentageDurability || def.magazineSize <= 0 || def.ammoType == AmmoType.None || def.ammoType == AmmoType.Consumable) return;
            if (s.ammoInMag < Mathf.CeilToInt(def.magazineSize * 0.65f) && _entity.Inventory.GetAmmoReserve(def.ammoType) > 0)
            {
                _entity.TryStartReload();
            }
        }

        private bool TrySelectGrenadeByEffect(GrenadeEffectType effect)
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon && s.stackCount > 0)
                {
                    var w = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (w != null && w.category == WeaponCategory.Grenade && w.grenadeEffect == effect)
                    {
                        _utilityStartStack = s.stackCount;
                        _entity.Inventory.SelectSlot(i);
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TryStartUtilityThrow(GrenadeEffectType effect, Vector2 aimWorldPos, float cooldown = 6.5f)
        {
            if (!TrySelectGrenadeByEffect(effect)) return false;
            _utilityAimPos = aimWorldPos;
            _utilityThrowUntil = Time.time + 0.56f;
            _nextUtilityAttemptTime = Time.time + cooldown;
            _nextGrenadeAttemptTime = Time.time + cooldown;
            return true;
        }

        private DestructibleProp TryFindNearbyExplosiveBarrel(Vector2 myPos, Vector2 enemyPos)
        {
            int count = Physics2D.OverlapCircle(enemyPos, 3.35f, _solidFilter, _overlapBuffer);
            DestructibleProp bestBarrel = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;
                var prop = col.GetComponent<DestructibleProp>();
                if (prop == null || !prop.isExplosiveBarrel || prop.currentHealth <= 0f || prop.currentHealth > 115f)
                    continue;

                Vector2 bPos = prop.transform.position;
                if (Vector2.Distance(myPos, bPos) < 3.4f) continue; // Don't blow ourselves up!
                float dEnemy = Vector2.Distance(enemyPos, bPos);
                if (dEnemy < bestDist && HasLineOfSight(myPos, bPos))
                {
                    bestDist = dEnemy;
                    bestBarrel = prop;
                }
            }
            return bestBarrel;
        }

        private bool TryFindCombatPeekSpots(Vector2 myPos, Vector2 enemyPos, out Vector2 coverSpot, out Vector2 peekSpot)
        {
            coverSpot = Vector2.zero;
            peekSpot = Vector2.zero;
            int count = Physics2D.OverlapCircle(myPos, 5.5f, _solidFilter, _overlapBuffer);
            float bestScore = float.MaxValue;
            Vector2 toEnemy = (enemyPos - myPos);
            if (toEnemy.sqrMagnitude < 1f) return false;
            Vector2 sideAxis = new Vector2(-toEnemy.y, toEnemy.x).normalized;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null || col.isTrigger || col.gameObject == gameObject) continue;
                if (!col.CompareTag("Wall") && !col.CompareTag("Obstacle")) continue;

                Vector2 cCenter = col.bounds.center;
                Vector2 fromThreat = (cCenter - enemyPos).normalized;
                float edge = Mathf.Max(col.bounds.extents.x, col.bounds.extents.y) + 0.95f;
                Vector2 candCover = cCenter + fromThreat * edge;

                if (HasLineOfSight(candCover, enemyPos)) continue;
                float dCover = Vector2.Distance(myPos, candCover);
                if (dCover > 5.0f || dCover >= bestScore) continue;

                float sideStep = Mathf.Max(col.bounds.extents.x, col.bounds.extents.y) + 1.15f;
                Vector2 candA = candCover + sideAxis * sideStep;
                Vector2 candB = candCover - sideAxis * sideStep;

                Vector2 validPeek = Vector2.zero;
                bool hasPeek = false;
                if (HasLineOfSight(candA, enemyPos) && !IsBlocked(candCover, (candA - candCover).normalized, sideStep * 0.9f))
                {
                    validPeek = candA;
                    hasPeek = true;
                }
                else if (HasLineOfSight(candB, enemyPos) && !IsBlocked(candCover, (candB - candCover).normalized, sideStep * 0.9f))
                {
                    validPeek = candB;
                    hasPeek = true;
                }

                if (hasPeek)
                {
                    bestScore = dCover;
                    coverSpot = candCover;
                    peekSpot = validPeek;
                }
            }
            return bestScore < float.MaxValue;
        }

        private Vector2 GetTeammateLineOverlapBias(Vector2 myPos, Vector2 dirToEnemy)
        {
            var gmBias = GameManager.Instance;
            if (gmBias == null) return Vector2.zero;
            Vector2 rightPerp = new Vector2(-dirToEnemy.y, dirToEnemy.x);
            Vector2 bias = Vector2.zero;
            var all = gmBias.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var mate = all[i];
                if (mate == null || mate == _entity || !mate.IsAlive || mate.IsDowned || !_entity.IsSameTeam(mate)) continue;
                Vector2 toMate = (Vector2)mate.transform.position - myPos;
                float d = toMate.magnitude;
                if (d > 4.2f || d < 0.05f) continue;

                // Push laterally away from doorway/corridor teammates so we naturally form a crossfire
                float sideDot = Vector2.Dot(toMate, rightPerp);
                float pushSign = sideDot >= 0f ? -1f : 1f;
                bias += rightPerp * (pushSign * (1f - d / 4.2f));
            }
            return bias.sqrMagnitude > 1f ? bias.normalized : bias;
        }

        private bool EvaluateActiveHazardDodge(Vector2 myPos, out Vector2 dodgeDir, out bool isImminent)
        {
            dodgeDir = Vector2.zero;
            isImminent = false;
            Vector2 escapeAccum = Vector2.zero;
            float maxUrgency = 0f;

            // 1. Incoming live thrown grenades
            var nades = Projectile.ActiveGrenadeThreats;
            for (int i = 0; i < nades.Count; i++)
            {
                var p = nades[i];
                if (p == null) continue;
                float rad = Mathf.Max(2.8f, p.ExplosionRadius) + 1.4f;
                Vector2 away = myPos - (Vector2)p.transform.position;
                float d = away.magnitude;
                if (d < rad)
                {
                    float urgency = 1f - d / rad;
                    escapeAccum += (d > 0.05f ? away / d : new Vector2(_strafeSign, 0.5f).normalized) * (1.2f + urgency * 2.0f);
                    if (urgency > maxUrgency) maxUrgency = urgency;
                    if (p.EffectType != GrenadeEffectType.SmokeCloud) isImminent = true;
                }
            }

            // 2. Active Molotov fire pools
            var fires = FireHazardZone.ActiveZones;
            for (int i = 0; i < fires.Count; i++)
            {
                var fz = fires[i];
                if (fz == null) continue;
                if (fz.Owner != null && fz.Owner != _entity && _entity.IsSameTeam(fz.Owner)) continue;
                float rad = Mathf.Max(2.2f, fz.Radius) + 1.0f;
                Vector2 away = myPos - (Vector2)fz.transform.position;
                float d = away.magnitude;
                if (d < rad)
                {
                    float urgency = 1f - d / rad;
                    escapeAccum += (d > 0.05f ? away / d : Vector2.right) * (1.4f + urgency * 2.2f);
                    if (urgency > maxUrgency) maxUrgency = urgency;
                }
            }

            // 3. Incoming Mortar / Orbital strike warning rings
            var rings = KillstreakWarningRing.ActiveRings;
            for (int i = 0; i < rings.Count; i++)
            {
                var ring = rings[i];
                if (ring == null) continue;
                if (ring.SafeTeamId >= 0 && ring.SafeTeamId == _entity.TeamId) continue;
                float rad = Mathf.Max(2.5f, ring.Radius) + 1.25f;
                Vector2 away = myPos - (Vector2)ring.transform.position;
                float d = away.magnitude;
                if (d < rad)
                {
                    float urgency = (1f - d / rad) + (ring.IsImminent ? 0.5f : 0f);
                    escapeAccum += (d > 0.05f ? away / d : new Vector2(_strafeSign, -0.5f).normalized) * (1.3f + urgency * 2.4f);
                    if (urgency > maxUrgency) maxUrgency = urgency;
                    if (ring.IsImminent) isImminent = true;
                }
            }

            if (escapeAccum.sqrMagnitude > 0.01f)
            {
                dodgeDir = escapeAccum.normalized;
                if (maxUrgency > 0.55f) isImminent = true;
                return true;
            }
            return false;
        }

        private bool TryFindAmbushBush(Vector2 myPos, StormZoneController zone, out Vector2 bushPos)
        {
            bushPos = myPos;
            var bushes = StealthBush.ActiveBushes;
            float bestScore = float.MaxValue;

            for (int i = 0; i < bushes.Count; i++)
            {
                var b = bushes[i];
                if (b == null) continue;
                Vector2 bp = b.transform.position;
                if (zone != null && !zone.IsInsideNextZone(bp)) continue;
                float d = Vector2.Distance(myPos, bp);
                if (d > 14f) continue;

                // Don't stack two teammates inside the same bush
                bool crowded = false;
                var all = GameManager.Instance != null ? GameManager.Instance.AllCombatants : null;
                if (all != null)
                {
                    for (int m = 0; m < all.Count; m++)
                    {
                        var mate = all[m];
                        if (mate == null || mate == _entity || !mate.IsAlive) continue;
                        if (_entity.IsSameTeam(mate) && Vector2.Distance(mate.transform.position, bp) < 2.2f)
                        {
                            crowded = true;
                            break;
                        }
                    }
                }
                if (crowded) continue;

                if (d < bestScore)
                {
                    bestScore = d;
                    bushPos = bp;
                }
            }
            return bestScore < float.MaxValue;
        }

        private void TryPlaceSquadPingForTeam(GameManager gm, Vector2 worldPos, float cooldown)
        {
            if (gm == null || Time.time < _nextBotPingTime) return;
            for (int p = 0; p < gm.ActiveSquadPings.Count; p++)
            {
                var sp = gm.ActiveSquadPings[p];
                if (sp.expiresAt > Time.time && sp.teamId == _entity.TeamId && Vector2.Distance(sp.position, worldPos) < 9.5f)
                    return;
            }
            _nextBotPingTime = Time.time + cooldown;
            gm.PlaceSquadPing(worldPos, _entity);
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
