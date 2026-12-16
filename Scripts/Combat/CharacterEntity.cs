using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class CharacterEntity : MonoBehaviour
    {
        public string PlayerName { get; private set; }
        public bool IsHumanPlayer { get; private set; }
        public bool IsRemoteHuman { get; set; }
        public int CombatantIndex { get; set; } = -1;
        public ulong NetworkOwnerClientId { get; set; }
        public int TeamId { get; private set; }

        public static bool IsClientSession =>
            NetworkSessionManager.Instance != null &&
            NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
            GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;
        public bool IsAlive { get; private set; } = true;
        public bool IsDowned { get; private set; }
        public float DownedHealth { get; private set; } = 100f;
        public float ReviveProgress { get; private set; }

        public bool IsSameTeam(CharacterEntity other) => other != null && TeamId == other.TeamId;

        // 100 Health + 100 Shield + temporary Overshield
        public float Health { get; private set; } = 100f;
        public float Shield { get; private set; } = 0f;
        public float Overshield { get; private set; } = 0f;
        public float OvershieldTimeLeft { get; private set; } = 0f;
        public const float MaxHealth = 100f;
        public const float MaxShield = 100f;
        public const float MaxOvershield = 50f;

        public int Kills { get; set; }
        public int Assists { get; set; }
        public float DamageDealt { get; set; }
        public int ShotsFired { get; set; }
        public int ShotsHit { get; set; }
        public int ChestsOpened { get; set; }
        public CharacterEntity LastKiller { get; private set; }
        public WeaponDefinition LastUsedCombatWeaponDef { get; private set; }
        public Vector2 AimDirection { get; set; } = Vector2.right;
        public float DesiredAimDistance { get; set; } = 12f;

        public float LastDealtCombatDamageTime { get; private set; } = -99f;

        public void RecordHumanDamageDealt(float dmg)
        {
            DamageDealt += dmg;
            ShotsHit++;
            LastDealtCombatDamageTime = Time.unscaledTime;
            if (IsHumanPlayer && dmg > 0f)
                ProgressionQuestSystem.RecordDamageDealt(dmg);
        }

        // Roguelike Kill-Milestone Augments (every 4 kills)
        public readonly Dictionary<AugmentId, int> Augments = new Dictionary<AugmentId, int>();
        public readonly List<AugmentId> CurrentAugmentOffer = new List<AugmentId>();
        public int PendingAugmentChoices { get; private set; }
        private float _combatProximityScanTimer;
        private bool _cachedCombatThreat;
        private static readonly RaycastHit2D[] _losWallBuffer = new RaycastHit2D[12];
        private static ContactFilter2D _losWallFilter;
        private static bool _losWallFilterInit;

        private bool HasWallBetween(Vector2 a, Vector2 b)
        {
            if (!_losWallFilterInit)
            {
                _losWallFilter = new ContactFilter2D
                {
                    useLayerMask = true,
                    layerMask = ~(1 << GameLayers.PickupLayer),
                    useTriggers = false
                };
                _losWallFilterInit = true;
            }
            Vector2 delta = b - a;
            float dist = delta.magnitude;
            if (dist <= 0.05f) return false;
            int hits = Physics2D.Raycast(a, delta / dist, _losWallFilter, _losWallBuffer, dist);
            for (int i = 0; i < hits; i++)
            {
                var col = _losWallBuffer[i].collider;
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (col.CompareTag("Wall") || col.CompareTag("Obstacle"))
                    return true;
            }
            return false;
        }

        public int GetAugmentRank(AugmentId id) => Augments.TryGetValue(id, out int r) ? r : 0;

        public void AddAugment(AugmentId id)
        {
            Augments[id] = GetAugmentRank(id) + 1;
        }

        public void RestoreEndlessAugments(Dictionary<AugmentId, int> saved, int pendingChoices)
        {
            if (saved != null)
            {
                foreach (var kv in saved)
                    Augments[kv.Key] = kv.Value;
            }
            if (pendingChoices > 0)
            {
                PendingAugmentChoices += pendingChoices;
                if (CurrentAugmentOffer.Count == 0)
                    CurrentAugmentOffer.AddRange(AugmentDatabase.RollOptions(5));
            }
        }

        public void EnsurePendingAugmentOffer()
        {
            if (PendingAugmentChoices > 0 && CurrentAugmentOffer.Count == 0)
                CurrentAugmentOffer.AddRange(AugmentDatabase.RollOptions(5));
        }

        public bool IsInActiveCombat()
        {
            if (!IsAlive || IsDowned) return false;
            var gm = GameManager.Instance;
            if (gm != null && (gm.IsLobbyDemo || gm.IsShootingRange || gm.IsTdmMode))
                return false;

            float now = Time.unscaledTime;
            if (now - LastDamageEventTime < 4.5f) return true;
            if (now - LastDealtCombatDamageTime < 4.2f) return true;
            if (now - LastFireUnscaledTime < 3.6f) return true;

            if (now >= _combatProximityScanTimer)
            {
                _combatProximityScanTimer = now + 0.16f;
                _cachedCombatThreat = false;
                var all = gm != null ? gm.AllCombatants : null;
                if (all != null)
                {
                    Vector2 myPos = transform.position;
                    for (int i = 0; i < all.Count; i++)
                    {
                        var other = all[i];
                        if (other == null || !other.IsAlive || other == this || IsSameTeam(other) || other.IsDropping) continue;
                        float dSq = ((Vector2)other.transform.position - myPos).sqrMagnitude;
                        if (dSq > 13.5f * 13.5f) continue;

                        bool recentShotOrHit = (now - other.LastFireUnscaledTime < 2.2f) || (now - other.LastDamageEventTime < 2.2f);
                        bool visibleHostile = other.IsVisibleToLocalPlayer && !other.IsHiddenInBush(myPos) &&
                            !HasWallBetween(myPos, other.transform.position);
                        if (recentShotOrHit || (visibleHostile && dSq <= 11.5f * 11.5f))
                        {
                            _cachedCombatThreat = true;
                            break;
                        }
                    }
                }
            }
            return _cachedCombatThreat;
        }

        public bool CanShowAugmentPickerNow()
        {
            return IsAlive && !IsDowned && !IsDropping && !IsInActiveCombat();
        }

        public void ChooseAugmentOption(int index)
        {
            if (index < 0 || index >= CurrentAugmentOffer.Count) return;
            AugmentId chosen = CurrentAugmentOffer[index];
            AddAugment(chosen);
            CurrentAugmentOffer.Clear();
            PendingAugmentChoices = Mathf.Max(0, PendingAugmentChoices - 1);
            if (IsHumanPlayer)
                SoundLibrary.Play2D("pickup", 0.58f, 0.04f);

#if UNITY_RELAY_ENABLED
            if (IsClientSession && IsHumanPlayer && RelayMatchSync.Instance != null)
                RelayMatchSync.Instance.SendClientChooseAugment(CombatantIndex, (int)chosen);
#endif

            if (PendingAugmentChoices > 0)
            {
                CurrentAugmentOffer.AddRange(AugmentDatabase.RollOptions(5));
                if (CanShowAugmentPickerNow())
                    GameManager.Instance?.UI?.ShowAugmentPicker(CurrentAugmentOffer, this);
                else
                    GameManager.Instance?.UI?.HideAugmentPicker();
            }
            else
            {
                GameManager.Instance?.UI?.HideAugmentPicker();
            }
        }

        public int CurrentKillstreak { get; private set; }
        public bool IsOverdriveActive => _overdriveTimer > 0f;
        public float OverdriveTimeLeft => _overdriveTimer;
        private readonly bool[] _streakEarnedInCycle = new bool[5];
        private readonly bool[] _carriedStreakFromPrevLife = new bool[5];
        private readonly List<TdmKillstreakType> _readyKillstreaks = new List<TdmKillstreakType>(5);
        public IReadOnlyList<TdmKillstreakType> ReadyKillstreaks => _readyKillstreaks;
        public bool HasReadyKillstreak => _readyKillstreaks.Count > 0;

        public bool HasEarnedStreakTierThisLife(int tierIdx) =>
            tierIdx >= 0 && tierIdx < _streakEarnedInCycle.Length && _streakEarnedInCycle[tierIdx];

        public bool IsKillstreakReady(TdmKillstreakType type) => _readyKillstreaks.Contains(type);

        private void ResetAllKillstreakState()
        {
            CurrentKillstreak = 0;
            _overdriveTimer = 0f;
            _readyKillstreaks.Clear();
            System.Array.Clear(_streakEarnedInCycle, 0, _streakEarnedInCycle.Length);
            System.Array.Clear(_carriedStreakFromPrevLife, 0, _carriedStreakFromPrevLife.Length);
        }

        private void ResetKillstreakOnDeath()
        {
            CurrentKillstreak = 0;
            _overdriveTimer = 0f;
            var all = TdmKillstreakDatabase.All;
            for (int i = 0; i < _streakEarnedInCycle.Length && i < all.Length; i++)
            {
                bool stillUnused = _readyKillstreaks.Contains(all[i].type);
                _streakEarnedInCycle[i] = stillUnused;
                _carriedStreakFromPrevLife[i] = stillUnused;
            }
            if (IsHumanPlayer)
                GameManager.Instance?.UI?.CloseOrbitalStrikeMap();
        }

        private void OnKillstreakRedeemed(TdmKillstreakType type)
        {
            int idx = (int)type;
            if (idx >= 0 && idx < _carriedStreakFromPrevLife.Length && _carriedStreakFromPrevLife[idx])
            {
                _carriedStreakFromPrevLife[idx] = false;
                _streakEarnedInCycle[idx] = false;
            }
            CheckAndResetCompletedStreakCycle();
        }

        private void CheckAndResetCompletedStreakCycle()
        {
            for (int i = 0; i < _streakEarnedInCycle.Length; i++)
            {
                if (!_streakEarnedInCycle[i]) return;
            }
            if (_readyKillstreaks.Count > 0) return;

            CurrentKillstreak = 0;
            System.Array.Clear(_streakEarnedInCycle, 0, _streakEarnedInCycle.Length);
            System.Array.Clear(_carriedStreakFromPrevLife, 0, _carriedStreakFromPrevLife.Length);
            if (IsHumanPlayer)
                GameManager.Instance?.UI?.PushKillFeed("KILLSTREAK-ZYKLUS RESET! Neue Serie gestartet!");
        }

        private void ProcessTdmKillstreakThresholds()
        {
            var all = TdmKillstreakDatabase.All;
            for (int i = 0; i < all.Length; i++)
            {
                if (CurrentKillstreak >= all[i].killsRequired && !_streakEarnedInCycle[i])
                {
                    _streakEarnedInCycle[i] = true;
                    _carriedStreakFromPrevLife[i] = false;
                    if (!_readyKillstreaks.Contains(all[i].type))
                        _readyKillstreaks.Add(all[i].type);

                    if (IsHumanPlayer)
                    {
                        SoundLibrary.Play2D("rank_up", 0.44f, 0.04f);
                        GameManager.Instance?.UI?.ShowKillstreakUnlockedBanner(all[i]);
                    }
                }
            }
        }

        public bool ConsumeReadyKillstreak(TdmKillstreakType type)
        {
            if (!_readyKillstreaks.Remove(type)) return false;
            OnKillstreakRedeemed(type);
            return true;
        }

        public bool TryUseNextKillstreak(Vector2 aimTargetPos)
        {
            if (_readyKillstreaks.Count == 0) return false;
            return TryUseSpecificKillstreak(_readyKillstreaks[0], aimTargetPos);
        }

        public bool TryUseSpecificKillstreak(TdmKillstreakType type, Vector2 aimTargetPos)
        {
            if (!IsAlive || IsDropping || IsDowned) return false;
            if (GameManager.Instance == null || !GameManager.Instance.IsTdmMode) return false;

            if (type == TdmKillstreakType.OrbitalStrike && IsHumanPlayer)
            {
                if (!_readyKillstreaks.Contains(type)) return false;
                if (GameManager.Instance.UI != null)
                {
                    GameManager.Instance.UI.OpenOrbitalStrikeMap(this);
                    return true;
                }
            }

            if (!_readyKillstreaks.Remove(type)) return false;
            OnKillstreakRedeemed(type);
            GameManager.Instance.ActivateTdmKillstreak(this, type, aimTargetPos);
            return true;
        }

        public bool ConfirmOrbitalStrikeTargets(List<Vector2> worldTargets)
        {
            if (!IsAlive || IsDropping || IsDowned) return false;
            if (GameManager.Instance == null || !GameManager.Instance.IsTdmMode) return false;
            if (worldTargets == null || worldTargets.Count == 0) return false;
            if (!_readyKillstreaks.Remove(TdmKillstreakType.OrbitalStrike)) return false;

            OnKillstreakRedeemed(TdmKillstreakType.OrbitalStrike);
            GameManager.Instance.ActivateOrbitalStrikes(this, worldTargets);
            return true;
        }

        public void ActivateCombatOverdrive(float duration = 16f)
        {
            if (!IsAlive || IsDowned) return;
            _overdriveTimer = Mathf.Max(_overdriveTimer, duration);
            if (!IsClientSession)
            {
                float prevH = Health;
                float prevS = Shield;
                Health = MaxHealth;
                Shield = Mathf.Min(MaxShield, Shield + 50f);
                Overshield = MaxOvershield;
                OvershieldTimeLeft = duration;
                OnEffectiveHealedForAssists((Health - prevH) + (Shield - prevS));
            }
            if ((_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping)
            {
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(0.84f, 0.44f, 1f), 14);
                EliminationRingAnim.Spawn(transform.position, new Color(0.84f, 0.44f, 1f), 0.4f, 2.8f, 0.36f);
            }
            if (IsHumanPlayer) SoundLibrary.Play2D("heal_finish", 0.65f, 0.04f);
        }

        public void OnScoredKill()
        {
            Kills++;

            int magRefundRank = GetAugmentRank(AugmentId.KillMagRefund);
            if (magRefundRank > 0 && Inventory != null)
            {
                bool refilledAny = false;
                for (int s = 0; s < InventorySystem.SlotCount; s++)
                {
                    var sl = Inventory.slots[s];
                    if (sl == null || sl.IsEmpty || sl.itemType != SlotItemType.Weapon) continue;
                    var wDef = WeaponDatabase.Instance != null ? WeaponDatabase.Instance.GetWeapon(sl.itemId) : null;
                    if (wDef == null || wDef.UsesPercentageDurability || wDef.ammoType == AmmoType.None || wDef.ammoType == AmmoType.Consumable) continue;
                    int cap = GetEffectiveMagSize(wDef);
                    if (sl.ammoInMag < cap)
                    {
                        int add = Mathf.CeilToInt(cap * 0.35f * magRefundRank);
                        sl.ammoInMag = Mathf.Min(cap, sl.ammoInMag + Mathf.Max(1, add));
                        refilledAny = true;
                    }
                }
                if (refilledAny) Inventory.NotifyChanged();
            }

            int dashKillRank = GetAugmentRank(AugmentId.DashResetOnKill);
            if (dashKillRank > 0)
                _dashCooldownTimer *= Mathf.Pow(0.30f, dashKillRank);

            bool isTdm = GameManager.Instance != null && GameManager.Instance.IsTdmMode;
            if (!isTdm)
            {
                float prevH = Health;
                float prevS = Shield;
                int adr = GetAugmentRank(AugmentId.AdrenalineRush);
                if (adr > 0) Health = Mathf.Min(MaxHealth, Health + 12f * adr);
                int sip = GetAugmentRank(AugmentId.ShieldSiphon);
                if (sip > 0) Shield = Mathf.Min(MaxShield, Shield + 12f * sip);
                int ovKill = GetAugmentRank(AugmentId.OverchargeShield);
                if (ovKill > 0)
                {
                    Overshield = Mathf.Min(MaxOvershield, Overshield + 15f * ovKill);
                    OvershieldTimeLeft = Mathf.Max(OvershieldTimeLeft, 12f);
                }
                OnEffectiveHealedForAssists((Health - prevH) + (Shield - prevS));
            }

            if (GameManager.Instance != null && (GameManager.Instance.IsLobbyDemo || GameManager.Instance.IsShootingRange))
                return;

            LastFfaKillCoinsEarned = 0;
            if (IsHumanPlayer && GameManager.Instance != null && GameManager.Instance.IsFfaMode)
                LastFfaKillCoinsEarned = CosmeticShopSystem.GrantFfaKillCoins(GameManager.Instance.SelectedDifficulty);

            if (IsHumanPlayer && !IsClientSession)
            {
                bool isDom = GameManager.Instance != null && GameManager.Instance.IsDominationMode;
                bool isFfa = GameManager.Instance != null && GameManager.Instance.IsFfaMode;
                ProgressionQuestSystem.RecordKill(LastUsedCombatWeaponDef, isTdm, isDom, isFfa);
            }

            if (isTdm)
            {
                CurrentKillstreak++;
                ProcessTdmKillstreakThresholds();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsGunGameMode)
            {
                GameManager.Instance.NotifyGunGameKill(this);
                return;
            }

            if (Kills > 0 && Kills % 4 == 0)
            {
                if (!IsHumanPlayer && !IsRemoteHuman)
                {
                    if (Bot != null)
                    {
                        var opts = AugmentDatabase.RollOptions(5);
                        AddAugment(AugmentDatabase.PickBestForPersonality(Bot.Personality, opts));
                    }
                }
                else if (IsHumanPlayer)
                {
                    PendingAugmentChoices++;
                    if (CurrentAugmentOffer.Count == 0)
                        CurrentAugmentOffer.AddRange(AugmentDatabase.RollOptions(5));
                    if (CanShowAugmentPickerNow())
                        GameManager.Instance?.UI?.ShowAugmentPicker(CurrentAugmentOffer, this);
                }
            }
        }

        public void OnScoredAssist()
        {
            Assists++;
            LastFfaAssistCoinsEarned = 0;
            if (GameManager.Instance != null && (GameManager.Instance.IsLobbyDemo || GameManager.Instance.IsShootingRange))
                return;

            if (IsHumanPlayer && GameManager.Instance != null && GameManager.Instance.IsFfaMode)
                LastFfaAssistCoinsEarned = CosmeticShopSystem.GrantFfaAssistCoins(GameManager.Instance.SelectedDifficulty);
            if (IsHumanPlayer && !IsClientSession)
                ProgressionQuestSystem.RecordAssist();
        }

        public void ApplyClientKillConfirm(string victimName, int newKills, bool isAssist, int newStreak = -1)
        {
            if (!IsHumanPlayer) return;
            if (isAssist)
            {
                if (newKills > Assists) Assists = newKills;
                LastFfaAssistCoinsEarned = 0;
                if (GameManager.Instance != null && GameManager.Instance.IsFfaMode)
                    LastFfaAssistCoinsEarned = CosmeticShopSystem.GrantFfaAssistCoins(GameManager.Instance.SelectedDifficulty);
                ProgressionQuestSystem.RecordAssist();
                SoundLibrary.Play2D("pickup", 0.56f, 0.04f);
                GameManager.Instance?.UI?.TriggerAssistBanner(victimName, Assists, LastFfaAssistCoinsEarned);
                return;
            }

            if (newKills > Kills) Kills = newKills;
            LastFfaKillCoinsEarned = 0;
            if (GameManager.Instance != null && GameManager.Instance.IsFfaMode)
                LastFfaKillCoinsEarned = CosmeticShopSystem.GrantFfaKillCoins(GameManager.Instance.SelectedDifficulty);
            if (GameManager.Instance != null)
                ProgressionQuestSystem.RecordKill(LastUsedCombatWeaponDef, GameManager.Instance.IsTdmMode, GameManager.Instance.IsDominationMode, GameManager.Instance.IsFfaMode);
            SoundLibrary.Play2D("kill_confirm", 0.72f, 0.02f);
            GetComponent<PlayerController>()?.AddCameraShake(0.18f);
            GameManager.Instance?.UI?.TriggerKillBanner(victimName, Kills, LastFfaKillCoinsEarned);

            if (GameManager.Instance != null && GameManager.Instance.IsTdmMode)
            {
                CurrentKillstreak = newStreak >= 0 ? newStreak : CurrentKillstreak + 1;
                ProcessTdmKillstreakThresholds();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsGunGameMode)
            {
                int nextTier = Mathf.Clamp(Kills, 0, GameManager.GunGameLadder.Length - 1);
                if (nextTier != GunGameTier)
                    EquipGunGameTierWeapon(nextTier);
                return;
            }

            if (Kills > 0 && Kills % 4 == 0)
            {
                PendingAugmentChoices++;
                if (CurrentAugmentOffer.Count == 0)
                    CurrentAugmentOffer.AddRange(AugmentDatabase.RollOptions(5));
                if (CanShowAugmentPickerNow())
                    GameManager.Instance?.UI?.ShowAugmentPicker(CurrentAugmentOffer, this);
            }
        }

        public int GunGameTier { get; private set; }
        public int LastFfaKillCoinsEarned { get; private set; }
        public int LastFfaAssistCoinsEarned { get; private set; }
        public InventorySystem Inventory { get; private set; }
        public BotController Bot { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress { get; private set; }
        public bool IsHealing { get; private set; }
        public float HealProgress { get; private set; }
        public string ActiveHealId { get; private set; }
        public string ActiveHealName { get; private set; }
        public Color ActiveHealColor { get; private set; } = new Color(0.35f, 0.92f, 0.55f);

        private Rigidbody2D _rb;
        private SpriteRenderer _bodySr;
        private SpriteRenderer _outlineSr;
        private SpriteRenderer _shadowSr;
        private SpriteRenderer _overshieldAuraSr;
        private GameObject _dropShadowRing;
        private SpriteRenderer _dropShadowRingSr;
        private GameObject _dropRope;
        private LineRenderer _dropRopeLr;
        private SpriteRenderer _handLeftSr;
        private SpriteRenderer _handRightSr;
        private SpriteRenderer _weaponSr;
        private Transform _weaponPivot;
        private readonly List<SpriteRenderer> _accessorySrs = new List<SpriteRenderer>();
        private GameObject _worldHpRoot;
        private Transform _hpFill;
        private SpriteRenderer _hpFillSr;
        private Transform _shieldFill;
        private TextMesh _teammateTag;

        private Color _baseBodyColor;
        private Color _bodyRenderBaseColor;
        private int _bodyColorIndex = -1;
        private Color _baseOutlineColor = new Color(0.08f, 0.08f, 0.10f);
        private Vector3 _weaponBaseLocalPos = new Vector3(0.68f, -0.06f, 0f);
        private Vector3 _weaponBaseLocalScale = new Vector3(0.8f, 0.8f, 1f);
        private Vector3 _handLeftBaseLocalPos = new Vector3(0.56f, 0.16f, 0f);
        private Vector3 _handRightBaseLocalPos = new Vector3(0.46f, -0.22f, 0f);
        private float _weaponRecoilOffset;
        private float _lastEmptyClickTime;

        private float _baseMoveSpeed = 6.2f;
        private bool _isMoving;
        private bool _isSprinting;
        public bool IsMoving => _isMoving;
        public bool IsSprinting => _isSprinting;
        public float LastDamageEventTime { get; private set; } = -99f;
        private float _nextFireTime;
        private float _spinUpProgress;
        private float _stormTickAccum;
        private float _knockGraceUntil;
        private Vector2 _knockbackVel;
        private Coroutine _activeActionCoroutine;
        private Coroutine _hitFlashCoroutine;
        private Coroutine _dropInCoroutine;
        private bool _isVisibleToLocalPlayer = true;
        private bool _visibilityInitialized;
        private bool _lastVisDropState;
        private float _lastHurtHudTime;
        private float _sprintStepTimer;
        private float _equipReadyTime;
        private int _lastEquippedSlotIdx = -1;
        private string _lastEquippedItemId;
        private float _clientHealGraceUntil;
        private float _lastRespawnUnscaledTime = -99f;
        private float _lastServerHp = -1f;
        private float _lastServerShield;
        private float _lastServerOv;
        private bool _hasServerVitals;
        public bool IsEquipping => Time.time < _equipReadyTime;
        public bool IsDropping { get; private set; }

        // Creative weapon status effects (Burn DoT & Frost slow)
        private float _burnTimer;
        private float _burnDps;
        private float _burnTickAccum;
        private float _burnVfxAccum;
        private float _burnSmokeAccum;
        private bool _netBurning;
        private GameObject _burnVfxRoot;
        private readonly SpriteRenderer[] _burnFlameSrs = new SpriteRenderer[5];
        private CharacterEntity _burnAttacker;
        public bool IsBurning => IsAlive && !IsDropping && (_burnTimer > 0f || _netBurning);
        public void SetNetworkBurning(bool burning) { _netBurning = burning; }
        public bool IsVisibleToLocalPlayer => _isVisibleToLocalPlayer;
        public Vector2 CurrentVelocity
        {
            get
            {
                if (_rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    return _rb.linearVelocity;
#else
                    return _rb.velocity;
#endif
                }
                return _currentMoveVel;
            }
        }
        private float _frostTimer;
        private float _frostSlowRatio;
        private float _overdriveTimer;
        private float _chronoHasteTimer;
        private int _chronoEchoCount;
        private float _chronoEchoLastTime = -99f;
        private CharacterEntity _chronoEchoAttacker;

        public int GetEffectiveMagSize(WeaponDefinition def)
        {
            if (def == null) return 1;
            if (def.isRelic) return 100;
            if (def.magazineSize <= 1) return def.magazineSize;
            int rank = GetAugmentRank(AugmentId.TitanGrip);
            return rank > 0 ? Mathf.CeilToInt(def.magazineSize * (1f + 0.16f * rank)) : def.magazineSize;
        }

        public void ReduceDashCooldown(float seconds)
        {
            if (seconds > 0f)
                _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - seconds);
        }

        public void GrantChronoHaste(float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            _chronoHasteTimer = Mathf.Max(_chronoHasteTimer, duration);
        }

        public void ApplyChronoEchoHit(CharacterEntity attacker)
        {
            if (!IsAlive || attacker == null || attacker == this || IsSameTeam(attacker)) return;
            if (Time.time - _chronoEchoLastTime > 4.5f || _chronoEchoAttacker != attacker)
                _chronoEchoCount = 0;

            _chronoEchoAttacker = attacker;
            _chronoEchoLastTime = Time.time;
            _chronoEchoCount++;

            if (_chronoEchoCount >= 3)
            {
                _chronoEchoCount = 0;
                if (!IsClientSession)
                    TakeDamage(22f, attacker, Vector2.zero, isStormDamage: false);
                if (_isVisibleToLocalPlayer || IsHumanPlayer || attacker.IsHumanPlayer)
                {
                    EliminationRingAnim.Spawn(transform.position, new Color(0.76f, 0.34f, 1.0f), 0.3f, 2.4f, 0.28f);
                    Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(1.0f, 0.88f, 0.24f), 8);
                }
            }
        }

        // Stealth bush, Dash & Biome movement
        private int _bushOverlapCount;
        public bool IsInBush => _bushOverlapCount > 0;
        public float LastFireTime { get; private set; } = -99f;
        public float LastFireUnscaledTime { get; private set; } = -99f;
        public bool IsWeaponReadyToFire => Time.time >= _nextFireTime && Time.time >= _equipReadyTime && !IsReloading;

        private const float DashCooldown = 4.8f;
        private const float DashDuration = 0.17f;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private Vector2 _dashDir;
        private Vector2 _currentMoveVel;
        public bool IsDashing => _dashTimer > 0f;
        public float DashCooldownNormalized => Mathf.Clamp01(_dashCooldownTimer / DashCooldown);

        public void SetInBushCount(int delta) => _bushOverlapCount = Mathf.Max(0, _bushOverlapCount + delta);

        public bool IsHiddenInBush(Vector2 viewerPos)
        {
            if (_bushOverlapCount <= 0) return false;
            if (Time.time < LastFireTime + 1.5f) return false;
            return Vector2.Distance(viewerPos, transform.position) > 2.6f;
        }

        public void TriggerDash(Vector2 moveInput)
        {
            if (!IsAlive || IsDropping || IsDowned || _dashCooldownTimer > 0f) return;
            _dashDir = moveInput.sqrMagnitude > 0.04f ? moveInput.normalized : AimDirection.normalized;
            if (_dashDir.sqrMagnitude < 0.01f) _dashDir = Vector2.right;
            _dashTimer = DashDuration;
            _dashTrailVfxTimer = 0f;
            _dashCooldownTimer = DashCooldown * Mathf.Pow(0.85f, GetAugmentRank(AugmentId.KineticDash));
            if (_isVisibleToLocalPlayer || IsHumanPlayer)
                SpawnDashBurstVfx(_dashTrailIndex, transform.position, _dashDir);
            if (IsHumanPlayer)
                SoundLibrary.Play2D("footstep", 0.36f, 0.16f);
        }

        private int _overrideAccessoryIndex = -1;
        private int _overrideRankedTier = -1;
        private int _overrideKillFxIndex = -1;
        private int _overrideRunTrailIndex = -1;
        private int _overrideDashTrailIndex = -1;
        private int _overrideTracerIndex = -1;
        private int _killFxIndex;
        private int _runTrailIndex;
        private int _dashTrailIndex;
        private int _tracerIndex;
        private float _runTrailTimer;
        private float _dashTrailVfxTimer;

        public void Initialize(string playerName, bool isHuman, Color bodyColor, BotDifficulty difficulty = BotDifficulty.Normal, float dropDuration = 1.05f, int teamId = 0, int accessoryIndex = -1, int rankedCosmeticTier = -1, int killFxIndex = -1, int runTrailIndex = -1, int dashTrailIndex = -1, int tracerIndex = -1, int bodyColorIndex = -1)
        {
            PlayerName = playerName;
            IsHumanPlayer = isHuman;
            TeamId = teamId;
            _bodyColorIndex = bodyColorIndex;
            _overrideAccessoryIndex = accessoryIndex;
            _overrideRankedTier = rankedCosmeticTier;
            _overrideKillFxIndex = killFxIndex;
            _overrideRunTrailIndex = runTrailIndex;
            _overrideDashTrailIndex = dashTrailIndex;
            _overrideTracerIndex = tracerIndex;
            if (isHuman)
            {
                _killFxIndex = CosmeticShopSystem.GetSelectedKillFxIndex();
                _runTrailIndex = CosmeticShopSystem.GetSelectedRunTrailIndex();
                _dashTrailIndex = CosmeticShopSystem.GetSelectedDashTrailIndex();
                _tracerIndex = CosmeticShopSystem.GetSelectedTracerIndex();
            }
            else if (IsRemoteHuman)
            {
                _killFxIndex = killFxIndex >= 0 ? Mathf.Clamp(killFxIndex, 0, CosmeticShopSystem.KillFxOptions.Length - 1) : 0;
                _runTrailIndex = runTrailIndex >= 0 ? Mathf.Clamp(runTrailIndex, 0, CosmeticShopSystem.RunTrailOptions.Length - 1) : 0;
                _dashTrailIndex = dashTrailIndex >= 0 ? Mathf.Clamp(dashTrailIndex, 0, CosmeticShopSystem.DashTrailOptions.Length - 1) : 0;
                _tracerIndex = tracerIndex >= 0 ? Mathf.Clamp(tracerIndex, 0, CosmeticShopSystem.TracerOptions.Length - 1) : 0;
            }
            else
            {
                // AI Bots only use Kill-FX, Lauf-Trails, and Dash-Spuren (no Bullet Tracers or Crosshair styles)
                _killFxIndex = Random.value < 0.28f ? Random.Range(1, CosmeticShopSystem.KillFxOptions.Length) : 0;
                _runTrailIndex = Random.value < 0.24f ? Random.Range(1, CosmeticShopSystem.RunTrailOptions.Length) : 0;
                _dashTrailIndex = Random.value < 0.26f ? Random.Range(1, CosmeticShopSystem.DashTrailOptions.Length) : 0;
                _tracerIndex = 0;
            }
            IsAlive = true;
            Health = 100f;
            Shield = 0f;
            Overshield = 0f;
            OvershieldTimeLeft = 0f;
            Kills = 0;
            Assists = 0;
            LastFfaKillCoinsEarned = 0;
            LastFfaAssistCoinsEarned = 0;
            DamageDealt = 0f;
            ShotsFired = 0;
            ShotsHit = 0;
            ChestsOpened = 0;
            LastKiller = null;
            _lastDirectAttacker = null;
            _lastDirectDamageTime = -99f;
            _downedByAttacker = null;
            _assistRecords.Clear();
            _bushOverlapCount = 0;
            _dashTimer = 0f;
            _dashCooldownTimer = 0f;
            Augments.Clear();
            CurrentAugmentOffer.Clear();
            PendingAugmentChoices = 0;
            GunGameTier = 0;
            ResetAllKillstreakState();
            _baseBodyColor = bodyColor;

            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = isHuman ? CollisionDetectionMode2D.Continuous : CollisionDetectionMode2D.Discrete;

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.44f;

            Inventory = gameObject.AddComponent<InventorySystem>();
            Inventory.OnInventoryChanged += RefreshEquippedVisual;

            BuildVisuals(bodyColor);

            if (isHuman)
            {
                gameObject.AddComponent<PlayerController>();
            }
            else
            {
                Bot = gameObject.AddComponent<BotController>();
                Bot.SetDifficulty(difficulty);
                if (_teammateTag != null)
                {
                    string pLabel = BotController.GetPersonalityLabel(Bot.Personality);
                    _teammateTag.text = string.IsNullOrEmpty(pLabel) ? PlayerName : $"{PlayerName} [{pLabel}]";
                }
            }

            if (GameManager.Instance != null && (GameManager.Instance.IsFfaMode || GameManager.Instance.IsTdmMode) && !GameManager.Instance.IsLobbyDemo && !GameManager.Instance.IsShootingRange)
            {
                Shield = 50f;
                Inventory.SetAmmoReserve(AmmoType.Light, 24);
                Inventory.SetAmmoReserve(AmmoType.Medium, 24);
                Inventory.SetAmmoReserve(AmmoType.Heavy, 8);
                Inventory.SetAmmoReserve(AmmoType.Shells, 8);
                Inventory.SetAmmoReserve(AmmoType.Explosive, 1);
                EquipFfaStarterWeapon();
            }

            StartDropIn(dropDuration);
        }

        private void EquipFfaStarterWeapon()
        {
            if (Inventory == null) return;
            if (GameManager.Instance != null && GameManager.Instance.IsGunGameMode)
            {
                EquipGunGameTierWeapon(GunGameTier);
                return;
            }

            var starter = WeaponDatabase.Instance.GetRandomFfaStarterWeapon();
            if (starter == null) return;

            if (starter.ammoType != AmmoType.None && starter.ammoType != AmmoType.Consumable)
            {
                int minReserve = Mathf.Max(Inventory.GetAmmoReserve(starter.ammoType), Mathf.Max(1, starter.magazineSize) * 2);
                Inventory.SetAmmoReserve(starter.ammoType, minReserve);
            }

            Inventory.TryAddWeapon(starter, ItemCustomizationSystem.GetLowestEnabledRarity(), starter.magazineSize, false, transform.position);
            Inventory.SelectSlot(0);
            RefreshEquippedVisual();
        }

        public void EquipGunGameTierWeapon(int tier)
        {
            if (Inventory == null) return;
            int clamped = Mathf.Clamp(tier, 0, GameManager.GunGameLadder.Length - 1);
            GunGameTier = clamped;
            CancelActiveAction();
            Inventory.ClearAll();

            string wId = GameManager.GetGunGameWeaponId(clamped);
            var wDef = WeaponDatabase.Instance.GetWeapon(wId) ?? WeaponDatabase.Instance.GetRandomFfaStarterWeapon();
            if (wDef == null) return;

            if (wDef.ammoType != AmmoType.None && wDef.ammoType != AmmoType.Consumable)
                Inventory.SetAmmoReserve(wDef.ammoType, Mathf.Max(999, Mathf.Max(1, wDef.magazineSize) * 16));

            Inventory.TryAddWeapon(wDef, ItemRarity.Rare, wDef.magazineSize, false, transform.position);
            Inventory.SelectSlot(0);
            RefreshEquippedVisual();
        }

        private void StartDropIn(float duration)
        {
            if (_dropInCoroutine != null)
            {
                StopCoroutine(_dropInCoroutine);
                _dropInCoroutine = null;
            }
            _dropInCoroutine = StartCoroutine(DropInRoutine(duration));
        }

        private void CleanupDropState(bool forceNormalScale)
        {
            if (_dropInCoroutine != null)
            {
                StopCoroutine(_dropInCoroutine);
                _dropInCoroutine = null;
            }
            if (_dropShadowRing != null)
            {
                Destroy(_dropShadowRing);
                _dropShadowRing = null;
                _dropShadowRingSr = null;
            }
            if (_dropRope != null)
            {
                Destroy(_dropRope);
                _dropRope = null;
                _dropRopeLr = null;
            }
            IsDropping = false;
            if (forceNormalScale)
            {
                transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                if (_bodySr != null) _bodySr.color = _bodyRenderBaseColor;
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = true;
                if (_shadowSr != null) _shadowSr.enabled = _isVisibleToLocalPlayer || IsHumanPlayer;
            }
        }

        private IEnumerator DropInRoutine(float duration)
        {
            if (duration <= 0.01f)
            {
                IsDropping = false;
                transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                if (_bodySr != null) _bodySr.color = _bodyRenderBaseColor;
                Collider2D colNow = GetComponent<Collider2D>();
                if (colNow != null) colNow.enabled = true;
                if (_shadowSr != null) _shadowSr.enabled = _isVisibleToLocalPlayer || IsHumanPlayer;
                _dropInCoroutine = null;
                yield break;
            }

            IsDropping = true;
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            if (_dropShadowRing != null)
            {
                Destroy(_dropShadowRing);
                _dropShadowRing = null;
                _dropShadowRingSr = null;
            }
            if (_dropRope != null)
            {
                Destroy(_dropRope);
                _dropRope = null;
                _dropRopeLr = null;
            }

            GameObject ring = new GameObject("DropShadowRing");
            if (transform.parent != null)
                ring.transform.SetParent(transform.parent, true);
            ring.transform.position = transform.position;
            var rSr = ring.AddComponent<SpriteRenderer>();
            rSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            bool sameTeamLocal = !IsHumanPlayer && GameManager.Instance != null && GameManager.Instance.LocalPlayer != null && IsSameTeam(GameManager.Instance.LocalPlayer);
            rSr.color = IsHumanPlayer
                ? new Color(0.35f, 0.82f, 1f, 0.72f)
                : (sameTeamLocal ? new Color(0.35f, 0.82f, 1f, 0.42f) : new Color(0.95f, 0.95f, 0.98f, 0.28f));
            rSr.sortingOrder = 6;
            rSr.enabled = IsHumanPlayer || _isVisibleToLocalPlayer;
            _dropShadowRing = ring;
            _dropShadowRingSr = rSr;

            // Dynamic multi-node descent rope tethered to the dropping fighter
            GameObject rope = new GameObject("DropRope");
            if (transform.parent != null)
                rope.transform.SetParent(transform.parent, true);
            const int nodeCount = 12;
            var ropeLr = rope.AddComponent<LineRenderer>();
            ropeLr.useWorldSpace = true;
            ropeLr.positionCount = nodeCount;
            ropeLr.numCapVertices = 4;
            ropeLr.numCornerVertices = 4;
            ropeLr.material = new Material(Shader.Find("Sprites/Default"));
            ropeLr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.088f),
                new Keyframe(0.55f, 0.072f),
                new Keyframe(1f, 0.048f));
            float ropeBaseAlpha = IsHumanPlayer ? 0.96f : 0.78f;
            ropeLr.startColor = new Color(0.84f, 0.70f, 0.44f, ropeBaseAlpha);
            ropeLr.endColor = new Color(0.46f, 0.36f, 0.24f, ropeBaseAlpha * 0.48f);
            ropeLr.sortingOrder = 18;
            ropeLr.enabled = IsHumanPlayer || _isVisibleToLocalPlayer;

            // Articulated 3-piece carabiner harness at bottom anchor
            GameObject hookGroup = new GameObject("RopeHarnessGroup");
            hookGroup.transform.SetParent(rope.transform, false);
            var hookBody = new GameObject("HarnessBar");
            hookBody.transform.SetParent(hookGroup.transform, false);
            hookBody.transform.localScale = new Vector3(0.22f, 0.07f, 1f);
            var hookBodySr = hookBody.AddComponent<SpriteRenderer>();
            hookBodySr.sprite = ProceduralAssetFactory.SquareSprite;
            hookBodySr.color = new Color(0.26f, 0.30f, 0.36f, 0.96f);
            hookBodySr.sortingOrder = 19;

            var hookRing = new GameObject("CarabinerRing");
            hookRing.transform.SetParent(hookGroup.transform, false);
            hookRing.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            hookRing.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            var hookRingSr = hookRing.AddComponent<SpriteRenderer>();
            hookRingSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            hookRingSr.color = new Color(0.86f, 0.72f, 0.28f, 0.96f);
            hookRingSr.sortingOrder = 20;

            var hookPin = new GameObject("SafetyLatch");
            hookPin.transform.SetParent(hookGroup.transform, false);
            hookPin.transform.localPosition = new Vector3(0.06f, 0.04f, 0f);
            hookPin.transform.localScale = new Vector3(0.06f, 0.08f, 1f);
            var hookPinSr = hookPin.AddComponent<SpriteRenderer>();
            hookPinSr.sprite = ProceduralAssetFactory.SquareSprite;
            hookPinSr.color = new Color(0.95f, 0.48f, 0.18f, 0.95f);
            hookPinSr.sortingOrder = 21;

            _dropRope = rope;
            _dropRopeLr = ropeLr;

            float elapsed = 0f;
            float nextSparkTime = 0.08f;
            Vector3 startScale = new Vector3(3.1f, 3.1f, 1f);
            Vector3 endScale = new Vector3(0.92f, 0.92f, 1f);
            Vector3 prevPos = transform.position;
            Vector3[] ropeNodes = new Vector3[nodeCount];
            float windPhase = Random.Range(0f, Mathf.PI * 2f);

            while (elapsed < duration)
            {
                float dt = Mathf.Max(0.0001f, Time.deltaTime);
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                float ringS = Mathf.Lerp(3.3f, 0.85f, ease);
                if (ring != null)
                {
                    ring.transform.position = transform.position;
                    ring.transform.localScale = new Vector3(ringS, ringS, 1f);
                    if (rSr != null) rSr.enabled = IsHumanPlayer || _isVisibleToLocalPlayer;
                }
                if (rope != null && ropeLr != null)
                {
                    Vector3 vel = (transform.position - prevPos) / dt;
                    prevPos = transform.position;
                    float ropeHeight = Mathf.Lerp(12.2f, 5.1f, ease);
                    Vector3 anchor = transform.position + new Vector3(0.11f, 0.14f, 0f);
                    float tensionOsc = Mathf.Sin(elapsed * 14f + windPhase) * (1f - ease * 0.65f) * 0.12f;
                    float dragLagX = Mathf.Clamp(-vel.x * 0.09f, -1.35f, 1.35f);
                    float dragLagY = Mathf.Clamp(-vel.y * 0.04f, -0.55f, 0.55f);

                    for (int i = 0; i < nodeCount; i++)
                    {
                        float f = i / (float)(nodeCount - 1);
                        float belly = Mathf.Sin(f * Mathf.PI);
                        float windWave = Mathf.Sin(elapsed * 8.5f - f * 4.4f + windPhase) * 0.19f * f * (1f - ease * 0.38f);
                        float x = anchor.x + dragLagX * Mathf.Pow(f, 1.25f) + windWave + tensionOsc * belly;
                        float y = anchor.y + f * ropeHeight + dragLagY * f * 0.35f;
                        ropeNodes[i] = new Vector3(x, y, 0f);
                        ropeLr.SetPosition(i, ropeNodes[i]);
                    }

                    Vector3 tangent = (ropeNodes[2] - ropeNodes[0]).normalized;
                    float harnessTilt = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f;
                    hookGroup.transform.position = anchor;
                    hookGroup.transform.rotation = Quaternion.Euler(0f, 0f, harnessTilt);

                    bool vis = IsHumanPlayer || _isVisibleToLocalPlayer;
                    ropeLr.enabled = vis;
                    hookBodySr.enabled = vis;
                    hookRingSr.enabled = vis;
                    hookPinSr.enabled = vis;

                    if (vis && t < 0.85f && elapsed >= nextSparkTime)
                    {
                        nextSparkTime = elapsed + (IsHumanPlayer ? 0.09f : 0.18f);
                        Projectile.SpawnImpactSparks(anchor + new Vector3(0f, 0.22f, 0f), Vector2.up, new Color(1f, 0.74f, 0.32f), 2);
                    }
                }
                if (_bodySr != null)
                {
                    Color c = _bodyRenderBaseColor;
                    c.a = Mathf.Lerp(0.30f, 1f, ease);
                    _bodySr.color = c;
                }
                yield return null;
            }

            transform.localScale = endScale;
            if (_bodySr != null)
            {
                _bodySr.color = _bodyRenderBaseColor;
            }
            if (col != null) col.enabled = true;
            if (_dropShadowRing != null)
            {
                Destroy(_dropShadowRing);
                _dropShadowRing = null;
                _dropShadowRingSr = null;
            }
            if (_dropRope != null)
            {
                var detached = _dropRope;
                bool showDetached = IsHumanPlayer || _isVisibleToLocalPlayer;
                _dropRope = null;
                _dropRopeLr = null;
                if (showDetached)
                {
                    var detachAnim = detached.AddComponent<DropRopeDetachAnim>();
                    detachAnim.Initialize(transform.position + new Vector3(0.16f, -0.05f, 0f), ropeNodes);
                }
                else
                {
                    Destroy(detached);
                }
            }
            IsDropping = false;
            _dropInCoroutine = null;
            if (_shadowSr != null) _shadowSr.enabled = _isVisibleToLocalPlayer || IsHumanPlayer;

            // Touchdown impact sparks & sound (only if visible or local player)
            if (_isVisibleToLocalPlayer || IsHumanPlayer)
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, IsHumanPlayer ? new Color(0.45f, 0.85f, 1f) : new Color(0.82f, 0.78f, 0.68f), IsHumanPlayer ? 10 : 5);
            if (IsHumanPlayer)
            {
                SoundLibrary.Play2D("drop_land", 0.64f, 0.03f);
            }
        }

        private void OnDisable()
        {
            CleanupDropState(forceNormalScale: true);
        }

        private void OnDestroy()
        {
            if (_dropShadowRing != null)
            {
                Destroy(_dropShadowRing);
                _dropShadowRing = null;
                _dropShadowRingSr = null;
            }
            if (_dropRope != null)
            {
                Destroy(_dropRope);
                _dropRope = null;
                _dropRopeLr = null;
            }
        }

        private void BuildVisuals(Color bodyColor)
        {
            // Soft Ground Drop Shadow
            GameObject shadow = new GameObject("GroundShadow");
            shadow.transform.SetParent(transform);
            shadow.transform.localPosition = new Vector3(0.08f, -0.10f, 0f);
            shadow.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
            _shadowSr = shadow.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _shadowSr.color = new Color(0f, 0f, 0f, 0.40f);
            _shadowSr.sortingOrder = 7;

            // Outline ring (uses Ranked Cosmetic Ring when selected by HumanPlayer or synced remote player)
            GameObject outline = new GameObject("Outline");
            outline.transform.SetParent(transform);
            outline.transform.localPosition = Vector3.zero;
            int cosTier = IsHumanPlayer ? RankedSystem.Data.selectedCosmeticTier : _overrideRankedTier;
            outline.transform.localScale = cosTier >= 0 ? new Vector3(1.13f, 1.13f, 1f) : new Vector3(1.06f, 1.06f, 1f);
            _outlineSr = outline.AddComponent<SpriteRenderer>();
            _outlineSr.sprite = ProceduralAssetFactory.CircleSprite;
            _baseOutlineColor = cosTier >= 0 ? RankedSystem.GetCosmeticColor(cosTier) : new Color(0.08f, 0.08f, 0.10f);
            _outlineSr.color = _baseOutlineColor;
            _outlineSr.sortingOrder = 8;

            // Temporary Overshield glowing ring
            GameObject ovAura = new GameObject("OvershieldAura");
            ovAura.transform.SetParent(transform);
            ovAura.transform.localPosition = Vector3.zero;
            ovAura.transform.localScale = new Vector3(1.20f, 1.20f, 1f);
            _overshieldAuraSr = ovAura.AddComponent<SpriteRenderer>();
            _overshieldAuraSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            _overshieldAuraSr.color = new Color(0.84f, 0.42f, 1.0f, 0.78f);
            _overshieldAuraSr.sortingOrder = 10;
            _overshieldAuraSr.enabled = false;

            // Circle body
            _bodySr = gameObject.AddComponent<SpriteRenderer>();
            if (_bodyColorIndex >= 0 && ProceduralAssetFactory.TryGetPlayerColorSkinSprite(_bodyColorIndex, out var skinSprite))
            {
                _bodySr.sprite = skinSprite;
                _bodyRenderBaseColor = Color.white;
            }
            else
            {
                _bodySr.sprite = ProceduralAssetFactory.CircleSprite;
                _bodyRenderBaseColor = bodyColor;
            }
            _bodySr.color = _bodyRenderBaseColor;
            _bodySr.sortingOrder = 9;
            transform.localScale = new Vector3(0.92f, 0.92f, 1f);

            // Weapon Pivot, Hands & Detailed Weapon Model
            GameObject pivot = new GameObject("WeaponPivot");
            pivot.transform.SetParent(transform);
            pivot.transform.localPosition = Vector3.zero;
            _weaponPivot = pivot.transform;

            _handRightSr = CreateHandObj("HandRight", bodyColor, new Vector3(0.46f, -0.22f, 0f));
            _handLeftSr = CreateHandObj("HandLeft", bodyColor, new Vector3(0.56f, 0.16f, 0f));

            GameObject wObj = new GameObject("WeaponModel");
            wObj.transform.SetParent(_weaponPivot);
            wObj.transform.localPosition = _weaponBaseLocalPos;
            _weaponSr = wObj.AddComponent<SpriteRenderer>();
            _weaponSr.sprite = ProceduralAssetFactory.SquareSprite;
            _weaponSr.sortingOrder = 10;
            _weaponSr.enabled = false;

            if (IsHumanPlayer)
                BuildAccessoryVisuals(CosmeticShopSystem.GetSelectedAccessoryIndex());
            else if (_overrideAccessoryIndex >= 0)
                BuildAccessoryVisuals(_overrideAccessoryIndex);
            else if (!IsRemoteHuman && Random.value < 0.22f)
                BuildAccessoryVisuals(Random.Range(1, CosmeticShopSystem.Accessories.Length));

            // Mini Overhead HP/Shield Bar for bots
            if (!IsHumanPlayer)
            {
                _worldHpRoot = new GameObject("WorldBars");
                _worldHpRoot.transform.SetParent(transform);
                _worldHpRoot.transform.localPosition = new Vector3(0f, 0.82f, 0f);

                CreateBarObj("Bg", _worldHpRoot.transform, Vector3.zero, new Vector2(1.1f, 0.18f), new Color(0.1f, 0.1f, 0.1f, 0.85f), 20);
                var hpGo = CreateBarObj("Hp", _worldHpRoot.transform, new Vector3(0, -0.03f, 0), new Vector2(1.04f, 0.08f), new Color(0.25f, 0.85f, 0.35f), 21);
                _hpFill = hpGo.transform;
                _hpFillSr = hpGo.GetComponent<SpriteRenderer>();
                _shieldFill = CreateBarObj("Shield", _worldHpRoot.transform, new Vector3(0, 0.04f, 0), new Vector2(1.04f, 0.06f), new Color(0.96f, 0.28f, 0.74f), 21).transform;
                _worldHpRoot.SetActive(false);

                GameObject tagGo = new GameObject("TeammateTag");
                tagGo.transform.SetParent(transform);
                tagGo.transform.localPosition = new Vector3(0f, 1.12f, 0f);
                _teammateTag = tagGo.AddComponent<TextMesh>();
                string pLabel = Bot != null ? BotController.GetPersonalityLabel(Bot.Personality) : "";
                _teammateTag.text = string.IsNullOrEmpty(pLabel) ? PlayerName : $"{PlayerName} [{pLabel}]";
                _teammateTag.characterSize = 0.065f;
                _teammateTag.fontSize = 32;
                _teammateTag.anchor = TextAnchor.MiddleCenter;
                _teammateTag.alignment = TextAlignment.Center;
                _teammateTag.color = new Color(0.35f, 0.90f, 1f, 0.95f);
                var tmr = tagGo.GetComponent<MeshRenderer>();
                if (tmr != null) tmr.sortingOrder = 25;
                tagGo.SetActive(false);
            }
        }

        private void BuildAccessoryVisuals(int accIdx)
        {
            _accessorySrs.Clear();
            switch (accIdx)
            {
                case 1: // Stirnlampe (+ Metallring & Lichtkern)
                    AddAccSprite("HeadlampStrap", _weaponPivot, new Vector3(0.10f, 0f, 0f), new Vector3(0.56f, 0.72f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.16f, 0.18f, 0.22f), 10);
                    AddAccSprite("HeadlampHousing", _weaponPivot, new Vector3(0.40f, 0f, 0f), new Vector3(0.24f, 0.34f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.24f, 0.28f), 11);
                    AddAccSprite("HeadlampBezel", _weaponPivot, new Vector3(0.45f, 0f, 0f), new Vector3(0.19f, 0.27f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.68f, 0.74f, 0.82f), 12);
                    AddAccSprite("HeadlampLens", _weaponPivot, new Vector3(0.46f, 0f, 0f), new Vector3(0.14f, 0.22f, 1f), ProceduralAssetFactory.CircleSprite, new Color(1f, 0.92f, 0.45f), 12);
                    AddAccSprite("HeadlampHotspot", _weaponPivot, new Vector3(0.47f, 0f, 0f), new Vector3(0.07f, 0.10f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    AddAccSprite("HeadlampGlow", _weaponPivot, new Vector3(0.95f, 0f, 0f), new Vector3(1.45f, 1.12f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.88f, 0.42f, 0.36f), 9);
                    break;
                case 2: // Schutzbrille (+ Nasenbrücke & Glanzreflexe)
                    AddAccSprite("GogglesStrap", _weaponPivot, new Vector3(0.08f, 0f, 0f), new Vector3(0.62f, 0.74f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.14f, 0.16f, 0.20f), 10);
                    AddAccSprite("GogglesFrame", _weaponPivot, new Vector3(0.36f, 0f, 0f), new Vector3(0.18f, 0.60f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.18f, 0.22f, 0.26f), 11);
                    AddAccSprite("GogglesBridge", _weaponPivot, new Vector3(0.38f, 0f, 0f), new Vector3(0.09f, 0.14f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.55f, 0.62f, 0.70f), 12);
                    AddAccSprite("GogglesLensL", _weaponPivot, new Vector3(0.39f, 0.15f, 0f), new Vector3(0.12f, 0.22f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.28f, 0.90f, 1f), 12);
                    AddAccSprite("GogglesLensR", _weaponPivot, new Vector3(0.39f, -0.15f, 0f), new Vector3(0.12f, 0.22f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.28f, 0.90f, 1f), 12);
                    AddAccSprite("GogglesGlintL", _weaponPivot, new Vector3(0.41f, 0.18f, 0f), new Vector3(0.04f, 0.10f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 13);
                    AddAccSprite("GogglesGlintR", _weaponPivot, new Vector3(0.41f, -0.12f, 0f), new Vector3(0.04f, 0.10f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 13);
                    break;
                case 3: // Hörner-Helm (+ Stirnschiene & Hornringe)
                    AddAccSprite("HelmRim", transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.84f, 0.42f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.36f, 0.38f, 0.42f), 10);
                    AddAccSprite("HelmTrim", transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.86f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.62f, 0.66f, 0.72f), 11);
                    AddAccSprite("HelmRivet", transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.12f, 0.12f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.76f, 0.80f, 0.86f), 12);
                    var h1 = AddAccSprite("HornL", transform, new Vector3(-0.36f, 0.36f, 0f), new Vector3(0.18f, 0.38f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.80f, 0.68f), 11);
                    h1.transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
                    var h1Band = AddAccSprite("HornLBand", transform, new Vector3(-0.31f, 0.30f, 0f), new Vector3(0.20f, 0.07f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.58f, 0.48f, 0.34f), 12);
                    h1Band.transform.localRotation = h1.transform.localRotation;
                    AddAccSprite("HornLTip", transform, new Vector3(-0.48f, 0.48f, 0f), new Vector3(0.10f, 0.20f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.96f, 0.92f, 0.84f), 12);
                    var h2 = AddAccSprite("HornR", transform, new Vector3(0.36f, 0.36f, 0f), new Vector3(0.18f, 0.38f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.80f, 0.68f), 11);
                    h2.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
                    var h2Band = AddAccSprite("HornRBand", transform, new Vector3(0.31f, 0.30f, 0f), new Vector3(0.20f, 0.07f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.58f, 0.48f, 0.34f), 12);
                    h2Band.transform.localRotation = h2.transform.localRotation;
                    AddAccSprite("HornRTip", transform, new Vector3(0.48f, 0.48f, 0f), new Vector3(0.10f, 0.20f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.96f, 0.92f, 0.84f), 12);
                    break;
                case 4: // Heiligenschein (+ Lichtfunken)
                    AddAccSprite("HaloGlow", transform, new Vector3(0f, 0.48f, 0f), new Vector3(1.04f, 0.52f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.88f, 0.32f, 0.38f), 11);
                    AddAccSprite("Halo", transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.76f, 0.32f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.86f, 0.28f, 0.98f), 12);
                    AddAccSprite("HaloInner", transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.62f, 0.22f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.98f, 0.78f, 0.88f), 13);
                    AddAccSprite("HaloSparkL", transform, new Vector3(-0.40f, 0.50f, 0f), new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    AddAccSprite("HaloSparkR", transform, new Vector3(0.40f, 0.50f, 0f), new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    break;
                case 5: // Krone (+ Seiten-Juwelen & Band)
                    AddAccSprite("CrownGlow", transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.90f, 0.76f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.80f, 0.18f, 0.30f), 11);
                    AddAccSprite("Crown", transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.64f, 0.64f, 1f), ProceduralAssetFactory.UiCrownSprite, new Color(1f, 0.80f, 0.18f), 12);
                    AddAccSprite("CrownBand", transform, new Vector3(0f, 0.39f, 0f), new Vector3(0.48f, 0.06f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.84f, 0.58f, 0.08f), 12);
                    AddAccSprite("CrownGem", transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.12f, 0.12f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.95f, 0.20f, 0.32f), 13);
                    AddAccSprite("CrownGemL", transform, new Vector3(-0.16f, 0.43f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.92f, 1f), 13);
                    AddAccSprite("CrownGemR", transform, new Vector3(0.16f, 0.43f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.92f, 1f), 13);
                    break;
                case 6: // Kristall-Aura (+ Orbit-Ring & doppelte Kristallsplitter)
                    AddAccSprite("CrystalCoreGlow", transform, Vector3.zero, new Vector3(1.50f, 1.50f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.32f, 0.92f, 1f, 0.24f), 7);
                    AddAccSprite("CrystalOrbitRing", transform, Vector3.zero, new Vector3(1.16f, 1.16f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.32f, 0.92f, 1f, 0.32f), 8);
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = i * 120f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.58f, Mathf.Sin(ang) * 0.58f, 0f);
                        Color cCol = i % 2 == 0 ? new Color(0.32f, 0.92f, 1f) : new Color(0.76f, 0.42f, 1f);
                        var cr = AddAccSprite($"CrystalShard_{i}", transform, pos, new Vector3(0.16f, 0.30f, 1f), ProceduralAssetFactory.SquareSprite, cCol, 11);
                        cr.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
                        var crIn = AddAccSprite($"CrystalInner_{i}", transform, pos, new Vector3(0.08f, 0.17f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 12);
                        crIn.transform.localRotation = cr.transform.localRotation;
                    }
                    break;
                case 7: // Piraten-Kopftuch (+ Totenkopf-Emblem & Knoten-Ende)
                    AddAccSprite("BandanaTop", transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.80f, 0.36f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.82f, 0.18f, 0.22f), 11);
                    AddAccSprite("BandanaTrim", transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.82f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.84f, 0.32f), 12);
                    AddAccSprite("BandanaEmblem", transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.14f, 0.14f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.96f, 0.94f, 0.88f), 13);
                    AddAccSprite("BandanaKnot", transform, new Vector3(-0.46f, 0.18f, 0f), new Vector3(0.22f, 0.18f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.68f, 0.12f, 0.16f), 11);
                    var bTail = AddAccSprite("BandanaTail", transform, new Vector3(-0.56f, 0.06f, 0f), new Vector3(0.14f, 0.26f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.78f, 0.16f, 0.20f), 10);
                    bTail.transform.localRotation = Quaternion.Euler(0f, 0f, 32f);
                    break;
                case 8: // Ninja-Stirnband (+ Nieten auf Metallplatte & Schwanz-Streifen)
                    AddAccSprite("Headband", _weaponPivot, new Vector3(0.26f, 0f, 0f), new Vector3(0.15f, 0.74f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.18f, 0.24f), 11);
                    AddAccSprite("HeadbandPlate", _weaponPivot, new Vector3(0.36f, 0f, 0f), new Vector3(0.11f, 0.32f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.78f, 0.82f, 0.88f), 12);
                    AddAccSprite("HeadbandRivetL", _weaponPivot, new Vector3(0.36f, 0.12f, 0f), new Vector3(0.04f, 0.04f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.36f, 0.42f), 13);
                    AddAccSprite("HeadbandRivetR", _weaponPivot, new Vector3(0.36f, -0.12f, 0f), new Vector3(0.04f, 0.04f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.36f, 0.42f), 13);
                    AddAccSprite("HeadbandCrest", _weaponPivot, new Vector3(0.38f, 0f, 0f), new Vector3(0.06f, 0.12f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.88f, 0.22f, 0.24f), 13);
                    var nTail1 = AddAccSprite("NinjaTail1", _weaponPivot, new Vector3(-0.44f, 0.14f, 0f), new Vector3(0.34f, 0.09f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.18f, 0.24f), 9);
                    nTail1.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                    var nTail2 = AddAccSprite("NinjaTail2", _weaponPivot, new Vector3(-0.42f, -0.12f, 0f), new Vector3(0.30f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.18f, 0.24f), 9);
                    nTail2.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
                    break;
                case 9: // Engel-Flügel (3. goldene Federspitzen + Lichtkante)
                    var wL = AddAccSprite("WingL", transform, new Vector3(-0.56f, 0.04f, 0f), new Vector3(0.46f, 0.78f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.95f, 0.98f, 1f, 0.92f), 8);
                    wL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    var wL2 = AddAccSprite("WingLInner", transform, new Vector3(-0.48f, -0.06f, 0f), new Vector3(0.28f, 0.52f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.92f, 1f, 0.90f), 9);
                    wL2.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                    var wL3 = AddAccSprite("WingLGold", transform, new Vector3(-0.44f, 0.14f, 0f), new Vector3(0.12f, 0.32f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.92f, 0.56f, 0.85f), 10);
                    wL3.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                    var wR = AddAccSprite("WingR", transform, new Vector3(0.56f, 0.04f, 0f), new Vector3(0.46f, 0.78f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.95f, 0.98f, 1f, 0.92f), 8);
                    wR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                    var wR2 = AddAccSprite("WingRInner", transform, new Vector3(0.48f, -0.06f, 0f), new Vector3(0.28f, 0.52f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.92f, 1f, 0.90f), 9);
                    wR2.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
                    var wR3 = AddAccSprite("WingRGold", transform, new Vector3(0.44f, 0.14f, 0f), new Vector3(0.12f, 0.32f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.92f, 0.56f, 0.85f), 10);
                    wR3.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                    break;
                case 10: // Teufel-Hörner (+ Basisringe & Glutkern)
                    var dL = AddAccSprite("DevilHornL", transform, new Vector3(-0.30f, 0.36f, 0f), new Vector3(0.15f, 0.42f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.14f, 0.16f), 11);
                    dL.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                    var dLBase = AddAccSprite("DevilBaseL", transform, new Vector3(-0.22f, 0.24f, 0f), new Vector3(0.18f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.32f, 0.08f, 0.10f), 12);
                    dLBase.transform.localRotation = dL.transform.localRotation;
                    AddAccSprite("DevilTipL", transform, new Vector3(-0.42f, 0.52f, 0f), new Vector3(0.09f, 0.16f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.20f, 0.06f, 0.08f), 12);
                    var dR = AddAccSprite("DevilHornR", transform, new Vector3(0.30f, 0.36f, 0f), new Vector3(0.15f, 0.42f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.14f, 0.16f), 11);
                    dR.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
                    var dRBase = AddAccSprite("DevilBaseR", transform, new Vector3(0.22f, 0.24f, 0f), new Vector3(0.18f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.32f, 0.08f, 0.10f), 12);
                    dRBase.transform.localRotation = dR.transform.localRotation;
                    AddAccSprite("DevilTipR", transform, new Vector3(0.42f, 0.52f, 0f), new Vector3(0.09f, 0.16f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.20f, 0.06f, 0.08f), 12);
                    break;
                case 11: // Laser-Visier (+ Scanlinie & Seiten-Sensor)
                    AddAccSprite("LaserFrame", _weaponPivot, new Vector3(0.34f, 0f, 0f), new Vector3(0.16f, 0.66f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.18f, 0.22f), 11);
                    AddAccSprite("LaserVisor", _weaponPivot, new Vector3(0.40f, 0f, 0f), new Vector3(0.10f, 0.58f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.22f, 0.30f), 12);
                    AddAccSprite("LaserScanLine", _weaponPivot, new Vector3(0.42f, 0f, 0f), new Vector3(0.03f, 0.50f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.72f, 0.76f), 13);
                    AddAccSprite("LaserDot", _weaponPivot, new Vector3(0.44f, 0.18f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    AddAccSprite("LaserVisorGlow", _weaponPivot, new Vector3(0.50f, 0f, 0f), new Vector3(0.42f, 0.84f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.18f, 0.24f, 0.48f), 10);
                    break;
                case 12: // Zylinder-Hut (+ Glanzstreifen & Hutband-Rand)
                    AddAccSprite("TopHatBrim", transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.80f, 0.15f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.16f, 0.20f), 11);
                    AddAccSprite("TopHatBody", transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.48f, 0.44f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.24f, 0.24f, 0.28f), 11);
                    AddAccSprite("TopHatShine", transform, new Vector3(-0.12f, 0.58f, 0f), new Vector3(0.07f, 0.36f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.36f, 0.36f, 0.44f), 12);
                    AddAccSprite("TopHatBand", transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.50f, 0.10f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.86f, 0.22f, 0.24f), 12);
                    AddAccSprite("TopHatBuckle", transform, new Vector3(0.10f, 0.42f, 0f), new Vector3(0.12f, 0.12f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.82f, 0.24f), 13);
                    AddAccSprite("TopHatBucklePin", transform, new Vector3(0.10f, 0.42f, 0f), new Vector3(0.05f, 0.05f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.20f, 0.16f, 0.12f), 14);
                    break;
                case 13: // Katzen-Ohren (+ Haar-Büschel & Spitzen)
                    var cL = AddAccSprite("CatEarL", transform, new Vector3(-0.28f, 0.38f, 0f), new Vector3(0.22f, 0.28f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.56f, 0.78f), 11);
                    cL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
                    var cLIn = AddAccSprite("CatEarLIn", transform, new Vector3(-0.28f, 0.36f, 0f), new Vector3(0.11f, 0.16f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.84f, 0.92f), 12);
                    cLIn.transform.localRotation = cL.transform.localRotation;
                    AddAccSprite("CatEarRingL", transform, new Vector3(-0.37f, 0.42f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.86f, 0.24f), 13);
                    var cR = AddAccSprite("CatEarR", transform, new Vector3(0.28f, 0.38f, 0f), new Vector3(0.22f, 0.28f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.56f, 0.78f), 11);
                    cR.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
                    var cRIn = AddAccSprite("CatEarRIn", transform, new Vector3(0.28f, 0.36f, 0f), new Vector3(0.11f, 0.16f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.84f, 0.92f), 12);
                    cRIn.transform.localRotation = cR.transform.localRotation;
                    AddAccSprite("CatEarRingR", transform, new Vector3(0.37f, 0.42f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.86f, 0.24f), 13);
                    break;
                case 14: // Samurai-Kamm (+ Nackenschutz & Goldring)
                    AddAccSprite("SamuraiBase", transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.36f, 0.16f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.22f, 0.26f), 11);
                    AddAccSprite("SamuraiRim", transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.68f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.36f, 0.36f, 0.42f), 10);
                    var sL = AddAccSprite("SamuraiL", transform, new Vector3(-0.22f, 0.50f, 0f), new Vector3(0.12f, 0.46f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.94f, 0.76f, 0.24f), 12);
                    sL.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
                    var sR = AddAccSprite("SamuraiR", transform, new Vector3(0.22f, 0.50f, 0f), new Vector3(0.12f, 0.46f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.94f, 0.76f, 0.24f), 12);
                    sR.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    AddAccSprite("SamuraiCrestRing", transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.18f, 0.18f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.98f, 0.82f, 0.28f), 12);
                    AddAccSprite("SamuraiCrest", transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.12f, 0.12f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.92f, 0.22f, 0.22f), 13);
                    break;
                case 15: // Sternen-Kranz (+ Zwischensterne)
                    AddAccSprite("StarRing", transform, Vector3.zero, new Vector3(1.14f, 1.14f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.76f, 0.88f, 1f, 0.48f), 9);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.57f, Mathf.Sin(ang) * 0.57f, 0f);
                        AddAccSprite($"StarOrbit_{i}", transform, pos, new Vector3(0.18f, 0.18f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.76f, 0.88f, 1f), 11);
                        AddAccSprite($"StarCore_{i}", transform, pos, new Vector3(0.09f, 0.09f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 12);
                        float mAng = (i * 90f + 45f) * Mathf.Deg2Rad;
                        AddAccSprite($"StarMini_{i}", transform, new Vector3(Mathf.Cos(mAng) * 0.57f, Mathf.Sin(mAng) * 0.57f, 0f), new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.88f, 0.94f, 1f), 11);
                    }
                    break;
                case 16: // Energie-Kern (+ 4 Kern-Knoten)
                    AddAccSprite("EnergyRing", transform, Vector3.zero, new Vector3(1.18f, 1.18f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.28f, 1f, 0.72f, 0.84f), 8);
                    AddAccSprite("EnergyRingInner", transform, Vector3.zero, new Vector3(0.98f, 0.98f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.75f, 1f, 0.90f, 0.60f), 9);
                    AddAccSprite("EnergyGlow", transform, Vector3.zero, new Vector3(1.48f, 1.48f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.28f, 1f, 0.72f, 0.30f), 7);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                        AddAccSprite($"EnergyNode_{i}", transform, new Vector3(Mathf.Cos(ang) * 0.59f, Mathf.Sin(ang) * 0.59f, 0f), new Vector3(0.11f, 0.11f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.82f, 1f, 0.94f), 11);
                    }
                    break;
                case 17: // Schatten-Umhang (+ Kragen-Spitzen & Edelstein)
                    AddAccSprite("ShadowCloak", transform, new Vector3(0f, -0.06f, 0f), new Vector3(1.36f, 1.36f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.46f, 0.22f, 0.72f, 0.64f), 7);
                    AddAccSprite("ShadowRim", transform, new Vector3(0f, -0.06f, 0f), new Vector3(1.14f, 1.14f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.68f, 0.38f, 0.96f, 0.52f), 8);
                    AddAccSprite("ShadowClasp", transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.14f, 0.14f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.84f, 0.54f, 1f), 11);
                    break;
                case 18: // Phönix-Flügel (+ weiße Glutkerne)
                    var pwL = AddAccSprite("PhoenixWingL", transform, new Vector3(-0.62f, 0.04f, 0f), new Vector3(0.52f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.46f, 0.10f, 0.92f), 8);
                    pwL.transform.localRotation = Quaternion.Euler(0f, 0f, 26f);
                    var pwL2 = AddAccSprite("PhoenixTipL", transform, new Vector3(-0.56f, -0.08f, 0f), new Vector3(0.28f, 0.54f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.84f, 0.22f, 0.92f), 9);
                    pwL2.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
                    var pwL3 = AddAccSprite("PhoenixCoreL", transform, new Vector3(-0.52f, 0.06f, 0f), new Vector3(0.12f, 0.30f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.98f, 0.74f), 10);
                    pwL3.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
                    var pwR = AddAccSprite("PhoenixWingR", transform, new Vector3(0.62f, 0.04f, 0f), new Vector3(0.52f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.46f, 0.10f, 0.92f), 8);
                    pwR.transform.localRotation = Quaternion.Euler(0f, 0f, -26f);
                    var pwR2 = AddAccSprite("PhoenixTipR", transform, new Vector3(0.56f, -0.08f, 0f), new Vector3(0.28f, 0.54f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.84f, 0.22f, 0.92f), 9);
                    pwR2.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    var pwR3 = AddAccSprite("PhoenixCoreR", transform, new Vector3(0.52f, 0.06f, 0f), new Vector3(0.12f, 0.30f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.98f, 0.74f), 10);
                    pwR3.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
                    break;
                case 19: // Cyber-Antennen (+ Verbindungskabel & weiße Spitzenkerne)
                    AddAccSprite("AntBridge", transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.54f, 0.06f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.18f, 0.22f, 0.28f), 10);
                    AddAccSprite("AntBaseL", transform, new Vector3(-0.24f, 0.42f, 0f), new Vector3(0.08f, 0.34f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.26f, 0.32f), 11);
                    AddAccSprite("AntTipL", transform, new Vector3(-0.24f, 0.60f, 0f), new Vector3(0.15f, 0.15f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.18f, 0.94f, 1f), 12);
                    AddAccSprite("AntCoreL", transform, new Vector3(-0.24f, 0.60f, 0f), new Vector3(0.06f, 0.06f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    AddAccSprite("AntBaseR", transform, new Vector3(0.24f, 0.42f, 0f), new Vector3(0.08f, 0.34f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.26f, 0.32f), 11);
                    AddAccSprite("AntTipR", transform, new Vector3(0.24f, 0.60f, 0f), new Vector3(0.15f, 0.15f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.18f, 0.94f, 1f), 12);
                    AddAccSprite("AntCoreR", transform, new Vector3(0.24f, 0.60f, 0f), new Vector3(0.06f, 0.06f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    break;
                case 20: // Platin-Tiara (+ Saphir-Seitenedelsteine & Lichtkante)
                    AddAccSprite("TiaraBase", transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.68f, 0.16f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.84f, 0.92f, 1f), 11);
                    AddAccSprite("TiaraPeakC", transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.14f, 0.28f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.95f, 0.98f, 1f), 12);
                    AddAccSprite("TiaraPeakL", transform, new Vector3(-0.22f, 0.47f, 0f), new Vector3(0.10f, 0.18f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.94f, 1f), 12);
                    AddAccSprite("TiaraPeakR", transform, new Vector3(0.22f, 0.47f, 0f), new Vector3(0.10f, 0.18f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.94f, 1f), 12);
                    AddAccSprite("TiaraGem", transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.12f, 0.12f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.22f, 0.68f, 1f), 13);
                    AddAccSprite("TiaraGemL", transform, new Vector3(-0.22f, 0.40f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.45f, 0.90f, 1f), 13);
                    AddAccSprite("TiaraGemR", transform, new Vector3(0.22f, 0.40f, 0f), new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.45f, 0.90f, 1f), 13);
                    break;
                case 21: // Blitz-Kranz (+ äußerer Lichtbogen)
                    AddAccSprite("BlitzHalo", transform, Vector3.zero, new Vector3(1.20f, 1.20f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.32f, 0.86f, 1f, 0.62f), 9);
                    AddAccSprite("BlitzOuterArc", transform, Vector3.zero, new Vector3(1.34f, 1.34f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.68f, 0.94f, 1f, 0.28f), 8);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.60f, Mathf.Sin(ang) * 0.60f, 0f);
                        AddAccSprite($"BlitzNode_{i}", transform, pos, new Vector3(0.18f, 0.18f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.86f, 1f), 11);
                        AddAccSprite($"BlitzCore_{i}", transform, pos, new Vector3(0.09f, 0.09f, 1f), ProceduralAssetFactory.CircleSprite, new Color(1f, 0.94f, 0.45f), 12);
                    }
                    break;
                case 22: // Mecha-Visier (+ zentrale Sensorlinse & Optik-Reflexe)
                    AddAccSprite("MechaFrame", _weaponPivot, new Vector3(0.34f, 0f, 0f), new Vector3(0.20f, 0.72f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.24f, 0.26f, 0.30f), 11);
                    AddAccSprite("MechaSensor", _weaponPivot, new Vector3(0.42f, 0f, 0f), new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.28f, 0.94f, 1f), 13);
                    AddAccSprite("MechaOpticL", _weaponPivot, new Vector3(0.42f, 0.17f, 0f), new Vector3(0.12f, 0.24f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.68f, 0.14f), 12);
                    AddAccSprite("MechaOpticR", _weaponPivot, new Vector3(0.42f, -0.17f, 0f), new Vector3(0.12f, 0.24f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.68f, 0.14f), 12);
                    AddAccSprite("MechaGlintL", _weaponPivot, new Vector3(0.44f, 0.21f, 0f), new Vector3(0.04f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 13);
                    AddAccSprite("MechaGlintR", _weaponPivot, new Vector3(0.44f, -0.13f, 0f), new Vector3(0.04f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 13);
                    AddAccSprite("MechaGlow", _weaponPivot, new Vector3(0.54f, 0f, 0f), new Vector3(0.36f, 0.80f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.68f, 0.14f, 0.38f), 10);
                    break;
                case 23: // Dämonen-Flügel (+ Krallenspitzen)
                    var dwL = AddAccSprite("DemonWingL", transform, new Vector3(-0.62f, 0.06f, 0f), new Vector3(0.54f, 0.82f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.76f, 0.10f, 0.18f, 0.90f), 8);
                    dwL.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                    var dwL2 = AddAccSprite("DemonRibL", transform, new Vector3(-0.56f, 0.14f, 0f), new Vector3(0.14f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.24f, 0.06f, 0.10f), 9);
                    dwL2.transform.localRotation = Quaternion.Euler(0f, 0f, 48f);
                    AddAccSprite("DemonClawL", transform, new Vector3(-0.76f, 0.34f, 0f), new Vector3(0.10f, 0.14f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.95f, 0.24f, 0.28f), 10);
                    var dwR = AddAccSprite("DemonWingR", transform, new Vector3(0.62f, 0.06f, 0f), new Vector3(0.54f, 0.82f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.76f, 0.10f, 0.18f, 0.90f), 8);
                    dwR.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
                    var dwR2 = AddAccSprite("DemonRibR", transform, new Vector3(0.56f, 0.14f, 0f), new Vector3(0.14f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.24f, 0.06f, 0.10f), 9);
                    dwR2.transform.localRotation = Quaternion.Euler(0f, 0f, -48f);
                    AddAccSprite("DemonClawR", transform, new Vector3(0.76f, 0.34f, 0f), new Vector3(0.10f, 0.14f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.95f, 0.24f, 0.28f), 10);
                    break;
                case 24: // Runen-Zirkel (+ innerer Ring & Runenkerne)
                    AddAccSprite("RuneRing", transform, Vector3.zero, new Vector3(1.26f, 1.26f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.76f, 0.36f, 1f, 0.65f), 8);
                    AddAccSprite("RuneInner", transform, Vector3.zero, new Vector3(1.04f, 1.04f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.90f, 0.62f, 1f, 0.36f), 8);
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.62f, Mathf.Sin(ang) * 0.62f, 0f);
                        var rn = AddAccSprite($"RuneGem_{i}", transform, pos, new Vector3(0.12f, 0.20f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.76f, 0.36f, 1f), 11);
                        rn.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
                        AddAccSprite($"RuneCore_{i}", transform, pos, new Vector3(0.06f, 0.09f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.96f, 0.86f, 1f), 12);
                    }
                    break;
                case 25: // Drachen-Hörner (+ goldene Ringe & Glutkern)
                    var drL = AddAccSprite("DragonHornL", transform, new Vector3(-0.34f, 0.38f, 0f), new Vector3(0.18f, 0.54f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.26f, 0.18f, 0.12f), 11);
                    drL.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);
                    var drLB = AddAccSprite("DragonBandL", transform, new Vector3(-0.32f, 0.35f, 0f), new Vector3(0.21f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.72f, 0.20f), 12);
                    drLB.transform.localRotation = drL.transform.localRotation;
                    AddAccSprite("DragonTipL", transform, new Vector3(-0.50f, 0.58f, 0f), new Vector3(0.12f, 0.22f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.98f, 0.68f, 0.16f), 12);
                    var drR = AddAccSprite("DragonHornR", transform, new Vector3(0.34f, 0.38f, 0f), new Vector3(0.18f, 0.54f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.26f, 0.18f, 0.12f), 11);
                    drR.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);
                    var drRB = AddAccSprite("DragonBandR", transform, new Vector3(0.32f, 0.35f, 0f), new Vector3(0.21f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.72f, 0.20f), 12);
                    drRB.transform.localRotation = drR.transform.localRotation;
                    AddAccSprite("DragonTipR", transform, new Vector3(0.50f, 0.58f, 0f), new Vector3(0.12f, 0.22f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.98f, 0.68f, 0.16f), 12);
                    break;
                case 26: // Nova-Reaktor (+ 4 Orbit-Reaktorknoten)
                    AddAccSprite("NovaOuter", transform, Vector3.zero, new Vector3(1.30f, 1.30f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.72f, 0.18f, 0.85f), 8);
                    AddAccSprite("NovaInner", transform, Vector3.zero, new Vector3(1.06f, 1.06f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.38f, 0.94f, 1f, 0.75f), 9);
                    AddAccSprite("NovaGlow", transform, Vector3.zero, new Vector3(1.56f, 1.56f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.78f, 0.24f, 0.34f), 7);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90f * Mathf.Deg2Rad;
                        AddAccSprite($"NovaCell_{i}", transform, new Vector3(Mathf.Cos(ang) * 0.65f, Mathf.Sin(ang) * 0.65f, 0f), new Vector3(0.11f, 0.11f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.38f, 0.94f, 1f), 12);
                    }
                    break;
                case 27: // Götter-Aura (+ äußerer Strahlenring & Kronenjuwel)
                    AddAccSprite("GodGlow", transform, Vector3.zero, new Vector3(1.75f, 1.75f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.94f, 0.56f, 0.44f), 7);
                    AddAccSprite("GodHaloRing", transform, Vector3.zero, new Vector3(1.26f, 1.26f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.90f, 0.42f, 0.88f), 8);
                    AddAccSprite("GodCrown", transform, new Vector3(0f, 0.54f, 0f), new Vector3(0.68f, 0.68f, 1f), ProceduralAssetFactory.UiCrownSprite, new Color(1f, 0.92f, 0.44f), 12);
                    AddAccSprite("GodCrownGem", transform, new Vector3(0f, 0.47f, 0f), new Vector3(0.11f, 0.11f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.66f, Mathf.Sin(ang) * 0.66f, 0f);
                        AddAccSprite($"GodOrb_{i}", transform, pos, new Vector3(0.16f, 0.16f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    }
                    break;
                case 28: // Taktik-Helm (+ Funkantenne & NVG-Optikringe)
                    AddAccSprite("TacHelmShell", transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.86f, 0.56f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.28f, 0.36f, 0.24f), 10);
                    AddAccSprite("TacHelmBand", transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.88f, 0.14f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.18f, 0.20f, 0.18f), 11);
                    AddAccSprite("TacHelmComms", transform, new Vector3(-0.42f, 0.30f, 0f), new Vector3(0.06f, 0.26f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.14f, 0.16f, 0.14f), 11);
                    AddAccSprite("TacHelmMount", _weaponPivot, new Vector3(0.40f, 0f, 0f), new Vector3(0.16f, 0.26f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.18f, 0.20f), 12);
                    AddAccSprite("TacHelmNvg", _weaponPivot, new Vector3(0.47f, 0.08f, 0f), new Vector3(0.11f, 0.11f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.98f, 0.42f), 13);
                    AddAccSprite("TacHelmNvg2", _weaponPivot, new Vector3(0.47f, -0.08f, 0f), new Vector3(0.11f, 0.11f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.32f, 0.98f, 0.42f), 13);
                    AddAccSprite("TacHelmNvgDot1", _weaponPivot, new Vector3(0.48f, 0.08f, 0f), new Vector3(0.05f, 0.05f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    AddAccSprite("TacHelmNvgDot2", _weaponPivot, new Vector3(0.48f, -0.08f, 0f), new Vector3(0.05f, 0.05f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    break;
                case 29: // Feuer-Kranz (+ weiße Kernfunken)
                    AddAccSprite("FireAuraGlow", transform, Vector3.zero, new Vector3(1.56f, 1.56f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.38f, 0.08f, 0.38f), 7);
                    AddAccSprite("FireRing", transform, Vector3.zero, new Vector3(1.18f, 1.18f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.56f, 0.12f, 0.78f), 8);
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.60f, Mathf.Sin(ang) * 0.60f, 0f);
                        var fl = AddAccSprite($"Flame_{i}", transform, pos, new Vector3(0.19f, 0.30f, 1f), ProceduralAssetFactory.CircleSprite, new Color(1f, 0.44f, 0.10f), 11);
                        fl.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
                        AddAccSprite($"FlameCore_{i}", transform, pos, new Vector3(0.09f, 0.14f, 1f), ProceduralAssetFactory.CircleSprite, new Color(1f, 0.90f, 0.32f), 12);
                        AddAccSprite($"FlameHot_{i}", transform, pos, new Vector3(0.04f, 0.06f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    }
                    break;
                case 30: // Kryo-Visier (+ Frost-Reflexlinie)
                    AddAccSprite("CryoFrame", _weaponPivot, new Vector3(0.34f, 0f, 0f), new Vector3(0.18f, 0.70f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.16f, 0.24f, 0.32f), 11);
                    AddAccSprite("CryoGlass", _weaponPivot, new Vector3(0.41f, 0f, 0f), new Vector3(0.12f, 0.62f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.36f, 0.94f, 1f, 0.92f), 12);
                    AddAccSprite("CryoFrostLine", _weaponPivot, new Vector3(0.43f, 0.12f, 0f), new Vector3(0.04f, 0.26f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 13);
                    AddAccSprite("CryoGlow", _weaponPivot, new Vector3(0.48f, 0f, 0f), new Vector3(0.44f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.36f, 0.94f, 1f, 0.44f), 10);
                    break;
                case 31: // Fuchs-Ohren (+ weiße Fellspitzen)
                    var fL = AddAccSprite("FoxEarL", transform, new Vector3(-0.30f, 0.40f, 0f), new Vector3(0.24f, 0.36f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.48f, 0.14f), 11);
                    fL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    var fLIn = AddAccSprite("FoxEarLIn", transform, new Vector3(-0.30f, 0.36f, 0f), new Vector3(0.12f, 0.20f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.98f, 0.94f, 0.88f), 12);
                    fLIn.transform.localRotation = fL.transform.localRotation;
                    AddAccSprite("FoxTipL", transform, new Vector3(-0.37f, 0.54f, 0f), new Vector3(0.09f, 0.09f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.98f, 0.96f, 0.92f), 13);
                    var fR = AddAccSprite("FoxEarR", transform, new Vector3(0.30f, 0.40f, 0f), new Vector3(0.24f, 0.36f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.48f, 0.14f), 11);
                    fR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                    var fRIn = AddAccSprite("FoxEarRIn", transform, new Vector3(0.30f, 0.36f, 0f), new Vector3(0.12f, 0.20f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.98f, 0.94f, 0.88f), 12);
                    fRIn.transform.localRotation = fR.transform.localRotation;
                    AddAccSprite("FoxTipR", transform, new Vector3(0.37f, 0.54f, 0f), new Vector3(0.09f, 0.09f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.98f, 0.96f, 0.92f), 13);
                    break;
                case 32: // Donner-Flügel (+ weiße Blitzkerne)
                    var twL = AddAccSprite("ThunderWingL", transform, new Vector3(-0.62f, 0.05f, 0f), new Vector3(0.52f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.28f, 0.84f, 1f, 0.92f), 8);
                    twL.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
                    var twL2 = AddAccSprite("ThunderBoltL", transform, new Vector3(-0.56f, 0.12f, 0f), new Vector3(0.14f, 0.62f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.90f, 0.28f), 9);
                    twL2.transform.localRotation = Quaternion.Euler(0f, 0f, 44f);
                    var twL3 = AddAccSprite("ThunderCoreL", transform, new Vector3(-0.56f, 0.12f, 0f), new Vector3(0.06f, 0.40f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 10);
                    twL3.transform.localRotation = twL2.transform.localRotation;
                    var twR = AddAccSprite("ThunderWingR", transform, new Vector3(0.62f, 0.05f, 0f), new Vector3(0.52f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.28f, 0.84f, 1f, 0.92f), 8);
                    twR.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
                    var twR2 = AddAccSprite("ThunderBoltR", transform, new Vector3(0.56f, 0.12f, 0f), new Vector3(0.14f, 0.62f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.90f, 0.28f), 9);
                    twR2.transform.localRotation = Quaternion.Euler(0f, 0f, -44f);
                    var twR3 = AddAccSprite("ThunderCoreR", transform, new Vector3(0.56f, 0.12f, 0f), new Vector3(0.06f, 0.40f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 10);
                    twR3.transform.localRotation = twR2.transform.localRotation;
                    break;
                case 33: // Pharao-Krone (+ goldenes Stirnband)
                    AddAccSprite("PharaohCloth", transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.96f, 0.62f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.94f, 0.78f, 0.20f), 9);
                    AddAccSprite("PharaohStripeL", transform, new Vector3(-0.34f, 0.12f, 0f), new Vector3(0.14f, 0.54f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.12f, 0.34f, 0.84f), 10);
                    AddAccSprite("PharaohStripeR", transform, new Vector3(0.34f, 0.12f, 0f), new Vector3(0.14f, 0.54f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.12f, 0.34f, 0.84f), 10);
                    AddAccSprite("PharaohBand", transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.84f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.90f, 0.34f), 11);
                    AddAccSprite("PharaohCrest", transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.20f, 0.34f, 1f), ProceduralAssetFactory.CircleSprite, new Color(1f, 0.86f, 0.24f), 12);
                    AddAccSprite("PharaohGem", transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.10f, 0.10f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.18f, 0.90f, 1f), 13);
                    break;
                case 34: // Vampir-Kragen (+ goldene Kette & Innenfutter)
                    AddAccSprite("VampGlow", transform, new Vector3(0f, -0.04f, 0f), new Vector3(1.44f, 1.44f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.72f, 0.08f, 0.18f, 0.48f), 7);
                    var vcL = AddAccSprite("VampWingL", transform, new Vector3(-0.48f, 0.24f, 0f), new Vector3(0.28f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.20f, 0.05f, 0.10f), 9);
                    vcL.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
                    var vcLIn = AddAccSprite("VampWingLIn", transform, new Vector3(-0.44f, 0.24f, 0f), new Vector3(0.14f, 0.44f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.62f, 0.08f, 0.16f), 10);
                    vcLIn.transform.localRotation = vcL.transform.localRotation;
                    var vcR = AddAccSprite("VampWingR", transform, new Vector3(0.48f, 0.24f, 0f), new Vector3(0.28f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.20f, 0.05f, 0.10f), 9);
                    vcR.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    var vcRIn = AddAccSprite("VampWingRIn", transform, new Vector3(0.44f, 0.24f, 0f), new Vector3(0.14f, 0.44f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.62f, 0.08f, 0.16f), 10);
                    vcRIn.transform.localRotation = vcR.transform.localRotation;
                    AddAccSprite("VampRuby", transform, new Vector3(0f, -0.34f, 0f), new Vector3(0.16f, 0.16f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.96f, 0.12f, 0.26f), 12);
                    AddAccSprite("VampRubyCore", transform, new Vector3(0f, -0.34f, 0f), new Vector3(0.06f, 0.06f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    break;
                case 35: // Plasma-Heiligenschein (+ Plasma-Knoten)
                    AddAccSprite("PlasmaHaloGlow", transform, new Vector3(0f, 0.50f, 0f), new Vector3(1.16f, 0.54f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.96f, 0.30f, 1f, 0.48f), 11);
                    AddAccSprite("PlasmaHaloOuter", transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.84f, 0.34f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.96f, 0.32f, 1f), 12);
                    AddAccSprite("PlasmaHaloInner", transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.60f, 0.22f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.28f, 0.96f, 1f), 13);
                    AddAccSprite("PlasmaNodeL", transform, new Vector3(-0.42f, 0.50f, 0f), new Vector3(0.10f, 0.10f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    AddAccSprite("PlasmaNodeR", transform, new Vector3(0.42f, 0.50f, 0f), new Vector3(0.10f, 0.10f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    break;
                case 36: // Orbital-Satelliten (+ Solarpaneele)
                    AddAccSprite("OrbitalTrack1", transform, Vector3.zero, new Vector3(1.36f, 1.36f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.42f, 0.86f, 1f, 0.55f), 8);
                    AddAccSprite("OrbitalTrack2", transform, Vector3.zero, new Vector3(1.14f, 1.14f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.92f, 0.96f, 1f, 0.35f), 8);
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = (i * 120f + 30f) * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.68f, Mathf.Sin(ang) * 0.68f, 0f);
                        var panel = AddAccSprite($"SatPanel_{i}", transform, pos, new Vector3(0.32f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.20f, 0.52f, 0.92f), 10);
                        panel.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
                        AddAccSprite($"SatBody_{i}", transform, pos, new Vector3(0.16f, 0.16f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.84f, 0.90f, 0.98f), 11);
                        AddAccSprite($"SatCore_{i}", transform, pos, new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.26f, 0.94f, 1f), 12);
                    }
                    break;
                case 37: // Mecha-Hörner (+ Cyan-Energieadern)
                    AddAccSprite("MechaHornBase", transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.24f, 0.18f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.20f, 0.22f), 12);
                    var mhL = AddAccSprite("MechaHornL", transform, new Vector3(-0.28f, 0.50f, 0f), new Vector3(0.12f, 0.52f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.96f, 1f), 11);
                    mhL.transform.localRotation = Quaternion.Euler(0f, 0f, 52f);
                    var mhLC = AddAccSprite("MechaHornLCyan", transform, new Vector3(-0.28f, 0.50f, 0f), new Vector3(0.04f, 0.36f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.28f, 0.94f, 1f), 12);
                    mhLC.transform.localRotation = mhL.transform.localRotation;
                    var mhR = AddAccSprite("MechaHornR", transform, new Vector3(0.28f, 0.50f, 0f), new Vector3(0.12f, 0.52f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.96f, 1f), 11);
                    mhR.transform.localRotation = Quaternion.Euler(0f, 0f, -52f);
                    var mhRC = AddAccSprite("MechaHornRCyan", transform, new Vector3(0.28f, 0.50f, 0f), new Vector3(0.04f, 0.36f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.28f, 0.94f, 1f), 12);
                    mhRC.transform.localRotation = mhR.transform.localRotation;
                    AddAccSprite("MechaHornGem", transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.12f, 0.12f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.28f, 0.94f, 1f), 13);
                    break;
                case 38: // Void-Portal (+ innere weiße Funkenpunkte)
                    AddAccSprite("VoidGlow", transform, Vector3.zero, new Vector3(1.66f, 1.66f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.46f, 0.14f, 0.92f, 0.50f), 7);
                    AddAccSprite("VoidOuter", transform, Vector3.zero, new Vector3(1.34f, 1.34f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.70f, 0.28f, 1f, 0.88f), 8);
                    AddAccSprite("VoidMid", transform, Vector3.zero, new Vector3(1.12f, 1.12f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.14f, 0.06f, 0.24f, 0.92f), 9);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.65f, Mathf.Sin(ang) * 0.65f, 0f);
                        AddAccSprite($"VoidSpark_{i}", transform, pos, new Vector3(0.15f, 0.15f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.84f, 0.46f, 1f), 11);
                        AddAccSprite($"VoidCore_{i}", transform, pos, new Vector3(0.07f, 0.07f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 12);
                    }
                    break;
                case 39: // Smaragd-Flügel (+ Kristallkante)
                    var ewL = AddAccSprite("EmWingL", transform, new Vector3(-0.62f, 0.04f, 0f), new Vector3(0.50f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.16f, 0.92f, 0.52f, 0.88f), 8);
                    ewL.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
                    var ewL2 = AddAccSprite("EmBladeL", transform, new Vector3(-0.56f, -0.06f, 0f), new Vector3(0.24f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.48f, 1f, 0.74f, 0.94f), 9);
                    ewL2.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);
                    var ewL3 = AddAccSprite("EmEdgeL", transform, new Vector3(-0.54f, 0.06f, 0f), new Vector3(0.08f, 0.40f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 10);
                    ewL3.transform.localRotation = ewL2.transform.localRotation;
                    var ewR = AddAccSprite("EmWingR", transform, new Vector3(0.62f, 0.04f, 0f), new Vector3(0.50f, 0.86f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.16f, 0.92f, 0.52f, 0.88f), 8);
                    ewR.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
                    var ewR2 = AddAccSprite("EmBladeR", transform, new Vector3(0.56f, -0.06f, 0f), new Vector3(0.24f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.48f, 1f, 0.74f, 0.94f), 9);
                    ewR2.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);
                    var ewR3 = AddAccSprite("EmEdgeR", transform, new Vector3(0.54f, 0.06f, 0f), new Vector3(0.08f, 0.40f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 10);
                    ewR3.transform.localRotation = ewR2.transform.localRotation;
                    break;
                case 40: // Ritter-Helm (+ roter Federkamm-Kern & Visierkreuz)
                    AddAccSprite("KnightBody", transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.84f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.66f, 0.72f, 0.80f), 10);
                    AddAccSprite("KnightSlit", _weaponPivot, new Vector3(0.36f, 0f, 0f), new Vector3(0.12f, 0.48f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.12f, 0.14f, 0.18f), 12);
                    AddAccSprite("KnightVisorTrim", _weaponPivot, new Vector3(0.39f, 0f, 0f), new Vector3(0.05f, 0.50f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.80f, 0.24f), 13);
                    AddAccSprite("KnightPlume", transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.20f, 0.34f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.90f, 0.18f, 0.24f), 12);
                    AddAccSprite("KnightTrim", transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.86f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.96f, 0.80f, 0.24f), 11);
                    break;
                case 41: // Sonnen-Korona (+ leuchtende Strahlenspitzen)
                    AddAccSprite("SunGlow", transform, Vector3.zero, new Vector3(1.74f, 1.74f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.74f, 0.16f, 0.46f), 7);
                    AddAccSprite("SunRing", transform, Vector3.zero, new Vector3(1.24f, 1.24f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.86f, 0.26f, 0.92f), 8);
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * 45f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.68f, Mathf.Sin(ang) * 0.68f, 0f);
                        var ray = AddAccSprite($"SunRay_{i}", transform, pos, new Vector3(0.10f, 0.24f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.88f, 0.30f), 11);
                        ray.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
                        AddAccSprite($"SunTip_{i}", transform, new Vector3(Mathf.Cos(ang) * 0.78f, Mathf.Sin(ang) * 0.78f, 0f), new Vector3(0.06f, 0.06f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 12);
                    }
                    break;
                case 42: // Cyber-Samurai (+ Neon-Stirnsymbol)
                    AddAccSprite("CSamKabuto", transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.88f, 0.44f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.14f, 0.16f, 0.24f), 10);
                    AddAccSprite("CSamTrim", transform, new Vector3(0f, 0.10f, 0f), new Vector3(0.90f, 0.07f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.96f, 1f), 11);
                    var csL = AddAccSprite("CSamHornL", transform, new Vector3(-0.26f, 0.48f, 0f), new Vector3(0.12f, 0.46f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.96f, 1f), 12);
                    csL.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);
                    var csR = AddAccSprite("CSamHornR", transform, new Vector3(0.26f, 0.48f, 0f), new Vector3(0.12f, 0.46f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.96f, 1f), 12);
                    csR.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);
                    AddAccSprite("CSamVisor", _weaponPivot, new Vector3(0.38f, 0f, 0f), new Vector3(0.12f, 0.56f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.22f, 0.38f), 13);
                    AddAccSprite("CSamCore", _weaponPivot, new Vector3(0.41f, 0f, 0f), new Vector3(0.04f, 0.42f, 1f), ProceduralAssetFactory.SquareSprite, Color.white, 14);
                    break;
                case 43: // Blut-Katana-Kranz (+ weiße Klingen-Schneide & Parier-Kern)
                    AddAccSprite("KatanaRing", transform, Vector3.zero, new Vector3(1.28f, 1.28f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.92f, 0.16f, 0.24f, 0.68f), 8);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.66f, Mathf.Sin(ang) * 0.66f, 0f);
                        var bl = AddAccSprite($"Katana_{i}", transform, pos, new Vector3(0.10f, 0.44f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.94f, 0.96f, 1f), 11);
                        bl.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                        var edge = AddAccSprite($"KatanaEdge_{i}", transform, pos, new Vector3(0.04f, 0.40f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.42f, 0.48f), 12);
                        edge.transform.localRotation = bl.transform.localRotation;
                        var hilt = AddAccSprite($"KatanaHilt_{i}", transform, pos, new Vector3(0.18f, 0.08f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.92f, 0.18f, 0.24f), 13);
                        hilt.transform.localRotation = bl.transform.localRotation;
                    }
                    break;
                case 44: // Galaxie-Nebel (+ weiße Sternkerne)
                    AddAccSprite("GalGlow", transform, Vector3.zero, new Vector3(1.80f, 1.80f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.46f, 0.24f, 0.96f, 0.44f), 7);
                    AddAccSprite("GalOuter", transform, Vector3.zero, new Vector3(1.36f, 1.36f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.32f, 0.88f, 1f, 0.80f), 8);
                    AddAccSprite("GalInner", transform, Vector3.zero, new Vector3(1.12f, 1.12f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.42f, 0.88f, 0.78f), 9);
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f * Mathf.Deg2Rad;
                        Color sCol = i % 2 == 0 ? new Color(0.56f, 0.92f, 1f) : new Color(1f, 0.78f, 0.96f);
                        Vector3 sPos = new Vector3(Mathf.Cos(ang) * 0.66f, Mathf.Sin(ang) * 0.66f, 0f);
                        AddAccSprite($"GalStar_{i}", transform, sPos, new Vector3(0.15f, 0.15f, 1f), ProceduralAssetFactory.CircleSprite, sCol, 12);
                        AddAccSprite($"GalCore_{i}", transform, sPos, new Vector3(0.06f, 0.06f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    }
                    break;
                case 45: // Seraphim-Flügel (+ Halo-Ring & weiße Federn)
                    AddAccSprite("SeraAura", transform, Vector3.zero, new Vector3(1.74f, 1.74f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.94f, 0.68f, 0.38f), 7);
                    AddAccSprite("SeraRing", transform, Vector3.zero, new Vector3(1.32f, 1.32f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.92f, 0.54f, 0.45f), 8);
                    var swL1 = AddAccSprite("SeraWingL1", transform, new Vector3(-0.66f, 0.14f, 0f), new Vector3(0.56f, 0.92f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.96f, 0.76f, 0.95f), 8);
                    swL1.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    var swL2 = AddAccSprite("SeraWingL2", transform, new Vector3(-0.56f, -0.14f, 0f), new Vector3(0.42f, 0.68f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.86f, 0.36f, 0.92f), 9);
                    swL2.transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
                    var swR1 = AddAccSprite("SeraWingR1", transform, new Vector3(0.66f, 0.14f, 0f), new Vector3(0.56f, 0.92f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.96f, 0.76f, 0.95f), 8);
                    swR1.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                    var swR2 = AddAccSprite("SeraWingR2", transform, new Vector3(0.56f, -0.14f, 0f), new Vector3(0.42f, 0.68f, 1f), ProceduralAssetFactory.SquareSprite, new Color(1f, 0.86f, 0.36f, 0.92f), 9);
                    swR2.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
                    break;
                case 46: // Kaiser-Krone (+ Spitzen-Perlen & Samtband)
                    AddAccSprite("EmpGlow", transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.16f, 0.92f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(1f, 0.84f, 0.22f, 0.44f), 11);
                    AddAccSprite("EmpCrown", transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.76f, 0.76f, 1f), ProceduralAssetFactory.UiCrownSprite, new Color(1f, 0.84f, 0.22f), 12);
                    AddAccSprite("EmpBand", transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.58f, 0.06f, 1f), ProceduralAssetFactory.SquareSprite, new Color(0.74f, 0.14f, 0.22f), 12);
                    AddAccSprite("EmpGemC", transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.14f, 0.14f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.28f, 0.94f, 1f), 13);
                    AddAccSprite("EmpGemL", transform, new Vector3(-0.20f, 0.46f, 0f), new Vector3(0.10f, 0.10f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.98f, 0.22f, 0.34f), 13);
                    AddAccSprite("EmpGemR", transform, new Vector3(0.20f, 0.46f, 0f), new Vector3(0.10f, 0.10f, 1f), ProceduralAssetFactory.CircleSprite, new Color(0.98f, 0.22f, 0.34f), 13);
                    AddAccSprite("EmpTopPearl", transform, new Vector3(0f, 0.76f, 0f), new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 14);
                    break;
                case 47: // Apex-Singularität (+ 3. Prisma-Ring & Kronen-Kern)
                    AddAccSprite("ApexGlow", transform, Vector3.zero, new Vector3(1.94f, 1.94f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.78f, 0.52f, 1f, 0.48f), 7);
                    AddAccSprite("ApexRing1", transform, Vector3.zero, new Vector3(1.40f, 1.40f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.32f, 0.96f, 1f, 0.92f), 8);
                    AddAccSprite("ApexRing2", transform, Vector3.zero, new Vector3(1.16f, 1.16f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.84f, 0.26f, 0.92f), 9);
                    AddAccSprite("ApexRing3", transform, Vector3.zero, new Vector3(0.96f, 0.96f, 1f), ProceduralAssetFactory.CircleOutlineSprite, new Color(1f, 0.36f, 0.86f, 0.72f), 9);
                    AddAccSprite("ApexCrown", transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.68f, 0.68f, 1f), ProceduralAssetFactory.UiCrownSprite, Color.white, 13);
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f * Mathf.Deg2Rad;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * 0.70f, Mathf.Sin(ang) * 0.70f, 0f);
                        Color qCol = (i % 3 == 0) ? new Color(0.32f, 0.96f, 1f) : (i % 3 == 1 ? new Color(1f, 0.36f, 0.86f) : new Color(1f, 0.88f, 0.28f));
                        AddAccSprite($"ApexNode_{i}", transform, pos, new Vector3(0.18f, 0.18f, 1f), ProceduralAssetFactory.CircleSprite, qCol, 12);
                        AddAccSprite($"ApexCore_{i}", transform, pos, new Vector3(0.08f, 0.08f, 1f), ProceduralAssetFactory.CircleSprite, Color.white, 13);
                    }
                    break;
            }
        }

        private SpriteRenderer AddAccSprite(string n, Transform parent, Vector3 localPos, Vector3 scale, Sprite sprite, Color col, int order)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = col;
            sr.sortingOrder = order;
            _accessorySrs.Add(sr);
            return sr;
        }

        private GameObject CreateBarObj(string name, Transform parent, Vector3 localPos, Vector2 size, Color c, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = c;
            sr.sortingOrder = order;
            return go;
        }

        private SpriteRenderer CreateHandObj(string name, Color bodyColor, Vector3 localPos)
        {
            GameObject h = new GameObject(name);
            h.transform.SetParent(_weaponPivot);
            h.transform.localPosition = localPos;
            h.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            var sr = h.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleSprite;
            sr.color = Color.Lerp(bodyColor, Color.black, 0.15f);
            sr.sortingOrder = 11;
            return sr;
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Rotate weapon pivot toward aim direction (skip invisible off-screen bots to avoid transform hierarchy dirtying)
            if ((_isVisibleToLocalPlayer || IsHumanPlayer) && _weaponPivot != null && AimDirection.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
                _weaponPivot.rotation = Quaternion.Euler(0, 0, angle);
                if (_weaponSr != null) _weaponSr.flipY = AimDirection.x < -0.05f;
            }

            // Drive remote reload / heal / sprint progress & particles when observed over network
            if (!IsHumanPlayer)
            {
                if (_netReloading && !IsDowned)
                {
                    var wDef = !string.IsNullOrEmpty(_lastRemoteWeaponId) ? WeaponDatabase.Instance.GetWeapon(_lastRemoteWeaponId) : null;
                    float dur = wDef != null ? Mathf.Max(0.4f, wDef.reloadTime) : 1.8f;
                    _netReloadTimer += Time.deltaTime;
                    ReloadProgress = Mathf.Clamp01(_netReloadTimer / dur);
                    if ((_isVisibleToLocalPlayer) && !IsDropping)
                    {
                        if (!_netDroppedMag && ReloadProgress >= 0.16f)
                        {
                            _netDroppedMag = true;
                            SpawnReloadMagDropParticle();
                        }
                        else if (!_netMagSpark && ReloadProgress >= 0.70f)
                        {
                            _netMagSpark = true;
                            Vector2 rPos = (Vector2)transform.position + AimDirection.normalized * 0.45f;
                            Projectile.SpawnImpactSparks(rPos, AimDirection.normalized, new Color(0.86f, 0.82f, 0.65f), 3);
                        }
                    }
                }

                if (_netHealing && !IsDowned)
                {
                    var hDef = !string.IsNullOrEmpty(_netHealId) ? WeaponDatabase.Instance.GetHeal(_netHealId) : null;
                    float dur = hDef != null ? Mathf.Max(0.4f, hDef.castTime) : 2.2f;
                    _netHealTimer += Time.deltaTime;
                    HealProgress = Mathf.Clamp01(_netHealTimer / dur);
                    _netHealParticleTimer -= Time.deltaTime;
                    if (_netHealParticleTimer <= 0f)
                    {
                        _netHealParticleTimer = 0.13f;
                        if (_isVisibleToLocalPlayer && !IsDropping)
                            SpawnHealParticle(burst: false);
                    }
                }

                if (!IsDowned && !IsDropping && _isVisibleToLocalPlayer)
                {
                    Vector2 delta = (Vector2)transform.position - _lastNetPos;
                    if (_netSprinting && delta.sqrMagnitude > 0.0004f)
                    {
                        _netSprintDustTimer -= Time.deltaTime;
                        if (_netSprintDustTimer <= 0f)
                        {
                            _netSprintDustTimer = 0.22f;
                            Vector2 moveDir = delta.normalized;
                            Projectile.SpawnImpactSparks((Vector2)transform.position - moveDir * 0.28f, -moveDir, new Color(0.76f, 0.72f, 0.62f), 2);
                            SoundLibrary.PlaySpatial("footstep", transform.position, 18f, 0.24f, 0.10f);
                        }
                    }
                    if (_runTrailIndex > 0 && delta.sqrMagnitude > 0.0003f)
                    {
                        _runTrailTimer -= Time.deltaTime;
                        if (_runTrailTimer <= 0f)
                        {
                            _runTrailTimer = _netSprinting ? 0.065f : 0.115f;
                            SpawnRunTrailParticle(_runTrailIndex, transform.position, delta.normalized);
                        }
                    }
                    if (_netDashing && _dashTrailIndex > 0)
                    {
                        _dashTrailVfxTimer -= Time.deltaTime;
                        if (_dashTrailVfxTimer <= 0f)
                        {
                            _dashTrailVfxTimer = 0.032f;
                            Vector2 dDir = delta.sqrMagnitude > 0.0001f ? delta.normalized : AimDirection.normalized;
                            SpawnDashTrailStepVfx(_dashTrailIndex, transform.position, dDir);
                        }
                    }
                }
                _lastNetPos = transform.position;
            }

            // Weapon/hand procedural animations for Recoil, Reload, and Heal
            if (_isVisibleToLocalPlayer || IsHumanPlayer)
            {
                if (IsReloading && !IsDowned)
                {
                    UpdateReloadAnimation();
                }
                else if (IsHealing && !IsDowned)
                {
                    UpdateHealAnimation();
                }
                else if (_weaponSr != null && _weaponRecoilOffset > 0.001f)
                {
                    _weaponRecoilOffset = Mathf.Lerp(_weaponRecoilOffset, 0f, Time.deltaTime * 18f);
                    _weaponSr.transform.localPosition = _weaponBaseLocalPos - new Vector3(_weaponRecoilOffset, 0f, 0f);
                }
                else if (_weaponSr != null && _weaponRecoilOffset < -0.001f)
                {
                    _weaponRecoilOffset = Mathf.Lerp(_weaponRecoilOffset, 0f, Time.deltaTime * 14f);
                    _weaponSr.transform.localPosition = _weaponBaseLocalPos - new Vector3(_weaponRecoilOffset, 0f, 0f);
                }
            }

            // Decay temporary Overshield
            if (Overshield > 0f)
            {
                OvershieldTimeLeft -= Time.deltaTime;
                if (OvershieldTimeLeft <= 0f)
                {
                    Overshield = 0f;
                    OvershieldTimeLeft = 0f;
                }
            }
            if (_overshieldAuraSr != null)
            {
                bool showAura = Overshield > 0f && (_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping;
                _overshieldAuraSr.enabled = showAura;
                if (showAura)
                {
                    float pulse = 1.16f + Mathf.Sin(Time.time * 6.5f) * 0.05f;
                    _overshieldAuraSr.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            // Decay knockback
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 8f);

            // Frost slow decay & subtle icy outline tint
            if (_frostTimer > 0f)
            {
                _frostTimer -= Time.deltaTime;
                if (_frostTimer <= 0f)
                {
                    _frostSlowRatio = 0f;
                    if (_outlineSr != null) _outlineSr.color = _baseOutlineColor;
                }
                else if (_outlineSr != null)
                {
                    _outlineSr.color = new Color(0.32f, 0.85f, 1.0f);
                }
            }

            // Burn DoT tick & visible character flame VFX
            if (_burnTimer > 0f)
            {
                _burnTimer -= Time.deltaTime;
                _burnTickAccum += Time.deltaTime;
                if (_burnTickAccum >= 0.45f)
                {
                    _burnTickAccum -= 0.45f;
                    if (!IsClientSession)
                    {
                        TakeDamage(_burnDps * 0.45f, _burnAttacker, Vector2.zero, isStormDamage: false, isDotTick: true, isFireDamage: true);
                        if (!IsAlive) return;
                    }
                }
            }

            if (IsBurning && (_isVisibleToLocalPlayer || IsHumanPlayer))
            {
                UpdateBurnVisuals();
            }
            else if (_burnVfxRoot != null && _burnVfxRoot.activeSelf)
            {
                _burnVfxRoot.SetActive(false);
            }

            if (_chronoHasteTimer > 0f) _chronoHasteTimer = Mathf.Max(0f, _chronoHasteTimer - Time.deltaTime);
            if (_dashCooldownTimer > 0f) _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - Time.deltaTime);
            if (_dashTimer > 0f)
            {
                _dashTimer = Mathf.Max(0f, _dashTimer - Time.deltaTime);
                if ((_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping)
                {
                    _dashTrailVfxTimer -= Time.deltaTime;
                    if (_dashTrailVfxTimer <= 0f)
                    {
                        _dashTrailVfxTimer = 0.032f;
                        SpawnDashTrailStepVfx(_dashTrailIndex, transform.position, _dashDir);
                    }
                }
            }
            if (_overdriveTimer > 0f)
            {
                _overdriveTimer = Mathf.Max(0f, _overdriveTimer - Time.deltaTime);
                if (_frostTimer <= 0f && _outlineSr != null)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 10f);
                    _outlineSr.color = Color.Lerp(new Color(0.84f, 0.36f, 1.0f), new Color(1.0f, 0.84f, 0.30f), pulse);
                }
                else if (_overdriveTimer <= 0f && _frostTimer <= 0f && _outlineSr != null)
                {
                    _outlineSr.color = _baseOutlineColor;
                }
            }

            int regenRank = GetAugmentRank(AugmentId.CombatRegen);
            if (regenRank > 0 && !IsDowned && !IsClientSession && Time.time - _lastHurtHudTime > 6f && Health < MaxHealth)
            {
                float prevRegenH = Health;
                Health = Mathf.Min(MaxHealth, Health + 1.5f * regenRank * Time.deltaTime);
                OnEffectiveHealedForAssists(Health - prevRegenH);
            }

            // Bleedout while downed
            if (IsDowned)
            {
                if (!IsClientSession) DownedHealth -= 4.5f * Time.deltaTime;
                if (_bodySr != null)
                {
                    float pulse = 0.55f + Mathf.Sin(Time.time * 6f) * 0.20f;
                    _bodySr.color = Color.Lerp(_bodyRenderBaseColor, new Color(0.95f, 0.20f, 0.15f), pulse);
                }
                if (!IsClientSession && DownedHealth <= 0f)
                {
                    CharacterEntity bleedKiller = _downedByAttacker ?? GetRecentZoneKiller(ZoneKillWindowSeconds);
                    Die(bleedKiller, false);
                    return;
                }
            }

            // Storm zone tick damage (bypasses shield, Fortnite-style) — authoritative on Host/Offline
            var zone = GameManager.Instance?.StormZone;
            if (!IsClientSession && zone != null && !zone.IsInsideSafeZone(transform.position))
            {
                _stormTickAccum += Time.deltaTime;
                if (_stormTickAccum >= 1.0f)
                {
                    _stormTickAccum -= 1.0f;
                    TakeDamage(zone.CurrentDamagePerSecond, null, Vector2.zero, isStormDamage: true);
                }
            }
            else
            {
                _stormTickAccum = 0f;
            }

            if (_worldHpRoot != null)
            {
                bool isTeammate = GameManager.Instance != null && GameManager.Instance.LocalPlayer != null && IsSameTeam(GameManager.Instance.LocalPlayer);
                bool showTag = isTeammate || (_isVisibleToLocalPlayer && !IsDropping);
                if (_teammateTag != null)
                {
                    if (_teammateTag.gameObject.activeSelf != showTag)
                        _teammateTag.gameObject.SetActive(showTag);

                    if (showTag)
                    {
                        if (isTeammate)
                        {
                            string pLabel = Bot != null ? BotController.GetPersonalityLabel(Bot.Personality) : "";
                            string targetText = string.IsNullOrEmpty(pLabel) ? PlayerName : $"{PlayerName} [{pLabel}]";
                            if (_teammateTag.text != targetText) _teammateTag.text = targetText;
                            _teammateTag.color = new Color(0.35f, 0.90f, 1f, 0.95f);
                        }
                        else
                        {
                            if (_teammateTag.text != PlayerName) _teammateTag.text = PlayerName;
                            _teammateTag.color = new Color(1f, 0.74f, 0.70f, 0.92f);
                        }
                    }
                }

                bool showBar = isTeammate;
                _worldHpRoot.SetActive(showBar);
                if (showBar)
                {
                    if (IsDowned)
                    {
                        if (_hpFillSr != null) _hpFillSr.color = new Color(1f, 0.32f, 0.18f);
                        _hpFill.localScale = new Vector3(1.04f * Mathf.Clamp01(DownedHealth / 100f), 0.08f, 1f);
                        _shieldFill.localScale = new Vector3(0f, 0.06f, 1f);
                    }
                    else
                    {
                        if (_hpFillSr != null) _hpFillSr.color = new Color(0.25f, 0.85f, 0.35f);
                        _hpFill.localScale = new Vector3(1.04f * (Health / MaxHealth), 0.08f, 1f);
                        _shieldFill.localScale = new Vector3(1.04f * (Shield / MaxShield), 0.06f, 1f);
                    }
                }
            }
        }

        public void Move(Vector2 moveInput, bool sprinting)
        {
            if (!IsAlive || IsDropping) return;
            _isMoving = moveInput.sqrMagnitude > 0.04f && !IsDowned;
            _isSprinting = _isMoving && sprinting && !IsHealing;
            float speed = _baseMoveSpeed * (IsDowned ? 0.35f : (sprinting && !IsHealing ? 1.18f : 1.0f));

            if (_isMoving && !IsDowned && moveInput.sqrMagnitude > 0.15f)
            {
                _sprintStepTimer -= Time.deltaTime;
                if (_sprintStepTimer <= 0f)
                {
                    _sprintStepTimer = _isSprinting ? 0.22f : 0.46f;
                    if (_isSprinting && (_isVisibleToLocalPlayer || IsHumanPlayer))
                        Projectile.SpawnImpactSparks((Vector2)transform.position - moveInput.normalized * 0.28f, -moveInput.normalized, new Color(0.76f, 0.72f, 0.62f), 2);
                    if (IsHumanPlayer)
                        SoundLibrary.Play2D("footstep", _isSprinting ? 0.20f : 0.11f, 0.08f);
                    else if (GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                        SoundLibrary.PlaySpatial("footstep", transform.position, _isSprinting ? 19f : 12f, _isSprinting ? 0.26f : 0.16f, 0.10f);
                }

                if (_runTrailIndex > 0 && (_isVisibleToLocalPlayer || IsHumanPlayer))
                {
                    _runTrailTimer -= Time.deltaTime;
                    if (_runTrailTimer <= 0f)
                    {
                        _runTrailTimer = _isSprinting ? 0.065f : 0.115f;
                        SpawnRunTrailParticle(_runTrailIndex, transform.position, moveInput.normalized);
                    }
                }
            }

            if (IsHealing)
            {
                var heal = WeaponDatabase.Instance.GetHeal(Inventory.ActiveSlot.itemId);
                if (heal != null) speed *= heal.moveSpeedMultiplier;
            }
            else if (Inventory.ActiveSlot.itemType == SlotItemType.Weapon)
            {
                var w = WeaponDatabase.Instance.GetWeapon(Inventory.ActiveSlot.itemId);
                if (w != null) speed *= w.moveSpeedMultiplier;
            }

            if (_frostTimer > 0f && _frostSlowRatio > 0f)
                speed *= Mathf.Clamp(1f - _frostSlowRatio, 0.35f, 1f);

            speed *= 1f + 0.04f * GetAugmentRank(AugmentId.LightFoot);
            if (_isSprinting)
                speed *= 1f + 0.08f * GetAugmentRank(AugmentId.ShadowRunner);
            if (_overdriveTimer > 0f)
                speed *= 1.20f;
            if (_chronoHasteTimer > 0f)
                speed *= 1.16f;

            // Biome gameplay effects (disabled inside buildings / on building floors)
            float accel = 24f;
            var mapGen = GameManager.Instance != null ? GameManager.Instance.MapGenerator : null;
            if (mapGen != null && !GameManager.Instance.IsShootingRange && !mapGen.IsOnBuildingFloor(transform.position))
            {
                BiomeType biome = mapGen.GetBiomeAt(transform.position);
                switch (biome)
                {
                    case BiomeType.CrystalGrotto:
                        speed *= 1.04f;
                        accel = 9.5f; // Subtle crystal drift
                        break;
                    case BiomeType.MushroomHollow:
                        speed *= 0.88f; // Damp spore bog
                        break;
                    case BiomeType.SandstoneRuin:
                        if (_isSprinting) speed *= 1.05f;
                        break;
                    case BiomeType.AshBasalt:
                        speed *= 0.96f;
                        break;
                    case BiomeType.FrostTundra:
                        speed *= 1.03f;
                        accel = 11.5f; // Icy permafrost glide
                        break;
                    case BiomeType.ToxicMire:
                        speed *= 0.90f; // Sticky mire
                        break;
                    case BiomeType.ObsidianRift:
                        speed *= 1.05f;
                        accel = 28f;
                        break;
                    case BiomeType.AmberSteppe:
                        if (_isSprinting) speed *= 1.04f;
                        break;
                    case BiomeType.BioluminescentReef:
                        speed *= 1.03f;
                        break;
                }
            }

            Vector2 targetVel;
            if (_dashTimer > 0f)
            {
                targetVel = _dashDir * 16.5f;
                _currentMoveVel = targetVel;
            }
            else
            {
                targetVel = moveInput * speed;
                _currentMoveVel = Vector2.MoveTowards(_currentMoveVel, targetVel, accel * Time.deltaTime);
            }

            Vector2 vel = _currentMoveVel + _knockbackVel;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = vel;
#else
            _rb.velocity = vel;
#endif
        }

        public void ApplyBurn(float dps, float duration, CharacterEntity attacker)
        {
            if (!IsAlive) return;
            _burnDps = Mathf.Max(_burnDps, dps);
            _burnTimer = Mathf.Max(_burnTimer, duration);
            if (attacker != null) _burnAttacker = attacker;
        }

        private void EnsureBurnVfx()
        {
            if (_burnVfxRoot != null) return;
            _burnVfxRoot = new GameObject("BurnVfxRoot");
            _burnVfxRoot.transform.SetParent(transform, false);

            GameObject auraGo = new GameObject("BurnAura");
            auraGo.transform.SetParent(_burnVfxRoot.transform, false);
            auraGo.transform.localScale = new Vector3(1.75f, 1.75f, 1f);
            var auraSr = auraGo.AddComponent<SpriteRenderer>();
            auraSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            auraSr.color = new Color(1.0f, 0.34f, 0.04f, 0.56f);
            auraSr.sortingOrder = 16;
            _burnFlameSrs[0] = auraSr;

            Vector3[] offsets =
            {
                new Vector3(-0.24f, 0.10f, 0f),
                new Vector3(0.24f, 0.06f, 0f),
                new Vector3(0.0f, 0.24f, 0f),
                new Vector3(0.02f, -0.06f, 0f)
            };
            Color[] colors =
            {
                new Color(1.0f, 0.36f, 0.04f, 0.88f),
                new Color(1.0f, 0.48f, 0.06f, 0.86f),
                new Color(1.0f, 0.82f, 0.18f, 0.94f),
                new Color(1.0f, 0.62f, 0.10f, 0.82f)
            };
            for (int i = 0; i < 4; i++)
            {
                GameObject fg = new GameObject($"CharFlame_{i}");
                fg.transform.SetParent(_burnVfxRoot.transform, false);
                fg.transform.localPosition = offsets[i];
                var fsr = fg.AddComponent<SpriteRenderer>();
                fsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                fsr.color = colors[i];
                fsr.sortingOrder = i == 2 ? 19 : 18;
                _burnFlameSrs[i + 1] = fsr;
            }
        }

        private void UpdateBurnVisuals()
        {
            EnsureBurnVfx();
            if (!_burnVfxRoot.activeSelf)
                _burnVfxRoot.SetActive(true);

            float t = Time.time;
            if (_burnFlameSrs[0] != null)
            {
                float p0 = 1f + 0.14f * Mathf.Sin(t * 17f);
                _burnFlameSrs[0].transform.localScale = new Vector3(1.75f * p0, 1.75f * p0, 1f);
                _burnFlameSrs[0].color = new Color(1.0f, 0.34f + 0.10f * Mathf.Sin(t * 21f), 0.04f, 0.52f + 0.16f * Mathf.Sin(t * 15f));
            }
            for (int i = 1; i < _burnFlameSrs.Length; i++)
            {
                var fsr = _burnFlameSrs[i];
                if (fsr == null) continue;
                float phase = i * 1.67f;
                float w1 = Mathf.Sin(t * (13f + i * 2.1f) + phase);
                float w2 = Mathf.Cos(t * (19f + i * 1.7f) + phase);
                float baseW = i == 3 ? 0.42f : 0.52f;
                float baseH = i == 3 ? 0.92f : 1.05f;
                fsr.transform.localScale = new Vector3(baseW * (0.86f + 0.22f * w2), baseH * (0.84f + 0.30f * (0.5f + 0.5f * w1)), 1f);
                fsr.transform.localRotation = Quaternion.Euler(0f, 0f, w2 * 14f);
                if (i == 3)
                    fsr.color = Color.Lerp(new Color(1.0f, 0.78f, 0.14f, 0.92f), new Color(1.0f, 0.96f, 0.48f, 0.98f), 0.5f + 0.5f * w1);
                else
                    fsr.color = Color.Lerp(new Color(1.0f, 0.28f, 0.02f, 0.84f), new Color(1.0f, 0.56f, 0.08f, 0.92f), 0.5f + 0.5f * w1);
            }

            _burnVfxAccum += Time.deltaTime;
            if (_burnVfxAccum >= 0.09f)
            {
                _burnVfxAccum = 0f;
                Vector2 ePos = (Vector2)transform.position + Random.insideUnitCircle * 0.34f;
                var em = QuickParticle.Rent(ePos, Quaternion.identity, new Vector3(0.20f, 0.20f, 1f),
                    ProceduralAssetFactory.SoftGlowSprite,
                    Random.value < 0.5f ? new Color(1f, 0.86f, 0.22f, 0.95f) : new Color(1f, 0.42f, 0.06f, 0.92f), 20);
                em.velocity = new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(2.0f, 4.0f));
                em.lifetime = Random.Range(0.22f, 0.42f);
                em.drag = 3.2f;
            }

            _burnSmokeAccum += Time.deltaTime;
            if (_burnSmokeAccum >= 0.20f)
            {
                _burnSmokeAccum = 0f;
                Vector2 sPos = (Vector2)transform.position + new Vector2(Random.Range(-0.22f, 0.22f), 0.28f);
                var sm = QuickParticle.Rent(sPos, Quaternion.identity, new Vector3(0.46f, 0.46f, 1f),
                    ProceduralAssetFactory.SoftGlowSprite, new Color(0.14f, 0.11f, 0.10f, 0.38f), 17);
                sm.velocity = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(1.4f, 2.3f));
                sm.lifetime = Random.Range(0.32f, 0.52f);
                sm.scaleRate = 0.6f;
                sm.drag = 2.5f;
            }
        }

        public void ApplyFrostSlow(float slowRatio, float duration)
        {
            if (!IsAlive) return;
            _frostSlowRatio = Mathf.Max(_frostSlowRatio, slowRatio);
            _frostTimer = Mathf.Max(_frostTimer, duration);
        }

        public void HealFromLifesteal(float amount, bool overflowToShield = false)
        {
            if (!IsAlive || amount <= 0f) return;
            float prevH = Health;
            float prevS = Shield;
            Health = Mathf.Min(MaxHealth, Health + amount);
            float used = Health - prevH;
            if (overflowToShield && used < amount)
                Shield = Mathf.Min(MaxShield, Shield + (amount - used));
            OnEffectiveHealedForAssists((Health - prevH) + (Shield - prevS));
        }

        public void RefreshEquippedVisual()
        {
            if (_weaponSr == null) return;
            _weaponRecoilOffset = 0f;
            var slot = Inventory.ActiveSlot;
            if (slot.IsEmpty)
            {
                _weaponSr.enabled = false;
                _weaponSr.transform.localRotation = Quaternion.identity;
                _handLeftBaseLocalPos = new Vector3(0.38f, 0.30f, 0f);
                _handRightBaseLocalPos = new Vector3(0.38f, -0.30f, 0f);
                if (_handLeftSr != null) _handLeftSr.transform.localPosition = _handLeftBaseLocalPos;
                if (_handRightSr != null) _handRightSr.transform.localPosition = _handRightBaseLocalPos;
                CancelActiveAction();
                return;
            }

            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    if (_lastEquippedSlotIdx != Inventory.activeSlotIndex || _lastEquippedItemId != slot.itemId)
                    {
                        float drawMult = Mathf.Pow(0.75f, GetAugmentRank(AugmentId.QuickDraw));
                        _equipReadyTime = Time.time + GetWeaponSwitchDelay(def.category) * drawMult;
                    }
                    _lastEquippedSlotIdx = Inventory.activeSlotIndex;
                    _lastEquippedItemId = slot.itemId;

                    ApplyWeaponSpriteVisual(def);
                }
            }
            else if (slot.itemType == SlotItemType.Heal)
            {
                _lastEquippedSlotIdx = Inventory.activeSlotIndex;
                _lastEquippedItemId = slot.itemId;
                _equipReadyTime = Time.time + 0.16f;
                var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
                _weaponSr.enabled = _isVisibleToLocalPlayer && !IsDowned;
                _weaponSr.sprite = heal != null ? ProceduralAssetFactory.GetHealSprite(heal.healType) : ProceduralAssetFactory.HealCrossSprite;
                _weaponSr.color = Color.white;
                _weaponBaseLocalScale = new Vector3(0.50f, 0.50f, 1f);
                _weaponSr.transform.localScale = _weaponBaseLocalScale;
                _weaponBaseLocalPos = new Vector3(0.50f, -0.05f, 0f);
                _weaponSr.transform.localPosition = _weaponBaseLocalPos;
                _weaponSr.transform.localRotation = Quaternion.identity;
                _handRightBaseLocalPos = new Vector3(0.44f, -0.18f, 0f);
                _handLeftBaseLocalPos = new Vector3(0.44f, 0.14f, 0f);
                if (_handRightSr != null) _handRightSr.transform.localPosition = _handRightBaseLocalPos;
                if (_handLeftSr != null) _handLeftSr.transform.localPosition = _handLeftBaseLocalPos;
            }

            CancelActiveAction();
        }

        private string _lastRemoteWeaponId;
        public string LastRemoteWeaponId => _lastRemoteWeaponId;
        private bool _netReloading;
        private float _netReloadTimer;
        private bool _netDroppedMag;
        private bool _netMagSpark;
        private bool _netHealing;
        private float _netHealTimer;
        private float _netHealParticleTimer;
        private string _netHealId;
        private bool _netSprinting;
        private bool _netDashing;
        private float _netSprintDustTimer;
        private Vector2 _lastNetPos;

        private void ApplyWeaponSpriteVisual(WeaponDefinition def)
        {
            if (_weaponSr == null || def == null) return;
            _weaponSr.enabled = _isVisibleToLocalPlayer && !IsDowned;
            _weaponSr.sprite = ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def);
            _weaponSr.color = Color.white;
            if (def.category == WeaponCategory.HandShield)
            {
                float shieldScale = def.id == "shield_steelplate" ? 1.54f : 1.38f;
                _weaponBaseLocalScale = new Vector3(shieldScale, shieldScale, 1f);
                _weaponSr.transform.localScale = _weaponBaseLocalScale;
                _weaponBaseLocalPos = new Vector3(0.56f, 0f, 0f);
                _weaponSr.transform.localPosition = _weaponBaseLocalPos;
                _weaponSr.transform.localRotation = Quaternion.identity;

                _handRightBaseLocalPos = new Vector3(0.36f, -0.17f, 0f);
                _handLeftBaseLocalPos = new Vector3(0.36f, 0.17f, 0f);
                if (_handRightSr != null) _handRightSr.transform.localPosition = _handRightBaseLocalPos;
                if (_handLeftSr != null) _handLeftSr.transform.localPosition = _handLeftBaseLocalPos;
                return;
            }

            float scale = Mathf.Clamp(0.65f + def.barrelLength * 0.42f, 0.70f, 1.25f);
            _weaponBaseLocalScale = new Vector3(scale, scale, 1f);
            _weaponSr.transform.localScale = _weaponBaseLocalScale;
            _weaponBaseLocalPos = new Vector3(0.46f + def.barrelLength * 0.35f, -0.04f, 0f);
            _weaponSr.transform.localPosition = _weaponBaseLocalPos;
            _weaponSr.transform.localRotation = Quaternion.identity;

            bool twoHanded = def.barrelLength >= 0.60f;
            bool isAkimbo = def.id == "pistol_akimbo";
            _handRightBaseLocalPos = isAkimbo ? new Vector3(0.42f, -0.17f, 0f) : new Vector3(0.42f, -0.15f, 0f);
            _handLeftBaseLocalPos = isAkimbo
                ? new Vector3(0.42f, 0.17f, 0f)
                : (twoHanded ? new Vector3(0.66f, 0.06f, 0f) : new Vector3(0.34f, 0.28f, 0f));
            if (_handRightSr != null) _handRightSr.transform.localPosition = _handRightBaseLocalPos;
            if (_handLeftSr != null) _handLeftSr.transform.localPosition = _handLeftBaseLocalPos;
        }

        private void ApplyHealSpriteVisual(HealItemDefinition heal)
        {
            if (_weaponSr == null) return;
            _weaponSr.enabled = _isVisibleToLocalPlayer && !IsDowned;
            _weaponSr.sprite = heal != null ? ProceduralAssetFactory.GetHealSprite(heal.healType) : ProceduralAssetFactory.HealCrossSprite;
            _weaponSr.color = Color.white;
            _weaponBaseLocalScale = new Vector3(0.50f, 0.50f, 1f);
            _weaponSr.transform.localScale = _weaponBaseLocalScale;
            _weaponBaseLocalPos = new Vector3(0.50f, -0.05f, 0f);
            _weaponSr.transform.localPosition = _weaponBaseLocalPos;
            _weaponSr.transform.localRotation = Quaternion.identity;
            _handRightBaseLocalPos = new Vector3(0.44f, -0.18f, 0f);
            _handLeftBaseLocalPos = new Vector3(0.44f, 0.14f, 0f);
            if (_handRightSr != null) _handRightSr.transform.localPosition = _handRightBaseLocalPos;
            if (_handLeftSr != null) _handLeftSr.transform.localPosition = _handLeftBaseLocalPos;
        }

        public void SetNetworkActionState(bool reloading, bool healing, string healId, bool sprinting, bool dashing)
        {
            if (IsHumanPlayer) return;

            if (reloading && !_netReloading)
            {
                _netReloading = true;
                IsReloading = true;
                ReloadProgress = 0f;
                _netReloadTimer = 0f;
                _netDroppedMag = false;
                _netMagSpark = false;
                if (_isVisibleToLocalPlayer && !IsDropping)
                    SoundLibrary.PlaySpatial("reload_start", transform.position, 13f, 0.30f, 0.05f);
            }
            else if (!reloading && _netReloading)
            {
                bool finished = ReloadProgress >= 0.85f;
                _netReloading = false;
                IsReloading = false;
                ReloadProgress = 0f;
                ResetActionVisuals();
                if (finished && _isVisibleToLocalPlayer && !IsDropping)
                {
                    var wDef = !string.IsNullOrEmpty(_lastRemoteWeaponId) ? WeaponDatabase.Instance.GetWeapon(_lastRemoteWeaponId) : null;
                    float barrelLen = wDef != null ? wDef.barrelLength : 0.6f;
                    Vector2 readyPos = (Vector2)transform.position + AimDirection.normalized * (0.55f + barrelLen * 0.35f);
                    Projectile.SpawnImpactSparks(readyPos, AimDirection.normalized, new Color(1f, 0.90f, 0.48f), 6);
                    SoundLibrary.PlaySpatial("reload_finish", transform.position, 13f, 0.34f, 0.04f);
                }
            }

            if (healing && (!_netHealing || healId != _netHealId))
            {
                bool wasHealing = _netHealing;
                _netHealing = true;
                IsHealing = true;
                _netHealId = healId;
                ActiveHealId = healId;
                if (!wasHealing)
                {
                    HealProgress = 0f;
                    _netHealTimer = 0f;
                    _netHealParticleTimer = 0f;
                }
                var heal = WeaponDatabase.Instance.GetHeal(healId);
                ActiveHealName = heal != null ? heal.displayName : "Heilung";
                ActiveHealColor = heal != null ? heal.iconColor : new Color(0.35f, 0.92f, 0.55f);
                ApplyHealSpriteVisual(heal);
            }
            else if (!healing && _netHealing)
            {
                bool finished = HealProgress >= 0.85f;
                _netHealing = false;
                IsHealing = false;
                HealProgress = 0f;
                _netHealId = null;
                ActiveHealId = null;
                ResetActionVisuals();
                var wDef = !string.IsNullOrEmpty(_lastRemoteWeaponId) ? WeaponDatabase.Instance.GetWeapon(_lastRemoteWeaponId) : null;
                if (wDef != null) ApplyWeaponSpriteVisual(wDef);
                else if (_weaponSr != null) _weaponSr.enabled = false;
                if (finished && _isVisibleToLocalPlayer && !IsDropping)
                {
                    SpawnHealParticle(burst: true);
                    SoundLibrary.PlaySpatial("heal_finish", transform.position, 14f, 0.38f, 0.04f);
                }
            }

            if (dashing && !_netDashing && _isVisibleToLocalPlayer && !IsDropping)
            {
                Vector2 dir = AimDirection.sqrMagnitude > 0.01f ? AimDirection.normalized : Vector2.right;
                _dashTrailVfxTimer = 0f;
                SpawnDashBurstVfx(_dashTrailIndex, transform.position, dir);
                SoundLibrary.PlaySpatial("footstep", transform.position, 16f, 0.30f, 0.14f);
            }
            _netDashing = dashing;
            _netSprinting = sprinting;
        }

        private void UpdateReloadAnimation()
        {
            float p = ReloadProgress;
            float env = Mathf.Sin(p * Mathf.PI); // 0 -> 1 -> 0 smooth dip
            float flipSign = (_weaponSr != null && _weaponSr.flipY) ? 1f : -1f;

            if (_weaponSr != null)
            {
                float magClickKick = (p > 0.66f && p < 0.78f) ? Mathf.Sin(((p - 0.66f) / 0.12f) * Mathf.PI) * 0.055f : 0f;
                float rackKick = p > 0.80f ? Mathf.Sin(((p - 0.80f) / 0.20f) * Mathf.PI) * -0.09f : 0f;
                float tiltDeg = flipSign * (24f * env + (p > 0.78f ? -8f * Mathf.Sin(((p - 0.78f) / 0.22f) * Mathf.PI) : 0f));
                _weaponSr.transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);
                _weaponSr.transform.localPosition = _weaponBaseLocalPos + new Vector3(-0.07f * env + rackKick, -0.06f * env + magClickKick, 0f);
                _weaponSr.transform.localScale = _weaponBaseLocalScale;
            }

            if (_handRightSr != null)
            {
                _handRightSr.transform.localPosition = _handRightBaseLocalPos + new Vector3(-0.04f * env, -0.05f * env, 0f);
            }

            if (_handLeftSr != null)
            {
                Vector3 magPocket = new Vector3(0.20f, 0.24f, 0f);
                Vector3 magWell = _weaponBaseLocalPos + new Vector3(-0.06f, 0.02f, 0f);
                Vector3 handPos;
                if (p < 0.20f)
                {
                    handPos = Vector3.Lerp(_handLeftBaseLocalPos, magWell, p / 0.20f);
                }
                else if (p < 0.50f)
                {
                    handPos = Vector3.Lerp(magWell, magPocket, (p - 0.20f) / 0.30f);
                }
                else if (p < 0.76f)
                {
                    handPos = Vector3.Lerp(magPocket, magWell, (p - 0.50f) / 0.26f);
                }
                else
                {
                    float rackT = Mathf.Sin(((p - 0.76f) / 0.24f) * Mathf.PI);
                    handPos = Vector3.Lerp(magWell, _handLeftBaseLocalPos, (p - 0.76f) / 0.24f) + new Vector3(-0.08f * rackT, 0.04f * rackT, 0f);
                }
                _handLeftSr.transform.localPosition = handPos;
            }
        }

        private void UpdateHealAnimation()
        {
            float p = HealProgress;
            float osc = Mathf.Sin(Time.time * 8.5f);
            float pulse01 = 0.5f + 0.5f * osc;
            float liftEnv = Mathf.Sin(Mathf.Min(1f, p * 1.15f) * Mathf.PI * 0.85f);

            if (_weaponSr != null)
            {
                Vector3 holdCloser = Vector3.Lerp(_weaponBaseLocalPos, new Vector3(0.32f, 0.02f, 0f), 0.42f + 0.28f * pulse01);
                _weaponSr.transform.localPosition = holdCloser + new Vector3(0f, 0.04f * osc, 0f);
                _weaponSr.transform.localRotation = Quaternion.Euler(0f, 0f, osc * 16f);
                float sc = 1f + 0.16f * pulse01 + (p > 0.85f ? (p - 0.85f) * 1.2f : 0f);
                _weaponSr.transform.localScale = _weaponBaseLocalScale * sc;
            }

            if (_handRightSr != null)
            {
                _handRightSr.transform.localPosition = Vector3.Lerp(_handRightBaseLocalPos, new Vector3(0.30f, -0.11f, 0f), 0.35f + 0.45f * pulse01);
            }
            if (_handLeftSr != null)
            {
                _handLeftSr.transform.localPosition = Vector3.Lerp(_handLeftBaseLocalPos, new Vector3(0.30f, 0.11f, 0f), 0.35f + 0.45f * pulse01);
            }

            if (_bodySr != null && _hitFlashCoroutine == null && !IsDropping)
            {
                _bodySr.color = Color.Lerp(_bodyRenderBaseColor, ActiveHealColor, 0.14f + 0.18f * liftEnv * pulse01);
            }
        }

        private void ResetActionVisuals()
        {
            if (_weaponSr != null)
            {
                _weaponSr.transform.localPosition = _weaponBaseLocalPos;
                _weaponSr.transform.localRotation = Quaternion.identity;
                _weaponSr.transform.localScale = _weaponBaseLocalScale;
            }
            if (_handLeftSr != null) _handLeftSr.transform.localPosition = _handLeftBaseLocalPos;
            if (_handRightSr != null) _handRightSr.transform.localPosition = _handRightBaseLocalPos;
            if (_bodySr != null && _hitFlashCoroutine == null && !IsDropping && !IsDowned)
                _bodySr.color = _bodyRenderBaseColor;
        }

        private void SpawnReloadMagDropParticle()
        {
            Vector2 rightPerp = new Vector2(AimDirection.y, -AimDirection.x).normalized;
            Vector2 origin = (Vector2)transform.position + AimDirection.normalized * 0.42f + rightPerp * 0.14f;
            var mag = QuickParticle.Rent(
                origin,
                Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)),
                new Vector3(0.19f, 0.10f, 1f),
                ProceduralAssetFactory.SquareSprite,
                new Color(0.22f, 0.24f, 0.29f, 0.96f),
                8);
            mag.velocity = rightPerp * Random.Range(1.6f, 2.8f) + Vector2.down * Random.Range(0.8f, 1.8f);
            mag.angularVelocity = Random.Range(-420f, 420f);
            mag.drag = 5.5f;
            mag.lifetime = 0.55f;
            Projectile.SpawnImpactSparks(origin, rightPerp, new Color(0.78f, 0.78f, 0.84f), 3);
        }

        private void SpawnHealParticle(bool burst)
        {
            Color primary = ActiveHealColor;
            Color bright = Color.Lerp(primary, Color.white, 0.55f);
            if (!burst)
            {
                Vector2 offset = new Vector2(Random.Range(-0.46f, 0.46f), Random.Range(-0.28f, 0.28f));
                Vector2 pos = (Vector2)transform.position + offset;
                float glowSz = Random.Range(0.24f, 0.42f);
                var glow = QuickParticle.Rent(pos, Quaternion.identity, new Vector3(glowSz, glowSz, 1f),
                    ProceduralAssetFactory.SoftGlowSprite, new Color(primary.r, primary.g, primary.b, 0.80f), 19);
                glow.velocity = new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(1.25f, 2.25f));
                glow.drag = 2.2f;
                glow.lifetime = Random.Range(0.42f, 0.62f);

                // Crisp glowing crystal/plus diamond glint
                float glintSz = Random.Range(0.11f, 0.17f);
                var glint = QuickParticle.Rent(pos, Quaternion.Euler(0f, 0f, 45f), new Vector3(glintSz, glintSz, 1f),
                    ProceduralAssetFactory.SquareSprite, bright, 20);
                glint.velocity = glow.velocity * 1.1f;
                glint.angularVelocity = Random.Range(-180f, 180f);
                glint.drag = 2.0f;
                glint.lifetime = Random.Range(0.35f, 0.52f);
                return;
            }

            const int burstCount = 10;
            for (int i = 0; i < burstCount; i++)
            {
                float ang = (i / (float)burstCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 spawnPos = (Vector2)transform.position + dir * 0.22f;
                bool isGlow = i % 2 == 0;
                var fx = QuickParticle.Rent(
                    spawnPos,
                    isGlow ? Quaternion.identity : Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg),
                    isGlow ? new Vector3(0.44f, 0.44f, 1f) : new Vector3(0.42f, 0.26f, 1f),
                    isGlow ? ProceduralAssetFactory.SoftGlowSprite : ProceduralAssetFactory.SparkSprite,
                    isGlow ? new Color(primary.r, primary.g, primary.b, 0.85f) : bright,
                    22);
                fx.velocity = dir * Random.Range(2.4f, 4.6f) + Vector2.up * 0.6f;
                fx.drag = 6.0f;
                fx.lifetime = Random.Range(0.30f, 0.48f);
            }
        }

        private static float GetWeaponSwitchDelay(WeaponCategory category)
        {
            return category switch
            {
                WeaponCategory.Melee or WeaponCategory.Pistol or WeaponCategory.Grenade or WeaponCategory.Placeable => 0.16f,
                WeaponCategory.HandShield => 0.24f,
                WeaponCategory.AutoPistol or WeaponCategory.HeavyPistol or WeaponCategory.SMG => 0.26f,
                WeaponCategory.Shotgun or WeaponCategory.AssaultRifle or WeaponCategory.SingleShotRifle => 0.36f,
                WeaponCategory.DMR or WeaponCategory.Flamethrower or WeaponCategory.GrenadeLauncher => 0.45f,
                WeaponCategory.SniperRifle or WeaponCategory.LMG or WeaponCategory.Minigun or WeaponCategory.RocketLauncher => 0.58f,
                _ => 0.30f
            };
        }

        public void HandleTrigger(bool fireHeld, bool fireDown)
        {
            if (!IsAlive || IsDropping || IsDowned || Time.time < _equipReadyTime) return;
            var slot = Inventory.ActiveSlot;
            if (slot.IsEmpty)
            {
                _spinUpProgress = 0f;
                if (fireDown && Time.time >= _nextFireTime && !IsReloading)
                    PerformFistPunch();
                return;
            }

            // Use Heal Item on Click
            if (slot.itemType == SlotItemType.Heal)
            {
                if (fireDown && !IsHealing)
                {
                    TryStartHeal();
                }
                return;
            }

            var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
            if (def == null) return;

            if (def.fireMode == WeaponFireMode.SpinUpAuto)
            {
                if (fireHeld)
                {
                    _spinUpProgress += Time.deltaTime;
                    if (_spinUpProgress >= def.spinUpTime && Time.time >= _nextFireTime)
                    {
                        FireWeapon(def, slot);
                    }
                }
                else
                {
                    _spinUpProgress = Mathf.Max(0f, _spinUpProgress - Time.deltaTime * 2f);
                }
                return;
            }

            bool wantsFire = def.fireMode == WeaponFireMode.FullAuto ? fireHeld : fireDown;
            if (wantsFire && Time.time >= _nextFireTime && !IsReloading)
            {
                if (def.fireMode == WeaponFireMode.Burst)
                {
                    StartCoroutine(FireBurstRoutine(def, slot));
                }
                else
                {
                    FireWeapon(def, slot);
                }
            }
        }

        private IEnumerator FireBurstRoutine(WeaponDefinition def, ItemSlot slot)
        {
            float effRate = def.fireRate * (1f + 0.06f * GetAugmentRank(AugmentId.RapidFire)) * (_overdriveTimer > 0f ? 1.22f : 1f);
            _nextFireTime = Time.time + (1f / Mathf.Max(0.1f, effRate));
            for (int i = 0; i < def.burstCount; i++)
            {
                if (!IsAlive || Inventory.ActiveSlot != slot || slot.ammoInMag <= 0) break;
                ExecuteSingleShot(def, slot);
                yield return new WaitForSeconds(def.burstInterval);
            }
        }

        private void FireWeapon(WeaponDefinition def, ItemSlot slot)
        {
            if (def.UsesPercentageDurability && slot.ammoInMag <= 0)
            {
                if (IsHumanPlayer && Time.time - _lastEmptyClickTime > 0.28f)
                {
                    _lastEmptyClickTime = Time.time;
                    SoundLibrary.Play2D("empty_click", 0.5f, 0.05f);
                }
                return;
            }

            if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable && slot.ammoInMag <= 0)
            {
                if (Inventory.GetAmmoReserve(def.ammoType) > 0)
                {
                    TryStartReload();
                }
                else if (IsHumanPlayer && Time.time - _lastEmptyClickTime > 0.28f)
                {
                    _lastEmptyClickTime = Time.time;
                    SoundLibrary.Play2D("empty_click", 0.5f, 0.05f);
                }
                return;
            }

            float effRate = def.fireRate * (1f + 0.06f * GetAugmentRank(AugmentId.RapidFire)) * (_overdriveTimer > 0f ? 1.22f : 1f);
            _nextFireTime = Time.time + (1f / Mathf.Max(0.1f, effRate));
            ExecuteSingleShot(def, slot);
        }

        public void ConsumeRelicEnergyPublic(WeaponDefinition def, ItemSlot slot) => ConsumeRelicEnergy(def, slot);

        private void ConsumeRelicEnergy(WeaponDefinition def, ItemSlot slot)
        {
            if (def == null || !def.isRelic || slot == null || slot.IsEmpty) return;

            if (GameManager.Instance != null && GameManager.Instance.IsShootingRange)
            {
                slot.relicCharge = 100f;
                slot.ammoInMag = 100;
                return;
            }

            if (slot.relicCharge <= 0.01f)
                slot.relicCharge = Mathf.Clamp(slot.ammoInMag <= 0 ? 100 : slot.ammoInMag, 1, 100);

            float drain = Mathf.Max(0.25f, def.relicDrainPercent);
            slot.relicCharge = Mathf.Max(0f, slot.relicCharge - drain);

            if (slot.relicCharge <= 0.01f)
            {
                string brokenName = def.displayName;
                slot.Clear();
#if UNITY_RELAY_ENABLED
                if (RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                    NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                    GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                {
                    if (IsClientSession && IsHumanPlayer)
                        RelayMatchSync.Instance.ReportRelicDepleted(CombatantIndex, def.id);
                    else if (!IsClientSession)
                        RelayMatchSync.Instance.ReportRelicDepleted(CombatantIndex, def.id);
                }
#endif
                if (_isVisibleToLocalPlayer || IsHumanPlayer)
                {
                    EliminationRingAnim.Spawn(transform.position, new Color(0.76f, 0.34f, 1.0f), 0.35f, 2.4f, 0.32f);
                    Projectile.SpawnImpactSparks(transform.position, AimDirection.normalized, new Color(1.0f, 0.72f, 0.16f), 10);
                }
                if (IsHumanPlayer)
                {
                    SoundLibrary.Play2D("shield_break", 0.65f, 0.06f);
                    GameManager.Instance?.UI?.PushKillFeed($"{brokenName} aufgebraucht (0%)!");
                }
                Inventory.NotifyChanged();
                RefreshEquippedVisual();
            }
            else
            {
                slot.ammoInMag = Mathf.Clamp(Mathf.CeilToInt(slot.relicCharge), 1, 100);
                Inventory.NotifyChanged();
            }
        }

        private void ExecuteSingleShot(WeaponDefinition def, ItemSlot slot)
        {
            CancelActiveAction();
            LastUsedCombatWeaponDef = def;

            if (RelicWeaponSystem.IsCustomRelicHandled(def.id))
            {
                if (slot.ammoInMag <= 0) return;
                ShotsFired++;
                LastFireTime = Time.time;
                LastFireUnscaledTime = Time.unscaledTime;

                float rDmgMult = RarityUtility.GetDamageMultiplier(slot.rarity) * (1f + 0.05f * GetAugmentRank(AugmentId.HollowPoint));
                float rStructMult = 1f + 0.25f * GetAugmentRank(AugmentId.Breacher);
                float rKbMult = 1f + 0.30f * GetAugmentRank(AugmentId.HeavyImpact);
                Vector2 rAimDir = AimDirection.normalized;
                float rMuzzleDist = 0.55f + def.barrelLength * 0.5f;
                Vector2 rMuzzlePos = (Vector2)transform.position + rAimDir * rMuzzleDist;
                _weaponRecoilOffset = def.id == "relic_siegebeam" ? 0.28f : 0.14f;

                if (RelicWeaponSystem.TryExecuteRelic(this, def, slot, slot.rarity, rMuzzlePos, rAimDir, isVisualOnly: false, rDmgMult, rStructMult, rKbMult, notifyBots: false))
                    return;
            }

            if (def.fireMode == WeaponFireMode.MeleeSwing || def.fireMode == WeaponFireMode.ShieldBash ||
                def.category == WeaponCategory.Melee || def.category == WeaponCategory.HandShield)
            {
                PerformMeleeSwing(def, slot);
                return;
            }

            if (def.fireMode == WeaponFireMode.PlaceObject)
            {
                PlaceShieldObject(def, slot);
                return;
            }

            if (def.ammoType == AmmoType.Consumable)
            {
                if (slot.stackCount <= 0) return;
                slot.stackCount--;
                Vector2 muzzle = (Vector2)transform.position + AimDirection.normalized * 0.65f;
                float gDmg = def.baseDamage * RarityUtility.GetDamageMultiplier(slot.rarity) * (1f + 0.05f * GetAugmentRank(AugmentId.HollowPoint));
                float gExpMult = 1f + 0.18f * GetAugmentRank(AugmentId.Demolitionist);
                float gStructMult = def.structureDamageMultiplier * (1f + 0.25f * GetAugmentRank(AugmentId.Breacher));
                float gKbForce = def.knockbackForce * (1f + 0.30f * GetAugmentRank(AugmentId.HeavyImpact));
                float gSpeed = def.projectileSpeed * (1f + 0.15f * GetAugmentRank(AugmentId.LongBarrel));
                Projectile.SpawnGrenade(this, muzzle, AimDirection, gSpeed, gDmg * gExpMult, def.fuseTime, def.explosionRadius * gExpMult, gKbForce, gStructMult, def.selfDamageFactor, def.grenadeEffect, def.specialEffect, def.specialPower, isVisualOnly: false, detonateOnImpact: def.detonateOnImpact);
#if UNITY_RELAY_ENABLED
                if (RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                    GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                {
                    if (IsClientSession && IsHumanPlayer)
                        RelayMatchSync.Instance.SendClientFire(CombatantIndex, def.id, (int)slot.rarity, muzzle, AimDirection.normalized);
                    else if (NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                        RelayMatchSync.Instance.BroadcastHostShotVfx(CombatantIndex, def.id, (int)slot.rarity, muzzle, AimDirection.normalized);
                }
#endif
                if (IsHumanPlayer) SoundLibrary.Play2D("throw_grenade", 0.52f, 0.06f);
                else SoundLibrary.PlaySpatial("throw_grenade", transform.position, 16f, 0.36f, 0.08f);
                if (slot.stackCount <= 0) slot.Clear();
                Inventory.NotifyChanged();
                return;
            }

            if (def.isRelic)
            {
                if (slot.ammoInMag <= 0) return;
            }
            else if (def.ammoType != AmmoType.None)
            {
                if (slot.ammoInMag <= 0)
                {
                    TryStartReload();
                    return;
                }
                int saverRank = GetAugmentRank(AugmentId.AmmoSaver);
                float saveChance = saverRank > 0 ? (1f - Mathf.Pow(0.86f, saverRank)) : 0f;
                if (saverRank <= 0 || Random.value >= saveChance)
                {
                    int ammoCost = def.id == "pistol_akimbo" ? 2 : 1;
                    slot.ammoInMag = Mathf.Max(0, slot.ammoInMag - ammoCost);
                }
                Inventory.NotifyChanged();
            }

            ShotsFired++;
            LastFireTime = Time.time;
            LastFireUnscaledTime = Time.unscaledTime;

            float dmg = def.baseDamage * RarityUtility.GetDamageMultiplier(slot.rarity) * (1f + 0.05f * GetAugmentRank(AugmentId.HollowPoint));
            float structMult = def.structureDamageMultiplier * (1f + 0.25f * GetAugmentRank(AugmentId.Breacher));
            float kbForce = def.knockbackForce * (1f + 0.30f * GetAugmentRank(AugmentId.HeavyImpact));
            float expMult = 1f + 0.18f * GetAugmentRank(AugmentId.Demolitionist);
            Vector2 aimDir = AimDirection.normalized;
            float muzzleDist = 0.55f + def.barrelLength * 0.5f;
            Vector2 muzzlePos = (Vector2)transform.position + aimDir * muzzleDist;

            // Prevent muzzle from poking through walls/doors when standing right next to cover
            var muzzleHits = Physics2D.RaycastAll(transform.position, aimDir, muzzleDist);
            for (int m = 0; m < muzzleHits.Length; m++)
            {
                var mh = muzzleHits[m];
                if (mh.collider == null || mh.collider.isTrigger || mh.collider.gameObject == gameObject) continue;
                if (mh.collider.CompareTag("Wall") || mh.collider.CompareTag("Obstacle") || mh.collider.GetComponent<LootChest>() != null)
                {
                    muzzlePos = (Vector2)transform.position + aimDir * Mathf.Max(0.10f, mh.distance - 0.12f);
                    break;
                }
            }

            // Bullet visual sizing & tint per ammo/category/creative accent
            bool isSlugShot = def.id == "shotgun_slug";
            bool isAkimboShot = def.id == "pistol_akimbo";
            bool isHydra = def.id == "relic_hydraprism";
            bool isChrono = def.id == "relic_chronoar";
            float lenScale = def.category == WeaponCategory.SniperRifle ? 1.55f : (isSlugShot ? 1.38f : (def.specialEffect == WeaponSpecialEffect.PiercingLaser ? 1.75f : (def.category == WeaponCategory.Shotgun ? (isHydra ? 1.05f : 0.72f) : 1.0f)));
            float widScale = def.category == WeaponCategory.SniperRifle ? 1.22f : (isSlugShot ? 1.28f : (def.specialEffect == WeaponSpecialEffect.PiercingLaser ? 1.35f : (def.category == WeaponCategory.Shotgun ? (isHydra ? 1.15f : 0.85f) : 1.0f)));
            Color bulletCol = def.accentColor.a > 0.1f
                ? def.accentColor
                : def.ammoType switch
                {
                    AmmoType.Heavy => new Color(1f, 0.72f, 0.24f),
                    AmmoType.Shells => new Color(1f, 0.52f, 0.18f),
                    AmmoType.Medium => new Color(1f, 0.88f, 0.36f),
                    _ => new Color(1f, 0.94f, 0.55f)
                };

            float spreadMult = _isSprinting ? 1.48f : (!_isMoving ? 0.68f : 1.0f);
            float effectiveSpread = def.spreadDegrees * spreadMult * Mathf.Pow(0.90f, GetAugmentRank(AugmentId.PrecisionBarrel));
            Vector2 akimboRightPerp = new Vector2(aimDir.y, -aimDir.x).normalized;
            int longBarrelRank = GetAugmentRank(AugmentId.LongBarrel);
            float speedMult = 1f + 0.15f * longBarrelRank;
            float rangeMult = 1f + 0.12f * longBarrelRank;

            int pellets = Mathf.Max(1, def.pelletsPerShot);
            for (int i = 0; i < pellets; i++)
            {
                float spread = isHydra && pellets > 1
                    ? Mathf.Lerp(-15f, 15f, i / (float)(pellets - 1)) + Random.Range(-1.5f, 1.5f)
                    : Random.Range(-effectiveSpread, effectiveSpread);
                Vector2 dir = Quaternion.Euler(0, 0, spread) * AimDirection.normalized;
                Vector2 spawnOrigin = isAkimboShot
                    ? muzzlePos + akimboRightPerp * (i == 0 ? 0.16f : -0.16f)
                    : muzzlePos;
                float helicalSign = isChrono ? ((i % 2 == 0) ? 1f : -1f) : 0f;

                if (def.category == WeaponCategory.RocketLauncher)
                {
                    Projectile.SpawnRocket(this, spawnOrigin, dir, def.projectileSpeed * speedMult, dmg * expMult, def.range * rangeMult, def.explosionRadius * expMult, kbForce, structMult, def.selfDamageFactor, def.specialEffect, def.specialPower, def.accentColor, isVisualOnly: false, isRelicShot: def.isRelic);
                }
                else if (def.category == WeaponCategory.GrenadeLauncher)
                {
                    Projectile.SpawnGrenade(this, spawnOrigin, dir, def.projectileSpeed * speedMult, dmg * expMult, def.fuseTime, def.explosionRadius * expMult, kbForce, structMult, def.selfDamageFactor, def.grenadeEffect, def.specialEffect, def.specialPower, isVisualOnly: false, detonateOnImpact: def.detonateOnImpact);
                }
                else
                {
                    Projectile.SpawnBullet(this, spawnOrigin, dir, def.projectileSpeed * speedMult, dmg, def.range * rangeMult, kbForce, structMult, bulletCol, lenScale, widScale, def.specialEffect, def.specialPower, def.pierceCount, false, def.damageDropoffStartRatio, def.minDamageAtMaxRange, _tracerIndex, pierceWalls: def.pierceWalls, isRelicShot: def.isRelic, relicId: def.isRelic ? def.id : null, helicalSign: helicalSign);
                }
            }

            // Recoil kickback & shell casing VFX
            float kick = def.category == WeaponCategory.Flamethrower ? 0.04f : Mathf.Clamp(0.08f + def.baseDamage * 0.003f, 0.10f, 0.28f);
            _weaponRecoilOffset = kick;

            if (_isVisibleToLocalPlayer || IsHumanPlayer)
            {
                if (def.id == "relic_tempest")
                    Projectile.SpawnLightningArc(muzzlePos, muzzlePos + aimDir * 2.2f, new Color(0.84f, 0.45f, 1f));
                if (def.noiseRadius > 10f)
                    SpawnMuzzleFlash(muzzlePos, def.ammoType == AmmoType.Heavy || def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.Flamethrower ? 0.78f : 0.55f);
                if (!def.isRelic && def.ammoType != AmmoType.Explosive && def.category != WeaponCategory.Flamethrower && def.specialEffect != WeaponSpecialEffect.PiercingLaser && def.specialEffect != WeaponSpecialEffect.ChainLightning)
                    SpawnShellCasing();
            }

            // Weapon audio (2D for player, spatial attenuated for bots)
            string sndKey = SoundLibrary.GetWeaponSoundKey(def);
            if (IsHumanPlayer)
            {
                float vol = (def.category == WeaponCategory.Flamethrower ? 0.55f : 0.88f) * 0.90f;
                SoundLibrary.Play2D(sndKey, vol, 0.05f);
                float shotShake = def.category == WeaponCategory.SniperRifle || def.category == WeaponCategory.RocketLauncher
                    ? 0.22f
                    : (def.category == WeaponCategory.Shotgun ? 0.14f : (def.category == WeaponCategory.Flamethrower ? 0.02f : 0.045f));
                GetComponent<PlayerController>()?.AddCameraShake(shotShake);
                GameManager.Instance?.UI?.TriggerCrosshairRecoil(def);
            }
            else
            {
                float maxDist = def.noiseRadius < 14f ? 14f : Mathf.Clamp(def.noiseRadius * 0.92f, 20f, 36f);
                SoundLibrary.PlaySpatial(sndKey, transform.position, maxDist, 0.68f, 0.06f);
            }

            GameManager.Instance?.NotifyGunfire(transform.position, def.noiseRadius, this);

#if UNITY_RELAY_ENABLED
            if (RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                if (IsClientSession && IsHumanPlayer)
                    RelayMatchSync.Instance.SendClientFire(CombatantIndex, def.id, (int)slot.rarity, muzzlePos, aimDir);
                else if (NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance.BroadcastHostShotVfx(CombatantIndex, def.id, (int)slot.rarity, muzzlePos, aimDir);
            }
#endif

            if (def.isRelic)
            {
                ConsumeRelicEnergy(def, slot);
            }
            else if (slot.ammoInMag <= 0 && def.ammoType != AmmoType.None)
            {
                TryStartReload();
            }
        }

        public void PlayRemoteFireVisuals(WeaponDefinition def, ItemRarity rarity, Vector2 muzzlePos, Vector2 aimDir, bool isVisualOnly, bool notifyBots)
        {
            if (!IsAlive || def == null) return;
            AimDirection = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : AimDirection;
            if (RelicWeaponSystem.IsCustomRelicHandled(def.id))
            {
                _weaponRecoilOffset = def.id == "relic_siegebeam" ? 0.28f : 0.14f;
                if (RelicWeaponSystem.TryExecuteRelic(this, def, null, rarity, muzzlePos, AimDirection, isVisualOnly: true, 1f, 1f, 1f, notifyBots))
                    return;
            }
            float dmg = isVisualOnly ? 0f : def.baseDamage * RarityUtility.GetDamageMultiplier(rarity);
            Color bulletCol = def.accentColor.a > 0.1f
                ? def.accentColor
                : def.ammoType switch
                {
                    AmmoType.Heavy => new Color(1f, 0.72f, 0.24f),
                    AmmoType.Shells => new Color(1f, 0.52f, 0.18f),
                    AmmoType.Medium => new Color(1f, 0.88f, 0.36f),
                    _ => new Color(1f, 0.94f, 0.55f)
                };
            bool isSlugShot = def.id == "shotgun_slug";
            bool isAkimboShot = def.id == "pistol_akimbo";
            bool isHydra = def.id == "relic_hydraprism";
            bool isChrono = def.id == "relic_chronoar";
            float lenScale = def.category == WeaponCategory.SniperRifle ? 1.55f : (isSlugShot ? 1.38f : (def.specialEffect == WeaponSpecialEffect.PiercingLaser ? 1.75f : (def.category == WeaponCategory.Shotgun ? (isHydra ? 1.05f : 0.72f) : 1.0f)));
            float widScale = def.category == WeaponCategory.SniperRifle ? 1.22f : (isSlugShot ? 1.28f : (def.specialEffect == WeaponSpecialEffect.PiercingLaser ? 1.35f : (def.category == WeaponCategory.Shotgun ? (isHydra ? 1.15f : 0.85f) : 1.0f)));
            Vector2 akimboRightPerp = new Vector2(AimDirection.y, -AimDirection.x).normalized;

            if (isVisualOnly || _isVisibleToLocalPlayer)
            {
                if (def.ammoType == AmmoType.Consumable)
                {
                    Projectile.SpawnGrenade(this, muzzlePos, AimDirection.normalized, def.projectileSpeed, dmg, def.fuseTime, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.grenadeEffect, def.specialEffect, def.specialPower, isVisualOnly, def.detonateOnImpact);
                    SoundLibrary.PlaySpatial("throw_grenade", muzzlePos, 16f, 0.40f, 0.08f);
                    if (notifyBots) GameManager.Instance?.NotifyGunfire(transform.position, 18f, this);
                    return;
                }

                if (def.category == WeaponCategory.Melee || def.category == WeaponCategory.HandShield)
                {
                    if (def.id == "relic_voidkatana")
                    {
                        float[] waveAngles = { -16f, 0f, 16f };
                        for (int w = 0; w < waveAngles.Length; w++)
                        {
                            Vector2 wDir = (Quaternion.Euler(0f, 0f, waveAngles[w]) * AimDirection.normalized).normalized;
                            Projectile.SpawnBullet(this, muzzlePos, wDir, def.projectileSpeed, dmg * 0.65f, 12.0f, def.knockbackForce, def.structureDamageMultiplier, new Color(1.0f, 0.72f, 0.16f), 1.6f, 2.8f, def.specialEffect, def.specialPower, def.pierceCount, isVisualOnly, 1f, 1f, _tracerIndex, pierceWalls: true, isRelicShot: true, relicId: def.id);
                        }
                    }
                    _weaponRecoilOffset = def.category == WeaponCategory.HandShield ? -0.28f : -0.22f;
                    SoundLibrary.PlaySpatial(SoundLibrary.GetWeaponSoundKey(def), muzzlePos, 16f, 0.48f, 0.08f);
                    if (notifyBots) GameManager.Instance?.NotifyGunfire(transform.position, def.noiseRadius, this);
                    return;
                }

                int pellets = Mathf.Max(1, def.pelletsPerShot);
                for (int i = 0; i < pellets; i++)
                {
                    float spread = isHydra && pellets > 1
                        ? Mathf.Lerp(-15f, 15f, i / (float)(pellets - 1)) + Random.Range(-1.5f, 1.5f)
                        : Random.Range(-def.spreadDegrees, def.spreadDegrees);
                    Vector2 dir = Quaternion.Euler(0, 0, spread) * AimDirection.normalized;
                    Vector2 spawnOrigin = isAkimboShot
                        ? muzzlePos + akimboRightPerp * (i == 0 ? 0.16f : -0.16f)
                        : muzzlePos;
                    float helicalSign = isChrono ? ((i % 2 == 0) ? 1f : -1f) : 0f;
                    if (def.category == WeaponCategory.RocketLauncher)
                        Projectile.SpawnRocket(this, spawnOrigin, dir, def.projectileSpeed, dmg, def.range, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.specialEffect, def.specialPower, def.accentColor, isVisualOnly, isRelicShot: def.isRelic);
                    else if (def.category == WeaponCategory.GrenadeLauncher)
                        Projectile.SpawnGrenade(this, spawnOrigin, dir, def.projectileSpeed, dmg, def.fuseTime, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.grenadeEffect, def.specialEffect, def.specialPower, isVisualOnly, def.detonateOnImpact);
                    else
                        Projectile.SpawnBullet(this, spawnOrigin, dir, def.projectileSpeed, dmg, def.range, def.knockbackForce, def.structureDamageMultiplier, bulletCol, lenScale, widScale, def.specialEffect, def.specialPower, def.pierceCount, isVisualOnly, def.damageDropoffStartRatio, def.minDamageAtMaxRange, _tracerIndex, pierceWalls: def.pierceWalls, isRelicShot: def.isRelic, relicId: def.isRelic ? def.id : null, helicalSign: helicalSign);
                }
            }

            _weaponRecoilOffset = def.category == WeaponCategory.Flamethrower ? 0.04f : Mathf.Clamp(0.08f + def.baseDamage * 0.003f, 0.10f, 0.28f);
            if (_isVisibleToLocalPlayer)
            {
                if (def.noiseRadius > 10f)
                    SpawnMuzzleFlash(muzzlePos, def.ammoType == AmmoType.Heavy || def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.Flamethrower ? 0.78f : 0.55f);
                if (!def.isRelic && def.ammoType != AmmoType.Explosive && def.category != WeaponCategory.Flamethrower)
                    SpawnShellCasing();
            }

            string sndKey = SoundLibrary.GetWeaponSoundKey(def);
            float maxDist = def.noiseRadius < 14f ? 14f : Mathf.Clamp(def.noiseRadius * 0.92f, 20f, 36f);
            SoundLibrary.PlaySpatial(sndKey, muzzlePos, maxDist, 0.68f, 0.06f);
            if (notifyBots)
                GameManager.Instance?.NotifyGunfire(transform.position, def.noiseRadius, this);
            else
                GameManager.Instance?.NotifyRemoteGunfirePing(transform.position, def.noiseRadius, this);
        }

        private void SpawnMuzzleFlash(Vector2 pos, float scale)
        {
            GameObject flash = new GameObject("MuzzleFlash");
            flash.transform.position = pos;
            flash.transform.localScale = new Vector3(scale * 1.35f, scale * 1.35f, 1f);
            var sr = flash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(1f, 0.80f, 0.28f, 0.92f);
            sr.sortingOrder = 16;

            GameObject core = new GameObject("Core");
            core.transform.SetParent(flash.transform, false);
            core.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            csr.color = new Color(1f, 0.98f, 0.88f, 1f);
            csr.sortingOrder = 17;

            Destroy(flash, 0.055f);
            Projectile.SpawnImpactSparks(pos, AimDirection.normalized, new Color(1f, 0.86f, 0.36f), 3);
        }

        private void SpawnShellCasing()
        {
            Vector2 rightPerp = new Vector2(AimDirection.y, -AimDirection.x).normalized;
            Vector2 origin = (Vector2)transform.position + AimDirection.normalized * 0.35f + rightPerp * 0.15f;

            GameObject shell = new GameObject("ShellCasing");
            shell.transform.position = origin;
            shell.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            shell.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var sr = shell.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.ShellCasingSprite;
            sr.sortingOrder = 7;

            var fx = shell.AddComponent<QuickParticle>();
            fx.velocity = rightPerp * Random.Range(2.4f, 4.2f) + (-AimDirection.normalized * Random.Range(0.5f, 1.5f));
            fx.angularVelocity = Random.Range(-540f, 540f);
            fx.drag = 8f;
            fx.lifetime = 0.42f;
        }

        private void PerformMeleeSwing(WeaponDefinition def, ItemSlot slot)
        {
            if (def.isRelic && slot != null && slot.ammoInMag <= 0)
                return;

            bool isChainsaw = def.id == "melee_chainsaw";
            bool isVoidKatana = def.id == "relic_voidkatana";
            bool isShieldBash = def.category == WeaponCategory.HandShield;
            ItemRarity usedRarity = slot != null ? slot.rarity : Inventory.ActiveSlot.rarity;
            float dmg = def.baseDamage * RarityUtility.GetDamageMultiplier(usedRarity) * (1f + 0.05f * GetAugmentRank(AugmentId.HollowPoint));
            float meleeStructMult = def.structureDamageMultiplier * (1f + 0.25f * GetAugmentRank(AugmentId.Breacher));
            int heavyRank = GetAugmentRank(AugmentId.HeavyImpact);
            float meleeKb = def.knockbackForce * (1f + 0.30f * heavyRank);
            float meleeShieldBreakMult = 1f + 0.20f * heavyRank;
            Vector2 origin = transform.position;
            Vector2 aim = AimDirection.normalized;
            LastFireTime = Time.time;
            LastFireUnscaledTime = Time.unscaledTime;
            _weaponRecoilOffset = isShieldBash ? -0.30f : (isChainsaw ? Random.Range(-0.10f, -0.02f) : -0.22f);

            if (isVoidKatana)
            {
                _knockbackVel += aim * 10.5f;
                if (_isVisibleToLocalPlayer || IsHumanPlayer)
                    EliminationRingAnim.Spawn(origin, new Color(0.72f, 0.26f, 1.0f), 0.25f, 1.4f, 0.22f);
            }

            // Slash / Saw / Shield Bash VFX
            GameObject slash = new GameObject("MeleeSlash");
            slash.transform.position = origin + aim * (def.range * (isChainsaw ? 0.56f : 0.5f));
            slash.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            slash.transform.localScale = isChainsaw
                ? new Vector3(def.range * 0.55f, def.range * 0.42f, 1f)
                : (isShieldBash ? new Vector3(def.range * 0.62f, def.range * 0.85f, 1f) : new Vector3(def.range * 0.7f, def.range * 0.9f, 1f));
            var sr = slash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = isVoidKatana
                ? new Color(1.0f, 0.58f, 0.14f, 0.78f)
                : (isShieldBash ? new Color(0.78f, 0.88f, 0.98f, 0.52f) : (isChainsaw ? new Color(1f, 0.72f, 0.25f, 0.50f) : new Color(1f, 1f, 1f, 0.65f)));
            sr.sortingOrder = 22;
            Destroy(slash, isChainsaw ? 0.08f : 0.12f);

            bool hitAnything = false;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, def.range);
            foreach (var h in hits)
            {
                if (h.gameObject == gameObject || h.isTrigger) continue;
                Vector2 toTarget = ((Vector2)h.transform.position - origin).normalized;
                if (Vector2.Angle(aim, toTarget) > def.meleeArcDegrees * 0.5f) continue;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && !IsSameTeam(ce))
                {
                    hitAnything = true;
#if UNITY_RELAY_ENABLED
                    if (IsClientSession && IsHumanPlayer && RelayMatchSync.Instance != null)
                    {
                        RelayMatchSync.Instance.ReportClientHitServerRpc(CombatantIndex, ce.CombatantIndex, origin, aim, LagCompensationSystem.GetSyncTime(), dmg, def.range, meleeKb, (byte)def.specialEffect, def.specialPower, isExplosion: false);
                        bool visBlocked = ce.TryBlockIncomingAttack(origin, dmg, false, this, isVisualOnly: true, out _);
                        if (!visBlocked)
                        {
                            RecordHumanDamageDealt(dmg);
                            bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                            SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                            GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                            FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(dmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                        }
                    }
                    else
#endif
                    if (!IsClientSession)
                    {
                        bool blocked = ce.TryBlockIncomingAttack(origin, dmg, false, this, isVisualOnly: false, out float bleedDmg);
                        if (!blocked || bleedDmg > 0.5f)
                        {
                            ce.TakeDamage(blocked ? bleedDmg : dmg, this, toTarget * meleeKb, false);
                            if (isVoidKatana && !blocked)
                                HealFromLifesteal(5f, overflowToShield: true);
                        }
                    }
                }

                var sh = h.GetComponent<DeployableShield>();
                if (sh != null) { hitAnything = true; sh.TakeDamage(dmg * meleeStructMult * meleeShieldBreakMult); }

                var pr = h.GetComponent<DestructibleProp>();
                if (pr != null) { hitAnything = true; pr.TakeDamage(dmg * meleeStructMult, false, false, this); }
            }

            if (isVoidKatana)
            {
                Vector2 waveOrigin = origin + aim * 0.65f;
                float[] waveAngles = { -16f, 0f, 16f };
                for (int w = 0; w < waveAngles.Length; w++)
                {
                    Vector2 wDir = (Quaternion.Euler(0f, 0f, waveAngles[w]) * aim).normalized;
                    Projectile.SpawnBullet(this, waveOrigin, wDir, def.projectileSpeed, dmg * 0.65f, 12.0f, meleeKb, meleeStructMult, new Color(1.0f, 0.72f, 0.16f), 1.6f, 2.8f, def.specialEffect, def.specialPower, def.pierceCount, false, 1f, 1f, _tracerIndex, pierceWalls: true, isRelicShot: true, relicId: def.id);
                }
                if (_isVisibleToLocalPlayer || IsHumanPlayer)
                    Projectile.SpawnImpactSparks(waveOrigin, aim, new Color(0.84f, 0.32f, 1f), 8);
#if UNITY_RELAY_ENABLED
                if (RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                    GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                {
                    if (IsClientSession && IsHumanPlayer)
                        RelayMatchSync.Instance.SendClientFire(CombatantIndex, def.id, (int)usedRarity, waveOrigin, aim);
                    else if (NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                        RelayMatchSync.Instance.BroadcastHostShotVfx(CombatantIndex, def.id, (int)usedRarity, waveOrigin, aim);
                }
#endif
            }

            if ((isChainsaw || (isShieldBash && hitAnything)) && (_isVisibleToLocalPlayer || IsHumanPlayer))
                Projectile.SpawnImpactSparks(origin + aim * (isShieldBash ? 0.85f : 1.15f), -aim, isShieldBash ? new Color(0.95f, 0.92f, 0.75f) : new Color(1f, 0.78f, 0.25f), isShieldBash ? 6 : 4);

            string snd = def.isRelic
                ? SoundLibrary.GetWeaponSoundKey(def)
                : (isShieldBash ? (hitAnything ? "shield_block_metal" : "melee_swing") : (isChainsaw ? "melee_chainsaw" : "melee_swing"));
            if (IsHumanPlayer) SoundLibrary.Play2D(snd, def.isRelic ? 0.85f : (isShieldBash && hitAnything ? 0.72f : (isChainsaw ? 0.44f : 0.55f)), 0.06f);
            else SoundLibrary.PlaySpatial(snd, transform.position, def.isRelic ? 22f : (isChainsaw || isShieldBash ? 18f : 12f), def.isRelic ? 0.65f : (isShieldBash && hitAnything ? 0.54f : 0.38f), 0.08f);

            if (def.isRelic && slot != null)
                ConsumeRelicEnergy(def, slot);
        }

        public void PerformObstacleBreakAttack()
        {
            if (!IsAlive || IsDropping || IsDowned) return;
            var slot = Inventory.ActiveSlot;
            if (!slot.IsEmpty && slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null && def.category != WeaponCategory.Placeable && def.category != WeaponCategory.Grenade &&
                    ((def.ammoType == AmmoType.None && !def.isRelic) || slot.ammoInMag > 0))
                {
                    HandleTrigger(true, true);
                    return;
                }
            }
            if (Time.time >= _nextFireTime)
                PerformFistPunch();
        }

        private void PerformFistPunch()
        {
            LastUsedCombatWeaponDef = null;
            _nextFireTime = Time.time + 0.40f;
            _weaponRecoilOffset = -0.18f;
            LastFireTime = Time.time;
            LastFireUnscaledTime = Time.unscaledTime;

            Vector2 origin = transform.position;
            Vector2 aim = AimDirection.normalized;
            const float range = 1.65f;
            const float dmg = 16f;
            const float structureDmg = 44f;

            GameObject slash = new GameObject("FistPunch");
            slash.transform.position = origin + aim * 0.85f;
            slash.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            slash.transform.localScale = new Vector3(0.9f, 1.1f, 1f);
            var sr = slash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(1f, 0.95f, 0.85f, 0.55f);
            sr.sortingOrder = 22;
            Destroy(slash, 0.10f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, range);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null || h.gameObject == gameObject || h.isTrigger) continue;
                Vector2 closest = h.ClosestPoint(origin);
                Vector2 toTarget = closest - origin;
                if (toTarget.sqrMagnitude > 0.001f && Vector2.Angle(aim, toTarget.normalized) > 52f) continue;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && !IsSameTeam(ce))
                {
#if UNITY_RELAY_ENABLED
                    if (IsClientSession && IsHumanPlayer && RelayMatchSync.Instance != null)
                    {
                        RelayMatchSync.Instance.ReportClientHitServerRpc(CombatantIndex, ce.CombatantIndex, origin, aim, LagCompensationSystem.GetSyncTime(), dmg, range, 3.5f, 0, 0f, isExplosion: false);
                        RecordHumanDamageDealt(dmg);
                        bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                        SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                        GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                        FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(dmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                    }
                    else
#endif
                    if (!IsClientSession)
                        ce.TakeDamage(dmg, this, aim * 3.5f, false);
                }

                var sh = h.GetComponent<DeployableShield>();
                if (sh != null) sh.TakeDamage(structureDmg * (1f + 0.25f * GetAugmentRank(AugmentId.Breacher)) * (1f + 0.20f * GetAugmentRank(AugmentId.HeavyImpact)));

                var pr = h.GetComponent<DestructibleProp>();
                if (pr != null) pr.TakeDamage(structureDmg * (1f + 0.25f * GetAugmentRank(AugmentId.Breacher)), false, false, this);
            }

            if (IsHumanPlayer) SoundLibrary.Play2D("melee_swing", 0.45f, 0.10f);
            else SoundLibrary.PlaySpatial("melee_swing", transform.position, 11f, 0.30f, 0.10f);
        }

        private void PlaceShieldObject(WeaponDefinition def, ItemSlot slot)
        {
            if (slot.stackCount <= 0) return;
            Vector2 placePos = (Vector2)transform.position + AimDirection.normalized * 1.45f;
            float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg - 90f;
            SpawnShieldInstance(def, placePos, angle, broadcast: true);

            slot.stackCount--;
            if (slot.stackCount <= 0) slot.Clear();
            Inventory.NotifyChanged();
            if (IsHumanPlayer) SoundLibrary.Play2D("place_shield", 0.60f, 0.04f);
            else SoundLibrary.PlaySpatial("place_shield", placePos, 16f, 0.42f, 0.06f);
        }

        public void SpawnShieldInstance(WeaponDefinition def, Vector2 placePos, float angle, bool broadcast)
        {
            if (def == null) return;
            GameObject go = new GameObject($"Placed_{def.displayName}");
            go.transform.position = placePos;
            go.transform.rotation = Quaternion.Euler(0, 0, angle);

            var shield = go.AddComponent<DeployableShield>();
            shield.Initialize(def.placeableHP, def.placeableWidth, def.bodyColor, this, def.specialEffect == WeaponSpecialEffect.ChainLightning);
            Physics2D.SyncTransforms();
#if UNITY_RELAY_ENABLED
            if (broadcast && RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                if (IsHumanPlayer || NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance.ReportShieldPlaced(placePos, angle, def.id, CombatantIndex);
            }
#endif
        }

        public void TryStartReload()
        {
            if (IsReloading || IsHealing || IsDowned) return;
            var slot = Inventory.ActiveSlot;
            if (slot.itemType != SlotItemType.Weapon) return;

            var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
            if (def == null || def.isRelic || def.ammoType == AmmoType.None || def.ammoType == AmmoType.Consumable) return;
            int effectiveMag = GetEffectiveMagSize(def);
            if (slot.ammoInMag >= effectiveMag) return;
            if (Inventory.GetAmmoReserve(def.ammoType) <= 0) return;

            _activeActionCoroutine = StartCoroutine(ReloadRoutine(def, slot));
        }

        private IEnumerator ReloadRoutine(WeaponDefinition def, ItemSlot slot)
        {
            IsReloading = true;
            ReloadProgress = 0f;
            if (IsHumanPlayer) SoundLibrary.Play2D("reload_start", 0.48f, 0.04f);
            else if (_isVisibleToLocalPlayer) SoundLibrary.PlaySpatial("reload_start", transform.position, 13f, 0.30f, 0.05f);

            float reloadDur = def.reloadTime / (1f + 0.10f * GetAugmentRank(AugmentId.QuickHands));
            if (_overdriveTimer > 0f) reloadDur /= 1.30f;
            float elapsed = 0f;
            bool droppedMag = false;
            bool magSeatedSpark = false;
            while (elapsed < reloadDur)
            {
                if (!IsAlive || Inventory.ActiveSlot != slot)
                {
                    IsReloading = false;
                    ReloadProgress = 0f;
                    ResetActionVisuals();
                    yield break;
                }
                elapsed += Time.deltaTime;
                ReloadProgress = Mathf.Clamp01(elapsed / reloadDur);

                if ((_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping)
                {
                    if (!droppedMag && ReloadProgress >= 0.16f)
                    {
                        droppedMag = true;
                        SpawnReloadMagDropParticle();
                    }
                    else if (!magSeatedSpark && ReloadProgress >= 0.70f)
                    {
                        magSeatedSpark = true;
                        Vector2 rPos = (Vector2)transform.position + AimDirection.normalized * 0.45f;
                        Projectile.SpawnImpactSparks(rPos, AimDirection.normalized, new Color(0.86f, 0.82f, 0.65f), 3);
                    }
                }
                yield return null;
            }

            int needed = GetEffectiveMagSize(def) - slot.ammoInMag;
            int loaded = Inventory.ConsumeAmmo(def.ammoType, needed);
            slot.ammoInMag += loaded;
            IsReloading = false;
            ReloadProgress = 0f;
            ResetActionVisuals();

            if ((_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping)
            {
                Vector2 readyPos = (Vector2)transform.position + AimDirection.normalized * (0.55f + def.barrelLength * 0.35f);
                Projectile.SpawnImpactSparks(readyPos, AimDirection.normalized, new Color(1f, 0.90f, 0.48f), 6);
            }
            if (IsHumanPlayer) SoundLibrary.Play2D("reload_finish", 0.55f, 0.03f);
            else if (_isVisibleToLocalPlayer) SoundLibrary.PlaySpatial("reload_finish", transform.position, 13f, 0.34f, 0.04f);
            Inventory.NotifyChanged();
        }

        public void TryStartHeal()
        {
            if (IsHealing || IsReloading || IsDowned) return;
            var slot = Inventory.ActiveSlot;
            if (slot.itemType != SlotItemType.Heal || slot.stackCount <= 0) return;

            var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
            if (heal == null) return;

            bool needsHp = heal.healthRestore > 0f && Health < heal.maxHealthCap;
            bool needsShield = heal.shieldRestore > 0f && Shield < heal.maxShieldCap;
            bool needsOvershield = heal.overshieldGrant > 0f && (Overshield < heal.overshieldGrant - 0.5f || OvershieldTimeLeft < heal.overshieldDuration * 0.6f);
            if (!needsHp && !needsShield && !needsOvershield) return;

            _activeActionCoroutine = StartCoroutine(HealRoutine(heal, slot));
        }

        private IEnumerator HealRoutine(HealItemDefinition heal, ItemSlot slot)
        {
            IsHealing = true;
            ActiveHealId = heal.id;
            ActiveHealName = heal.displayName;
            ActiveHealColor = heal.iconColor;
            HealProgress = 0f;
            float castDur = heal.castTime / (1f + 0.18f * GetAugmentRank(AugmentId.FieldMedic));
            float elapsed = 0f;
            float nextParticleTime = 0f;
            while (elapsed < castDur)
            {
                if (!IsAlive || Inventory.ActiveSlot != slot)
                {
                    IsHealing = false;
                    HealProgress = 0f;
                    ActiveHealId = null;
                    ResetActionVisuals();
                    yield break;
                }
                elapsed += Time.deltaTime;
                HealProgress = Mathf.Clamp01(elapsed / castDur);

                if ((_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping && Time.time >= nextParticleTime)
                {
                    nextParticleTime = Time.time + 0.13f;
                    SpawnHealParticle(burst: false);
                }
                yield return null;
            }

            ApplyHealEffect(heal);
            if (IsHumanPlayer)
                ProgressionQuestSystem.RecordHealUsed();
#if UNITY_RELAY_ENABLED
            if (IsClientSession && IsHumanPlayer)
            {
                _clientHealGraceUntil = Time.unscaledTime + 0.75f;
                RelayMatchSync.Instance?.SendClientHealUsed(CombatantIndex, heal.id);
            }
#endif

            slot.stackCount--;
            if (slot.stackCount <= 0) slot.Clear();
            IsHealing = false;
            HealProgress = 0f;
            ActiveHealId = null;
            ResetActionVisuals();

            if ((_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping)
                SpawnHealParticle(burst: true);

            if (IsHumanPlayer) SoundLibrary.Play2D("heal_finish", 0.58f, 0.02f);
            else if (_isVisibleToLocalPlayer) SoundLibrary.PlaySpatial("heal_finish", transform.position, 14f, 0.38f, 0.04f);
            Inventory.NotifyChanged();
        }

        public void ApplyHealEffect(HealItemDefinition heal)
        {
            if (heal == null || !IsAlive) return;
            float prevH = Health;
            float prevS = Shield;
            if (heal.healthRestore > 0f)
                Health = Mathf.Min(heal.maxHealthCap, Health + heal.healthRestore);
            if (heal.shieldRestore > 0f)
                Shield = Mathf.Min(heal.maxShieldCap, Shield + heal.shieldRestore);
            if (heal.overshieldGrant > 0f)
            {
                Overshield = Mathf.Min(MaxOvershield, Mathf.Max(Overshield, heal.overshieldGrant));
                OvershieldTimeLeft = heal.overshieldDuration;
            }
            OnEffectiveHealedForAssists((Health - prevH) + (Shield - prevS));
        }

        public void CancelActiveAction()
        {
            if (_activeActionCoroutine != null)
            {
                StopCoroutine(_activeActionCoroutine);
                _activeActionCoroutine = null;
            }
            IsReloading = false;
            ReloadProgress = 0f;
            IsHealing = false;
            HealProgress = 0f;
            ActiveHealId = null;
            ResetActionVisuals();
        }

        private const float ZoneKillWindowSeconds = 20f;
        private const float AssistWindowSeconds = 90f;

        private class AssistDamageRecord
        {
            public CharacterEntity attacker;
            public float unhealedDamage;
            public float lastHitTime;
        }

        private readonly List<AssistDamageRecord> _assistRecords = new List<AssistDamageRecord>();
        private CharacterEntity _lastDirectAttacker;
        private float _lastDirectDamageTime = -99f;
        private CharacterEntity _downedByAttacker;

        private void RecordAssistDamage(CharacterEntity attacker, float dealtDamage)
        {
            if (attacker == null || attacker == this || dealtDamage <= 0.01f || IsSameTeam(attacker))
                return;

            float now = Time.time;
            for (int i = _assistRecords.Count - 1; i >= 0; i--)
            {
                var r = _assistRecords[i];
                if (r.attacker == null || (now - r.lastHitTime) > AssistWindowSeconds || r.unhealedDamage <= 0.01f)
                    _assistRecords.RemoveAt(i);
            }

            for (int i = 0; i < _assistRecords.Count; i++)
            {
                if (_assistRecords[i].attacker == attacker)
                {
                    _assistRecords[i].unhealedDamage += dealtDamage;
                    _assistRecords[i].lastHitTime = now;
                    return;
                }
            }

            _assistRecords.Add(new AssistDamageRecord
            {
                attacker = attacker,
                unhealedDamage = dealtDamage,
                lastHitTime = now
            });
        }

        private void OnEffectiveHealedForAssists(float healedAmount)
        {
            if (IsClientSession || healedAmount <= 0.001f || _assistRecords.Count == 0)
                return;

            float now = Time.time;
            for (int i = _assistRecords.Count - 1; i >= 0; i--)
            {
                var rec = _assistRecords[i];
                if (rec.attacker == null || (now - rec.lastHitTime) > AssistWindowSeconds)
                {
                    _assistRecords.RemoveAt(i);
                    continue;
                }
                rec.unhealedDamage -= healedAmount;
                if (rec.unhealedDamage <= 0.01f)
                    _assistRecords.RemoveAt(i);
            }
        }

        private CharacterEntity GetRecentZoneKiller(float windowSeconds = ZoneKillWindowSeconds)
        {
            if (_lastDirectAttacker == null || _lastDirectAttacker == this || IsSameTeam(_lastDirectAttacker))
                return null;
            return (Time.time - _lastDirectDamageTime) <= windowSeconds ? _lastDirectAttacker : null;
        }

        private string _remoteShieldWeaponId;
        private float _remoteShieldPoolHp;

        public bool TryGetActiveHeldShield(out WeaponDefinition shieldDef, out ItemSlot slot, out ItemRarity rarity)
        {
            shieldDef = null;
            slot = null;
            rarity = ItemRarity.Common;
            if (!IsAlive || IsDowned || IsDropping || IsHealing || IsReloading) return false;

            bool useLocalInventory = IsHumanPlayer || (!IsClientSession && !IsRemoteHuman);
            if (useLocalInventory && Inventory != null && !Inventory.ActiveSlot.IsEmpty)
            {
                if (Inventory.ActiveSlot.itemType != SlotItemType.Weapon) return false;
                var def = WeaponDatabase.Instance != null ? WeaponDatabase.Instance.GetWeapon(Inventory.ActiveSlot.itemId) : null;
                if (def != null && def.category == WeaponCategory.HandShield && Inventory.ActiveSlot.ammoInMag > 0)
                {
                    shieldDef = def;
                    slot = Inventory.ActiveSlot;
                    rarity = slot.rarity;
                    return true;
                }
                return false;
            }

            if (!IsHumanPlayer && !string.IsNullOrEmpty(_lastRemoteWeaponId))
            {
                var rDef = WeaponDatabase.Instance != null ? WeaponDatabase.Instance.GetWeapon(_lastRemoteWeaponId) : null;
                if (rDef != null && rDef.category == WeaponCategory.HandShield)
                {
                    shieldDef = rDef;
                    rarity = ItemRarity.Uncommon;
                    return true;
                }
            }
            return false;
        }

        public bool TryBlockIncomingAttack(Vector2 incomingOrigin, float rawDamage, bool isExplosion, CharacterEntity attacker, bool isVisualOnly, out float bleedThroughDamage)
        {
            bleedThroughDamage = 0f;
            if (!TryGetActiveHeldShield(out var def, out var slot, out var rarity))
                return false;

            Vector2 toIncoming = incomingOrigin - (Vector2)transform.position;
            if (toIncoming.sqrMagnitude < 0.0004f)
                return false;

            Vector2 aimDir = AimDirection.sqrMagnitude > 0.001f ? AimDirection.normalized : Vector2.right;
            float angle = Vector2.Angle(aimDir, toIncoming.normalized);
            if (angle > def.shieldBlockArcDegrees * 0.5f)
                return false;

            Vector2 shieldFacePos = (Vector2)transform.position + aimDir * 0.56f;
            Vector2 outNormal = toIncoming.normalized;

            if (_isVisibleToLocalPlayer || IsHumanPlayer || (attacker != null && attacker.IsHumanPlayer))
            {
                Projectile.SpawnImpactSparks(shieldFacePos, outNormal, new Color(0.95f, 0.96f, 1.0f), isExplosion ? 10 : 6);
                Projectile.SpawnImpactSparks(shieldFacePos, outNormal, new Color(1.0f, 0.78f, 0.25f), isExplosion ? 6 : 4);
                _weaponRecoilOffset = isExplosion ? 0.16f : 0.08f;

                if (IsHumanPlayer || (attacker != null && attacker.IsHumanPlayer))
                    SoundLibrary.Play2D("shield_block_metal", isExplosion ? 0.88f : 0.76f, 0.06f);
                else
                    SoundLibrary.PlaySpatial("shield_block_metal", shieldFacePos, 24f, isExplosion ? 0.78f : 0.64f, 0.07f);
            }

            if (attacker != null && attacker.IsHumanPlayer)
                GameManager.Instance?.UI?.TriggerHitmarker(true, false, false);

            if (isVisualOnly)
                return true;

            int attackerHeavyRank = attacker != null ? attacker.GetAugmentRank(AugmentId.HeavyImpact) : 0;
            _knockbackVel += (-outNormal) * (isExplosion ? 2.6f : 0.85f) * (1f + 0.30f * attackerHeavyRank);

            if (GameManager.Instance != null && GameManager.Instance.IsShootingRange)
            {
                if (slot != null)
                {
                    slot.relicCharge = 100f;
                    slot.ammoInMag = 100;
                }
                return true;
            }

            float rarScale = Mathf.Lerp(0.92f, 1.32f, (int)rarity / 5f);
            float maxPool = Mathf.Max(20f, def.shieldDurabilityPool * rarScale);
            float dmgMult = isExplosion ? Mathf.Max(1.0f, def.shieldExplosionDamageMultiplier) : 1.0f;
            float effectiveShieldDmg = Mathf.Max(1f, rawDamage) * dmgMult * (1f + 0.20f * attackerHeavyRank);
            if (IsHumanPlayer)
                ProgressionQuestSystem.RecordShieldBlocked(rawDamage);

            if (slot != null)
            {
                if (slot.relicCharge <= 0.01f)
                    slot.relicCharge = Mathf.Clamp(slot.ammoInMag <= 0 ? 100 : slot.ammoInMag, 1, 100);

                float currentPoolHp = (slot.relicCharge / 100f) * maxPool;
                if (effectiveShieldDmg >= currentPoolHp)
                {
                    string brokenName = def.displayName;
                    float excessShieldDmg = effectiveShieldDmg - currentPoolHp;
                    if (isExplosion && excessShieldDmg > 1f)
                        bleedThroughDamage = (excessShieldDmg / dmgMult) * 0.85f;

                    slot.Clear();
                    if (_isVisibleToLocalPlayer || IsHumanPlayer)
                    {
                        EliminationRingAnim.Spawn(shieldFacePos, new Color(0.86f, 0.88f, 0.94f), 0.25f, 1.8f, 0.26f);
                        Projectile.SpawnImpactSparks(shieldFacePos, outNormal, new Color(1.0f, 0.62f, 0.20f), 10);
                    }
                    if (IsHumanPlayer)
                    {
                        SoundLibrary.Play2D("shield_break", 0.75f, 0.05f);
                        GameManager.Instance?.UI?.PushKillFeed($"{brokenName} zerbrochen (0%)!");
                    }
                    else
                    {
                        SoundLibrary.PlaySpatial("shield_break", shieldFacePos, 20f, 0.56f, 0.06f);
                    }
                    Inventory.NotifyChanged();
                    RefreshEquippedVisual();
                }
                else
                {
                    float remainingPoolHp = currentPoolHp - effectiveShieldDmg;
                    slot.relicCharge = Mathf.Clamp((remainingPoolHp / maxPool) * 100f, 0.5f, 100f);
                    slot.ammoInMag = Mathf.Clamp(Mathf.CeilToInt(slot.relicCharge), 1, 100);
                    Inventory.NotifyChanged();
                }
            }
            else
            {
                if (_remoteShieldWeaponId != def.id || _remoteShieldPoolHp <= 0f)
                {
                    _remoteShieldWeaponId = def.id;
                    _remoteShieldPoolHp = maxPool;
                }
                _remoteShieldPoolHp -= effectiveShieldDmg;
                if (_remoteShieldPoolHp <= 0f)
                {
                    float excess = -_remoteShieldPoolHp;
                    _remoteShieldPoolHp = 0f;
                    if (isExplosion && excess > 1f)
                        bleedThroughDamage = (excess / dmgMult) * 0.85f;
                    _lastRemoteWeaponId = null;
                    if (_weaponSr != null && !_netHealing) _weaponSr.enabled = false;
                    SoundLibrary.PlaySpatial("shield_break", shieldFacePos, 20f, 0.56f, 0.06f);
                }
            }

            return true;
        }

        public void TakeDamage(float amount, CharacterEntity attacker, Vector2 knockback, bool isStormDamage, bool isDotTick = false, bool isFireDamage = false)
        {
            if (!IsAlive || amount <= 0f) return;
            if (IsClientSession) return; // Host is authoritative for HP/Shield/Death
            if (attacker != null && attacker != this && IsSameTeam(attacker)) return;
            if (IsDowned && !isStormDamage && Time.time < _knockGraceUntil) return;

            _lastHurtHudTime = Time.time;
            LastDamageEventTime = Time.unscaledTime;

            if (IsDowned)
            {
                _knockbackVel += knockback * 0.5f;
                float prevDownedHp = DownedHealth;
                DownedHealth -= amount;
                if (!isStormDamage && attacker != null && attacker != this)
                {
                    float dealtDowned = Mathf.Max(0f, Mathf.Min(prevDownedHp, amount));
                    _lastDirectAttacker = attacker;
                    _lastDirectDamageTime = Time.time;
                    RecordAssistDamage(attacker, dealtDowned);
                }
                if (!IsDropping && (_isVisibleToLocalPlayer || IsHumanPlayer))
                {
                    if (_hitFlashCoroutine != null) StopCoroutine(_hitFlashCoroutine);
                    _hitFlashCoroutine = StartCoroutine(HitFlashRoutine(false, isStormDamage, false));
                    if (!isStormDamage)
                        Projectile.SpawnImpactSparks(transform.position, -knockback, new Color(1f, 0.35f, 0.28f), 4);
                }
                if (IsHumanPlayer)
                {
                    SoundLibrary.Play2D("hurt_player", isStormDamage ? 0.34f : 0.52f, 0.06f);
                    GameManager.Instance?.UI?.TriggerPlayerDamageFeedback(amount, isStormDamage, false, isFireDamage || (isDotTick && _burnTimer > 0f));
                }
                if (!isStormDamage && attacker != null && attacker != this && attacker.IsHumanPlayer)
                {
                    bool killDowned = DownedHealth <= 0f;
                    SoundLibrary.Play2D(killDowned ? "kill_confirm" : "hit_flesh", killDowned ? 0.72f : 0.56f, 0.04f);
                    GameManager.Instance?.UI?.TriggerHitmarker(false, false, killDowned);
                    FloatingDamagePopup.SpawnForTarget(this, (Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(amount), killDowned ? new Color(1f, 0.32f, 0.24f) : Color.white, killDowned);
                }
                if (DownedHealth <= 0f)
                {
                    DownedHealth = 0f;
                    CharacterEntity downedKiller = isStormDamage
                        ? (GetRecentZoneKiller(ZoneKillWindowSeconds) ?? _downedByAttacker)
                        : ((attacker != null && attacker != this) ? attacker : _downedByAttacker);
                    Die(downedKiller, isStormDamage);
                }
                return;
            }

            _knockbackVel += knockback;

            if (isStormDamage)
            {
                amount *= Mathf.Pow(0.76f, GetAugmentRank(AugmentId.StormWalker));
            }
            else
            {
                amount *= Mathf.Pow(0.95f, GetAugmentRank(AugmentId.IronSkin));
                if (attacker != null && attacker != this)
                {
                    float hitDist = Vector2.Distance(attacker.transform.position, transform.position);
                    if (hitDist > 14f) amount *= 1f + 0.08f * attacker.GetAugmentRank(AugmentId.Headhunter);
                    if (hitDist < 7f) amount *= 1f + 0.08f * attacker.GetAugmentRank(AugmentId.CloseQuarters);
                    if ((Health / MaxHealth) < 0.50f)
                        amount *= 1f + 0.18f * attacker.GetAugmentRank(AugmentId.Executioner);
                    if ((attacker.Health / MaxHealth) < 0.50f)
                        amount *= 1f + 0.18f * attacker.GetAugmentRank(AugmentId.LastStand);
                    int vamp = attacker.GetAugmentRank(AugmentId.VampireTouch);
                    if (vamp > 0) attacker.HealFromLifesteal(amount * 0.08f * vamp);
                    if (!isDotTick)
                    {
                        int cryoRank = attacker.GetAugmentRank(AugmentId.CryoTip);
                        if (cryoRank > 0) ApplyFrostSlow(Mathf.Min(0.26f, 0.10f * cryoRank), 1.1f);
                        int emberRank = attacker.GetAugmentRank(AugmentId.EmberTip);
                        if (emberRank > 0) ApplyBurn(2.4f + 1.4f * (emberRank - 1), 1.8f, attacker);
                    }
                }
            }

            float overshieldAbsorb = 0f;
            float shieldAbsorb = 0f;
            float healthDmg = amount;
            bool shieldBroke = false;
            float prevHpBeforeHit = Health;

            if (isStormDamage)
            {
                Health -= amount;
            }
            else
            {
                int fortRank = GetAugmentRank(AugmentId.FortressShield);
                float shieldScale = fortRank > 0 ? Mathf.Pow(0.88f, fortRank) : 1f;
                float scaledForShields = amount * shieldScale;

                overshieldAbsorb = Mathf.Min(Overshield, scaledForShields);
                Overshield -= overshieldAbsorb;
                if (Overshield <= 0.01f) { Overshield = 0f; OvershieldTimeLeft = 0f; }

                float remainingScaled = scaledForShields - overshieldAbsorb;
                shieldAbsorb = Mathf.Min(Shield, remainingScaled);
                Shield -= shieldAbsorb;

                bool anyShieldHit = (overshieldAbsorb + shieldAbsorb) > 0.01f;
                shieldBroke = anyShieldHit && Overshield <= 0.01f && Shield <= 0.01f;
                float absorbedEquiv = (overshieldAbsorb + shieldAbsorb) / Mathf.Max(0.01f, shieldScale);
                healthDmg = Mathf.Max(0f, amount - absorbedEquiv);
                Health -= healthDmg;

                if (attacker != null && attacker != this)
                {
                    float effectiveHealthDmg = Mathf.Max(0f, Mathf.Min(prevHpBeforeHit, healthDmg));
                    float totalEffectiveDealt = overshieldAbsorb + shieldAbsorb + effectiveHealthDmg;
                    _lastDirectAttacker = attacker;
                    _lastDirectDamageTime = Time.time;
                    RecordAssistDamage(attacker, totalEffectiveDealt);

                    attacker.RecordHumanDamageDealt(amount);
                    if (!IsHumanPlayer)
                    {
                        var bot = GetComponent<BotController>();
                        if (bot != null) bot.OnDamagedBy(attacker);
                    }
                }
            }

            bool killed = Health <= 0f;
            bool anyShieldAbsorbed = (overshieldAbsorb + shieldAbsorb) > 0.01f;
            bool pureShield = anyShieldAbsorbed && healthDmg <= 0.01f;

            // Character Visual Damage Feedback (Flash + Sparks)
            if (!IsDropping && (_isVisibleToLocalPlayer || IsHumanPlayer))
            {
                if (_hitFlashCoroutine != null) StopCoroutine(_hitFlashCoroutine);
                _hitFlashCoroutine = StartCoroutine(HitFlashRoutine(pureShield, isStormDamage, overshieldAbsorb > 0.01f));

                if (!isStormDamage)
                {
                    Color sparkCol = overshieldAbsorb > 0.01f
                        ? new Color(0.84f, 0.45f, 1f)
                        : (pureShield ? new Color(0.32f, 0.82f, 1f) : new Color(1f, 0.35f, 0.28f));
                    Projectile.SpawnImpactSparks(transform.position, -knockback, sparkCol, shieldBroke ? 8 : 5);
                }
            }

            // Local Player Hurt Feedback (UI Vignette, Camera Shake, Audio)
            if (IsHumanPlayer)
            {
                bool fireHit = isFireDamage || (isDotTick && _burnTimer > 0f);
                SoundLibrary.Play2D("hurt_player", isStormDamage ? 0.34f : (fireHit ? 0.44f : 0.62f), 0.06f);
                float shake = (isStormDamage || fireHit) ? 0.08f : Mathf.Clamp(amount * 0.008f, 0.12f, 0.42f);
                GetComponent<PlayerController>()?.AddCameraShake(shake);
                GameManager.Instance?.UI?.TriggerPlayerDamageFeedback(amount, isStormDamage, anyShieldAbsorbed, fireHit);
                if (!isStormDamage && attacker != null && attacker != this)
                    GameManager.Instance?.UI?.TriggerDamageDirectionIndicator(attacker.transform.position);
            }

            // Local Player Dealing Damage Feedback (Hitmarker, Audio, Floating Damage Number)
            if (!isStormDamage && attacker != null && attacker != this && attacker.IsHumanPlayer)
            {
                if (killed) SoundLibrary.Play2D("kill_confirm", 0.72f, 0.02f);
                else if (shieldBroke) SoundLibrary.Play2D("shield_break", 0.70f, 0.03f);
                else if (pureShield) SoundLibrary.Play2D("hit_shield", 0.56f, 0.05f);
                else SoundLibrary.Play2D("hit_flesh", 0.58f, 0.05f);

                GameManager.Instance?.UI?.TriggerHitmarker(pureShield, shieldBroke, killed);

                Color numColor = killed
                    ? new Color(1f, 0.32f, 0.24f)
                    : (overshieldAbsorb > 0.01f ? new Color(0.86f, 0.52f, 1f) : (shieldBroke ? new Color(0.45f, 0.90f, 1f) : (pureShield ? new Color(0.35f, 0.76f, 1f) : Color.white)));
                FloatingDamagePopup.SpawnForTarget(this, (Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(amount), numColor, killed || shieldBroke);
            }

            if (killed)
            {
                if (GameManager.Instance != null && !GameManager.Instance.IsFfaMode && !GameManager.Instance.IsTdmMode && GameManager.Instance.SelectedTeamMode != TeamMode.Solo && GameManager.Instance.HasAliveTeammate(this, excludeDowned: true))
                {
                    CharacterEntity knockAttacker = isStormDamage ? GetRecentZoneKiller(ZoneKillWindowSeconds) : attacker;
                    EnterDownedState(knockAttacker);
                }
                else
                {
                    Health = 0f;
                    CharacterEntity resolvedKiller = isStormDamage ? GetRecentZoneKiller(ZoneKillWindowSeconds) : attacker;
                    Die(resolvedKiller, isStormDamage);
                }
            }
        }

        private void EnterDownedState(CharacterEntity attacker)
        {
            IsDowned = true;
            Health = 0f;
            DownedHealth = 100f;
            ReviveProgress = 0f;
            _downedByAttacker = (attacker != null && attacker != this && !IsSameTeam(attacker)) ? attacker : null;
            _knockGraceUntil = Time.time + 0.85f;
            LastDamageEventTime = Time.unscaledTime;
            CancelActiveAction();
            if (_weaponSr != null) _weaponSr.enabled = false;
            if (_isVisibleToLocalPlayer || IsHumanPlayer)
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(1f, 0.35f, 0.25f), 8);
            if (IsHumanPlayer) SoundLibrary.Play2D("downed", 0.55f, 0.0f);
        }

        public void AddReviveProgress(float deltaProgress, CharacterEntity reviver = null)
        {
            if (!IsAlive || !IsDowned) return;
            ReviveProgress = Mathf.Clamp01(ReviveProgress + deltaProgress);
            if (ReviveProgress >= 1f)
            {
                IsDowned = false;
                if (reviver != null && reviver.IsHumanPlayer)
                    ProgressionQuestSystem.RecordRevive();
                float prevH = Health;
                Health = 35f;
                OnEffectiveHealedForAssists(Mathf.Max(0f, Health - prevH));
                _downedByAttacker = null;
                DownedHealth = 100f;
                ReviveProgress = 0f;
                _knockGraceUntil = 0f;
                _burnTimer = 0f;
                _netBurning = false;
                if (_burnVfxRoot != null) _burnVfxRoot.SetActive(false);
                _frostTimer = 0f;
                _frostSlowRatio = 0f;
                if (_outlineSr != null) _outlineSr.color = _baseOutlineColor;
                if (_bodySr != null) _bodySr.color = _bodyRenderBaseColor;
                RefreshEquippedVisual();
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(0.35f, 0.95f, 0.55f), 10);
                if (IsHumanPlayer) SoundLibrary.Play2D("revive", 0.6f, 0.0f);
            }
        }

        public void RespawnAt(Vector2 pos, float dropDuration = 1.1f)
        {
            _lastRespawnUnscaledTime = Time.unscaledTime;
            CleanupDropState(forceNormalScale: true);
            IsAlive = true;
            IsDowned = false;
            Health = 100f;
            Shield = 0f;
            Overshield = 0f;
            OvershieldTimeLeft = 0f;
            DownedHealth = 100f;
            ReviveProgress = 0f;
            LastKiller = null;
            _lastDirectAttacker = null;
            _lastDirectDamageTime = -99f;
            _downedByAttacker = null;
            LastDamageEventTime = -99f;
            _knockGraceUntil = 0f;
            _burnTimer = 0f;
            _netBurning = false;
            if (_burnVfxRoot != null) _burnVfxRoot.SetActive(false);
            _frostTimer = 0f;
            _frostSlowRatio = 0f;
            _knockbackVel = Vector2.zero;
            _currentMoveVel = Vector2.zero;
            _hasServerVitals = false;
            _assistRecords.Clear();
            _visibilityInitialized = false;
            ResetKillstreakOnDeath();
            transform.position = pos;
            gameObject.SetActive(true);
            if (_bodySr != null) _bodySr.color = _bodyRenderBaseColor;
            if (_outlineSr != null) _outlineSr.color = _baseOutlineColor;
            Inventory.ClearAll();
            if (GameManager.Instance != null && (GameManager.Instance.IsFfaMode || GameManager.Instance.IsTdmMode))
            {
                Shield = 50f;
                Inventory.SetAmmoReserve(AmmoType.Light, 24);
                Inventory.SetAmmoReserve(AmmoType.Medium, 24);
                Inventory.SetAmmoReserve(AmmoType.Heavy, 8);
                Inventory.SetAmmoReserve(AmmoType.Shells, 8);
                Inventory.SetAmmoReserve(AmmoType.Explosive, 1);
                EquipFfaStarterWeapon();
            }
            RefreshEquippedVisual();
            if (!IsHumanPlayer && GameManager.Instance != null && GameManager.Instance.FogOfWar != null &&
                GameManager.Instance.LocalPlayer != null && !IsSameTeam(GameManager.Instance.LocalPlayer))
            {
                SetVisibleInFog(false);
            }
            if (Bot != null) Bot.ResetAfterRespawn();
            if (IsHumanPlayer && GameManager.Instance != null)
                GameManager.Instance.LocalRespawnSecondsLeft = 0f;
            StartDropIn(dropDuration);
        }

        public void ForceFinishFromTeamWipe(CharacterEntity killer, bool stormDeath)
        {
            if (!IsAlive || !IsDowned) return;
            Die(killer, stormDeath);
        }

        private IEnumerator HitFlashRoutine(bool hitShield, bool isStorm, bool hitOvershield)
        {
            if (_bodySr == null) yield break;
            Color flashCol = isStorm
                ? new Color(0.85f, 0.45f, 1f)
                : (hitOvershield ? new Color(0.92f, 0.58f, 1f) : (hitShield ? new Color(1.0f, 0.40f, 0.80f) : new Color(1f, 0.36f, 0.32f)));
            _bodySr.color = flashCol;
            yield return new WaitForSeconds(0.09f);
            if (_bodySr != null)
                _bodySr.color = _bodyRenderBaseColor;
            _hitFlashCoroutine = null;
        }

        private void Die(CharacterEntity killer, bool stormDeath)
        {
            if (!IsAlive) return;
            IsAlive = false;
            _burnTimer = 0f;
            _netBurning = false;
            if (_burnVfxRoot != null) _burnVfxRoot.SetActive(false);
            if (killer == this || (killer != null && IsSameTeam(killer)))
                killer = null;
            if (killer == null && stormDeath)
                killer = GetRecentZoneKiller(ZoneKillWindowSeconds);
            LastKiller = killer;
            ResetKillstreakOnDeath();
            CancelActiveAction();

            if (killer != null && killer != this)
                killer.OnScoredKill();

            // Assists: any other hostile attacker with unhealed damage within 90s
            float nowDie = Time.time;
            for (int i = 0; i < _assistRecords.Count; i++)
            {
                var rec = _assistRecords[i];
                if (rec.attacker == null || rec.attacker == this || rec.attacker == killer) continue;
                if (IsSameTeam(rec.attacker)) continue;
                if (rec.unhealedDamage <= 0.01f || (nowDie - rec.lastHitTime) > AssistWindowSeconds) continue;

                rec.attacker.OnScoredAssist();
                if (rec.attacker.IsHumanPlayer)
                    GameManager.Instance?.UI?.TriggerAssistBanner(PlayerName, rec.attacker.Assists, rec.attacker.LastFfaAssistCoinsEarned);
#if UNITY_RELAY_ENABLED
                else if (rec.attacker.IsRemoteHuman && NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance?.SendKillConfirmToClient(rec.attacker.NetworkOwnerClientId, PlayerName, rec.attacker.Assists, isAssist: true, -1);
#endif
            }
            _assistRecords.Clear();
            _lastDirectAttacker = null;
            _lastDirectDamageTime = -99f;
            _downedByAttacker = null;

#if UNITY_RELAY_ENABLED
            if (killer != null && killer != this && killer.IsRemoteHuman && NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                RelayMatchSync.Instance?.SendKillConfirmToClient(killer.NetworkOwnerClientId, PlayerName, killer.Kills, isAssist: false, killer.CurrentKillstreak);
#endif

            if (_isVisibleToLocalPlayer || IsHumanPlayer || (killer != null && killer.IsHumanPlayer))
            {
                bool isLocalKill = killer != null && killer.IsHumanPlayer && killer != this;
                int killerKillFx = (killer != null && killer != this && !stormDeath) ? killer._killFxIndex : 0;
                SpawnEliminationAnimation(transform.position, _baseBodyColor, isLocalKill, IsHumanPlayer, killerKillFx);
                if (isLocalKill)
                {
                    killer.GetComponent<PlayerController>()?.AddCameraShake(0.18f);
                    GameManager.Instance?.UI?.TriggerKillBanner(PlayerName, killer.Kills, killer.LastFfaKillCoinsEarned);
                }
                if (IsHumanPlayer)
                {
                    GetComponent<PlayerController>()?.AddCameraShake(0.42f);
                    string deathLabel = killer != null
                        ? (stormDeath ? $"{killer.PlayerName} (Zone)" : killer.PlayerName)
                        : "Sturm";
                    GameManager.Instance?.UI?.TriggerDeathBanner(deathLabel);
                }
            }

            bool isArenaRespawn = GameManager.Instance != null && (GameManager.Instance.IsFfaMode || GameManager.Instance.IsTdmMode);
            if (isArenaRespawn)
                Inventory.DropAmmoOnlyOnDeath(transform.position);
            else
                Inventory.DropAllOnDeath(transform.position);
            GameManager.Instance?.ReportElimination(this, killer, stormDeath);

            bool isOnlineSession = NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;
            if (!isArenaRespawn && !isOnlineSession && !IsHumanPlayer && (GameManager.Instance == null || GameManager.Instance.SelectedTeamMode == TeamMode.Solo))
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private static void SpawnEliminationAnimation(Vector2 pos, Color bodyColor, bool isLocalKill, bool isLocalDeath, int killFxIndex = 0)
        {
            Color ringCol = isLocalDeath ? new Color(1f, 0.22f, 0.20f)
                : (isLocalKill ? new Color(1f, 0.84f, 0.24f) : bodyColor);

            if (killFxIndex <= 0 || killFxIndex >= CosmeticShopSystem.KillFxOptions.Length)
            {
                Projectile.SpawnImpactSparks(pos, Vector2.up, ringCol, isLocalKill || isLocalDeath ? 18 : 12);
                EliminationRingAnim.Spawn(pos, ringCol, 0.5f, isLocalKill || isLocalDeath ? 3.8f : 2.6f, 0.38f);
                if (isLocalKill || isLocalDeath)
                    EliminationRingAnim.Spawn(pos, Color.white, 0.35f, 2.2f, 0.26f);
                return;
            }

            var opt = CosmeticShopSystem.KillFxOptions[killFxIndex];
            Color c1 = opt.primaryColor;
            Color c2 = opt.secondaryColor;

            switch (killFxIndex)
            {
                case 1: // Gold-Regen
                    EliminationRingAnim.Spawn(pos, c1, 0.5f, 3.8f, 0.42f);
                    for (int i = 0; i < 12; i++)
                    {
                        float ang = (i * 30f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                        var coin = QuickParticle.Rent(pos, Quaternion.identity, new Vector3(0.24f, 0.24f, 1f), ProceduralAssetFactory.CircleSprite, i % 2 == 0 ? c1 : c2, 26);
                        coin.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(3.2f, 6.8f);
                        coin.lifetime = Random.Range(0.32f, 0.52f);
                        coin.drag = 4.5f;
                    }
                    break;
                case 2: // Blitzschlag
                    EliminationRingAnim.Spawn(pos, c1, 0.55f, 4.0f, 0.34f);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + Random.Range(-22f, 22f)) * Mathf.Deg2Rad;
                        Projectile.SpawnLightningArc(pos, pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 2.4f, c1);
                    }
                    Projectile.SpawnImpactSparks(pos, Vector2.up, c2, 14);
                    break;
                case 3: // Seelen-Flammen
                    EliminationRingAnim.Spawn(pos, c1, 0.5f, 3.9f, 0.40f);
                    EliminationRingAnim.Spawn(pos, c2, 0.3f, 2.2f, 0.28f);
                    for (int i = 0; i < 14; i++)
                    {
                        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                        var fl = QuickParticle.Rent(pos, Quaternion.identity, new Vector3(0.34f, 0.34f, 1f), ProceduralAssetFactory.SoftGlowSprite, i % 2 == 0 ? c1 : c2, 25);
                        fl.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) + 0.45f) * Random.Range(2.4f, 5.5f);
                        fl.lifetime = Random.Range(0.28f, 0.48f);
                        fl.drag = 4f;
                    }
                    break;
                case 4: // Frost-Nova
                    EliminationRingAnim.Spawn(pos, c1, 0.6f, 4.2f, 0.42f);
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * 45f * Mathf.Deg2Rad;
                        var ice = QuickParticle.Rent(pos, Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 45f), new Vector3(0.22f, 0.22f, 1f), ProceduralAssetFactory.SquareSprite, i % 2 == 0 ? c1 : c2, 26);
                        ice.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 5.8f;
                        ice.angularVelocity = 240f;
                        ice.lifetime = 0.38f;
                        ice.drag = 5.5f;
                    }
                    break;
                case 5: // Pixel-Konfetti
                    EliminationRingAnim.Spawn(pos, c1, 0.45f, 3.4f, 0.36f);
                    for (int i = 0; i < 16; i++)
                    {
                        float ang = (i * 22.5f + Random.Range(-8f, 8f)) * Mathf.Deg2Rad;
                        Color pc = Color.HSVToRGB((i / 16f), 0.92f, 1f);
                        var cf = QuickParticle.Rent(pos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), new Vector3(0.18f, 0.12f, 1f), ProceduralAssetFactory.SquareSprite, pc, 26);
                        cf.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(3.2f, 7.6f);
                        cf.angularVelocity = Random.Range(-380f, 380f);
                        cf.lifetime = Random.Range(0.35f, 0.58f);
                        cf.drag = 4.2f;
                    }
                    break;
                case 6: // Gift-Wolke
                    EliminationRingAnim.Spawn(pos, c1, 0.55f, 4.0f, 0.46f);
                    for (int i = 0; i < 10; i++)
                    {
                        float ang = i * 36f * Mathf.Deg2Rad;
                        var sm = QuickParticle.Rent(pos, Quaternion.identity, new Vector3(0.55f, 0.55f, 1f), ProceduralAssetFactory.SoftGlowSprite, new Color(c1.r, c1.g, c1.b, 0.72f), 25);
                        sm.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(1.8f, 3.8f);
                        sm.lifetime = 0.55f;
                        sm.drag = 4.5f;
                    }
                    break;
                case 7: // Cyber-Glitch
                    EliminationRingAnim.Spawn(pos, c1, 0.5f, 3.9f, 0.30f);
                    EliminationRingAnim.Spawn(pos, c2, 0.3f, 2.8f, 0.38f);
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 off = new Vector2(Random.Range(-0.85f, 0.85f), Random.Range(-0.85f, 0.85f));
                        var gl = QuickParticle.Rent(pos + off, Quaternion.identity, new Vector3(Random.Range(0.16f, 0.34f), Random.Range(0.08f, 0.18f), 1f), ProceduralAssetFactory.SquareSprite, i % 2 == 0 ? c1 : c2, 27);
                        gl.velocity = off.normalized * Random.Range(2f, 5.2f);
                        gl.lifetime = Random.Range(0.20f, 0.36f);
                        gl.drag = 6f;
                    }
                    break;
                case 8: // Blut-Vortex
                    EliminationRingAnim.Spawn(pos, c1, 0.6f, 4.2f, 0.42f);
                    EliminationRingAnim.Spawn(pos, c2, 0.35f, 2.5f, 0.30f);
                    Projectile.SpawnImpactSparks(pos, Vector2.up, c1, 16);
                    break;
                case 9: // Schwarzes Loch
                    EliminationRingAnim.Spawn(pos, c1, 0.8f, 4.4f, 0.48f);
                    EliminationRingAnim.Spawn(pos, new Color(0.06f, 0.03f, 0.10f), 1.6f, 0.15f, 0.44f);
                    for (int i = 0; i < 10; i++)
                    {
                        float ang = i * 36f * Mathf.Deg2Rad;
                        Vector2 spawnAt = pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.45f;
                        var orb = QuickParticle.Rent(spawnAt, Quaternion.identity, new Vector3(0.22f, 0.22f, 1f), ProceduralAssetFactory.CircleSprite, i % 2 == 0 ? c1 : Color.white, 26);
                        orb.velocity = (pos - spawnAt).normalized * 3.8f;
                        orb.lifetime = 0.38f;
                        orb.drag = 1.5f;
                    }
                    break;
                case 10: // Sternen-Supernova
                    EliminationRingAnim.Spawn(pos, c1, 0.65f, 4.8f, 0.46f);
                    EliminationRingAnim.Spawn(pos, c2, 0.45f, 3.4f, 0.36f);
                    EliminationRingAnim.Spawn(pos, Color.white, 0.3f, 2.2f, 0.24f);
                    for (int i = 0; i < 14; i++)
                    {
                        float ang = (i * (360f / 14f)) * Mathf.Deg2Rad;
                        Color sc = i % 3 == 0 ? Color.white : (i % 2 == 0 ? c1 : c2);
                        var st = QuickParticle.Rent(pos, Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg), new Vector3(0.45f, 0.16f, 1f), ProceduralAssetFactory.SparkSprite, sc, 27);
                        st.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(4.8f, 8.6f);
                        st.lifetime = Random.Range(0.26f, 0.44f);
                        st.drag = 5.5f;
                    }
                    break;
            }
        }

        private static void SpawnRunTrailParticle(int trailIdx, Vector2 pos, Vector2 moveDir)
        {
            if (trailIdx <= 0 || trailIdx >= CosmeticShopSystem.RunTrailOptions.Length) return;
            var opt = CosmeticShopSystem.RunTrailOptions[trailIdx];
            Vector2 back = -moveDir.normalized;
            Vector2 perp = new Vector2(-back.y, back.x);
            Vector2 spawnPos = pos + back * 0.32f + perp * Random.Range(-0.18f, 0.18f);

            Color c = opt.primaryColor;
            Sprite sp = ProceduralAssetFactory.SoftGlowSprite;
            Vector3 scale = new Vector3(0.32f, 0.32f, 1f);
            float life = 0.28f;
            float angVel = 0f;

            switch (trailIdx)
            {
                case 2: // Eis-Kristalle
                case 9: // Matrix-Code
                    sp = ProceduralAssetFactory.SquareSprite;
                    scale = new Vector3(0.14f, 0.14f, 1f);
                    angVel = trailIdx == 2 ? 180f : 0f;
                    c = Random.value < 0.5f ? opt.primaryColor : opt.secondaryColor;
                    break;
                case 5: // Goldstaub
                    sp = ProceduralAssetFactory.CircleSprite;
                    scale = new Vector3(0.14f, 0.14f, 1f);
                    c = Random.value < 0.5f ? opt.primaryColor : opt.secondaryColor;
                    break;
                case 6: // Sakura-Blüten
                    sp = ProceduralAssetFactory.CircleSprite;
                    scale = new Vector3(0.16f, 0.11f, 1f);
                    life = 0.38f;
                    angVel = 140f;
                    c = Random.value < 0.7f ? opt.primaryColor : opt.secondaryColor;
                    break;
                case 7: // Schatten-Nebel
                    scale = new Vector3(0.46f, 0.46f, 1f);
                    c = new Color(opt.primaryColor.r, opt.primaryColor.g, opt.primaryColor.b, 0.65f);
                    life = 0.34f;
                    break;
                case 8: // Blitz-Funken
                    sp = ProceduralAssetFactory.SparkSprite;
                    scale = new Vector3(0.36f, 0.18f, 1f);
                    c = Random.value < 0.6f ? opt.primaryColor : opt.secondaryColor;
                    life = 0.18f;
                    break;
                case 10: // Regenbogen-Prisma
                    c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.9f, 1f), 0.92f, 1f);
                    scale = new Vector3(0.34f, 0.34f, 1f);
                    life = 0.34f;
                    break;
            }

            var fx = QuickParticle.Rent(spawnPos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), scale, sp, c, 6);
            fx.velocity = back * Random.Range(0.4f, 1.4f) + perp * Random.Range(-0.5f, 0.5f);
            fx.angularVelocity = angVel;
            fx.lifetime = life;
            fx.drag = 5f;
        }

        private static void SpawnDashBurstVfx(int dashIdx, Vector2 pos, Vector2 dashDir)
        {
            if (dashIdx <= 0 || dashIdx >= CosmeticShopSystem.DashTrailOptions.Length)
            {
                Projectile.SpawnImpactSparks(pos, -dashDir, new Color(0.85f, 0.92f, 1f), 7);
                return;
            }

            var opt = CosmeticShopSystem.DashTrailOptions[dashIdx];
            if (dashIdx == 3) // Blitz-Warp
                Projectile.SpawnLightningArc(pos, pos + dashDir.normalized * 2.4f, opt.primaryColor);
            else if (dashIdx == 9 || dashIdx == 10) // Void-Riss / Sternen-Warp
                EliminationRingAnim.Spawn(pos, opt.primaryColor, 0.35f, 1.65f, 0.26f);

            for (int i = 0; i < 8; i++)
            {
                float spread = Random.Range(-55f, 55f);
                Vector2 vDir = (Quaternion.Euler(0f, 0f, spread) * -dashDir.normalized).normalized;
                Sprite sp = (dashIdx == 4 || dashIdx == 7) ? ProceduralAssetFactory.SquareSprite : ProceduralAssetFactory.SparkSprite;
                Color col = i % 2 == 0 ? opt.primaryColor : opt.secondaryColor;
                var fx = QuickParticle.Rent(pos, Quaternion.Euler(0f, 0f, Mathf.Atan2(vDir.y, vDir.x) * Mathf.Rad2Deg),
                    new Vector3(0.45f, 0.22f, 1f), sp, col, 18);
                fx.velocity = vDir * Random.Range(3.8f, 8.2f);
                fx.lifetime = Random.Range(0.16f, 0.28f);
                fx.drag = 8f;
            }
        }

        private static void SpawnDashTrailStepVfx(int dashIdx, Vector2 pos, Vector2 dashDir)
        {
            if (dashIdx <= 0 || dashIdx >= CosmeticShopSystem.DashTrailOptions.Length) return;
            var opt = CosmeticShopSystem.DashTrailOptions[dashIdx];
            bool isAfterimage = dashIdx == 1 || dashIdx == 6 || dashIdx == 7 || dashIdx == 9;
            Sprite sp = isAfterimage ? ProceduralAssetFactory.CircleSprite : ProceduralAssetFactory.SoftGlowSprite;
            Vector3 sc = isAfterimage ? new Vector3(0.76f, 0.76f, 1f) : new Vector3(0.54f, 0.54f, 1f);
            Color col = new Color(opt.primaryColor.r, opt.primaryColor.g, opt.primaryColor.b, isAfterimage ? 0.52f : 0.75f);
            var fx = QuickParticle.Rent(pos, Quaternion.identity, sc, sp, col, 7);
            fx.velocity = -dashDir.normalized * 1.2f;
            fx.lifetime = 0.22f;
            fx.drag = 6f;
        }

        public void SetVisibleInFog(bool visible)
        {
            if (_visibilityInitialized && _isVisibleToLocalPlayer == visible && _lastVisDropState == IsDropping)
            {
                if (_overshieldAuraSr != null)
                {
                    bool wantAura = visible && Overshield > 0f && !IsDropping;
                    if (_overshieldAuraSr.enabled != wantAura) _overshieldAuraSr.enabled = wantAura;
                }
                return;
            }

            _visibilityInitialized = true;
            _lastVisDropState = IsDropping;
            _isVisibleToLocalPlayer = visible;
            if (_bodySr != null) _bodySr.enabled = visible;
            if (_outlineSr != null) _outlineSr.enabled = visible;
            if (_shadowSr != null) _shadowSr.enabled = visible && !IsDropping;
            if (_dropShadowRingSr != null) _dropShadowRingSr.enabled = (visible || IsHumanPlayer) && IsDropping;
            if (_dropRopeLr != null) _dropRopeLr.enabled = (visible || IsHumanPlayer) && IsDropping;
            if (_dropRope != null)
            {
                bool showRope = (visible || IsHumanPlayer) && IsDropping;
                var ropeSrs = _dropRope.GetComponentsInChildren<SpriteRenderer>(true);
                for (int r = 0; r < ropeSrs.Length; r++)
                {
                    if (ropeSrs[r] != null) ropeSrs[r].enabled = showRope;
                }
            }
            if (_overshieldAuraSr != null) _overshieldAuraSr.enabled = visible && Overshield > 0f && !IsDropping;
            if (_handLeftSr != null) _handLeftSr.enabled = visible;
            if (_handRightSr != null) _handRightSr.enabled = visible;
            for (int i = 0; i < _accessorySrs.Count; i++)
            {
                if (_accessorySrs[i] != null)
                    _accessorySrs[i].enabled = visible;
            }
            if (_weaponSr != null)
                _weaponSr.enabled = visible && !IsDowned && (!Inventory.ActiveSlot.IsEmpty || _netHealing || !string.IsNullOrEmpty(_lastRemoteWeaponId));
            if (_burnVfxRoot != null && !visible && !IsHumanPlayer)
                _burnVfxRoot.SetActive(false);

            if (visible && _weaponPivot != null && AimDirection.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
                _weaponPivot.rotation = Quaternion.Euler(0, 0, angle);
                if (_weaponSr != null) _weaponSr.flipY = AimDirection.x < -0.05f;
            }
        }

        public void SetRemoteWeaponVisual(string weaponId)
        {
            if (IsHumanPlayer || weaponId == _lastRemoteWeaponId) return;
            _lastRemoteWeaponId = weaponId;
            if (string.IsNullOrEmpty(weaponId))
            {
                _remoteShieldWeaponId = null;
                _remoteShieldPoolHp = 0f;
                if (_weaponSr != null && !_netHealing) _weaponSr.enabled = false;
                return;
            }
            if (!_netHealing && !IsDowned)
            {
                var wDef = WeaponDatabase.Instance.GetWeapon(weaponId);
                if (wDef != null) ApplyWeaponSpriteVisual(wDef);
            }
        }

        public void ApplyNetworkVitals(float hp, float shield, float overshield, bool isDowned, string weaponId, int kills, bool serverDamagePulse = false, int assists = -1)
        {
            if (kills > Kills) Kills = kills;
            if (assists > Assists) Assists = assists;
            if (GameManager.Instance != null && GameManager.Instance.IsGunGameMode)
                GunGameTier = Mathf.Clamp(Kills, 0, GameManager.GunGameLadder.Length - 1);

            if (hp < 0f)
            {
                if (Time.unscaledTime - _lastRespawnUnscaledTime < 0.85f)
                    return;

                if (IsAlive)
                {
                    if (_isVisibleToLocalPlayer || IsHumanPlayer)
                        SpawnEliminationAnimation(transform.position, _baseBodyColor, false, IsHumanPlayer);
                    if (IsHumanPlayer)
                        GetComponent<PlayerController>()?.AddCameraShake(0.42f);
                    IsAlive = false;
                    IsDowned = false;
                    _burnTimer = 0f;
                    _netBurning = false;
                    if (_burnVfxRoot != null) _burnVfxRoot.SetActive(false);
                    _netReloading = false;
                    _netHealing = false;
                    _hasServerVitals = false;
                    ResetKillstreakOnDeath();
                    CancelActiveAction();
                    CleanupDropState(forceNormalScale: true);
                    gameObject.SetActive(false);
                }
                return;
            }

            if (!IsAlive)
            {
                // Combatant respawned in Duo/Trio/Squad/FFA
                IsAlive = true;
                IsDowned = false;
                ReviveProgress = 0f;
                DownedHealth = 100f;
                _hasServerVitals = false;
                if (_dropInCoroutine == null)
                    CleanupDropState(forceNormalScale: true);
                gameObject.SetActive(true);
                if (_bodySr != null) _bodySr.color = _bodyRenderBaseColor;
                if (_outlineSr != null) _outlineSr.color = _baseOutlineColor;
            }

            if (isDowned && !IsDowned)
            {
                EnterDownedState(null);
            }
            else if (!isDowned && IsDowned)
            {
                IsDowned = false;
                DownedHealth = 100f;
                ReviveProgress = 0f;
                if (_bodySr != null) _bodySr.color = _bodyRenderBaseColor;
                RefreshEquippedVisual();
            }

            bool inHealGrace = IsHumanPlayer && Time.unscaledTime < _clientHealGraceUntil && !serverDamagePulse;
            if (inHealGrace && !isDowned && hp <= Health + 0.05f && shield <= Shield + 0.05f && overshield <= Overshield + 0.05f)
            {
                _lastServerHp = hp;
                _lastServerShield = shield;
                _lastServerOv = overshield;
                _hasServerVitals = true;
                return;
            }

            float prevHp = isDowned ? DownedHealth : Health;
            float prevShield = Shield;
            float prevOv = Overshield;
            float cmpHp = _hasServerVitals ? _lastServerHp : prevHp;
            float cmpSh = _hasServerVitals ? _lastServerShield : prevShield;
            float cmpOv = _hasServerVitals ? _lastServerOv : prevOv;

            bool hpDmg = hp < cmpHp - 0.5f;
            bool shDmg = shield < cmpSh - 0.5f;
            bool ovDmg = serverDamagePulse && overshield < cmpOv - 0.5f;
            bool shieldDmg = shDmg || ovDmg;
            bool tookDamage = hpDmg || shDmg || ovDmg;
            float dmgAmount = Mathf.Max(0f, cmpHp - hp) + Mathf.Max(0f, cmpSh - shield) + (ovDmg ? Mathf.Max(0f, cmpOv - overshield) : 0f);

            if (isDowned)
            {
                Health = 0f;
                DownedHealth = Mathf.Clamp(hp, 0f, 100f);
            }
            else
            {
                Health = Mathf.Clamp(hp, 0f, MaxHealth);
            }
            Shield = Mathf.Clamp(shield, 0f, MaxShield);
            Overshield = Mathf.Clamp(overshield, 0f, MaxOvershield);
            if (Overshield > 0.1f && OvershieldTimeLeft <= 0.05f)
                OvershieldTimeLeft = 10f;
            else if (Overshield <= 0.05f)
                OvershieldTimeLeft = 0f;

            _lastServerHp = hp;
            _lastServerShield = shield;
            _lastServerOv = overshield;
            _hasServerVitals = true;

            if (tookDamage && (_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping)
            {
                _lastHurtHudTime = Time.time;
                if (_hitFlashCoroutine != null) StopCoroutine(_hitFlashCoroutine);
                _hitFlashCoroutine = StartCoroutine(HitFlashRoutine(shieldDmg && !hpDmg, false, ovDmg));
                if (IsHumanPlayer)
                {
                    bool fireHurt = IsBurning && (hpDmg || shDmg);
                    SoundLibrary.Play2D("hurt_player", fireHurt ? 0.44f : 0.58f, 0.06f);
                    GetComponent<PlayerController>()?.AddCameraShake(fireHurt ? 0.08f : Mathf.Clamp(dmgAmount * 0.008f, 0.12f, 0.42f));
                    GameManager.Instance?.UI?.TriggerPlayerDamageFeedback(dmgAmount, false, shieldDmg, fireHurt);
                }
            }

            if (!IsHumanPlayer && weaponId != _lastRemoteWeaponId)
            {
                _lastRemoteWeaponId = weaponId;
                if (string.IsNullOrEmpty(weaponId))
                {
                    _remoteShieldWeaponId = null;
                    _remoteShieldPoolHp = 0f;
                    if (_weaponSr != null && !_netHealing) _weaponSr.enabled = false;
                }
                else if (!_netHealing && !IsDowned)
                {
                    var wDef = WeaponDatabase.Instance.GetWeapon(weaponId);
                    if (wDef != null) ApplyWeaponSpriteVisual(wDef);
                }
            }
        }

        public void PlayLocalSound(string key)
        {
            if (!IsHumanPlayer) return;
            SoundLibrary.Play2D(key, 0.6f, 0.04f);
        }
    }

    /// <summary>
    /// Crisp world-space floating damage number popup for hit feedback.
    /// </summary>
    public class FloatingDamagePopup : MonoBehaviour
    {
        private TextMesh _tm;
        private float _age;
        private const float Lifetime = 0.62f;
        private Vector3 _vel;
        private Color _baseColor;

        public static void SpawnForTarget(CharacterEntity target, Vector2 pos, int damageValue, Color color, bool emphasized)
        {
            if (damageValue <= 0) return;
            if (target != null && !target.IsHumanPlayer)
            {
                var gm = GameManager.Instance;
                var viewer = gm != null ? gm.LocalPlayer : null;
                if (viewer == null || !target.IsSameTeam(viewer))
                {
                    if (!target.IsVisibleToLocalPlayer) return;
                    if (viewer != null && target.IsHiddenInBush(viewer.transform.position)) return;
                }
            }
            Spawn(pos, damageValue, color, emphasized);
        }

        public static void Spawn(Vector2 pos, int damageValue, Color color, bool emphasized)
        {
            if (damageValue <= 0) return;
            GameObject go = new GameObject("DmgPopup");
            go.transform.position = new Vector3(pos.x, pos.y, -0.5f);

            var tm = go.AddComponent<TextMesh>();
            tm.text = damageValue.ToString();
            tm.fontSize = emphasized ? 40 : 32;
            tm.characterSize = emphasized ? 0.14f : 0.115f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 50;

            var p = go.AddComponent<FloatingDamagePopup>();
            p._tm = tm;
            p._baseColor = color;
            p._vel = new Vector3(Random.Range(-0.45f, 0.45f), 2.1f, 0f);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += _vel * Time.deltaTime;
            _vel.y = Mathf.Lerp(_vel.y, 0.35f, Time.deltaTime * 5f);
            if (_tm != null)
            {
                Color c = _baseColor;
                c.a = Mathf.Clamp01(1f - (_age / Lifetime) * (_age / Lifetime));
                _tm.color = c;
            }
        }
    }

    public class EliminationRingAnim : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Color _baseColor;
        private float _startScale;
        private float _endScale;
        private float _duration;
        private float _age;

        public static void Spawn(Vector2 pos, Color color, float startScale, float endScale, float duration)
        {
            GameObject go = new GameObject("EliminationRing");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(startScale, startScale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            sr.color = color;
            sr.sortingOrder = 26;

            var anim = go.AddComponent<EliminationRingAnim>();
            anim._sr = sr;
            anim._baseColor = color;
            anim._startScale = startScale;
            anim._endScale = endScale;
            anim._duration = duration;
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_age / _duration);
            float ease = 1f - Mathf.Pow(1f - t, 2.4f);
            float s = Mathf.Lerp(_startScale, _endScale, ease);
            transform.localScale = new Vector3(s, s, 1f);
            if (_sr != null)
            {
                Color c = _baseColor;
                c.a = 1f - t;
                _sr.color = c;
            }
            if (t >= 1f) Destroy(gameObject);
        }
    }

    public class DropRopeDetachAnim : MonoBehaviour
    {
        private Vector3[] _startNodes;
        private Vector3[] _targetNodes;
        private Vector3 _hookStartPos;
        private Vector3 _hookTargetPos;
        private Transform _hookTf;
        private LineRenderer _lr;
        private float _age;
        private SpriteRenderer[] _srs;
        private Color[] _baseColors;
        private float _coilDir;
        private const float FallDuration = 0.52f;
        private const float FadeDuration = 1.65f;

        public void Initialize(Vector3[] currentNodes, Vector3 groundPos)
        {
            _lr = GetComponent<LineRenderer>();
            int n = (currentNodes != null && currentNodes.Length >= 2) ? currentNodes.Length : 12;
            _startNodes = new Vector3[n];
            _targetNodes = new Vector3[n];
            _coilDir = Random.value < 0.5f ? -1f : 1f;

            for (int i = 0; i < n; i++)
            {
                float f = i / (float)(n - 1);
                _startNodes[i] = (currentNodes != null && i < currentNodes.Length)
                    ? currentNodes[i]
                    : groundPos + new Vector3(0f, f * 5.2f, 0f);

                // Realistic slack S-coil & whip landing layout on the ground
                float coilAng = f * 3.8f * _coilDir;
                float radial = Mathf.Lerp(0.12f, 2.35f, f);
                Vector3 groundOff = new Vector3(
                    _coilDir * radial * 0.85f + Mathf.Sin(coilAng) * 0.48f * f,
                    Mathf.Cos(coilAng) * 0.34f * f - 0.08f,
                    0f);
                _targetNodes[i] = groundPos + groundOff;
            }

            if (transform.childCount > 0)
            {
                _hookTf = transform.GetChild(0);
                _hookStartPos = _hookTf.position;
                _hookTargetPos = _targetNodes[0] + new Vector3(_coilDir * 0.16f, -0.04f, 0f);
            }

            if (_lr != null) _lr.sortingOrder = 5;
            _srs = GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_srs.Length];
            for (int i = 0; i < _srs.Length; i++)
            {
                _baseColors[i] = _srs[i].color;
                _srs[i].sortingOrder = 6 + i;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age < FallDuration)
            {
                float t = Mathf.Clamp01(_age / FallDuration);
                float fallEase = t * t;
                float whipWave = Mathf.Sin(t * Mathf.PI) * 0.32f * _coilDir;
                if (_lr != null && _startNodes != null)
                {
                    for (int i = 0; i < _startNodes.Length; i++)
                    {
                        float f = i / (float)(_startNodes.Length - 1);
                        // Tip whips later than the detached harness end
                        float localT = Mathf.Clamp01(fallEase * Mathf.Lerp(1.18f, 0.86f, f));
                        Vector3 p = Vector3.Lerp(_startNodes[i], _targetNodes[i], localT);
                        p.x += whipWave * Mathf.Sin(f * Mathf.PI);
                        p.y += Mathf.Sin(localT * Mathf.PI) * 0.22f * f;
                        _lr.SetPosition(i, p);
                    }
                }
                if (_hookTf != null)
                {
                    _hookTf.position = Vector3.Lerp(_hookStartPos, _hookTargetPos, fallEase);
                    _hookTf.Rotate(0f, 0f, _coilDir * 240f * Time.deltaTime);
                }
            }
            else
            {
                float fadeT = Mathf.Clamp01((_age - FallDuration) / FadeDuration);
                if (_lr != null && _targetNodes != null)
                {
                    for (int i = 0; i < _targetNodes.Length; i++)
                        _lr.SetPosition(i, _targetNodes[i]);
                    float a = 1f - fadeT;
                    _lr.startColor = new Color(0.84f, 0.70f, 0.44f, a * 0.90f);
                    _lr.endColor = new Color(0.46f, 0.36f, 0.24f, a * 0.35f);
                }
                if (_hookTf != null)
                    _hookTf.position = _hookTargetPos;
                for (int i = 0; i < _srs.Length; i++)
                {
                    if (_srs[i] == null) continue;
                    Color c = _baseColors[i];
                    c.a = _baseColors[i].a * (1f - fadeT);
                    _srs[i].color = c;
                }
                if (fadeT >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
