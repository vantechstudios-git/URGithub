using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int TotalMatchPlayers = 72;
        public const int FfaMatchPlayers = 24;
        public const int TdmMatchPlayers = 24;
        public const int TdmKillTarget = 140;
        public const int DominationScoreTarget = 200;
        public const float DominationZoneRadius = 5.0f;

        public struct SquadPing
        {
            public Vector2 position;
            public string label;
            public Color color;
            public float expiresAt;
            public int teamId;
        }

        public struct DominationZoneState
        {
            public string label;
            public Vector2 position;
            public int ownerTeam;      // -1 neutral, 0 Blau, 1 Rot
            public int capturingTeam;  // -1 none, 0 Blau, 1 Rot
            public float progress;     // 0..1
            public bool contested;
        }

        public static readonly string[] GunGameLadder =
        {
            "pistol_p9",
            "pistol_akimbo",
            "hpistol_revolver",
            "hpistol_magnum",
            "apistol_g18",
            "smg_vector",
            "smg_mp45",
            "shotgun_pump",
            "shotgun_combat",
            "ar_m4a1",
            "ar_ak74",
            "single_fal",
            "dmr_mk14",
            "lmg_m249",
            "sniper_awp",
            "gl_thumper",
            "melee_katana",
            "melee_knife"
        };

        public static string GetGunGameWeaponId(int tier)
        {
            return GunGameLadder[Mathf.Clamp(tier, 0, GunGameLadder.Length - 1)];
        }

        public static MatchModeType DeriveMatchMode(bool isFfa, int tdmTeams, bool isDomination)
        {
            if (isDomination) return MatchModeType.Domination;
            if (tdmTeams == 2) return MatchModeType.Tdm2;
            if (tdmTeams == 4) return MatchModeType.Tdm4;
            if (isFfa) return MatchModeType.FfaEndless;
            return MatchModeType.Royale;
        }

        public static string GetMatchModeDisplayName(MatchModeType mode, TeamMode teamMode = TeamMode.Solo)
        {
            return mode switch
            {
                MatchModeType.EndlessRoyale => "Endlos-Royale",
                MatchModeType.FfaEndless => "FFA Endlos",
                MatchModeType.Ffa100 => "FFA 100 Kills",
                MatchModeType.Ffa300 => "FFA 300 Kills",
                MatchModeType.GunGame => "Gungame",
                MatchModeType.Tdm2 => "TDM (2 Teams)",
                MatchModeType.Tdm4 => "TDM (4 Teams)",
                MatchModeType.Domination => "Zonenkontrolle (A/B/C)",
                _ => teamMode.ToString()
            };
        }

        public GameState State { get; private set; } = GameState.Lobby;
        public bool IsLobbyDemo { get; private set; }
        public bool IsShootingRange { get; private set; }
        public MatchModeType SelectedMatchMode { get; private set; } = MatchModeType.Royale;
        public MatchModeType CurrentMatchMode { get; private set; } = MatchModeType.Royale;
        public bool IsFfaMode { get; private set; }
        public bool SelectedFfaMode { get; private set; }
        public bool IsGunGameMode { get; private set; }
        public int FfaKillTarget { get; private set; }
        public bool IsEndlessRoyaleMode { get; private set; }
        public int EndlessRoundCount { get; private set; }
        public int TdmTeamCount { get; private set; }
        public int SelectedTdmTeamCount { get; private set; }
        public bool IsDominationMode { get; private set; }
        public bool SelectedDominationMode { get; private set; }
        public bool IsTdmMode => TdmTeamCount > 0;
        public int TdmVictoryTarget => IsDominationMode ? DominationScoreTarget : TdmKillTarget;
        public int[] TdmTeamKills { get; } = new int[4];
        public float[] TdmTeamUavUntil { get; } = new float[4];
        public DominationZoneState[] DominationZones { get; } = new DominationZoneState[3];
        public Transform MatchRoot => _matchRoot;

        private readonly SpriteRenderer[] _domFloorSr = new SpriteRenderer[3];
        private readonly SpriteRenderer[] _domRingSr = new SpriteRenderer[3];
        private readonly SpriteRenderer[] _domProgSr = new SpriteRenderer[3];
        private readonly TextMesh[] _domLabelTm = new TextMesh[3];
        private float _domScoreTickTimer;
        private float _domNetSyncTimer;

        public bool IsTdmTeamUavActive(int teamId) =>
            IsTdmMode && teamId >= 0 && teamId < TdmTeamUavUntil.Length && Time.time < TdmTeamUavUntil[teamId];

        public float GetTdmTeamUavRemaining(int teamId) =>
            IsTdmTeamUavActive(teamId) ? Mathf.Max(0f, TdmTeamUavUntil[teamId] - Time.time) : 0f;

        public void SetTdmTeamUav(int teamId, float duration)
        {
            if (teamId < 0 || teamId >= TdmTeamUavUntil.Length) return;
            TdmTeamUavUntil[teamId] = Mathf.Max(TdmTeamUavUntil[teamId], Time.time + duration);
        }

        public static Color GetTdmTeamColor(int teamId)
        {
            return teamId switch
            {
                0 => new Color(0.22f, 0.58f, 0.98f), // Blau
                1 => new Color(0.94f, 0.24f, 0.24f), // Rot
                2 => new Color(0.22f, 0.84f, 0.44f), // Grün
                _ => new Color(0.98f, 0.78f, 0.18f)  // Gold
            };
        }

        public static string GetTdmTeamName(int teamId)
        {
            return teamId switch
            {
                0 => "Team Blau",
                1 => "Team Rot",
                2 => "Team Grün",
                _ => "Team Gold"
            };
        }
        public ProceduralMapGenerator MapGenerator { get; private set; }
        public StormZoneController StormZone { get; private set; }
        public FogOfWarController FogOfWar { get; private set; }
        public CircleRoyaleUI UI { get; private set; }
        public NetworkSessionManager NetSession { get; private set; }
        public LagCompensationSystem LagComp { get; private set; }
        public MusicManager Music { get; private set; }

        public CharacterEntity LocalPlayer { get; private set; }
        public CharacterEntity SpectateTarget { get; set; }
        public List<CharacterEntity> AllCombatants { get; } = new List<CharacterEntity>();
        public List<LootChest> ActiveSupplyDrops { get; } = new List<LootChest>();
        public List<SquadPing> ActiveSquadPings { get; } = new List<SquadPing>();
        public int AliveCount { get; private set; }
        public int AliveTeamsCount { get; private set; }

        public void RecountAlive()
        {
            int players = 0;
            var teams = new HashSet<int>();
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c != null && c.IsAlive)
                {
                    players++;
                    teams.Add(c.TeamId);
                }
            }
            AliveCount = players;
            AliveTeamsCount = teams.Count;
        }
        public float LocalRespawnSecondsLeft { get; set; }

        private Transform _matchRoot;
        private float _matchStartTime;
        private float _nextSupplyDropTimer;
        private float _ffaLootCheckTimer;
        private float _arenaLootRefreshTimer = 60f;
        private float _lastTdmFlipAnnounceTime = -99f;
        private readonly int[] _tdmActiveBaseIndex = { 0, 1, 2, 3 };
        private bool _localEndScreenShown;
        private readonly Dictionary<AugmentId, int> _endlessSavedAugments = new Dictionary<AugmentId, int>();
        private int _endlessSavedPendingAugments;
        private readonly Dictionary<ulong, Dictionary<AugmentId, int>> _endlessSavedRemoteAugments = new Dictionary<ulong, Dictionary<AugmentId, int>>();
        private Coroutine _endlessNextRoundCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            GameObject root = new GameObject("CircleRoyale_Bootstrap");
            root.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Enforce 80 FPS cap (disable VSync so targetFrameRate is respected)
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 80;
            Physics2D.autoSyncTransforms = false;

            SetupCamera();
            MapGenerator = gameObject.AddComponent<ProceduralMapGenerator>();
            StormZone = gameObject.AddComponent<StormZoneController>();
            FogOfWar = gameObject.AddComponent<FogOfWarController>();
            NetSession = gameObject.AddComponent<NetworkSessionManager>();
            LagComp = gameObject.AddComponent<LagCompensationSystem>();
            Music = gameObject.AddComponent<MusicManager>();
            UI = gameObject.AddComponent<CircleRoyaleUI>();
            UI.Initialize();

            // Pre-initialize database & audio clips so combat never stutters on first hit
            _ = WeaponDatabase.Instance;
            SoundLibrary.PrewarmAll();
            State = GameState.Lobby;
            StartLobbyDemo();
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            if (FindFirstObjectByType<AudioListener>(FindObjectsInactive.Exclude) == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }
            AudioListener.pause = false;
            if (AudioListener.volume < 0.05f) AudioListener.volume = 1f;

            cam.orthographic = true;
            cam.orthographicSize = 11.5f;
            cam.backgroundColor = new Color(0.14f, 0.17f, 0.14f);
            cam.transform.position = new Vector3(0f, 0f, -15f);
        }

        public BotDifficulty SelectedDifficulty { get; private set; } = BotDifficulty.Normal;
        public TeamMode SelectedTeamMode { get; private set; } = TeamMode.Solo;

        public void ReturnToLobby(bool disconnectIfClient = false)
        {
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            if (_endlessNextRoundCoroutine != null)
            {
                StopCoroutine(_endlessNextRoundCoroutine);
                _endlessNextRoundCoroutine = null;
            }
#if UNITY_RELAY_ENABLED
            if (!IsLobbyDemo && !IsShootingRange && State != GameState.Lobby)
            {
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance?.BroadcastReturnToLobby();
            }
#endif
            if (disconnectIfClient && NetSession != null && NetSession.Role == NetSessionRole.Client)
                NetSession.Disconnect();

            if (IsFfaMode && State == GameState.Playing)
            {
                int myKills = LocalPlayer != null ? LocalPlayer.Kills : 0;
                if (CosmeticShopSystem.HasCommittedBet)
                {
                    int better = 0;
                    for (int i = 0; i < AllCombatants.Count; i++)
                    {
                        var c = AllCombatants[i];
                        if (c != null && c != LocalPlayer && c.Kills > myKills) better++;
                    }
                    CosmeticShopSystem.SettleFfaBetOnExit(myKills, 1 + better);
                }
                if (myKills >= 3 || (Time.time - _matchStartTime) >= 90f)
                    ProgressionQuestSystem.RecordMatchFinished(false, false);
            }

            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            CleanupMatchObjects();
            IsFfaMode = false;
            IsGunGameMode = false;
            FfaKillTarget = 0;
            IsEndlessRoyaleMode = false;
            EndlessRoundCount = 0;
            CurrentMatchMode = MatchModeType.Royale;
            _endlessSavedAugments.Clear();
            _endlessSavedPendingAugments = 0;
            _endlessSavedRemoteAugments.Clear();
            TdmTeamCount = 0;
            MapGenerator.tdmTeamCount = 0;
            MapGenerator.disableChests = false;
            MapGenerator.disableWeaponLoot = false;
            MapGenerator.denseFfaLayout = false;
            MapGenerator.ClearMap();
            ItemCustomizationSystem.ClearMatchOverride();
            State = GameState.Lobby;
            UI.ShowLobby();
            StartLobbyDemo();
        }

        public void RestartMatchInstant()
        {
            if (NetSession != null && NetSession.Role == NetSessionRole.Client)
            {
                ReturnToLobby(disconnectIfClient: false);
                return;
            }
            bool wasFfa = IsFfaMode;
            int wasTdm = TdmTeamCount;
            bool wasDom = IsDominationMode;
            MatchModeType wasMode = CurrentMatchMode;
            ReturnToLobby();
            StartMatch(
                PlayerPrefs.GetString("CR_PlayerName", "Spieler"),
                SelectedDifficulty,
                SelectedTeamMode,
                wasFfa,
                wasTdm,
                wasDom,
                wasMode);
        }

        private void StartLobbyDemo()
        {
            CleanupMatchObjects();
            IsLobbyDemo = true;
            IsFfaMode = false;
            IsGunGameMode = false;
            FfaKillTarget = 0;
            IsEndlessRoyaleMode = false;
            CurrentMatchMode = MatchModeType.Royale;
            TdmTeamCount = 0;
            IsDominationMode = false;
            AudioListener.volume = PlayerPrefs.GetFloat("CR_Volume", 1f); // SoundLibrary mutes demo SFX so Lobby music stays audible
            State = GameState.Generating;

            _matchRoot = new GameObject("MatchEntities").transform;
            MapGenerator.mapSize = 85f;
            MapGenerator.rockCount = 16;
            MapGenerator.treeCount = 26;
            MapGenerator.extraWildChests = 5;
            MapGenerator.looseLootCount = 14;
            MapGenerator.disableChests = false;
            MapGenerator.disableWeaponLoot = false;
            MapGenerator.denseFfaLayout = false;
            MapGenerator.tdmTeamCount = 0;
            MapGenerator.tdmDominationMode = false;
            MapGenerator.GenerateMap();
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);

            string[] demoWeapons = { "ar_m4", "smg_mp5", "shotgun_pump", "pistol_glock", "sniper_bolt" };
            List<string> botNames = GamerNameGenerator.GenerateUniqueNames(12);

            for (int i = 0; i < 12; i++)
            {
                Vector2 pos = MapGenerator.FindClearPoint(1.2f);
                Color color = Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.50f, 0.80f), Random.Range(0.70f, 0.92f));
                GameObject go = new GameObject($"DEMO_BOT_{botNames[i]}");
                go.transform.SetParent(_matchRoot);
                go.transform.position = pos;

                var ce = go.AddComponent<CharacterEntity>();
                ce.Initialize(botNames[i], false, color, BotDifficulty.Normal, 0.5f, i);
                AllCombatants.Add(ce);

                var wDef = WeaponDatabase.Instance.GetWeapon(demoWeapons[i % demoWeapons.Length]);
                if (wDef != null)
                {
                    ce.Inventory.TryAddWeapon(wDef, ItemRarity.Rare, wDef.magazineSize, false, pos);
                    if (wDef.ammoType != AmmoType.None && wDef.ammoType != AmmoType.Consumable)
                        ce.Inventory.AddAmmo(wDef.ammoType, wDef.magazineSize * 4);
                }
            }

            AliveCount = 12;
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 0f, -15f);
                cam.orthographicSize = 18f;
            }
            State = GameState.Playing;
        }

        private System.Collections.IEnumerator RestartLobbyDemoDelayed()
        {
            yield return new WaitForSeconds(2.5f);
            if (IsLobbyDemo) StartLobbyDemo();
        }

        private Coroutine _transitionCoroutine;
        private int _syncedHumanTeamIndex = -1;
        private ulong[] _syncedClientIds;

        public void StartMatch(string playerName, BotDifficulty difficulty = BotDifficulty.Normal, TeamMode teamMode = TeamMode.Solo, bool isFfa = false, int tdmTeams = 0, bool isDomination = false, MatchModeType? matchMode = null, bool preserveEndlessProgress = false)
        {
            if (NetSession != null && NetSession.Role == NetSessionRole.Client) return;
            if (_endlessNextRoundCoroutine != null)
            {
                StopCoroutine(_endlessNextRoundCoroutine);
                _endlessNextRoundCoroutine = null;
            }

            MatchModeType resolved = matchMode ?? DeriveMatchMode(isFfa, tdmTeams, isDomination);
            CurrentMatchMode = resolved;
            SelectedMatchMode = resolved;
            IsEndlessRoyaleMode = resolved == MatchModeType.EndlessRoyale;
            if (!IsEndlessRoyaleMode || !preserveEndlessProgress)
            {
                _endlessSavedAugments.Clear();
                _endlessSavedPendingAugments = 0;
                _endlessSavedRemoteAugments.Clear();
                EndlessRoundCount = IsEndlessRoyaleMode ? 1 : 0;
            }
            else
            {
                EndlessRoundCount = Mathf.Max(1, EndlessRoundCount);
            }

            ItemCustomizationSystem.ClearMatchOverride();
            CosmeticShopSystem.ClearLastEarnedCoins();
            CosmeticShopSystem.CommitMatchBetForMatchStart();
            IsLobbyDemo = false;
            IsShootingRange = false;
            IsDominationMode = resolved == MatchModeType.Domination;
            SelectedDominationMode = IsDominationMode;
            int clampedTdm = IsDominationMode ? 2 : (resolved == MatchModeType.Tdm2 ? 2 : (resolved == MatchModeType.Tdm4 ? 4 : 0));
            TdmTeamCount = clampedTdm;
            SelectedTdmTeamCount = IsDominationMode ? 0 : clampedTdm;
            IsGunGameMode = resolved == MatchModeType.GunGame;
            IsFfaMode = resolved == MatchModeType.FfaEndless || resolved == MatchModeType.Ffa100 || resolved == MatchModeType.Ffa300 || IsGunGameMode;
            SelectedFfaMode = IsFfaMode;
            FfaKillTarget = resolved switch
            {
                MatchModeType.Ffa100 => 100,
                MatchModeType.Ffa300 => 300,
                MatchModeType.GunGame => GunGameLadder.Length,
                _ => 0
            };
            _localEndScreenShown = false;
            Music?.ResetMatchTracks();
            AudioListener.volume = PlayerPrefs.GetFloat("CR_Volume", 1f);
            SelectedDifficulty = difficulty;
            SelectedTeamMode = (IsFfaMode || IsTdmMode || IsEndlessRoyaleMode) ? TeamMode.Solo : teamMode;
            _syncedHumanTeamIndex = -1;
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
            {
                NetSession.RegisterLocalHostProfile(playerName);
                int freshSeed = ((System.Guid.NewGuid().GetHashCode() & 0x7FFFFFFF) % 989999) + 10000;
                NetSession.SetSyncedMapSeed(freshSeed);
                var hostIds = new List<ulong> { 0 };
#if UNITY_RELAY_ENABLED
                if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsListening)
                {
                    var nmClients = Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds;
                    for (int i = 0; i < nmClients.Count; i++)
                    {
                        if (!hostIds.Contains(nmClients[i]))
                            hostIds.Add(nmClients[i]);
                    }
                }
#endif
                for (int i = 0; i < NetSession.ConnectedClientIds.Count; i++)
                {
                    if (!hostIds.Contains(NetSession.ConnectedClientIds[i]))
                        hostIds.Add(NetSession.ConnectedClientIds[i]);
                }
                _syncedClientIds = hostIds.ToArray();
            }
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            _transitionCoroutine = StartCoroutine(DropInTransitionRoutine(playerName));
        }

        public void StartClientMatchFromSync(int mapSeed, BotDifficulty difficulty, TeamMode teamMode, int humanTeamIndex, ulong[] clientIds, bool isFfa = false, int tdmTeams = 0, bool isDomination = false, MatchModeType? matchMode = null, int endlessRound = 0)
        {
            if (NetSession == null || NetSession.Role != NetSessionRole.Client) return;
            if (_endlessNextRoundCoroutine != null)
            {
                StopCoroutine(_endlessNextRoundCoroutine);
                _endlessNextRoundCoroutine = null;
            }

            MatchModeType resolved = matchMode ?? DeriveMatchMode(isFfa, tdmTeams, isDomination);
            CurrentMatchMode = resolved;
            SelectedMatchMode = resolved;
            IsEndlessRoyaleMode = resolved == MatchModeType.EndlessRoyale;
            if (!IsEndlessRoyaleMode || endlessRound <= 1)
            {
                _endlessSavedAugments.Clear();
                _endlessSavedPendingAugments = 0;
                _endlessSavedRemoteAugments.Clear();
                EndlessRoundCount = IsEndlessRoyaleMode ? 1 : 0;
            }
            else
            {
                EndlessRoundCount = endlessRound;
            }

            CosmeticShopSystem.ClearLastEarnedCoins();
            CosmeticShopSystem.CommitMatchBetForMatchStart();
            IsLobbyDemo = false;
            IsShootingRange = false;
            IsDominationMode = resolved == MatchModeType.Domination;
            SelectedDominationMode = IsDominationMode;
            int clampedTdm = IsDominationMode ? 2 : (resolved == MatchModeType.Tdm2 ? 2 : (resolved == MatchModeType.Tdm4 ? 4 : 0));
            TdmTeamCount = clampedTdm;
            SelectedTdmTeamCount = IsDominationMode ? 0 : clampedTdm;
            IsGunGameMode = resolved == MatchModeType.GunGame;
            IsFfaMode = resolved == MatchModeType.FfaEndless || resolved == MatchModeType.Ffa100 || resolved == MatchModeType.Ffa300 || IsGunGameMode;
            SelectedFfaMode = IsFfaMode;
            FfaKillTarget = resolved switch
            {
                MatchModeType.Ffa100 => 100,
                MatchModeType.Ffa300 => 300,
                MatchModeType.GunGame => GunGameLadder.Length,
                _ => 0
            };
            _localEndScreenShown = false;
            Music?.ResetMatchTracks();
            NetSession.SetSyncedMapSeed(mapSeed);
            AudioListener.volume = PlayerPrefs.GetFloat("CR_Volume", 1f);
            SelectedDifficulty = difficulty;
            SelectedTeamMode = (IsFfaMode || IsTdmMode || IsEndlessRoyaleMode) ? TeamMode.Solo : teamMode;
            _syncedHumanTeamIndex = humanTeamIndex;
            _syncedClientIds = clientIds;
            Random.InitState(mapSeed);
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            _transitionCoroutine = StartCoroutine(DropInTransitionRoutine(NetSession.GetLocalPreferredPlayerName("Client_1")));
        }

        public void HandleClientDisconnectedInMatch(string reason)
        {
            if (State == GameState.Lobby) return;
            ReturnToLobby();
        }

        private System.Collections.IEnumerator DropInTransitionRoutine(string playerName)
        {
            CleanupMatchObjects();
            MapGenerator.ClearMap();
            ProgressionQuestSystem.BeginMatchReport();
            State = GameState.Generating;
            // Wait one frame so Destroy() from LobbyDemo / previous match clears all Physics2D colliders cleanly before seeded map gen
            yield return null;
            Physics2D.SyncTransforms();

            _matchRoot = new GameObject("MatchEntities").transform;
            bool isArena = IsFfaMode || IsTdmMode;
            if (isArena)
            {
                MapGenerator.mapSize = IsTdmMode ? (TdmTeamCount == 2 ? 104f : 122f) : 158f;
                MapGenerator.rockCount = 34;
                MapGenerator.treeCount = 72;
                MapGenerator.extraWildChests = 0;
                MapGenerator.looseLootCount = IsGunGameMode ? 28 : 120;
                MapGenerator.disableChests = true;
                MapGenerator.disableWeaponLoot = IsGunGameMode;
                MapGenerator.denseFfaLayout = true;
                MapGenerator.tdmTeamCount = IsTdmMode ? TdmTeamCount : 0;
                MapGenerator.tdmDominationMode = IsDominationMode;
            }
            else
            {
                MapGenerator.mapSize = 345f;
                MapGenerator.rockCount = 95;
                MapGenerator.treeCount = 255;
                MapGenerator.extraWildChests = 22;
                MapGenerator.looseLootCount = 140;
                MapGenerator.disableChests = false;
                MapGenerator.disableWeaponLoot = false;
                MapGenerator.denseFfaLayout = false;
                MapGenerator.tdmTeamCount = 0;
                MapGenerator.tdmDominationMode = false;
            }
            for (int t = 0; t < _tdmActiveBaseIndex.Length; t++) _tdmActiveBaseIndex[t] = t;
            _lastTdmFlipAnnounceTime = -99f;

            int seed = (NetSession != null && NetSession.Role != NetSessionRole.Offline) ? NetSession.SyncedMapSeed : -1;
            MapGenerator.GenerateMap(seed);
            if (IsDominationMode)
                InitializeDominationZones();
            LagComp?.ClearHistory();
            if (isArena)
                StormZone.StopZone();
            else
                StormZone.Initialize(MapGenerator.HalfSize);
            UI.Minimap.BakeStaticMap(MapGenerator);

            float dropDuration = isArena ? 0f : 2.4f;
            SpawnAll50Players(playerName, dropDuration);
            if (IsEndlessRoyaleMode)
            {
                if (LocalPlayer != null && (_endlessSavedAugments.Count > 0 || _endlessSavedPendingAugments > 0))
                    LocalPlayer.RestoreEndlessAugments(_endlessSavedAugments, _endlessSavedPendingAugments);
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var rem = AllCombatants[i];
                    if (rem != null && rem.IsRemoteHuman && _endlessSavedRemoteAugments.TryGetValue(rem.NetworkOwnerClientId, out var rAugs))
                        rem.RestoreEndlessAugments(rAugs, 0);
                }
            }
#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host && RelayMatchSync.Instance != null)
                RelayMatchSync.Instance.StartMatchClientRpc(seed, (int)SelectedDifficulty, (int)SelectedTeamMode, _syncedHumanTeamIndex, _syncedClientIds, IsFfaMode, TdmTeamCount, IsDominationMode, (byte)CurrentMatchMode, EndlessRoundCount);
#endif
            FogOfWar.Initialize(LocalPlayer.transform);
            FogOfWar.SetFogActive(true);
            _matchStartTime = Time.time;

            Vector2 spawnPos = LocalPlayer.transform.position;
            Camera cam = Camera.main;
            if (isArena)
            {
                FogOfWar.visionRadius = 18.5f;
                FogOfWar.SetTargetVisionRadius(18.5f);
                if (cam != null)
                {
                    cam.transform.position = new Vector3(spawnPos.x, spawnPos.y, -15f);
                    cam.orthographicSize = 11.5f;
                }
                UI.ShowGameplay(LocalPlayer);
                string arenaBanner = IsDominationMode
                    ? $"Zonenkontrolle (A / B / C) • Ziel: {DominationScoreTarget} Pkt"
                    : (IsTdmMode
                        ? $"Team Deathmatch ({TdmTeamCount} Teams) • Ziel: {TdmKillTarget} Kills"
                        : (IsGunGameMode
                            ? $"Gungame • {GunGameLadder.Length} Waffenstufen bis zum Sieg (+120 Win-Coins)!"
                            : (FfaKillTarget > 0
                                ? $"FFA Ziel • Erster mit {FfaKillTarget} Kills gewinnt (+{FfaKillTarget} Win-Coins)!"
                                : "FFA Endlos • Alle gegen alle")));
                UI.PushKillFeed(arenaBanner);
                _ffaLootCheckTimer = 2.0f;
                _arenaLootRefreshTimer = 60f;
                State = GameState.Playing;
                _transitionCoroutine = null;
                yield break;
            }

            FogOfWar.visionRadius = 4.5f;
            FogOfWar.SetTargetVisionRadius(4.5f);
            UI.ShowGameplay(LocalPlayer);
            if (IsEndlessRoyaleMode)
                UI.PushKillFeed($"Endlos-Royale • Runde {Mathf.Max(1, EndlessRoundCount)} ({_endlessSavedAugments.Count} Augments aktiv)");

            string zoneLabel = GetNearestPoiLabel(spawnPos);
            UI.ShowDropTransition(zoneLabel);
            SoundLibrary.Play2D("drop_fall", 0.65f, 0.03f);

            Vector3 startCamPos = new Vector3(spawnPos.x, spawnPos.y + 8f, -15f);
            Vector3 endCamPos = new Vector3(spawnPos.x, spawnPos.y, -15f);
            float startOrtho = 24f;
            float endOrtho = 11.5f;

            if (cam != null)
            {
                cam.transform.position = startCamPos;
                cam.orthographicSize = startOrtho;
            }

            float elapsed = 0f;
            bool breakthroughBurst = false;
            float nextDirtSparkTime = 0f;
            while (elapsed < dropDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDuration);
                float ease = 1f - Mathf.Pow(1f - t, 2.8f);

                if (t < 0.55f && Time.time >= nextDirtSparkTime)
                {
                    nextDirtSparkTime = Time.time + 0.14f;
                    Projectile.SpawnImpactSparks(spawnPos + Random.insideUnitCircle * 1.1f, Vector2.up, new Color(0.42f, 0.30f, 0.18f), 4);
                }
                else if (!breakthroughBurst && t >= 0.55f)
                {
                    breakthroughBurst = true;
                    Projectile.SpawnImpactSparks(spawnPos, Vector2.up, new Color(0.62f, 0.56f, 0.48f), 14);
                    SoundLibrary.Play2D("shield_hit", 0.34f, 0.15f);
                }

                if (cam != null)
                {
                    // Subtle earth-drill rumble during strata penetration, then cable sway in cavern
                    float sway = Mathf.Sin(elapsed * 5.2f) * (1f - t) * 0.35f;
                    float rumble = t < 0.55f ? Mathf.Sin(elapsed * 42f) * 0.14f : 0f;
                    Vector3 pos = Vector3.Lerp(startCamPos, endCamPos, ease);
                    pos.x += sway + rumble;
                    pos.y += t < 0.55f ? Mathf.Cos(elapsed * 37f) * 0.10f : 0f;
                    cam.transform.position = pos;
                    cam.orthographicSize = Mathf.Lerp(startOrtho, endOrtho, ease);
                }

                // Cave light cone widens from narrow shaft (4.5m) to full vision (18.5m)
                float curVision = Mathf.Lerp(4.5f, 18.5f, ease);
                FogOfWar.visionRadius = curVision;
                FogOfWar.SetTargetVisionRadius(curVision);

                int depth = Mathf.RoundToInt(Mathf.Lerp(0f, 120f, ease));
                UI.UpdateDropTransition(t, depth);
                yield return null;
            }

            if (cam != null)
            {
                cam.transform.position = endCamPos;
                cam.orthographicSize = endOrtho;
            }
            FogOfWar.SetTargetVisionRadius(18.5f);

            LocalPlayer.GetComponent<PlayerController>()?.AddCameraShake(0.32f);
            State = GameState.Playing;
            UI.FinishDropTransition();
            _transitionCoroutine = null;
        }

        private string GetNearestPoiLabel(Vector2 pos)
        {
            string bestName = "Wildnis-Sektor";
            float bestDistSq = 55f * 55f;
            foreach (var poi in MapGenerator.Pois)
            {
                float dSq = (poi.center - pos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestName = poi.name;
                }
            }
            return bestName;
        }

        private void CleanupMatchObjects()
        {
            AllCombatants.Clear();
            ActiveSupplyDrops.Clear();
            ActiveSquadPings.Clear();
            WeaponDatabase.ClearSyncedMatchRelics();
#if UNITY_RELAY_ENABLED
            RelayMatchSync.Instance?.ClearMatchSyncCaches();
#endif
            System.Array.Clear(TdmTeamKills, 0, TdmTeamKills.Length);
            System.Array.Clear(TdmTeamUavUntil, 0, TdmTeamUavUntil.Length);
            System.Array.Clear(DominationZones, 0, DominationZones.Length);
            System.Array.Clear(_domFloorSr, 0, _domFloorSr.Length);
            System.Array.Clear(_domRingSr, 0, _domRingSr.Length);
            System.Array.Clear(_domProgSr, 0, _domProgSr.Length);
            System.Array.Clear(_domLabelTm, 0, _domLabelTm.Length);
            _domScoreTickTimer = 0f;
            _domNetSyncTimer = 0f;
            SpectateTarget = null;
            LocalPlayer = null;
            _nextSupplyDropTimer = 50f;
            _arenaLootRefreshTimer = 60f;
            _localEndScreenShown = false;
            LocalRespawnSecondsLeft = 0f;
            if (_matchRoot != null) Destroy(_matchRoot.gameObject);

            // Clean up any loose pickups / projectiles / shields / VFX left in scene
            foreach (var p in FindObjectsByType<PickupItem>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            foreach (var pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(pr.gameObject);
            foreach (var sh in FindObjectsByType<DeployableShield>(FindObjectsSortMode.None)) Destroy(sh.gameObject);
            foreach (var fh in FindObjectsByType<FireHazardZone>(FindObjectsSortMode.None)) Destroy(fh.gameObject);
            foreach (var qp in FindObjectsByType<QuickParticle>(FindObjectsSortMode.None)) Destroy(qp.gameObject);
            foreach (var dp in FindObjectsByType<FloatingDamagePopup>(FindObjectsSortMode.None)) Destroy(dp.gameObject);
            foreach (var er in FindObjectsByType<EliminationRingAnim>(FindObjectsSortMode.None)) Destroy(er.gameObject);
            foreach (var ev in FindObjectsByType<ExplosionVfxRunner>(FindObjectsSortMode.None)) Destroy(ev.gameObject);
            foreach (var kw in FindObjectsByType<KillstreakWarningRing>(FindObjectsSortMode.None)) Destroy(kw.gameObject);
        }

        private void SpawnAll50Players(string playerName, float dropDuration = 1.05f)
        {
            if (NetSession != null && NetSession.Role != NetSessionRole.Offline)
                Random.InitState(NetSession.SyncedMapSeed + 777);

            int humanCount = _syncedClientIds != null && _syncedClientIds.Length > 0 ? _syncedClientIds.Length : 1;
            int teamCount = IsTdmMode
                ? TdmTeamCount
                : (IsFfaMode
                    ? Mathf.Max(FfaMatchPlayers, humanCount)
                    : SelectedTeamMode switch
                    {
                        TeamMode.Squad => 18,
                        TeamMode.Trio => 24,
                        TeamMode.Duo => 36,
                        _ => TotalMatchPlayers
                    });
            int teamSize = IsTdmMode
                ? Mathf.Max(TdmMatchPlayers / Mathf.Max(1, teamCount), Mathf.CeilToInt(humanCount / (float)Mathf.Max(1, teamCount)))
                : (IsFfaMode ? 1 : Mathf.Max(1, (int)SelectedTeamMode));
            int totalPlayers = teamCount * teamSize;

            List<Vector2> teamSpawns = (IsTdmMode && MapGenerator.TdmHomeSpawns.Count >= teamCount)
                ? MapGenerator.TdmHomeSpawns
                : MapGenerator.GenerateBalancedSpawnPoints(teamCount);
            List<string> botNames = GamerNameGenerator.GenerateUniqueNames(totalPlayers);

            int humanTeamIndex = _syncedHumanTeamIndex >= 0 ? _syncedHumanTeamIndex : (IsTdmMode ? 0 : Random.Range(0, teamCount));
            _syncedHumanTeamIndex = humanTeamIndex;
            int botNameIdx = 0;

            ulong myClientId = 0;
#if UNITY_RELAY_ENABLED
            if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsListening)
                myClientId = Unity.Netcode.NetworkManager.Singleton.LocalClientId;
#endif

            // Map synced client IDs to (team, member) slots: Solo/FFA separate; Duo/Trio/Squad/TDM group friends together first.
            var humanSlots = new Dictionary<int, ulong>();
            if (_syncedClientIds != null && _syncedClientIds.Length > 0)
            {
                for (int k = 0; k < _syncedClientIds.Length; k++)
                {
                    int targetTeam = teamSize == 1
                        ? (humanTeamIndex + k) % teamCount
                        : (humanTeamIndex + (k / teamSize)) % teamCount;
                    int targetMember = teamSize == 1 ? 0 : (k % teamSize);
                    int flatSlot = targetTeam * teamSize + targetMember;
                    humanSlots[flatSlot] = _syncedClientIds[k];
                }
            }
            else
            {
                humanSlots[humanTeamIndex * teamSize] = myClientId;
            }

            for (int t = 0; t < teamCount; t++)
            {
                Color teamColor = IsTdmMode
                    ? GetTdmTeamColor(t)
                    : (t == humanTeamIndex
                        ? new Color(0.24f, 0.62f, 0.96f)
                        : Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.45f, 0.78f), Random.Range(0.65f, 0.90f)));

                for (int m = 0; m < teamSize; m++)
                {
                    int flatSlot = t * teamSize + m;
                    bool isHumanSlot = humanSlots.TryGetValue(flatSlot, out ulong slotOwnerId);
                    bool isLocalHuman = isHumanSlot && slotOwnerId == myClientId;
                    bool isRemoteHuman = isHumanSlot && !isLocalHuman;

                    string entityName = isLocalHuman ? playerName : botNames[botNameIdx];
                    int remoteAccIdx = -1;
                    int remoteRankedTier = -1;
                    int remoteKillFxIdx = -1;
                    int remoteRunTrailIdx = -1;
                    int remoteDashTrailIdx = -1;
                    int remoteTracerIdx = -1;
                    int bodyColorIndex = (!IsTdmMode && isLocalHuman) ? CosmeticShopSystem.GetSelectedColorIndex() : -1;
                    Color color;
                    if (IsTdmMode)
                    {
                        color = teamColor;
                    }
                    else if (isLocalHuman)
                    {
                        color = CosmeticShopSystem.GetSelectedPlayerColor();
                    }
                    else
                    {
                        var palette = CosmeticShopSystem.Colors;
                        if (palette != null && palette.Length > 0 && Random.value < 0.72f)
                        {
                            // Let AI bots roll from all shop colors, including expensive high-tier skins (>= 450 C)
                            int chosenIdx = (palette.Length > 12 && Random.value < 0.58f)
                                ? Random.Range(12, palette.Length)
                                : Random.Range(0, palette.Length);
                            bodyColorIndex = chosenIdx;
                            color = palette[chosenIdx].color;
                        }
                        else
                        {
                            color = Color.HSVToRGB(Mathf.Repeat(0.11f + t * 0.61803398875f, 1f), 0.72f + (t % 3) * 0.08f, 0.88f - (t % 2) * 0.12f);
                        }
                    }

                    if (isRemoteHuman)
                    {
                        if (NetSession != null && NetSession.TryGetClientProfile(slotOwnerId, out var prof))
                        {
                            entityName = string.IsNullOrWhiteSpace(prof.displayName) ? $"Mitspieler_{slotOwnerId}" : prof.displayName;
                            if (!IsTdmMode)
                            {
                                int cIdx = Mathf.Clamp(prof.colorIndex, 0, CosmeticShopSystem.Colors.Length - 1);
                                color = CosmeticShopSystem.Colors[cIdx].color;
                                bodyColorIndex = cIdx;
                            }
                            remoteAccIdx = prof.accessoryIndex;
                            remoteRankedTier = prof.rankedTier;
                            remoteKillFxIdx = prof.killFxIndex;
                            remoteRunTrailIdx = prof.runTrailIndex;
                            remoteDashTrailIdx = prof.dashTrailIndex;
                            remoteTracerIdx = prof.tracerIndex;
                        }
                        else
                        {
                            entityName = $"Mitspieler_{slotOwnerId}";
                        }
                    }
                    else if (!isLocalHuman)
                    {
                        botNameIdx++;
                    }

                    Vector2 spawnPos = teamSpawns[t];
                    if (IsTdmMode && t < MapGenerator.TdmSpawnZones.Count && MapGenerator.TdmSpawnZones[t].pads != null && MapGenerator.TdmSpawnZones[t].pads.Length > 0)
                    {
                        var pads = MapGenerator.TdmSpawnZones[t].pads;
                        spawnPos = pads[m % pads.Length];
                    }
                    else if (teamSize > 1)
                    {
                        Vector2 cand = teamSpawns[t] + Random.insideUnitCircle * 3.0f;
                        if (MapGenerator.IsInsidePlayableMap(cand, 3f) && Physics2D.OverlapCircle(cand, 0.55f) == null)
                            spawnPos = cand;
                    }

                    GameObject go = new GameObject(isLocalHuman ? $"PLAYER_{entityName}" : (isRemoteHuman ? $"REMOTE_{entityName}" : $"BOT_{entityName}"));
                    go.transform.SetParent(_matchRoot);
                    go.transform.position = spawnPos;

                    BotDifficulty botDiff = SelectedDifficulty switch
                    {
                        BotDifficulty.Mixed => RollMixedBotDifficulty(),
                        BotDifficulty.Ranked => RankedSystem.RollBotDifficultyForCurrentTier(),
                        _ => SelectedDifficulty
                    };

                    var ce = go.AddComponent<CharacterEntity>();
                    ce.CombatantIndex = AllCombatants.Count;
                    ce.NetworkOwnerClientId = slotOwnerId;
                    ce.IsRemoteHuman = isRemoteHuman;
                    ce.Initialize(entityName, isLocalHuman, color, botDiff, dropDuration, t, remoteAccIdx, remoteRankedTier, remoteKillFxIdx, remoteRunTrailIdx, remoteDashTrailIdx, remoteTracerIdx, bodyColorIndex);
                    if (isRemoteHuman && ce.Bot != null)
                        Destroy(ce.Bot); // Remote human player is controlled over network, not by Bot AI!
                    AllCombatants.Add(ce);

                    if (isLocalHuman)
                    {
                        LocalPlayer = ce;
                        if (Camera.main != null)
                            Camera.main.transform.position = new Vector3(spawnPos.x, spawnPos.y, -15f);
                    }
                }
            }

            AliveCount = totalPlayers;
        }

        private static BotDifficulty RollMixedBotDifficulty()
        {
            float roll = Random.value;
            if (roll < 0.30f) return BotDifficulty.Entspannt; // 30%
            if (roll < 0.72f) return BotDifficulty.Normal;    // 42%
            if (roll < 0.94f) return BotDifficulty.Schwitzer; // 22%
            return BotDifficulty.Pro;                         //  6% (rare!)
        }

        public void NotifyTeamAlert(CharacterEntity alerter, Vector2 enemyPos)
        {
            if (alerter == null) return;
            // Tighter alert radius in TDM so bots fighting in one lane don't drag distant teammates across walls
            float alertRadiusSq = IsTdmMode ? (13f * 13f) : (30f * 30f);
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsAlive || c.IsHumanPlayer || c == alerter) continue;
                if (!c.IsSameTeam(alerter)) continue;
                if (((Vector2)c.transform.position - (Vector2)alerter.transform.position).sqrMagnitude <= alertRadiusSq)
                {
                    if (c.Bot != null) c.Bot.OnTeamAlert(enemyPos);
                }
            }
        }

        private void Update()
        {
            for (int i = ActiveSquadPings.Count - 1; i >= 0; i--)
            {
                if (Time.time >= ActiveSquadPings[i].expiresAt)
                    ActiveSquadPings.RemoveAt(i);
            }

            if (State == GameState.Defeat && !IsLobbyDemo)
            {
                int dir = InputAdapter.GetSpectateCycleDir();
                if (dir != 0) CycleSpectateTarget(dir, aliveOnly: true);
                if (SpectateTarget == null || !SpectateTarget.IsAlive)
                    CycleSpectateTarget(1, aliveOnly: true);

                if (SpectateTarget != null && SpectateTarget.IsAlive)
                {
                    if (Camera.main != null)
                    {
                        Vector3 targetCam = new Vector3(SpectateTarget.transform.position.x, SpectateTarget.transform.position.y, -15f);
                        Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, targetCam, Time.deltaTime * 8f);
                    }
                    FogOfWar?.SetViewer(SpectateTarget.transform);
                }
                return;
            }

            if (State != GameState.Playing || IsLobbyDemo) return;

            if (LocalPlayer != null && !LocalPlayer.IsAlive)
            {
                bool allowAnyAlive = IsFfaMode;
                int dir = InputAdapter.GetSpectateCycleDir();
                if (dir != 0) CycleSpectateTarget(dir, aliveOnly: allowAnyAlive);

                if (SpectateTarget == null || !SpectateTarget.IsAlive)
                {
                    SpectateTarget = GetFirstAliveTeammate(LocalPlayer) ?? LocalPlayer.LastKiller;
                    if (allowAnyAlive && (SpectateTarget == null || !SpectateTarget.IsAlive))
                        CycleSpectateTarget(1, aliveOnly: true);
                }

                if (SpectateTarget != null && SpectateTarget.IsAlive)
                {
                    if (Camera.main != null)
                    {
                        Vector3 targetCam = new Vector3(SpectateTarget.transform.position.x, SpectateTarget.transform.position.y, -15f);
                        Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, targetCam, Time.deltaTime * 8f);
                    }
                    FogOfWar?.SetViewer(SpectateTarget.transform);
                }
            }

            if (LocalPlayer != null && !LocalPlayer.IsAlive && LocalRespawnSecondsLeft > 0f)
                LocalRespawnSecondsLeft = Mathf.Max(0f, LocalRespawnSecondsLeft - Time.deltaTime);

            if (IsShootingRange) return;

            if (IsDominationMode)
                UpdateDominationVisuals();

            if (NetSession != null && NetSession.Role == NetSessionRole.Client) return;

            if (IsFfaMode || IsTdmMode)
            {
                if (IsDominationMode)
                    UpdateDominationZonesSimulation();

                _ffaLootCheckTimer -= Time.deltaTime;
                if (_ffaLootCheckTimer <= 0f)
                {
                    _ffaLootCheckTimer = 2.0f;
                    MaintainFfaGroundWeapons();
                }

                _arenaLootRefreshTimer -= Time.deltaTime;
                if (_arenaLootRefreshTimer <= 0f)
                {
                    _arenaLootRefreshTimer = 60f;
                    RefreshArenaGroundLoot();
                }
                return;
            }

            _nextSupplyDropTimer -= Time.deltaTime;
            if (_nextSupplyDropTimer <= 0f)
            {
                _nextSupplyDropTimer = 60f;
                SpawnSupplyDrop();
            }
        }

        public void CycleSpectateTarget(int dir, bool aliveOnly)
        {
            var candidates = new List<CharacterEntity>();
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsAlive || c == LocalPlayer) continue;
                if (!aliveOnly && LocalPlayer != null && HasAliveTeammate(LocalPlayer, false) && !c.IsSameTeam(LocalPlayer)) continue;
                candidates.Add(c);
            }
            if (candidates.Count == 0) return;
            int idx = SpectateTarget != null ? candidates.IndexOf(SpectateTarget) : -1;
            idx = (idx + (dir >= 0 ? 1 : -1) + candidates.Count) % candidates.Count;
            SpectateTarget = candidates[idx];
        }

        public void PlaceSquadPing(Vector2 worldPos, CharacterEntity sender, bool fromNetwork = false)
        {
            if (sender == null || State != GameState.Playing) return;

            string label = "HIERHIN";
            Color col = new Color(0.25f, 0.88f, 1.0f);
            bool isEnemy = false;

            var hits = Physics2D.OverlapCircleAll(worldPos, 2.5f);
            for (int i = 0; i < hits.Length; i++)
            {
                var ce = hits[i].GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && !ce.IsSameTeam(sender))
                {
                    label = "GEGNER";
                    col = new Color(1.0f, 0.30f, 0.25f);
                    isEnemy = true;
                    break;
                }
                if (hits[i].GetComponent<LootChest>() != null || hits[i].GetComponent<PickupItem>() != null)
                {
                    label = "LOOT";
                    col = new Color(1.0f, 0.84f, 0.24f);
                }
            }

            if (LocalPlayer == null || sender.TeamId == LocalPlayer.TeamId)
            {
                ActiveSquadPings.Add(new SquadPing
                {
                    position = worldPos,
                    label = label,
                    color = col,
                    expiresAt = Time.time + 8f,
                    teamId = sender.TeamId
                });
                SpawnSquadPingVisual(worldPos, label, col);
                SoundLibrary.PlayUi("shield_hit", 0.32f, 0.28f);
            }

            // Alert own Squad Bots!
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c != null && c != sender && c.IsAlive && c.IsSameTeam(sender) && c.Bot != null)
                    c.Bot.OnSquadPing(worldPos, isEnemy);
            }

#if UNITY_RELAY_ENABLED
            if (!fromNetwork && RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && !IsLobbyDemo && !IsShootingRange)
            {
                RelayMatchSync.Instance.SendSquadPing(sender.TeamId, worldPos, label);
            }
#endif
        }

        private void SpawnSquadPingVisual(Vector2 pos, string label, Color col)
        {
            GameObject go = new GameObject("SquadPing");
            if (_matchRoot != null) go.transform.SetParent(_matchRoot);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.8f, 1.8f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            sr.color = col;
            sr.sortingOrder = 22;

            GameObject txtGo = new GameObject("PingLabel");
            txtGo.transform.SetParent(go.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            var tm = txtGo.AddComponent<TextMesh>();
            tm.text = label;
            tm.fontSize = 36;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            var mr = txtGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 23;

            Destroy(go, 8f);
        }

        public void StartShootingRange()
        {
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            CleanupMatchObjects();
            MapGenerator.ClearMap();

            IsLobbyDemo = false;
            IsShootingRange = true;
            IsFfaMode = false;
            IsGunGameMode = false;
            FfaKillTarget = 0;
            IsEndlessRoyaleMode = false;
            CurrentMatchMode = MatchModeType.Royale;
            TdmTeamCount = 0;
            IsDominationMode = false;
            ItemCustomizationSystem.ClearMatchOverride();
            MapGenerator.tdmTeamCount = 0;
            MapGenerator.tdmDominationMode = false;
            MapGenerator.disableWeaponLoot = false;
            _localEndScreenShown = false;
            AudioListener.volume = PlayerPrefs.GetFloat("CR_Volume", 1f);
            State = GameState.Playing;

            _matchRoot = new GameObject("ShootingRangeRoot").transform;

            // Clean concrete shooting range floor & perimeter walls
            CreateRangeBox("RangeFloor", Vector2.zero, new Vector2(46f, 32f), new Color(0.22f, 0.24f, 0.27f), -45, false);
            CreateRangeBox("RangeLaneMarks", new Vector2(5f, 0f), new Vector2(28f, 18f), new Color(0.26f, 0.28f, 0.32f), -44, false);
            CreateRangeBox("WallN", new Vector2(0f, 16.5f), new Vector2(48f, 1f), new Color(0.16f, 0.17f, 0.20f), 5, true);
            CreateRangeBox("WallS", new Vector2(0f, -16.5f), new Vector2(48f, 1f), new Color(0.16f, 0.17f, 0.20f), 5, true);
            CreateRangeBox("WallW", new Vector2(-23.5f, 0f), new Vector2(1f, 34f), new Color(0.16f, 0.17f, 0.20f), 5, true);
            CreateRangeBox("WallE", new Vector2(23.5f, 0f), new Vector2(1f, 34f), new Color(0.16f, 0.17f, 0.20f), 5, true);

            // Spawn LocalPlayer on the left firing line
            string pName = PlayerPrefs.GetString("CR_PlayerName", "Schütze");
            GameObject pGo = new GameObject($"PLAYER_{pName}");
            pGo.transform.SetParent(_matchRoot);
            pGo.transform.position = new Vector2(-14f, 0f);
            var player = pGo.AddComponent<CharacterEntity>();
            player.Initialize(pName, true, CosmeticShopSystem.GetSelectedPlayerColor(), BotDifficulty.Normal, 0f, 0, bodyColorIndex: CosmeticShopSystem.GetSelectedColorIndex());
            AllCombatants.Add(player);
            LocalPlayer = player;

            var startWeapon = ItemCustomizationSystem.IsWeaponEnabled("ar_m4a1")
                ? WeaponDatabase.Instance.GetWeapon("ar_m4a1")
                : WeaponDatabase.Instance.GetRandomWeapon(allowHighTier: true, allowMelee: true);
            if (startWeapon != null)
            {
                ItemRarity startRar = startWeapon.isRelic ? ItemRarity.Relic : ItemCustomizationSystem.GetHighestEnabledRarity(includeRelic: false);
                player.Inventory.TryAddWeapon(startWeapon, startRar, startWeapon.magazineSize, false, pGo.transform.position);
                player.Inventory.AddAmmo(startWeapon.ammoType, 999);
            }
            foreach (AmmoType at in System.Enum.GetValues(typeof(AmmoType)))
            {
                if (at != AmmoType.None && at != AmmoType.Consumable)
                    player.Inventory.AddAmmo(at, 999);
            }

            // Spawn 6 Target Dummies at short, medium, and long range
            Vector2[] dummyPos =
            {
                new Vector2(-4f, 4f), new Vector2(-4f, -4f),
                new Vector2(6f, 6f), new Vector2(6f, 0f), new Vector2(6f, -6f),
                new Vector2(16f, 0f)
            };
            for (int i = 0; i < dummyPos.Length; i++)
            {
                SpawnRangeDummy(dummyPos[i], i + 1);
            }

            GameObject wsGo = new GameObject("ShootingRangeUpgradeStation");
            wsGo.transform.SetParent(_matchRoot);
            wsGo.transform.position = new Vector2(-18.5f, 5.5f);
            wsGo.AddComponent<WeaponUpgradeStation>().Initialize();

            if (Camera.main != null)
            {
                Camera.main.orthographicSize = 11.5f;
                Camera.main.transform.position = new Vector3(-14f, 0f, -15f);
            }

            UI.ShowShootingRangeHud();
        }

        private void SpawnRangeDummy(Vector2 pos, int idx)
        {
            GameObject dGo = new GameObject($"TargetDummy_{idx}");
            dGo.transform.SetParent(_matchRoot);
            dGo.transform.position = pos;
            var dummy = dGo.AddComponent<CharacterEntity>();
            dummy.Initialize($"Ziel-{idx}", false, new Color(0.88f, 0.42f, 0.24f), BotDifficulty.Entspannt, 0f, 99 + idx);
            if (dummy.Bot != null) Destroy(dummy.Bot);
            AllCombatants.Add(dummy);
        }

        private void CreateRangeBox(string name, Vector2 pos, Vector2 size, Color col, int order, bool solid)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_matchRoot);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = col;
            sr.sortingOrder = order;
            if (solid)
            {
                go.tag = "Wall";
                go.AddComponent<BoxCollider2D>();
            }
        }

        private void SpawnSupplyDrop()
        {
            Vector2 center = StormZone != null ? StormZone.CurrentCenter : Vector2.zero;
            float r = StormZone != null ? Mathf.Max(8f, StormZone.CurrentRadius * 0.55f) : 45f;
            Vector2 pos = center + Random.insideUnitCircle * r;
            SpawnSupplyDropAt(pos, broadcast: true);
        }

        public void SpawnSupplyDropAt(Vector2 pos, bool broadcast)
        {
            GameObject go = new GameObject("SupplyDrop");
            if (_matchRoot != null) go.transform.SetParent(_matchRoot);
            go.transform.position = pos;
            var chest = go.AddComponent<LootChest>();
            chest.Initialize(supplyDrop: true);
            ActiveSupplyDrops.Add(chest);
            Physics2D.SyncTransforms();
            Projectile.SpawnImpactSparks(pos, Vector2.up, new Color(0.35f, 0.90f, 1f), 14);
            UI?.PushKillFeed("SUPPLY DROP gelandet!");
#if UNITY_RELAY_ENABLED
            if (broadcast && NetSession != null && NetSession.Role == NetSessionRole.Host && RelayMatchSync.Instance != null)
                RelayMatchSync.Instance.BroadcastSupplyDrop(pos);
#endif
        }

        public void NotifyGunfire(Vector2 pos, float radius, CharacterEntity shooter)
        {
            NotifyRemoteGunfirePing(pos, radius, shooter);

            float rSq = radius * radius;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsAlive || c.IsHumanPlayer || c == shooter) continue;
                if (((Vector2)c.transform.position - pos).sqrMagnitude <= rSq)
                {
                    if (c.Bot != null) c.Bot.OnHearGunfire(pos);
                }
            }
        }

        public void NotifyRemoteGunfirePing(Vector2 pos, float radius, CharacterEntity shooter)
        {
            if (LocalPlayer != null && LocalPlayer.IsAlive && shooter != LocalPlayer)
            {
                float pingRadius = radius * 1.45f;
                if (((Vector2)LocalPlayer.transform.position - pos).sqrMagnitude <= pingRadius * pingRadius)
                {
                    UI?.Minimap?.AddGunfirePing(pos);
                }
            }
        }

        public bool HasAliveTeammate(CharacterEntity entity, bool excludeDowned = false)
        {
            if (entity == null) return false;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || c == entity || !c.IsAlive || !c.IsSameTeam(entity)) continue;
                if (excludeDowned && c.IsDowned) continue;
                return true;
            }
            return false;
        }

        private CharacterEntity GetFirstAliveTeammate(CharacterEntity entity)
        {
            if (entity == null) return null;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c != null && c != entity && c.IsAlive && c.IsSameTeam(entity))
                    return c;
            }
            return null;
        }

        private bool HasAnyAliveRemoteHuman()
        {
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c != null && c.IsAlive && c.IsRemoteHuman)
                    return true;
            }
            return false;
        }

        public void ApplyNetworkAliveCount(int alive)
        {
            AliveCount = Mathf.Max(0, alive);
        }

        public void ApplyNetworkMatchEnd(bool victory, int placement, string killerName, int kills, float damage, float duration, int assists = 0)
        {
            if (_localEndScreenShown || State == GameState.Lobby) return;
            _localEndScreenShown = true;
            int finalAssists = Mathf.Max(assists, LocalPlayer != null ? LocalPlayer.Assists : 0);
            if (IsEndlessRoyaleMode)
            {
                TriggerEndlessRoundTransition(victory, placement, killerName, kills, damage, duration, finalAssists);
                return;
            }
            RecordCareerStats(victory, kills, placement, finalAssists);
            State = victory ? GameState.Victory : GameState.Defeat;
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            int sf = LocalPlayer != null ? LocalPlayer.ShotsFired : 0;
            int sh = LocalPlayer != null ? LocalPlayer.ShotsHit : 0;
            int co = LocalPlayer != null ? LocalPlayer.ChestsOpened : 0;
            UI.ShowEndScreen(victory, placement, killerName, kills, damage, duration, sf, sh, co, finalAssists);
        }

        public void ApplyNetworkTdmScores(int[] scores)
        {
            if (scores == null) return;
            int len = Mathf.Min(scores.Length, TdmTeamKills.Length);
            for (int i = 0; i < len; i++)
                TdmTeamKills[i] = Mathf.Max(0, scores[i]);
        }

        public void ApplyNetworkDominationZones(sbyte[] owners, byte[] progressPct, byte contestedMask)
        {
            if (!IsDominationMode || owners == null || progressPct == null) return;
            for (int i = 0; i < 3; i++)
            {
                int prevOwner = DominationZones[i].ownerTeam;
                DominationZones[i].ownerTeam = owners[i];
                DominationZones[i].progress = Mathf.Clamp01(progressPct[i] / 100f);
                DominationZones[i].contested = (contestedMask & (1 << i)) != 0;
                if (prevOwner != owners[i] && LocalPlayer != null && LocalPlayer.IsAlive && !LocalPlayer.IsDropping &&
                    owners[i] == LocalPlayer.TeamId &&
                    ((Vector2)LocalPlayer.transform.position - DominationZones[i].position).sqrMagnitude <= DominationZoneRadius * DominationZoneRadius)
                {
                    ProgressionQuestSystem.RecordDominationCapture();
                }
            }
            UpdateDominationVisuals();
        }

        private void InitializeDominationZones()
        {
            string[] labels = { "A", "B", "C" };
            var pts = MapGenerator.DominationZonePositions;
            for (int i = 0; i < 3; i++)
            {
                Vector2 pos = (pts != null && i < pts.Length) ? pts[i] : Vector2.zero;
                DominationZones[i] = new DominationZoneState
                {
                    label = labels[i],
                    position = pos,
                    ownerTeam = -1,
                    capturingTeam = -1,
                    progress = 0f,
                    contested = false
                };

                GameObject root = new GameObject($"DomZone_{labels[i]}");
                root.transform.SetParent(_matchRoot);
                root.transform.position = pos;

                float diameter = DominationZoneRadius * 2f;
                GameObject floorGo = new GameObject("Floor");
                floorGo.transform.SetParent(root.transform, false);
                floorGo.transform.localScale = new Vector3(diameter * 1.15f, diameter * 1.15f, 1f);
                var fSr = floorGo.AddComponent<SpriteRenderer>();
                fSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                fSr.sortingOrder = -29;
                _domFloorSr[i] = fSr;

                GameObject ringGo = new GameObject("OuterRing");
                ringGo.transform.SetParent(root.transform, false);
                ringGo.transform.localScale = new Vector3(diameter, diameter, 1f);
                var rSr = ringGo.AddComponent<SpriteRenderer>();
                rSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
                rSr.sortingOrder = -28;
                _domRingSr[i] = rSr;

                GameObject progGo = new GameObject("ProgRing");
                progGo.transform.SetParent(root.transform, false);
                progGo.transform.localScale = Vector3.zero;
                var pSr = progGo.AddComponent<SpriteRenderer>();
                pSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
                pSr.sortingOrder = -27;
                _domProgSr[i] = pSr;

                GameObject lblGo = new GameObject("Label");
                lblGo.transform.SetParent(root.transform, false);
                lblGo.transform.localPosition = new Vector3(0f, DominationZoneRadius + 0.65f, 0f);
                lblGo.transform.localScale = new Vector3(0.11f, 0.11f, 1f);
                var tm = lblGo.AddComponent<TextMesh>();
                tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.fontSize = 48;
                tm.fontStyle = FontStyle.Bold;
                tm.alignment = TextAlignment.Center;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.text = labels[i];
                var mr = lblGo.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 50;
                _domLabelTm[i] = tm;
            }
            UpdateDominationVisuals();
        }

        private void UpdateDominationZonesSimulation()
        {
            if (!IsDominationMode || State != GameState.Playing) return;

            bool dirtySync = false;
            float rSq = DominationZoneRadius * DominationZoneRadius;

            for (int z = 0; z < 3; z++)
            {
                var zone = DominationZones[z];
                int c0 = 0, c1 = 0;
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var c = AllCombatants[i];
                    if (c == null || !c.IsAlive || c.IsDowned || c.IsDropping) continue;
                    if (((Vector2)c.transform.position - zone.position).sqrMagnitude <= rSq)
                    {
                        if (c.TeamId == 0) c0++;
                        else if (c.TeamId == 1) c1++;
                    }
                }

                bool wasContested = zone.contested;
                if (c0 > 0 && c1 > 0)
                {
                    zone.contested = true;
                }
                else
                {
                    zone.contested = false;
                    int capTeam = c0 > 0 ? 0 : (c1 > 0 ? 1 : -1);
                    int capCount = Mathf.Max(c0, c1);
                    if (capTeam >= 0)
                    {
                        float speed = 0.21f + 0.06f * Mathf.Min(3, capCount - 1);
                        if (zone.ownerTeam == capTeam)
                        {
                            zone.capturingTeam = capTeam;
                            if (zone.progress < 1f)
                                zone.progress = Mathf.Min(1f, zone.progress + speed * 1.4f * Time.deltaTime);
                        }
                        else if (zone.ownerTeam >= 0)
                        {
                            // Neutralize enemy zone first
                            zone.capturingTeam = capTeam;
                            zone.progress -= speed * Time.deltaTime;
                            if (zone.progress <= 0f)
                            {
                                zone.ownerTeam = -1;
                                zone.progress = 0f;
                                dirtySync = true;
                                UI.PushKillFeed($"Zone {zone.label} wurde neutralisiert!");
                            }
                        }
                        else
                        {
                            // Neutral -> capture for capTeam (reset progress if opposing team had partial progress)
                            if (zone.capturingTeam >= 0 && zone.capturingTeam != capTeam && zone.progress > 0f)
                            {
                                zone.progress -= speed * 1.3f * Time.deltaTime;
                                if (zone.progress <= 0f)
                                {
                                    zone.progress = 0f;
                                    zone.capturingTeam = capTeam;
                                }
                            }
                            else
                            {
                                zone.capturingTeam = capTeam;
                                zone.progress += speed * Time.deltaTime;
                                if (zone.progress >= 1f)
                                {
                                    zone.progress = 1f;
                                    zone.ownerTeam = capTeam;
                                    dirtySync = true;
                                    string capMsg = $"{GetTdmTeamName(capTeam)} erobert Zone {zone.label}!";
                                    UI.PushKillFeed(capMsg);
                                    if (LocalPlayer != null && LocalPlayer.TeamId == capTeam)
                                    {
                                        SoundLibrary.PlayUi("pickup", 0.62f, 0.03f);
                                        if (LocalPlayer.IsAlive && !LocalPlayer.IsDropping &&
                                            ((Vector2)LocalPlayer.transform.position - zone.position).sqrMagnitude <= rSq)
                                        {
                                            ProgressionQuestSystem.RecordDominationCapture();
                                        }
                                    }
#if UNITY_RELAY_ENABLED
                                    if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                                        RelayMatchSync.Instance?.BroadcastKillFeed(capMsg, AliveCount);
#endif
                                }
                            }
                        }
                    }
                    else if (zone.ownerTeam < 0 && zone.progress > 0f)
                    {
                        zone.progress = Mathf.Max(0f, zone.progress - 0.06f * Time.deltaTime);
                        if (zone.progress <= 0f) zone.capturingTeam = -1;
                    }
                }

                if (zone.contested != wasContested) dirtySync = true;
                DominationZones[z] = zone;
            }

            // Held zones award continuous domination points
            _domScoreTickTimer += Time.deltaTime;
            if (_domScoreTickTimer >= 1.15f)
            {
                _domScoreTickTimer -= 1.15f;
                for (int z = 0; z < 3; z++)
                {
                    int owner = DominationZones[z].ownerTeam;
                    if (owner >= 0 && owner < 2)
                    {
                        TdmTeamKills[owner]++;
                        dirtySync = true;
                    }
                }

                for (int t = 0; t < 2; t++)
                {
                    if (TdmTeamKills[t] >= DominationScoreTarget)
                    {
#if UNITY_RELAY_ENABLED
                        if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                            RelayMatchSync.Instance?.BroadcastTdmScores(TdmTeamKills);
#endif
                        EndTdmMatch(t);
                        return;
                    }
                }
            }

#if UNITY_RELAY_ENABLED
            _domNetSyncTimer += Time.deltaTime;
            if (NetSession != null && NetSession.Role == NetSessionRole.Host && (dirtySync || _domNetSyncTimer >= 0.25f))
            {
                _domNetSyncTimer = 0f;
                RelayMatchSync.Instance?.BroadcastTdmScores(TdmTeamKills);
            }
#else
            _ = dirtySync;
#endif
        }

        private void UpdateDominationVisuals()
        {
            for (int i = 0; i < 3; i++)
            {
                var z = DominationZones[i];
                Color col = z.ownerTeam >= 0 ? GetTdmTeamColor(z.ownerTeam) : new Color(0.72f, 0.76f, 0.84f);
                if (z.contested)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                    col = Color.Lerp(col, new Color(1f, 0.78f, 0.20f), pulse);
                }

                if (_domFloorSr[i] != null)
                    _domFloorSr[i].color = new Color(col.r, col.g, col.b, z.ownerTeam >= 0 ? 0.22f : 0.14f);
                if (_domRingSr[i] != null)
                    _domRingSr[i].color = new Color(col.r, col.g, col.b, 0.90f);
                if (_domProgSr[i] != null)
                {
                    float s = DominationZoneRadius * 2f * Mathf.Clamp01(z.progress);
                    _domProgSr[i].transform.localScale = new Vector3(s, s, 1f);
                    Color pCol = (z.ownerTeam < 0 && z.capturingTeam >= 0) ? GetTdmTeamColor(z.capturingTeam) : col;
                    _domProgSr[i].color = new Color(pCol.r, pCol.g, pCol.b, 0.75f);
                }
                if (_domLabelTm[i] != null)
                {
                    if (z.contested)
                        _domLabelTm[i].text = $"{z.label}  [UMKÄMPFT]";
                    else if (z.progress > 0.02f && z.progress < 0.99f)
                        _domLabelTm[i].text = $"{z.label}  {Mathf.RoundToInt(z.progress * 100f)}%";
                    else
                        _domLabelTm[i].text = z.label;
                    _domLabelTm[i].color = col;
                }
            }
        }

        public void ReportElimination(CharacterEntity victim, CharacterEntity killer, bool stormDeath)
        {
            if (State != GameState.Playing && State != GameState.Defeat) return;

            if (IsShootingRange)
            {
                // Auto-respawn destroyed target dummies in Shooting Range
                if (victim != null && !victim.IsHumanPlayer)
                    StartCoroutine(RespawnRangeDummyRoutine(victim.transform.position));
                return;
            }

            if (IsLobbyDemo)
            {
                AliveCount = Mathf.Max(0, AliveCount - 1);
                if (AliveCount <= 1)
                    StartCoroutine(RestartLobbyDemoDelayed());
                return;
            }

            if (NetSession != null && NetSession.Role == NetSessionRole.Client) return;

            if (IsFfaMode)
            {
                string ffaMsg = killer != null && killer != victim
                    ? (stormDeath ? $"{killer.PlayerName} drängt {victim.PlayerName} in die Zone" : $"{killer.PlayerName} hat {victim.PlayerName} eliminiert")
                    : (stormDeath ? $"{victim.PlayerName} ist im Sturm gefallen" : $"{victim.PlayerName} eliminiert");
                UI.PushKillFeed(ffaMsg);
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance?.BroadcastKillFeed(ffaMsg, AliveCount);
#endif
                if (killer != null && killer != victim)
                {
                    if (IsGunGameMode && killer.GunGameTier >= GunGameLadder.Length)
                    {
                        EndFfaTargetMatch(killer, isGunGame: true);
                        return;
                    }
                    if (!IsGunGameMode && FfaKillTarget > 0 && killer.Kills >= FfaKillTarget)
                    {
                        EndFfaTargetMatch(killer, isGunGame: false);
                        return;
                    }
                }

                if (victim.IsHumanPlayer)
                    LocalRespawnSecondsLeft = 2.5f;
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host && victim.IsRemoteHuman)
                    RelayMatchSync.Instance?.SendRespawnTimerToClient(victim.NetworkOwnerClientId, 2.5f);
#endif
                StartCoroutine(FfaRespawnRoutine(victim, 2.5f));
                return;
            }

            if (IsTdmMode)
            {
                if (!IsDominationMode && killer != null && killer != victim && !killer.IsSameTeam(victim) && killer.TeamId >= 0 && killer.TeamId < TdmTeamCount)
                    TdmTeamKills[killer.TeamId]++;

                string tdmMsg = killer != null && killer != victim
                    ? (stormDeath ? $"{killer.PlayerName} [{GetTdmTeamName(killer.TeamId)}] drängt {victim.PlayerName} in die Zone" : $"{killer.PlayerName} [{GetTdmTeamName(killer.TeamId)}] eliminiert {victim.PlayerName}")
                    : $"{victim.PlayerName} eliminiert";
                UI.PushKillFeed(tdmMsg);
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                {
                    RelayMatchSync.Instance?.BroadcastKillFeed(tdmMsg, AliveCount);
                    if (!IsDominationMode)
                        RelayMatchSync.Instance?.BroadcastTdmScores(TdmTeamKills);
                }
#endif
                if (!IsDominationMode && killer != null && killer.TeamId >= 0 && killer.TeamId < TdmTeamCount && TdmTeamKills[killer.TeamId] >= TdmKillTarget)
                {
                    EndTdmMatch(killer.TeamId);
                    return;
                }

                if (victim.IsHumanPlayer)
                    LocalRespawnSecondsLeft = 2.5f;
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host && victim.IsRemoteHuman)
                    RelayMatchSync.Instance?.SendRespawnTimerToClient(victim.NetworkOwnerClientId, 2.5f);
#endif
                StartCoroutine(FfaRespawnRoutine(victim, 2.5f));
                return;
            }

            // In Duo/Trio/Squad: if no standing teammate remains, force-finish any crawled/downed teammates so the team wipes cleanly!
            if (SelectedTeamMode != TeamMode.Solo && !HasAliveTeammate(victim, excludeDowned: true))
            {
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var mate = AllCombatants[i];
                    if (mate != null && mate != victim && mate.IsAlive && mate.IsDowned && mate.IsSameTeam(victim))
                        mate.ForceFinishFromTeamWipe(killer, stormDeath);
                }
            }

            // In Duo/Trio/Squad: if at least one teammate is still alive, schedule 60s respawn!
            if (SelectedTeamMode != TeamMode.Solo && HasAliveTeammate(victim, excludeDowned: false))
            {
                string msgRespawn = killer != null && killer != victim
                    ? (stormDeath
                        ? $"{killer.PlayerName} drängt {victim.PlayerName} in die Zone (Respawn in 60s)"
                        : $"{killer.PlayerName} hat {victim.PlayerName} gefinisht (Respawn in 60s)")
                    : (stormDeath
                        ? $"{victim.PlayerName} im Sturm gefallen (Respawn in 60s)"
                        : $"{victim.PlayerName} eliminiert (Respawn in 60s)");
                UI.PushKillFeed(msgRespawn);
                if (victim.IsHumanPlayer)
                    LocalRespawnSecondsLeft = 60f;
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                {
                    RelayMatchSync.Instance?.BroadcastKillFeed(msgRespawn, AliveCount);
                    if (victim.IsRemoteHuman)
                        RelayMatchSync.Instance?.SendRespawnTimerToClient(victim.NetworkOwnerClientId, 60f);
                }
#endif
                StartCoroutine(TeamRespawnRoutine(victim, 60f));
                return;
            }

            RecountAlive();
            int placement = SelectedTeamMode == TeamMode.Solo ? AliveCount + 1 : AliveTeamsCount + 1;

            string msg = killer != null && killer != victim
                ? (stormDeath
                    ? $"{killer.PlayerName} drängt {victim.PlayerName} in die Zone"
                    : $"{killer.PlayerName} hat {victim.PlayerName} eliminiert")
                : (stormDeath
                    ? $"{victim.PlayerName} ist im Sturm gefallen"
                    : $"{victim.PlayerName} eliminiert");
            UI.PushKillFeed(msg);
#if UNITY_RELAY_ENABLED
            bool isHost = NetSession != null && NetSession.Role == NetSessionRole.Host;
            if (isHost)
                RelayMatchSync.Instance?.BroadcastKillFeed(msg, AliveCount);

            // Notify wiped remote human players of Defeat
            if (isHost)
            {
                string killerLabel = killer != null && killer != victim
                    ? (stormDeath ? $"{killer.PlayerName} (Zone)" : killer.PlayerName)
                    : "";
                if (victim.IsRemoteHuman)
                {
                    RelayMatchSync.Instance?.SendMatchEndToClient(victim.NetworkOwnerClientId, false, placement, killerLabel, victim.Kills, victim.DamageDealt, Time.time - _matchStartTime, victim.Assists);
                }
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var mate = AllCombatants[i];
                    if (mate != null && mate != victim && mate.IsRemoteHuman && !mate.IsAlive && mate.IsSameTeam(victim) && !HasAliveTeammate(mate, excludeDowned: false))
                        RelayMatchSync.Instance?.SendMatchEndToClient(mate.NetworkOwnerClientId, false, placement, killerLabel, mate.Kills, mate.DamageDealt, Time.time - _matchStartTime, mate.Assists);
                }
            }
#endif

            bool localTeamWiped = LocalPlayer != null && !LocalPlayer.IsAlive && !HasAliveTeammate(LocalPlayer, excludeDowned: false);
            if ((victim.IsHumanPlayer || localTeamWiped) && !_localEndScreenShown)
            {
                _localEndScreenShown = true;
                int finalKills = LocalPlayer != null ? LocalPlayer.Kills : victim.Kills;
                int finalAssists = LocalPlayer != null ? LocalPlayer.Assists : victim.Assists;
                float finalDmg = LocalPlayer != null ? LocalPlayer.DamageDealt : victim.DamageDealt;
                int sf = LocalPlayer != null ? LocalPlayer.ShotsFired : 0;
                int sh = LocalPlayer != null ? LocalPlayer.ShotsHit : 0;
                int co = LocalPlayer != null ? LocalPlayer.ChestsOpened : 0;
                string localKillerName = killer != null && killer != victim
                    ? (stormDeath ? $"{killer.PlayerName} (Zone)" : killer.PlayerName)
                    : null;
                SpectateTarget = GetFirstAliveTeammate(LocalPlayer) ?? killer;

                bool waitRemote = NetSession != null && NetSession.Role == NetSessionRole.Host && HasAnyAliveRemoteHuman();
                if (IsEndlessRoyaleMode && !waitRemote)
                {
                    TriggerEndlessRoundTransition(false, placement, localKillerName, finalKills, finalDmg, Time.time - _matchStartTime, finalAssists);
                    return;
                }

                RecordCareerStats(victory: false, kills: finalKills, placement: placement, assists: finalAssists);
                if (IsEndlessRoyaleMode && waitRemote)
                {
                    FogOfWar?.SetFogActive(false);
                    UI.ShowEndlessRoundTransition(false, placement, localKillerName, finalKills, EndlessRoundCount, 0f, waitingForHostOrLobby: true);
                    return;
                }

                UI.ShowEndScreen(false, placement, localKillerName, finalKills, finalDmg, Time.time - _matchStartTime, sf, sh, co, finalAssists);

                // Keep Host simulation alive if remote human clients are still fighting!
                if (!waitRemote)
                {
                    State = GameState.Defeat;
                    FogOfWar?.SetFogActive(false);
                }
                else
                {
                    FogOfWar?.SetFogActive(false);
                }
                return;
            }

            // Check if only one team remains alive in the entire match
            int survivingTeam = -1;
            bool multipleTeamsAlive = false;
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsAlive) continue;
                if (survivingTeam < 0) survivingTeam = c.TeamId;
                else if (c.TeamId != survivingTeam) { multipleTeamsAlive = true; break; }
            }

            if (!multipleTeamsAlive && survivingTeam >= 0)
            {
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                {
                    for (int i = 0; i < AllCombatants.Count; i++)
                    {
                        var c = AllCombatants[i];
                        if (c != null && c.IsRemoteHuman && c.TeamId == survivingTeam)
                            RelayMatchSync.Instance?.SendMatchEndToClient(c.NetworkOwnerClientId, true, 1, "", c.Kills, c.DamageDealt, Time.time - _matchStartTime, c.Assists);
                    }
                }
#endif
                if (IsEndlessRoyaleMode)
                {
                    bool localWin = LocalPlayer != null && LocalPlayer.TeamId == survivingTeam;
                    int lKills = LocalPlayer != null ? LocalPlayer.Kills : 0;
                    int lAssists = LocalPlayer != null ? LocalPlayer.Assists : 0;
                    float lDmg = LocalPlayer != null ? LocalPlayer.DamageDealt : 0f;
                    if (!localWin && _localEndScreenShown)
                    {
                        // Host already recorded local defeat while spectating remote humans; now trigger next round for everyone!
                        StartEndlessNextRoundLoopOnly();
                    }
                    else
                    {
                        _localEndScreenShown = true;
                        TriggerEndlessRoundTransition(localWin, localWin ? 1 : 2, null, lKills, lDmg, Time.time - _matchStartTime, lAssists);
                    }
                    return;
                }

                if (LocalPlayer != null && LocalPlayer.TeamId == survivingTeam && !_localEndScreenShown)
                {
                    _localEndScreenShown = true;
                    RecordCareerStats(victory: true, kills: LocalPlayer.Kills, placement: 1, assists: LocalPlayer.Assists);
                    State = GameState.Victory;
                    StormZone.StopZone();
                    FogOfWar?.SetFogActive(false);
                    UI.ShowEndScreen(true, 1, null, LocalPlayer.Kills, LocalPlayer.DamageDealt, Time.time - _matchStartTime, LocalPlayer.ShotsFired, LocalPlayer.ShotsHit, LocalPlayer.ChestsOpened, LocalPlayer.Assists);
                }
                else if (NetSession != null && NetSession.Role == NetSessionRole.Host && _localEndScreenShown)
                {
                    State = GameState.Defeat;
                    StormZone.StopZone();
                }
            }
        }

        private System.Collections.IEnumerator RespawnRangeDummyRoutine(Vector2 pos)
        {
            yield return new WaitForSeconds(1.2f);
            if (!IsShootingRange || State != GameState.Playing) yield break;
            SpawnRangeDummy(pos, Random.Range(1, 99));
        }

        private Vector2 FindSafeTeamRespawnPoint(Vector2 anchorPos)
        {
            for (int r = 0; r < 2; r++)
            {
                float radius = r == 0 ? 2.2f : 3.4f;
                for (int i = 0; i < 12; i++)
                {
                    float ang = (i / 12f) * Mathf.PI * 2f + r * 0.26f;
                    Vector2 cand = anchorPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
                    if (!MapGenerator.IsInsidePlayableMap(cand, 2.5f)) continue;
                    var hit = Physics2D.OverlapCircle(cand, 0.55f);
                    if (hit == null || hit.isTrigger)
                        return cand;
                }
            }
            return anchorPos;
        }

        private System.Collections.IEnumerator TeamRespawnRoutine(CharacterEntity victim, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (State != GameState.Playing || victim == null) yield break;

            var anchor = GetFirstAliveTeammate(victim);
            if (anchor == null) yield break;

            Vector2 spawnPos = FindSafeTeamRespawnPoint(anchor.transform.position);
            victim.RespawnAt(spawnPos);
            if (victim == LocalPlayer)
            {
                SpectateTarget = null;
                LocalRespawnSecondsLeft = 0f;
                FogOfWar?.Initialize(LocalPlayer.transform);
                if (Camera.main != null)
                    Camera.main.transform.position = new Vector3(spawnPos.x, spawnPos.y, -15f);
            }
            string backMsg = $"{victim.PlayerName} ist zurück im Kampf!";
            UI.PushKillFeed(backMsg);
#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
            {
                RelayMatchSync.Instance?.BroadcastRespawn(victim.CombatantIndex, spawnPos);
                RelayMatchSync.Instance?.BroadcastKillFeed(backMsg, AliveCount);
            }
#endif
        }

        private void EndTdmMatch(int winningTeam)
        {
            if (_localEndScreenShown) return;
            string winnerName = GetTdmTeamName(winningTeam);
            float duration = Time.time - _matchStartTime;

            int GetTeamPlacement(int teamId)
            {
                if (teamId == winningTeam) return 1;
                int better = 0;
                int myScore = (teamId >= 0 && teamId < TdmTeamCount) ? TdmTeamKills[teamId] : 0;
                for (int t = 0; t < TdmTeamCount; t++)
                {
                    if (t != teamId && TdmTeamKills[t] > myScore) better++;
                }
                return Mathf.Max(2, 1 + better);
            }

#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
            {
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var c = AllCombatants[i];
                    if (c == null || !c.IsRemoteHuman) continue;
                    bool clientWin = c.TeamId == winningTeam;
                    RelayMatchSync.Instance?.SendMatchEndToClient(c.NetworkOwnerClientId, clientWin, GetTeamPlacement(c.TeamId), winnerName, c.Kills, c.DamageDealt, duration, c.Assists);
                }
            }
#endif
            _localEndScreenShown = true;
            bool localWin = LocalPlayer != null && LocalPlayer.TeamId == winningTeam;
            int localKills = LocalPlayer != null ? LocalPlayer.Kills : 0;
            int localAssists = LocalPlayer != null ? LocalPlayer.Assists : 0;
            float localDmg = LocalPlayer != null ? LocalPlayer.DamageDealt : 0f;
            int sf = LocalPlayer != null ? LocalPlayer.ShotsFired : 0;
            int sh = LocalPlayer != null ? LocalPlayer.ShotsHit : 0;
            int co = LocalPlayer != null ? LocalPlayer.ChestsOpened : 0;
            int localPlace = LocalPlayer != null ? GetTeamPlacement(LocalPlayer.TeamId) : 2;
            RecordCareerStats(localWin, localKills, localPlace, localAssists);
            State = localWin ? GameState.Victory : GameState.Defeat;
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            UI.ShowEndScreen(localWin, localPlace, winnerName, localKills, localDmg, duration, sf, sh, co, localAssists);
        }

        public void NotifyGunGameKill(CharacterEntity killer)
        {
            if (!IsGunGameMode || killer == null || State != GameState.Playing) return;
            int nextTier = killer.GunGameTier + 1;
            if (nextTier >= GunGameLadder.Length)
            {
                killer.EquipGunGameTierWeapon(GunGameLadder.Length - 1);
                // Set GunGameTier past ladder end so ReportElimination finishes the match
                EndFfaTargetMatch(killer, isGunGame: true);
                return;
            }
            killer.EquipGunGameTierWeapon(nextTier);
            if (killer == LocalPlayer)
            {
                string nextId = GetGunGameWeaponId(nextTier);
                string nextName = WeaponDatabase.Instance.GetWeapon(nextId)?.displayName ?? nextId;
                UI?.PushKillFeed($"WAFFEN-AUFSTIEG ({nextTier + 1}/{GunGameLadder.Length}): {nextName}");
                SoundLibrary.PlayUi("rank_up", 0.56f, 0.03f);
            }
        }

        private void EndFfaTargetMatch(CharacterEntity winner, bool isGunGame)
        {
            if (_localEndScreenShown || winner == null) return;
            float duration = Time.time - _matchStartTime;
            string winnerName = string.IsNullOrEmpty(winner.PlayerName) ? "Spieler" : winner.PlayerName;

            int GetFfaPlacement(CharacterEntity target)
            {
                if (target == null) return AllCombatants.Count;
                if (target == winner) return 1;
                int better = 0;
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var o = AllCombatants[i];
                    if (o == null || o == target) continue;
                    if (o.Kills > target.Kills || (o.Kills == target.Kills && o.DamageDealt > target.DamageDealt))
                        better++;
                }
                return Mathf.Max(2, 1 + better);
            }

#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
            {
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var c = AllCombatants[i];
                    if (c == null || !c.IsRemoteHuman) continue;
                    bool clientWin = c == winner;
                    RelayMatchSync.Instance?.SendMatchEndToClient(c.NetworkOwnerClientId, clientWin, GetFfaPlacement(c), winnerName, c.Kills, c.DamageDealt, duration, c.Assists);
                }
            }
#endif
            _localEndScreenShown = true;
            bool localWin = LocalPlayer != null && LocalPlayer == winner;
            int localKills = LocalPlayer != null ? LocalPlayer.Kills : 0;
            int localAssists = LocalPlayer != null ? LocalPlayer.Assists : 0;
            float localDmg = LocalPlayer != null ? LocalPlayer.DamageDealt : 0f;
            int sf = LocalPlayer != null ? LocalPlayer.ShotsFired : 0;
            int sh = LocalPlayer != null ? LocalPlayer.ShotsHit : 0;
            int co = LocalPlayer != null ? LocalPlayer.ChestsOpened : 0;
            int localPlace = GetFfaPlacement(LocalPlayer);
            RecordCareerStats(localWin, localKills, localPlace, localAssists);
            State = localWin ? GameState.Victory : GameState.Defeat;
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            UI.ShowEndScreen(localWin, localPlace, winnerName, localKills, localDmg, duration, sf, sh, co, localAssists);
        }

        private void SnapshotEndlessAugments()
        {
            _endlessSavedAugments.Clear();
            if (LocalPlayer != null)
            {
                foreach (var kv in LocalPlayer.Augments)
                    _endlessSavedAugments[kv.Key] = kv.Value;
                _endlessSavedPendingAugments = LocalPlayer.PendingAugmentChoices;
            }
            for (int i = 0; i < AllCombatants.Count; i++)
            {
                var c = AllCombatants[i];
                if (c == null || !c.IsRemoteHuman) continue;
                var dict = new Dictionary<AugmentId, int>();
                foreach (var kv in c.Augments)
                    dict[kv.Key] = kv.Value;
                _endlessSavedRemoteAugments[c.NetworkOwnerClientId] = dict;
            }
        }

        private void TriggerEndlessRoundTransition(bool victory, int placement, string killerName, int kills, float dmg, float duration, int assists)
        {
            SnapshotEndlessAugments();
            RecordCareerStats(victory, kills, placement, assists);
            StormZone.StopZone();
            FogOfWar?.SetFogActive(false);
            State = victory ? GameState.Victory : GameState.Defeat;

            bool isClient = NetSession != null && NetSession.Role == NetSessionRole.Client;
            const float delay = 3.2f;
            UI.ShowEndlessRoundTransition(victory, placement, killerName, kills, EndlessRoundCount, delay, waitingForHostOrLobby: isClient);

            if (!isClient)
                StartEndlessNextRoundLoopOnly(delay);
        }

        private void StartEndlessNextRoundLoopOnly(float delay = 3.2f)
        {
            if (_endlessNextRoundCoroutine != null)
                StopCoroutine(_endlessNextRoundCoroutine);
            _endlessNextRoundCoroutine = StartCoroutine(EndlessNextRoundRoutine(delay));
        }

        private System.Collections.IEnumerator EndlessNextRoundRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            _endlessNextRoundCoroutine = null;
            if (!IsEndlessRoyaleMode || State == GameState.Lobby) yield break;
            if (NetSession != null && NetSession.Role == NetSessionRole.Client) yield break;

            EndlessRoundCount++;
            string pName = NetSession != null
                ? NetSession.GetLocalPreferredPlayerName(PlayerPrefs.GetString("CR_PlayerName", "Spieler"))
                : PlayerPrefs.GetString("CR_PlayerName", "Spieler");
            StartMatch(pName, SelectedDifficulty, TeamMode.Solo, isFfa: false, tdmTeams: 0, isDomination: false, matchMode: MatchModeType.EndlessRoyale, preserveEndlessProgress: true);
        }

        private System.Collections.IEnumerator FfaRespawnRoutine(CharacterEntity victim, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (State != GameState.Playing || (!IsFfaMode && !IsTdmMode) || victim == null) yield break;

            Vector2 spawnPos = IsTdmMode ? FindTdmRespawnPoint(victim.TeamId) : FindFfaRespawnPoint();
            victim.RespawnAt(spawnPos, 0f);
            if (victim == LocalPlayer)
            {
                SpectateTarget = null;
                FogOfWar?.Initialize(LocalPlayer.transform);
                if (Camera.main != null)
                    Camera.main.transform.position = new Vector3(spawnPos.x, spawnPos.y, -15f);
            }
#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                RelayMatchSync.Instance?.BroadcastRespawn(victim.CombatantIndex, spawnPos);
#endif
        }

        private Vector2 FindTdmRespawnPoint(int teamId)
        {
            var zones = MapGenerator.TdmSpawnZones;
            if (zones == null || zones.Count == 0)
                return MapGenerator.FindClearPoint(1.2f);

            int clampedTeam = Mathf.Clamp(teamId, 0, _tdmActiveBaseIndex.Length - 1);
            int curBase = Mathf.Clamp(_tdmActiveBaseIndex[clampedTeam], 0, zones.Count - 1);

            float allyCheckRadius = TdmTeamCount == 2 ? 15f : 18f;
            float enemyNearRadius = TdmTeamCount == 2 ? 17f : 20f;
            float flipTriggerMinDist = TdmTeamCount == 2 ? 13.5f : 16f;
            float unsafeSpawnDist = TdmTeamCount == 2 ? 11.5f : 14f;
            float safeOppBaseDist = TdmTeamCount == 2 ? 16f : 19f;

            void EvalZone(int zIdx, out float minEnemyDistSq, out int nearEnemies, out int nearAllies)
            {
                Vector2 zCenter = zones[zIdx].center;
                minEnemyDistSq = float.MaxValue;
                nearEnemies = 0;
                nearAllies = 0;
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var other = AllCombatants[i];
                    if (other == null || !other.IsAlive) continue;
                    float dSq = ((Vector2)other.transform.position - zCenter).sqrMagnitude;
                    if (other.TeamId == teamId)
                    {
                        if (dSq < allyCheckRadius * allyCheckRadius) nearAllies++;
                    }
                    else
                    {
                        if (dSq < minEnemyDistSq) minEnemyDistSq = dSq;
                        if (dSq < enemyNearRadius * enemyNearRadius) nearEnemies++;
                    }
                }
            }

            EvalZone(curBase, out float curMinEnemySq, out int curNearEnemies, out _);
            int chosenZone = curBase;

            // Fixed team base holds until enemy pressure forces a tactical Spawn-Flip
            if (curMinEnemySq < flipTriggerMinDist * flipTriggerMinDist || curNearEnemies >= 2)
            {
                float bestScore = float.NegativeInfinity;
                for (int z = 0; z < zones.Count; z++)
                {
                    EvalZone(z, out float minESq, out int nearE, out int nearA);
                    float score = Mathf.Min(minESq, 54f * 54f);
                    if (minESq < unsafeSpawnDist * unsafeSpawnDist) score -= 5000f;
                    if (nearE >= 2) score -= 2400f * nearE;
                    score += nearA * 180f;

                    // Classic East <-> West flip preference when main opposite base is clear
                    if (TdmTeamCount == 2 && curBase < 2 && z == (1 - curBase) && nearE == 0 && minESq >= safeOppBaseDist * safeOppBaseDist)
                        score += 650f;

                    // Avoid flipping directly on top of another team's actively held base
                    for (int ot = 0; ot < TdmTeamCount; ot++)
                    {
                        if (ot != clampedTeam && _tdmActiveBaseIndex[ot] == z && nearE > 0)
                            score -= 900f;
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        chosenZone = z;
                    }
                }

                if (chosenZone != curBase)
                {
                    _tdmActiveBaseIndex[clampedTeam] = chosenZone;
                    if (Time.time - _lastTdmFlipAnnounceTime > 12f)
                    {
                        _lastTdmFlipAnnounceTime = Time.time;
                        string flipMsg = $"SPAWN-FLIP! {GetTdmTeamName(teamId)} -> {zones[chosenZone].label}";
                        UI.PushKillFeed(flipMsg);
#if UNITY_RELAY_ENABLED
                        if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                            RelayMatchSync.Instance?.BroadcastKillFeed(flipMsg, AliveCount);
#endif
                    }
                }
            }

            var targetZone = zones[chosenZone];
            if (targetZone.pads != null && targetZone.pads.Length > 0)
            {
                Vector2 bestPad = targetZone.pads[0];
                float bestPadScore = float.NegativeInfinity;
                int startIdx = Random.Range(0, targetZone.pads.Length);
                for (int p = 0; p < targetZone.pads.Length; p++)
                {
                    Vector2 cand = targetZone.pads[(startIdx + p) % targetZone.pads.Length];
                    if (Physics2D.OverlapCircle(cand, 0.55f) != null) continue;
                    float minESq = float.MaxValue;
                    for (int i = 0; i < AllCombatants.Count; i++)
                    {
                        var other = AllCombatants[i];
                        if (other == null || !other.IsAlive || other.TeamId == teamId) continue;
                        float dSq = ((Vector2)other.transform.position - cand).sqrMagnitude;
                        if (dSq < minESq) minESq = dSq;
                    }
                    if (minESq > bestPadScore)
                    {
                        bestPadScore = minESq;
                        bestPad = cand;
                    }
                }
                return bestPad;
            }
            return targetZone.center;
        }

        private Vector2 FindFfaRespawnPoint()
        {
            Vector2 best = MapGenerator.FindClearPoint(1.2f);
            float bestMinDistSq = -1f;
            for (int c = 0; c < 18; c++)
            {
                Vector2 cand = MapGenerator.FindClearPoint(1.2f);
                float minDistSq = float.MaxValue;
                for (int i = 0; i < AllCombatants.Count; i++)
                {
                    var other = AllCombatants[i];
                    if (other == null || !other.IsAlive) continue;
                    float dSq = ((Vector2)other.transform.position - cand).sqrMagnitude;
                    if (dSq < minDistSq) minDistSq = dSq;
                }
                if (minDistSq > bestMinDistSq)
                {
                    bestMinDistSq = minDistSq;
                    best = cand;
                }
            }
            return best;
        }

        private void MaintainFfaGroundWeapons()
        {
            if (IsGunGameMode) return;
            const int targetFloorWeapons = 56;
            const int targetFloorHeals = 12;

            var pickups = FindObjectsByType<PickupItem>(FindObjectsSortMode.None);
            int weaponCount = 0;
            int healCount = 0;
            for (int i = 0; i < pickups.Length; i++)
            {
                var p = pickups[i];
                if (p == null) continue;
                if (p.kind == PickupKind.Weapon) weaponCount++;
                else if (p.kind == PickupKind.Heal) healCount++;
            }

            Vector2 PickArenaDropPoint()
            {
                if (IsTdmMode)
                {
                    float r = Random.value;
                    if (r < 0.35f)
                    {
                        Vector2 cand = MapGenerator.TdmCenter + Random.insideUnitCircle * 10f;
                        if (MapGenerator.IsInsidePlayableMap(cand, 3f) && Physics2D.OverlapCircle(cand, 0.9f) == null)
                            return cand;
                    }
                    else if (r < 0.72f && MapGenerator.TdmRouteNodes.Count > 0)
                    {
                        Vector2 node = MapGenerator.TdmRouteNodes[Random.Range(0, MapGenerator.TdmRouteNodes.Count)] + Random.insideUnitCircle * 4f;
                        if (MapGenerator.IsInsidePlayableMap(node, 3f) && Physics2D.OverlapCircle(node, 0.9f) == null)
                            return node;
                    }
                }
                return MapGenerator.FindClearPoint(1.1f);
            }

            bool spawnedAny = false;
            int neededWeapons = Mathf.Clamp(targetFloorWeapons - weaponCount, 0, 8);
            for (int i = 0; i < neededWeapons; i++)
            {
                Vector2 pos = PickArenaDropPoint();
                if (!WeaponDatabase.Instance.RollLootWeaponAndRarity(isChest: false, isSupplyDrop: false, allowHighTier: Random.value < 0.42f, allowMelee: true, out var w, out var rar))
                    continue;
                int amt = w.maxStackCount > 1 ? Random.Range(1, w.maxStackCount + 1) : w.magazineSize;
                PickupItem.SpawnWeapon(pos, w, rar, amt);
                spawnedAny = true;
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance?.ReportItemDropped(pos, (int)PickupKind.Weapon, w.id, (int)rar, amt, (int)AmmoType.None);
#endif
            }

            int neededHeals = Mathf.Clamp(targetFloorHeals - healCount, 0, 3);
            for (int i = 0; i < neededHeals; i++)
            {
                Vector2 pos = MapGenerator.FindClearPoint(1.0f);
                var h = WeaponDatabase.Instance.GetRandomHeal();
                if (h == null) continue;
                int count = h.healType switch
                {
                    HealType.Bandage => 3,
                    HealType.MiniShield => 2,
                    HealType.ChugSplash => 2,
                    HealType.MedMist => 2,
                    _ => 1
                };
                PickupItem.SpawnHeal(pos, h, count);
                spawnedAny = true;
#if UNITY_RELAY_ENABLED
                if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance?.ReportItemDropped(pos, (int)PickupKind.Heal, h.id, (int)h.rarity, count, (int)AmmoType.None);
#endif
            }

            if (spawnedAny)
                Physics2D.SyncTransforms();
        }

        private void RefreshArenaGroundLoot()
        {
            if (State != GameState.Playing || IsLobbyDemo || IsShootingRange) return;
            if ((!IsFfaMode && !IsTdmMode) || IsGunGameMode) return;
            if (MapGenerator == null) return;

            var existing = FindObjectsByType<PickupItem>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null)
                {
                    PickupItem.ActivePickups.Remove(existing[i]);
                    Destroy(existing[i].gameObject);
                }
            }
            PickupItem.ActivePickups.Clear();

            Physics2D.autoSyncTransforms = true;
            MapGenerator.SpawnArenaRefreshLoot(IsTdmMode, IsDominationMode);
            Physics2D.SyncTransforms();
            Physics2D.autoSyncTransforms = false;

            UI?.PushKillFeed("Neue Waffen & Items wurden auf der Karte verteilt!");
            if (LocalPlayer != null && LocalPlayer.IsAlive)
                SoundLibrary.Play2D("pickup", 0.35f, 0.04f);

#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
                RelayMatchSync.Instance?.BroadcastArenaLootRefresh();
#endif
        }

        private void RecordCareerStats(bool victory, int kills, int placement = 1, int assists = 0)
        {
            PlayerPrefs.SetInt("CR_Matches", PlayerPrefs.GetInt("CR_Matches", 0) + 1);
            PlayerPrefs.SetInt("CR_Kills", PlayerPrefs.GetInt("CR_Kills", 0) + kills);
            PlayerPrefs.SetInt("CR_Assists", PlayerPrefs.GetInt("CR_Assists", 0) + Mathf.Max(0, assists));
            if (victory)
                PlayerPrefs.SetInt("CR_Wins", PlayerPrefs.GetInt("CR_Wins", 0) + 1);
            PlayerPrefs.Save();

            if (SelectedDifficulty == BotDifficulty.Ranked)
                RankedSystem.ApplyMatchResult(victory, kills, Time.time - _matchStartTime);
            else
                RankedSystem.ClearLastMatchReport();

            ProgressionQuestSystem.RecordMatchFinished(victory, !IsTdmMode && !IsFfaMode && !IsDominationMode);
            CosmeticShopSystem.AwardMatchCoins(victory, kills, SelectedDifficulty, placement, IsTdmMode, assists, IsFfaMode, isFfaTargetMatch: IsFfaMode && FfaKillTarget > 0, matchMode: CurrentMatchMode);
            ProgressionQuestSystem.FinalizeMatchReport();
        }

        public void ActivateTdmKillstreak(CharacterEntity caller, TdmKillstreakType type, Vector2 targetPos, bool fromNetwork = false)
        {
            if (!IsTdmMode || State != GameState.Playing || caller == null) return;

            if (type == TdmKillstreakType.OrbitalStrike)
            {
                ActivateOrbitalStrikes(caller, new List<Vector2> { targetPos }, fromNetwork);
                return;
            }

            bool isClient = NetSession != null && NetSession.Role == NetSessionRole.Client && !IsLobbyDemo;
            if (!fromNetwork && isClient)
            {
                if (type == TdmKillstreakType.CombatOverdrive)
                    caller.ActivateCombatOverdrive(16f);
                else if (caller.IsHumanPlayer)
                    SoundLibrary.Play2D("shield_hit", 0.55f, 0.08f);
#if UNITY_RELAY_ENABLED
                RelayMatchSync.Instance?.SendClientTriggerKillstreak(caller.CombatantIndex, (byte)type, targetPos);
#endif
                return;
            }

            // Clamp strike target inside playable map
            if (MapGenerator != null)
            {
                float limit = Mathf.Max(8f, MapGenerator.HalfSize - 4f);
                targetPos.x = Mathf.Clamp(targetPos.x, -limit, limit);
                targetPos.y = Mathf.Clamp(targetPos.y, -limit, limit);
            }

            var def = TdmKillstreakDatabase.Get(type);
            string feedMsg = $"{caller.PlayerName} [{GetTdmTeamName(caller.TeamId)}] aktiviert: {def.title.ToUpper()}!";
            UI?.PushKillFeed(feedMsg);
            float eventParam = 0f;

            switch (type)
            {
                case TdmKillstreakType.ReconUav:
                    eventParam = 20f;
                    SetTdmTeamUav(caller.TeamId, eventParam);
                    if (LocalPlayer != null && LocalPlayer.TeamId == caller.TeamId)
                        SoundLibrary.Play2D("pickup", 0.55f, 0.04f);
                    break;

                case TdmKillstreakType.CarePackage:
                    Vector2 dropPos = TdmKillstreakExecutor.FindNearbyCarePackageSpot(caller.transform.position);
                    targetPos = dropPos;
                    SpawnSupplyDropAt(dropPos, broadcast: true);
                    break;

                case TdmKillstreakType.MortarAirstrike:
                    StartCoroutine(TdmKillstreakExecutor.ExecuteBombardmentRoutine(caller, targetPos, isOrbital: false, isVisualOnly: false));
                    break;

                case TdmKillstreakType.CombatOverdrive:
                    eventParam = 16f;
                    caller.ActivateCombatOverdrive(eventParam);
                    break;
            }

#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
            {
                RelayMatchSync.Instance?.BroadcastKillFeed(feedMsg, AliveCount);
                RelayMatchSync.Instance?.BroadcastKillstreakEvent(caller.CombatantIndex, (byte)type, targetPos, eventParam);
            }
#endif
        }

        public void ActivateOrbitalStrikes(CharacterEntity caller, List<Vector2> rawTargets, bool fromNetwork = false)
        {
            if (!IsTdmMode || State != GameState.Playing || caller == null || rawTargets == null || rawTargets.Count == 0) return;

            var clampedTargets = new List<Vector2>(Mathf.Min(3, rawTargets.Count));
            float limit = MapGenerator != null ? Mathf.Max(8f, MapGenerator.HalfSize - 4f) : 140f;
            for (int i = 0; i < rawTargets.Count && i < 3; i++)
            {
                Vector2 pt = rawTargets[i];
                pt.x = Mathf.Clamp(pt.x, -limit, limit);
                pt.y = Mathf.Clamp(pt.y, -limit, limit);
                clampedTargets.Add(pt);
            }

            bool isClient = NetSession != null && NetSession.Role == NetSessionRole.Client && !IsLobbyDemo;
            if (!fromNetwork && isClient)
            {
                if (caller.IsHumanPlayer)
                    SoundLibrary.Play2D("shield_hit", 0.58f, 0.08f);
#if UNITY_RELAY_ENABLED
                RelayMatchSync.Instance?.SendClientTriggerKillstreak(caller.CombatantIndex, (byte)TdmKillstreakType.OrbitalStrike, clampedTargets);
#endif
                return;
            }

            var def = TdmKillstreakDatabase.Get(TdmKillstreakType.OrbitalStrike);
            string feedMsg = $"{caller.PlayerName} [{GetTdmTeamName(caller.TeamId)}] aktiviert: {def.title.ToUpper()} ({clampedTargets.Count}x)!";
            UI?.PushKillFeed(feedMsg);

            StartCoroutine(TdmKillstreakExecutor.ExecuteOrbitalTargetsRoutine(caller, clampedTargets, isVisualOnly: false));

#if UNITY_RELAY_ENABLED
            if (NetSession != null && NetSession.Role == NetSessionRole.Host)
            {
                RelayMatchSync.Instance?.BroadcastKillFeed(feedMsg, AliveCount);
                RelayMatchSync.Instance?.BroadcastKillstreakEvent(caller.CombatantIndex, (byte)TdmKillstreakType.OrbitalStrike, clampedTargets, 0f);
            }
#endif
        }

        public void ApplyNetworkKillstreakEvent(CharacterEntity caller, TdmKillstreakType type, List<Vector2> targets, float param)
        {
            if (!IsTdmMode || State != GameState.Playing || caller == null) return;
            Vector2 targetPos = (targets != null && targets.Count > 0) ? targets[0] : Vector2.zero;

            switch (type)
            {
                case TdmKillstreakType.ReconUav:
                    SetTdmTeamUav(caller.TeamId, param > 0.1f ? param : 20f);
                    if (LocalPlayer != null && LocalPlayer.TeamId == caller.TeamId)
                        SoundLibrary.Play2D("pickup", 0.52f, 0.04f);
                    break;

                case TdmKillstreakType.CarePackage:
                    Projectile.SpawnImpactSparks(targetPos, Vector2.up, new Color(0.35f, 0.94f, 0.56f), 14);
                    break;

                case TdmKillstreakType.MortarAirstrike:
                    StartCoroutine(TdmKillstreakExecutor.ExecuteBombardmentRoutine(caller, targetPos, isOrbital: false, isVisualOnly: true));
                    break;

                case TdmKillstreakType.CombatOverdrive:
                    if (caller != LocalPlayer || !caller.IsOverdriveActive)
                        caller.ActivateCombatOverdrive(param > 0.1f ? param : 16f);
                    break;

                case TdmKillstreakType.OrbitalStrike:
                    StartCoroutine(TdmKillstreakExecutor.ExecuteOrbitalTargetsRoutine(caller, targets, isVisualOnly: true));
                    break;
            }
        }
    }
}
