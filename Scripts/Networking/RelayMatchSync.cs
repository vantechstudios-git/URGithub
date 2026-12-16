#if UNITY_RELAY_ENABLED
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Prefab-free Netcode CustomMessagingManager sync for Unity Relay Multiplayer (Solo, Duo, Squad).
    /// Handles MTU-safe chunked 20 Hz state snapshots, Storm sync, gunfire VFX sync, chest/pickup sync,
    /// heal/revive forwarding, match-end distribution, and 250ms LagCompensationSystem hit validation.
    /// </summary>
    public class RelayMatchSync : MonoBehaviour
    {
        public static RelayMatchSync Instance { get; private set; }

        private const string MsgLobbyInfo = "SR_LobbyInfo";
        private const string MsgStartMatch = "SR_StartMatch";
        private const string MsgClientState = "SR_ClientState";
        private const string MsgSnapshots = "SR_Snapshots";
        private const string MsgStormState = "SR_StormState";
        private const string MsgChestOpen = "SR_ChestOpen";
        private const string MsgPickupClaim = "SR_PickupClaim";
        private const string MsgDropItem = "SR_DropItem";
        private const string MsgPropHit = "SR_PropHit";
        private const string MsgShieldHit = "SR_ShieldHit";
        private const string MsgPlaceShield = "SR_PlaceShield";
        private const string MsgDoorToggle = "SR_DoorToggle";
        private const string MsgFireEvent = "SR_FireEvent";
        private const string MsgClientHit = "SR_ClientHit";
        private const string MsgClientHeal = "SR_ClientHeal";
        private const string MsgClientRevive = "SR_ClientRevive";
        private const string MsgSupplyDrop = "SR_SupplyDrop";
        private const string MsgKillFeed = "SR_KillFeed";
        private const string MsgMatchEnd = "SR_MatchEnd";
        private const string MsgRespawn = "SR_Respawn";
        private const string MsgRespawnTimer = "SR_RespawnTimer";
        private const string MsgSquadPing = "SR_SquadPing";
        private const string MsgClientHello = "SR_ClientHello";
        private const string MsgReturnLobby = "SR_ReturnLobby";
        private const string MsgKillConfirm = "SR_KillConfirm";
        private const string MsgChooseAugment = "SR_ChooseAugment";
        private const string MsgTdmScores = "SR_TdmScores";
        private const string MsgKillstreakActivate = "SR_KsActivate";
        private const string MsgKillstreakEvent = "SR_KsEvent";
        private const string MsgArenaLootRefresh = "SR_ArenaLoot";
        private const string MsgChestLoot = "SR_ChestLoot";
        private const string MsgRelicRegistry = "SR_RelicReg";
        private const string MsgRevokeItem = "SR_RevokeItem";
        private const string MsgRelicDepleted = "SR_RelicDepl";

        private float _snapshotTimer;
        private float _stormSyncTimer;
        private float _clientSendTimer;
        private float _relicSyncTimer;
        private CustomMessagingManager _registeredCmm;

        private struct RemoteNetState
        {
            public Vector2 pos;
            public Vector2 vel;
            public Vector2 aim;
            public float recvUnscaledTime;
            public bool initialized;
        }

        private readonly Dictionary<int, RemoteNetState> _remoteNetStates = new Dictionary<int, RemoteNetState>(80);
        private readonly Dictionary<string, int> _hostRelicHolders = new Dictionary<string, int>(16);
        private readonly HashSet<string> _hostFloorRelics = new HashSet<string>();

        private bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        private bool IsConnected => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        public void ClearMatchSyncCaches()
        {
            _remoteNetStates.Clear();
            _hostRelicHolders.Clear();
            _hostFloorRelics.Clear();
            _relicSyncTimer = 0f;
            WeaponDatabase.ClearSyncedMatchRelics();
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
        }

        private void OnDestroy()
        {
            ResetSessionState();
        }

        public void RegisterHandlers()
        {
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.CustomMessagingManager == null)
                return;
            var cmm = NetworkManager.Singleton.CustomMessagingManager;
            if (_registeredCmm == cmm) return;

            ResetSessionState();
            cmm.RegisterNamedMessageHandler(MsgLobbyInfo, OnLobbyInfoMsg);
            cmm.RegisterNamedMessageHandler(MsgStartMatch, OnStartMatchMsg);
            cmm.RegisterNamedMessageHandler(MsgClientState, OnClientStateMsg);
            cmm.RegisterNamedMessageHandler(MsgSnapshots, OnSnapshotsMsg);
            cmm.RegisterNamedMessageHandler(MsgStormState, OnStormStateMsg);
            cmm.RegisterNamedMessageHandler(MsgChestOpen, OnChestOpenMsg);
            cmm.RegisterNamedMessageHandler(MsgPickupClaim, OnPickupClaimMsg);
            cmm.RegisterNamedMessageHandler(MsgDropItem, OnDropItemMsg);
            cmm.RegisterNamedMessageHandler(MsgPropHit, OnPropHitMsg);
            cmm.RegisterNamedMessageHandler(MsgShieldHit, OnShieldHitMsg);
            cmm.RegisterNamedMessageHandler(MsgPlaceShield, OnPlaceShieldMsg);
            cmm.RegisterNamedMessageHandler(MsgDoorToggle, OnDoorToggleMsg);
            cmm.RegisterNamedMessageHandler(MsgFireEvent, OnFireEventMsg);
            cmm.RegisterNamedMessageHandler(MsgClientHit, OnClientHitMsg);
            cmm.RegisterNamedMessageHandler(MsgClientHeal, OnClientHealMsg);
            cmm.RegisterNamedMessageHandler(MsgClientRevive, OnClientReviveMsg);
            cmm.RegisterNamedMessageHandler(MsgSupplyDrop, OnSupplyDropMsg);
            cmm.RegisterNamedMessageHandler(MsgKillFeed, OnKillFeedMsg);
            cmm.RegisterNamedMessageHandler(MsgMatchEnd, OnMatchEndMsg);
            cmm.RegisterNamedMessageHandler(MsgRespawn, OnRespawnMsg);
            cmm.RegisterNamedMessageHandler(MsgRespawnTimer, OnRespawnTimerMsg);
            cmm.RegisterNamedMessageHandler(MsgSquadPing, OnSquadPingMsg);
            cmm.RegisterNamedMessageHandler(MsgClientHello, OnClientHelloMsg);
            cmm.RegisterNamedMessageHandler(MsgReturnLobby, OnReturnLobbyMsg);
            cmm.RegisterNamedMessageHandler(MsgKillConfirm, OnKillConfirmMsg);
            cmm.RegisterNamedMessageHandler(MsgChooseAugment, OnChooseAugmentMsg);
            cmm.RegisterNamedMessageHandler(MsgTdmScores, OnTdmScoresMsg);
            cmm.RegisterNamedMessageHandler(MsgKillstreakActivate, OnKillstreakActivateMsg);
            cmm.RegisterNamedMessageHandler(MsgKillstreakEvent, OnKillstreakEventMsg);
            cmm.RegisterNamedMessageHandler(MsgArenaLootRefresh, OnArenaLootRefreshMsg);
            cmm.RegisterNamedMessageHandler(MsgChestLoot, OnChestLootMsg);
            cmm.RegisterNamedMessageHandler(MsgRelicRegistry, OnRelicRegistryMsg);
            cmm.RegisterNamedMessageHandler(MsgRevokeItem, OnRevokeItemMsg);
            cmm.RegisterNamedMessageHandler(MsgRelicDepleted, OnRelicDepletedMsg);
            _registeredCmm = cmm;
        }

        public void ResetSessionState()
        {
            ClearMatchSyncCaches();
            if (_registeredCmm != null)
            {
                _registeredCmm.UnregisterNamedMessageHandler(MsgLobbyInfo);
                _registeredCmm.UnregisterNamedMessageHandler(MsgStartMatch);
                _registeredCmm.UnregisterNamedMessageHandler(MsgClientState);
                _registeredCmm.UnregisterNamedMessageHandler(MsgSnapshots);
                _registeredCmm.UnregisterNamedMessageHandler(MsgStormState);
                _registeredCmm.UnregisterNamedMessageHandler(MsgChestOpen);
                _registeredCmm.UnregisterNamedMessageHandler(MsgPickupClaim);
                _registeredCmm.UnregisterNamedMessageHandler(MsgDropItem);
                _registeredCmm.UnregisterNamedMessageHandler(MsgPropHit);
                _registeredCmm.UnregisterNamedMessageHandler(MsgShieldHit);
                _registeredCmm.UnregisterNamedMessageHandler(MsgPlaceShield);
                _registeredCmm.UnregisterNamedMessageHandler(MsgDoorToggle);
                _registeredCmm.UnregisterNamedMessageHandler(MsgFireEvent);
                _registeredCmm.UnregisterNamedMessageHandler(MsgClientHit);
                _registeredCmm.UnregisterNamedMessageHandler(MsgClientHeal);
                _registeredCmm.UnregisterNamedMessageHandler(MsgClientRevive);
                _registeredCmm.UnregisterNamedMessageHandler(MsgSupplyDrop);
                _registeredCmm.UnregisterNamedMessageHandler(MsgKillFeed);
                _registeredCmm.UnregisterNamedMessageHandler(MsgMatchEnd);
                _registeredCmm.UnregisterNamedMessageHandler(MsgRespawn);
                _registeredCmm.UnregisterNamedMessageHandler(MsgRespawnTimer);
                _registeredCmm.UnregisterNamedMessageHandler(MsgSquadPing);
                _registeredCmm.UnregisterNamedMessageHandler(MsgClientHello);
                _registeredCmm.UnregisterNamedMessageHandler(MsgReturnLobby);
                _registeredCmm.UnregisterNamedMessageHandler(MsgKillConfirm);
                _registeredCmm.UnregisterNamedMessageHandler(MsgChooseAugment);
                _registeredCmm.UnregisterNamedMessageHandler(MsgTdmScores);
                _registeredCmm.UnregisterNamedMessageHandler(MsgKillstreakActivate);
                _registeredCmm.UnregisterNamedMessageHandler(MsgKillstreakEvent);
                _registeredCmm.UnregisterNamedMessageHandler(MsgArenaLootRefresh);
                _registeredCmm.UnregisterNamedMessageHandler(MsgChestLoot);
                _registeredCmm.UnregisterNamedMessageHandler(MsgRelicRegistry);
                _registeredCmm.UnregisterNamedMessageHandler(MsgRevokeItem);
                _registeredCmm.UnregisterNamedMessageHandler(MsgRelicDepleted);
                _registeredCmm = null;
            }
        }

        private void Update()
        {
            if (!IsConnected) return;
            RegisterHandlers();

            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing || gm.IsLobbyDemo) return;

            UpdateRemoteDeadReckoning(gm);

            if (IsServer)
            {
                _snapshotTimer -= Time.deltaTime;
                if (_snapshotTimer <= 0f)
                {
                    _snapshotTimer = 0.033f; // 30 Hz chunked host -> clients sync
                    BroadcastCombatantSnapshots();
                }

                _stormSyncTimer -= Time.deltaTime;
                if (_stormSyncTimer <= 0f)
                {
                    _stormSyncTimer = 0.25f; // 4 Hz storm sync
                    BroadcastStormState();
                }

                _relicSyncTimer -= Time.deltaTime;
                if (_relicSyncTimer <= 0f)
                {
                    _relicSyncTimer = 0.50f; // 2 Hz authoritative Relic match registry sync
                    ReconcileAndBroadcastRelicRegistry();
                }
            }
            else if (gm.LocalPlayer != null && gm.LocalPlayer.IsAlive)
            {
                _clientSendTimer -= Time.deltaTime;
                if (_clientSendTimer <= 0f)
                {
                    _clientSendTimer = 0.033f; // 30 Hz client -> host state sync
                    var lp = gm.LocalPlayer;
                    int idx = lp.CombatantIndex >= 0 ? lp.CombatantIndex : gm.AllCombatants.IndexOf(lp);
                    if (idx >= 0)
                    {
                        var slot = lp.Inventory.ActiveSlot;
                        int weaponIdx = slot.itemType == SlotItemType.Weapon ? WeaponDatabase.Instance.GetWeaponIndex(slot.itemId) : -1;
                        byte actionFlags = (byte)((lp.IsReloading ? 2 : 0) | (lp.IsHealing ? 4 : 0) | (lp.IsSprinting ? 8 : 0) | (lp.IsDashing ? 16 : 0) | (lp.IsBurning ? 64 : 0));
                        short healIdx = lp.IsHealing ? (short)WeaponDatabase.Instance.GetHealIndex(lp.ActiveHealId) : (short)-1;
                        SendClientStateToServer(idx, lp.transform.position, lp.CurrentVelocity, lp.AimDirection, weaponIdx, actionFlags, healIdx);
                    }
                }
            }
        }

        private void UpdateRemoteDeadReckoning(GameManager gm)
        {
            var all = gm.AllCombatants;
            if (all == null || all.Count == 0) return;

            float dt = Time.deltaTime;
            float nowUnscaled = Time.unscaledTime;
            float maxExtrap = IsServer ? 0.11f : 0.14f;
            float posSmooth = 1f - Mathf.Exp(-(IsServer ? 24f : 20f) * dt);
            float aimSmooth = 1f - Mathf.Exp(-24f * dt);

            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || !c.IsAlive || c == gm.LocalPlayer) continue;
                if (IsServer && !c.IsRemoteHuman) continue;
                if (!_remoteNetStates.TryGetValue(i, out var st) || !st.initialized) continue;

                float age = Mathf.Clamp(nowUnscaled - st.recvUnscaledTime, 0f, maxExtrap);
                Vector2 targetPos = c.IsDropping ? st.pos : (st.pos + st.vel * age);
                Vector2 curPos = c.transform.position;
                float distSq = (targetPos - curPos).sqrMagnitude;

                if (distSq > 7.5f * 7.5f)
                    c.transform.position = targetPos;
                else
                    c.transform.position = Vector2.Lerp(curPos, targetPos, posSmooth);

                if (st.aim.sqrMagnitude > 0.001f)
                {
                    Vector2 blendedAim = Vector2.Lerp(c.AimDirection, st.aim, aimSmooth);
                    if (blendedAim.sqrMagnitude > 0.001f)
                        c.AimDirection = blendedAim.normalized;
                }
            }
        }

        private void SendToAllRemoteClients(string msgName, FastBufferWriter writer, NetworkDelivery delivery, ulong excludeClientId = ulong.MaxValue)
        {
            if (!IsConnected || NetworkManager.Singleton == null) return;
            var cmm = NetworkManager.Singleton.CustomMessagingManager;
            var clients = NetworkManager.Singleton.ConnectedClientsIds;
            for (int i = 0; i < clients.Count; i++)
            {
                ulong cid = clients[i];
                if (cid != NetworkManager.ServerClientId && cid != excludeClientId)
                    cmm.SendNamedMessage(msgName, cid, writer, delivery);
            }
        }

        // ────────────────────── LOBBY & MATCH START ──────────────────────

        public void BroadcastLobbyInfo(int connectedCount)
        {
            if (!IsServer || !IsConnected) return;
            var net = NetworkSessionManager.Instance;
            var members = net != null ? net.LobbyMembers : null;
            int mCount = members != null ? Mathf.Min(members.Count, 12) : 0;
            byte hostMode = net != null ? (byte)net.HostedTeamMode : (byte)TeamMode.Solo;
            byte hostIsFfa = net != null && net.HostedIsFfa ? (byte)1 : (byte)0;
            byte hostTdmTeams = net != null
                ? (byte)((Mathf.Clamp(net.HostedTdmTeams, 0, 4) & 0x0F) | (net.HostedIsDomination ? 0x80 : 0))
                : (byte)0;
            byte hostMatchMode = net != null ? (byte)net.HostedMatchMode : (byte)MatchModeType.Royale;
            using var writer = new FastBufferWriter(32 + mCount * 72, Allocator.Temp);
            writer.WriteValueSafe(connectedCount);
            writer.WriteValueSafe(hostMode);
            writer.WriteValueSafe(hostIsFfa);
            writer.WriteValueSafe(hostTdmTeams);
            writer.WriteValueSafe(hostMatchMode);
            writer.WriteValueSafe(mCount);
            for (int i = 0; i < mCount; i++)
                writer.WriteValueSafe(new FixedString64Bytes(members[i] ?? ""));
            SendToAllRemoteClients(MsgLobbyInfo, writer, NetworkDelivery.Reliable);
        }

        private void OnLobbyInfoMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out int count);
            reader.ReadValueSafe(out byte hostModeByte);
            reader.ReadValueSafe(out byte hostFfaByte);
            reader.ReadValueSafe(out byte hostTdmByte);
            reader.ReadValueSafe(out byte hostMatchModeByte);
            reader.ReadValueSafe(out int mCount);
            var names = new string[mCount];
            for (int i = 0; i < mCount; i++)
            {
                reader.ReadValueSafe(out FixedString64Bytes fs);
                names[i] = fs.ToString();
            }
            bool hostDom = (hostTdmByte & 0x80) != 0;
            int hostTdm = hostTdmByte & 0x0F;
            NetworkSessionManager.Instance?.ApplyClientLobbyInfo(count, names, (TeamMode)hostModeByte, hostFfaByte != 0, hostTdm, hostDom, (MatchModeType)hostMatchModeByte);
        }

        public void SendClientHello(string playerName, int colorIndex = 0, int accessoryIndex = 0, int rankedTier = -1, int killFxIndex = 0, int runTrailIndex = 0, int dashTrailIndex = 0, int tracerIndex = 0)
        {
            if (IsServer || !IsConnected) return;
            using var writer = new FastBufferWriter(88, Allocator.Temp);
            writer.WriteValueSafe(new FixedString64Bytes(SafeTruncate(playerName ?? "Spieler", 40)));
            writer.WriteValueSafe((byte)Mathf.Clamp(colorIndex, 0, 255));
            writer.WriteValueSafe((byte)Mathf.Clamp(accessoryIndex, 0, 255));
            writer.WriteValueSafe((sbyte)Mathf.Clamp(rankedTier, -1, 6));
            writer.WriteValueSafe((byte)Mathf.Clamp(killFxIndex, 0, 255));
            writer.WriteValueSafe((byte)Mathf.Clamp(runTrailIndex, 0, 255));
            writer.WriteValueSafe((byte)Mathf.Clamp(dashTrailIndex, 0, 255));
            writer.WriteValueSafe((byte)Mathf.Clamp(tracerIndex, 0, 255));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgClientHello, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnClientHelloMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out FixedString64Bytes fs);
            reader.ReadValueSafe(out byte colorIdx);
            reader.ReadValueSafe(out byte accIdx);
            reader.ReadValueSafe(out sbyte rankedTier);
            reader.ReadValueSafe(out byte killFxIdx);
            reader.ReadValueSafe(out byte runTrailIdx);
            reader.ReadValueSafe(out byte dashTrailIdx);
            reader.ReadValueSafe(out byte tracerIdx);
            NetworkSessionManager.Instance?.RegisterClientProfile(senderClientId, fs.ToString(), colorIdx, accIdx, rankedTier, killFxIdx, runTrailIdx, dashTrailIdx, tracerIdx);
        }

        public void StartMatchClientRpc(int mapSeed, int difficultyInt, int teamModeInt, int humanTeamIndex, ulong[] clientIds, bool isFfa = false, int tdmTeams = 0, bool isDomination = false, byte matchModeByte = 0, int endlessRound = 0)
        {
            if (!IsServer || !IsConnected) return;
            int count = clientIds != null ? clientIds.Length : 0;
            var net = NetworkSessionManager.Instance;
            ItemCustomizationSystem.GetLocalMasks(WeaponDatabase.Instance.weapons, out ulong disabledWLo, out ulong disabledWHi, out byte disabledRMask);
            using var writer = new FastBufferWriter(72 + count * 92, Allocator.Temp);
            writer.WriteValueSafe(mapSeed);
            writer.WriteValueSafe(difficultyInt);
            writer.WriteValueSafe(teamModeInt);
            writer.WriteValueSafe(isFfa ? (byte)1 : (byte)0);
            byte encodedTdm = (byte)((Mathf.Clamp(tdmTeams, 0, 4) & 0x0F) | (isDomination ? 0x80 : 0));
            writer.WriteValueSafe(encodedTdm);
            writer.WriteValueSafe(matchModeByte);
            writer.WriteValueSafe((ushort)Mathf.Clamp(endlessRound, 0, 65535));
            writer.WriteValueSafe(humanTeamIndex);
            writer.WriteValueSafe(disabledWLo);
            writer.WriteValueSafe(disabledWHi);
            writer.WriteValueSafe(disabledRMask);
            writer.WriteValueSafe(count);
            for (int i = 0; i < count; i++)
            {
                ulong cid = clientIds[i];
                writer.WriteValueSafe(cid);
                NetworkSessionManager.ClientProfile prof = default;
                bool hasProf = net != null && net.TryGetClientProfile(cid, out prof);
                writer.WriteValueSafe(new FixedString64Bytes(SafeTruncate(hasProf ? prof.displayName : $"Spieler_{cid}", 40)));
                writer.WriteValueSafe((byte)(hasProf ? Mathf.Clamp(prof.colorIndex, 0, 255) : 0));
                writer.WriteValueSafe((byte)(hasProf ? Mathf.Clamp(prof.accessoryIndex, 0, 255) : 0));
                writer.WriteValueSafe((sbyte)(hasProf ? Mathf.Clamp(prof.rankedTier, -1, 6) : -1));
                writer.WriteValueSafe((byte)(hasProf ? Mathf.Clamp(prof.killFxIndex, 0, 255) : 0));
                writer.WriteValueSafe((byte)(hasProf ? Mathf.Clamp(prof.runTrailIndex, 0, 255) : 0));
                writer.WriteValueSafe((byte)(hasProf ? Mathf.Clamp(prof.dashTrailIndex, 0, 255) : 0));
                writer.WriteValueSafe((byte)(hasProf ? Mathf.Clamp(prof.tracerIndex, 0, 255) : 0));
            }

            SendToAllRemoteClients(MsgStartMatch, writer, NetworkDelivery.Reliable);
        }

        private void OnStartMatchMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out int mapSeed);
            reader.ReadValueSafe(out int diffInt);
            reader.ReadValueSafe(out int modeInt);
            reader.ReadValueSafe(out byte isFfaByte);
            reader.ReadValueSafe(out byte tdmTeamsByte);
            reader.ReadValueSafe(out byte matchModeByte);
            reader.ReadValueSafe(out ushort endlessRound);
            reader.ReadValueSafe(out int humanTeamIndex);
            reader.ReadValueSafe(out ulong disabledWLo);
            reader.ReadValueSafe(out ulong disabledWHi);
            reader.ReadValueSafe(out byte disabledRMask);
            reader.ReadValueSafe(out int count);
            ulong[] clientIds = new ulong[count];
            var profiles = new NetworkSessionManager.ClientProfile[count];
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out clientIds[i]);
                reader.ReadValueSafe(out FixedString64Bytes nameFs);
                reader.ReadValueSafe(out byte colIdx);
                reader.ReadValueSafe(out byte accIdx);
                reader.ReadValueSafe(out sbyte rTier);
                reader.ReadValueSafe(out byte killFxIdx);
                reader.ReadValueSafe(out byte runTrailIdx);
                reader.ReadValueSafe(out byte dashTrailIdx);
                reader.ReadValueSafe(out byte tracerIdx);
                profiles[i] = new NetworkSessionManager.ClientProfile
                {
                    displayName = nameFs.ToString(),
                    colorIndex = colIdx,
                    accessoryIndex = accIdx,
                    rankedTier = rTier,
                    killFxIndex = killFxIdx,
                    runTrailIndex = runTrailIdx,
                    dashTrailIndex = dashTrailIdx,
                    tracerIndex = tracerIdx
                };
            }
            ItemCustomizationSystem.ApplyMatchOverrideFromMasks(WeaponDatabase.Instance.weapons, disabledWLo, disabledWHi, disabledRMask);
            NetworkSessionManager.Instance?.ApplySyncedProfiles(clientIds, profiles);
            bool syncedDom = (tdmTeamsByte & 0x80) != 0;
            int syncedTdm = tdmTeamsByte & 0x0F;
            GameManager.Instance?.StartClientMatchFromSync(mapSeed, (BotDifficulty)diffInt, (TeamMode)modeInt, humanTeamIndex, clientIds, isFfaByte != 0, syncedTdm, syncedDom, (MatchModeType)matchModeByte, endlessRound);
        }

        public void BroadcastReturnToLobby()
        {
            if (!IsServer || !IsConnected) return;
            using var writer = new FastBufferWriter(4, Allocator.Temp);
            writer.WriteValueSafe((byte)1);
            SendToAllRemoteClients(MsgReturnLobby, writer, NetworkDelivery.Reliable);
        }

        private void OnReturnLobbyMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out byte _);
            GameManager.Instance?.ReturnToLobby(disconnectIfClient: false);
        }

        // ────────────────────── CLIENT <-> HOST STATE SNAPSHOTS ──────────────────────

        private void SendClientStateToServer(int combatantIdx, Vector2 pos, Vector2 vel, Vector2 aim, int weaponIdx, byte actionFlags = 0, short healIdx = -1)
        {
            var inv = GameManager.Instance?.LocalPlayer?.Inventory;
            using var writer = new FastBufferWriter(56, Allocator.Temp);
            writer.WriteValueSafe(combatantIdx);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(vel);
            writer.WriteValueSafe(aim);
            writer.WriteValueSafe((short)weaponIdx);
            writer.WriteValueSafe(actionFlags);
            writer.WriteValueSafe(healIdx);
            writer.WriteValueSafe((ushort)(inv != null ? Mathf.Clamp(inv.GetAmmoReserve(AmmoType.Light), 0, 65000) : 0));
            writer.WriteValueSafe((ushort)(inv != null ? Mathf.Clamp(inv.GetAmmoReserve(AmmoType.Medium), 0, 65000) : 0));
            writer.WriteValueSafe((ushort)(inv != null ? Mathf.Clamp(inv.GetAmmoReserve(AmmoType.Heavy), 0, 65000) : 0));
            writer.WriteValueSafe((ushort)(inv != null ? Mathf.Clamp(inv.GetAmmoReserve(AmmoType.Shells), 0, 65000) : 0));
            writer.WriteValueSafe((ushort)(inv != null ? Mathf.Clamp(inv.GetAmmoReserve(AmmoType.Explosive), 0, 65000) : 0));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgClientState, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
        }

        private void OnClientStateMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out int combatantIdx);
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out Vector2 vel);
            reader.ReadValueSafe(out Vector2 aim);
            reader.ReadValueSafe(out short weaponIdx);
            reader.ReadValueSafe(out byte actionFlags);
            reader.ReadValueSafe(out short healIdx);
            reader.ReadValueSafe(out ushort aLight);
            reader.ReadValueSafe(out ushort aMed);
            reader.ReadValueSafe(out ushort aHeavy);
            reader.ReadValueSafe(out ushort aShells);
            reader.ReadValueSafe(out ushort aExplosive);

            var gm = GameManager.Instance;
            if (gm == null || combatantIdx < 0 || combatantIdx >= gm.AllCombatants.Count) return;
            var c = gm.AllCombatants[combatantIdx];
            if (c == null || c == gm.LocalPlayer || !c.IsRemoteHuman || c.NetworkOwnerClientId != senderClientId) return;

            Vector2 clampedVel = Vector2.ClampMagnitude(vel, 22f);
            bool firstState = !_remoteNetStates.TryGetValue(combatantIdx, out var existing) || !existing.initialized;
            _remoteNetStates[combatantIdx] = new RemoteNetState
            {
                pos = pos,
                vel = clampedVel,
                aim = aim.sqrMagnitude > 0.001f ? aim.normalized : c.AimDirection,
                recvUnscaledTime = Time.unscaledTime,
                initialized = true
            };
            if (firstState || ((Vector2)c.transform.position - pos).sqrMagnitude > 7.5f * 7.5f)
                c.transform.position = pos;

            if (c.Inventory != null)
            {
                c.Inventory.SetAmmoReserve(AmmoType.Light, aLight);
                c.Inventory.SetAmmoReserve(AmmoType.Medium, aMed);
                c.Inventory.SetAmmoReserve(AmmoType.Heavy, aHeavy);
                c.Inventory.SetAmmoReserve(AmmoType.Shells, aShells);
                c.Inventory.SetAmmoReserve(AmmoType.Explosive, aExplosive);
            }

            var wDef = WeaponDatabase.Instance.GetWeaponByIndex(weaponIdx);
            c.SetRemoteWeaponVisual(wDef != null ? wDef.id : null);

            if (c.IsAlive)
            {
                bool reloading = (actionFlags & 2) != 0;
                bool healing = (actionFlags & 4) != 0;
                bool sprinting = (actionFlags & 8) != 0;
                bool dashing = (actionFlags & 16) != 0;
                string healId = healing ? WeaponDatabase.Instance.GetHealByIndex(healIdx)?.id : null;
                c.SetNetworkActionState(reloading, healing, healId, sprinting, dashing);
            }
        }

        private void BroadcastCombatantSnapshots()
        {
            var all = GameManager.Instance.AllCombatants;
            int total = Mathf.Min(all.Count, 76);
            if (total == 0) return;

            // Chunk into <= 18 combatants per packet (~738 bytes) to stay safely under UDP MTU
            const int chunkSize = 18;
            for (int start = 0; start < total; start += chunkSize)
            {
                int count = Mathf.Min(chunkSize, total - start);
                using var writer = new FastBufferWriter(32 + count * 41, Allocator.Temp);
                writer.WriteValueSafe(LagCompensationSystem.GetSyncTime());
                writer.WriteValueSafe((ushort)start);
                writer.WriteValueSafe((ushort)count);

                for (int i = 0; i < count; i++)
                {
                    int cIdx = start + i;
                    var c = all[cIdx];
                    Vector2 pos = c != null ? (Vector2)c.transform.position : Vector2.zero;
                    Vector2 vel = Vector2.zero;
                    if (c != null && c.IsAlive && !c.IsDropping)
                    {
                        vel = c.IsRemoteHuman && _remoteNetStates.TryGetValue(cIdx, out var rns) && rns.initialized
                            ? rns.vel
                            : c.CurrentVelocity;
                    }
                    Vector2 aim = c != null ? c.AimDirection : Vector2.right;
                    float aimAngle = Mathf.Atan2(aim.y, aim.x);
                    float hp = (c != null && c.IsAlive) ? (c.IsDowned ? c.DownedHealth : c.Health) : -1f;
                    ushort shQ = c != null ? (ushort)Mathf.Clamp(Mathf.RoundToInt(c.Shield * 10f), 0, 2000) : (ushort)0;
                    ushort ovQ = c != null ? (ushort)Mathf.Clamp(Mathf.RoundToInt(c.Overshield * 10f), 0, 2000) : (ushort)0;
                    byte flags = 0;
                    short wIdx = -1;
                    short healIdx = -1;
                    if (c != null)
                    {
                        bool dmgPulse = (Time.unscaledTime - c.LastDamageEventTime) < 0.14f;
                        flags = (byte)(
                            (c.IsDowned ? 1 : 0) |
                            (c.IsReloading ? 2 : 0) |
                            (c.IsHealing ? 4 : 0) |
                            (c.IsSprinting ? 8 : 0) |
                            (c.IsDashing ? 16 : 0) |
                            (dmgPulse ? 32 : 0) |
                            (c.IsBurning ? 64 : 0));
                        if (c.Inventory != null && c.Inventory.ActiveSlot.itemType == SlotItemType.Weapon)
                            wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(c.Inventory.ActiveSlot.itemId);
                        else if (c.IsRemoteHuman && !string.IsNullOrEmpty(c.LastRemoteWeaponId))
                            wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(c.LastRemoteWeaponId);
                        if (c.IsHealing && !string.IsNullOrEmpty(c.ActiveHealId))
                            healIdx = (short)WeaponDatabase.Instance.GetHealIndex(c.ActiveHealId);
                    }
                    ushort kills = c != null ? (ushort)Mathf.Clamp(c.Kills, 0, 65535) : (ushort)0;
                    ushort assists = c != null ? (ushort)Mathf.Clamp(c.Assists, 0, 65535) : (ushort)0;

                    writer.WriteValueSafe(pos);
                    writer.WriteValueSafe(vel);
                    writer.WriteValueSafe(aimAngle);
                    writer.WriteValueSafe(hp);
                    writer.WriteValueSafe(shQ);
                    writer.WriteValueSafe(ovQ);
                    writer.WriteValueSafe(flags);
                    writer.WriteValueSafe(wIdx);
                    writer.WriteValueSafe(healIdx);
                    writer.WriteValueSafe(kills);
                    writer.WriteValueSafe(assists);
                }

                SendToAllRemoteClients(MsgSnapshots, writer, NetworkDelivery.Unreliable);
            }
        }

        private void OnSnapshotsMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            reader.ReadValueSafe(out float serverTime);
            reader.ReadValueSafe(out ushort start);
            reader.ReadValueSafe(out ushort count);
            var all = gm.AllCombatants;
            float nowUnscaled = Time.unscaledTime;

            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out Vector2 pos);
                reader.ReadValueSafe(out Vector2 vel);
                reader.ReadValueSafe(out float aimAngle);
                reader.ReadValueSafe(out float hp);
                reader.ReadValueSafe(out ushort shQ);
                reader.ReadValueSafe(out ushort ovQ);
                reader.ReadValueSafe(out byte flags);
                reader.ReadValueSafe(out short wIdx);
                reader.ReadValueSafe(out short healIdx);
                reader.ReadValueSafe(out ushort kills);
                reader.ReadValueSafe(out ushort assists);

                int idx = start + i;
                if (idx < all.Count)
                {
                    var c = all[idx];
                    if (c == null) continue;
                    float sh = shQ * 0.1f;
                    float ov = ovQ * 0.1f;
                    bool isDowned = (flags & 1) != 0;
                    bool isReloading = (flags & 2) != 0;
                    bool isHealing = (flags & 4) != 0;
                    bool isSprinting = (flags & 8) != 0;
                    bool isDashing = (flags & 16) != 0;
                    bool serverDamagePulse = (flags & 32) != 0;
                    bool isBurning = (flags & 64) != 0;
                    var wDef = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
                    string wId = wDef != null ? wDef.id : null;
                    string healId = isHealing ? WeaponDatabase.Instance.GetHealByIndex(healIdx)?.id : null;

                    c.SetNetworkBurning(isBurning);

                    if (c == gm.LocalPlayer)
                    {
                        c.ApplyNetworkVitals(hp, sh, ov, isDowned, null, kills, serverDamagePulse, assists);
                        continue;
                    }

                    bool wasAlive = c.IsAlive;
                    c.ApplyNetworkVitals(hp, sh, ov, isDowned, wId, kills, serverDamagePulse, assists);
                    if (c.IsAlive)
                    {
                        Vector2 aimVec = new Vector2(Mathf.Cos(aimAngle), Mathf.Sin(aimAngle));
                        bool first = !_remoteNetStates.TryGetValue(idx, out var prev) || !prev.initialized || !wasAlive;
                        _remoteNetStates[idx] = new RemoteNetState
                        {
                            pos = pos,
                            vel = Vector2.ClampMagnitude(vel, 22f),
                            aim = aimVec,
                            recvUnscaledTime = nowUnscaled,
                            initialized = true
                        };
                        if (first || ((Vector2)c.transform.position - pos).sqrMagnitude > 7.5f * 7.5f)
                        {
                            c.transform.position = pos;
                            c.AimDirection = aimVec;
                        }
                        c.SetNetworkActionState(isReloading, isHealing, healId, isSprinting, isDashing);
                    }
                }
            }
        }

        // ────────────────────── STORM SYNC ──────────────────────

        private void BroadcastStormState()
        {
            var zone = GameManager.Instance?.StormZone;
            if (zone == null) return;
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            writer.WriteValueSafe(zone.IsZoneRevealed ? (byte)1 : (byte)0);
            writer.WriteValueSafe(zone.IsShrinking ? (byte)1 : (byte)0);
            writer.WriteValueSafe((short)zone.CurrentPhaseIndex);
            writer.WriteValueSafe(zone.PhaseTimer);
            writer.WriteValueSafe(zone.CurrentCenter);
            writer.WriteValueSafe(zone.CurrentRadius);
            writer.WriteValueSafe(zone.TargetCenter);
            writer.WriteValueSafe(zone.TargetRadius);
            SendToAllRemoteClients(MsgStormState, writer, NetworkDelivery.Unreliable);
        }

        private void OnStormStateMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out byte revealedByte);
            reader.ReadValueSafe(out byte shrinkByte);
            reader.ReadValueSafe(out short phaseIdx);
            reader.ReadValueSafe(out float phaseTimer);
            reader.ReadValueSafe(out Vector2 curCenter);
            reader.ReadValueSafe(out float curRadius);
            reader.ReadValueSafe(out Vector2 targetCenter);
            reader.ReadValueSafe(out float targetRadius);
            GameManager.Instance?.StormZone?.ApplyNetworkState(revealedByte != 0, phaseIdx, phaseTimer, shrinkByte != 0, curCenter, curRadius, targetCenter, targetRadius);
        }

        // ────────────────────── CHESTS, PICKUPS & SUPPLY DROPS ──────────────────────

        public void RegisterHostRelicOnFloor(string weaponId)
        {
            if (!IsServer || string.IsNullOrEmpty(weaponId)) return;
            _hostFloorRelics.Add(weaponId);
            WeaponDatabase.RegisterSyncedMatchRelic(weaponId, heldByCombatant: false);
            ReconcileAndBroadcastRelicRegistry();
        }

        public bool TryClaimRelicOnHost(WeaponDefinition def, int claimerCombatantIdx)
        {
            if (def == null || !def.isRelic) return true;
            if (_hostRelicHolders.TryGetValue(def.id, out int existingHolder) && existingHolder >= 0 && existingHolder != claimerCombatantIdx)
                return false;
            _hostRelicHolders[def.id] = claimerCombatantIdx;
            _hostFloorRelics.Remove(def.id);
            WeaponDatabase.RegisterSyncedMatchRelic(def.id, heldByCombatant: true);
            ReconcileAndBroadcastRelicRegistry();
            return true;
        }

        public void ReportRelicDepleted(int combatantIdx, string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return;
            if (IsServer)
            {
                _hostRelicHolders.Remove(weaponId);
                _hostFloorRelics.Remove(weaponId);
                WeaponDatabase.UnregisterSyncedMatchRelic(weaponId);
                ReconcileAndBroadcastRelicRegistry();
                return;
            }
            if (!IsConnected) return;
            short wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(weaponId);
            if (wIdx < 0) return;
            using var writer = new FastBufferWriter(8, Allocator.Temp);
            writer.WriteValueSafe((short)combatantIdx);
            writer.WriteValueSafe(wIdx);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgRelicDepleted, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnRelicDepletedMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out short combatantIdx);
            reader.ReadValueSafe(out short wIdx);
            var def = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
            if (def == null || !def.isRelic) return;
            if (_hostRelicHolders.TryGetValue(def.id, out int curHolder) && curHolder != combatantIdx)
            {
                var gm = GameManager.Instance;
                var senderC = gm != null && combatantIdx >= 0 && combatantIdx < gm.AllCombatants.Count ? gm.AllCombatants[combatantIdx] : null;
                if (senderC == null || senderC.NetworkOwnerClientId != senderClientId) return;
            }
            _hostRelicHolders.Remove(def.id);
            _hostFloorRelics.Remove(def.id);
            WeaponDatabase.UnregisterSyncedMatchRelic(def.id);
            ReconcileAndBroadcastRelicRegistry();
        }

        private void ReconcileAndBroadcastRelicRegistry()
        {
            if (!IsServer || !IsConnected) return;
            var gm = GameManager.Instance;
            var allC = gm != null ? gm.AllCombatants : null;

            // Prune stale holders (dead combatants or Host-local units who dropped/lost it)
            if (allC != null && _hostRelicHolders.Count > 0)
            {
                var toRemove = new List<string>(4);
                foreach (var kv in _hostRelicHolders)
                {
                    int cIdx = kv.Value;
                    if (cIdx < 0 || cIdx >= allC.Count || allC[cIdx] == null || !allC[cIdx].IsAlive)
                    {
                        toRemove.Add(kv.Key);
                        continue;
                    }
                    var holder = allC[cIdx];
                    if (!holder.IsRemoteHuman && holder.Inventory != null && holder.Inventory.slots != null)
                    {
                        bool stillHas = false;
                        for (int s = 0; s < holder.Inventory.slots.Length; s++)
                        {
                            var sl = holder.Inventory.slots[s];
                            if (sl != null && !sl.IsEmpty && sl.itemType == SlotItemType.Weapon && sl.itemId == kv.Key)
                            {
                                stillHas = true;
                                break;
                            }
                        }
                        if (!stillHas) toRemove.Add(kv.Key);
                    }
                }
                for (int i = 0; i < toRemove.Count; i++)
                    _hostRelicHolders.Remove(toRemove[i]);
            }

            // Refresh floor Relics from authoritative ActivePickups
            _hostFloorRelics.Clear();
            var pickups = PickupItem.ActivePickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                var p = pickups[i];
                if (p == null || p.kind != PickupKind.Weapon || string.IsNullOrEmpty(p.itemId)) continue;
                var wd = WeaponDatabase.Instance.GetWeapon(p.itemId);
                if (wd != null && wd.isRelic)
                    _hostFloorRelics.Add(wd.id);
            }

            // Also include any Relic held by Host player or Bots
            if (allC != null)
            {
                for (int i = 0; i < allC.Count; i++)
                {
                    var c = allC[i];
                    if (c == null || !c.IsAlive || c.Inventory == null || c.Inventory.slots == null) continue;
                    for (int s = 0; s < c.Inventory.slots.Length; s++)
                    {
                        var sl = c.Inventory.slots[s];
                        if (sl == null || sl.IsEmpty || sl.itemType != SlotItemType.Weapon) continue;
                        var wd = WeaponDatabase.Instance.GetWeapon(sl.itemId);
                        if (wd != null && wd.isRelic)
                            _hostRelicHolders[wd.id] = i;
                    }
                }
            }

            var allSet = new HashSet<string>(_hostFloorRelics);
            var heldList = new List<string>(_hostRelicHolders.Count);
            foreach (var kv in _hostRelicHolders)
            {
                allSet.Add(kv.Key);
                heldList.Add(kv.Key);
            }
            var allList = new List<string>(allSet);
            WeaponDatabase.SetSyncedMatchRelics(allList, heldList);

            using var writer = new FastBufferWriter(16 + (allList.Count + heldList.Count) * 2, Allocator.Temp);
            byte aCnt = (byte)Mathf.Min(allList.Count, 32);
            byte hCnt = (byte)Mathf.Min(heldList.Count, 32);
            writer.WriteValueSafe(aCnt);
            for (int i = 0; i < aCnt; i++)
                writer.WriteValueSafe((short)WeaponDatabase.Instance.GetWeaponIndex(allList[i]));
            writer.WriteValueSafe(hCnt);
            for (int i = 0; i < hCnt; i++)
                writer.WriteValueSafe((short)WeaponDatabase.Instance.GetWeaponIndex(heldList[i]));
            SendToAllRemoteClients(MsgRelicRegistry, writer, NetworkDelivery.Reliable);
        }

        private void OnRelicRegistryMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out byte aCnt);
            var allList = new List<string>(aCnt);
            for (int i = 0; i < aCnt; i++)
            {
                reader.ReadValueSafe(out short wIdx);
                var wd = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
                if (wd != null) allList.Add(wd.id);
            }
            reader.ReadValueSafe(out byte hCnt);
            var heldList = new List<string>(hCnt);
            for (int i = 0; i < hCnt; i++)
            {
                reader.ReadValueSafe(out short wIdx);
                var wd = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
                if (wd != null) heldList.Add(wd.id);
            }
            WeaponDatabase.SetSyncedMatchRelics(allList, heldList);
        }

        public void ReportClientChestOpenServerRpc(Vector2 chestPos)
        {
            if (!IsConnected || IsServer) return;
            using var writer = new FastBufferWriter(12, Allocator.Temp);
            writer.WriteValueSafe(chestPos);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgChestOpen, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnChestOpenMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out Vector2 chestPos);
            var chests = FindObjectsByType<LootChest>(FindObjectsSortMode.None);
            LootChest matched = null;
            float bestDistSq = 2.2f * 2.2f;
            for (int i = 0; i < chests.Length; i++)
            {
                if (chests[i] == null) continue;
                float dSq = ((Vector2)chests[i].transform.position - chestPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    matched = chests[i];
                }
            }
            if (matched != null && !matched.IsOpened)
            {
                matched.Open(null); // Spawns authoritative loot on Host + calls BroadcastChestLootSpawn
            }
            else
            {
                // Already opened on Host: ensure peers show open visual without double-rolling loot
                BroadcastChestLootSpawn(chestPos, null);
            }
        }

        public void BroadcastChestLootSpawn(Vector2 chestPos, List<NetLootSpawnEntry> entries)
        {
            if (!IsServer || !IsConnected) return;
            byte cnt = (byte)(entries != null ? Mathf.Min(entries.Count, 12) : 0);
            using var writer = new FastBufferWriter(20 + cnt * 52, Allocator.Temp);
            writer.WriteValueSafe(chestPos);
            writer.WriteValueSafe(cnt);
            for (int i = 0; i < cnt; i++)
            {
                var e = entries[i];
                writer.WriteValueSafe(e.pos);
                writer.WriteValueSafe(e.kind);
                writer.WriteValueSafe(e.rarity);
                writer.WriteValueSafe(e.ammoType);
                writer.WriteValueSafe(e.amount);
                writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(e.itemId, 24)));
            }
            SendToAllRemoteClients(MsgChestLoot, writer, NetworkDelivery.Reliable);
        }

        private void OnChestLootMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out Vector2 chestPos);
            reader.ReadValueSafe(out byte cnt);

            var chests = FindObjectsByType<LootChest>(FindObjectsSortMode.None);
            LootChest matched = null;
            float bestDistSq = 2.2f * 2.2f;
            for (int i = 0; i < chests.Length; i++)
            {
                if (chests[i] == null) continue;
                float dSq = ((Vector2)chests[i].transform.position - chestPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    matched = chests[i];
                }
            }
            if (matched != null)
                matched.ApplyNetworkChestOpenVisual();

            for (int i = 0; i < cnt; i++)
            {
                reader.ReadValueSafe(out Vector2 pos);
                reader.ReadValueSafe(out byte kindByte);
                reader.ReadValueSafe(out byte rarityByte);
                reader.ReadValueSafe(out byte ammoByte);
                reader.ReadValueSafe(out int amount);
                reader.ReadValueSafe(out FixedString32Bytes idFs);
                string id = idFs.ToString();

                PickupKind kind = (PickupKind)kindByte;
                if (kind == PickupKind.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(id);
                    if (def != null)
                    {
                        PickupItem.SpawnWeapon(pos, def, (ItemRarity)rarityByte, amount);
                        if (def.isRelic)
                            WeaponDatabase.RegisterSyncedMatchRelic(def.id, heldByCombatant: false);
                    }
                }
                else if (kind == PickupKind.Heal)
                {
                    var heal = WeaponDatabase.Instance.GetHeal(id);
                    if (heal != null) PickupItem.SpawnHeal(pos, heal, amount);
                }
                else if (kind == PickupKind.Ammo)
                {
                    PickupItem.SpawnAmmo(pos, (AmmoType)ammoByte, amount);
                }
            }
            Physics2D.SyncTransforms();
        }

        private static string SafeTruncate(string value, int maxChars)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Length <= maxChars ? value : value.Substring(0, maxChars);
        }

        public void ReportPickupClaimed(Vector2 pickupPos, int kindInt, string itemId, int pickerCombatantIdx = -1)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(60, Allocator.Temp);
            writer.WriteValueSafe(pickupPos);
            writer.WriteValueSafe((byte)kindInt);
            writer.WriteValueSafe((short)pickerCombatantIdx);
            writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(itemId, 24)));
            if (IsServer)
            {
                SendToAllRemoteClients(MsgPickupClaim, writer, NetworkDelivery.Reliable);
                if (kindInt == (int)PickupKind.Weapon && WeaponDatabase.Instance.GetWeapon(itemId)?.isRelic == true)
                    ReconcileAndBroadcastRelicRegistry();
            }
            else
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgPickupClaim, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
            }
        }

        private void SendRevokeItemToClient(ulong targetClientId, byte kindByte, string itemId)
        {
            if (!IsServer || !IsConnected || targetClientId == NetworkManager.ServerClientId) return;
            using var writer = new FastBufferWriter(48, Allocator.Temp);
            writer.WriteValueSafe(kindByte);
            writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(itemId, 24)));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgRevokeItem, targetClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnRevokeItemMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out byte kindByte);
            reader.ReadValueSafe(out FixedString32Bytes fsId);
            string id = fsId.ToString();

            var lp = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
            if (lp != null && lp.Inventory != null)
            {
                SlotItemType st = (PickupKind)kindByte == PickupKind.Heal ? SlotItemType.Heal : SlotItemType.Weapon;
                if (lp.Inventory.RemoveItemById(st, id))
                {
                    lp.RefreshEquippedVisual();
                    SoundLibrary.Play2D("empty_click", 0.55f, 0.04f);
                    GameManager.Instance?.UI?.PushKillFeed("Item wurde bereits aufgenommen!");
                }
            }
        }

        private void OnPickupClaimMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pickupPos);
            reader.ReadValueSafe(out byte kindByte);
            reader.ReadValueSafe(out short pickerIdx);
            reader.ReadValueSafe(out FixedString32Bytes fsId);
            string id = fsId.ToString();

            var pickups = FindObjectsByType<PickupItem>(FindObjectsSortMode.None);
            PickupItem best = null;
            float bestDistSq = 2.6f * 2.6f;
            for (int i = 0; i < pickups.Length; i++)
            {
                var p = pickups[i];
                if (p == null || (int)p.kind != kindByte) continue;
                if (!string.IsNullOrEmpty(id) && p.itemId != id) continue;
                float dSq = ((Vector2)p.transform.position - pickupPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = p;
                }
            }

            if (IsServer)
            {
                var gm = GameManager.Instance;
                int verifiedIdx = -1;
                if (gm != null)
                {
                    if (pickerIdx >= 0 && pickerIdx < gm.AllCombatants.Count && gm.AllCombatants[pickerIdx] != null &&
                        gm.AllCombatants[pickerIdx].IsRemoteHuman && gm.AllCombatants[pickerIdx].NetworkOwnerClientId == senderClientId)
                    {
                        verifiedIdx = pickerIdx;
                    }
                    else
                    {
                        for (int i = 0; i < gm.AllCombatants.Count; i++)
                        {
                            var c = gm.AllCombatants[i];
                            if (c != null && c.IsRemoteHuman && c.NetworkOwnerClientId == senderClientId)
                            {
                                verifiedIdx = i;
                                break;
                            }
                        }
                    }
                }

                // If another player already claimed this pickup (best == null), revoke contested weapon/heal on late Client
                if (best == null)
                {
                    if ((PickupKind)kindByte == PickupKind.Weapon || (PickupKind)kindByte == PickupKind.Heal)
                        SendRevokeItemToClient(senderClientId, kindByte, id);
                    return;
                }

                bool isRelicClaim = false;
                if ((PickupKind)kindByte == PickupKind.Weapon)
                {
                    var wDef = WeaponDatabase.Instance.GetWeapon(id);
                    if (wDef != null && wDef.isRelic)
                    {
                        isRelicClaim = true;
                        if (verifiedIdx >= 0 && !TryClaimRelicOnHost(wDef, verifiedIdx))
                        {
                            Destroy(best.gameObject);
                            SendRevokeItemToClient(senderClientId, kindByte, id);
                            using var wReject = new FastBufferWriter(60, Allocator.Temp);
                            wReject.WriteValueSafe(pickupPos);
                            wReject.WriteValueSafe(kindByte);
                            wReject.WriteValueSafe(pickerIdx);
                            wReject.WriteValueSafe(fsId);
                            SendToAllRemoteClients(MsgPickupClaim, wReject, NetworkDelivery.Reliable, excludeClientId: senderClientId);
                            return;
                        }
                    }
                }

                Destroy(best.gameObject);
                using var writer = new FastBufferWriter(60, Allocator.Temp);
                writer.WriteValueSafe(pickupPos);
                writer.WriteValueSafe(kindByte);
                writer.WriteValueSafe(pickerIdx);
                writer.WriteValueSafe(fsId);
                SendToAllRemoteClients(MsgPickupClaim, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
                if (isRelicClaim) ReconcileAndBroadcastRelicRegistry();
            }
            else if (best != null)
            {
                Destroy(best.gameObject);
            }
        }

        public void BroadcastSupplyDrop(Vector2 pos)
        {
            if (!IsServer || !IsConnected) return;
            using var writer = new FastBufferWriter(12, Allocator.Temp);
            writer.WriteValueSafe(pos);
            SendToAllRemoteClients(MsgSupplyDrop, writer, NetworkDelivery.Reliable);
        }

        private void OnSupplyDropMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out Vector2 pos);
            GameManager.Instance?.SpawnSupplyDropAt(pos, broadcast: false);
        }

        // ────────────────────── DROPS, DESTRUCTIBLES, SHIELDS & DOORS ──────────────────────

        public void ReportItemDropped(Vector2 pos, int kindInt, string itemId, int rarityInt, int amount, int ammoTypeInt)
        {
            if (!IsConnected) return;
            if (IsServer && kindInt == (int)PickupKind.Weapon && !string.IsNullOrEmpty(itemId))
            {
                var def = WeaponDatabase.Instance.GetWeapon(itemId);
                if (def != null && def.isRelic)
                {
                    _hostRelicHolders.Remove(def.id);
                    _hostFloorRelics.Add(def.id);
                    WeaponDatabase.RegisterSyncedMatchRelic(def.id, heldByCombatant: false);
                }
            }

            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe((byte)kindInt);
            writer.WriteValueSafe((byte)rarityInt);
            writer.WriteValueSafe((byte)ammoTypeInt);
            writer.WriteValueSafe(amount);
            writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(itemId, 24)));
            if (IsServer)
            {
                SendToAllRemoteClients(MsgDropItem, writer, NetworkDelivery.Reliable);
                if (kindInt == (int)PickupKind.Weapon && WeaponDatabase.Instance.GetWeapon(itemId)?.isRelic == true)
                    ReconcileAndBroadcastRelicRegistry();
            }
            else
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgDropItem, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
            }
        }

        private void OnDropItemMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out byte kindByte);
            reader.ReadValueSafe(out byte rarityByte);
            reader.ReadValueSafe(out byte ammoByte);
            reader.ReadValueSafe(out int amount);
            reader.ReadValueSafe(out FixedString32Bytes idFs);
            string id = idFs.ToString();

            bool isRelicDrop = false;
            PickupKind kind = (PickupKind)kindByte;
            if (kind == PickupKind.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(id);
                if (def != null)
                {
                    PickupItem.SpawnWeapon(pos, def, (ItemRarity)rarityByte, amount);
                    if (def.isRelic)
                    {
                        isRelicDrop = true;
                        if (IsServer)
                        {
                            _hostRelicHolders.Remove(def.id);
                            _hostFloorRelics.Add(def.id);
                        }
                        WeaponDatabase.RegisterSyncedMatchRelic(def.id, heldByCombatant: false);
                    }
                }
            }
            else if (kind == PickupKind.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(id);
                if (heal != null) PickupItem.SpawnHeal(pos, heal, amount);
            }
            else if (kind == PickupKind.Ammo)
            {
                PickupItem.SpawnAmmo(pos, (AmmoType)ammoByte, amount);
            }
            Physics2D.SyncTransforms();

            if (IsServer)
            {
                using var writer = new FastBufferWriter(64, Allocator.Temp);
                writer.WriteValueSafe(pos);
                writer.WriteValueSafe(kindByte);
                writer.WriteValueSafe(rarityByte);
                writer.WriteValueSafe(ammoByte);
                writer.WriteValueSafe(amount);
                writer.WriteValueSafe(idFs);
                SendToAllRemoteClients(MsgDropItem, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
                if (isRelicDrop) ReconcileAndBroadcastRelicRegistry();
            }
        }

        public void ReportPropDamage(Vector2 pos, float dmg)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(dmg);
            if (IsServer)
                SendToAllRemoteClients(MsgPropHit, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgPropHit, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnPropHitMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out float dmg);
            var props = FindObjectsByType<DestructibleProp>(FindObjectsSortMode.None);
            DestructibleProp best = null;
            float bestDistSq = 1.6f * 1.6f;
            for (int i = 0; i < props.Length; i++)
            {
                var p = props[i];
                if (p == null) continue;
                float dSq = ((Vector2)p.transform.position - pos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = p;
                }
            }
            if (best != null) best.TakeDamage(dmg, fromNetwork: true);

            if (IsServer)
            {
                using var writer = new FastBufferWriter(16, Allocator.Temp);
                writer.WriteValueSafe(pos);
                writer.WriteValueSafe(dmg);
                SendToAllRemoteClients(MsgPropHit, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
            }
        }

        public void ReportShieldDamage(Vector2 pos, float dmg)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(dmg);
            if (IsServer)
                SendToAllRemoteClients(MsgShieldHit, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgShieldHit, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnShieldHitMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out float dmg);
            var shields = FindObjectsByType<DeployableShield>(FindObjectsSortMode.None);
            DeployableShield best = null;
            float bestDistSq = 1.8f * 1.8f;
            for (int i = 0; i < shields.Length; i++)
            {
                var s = shields[i];
                if (s == null) continue;
                float dSq = ((Vector2)s.transform.position - pos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = s;
                }
            }
            if (best != null) best.TakeDamage(dmg, fromNetwork: true);

            if (IsServer)
            {
                using var writer = new FastBufferWriter(16, Allocator.Temp);
                writer.WriteValueSafe(pos);
                writer.WriteValueSafe(dmg);
                SendToAllRemoteClients(MsgShieldHit, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
            }
        }

        public void ReportShieldPlaced(Vector2 pos, float angle, string weaponId, int ownerIdx)
        {
            if (!IsConnected) return;
            short wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(weaponId);
            if (wIdx < 0) return;
            using var writer = new FastBufferWriter(24, Allocator.Temp);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(angle);
            writer.WriteValueSafe(wIdx);
            writer.WriteValueSafe((short)ownerIdx);
            if (IsServer)
                SendToAllRemoteClients(MsgPlaceShield, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgPlaceShield, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnPlaceShieldMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out float angle);
            reader.ReadValueSafe(out short wIdx);
            reader.ReadValueSafe(out short ownerIdx);

            var def = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
            var gm = GameManager.Instance;
            CharacterEntity owner = (gm != null && ownerIdx >= 0 && ownerIdx < gm.AllCombatants.Count) ? gm.AllCombatants[ownerIdx] : null;
            if (owner != null && def != null)
                owner.SpawnShieldInstance(def, pos, angle, broadcast: false);

            if (IsServer)
            {
                using var writer = new FastBufferWriter(24, Allocator.Temp);
                writer.WriteValueSafe(pos);
                writer.WriteValueSafe(angle);
                writer.WriteValueSafe(wIdx);
                writer.WriteValueSafe(ownerIdx);
                SendToAllRemoteClients(MsgPlaceShield, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
            }
        }

        public void ReportDoorToggle(Vector2 pos, bool isOpen)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(isOpen ? (byte)1 : (byte)0);
            if (IsServer)
                SendToAllRemoteClients(MsgDoorToggle, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgDoorToggle, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnDoorToggleMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out byte openByte);
            var doors = FindObjectsByType<HouseDoor>(FindObjectsSortMode.None);
            HouseDoor best = null;
            float bestDistSq = 1.6f * 1.6f;
            for (int i = 0; i < doors.Length; i++)
            {
                var d = doors[i];
                if (d == null) continue;
                float dSq = ((Vector2)d.transform.position - pos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = d;
                }
            }
            if (best != null) best.SetOpenFromNetwork(openByte != 0);

            if (IsServer)
            {
                using var writer = new FastBufferWriter(16, Allocator.Temp);
                writer.WriteValueSafe(pos);
                writer.WriteValueSafe(openByte);
                SendToAllRemoteClients(MsgDoorToggle, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
            }
        }

        // ────────────────────── WEAPON FIRE, HEAL, REVIVE & 200ms HIT VALIDATION ──────────────────────

        public void SendClientFire(int shooterIdx, string weaponId, int rarityInt, Vector2 muzzlePos, Vector2 aimDir)
        {
            if (IsServer || !IsConnected || shooterIdx < 0) return;
            short wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(weaponId);
            if (wIdx < 0) return;
            using var writer = new FastBufferWriter(28, Allocator.Temp);
            writer.WriteValueSafe((short)shooterIdx);
            writer.WriteValueSafe(wIdx);
            writer.WriteValueSafe((byte)rarityInt);
            writer.WriteValueSafe(muzzlePos);
            writer.WriteValueSafe(aimDir);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgFireEvent, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        public void BroadcastHostShotVfx(int shooterIdx, string weaponId, int rarityInt, Vector2 muzzlePos, Vector2 aimDir, ulong excludeClientId = ulong.MaxValue)
        {
            if (!IsServer || !IsConnected || shooterIdx < 0) return;
            var gm = GameManager.Instance;
            if (gm == null || shooterIdx >= gm.AllCombatants.Count) return;
            var shooter = gm.AllCombatants[shooterIdx];
            if (shooter == null) return;

            short wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(weaponId);
            if (wIdx < 0) return;

            var clients = NetworkManager.Singleton.ConnectedClientsIds;
            using var writer = new FastBufferWriter(28, Allocator.Temp);
            writer.WriteValueSafe((short)shooterIdx);
            writer.WriteValueSafe(wIdx);
            writer.WriteValueSafe((byte)rarityInt);
            writer.WriteValueSafe(muzzlePos);
            writer.WriteValueSafe(aimDir);

            var cmm = NetworkManager.Singleton.CustomMessagingManager;
            for (int i = 0; i < clients.Count; i++)
            {
                ulong cid = clients[i];
                if (cid == NetworkManager.ServerClientId || cid == excludeClientId) continue;

                // Send all human shots + any bot shot near that client
                bool nearClient = shooter.IsHumanPlayer || shooter.IsRemoteHuman;
                if (!nearClient)
                {
                    CharacterEntity clientEntity = null;
                    for (int k = 0; k < gm.AllCombatants.Count; k++)
                    {
                        var rc = gm.AllCombatants[k];
                        if (rc != null && rc.IsRemoteHuman && rc.NetworkOwnerClientId == cid)
                        {
                            clientEntity = rc;
                            break;
                        }
                    }

                    if (clientEntity != null)
                    {
                        if (clientEntity.IsAlive)
                        {
                            nearClient = ((Vector2)clientEntity.transform.position - muzzlePos).sqrMagnitude <= 45f * 45f;
                        }
                        else
                        {
                            for (int k = 0; k < gm.AllCombatants.Count; k++)
                            {
                                var mate = gm.AllCombatants[k];
                                if (mate != null && mate.IsAlive && clientEntity.IsSameTeam(mate) &&
                                    ((Vector2)mate.transform.position - muzzlePos).sqrMagnitude <= 48f * 48f)
                                {
                                    nearClient = true;
                                    break;
                                }
                            }
                        }
                    }
                }
                if (nearClient)
                    cmm.SendNamedMessage(MsgFireEvent, cid, writer, NetworkDelivery.Unreliable);
            }
        }

        private void OnFireEventMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out short shooterIdx);
            reader.ReadValueSafe(out short wIdx);
            reader.ReadValueSafe(out byte rarityByte);
            reader.ReadValueSafe(out Vector2 muzzlePos);
            reader.ReadValueSafe(out Vector2 aimDir);

            var gm = GameManager.Instance;
            if (gm == null || shooterIdx < 0 || shooterIdx >= gm.AllCombatants.Count) return;
            var shooter = gm.AllCombatants[shooterIdx];
            var def = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
            if (shooter == null || def == null || !shooter.IsAlive) return;

            if (IsServer)
            {
                if (!shooter.IsRemoteHuman || shooter.NetworkOwnerClientId != senderClientId) return;
                // On Host: Client already validates projectile hits via LagComp; Host spawns visual bullets + notifies bots + relays to peers
                shooter.PlayRemoteFireVisuals(def, (ItemRarity)rarityByte, muzzlePos, aimDir, isVisualOnly: true, notifyBots: true);
                BroadcastHostShotVfx(shooterIdx, def.id, rarityByte, muzzlePos, aimDir, excludeClientId: senderClientId);
            }
            else
            {
                if (shooter == gm.LocalPlayer) return;
                shooter.PlayRemoteFireVisuals(def, (ItemRarity)rarityByte, muzzlePos, aimDir, isVisualOnly: true, notifyBots: false);
            }
        }

        public void ReportClientHitServerRpc(int shooterIndex, int targetIndex, Vector2 shotOrigin, Vector2 shotDir, float clientShotServerTime, float damage, float range, float knockback = 1.5f, byte specialEffectByte = 0, float specialPower = 0f, bool isExplosion = false)
        {
            if (!IsConnected || IsServer) return;
            using var writer = new FastBufferWriter(52, Allocator.Temp);
            writer.WriteValueSafe(shooterIndex);
            writer.WriteValueSafe(targetIndex);
            writer.WriteValueSafe(shotOrigin);
            writer.WriteValueSafe(shotDir);
            writer.WriteValueSafe(clientShotServerTime);
            writer.WriteValueSafe(damage);
            writer.WriteValueSafe(range);
            writer.WriteValueSafe(knockback);
            writer.WriteValueSafe(specialEffectByte);
            writer.WriteValueSafe(specialPower);
            writer.WriteValueSafe(isExplosion ? (byte)1 : (byte)0);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgClientHit, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnClientHitMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out int shooterIndex);
            reader.ReadValueSafe(out int targetIndex);
            reader.ReadValueSafe(out Vector2 shotOrigin);
            reader.ReadValueSafe(out Vector2 shotDir);
            reader.ReadValueSafe(out float clientShotServerTime);
            reader.ReadValueSafe(out float damage);
            reader.ReadValueSafe(out float range);
            reader.ReadValueSafe(out float knockback);
            reader.ReadValueSafe(out byte specialEffectByte);
            reader.ReadValueSafe(out float specialPower);
            reader.ReadValueSafe(out byte isExplosionByte);

            var gm = GameManager.Instance;
            if (gm == null || gm.LagComp == null) return;
            var all = gm.AllCombatants;
            if (shooterIndex < 0 || shooterIndex >= all.Count || targetIndex < 0 || targetIndex >= all.Count) return;

            var shooter = all[shooterIndex];
            var target = all[targetIndex];
            if (shooter == null || !shooter.IsRemoteHuman || shooter.NetworkOwnerClientId != senderClientId) return;

            if (gm.LagComp.ValidateClientHit(shooter, target, shotOrigin, shotDir, clientShotServerTime, range, isExplosionByte != 0))
            {
                Vector2 dirNorm = shotDir.sqrMagnitude > 0.001f ? shotDir.normalized : ((Vector2)target.transform.position - shotOrigin).normalized;
                bool isExp = isExplosionByte != 0;
                bool blocked = target.TryBlockIncomingAttack(shotOrigin, damage, isExp, shooter, isVisualOnly: false, out float bleedDmg);
                if (blocked && bleedDmg <= 0.5f)
                    return;

                WeaponSpecialEffect effect = (WeaponSpecialEffect)specialEffectByte;
                bool isFireHit = !blocked && (effect == WeaponSpecialEffect.Burn || effect == WeaponSpecialEffect.FlameStream);
                float appliedDmg = blocked ? bleedDmg : damage;
                float kbScale = blocked ? 0.45f : 1.0f;
                target.TakeDamage(appliedDmg, shooter, dirNorm * Mathf.Clamp(knockback * kbScale, 0f, 12f), isStormDamage: false, isDotTick: false, isFireDamage: isFireHit);
                if (blocked)
                    return;
                var shooterSlot = shooter.Inventory != null ? shooter.Inventory.ActiveSlot : null;
                var shooterWep = (shooterSlot != null && shooterSlot.itemType == SlotItemType.Weapon) ? WeaponDatabase.Instance.GetWeapon(shooterSlot.itemId) : null;
                bool isRelicShooter = shooterWep != null && shooterWep.isRelic;
                switch (effect)
                {
                    case WeaponSpecialEffect.Burn:
                    case WeaponSpecialEffect.FlameStream:
                        target.ApplyBurn(Mathf.Max(5f, specialPower), 3.0f, shooter);
                        if (isRelicShooter && shooter.IsAlive)
                            shooter.HealFromLifesteal(Mathf.Max(2.2f, damage * 0.22f), overflowToShield: true);
                        break;
                    case WeaponSpecialEffect.FrostSlow:
                        target.ApplyFrostSlow(Mathf.Clamp(specialPower, 0.20f, 0.55f), 1.8f);
                        break;
                    case WeaponSpecialEffect.Lifesteal:
                        if (shooter.IsAlive)
                            shooter.HealFromLifesteal(damage * Mathf.Clamp(specialPower, 0.12f, 0.50f), overflowToShield: isRelicShooter);
                        break;
                    case WeaponSpecialEffect.ChronoSurge:
                        shooter.ReduceDashCooldown(Mathf.Max(0.4f, specialPower));
                        shooter.GrantChronoHaste(0.95f);
                        target.ApplyChronoEchoHit(shooter);
                        break;
                    case WeaponSpecialEffect.ChainLightning:
                        int jumpsLeft = Mathf.Clamp(Mathf.RoundToInt(specialPower), 1, 4);
                        bool isStormCrown = specialPower >= 3.5f;
                        float chainRadius = isStormCrown ? 7.8f : 6.5f;
                        float chainDmgMult = isStormCrown ? 0.65f : 0.55f;
                        Color arcCol = isStormCrown ? new Color(0.84f, 0.35f, 1.0f) : new Color(0.42f, 0.88f, 1f);
                        Vector2 hitPos = target.transform.position;
                        Collider2D[] nearby = Physics2D.OverlapCircleAll(hitPos, chainRadius);
                        for (int i = 0; i < nearby.Length && jumpsLeft > 0; i++)
                        {
                            var sec = nearby[i].GetComponent<CharacterEntity>();
                            if (sec == null || !sec.IsAlive || sec == shooter || sec == target || shooter.IsSameTeam(sec)) continue;
                            sec.TakeDamage(damage * chainDmgMult, shooter, Vector2.zero, isStormDamage: false);
                            if (isStormCrown) sec.ApplyFrostSlow(0.32f, 0.9f);
                            Projectile.SpawnLightningArc(hitPos, sec.transform.position, arcCol);
                            jumpsLeft--;
                        }
                        break;
                }
            }
        }

        public void SendClientHealUsed(int combatantIdx, string healId)
        {
            if (IsServer || !IsConnected || combatantIdx < 0) return;
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe(combatantIdx);
            writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(healId, 24)));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgClientHeal, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnClientHealMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out int combatantIdx);
            reader.ReadValueSafe(out FixedString32Bytes healFs);
            var gm = GameManager.Instance;
            if (gm == null || combatantIdx < 0 || combatantIdx >= gm.AllCombatants.Count) return;
            var c = gm.AllCombatants[combatantIdx];
            if (c == null || !c.IsRemoteHuman || c.NetworkOwnerClientId != senderClientId) return;

            var heal = WeaponDatabase.Instance.GetHeal(healFs.ToString());
            c.ApplyHealEffect(heal);
        }

        public void SendClientRevive(int targetIdx, float deltaProgress)
        {
            if (IsServer || !IsConnected || targetIdx < 0) return;
            using var writer = new FastBufferWriter(12, Allocator.Temp);
            writer.WriteValueSafe(targetIdx);
            writer.WriteValueSafe(deltaProgress);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgClientRevive, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
        }

        private void OnClientReviveMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out int targetIdx);
            reader.ReadValueSafe(out float delta);
            var gm = GameManager.Instance;
            if (gm == null || targetIdx < 0 || targetIdx >= gm.AllCombatants.Count) return;
            var target = gm.AllCombatants[targetIdx];
            if (target != null && target.IsAlive && target.IsDowned)
                target.AddReviveProgress(Mathf.Clamp(delta, 0f, 0.25f));
        }

        // ────────────────────── KILLFEED & MATCH END ──────────────────────

        public void BroadcastKillFeed(string message, int aliveCount)
        {
            if (!IsServer || !IsConnected) return;
            using var writer = new FastBufferWriter(160, Allocator.Temp);
            writer.WriteValueSafe(aliveCount);
            writer.WriteValueSafe(new FixedString128Bytes(SafeTruncate(message, 90)));
            SendToAllRemoteClients(MsgKillFeed, writer, NetworkDelivery.Reliable);
        }

        private void OnKillFeedMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out int aliveCount);
            reader.ReadValueSafe(out FixedString128Bytes msg);
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.ApplyNetworkAliveCount(aliveCount);
            gm.UI?.PushKillFeed(msg.ToString());
        }

        public void SendMatchEndToClient(ulong targetClientId, bool victory, int placement, string killerName, int kills, float damage, float duration, int assists = 0)
        {
            if (!IsServer || !IsConnected || targetClientId == NetworkManager.ServerClientId) return;
            using var writer = new FastBufferWriter(120, Allocator.Temp);
            writer.WriteValueSafe(victory ? (byte)1 : (byte)0);
            writer.WriteValueSafe(placement);
            writer.WriteValueSafe(kills);
            writer.WriteValueSafe(assists);
            writer.WriteValueSafe(damage);
            writer.WriteValueSafe(duration);
            writer.WriteValueSafe(new FixedString64Bytes(SafeTruncate(killerName, 40)));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgMatchEnd, targetClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnMatchEndMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out byte winByte);
            reader.ReadValueSafe(out int placement);
            reader.ReadValueSafe(out int kills);
            reader.ReadValueSafe(out int assists);
            reader.ReadValueSafe(out float damage);
            reader.ReadValueSafe(out float duration);
            reader.ReadValueSafe(out FixedString64Bytes killerFs);
            GameManager.Instance?.ApplyNetworkMatchEnd(winByte != 0, placement, killerFs.ToString(), kills, damage, duration, assists);
        }

        public void SendRespawnTimerToClient(ulong targetClientId, float seconds)
        {
            if (!IsServer || !IsConnected || targetClientId == NetworkManager.ServerClientId) return;
            using var writer = new FastBufferWriter(8, Allocator.Temp);
            writer.WriteValueSafe(seconds);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgRespawnTimer, targetClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnRespawnTimerMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out float seconds);
            if (GameManager.Instance != null)
                GameManager.Instance.LocalRespawnSecondsLeft = seconds;
        }

        public void BroadcastRespawn(int combatantIdx, Vector2 pos)
        {
            if (!IsServer || !IsConnected || combatantIdx < 0) return;
            using var writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe((short)combatantIdx);
            writer.WriteValueSafe(pos);
            SendToAllRemoteClients(MsgRespawn, writer, NetworkDelivery.Reliable);
        }

        private void OnRespawnMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out short idx);
            reader.ReadValueSafe(out Vector2 pos);
            var gm = GameManager.Instance;
            if (gm == null || idx < 0 || idx >= gm.AllCombatants.Count) return;
            var c = gm.AllCombatants[idx];
            if (c == null) return;
            c.RespawnAt(pos, gm.IsFfaMode ? 0f : 1.1f);
            if (c == gm.LocalPlayer)
            {
                gm.LocalRespawnSecondsLeft = 0f;
                gm.SpectateTarget = null;
                gm.FogOfWar?.Initialize(c.transform);
                if (Camera.main != null)
                    Camera.main.transform.position = new Vector3(pos.x, pos.y, -15f);
            }
        }

        public void SendSquadPing(int teamId, Vector2 pos, string label)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe(teamId);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(new FixedString32Bytes(label ?? "HIERHIN"));
            if (IsServer)
                SendToAllRemoteClients(MsgSquadPing, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgSquadPing, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnSquadPingMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int teamId);
            reader.ReadValueSafe(out Vector2 pos);
            reader.ReadValueSafe(out FixedString32Bytes lblFs);
            var gm = GameManager.Instance;
            if (gm == null) return;

            CharacterEntity sender = null;
            for (int i = 0; i < gm.AllCombatants.Count; i++)
            {
                var c = gm.AllCombatants[i];
                if (c != null && c.TeamId == teamId) { sender = c; break; }
            }
            if (sender != null)
                gm.PlaceSquadPing(pos, sender, fromNetwork: true);

            if (IsServer)
            {
                using var fwd = new FastBufferWriter(64, Allocator.Temp);
                fwd.WriteValueSafe(teamId);
                fwd.WriteValueSafe(pos);
                fwd.WriteValueSafe(lblFs);
                SendToAllRemoteClients(MsgSquadPing, fwd, NetworkDelivery.Reliable, excludeClientId: senderClientId);
            }
        }

        public void SendKillConfirmToClient(ulong targetClientId, string victimName, int newKills, bool isAssist, int newKillstreak = -1)
        {
            if (!IsServer || !IsConnected || targetClientId == NetworkManager.ServerClientId) return;
            using var writer = new FastBufferWriter(84, Allocator.Temp);
            writer.WriteValueSafe(newKills);
            writer.WriteValueSafe(newKillstreak);
            writer.WriteValueSafe(isAssist ? (byte)1 : (byte)0);
            writer.WriteValueSafe(new FixedString64Bytes(SafeTruncate(victimName, 40)));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgKillConfirm, targetClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnKillConfirmMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out int newKills);
            reader.ReadValueSafe(out int newKillstreak);
            reader.ReadValueSafe(out byte assistByte);
            reader.ReadValueSafe(out FixedString64Bytes victimFs);
            GameManager.Instance?.LocalPlayer?.ApplyClientKillConfirm(victimFs.ToString(), newKills, assistByte != 0, newKillstreak);
        }

        public void SendClientChooseAugment(int combatantIdx, int augmentIdInt)
        {
            if (IsServer || !IsConnected || combatantIdx < 0) return;
            using var writer = new FastBufferWriter(8, Allocator.Temp);
            writer.WriteValueSafe((short)combatantIdx);
            writer.WriteValueSafe((byte)Mathf.Clamp(augmentIdInt, 0, 255));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgChooseAugment, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnChooseAugmentMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out short combatantIdx);
            reader.ReadValueSafe(out byte augmentByte);
            var gm = GameManager.Instance;
            if (gm == null || combatantIdx < 0 || combatantIdx >= gm.AllCombatants.Count) return;
            var c = gm.AllCombatants[combatantIdx];
            if (c == null || !c.IsRemoteHuman || c.NetworkOwnerClientId != senderClientId) return;
            c.AddAugment((AugmentId)augmentByte);
        }

        public void BroadcastTdmScores(int[] scores)
        {
            if (!IsServer || !IsConnected || scores == null || scores.Length < 4) return;
            var gm = GameManager.Instance;
            bool hasDom = gm != null && gm.IsDominationMode;
            using var writer = new FastBufferWriter(32, Allocator.Temp);
            for (int i = 0; i < 4; i++)
                writer.WriteValueSafe(scores[i]);
            writer.WriteValueSafe(hasDom ? (byte)1 : (byte)0);
            if (hasDom)
            {
                byte contestedMask = 0;
                for (int z = 0; z < 3; z++)
                {
                    var dz = gm.DominationZones[z];
                    writer.WriteValueSafe((sbyte)Mathf.Clamp(dz.ownerTeam, -1, 3));
                    writer.WriteValueSafe((byte)Mathf.Clamp(Mathf.RoundToInt(dz.progress * 100f), 0, 100));
                    if (dz.contested) contestedMask |= (byte)(1 << z);
                }
                writer.WriteValueSafe(contestedMask);
            }
            SendToAllRemoteClients(MsgTdmScores, writer, NetworkDelivery.Reliable);
        }

        private void OnTdmScoresMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            int[] scores = new int[4];
            for (int i = 0; i < 4; i++)
                reader.ReadValueSafe(out scores[i]);
            GameManager.Instance?.ApplyNetworkTdmScores(scores);
            reader.ReadValueSafe(out byte hasDom);
            if (hasDom != 0)
            {
                sbyte[] owners = new sbyte[3];
                byte[] prog = new byte[3];
                for (int z = 0; z < 3; z++)
                {
                    reader.ReadValueSafe(out owners[z]);
                    reader.ReadValueSafe(out prog[z]);
                }
                reader.ReadValueSafe(out byte contestedMask);
                GameManager.Instance?.ApplyNetworkDominationZones(owners, prog, contestedMask);
            }
        }

        public void SendClientTriggerKillstreak(int combatantIdx, byte streakByte, Vector2 targetPos)
        {
            SendClientTriggerKillstreak(combatantIdx, streakByte, new List<Vector2> { targetPos });
        }

        public void SendClientTriggerKillstreak(int combatantIdx, byte streakByte, IReadOnlyList<Vector2> targets)
        {
            if (IsServer || !IsConnected || combatantIdx < 0) return;
            byte count = (byte)(targets != null ? Mathf.Clamp(targets.Count, 1, 3) : 1);
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            writer.WriteValueSafe((short)combatantIdx);
            writer.WriteValueSafe(streakByte);
            writer.WriteValueSafe(count);
            for (int i = 0; i < count; i++)
                writer.WriteValueSafe(targets != null && i < targets.Count ? targets[i] : Vector2.zero);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgKillstreakActivate, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnKillstreakActivateMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out short combatantIdx);
            reader.ReadValueSafe(out byte streakByte);
            reader.ReadValueSafe(out byte count);
            int targetCount = Mathf.Clamp(count, 1, 3);
            var targets = new List<Vector2>(targetCount);
            for (int i = 0; i < targetCount; i++)
            {
                reader.ReadValueSafe(out Vector2 pt);
                targets.Add(pt);
            }

            var gm = GameManager.Instance;
            if (gm == null || !gm.IsTdmMode || combatantIdx < 0 || combatantIdx >= gm.AllCombatants.Count) return;
            var caller = gm.AllCombatants[combatantIdx];
            if (caller == null || !caller.IsAlive || caller.IsDropping || !caller.IsRemoteHuman || caller.NetworkOwnerClientId != senderClientId) return;

            var streakType = (TdmKillstreakType)Mathf.Clamp(streakByte, 0, 4);
            if (caller.ConsumeReadyKillstreak(streakType))
            {
                if (streakType == TdmKillstreakType.OrbitalStrike)
                    gm.ActivateOrbitalStrikes(caller, targets, fromNetwork: true);
                else
                    gm.ActivateTdmKillstreak(caller, streakType, targets[0], fromNetwork: true);
            }
        }

        public void BroadcastKillstreakEvent(int callerIdx, byte streakByte, Vector2 targetPos, float param)
        {
            BroadcastKillstreakEvent(callerIdx, streakByte, new List<Vector2> { targetPos }, param);
        }

        public void BroadcastKillstreakEvent(int callerIdx, byte streakByte, IReadOnlyList<Vector2> targets, float param)
        {
            if (!IsServer || !IsConnected || callerIdx < 0) return;
            byte count = (byte)(targets != null ? Mathf.Clamp(targets.Count, 1, 3) : 1);
            using var writer = new FastBufferWriter(44, Allocator.Temp);
            writer.WriteValueSafe((short)callerIdx);
            writer.WriteValueSafe(streakByte);
            writer.WriteValueSafe(param);
            writer.WriteValueSafe(count);
            for (int i = 0; i < count; i++)
                writer.WriteValueSafe(targets != null && i < targets.Count ? targets[i] : Vector2.zero);
            SendToAllRemoteClients(MsgKillstreakEvent, writer, NetworkDelivery.Reliable);
        }

        private void OnKillstreakEventMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out short callerIdx);
            reader.ReadValueSafe(out byte streakByte);
            reader.ReadValueSafe(out float param);
            reader.ReadValueSafe(out byte count);
            int targetCount = Mathf.Clamp(count, 1, 3);
            var targets = new List<Vector2>(targetCount);
            for (int i = 0; i < targetCount; i++)
            {
                reader.ReadValueSafe(out Vector2 pt);
                targets.Add(pt);
            }

            var gm = GameManager.Instance;
            if (gm == null || callerIdx < 0 || callerIdx >= gm.AllCombatants.Count) return;
            var caller = gm.AllCombatants[callerIdx];
            if (caller == null) return;
            gm.ApplyNetworkKillstreakEvent(caller, (TdmKillstreakType)Mathf.Clamp(streakByte, 0, 4), targets, param);
        }

        public void BroadcastArenaLootRefresh()
        {
            if (!IsServer || !IsConnected) return;
            var allPickups = PickupItem.ActivePickups;
            int total = allPickups.Count;
            const int batchMax = 25;

            if (total == 0)
            {
                using var emptyWriter = new FastBufferWriter(8, Allocator.Temp);
                emptyWriter.WriteValueSafe((byte)1);
                emptyWriter.WriteValueSafe((byte)0);
                SendToAllRemoteClients(MsgArenaLootRefresh, emptyWriter, NetworkDelivery.Reliable);
                return;
            }

            int offset = 0;
            bool firstChunk = true;
            while (offset < total)
            {
                int count = Mathf.Min(batchMax, total - offset);
                using var writer = new FastBufferWriter(16 + count * 52, Allocator.Temp);
                writer.WriteValueSafe(firstChunk ? (byte)1 : (byte)0);
                writer.WriteValueSafe((byte)count);
                for (int i = 0; i < count; i++)
                {
                    var p = allPickups[offset + i];
                    if (p == null)
                    {
                        writer.WriteValueSafe(Vector2.zero);
                        writer.WriteValueSafe((byte)PickupKind.Ammo);
                        writer.WriteValueSafe((byte)0);
                        writer.WriteValueSafe((byte)0);
                        writer.WriteValueSafe(0);
                        writer.WriteValueSafe(new FixedString32Bytes(""));
                        continue;
                    }
                    writer.WriteValueSafe((Vector2)p.transform.position);
                    writer.WriteValueSafe((byte)p.kind);
                    writer.WriteValueSafe((byte)p.rarity);
                    writer.WriteValueSafe((byte)p.ammoType);
                    writer.WriteValueSafe(p.amount);
                    writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(p.itemId, 24)));
                }
                SendToAllRemoteClients(MsgArenaLootRefresh, writer, NetworkDelivery.Reliable);
                firstChunk = false;
                offset += count;
            }
            ReconcileAndBroadcastRelicRegistry();
        }

        private void OnArenaLootRefreshMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out byte clearByte);
            reader.ReadValueSafe(out byte countByte);

            if (clearByte != 0)
            {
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
                GameManager.Instance?.UI?.PushKillFeed("Neue Waffen & Items wurden auf der Karte verteilt!");
                if (GameManager.Instance != null && GameManager.Instance.LocalPlayer != null && GameManager.Instance.LocalPlayer.IsAlive)
                    SoundLibrary.Play2D("pickup", 0.35f, 0.04f);
            }

            for (int i = 0; i < countByte; i++)
            {
                reader.ReadValueSafe(out Vector2 pos);
                reader.ReadValueSafe(out byte kindByte);
                reader.ReadValueSafe(out byte rarityByte);
                reader.ReadValueSafe(out byte ammoByte);
                reader.ReadValueSafe(out int amount);
                reader.ReadValueSafe(out FixedString32Bytes idFs);
                if (amount <= 0) continue;

                PickupKind kind = (PickupKind)kindByte;
                string id = idFs.ToString();
                if (kind == PickupKind.Weapon)
                {
                    var def = WeaponDatabase.Instance.GetWeapon(id);
                    if (def != null)
                    {
                        PickupItem.SpawnWeapon(pos, def, (ItemRarity)rarityByte, amount);
                        if (def.isRelic)
                            WeaponDatabase.RegisterSyncedMatchRelic(def.id, heldByCombatant: false);
                    }
                }
                else if (kind == PickupKind.Heal)
                {
                    var heal = WeaponDatabase.Instance.GetHeal(id);
                    if (heal != null) PickupItem.SpawnHeal(pos, heal, amount);
                }
                else if (kind == PickupKind.Ammo)
                {
                    PickupItem.SpawnAmmo(pos, (AmmoType)ammoByte, amount);
                }
            }
            Physics2D.SyncTransforms();
        }
    }
}
#endif
