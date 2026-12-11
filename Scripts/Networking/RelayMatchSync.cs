#if UNITY_RELAY_ENABLED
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

        private float _snapshotTimer;
        private float _stormSyncTimer;
        private float _clientSendTimer;
        private CustomMessagingManager _registeredCmm;

        private bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        private bool IsConnected => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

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
            _registeredCmm = cmm;
        }

        public void ResetSessionState()
        {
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
                _registeredCmm = null;
            }
        }

        private void Update()
        {
            if (!IsConnected) return;
            RegisterHandlers();

            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing || gm.IsLobbyDemo) return;

            if (IsServer)
            {
                _snapshotTimer -= Time.deltaTime;
                if (_snapshotTimer <= 0f)
                {
                    _snapshotTimer = 0.05f; // 20 Hz chunked host -> clients sync
                    BroadcastCombatantSnapshots();
                }

                _stormSyncTimer -= Time.deltaTime;
                if (_stormSyncTimer <= 0f)
                {
                    _stormSyncTimer = 0.25f; // 4 Hz storm sync
                    BroadcastStormState();
                }
            }
            else if (gm.LocalPlayer != null && gm.LocalPlayer.IsAlive)
            {
                _clientSendTimer -= Time.deltaTime;
                if (_clientSendTimer <= 0f)
                {
                    _clientSendTimer = 0.05f; // 20 Hz client -> host state sync
                    int idx = gm.LocalPlayer.CombatantIndex >= 0 ? gm.LocalPlayer.CombatantIndex : gm.AllCombatants.IndexOf(gm.LocalPlayer);
                    if (idx >= 0)
                    {
                        var slot = gm.LocalPlayer.Inventory.ActiveSlot;
                        int weaponIdx = slot.itemType == SlotItemType.Weapon ? WeaponDatabase.Instance.GetWeaponIndex(slot.itemId) : -1;
                        SendClientStateToServer(idx, gm.LocalPlayer.transform.position, gm.LocalPlayer.AimDirection, weaponIdx);
                    }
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
            var members = NetworkSessionManager.Instance != null ? NetworkSessionManager.Instance.LobbyMembers : null;
            int mCount = members != null ? Mathf.Min(members.Count, 12) : 0;
            using var writer = new FastBufferWriter(16 + mCount * 72, Allocator.Temp);
            writer.WriteValueSafe(connectedCount);
            writer.WriteValueSafe(mCount);
            for (int i = 0; i < mCount; i++)
                writer.WriteValueSafe(new FixedString64Bytes(members[i] ?? ""));
            SendToAllRemoteClients(MsgLobbyInfo, writer, NetworkDelivery.Reliable);
        }

        private void OnLobbyInfoMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out int count);
            reader.ReadValueSafe(out int mCount);
            var names = new string[mCount];
            for (int i = 0; i < mCount; i++)
            {
                reader.ReadValueSafe(out FixedString64Bytes fs);
                names[i] = fs.ToString();
            }
            NetworkSessionManager.Instance?.ApplyClientLobbyInfo(count, names);
        }

        public void SendClientHello(string playerName)
        {
            if (IsServer || !IsConnected) return;
            using var writer = new FastBufferWriter(72, Allocator.Temp);
            writer.WriteValueSafe(new FixedString64Bytes(playerName ?? "Spieler"));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgClientHello, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnClientHelloMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (!IsServer) return;
            reader.ReadValueSafe(out FixedString64Bytes fs);
            NetworkSessionManager.Instance?.RegisterClientDisplayName(senderClientId, fs.ToString());
        }

        public void StartMatchClientRpc(int mapSeed, int difficultyInt, int teamModeInt, int humanTeamIndex, ulong[] clientIds)
        {
            if (!IsServer || !IsConnected) return;
            int count = clientIds != null ? clientIds.Length : 0;
            using var writer = new FastBufferWriter(24 + count * 8, Allocator.Temp);
            writer.WriteValueSafe(mapSeed);
            writer.WriteValueSafe(difficultyInt);
            writer.WriteValueSafe(teamModeInt);
            writer.WriteValueSafe(humanTeamIndex);
            writer.WriteValueSafe(count);
            for (int i = 0; i < count; i++)
                writer.WriteValueSafe(clientIds[i]);

            SendToAllRemoteClients(MsgStartMatch, writer, NetworkDelivery.Reliable);
        }

        private void OnStartMatchMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (IsServer) return;
            reader.ReadValueSafe(out int mapSeed);
            reader.ReadValueSafe(out int diffInt);
            reader.ReadValueSafe(out int modeInt);
            reader.ReadValueSafe(out int humanTeamIndex);
            reader.ReadValueSafe(out int count);
            ulong[] clientIds = new ulong[count];
            for (int i = 0; i < count; i++)
                reader.ReadValueSafe(out clientIds[i]);
            GameManager.Instance?.StartClientMatchFromSync(mapSeed, (BotDifficulty)diffInt, (TeamMode)modeInt, humanTeamIndex, clientIds);
        }

        // ────────────────────── CLIENT <-> HOST STATE SNAPSHOTS ──────────────────────

        private void SendClientStateToServer(int combatantIdx, Vector2 pos, Vector2 aim, int weaponIdx)
        {
            var inv = GameManager.Instance?.LocalPlayer?.Inventory;
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            writer.WriteValueSafe(combatantIdx);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe(aim);
            writer.WriteValueSafe((short)weaponIdx);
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
            reader.ReadValueSafe(out Vector2 aim);
            reader.ReadValueSafe(out short weaponIdx);
            reader.ReadValueSafe(out ushort aLight);
            reader.ReadValueSafe(out ushort aMed);
            reader.ReadValueSafe(out ushort aHeavy);
            reader.ReadValueSafe(out ushort aShells);
            reader.ReadValueSafe(out ushort aExplosive);

            var gm = GameManager.Instance;
            if (gm == null || combatantIdx < 0 || combatantIdx >= gm.AllCombatants.Count) return;
            var c = gm.AllCombatants[combatantIdx];
            if (c == null || c == gm.LocalPlayer || !c.IsRemoteHuman || c.NetworkOwnerClientId != senderClientId) return;

            if (((Vector2)c.transform.position - pos).sqrMagnitude < 16f * 16f)
                c.transform.position = Vector2.Lerp(c.transform.position, pos, 0.78f);
            else
                c.transform.position = pos;
            c.AimDirection = aim;

            if (c.Inventory != null)
            {
                c.Inventory.SetAmmoReserve(AmmoType.Light, aLight);
                c.Inventory.SetAmmoReserve(AmmoType.Medium, aMed);
                c.Inventory.SetAmmoReserve(AmmoType.Heavy, aHeavy);
                c.Inventory.SetAmmoReserve(AmmoType.Shells, aShells);
                c.Inventory.SetAmmoReserve(AmmoType.Explosive, aExplosive);
            }

            var wDef = WeaponDatabase.Instance.GetWeaponByIndex(weaponIdx);
            if (wDef != null)
                c.ApplyNetworkVitals(c.Health, c.Shield, c.Overshield, c.IsDowned, wDef.id, c.Kills);
        }

        private void BroadcastCombatantSnapshots()
        {
            var all = GameManager.Instance.AllCombatants;
            int total = Mathf.Min(all.Count, 54);
            if (total == 0) return;

            // Chunk into <= 24 combatants per packet (~608 bytes) to stay safely under UDP MTU
            const int chunkSize = 24;
            for (int start = 0; start < total; start += chunkSize)
            {
                int count = Mathf.Min(chunkSize, total - start);
                using var writer = new FastBufferWriter(32 + count * 24, Allocator.Temp);
                writer.WriteValueSafe(LagCompensationSystem.GetSyncTime());
                writer.WriteValueSafe((ushort)start);
                writer.WriteValueSafe((ushort)count);

                for (int i = 0; i < count; i++)
                {
                    var c = all[start + i];
                    Vector2 pos = c != null ? (Vector2)c.transform.position : Vector2.zero;
                    Vector2 aim = c != null ? c.AimDirection : Vector2.right;
                    float aimAngle = Mathf.Atan2(aim.y, aim.x);
                    float hp = (c != null && c.IsAlive) ? (c.IsDowned ? c.DownedHealth : c.Health) : -1f;
                    ushort shQ = c != null ? (ushort)Mathf.Clamp(Mathf.RoundToInt(c.Shield * 10f), 0, 2000) : (ushort)0;
                    ushort ovQ = c != null ? (ushort)Mathf.Clamp(Mathf.RoundToInt(c.Overshield * 10f), 0, 2000) : (ushort)0;
                    byte flags = (byte)(c != null && c.IsDowned ? 1 : 0);
                    short wIdx = -1;
                    if (c != null && c.Inventory != null && c.Inventory.ActiveSlot.itemType == SlotItemType.Weapon)
                        wIdx = (short)WeaponDatabase.Instance.GetWeaponIndex(c.Inventory.ActiveSlot.itemId);
                    byte kills = c != null ? (byte)Mathf.Clamp(c.Kills, 0, 255) : (byte)0;

                    writer.WriteValueSafe(pos);
                    writer.WriteValueSafe(aimAngle);
                    writer.WriteValueSafe(hp);
                    writer.WriteValueSafe(shQ);
                    writer.WriteValueSafe(ovQ);
                    writer.WriteValueSafe(flags);
                    writer.WriteValueSafe(wIdx);
                    writer.WriteValueSafe(kills);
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

            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out Vector2 pos);
                reader.ReadValueSafe(out float aimAngle);
                reader.ReadValueSafe(out float hp);
                reader.ReadValueSafe(out ushort shQ);
                reader.ReadValueSafe(out ushort ovQ);
                reader.ReadValueSafe(out byte flags);
                reader.ReadValueSafe(out short wIdx);
                reader.ReadValueSafe(out byte kills);

                int idx = start + i;
                if (idx < all.Count)
                {
                    var c = all[idx];
                    if (c == null) continue;
                    float sh = shQ * 0.1f;
                    float ov = ovQ * 0.1f;
                    bool isDowned = (flags & 1) != 0;
                    var wDef = WeaponDatabase.Instance.GetWeaponByIndex(wIdx);
                    string wId = wDef != null ? wDef.id : null;

                    if (c == gm.LocalPlayer)
                    {
                        c.ApplyNetworkVitals(hp, sh, ov, isDowned, null, kills);
                        continue;
                    }

                    c.ApplyNetworkVitals(hp, sh, ov, isDowned, wId, kills);
                    if (c.IsAlive)
                    {
                        if (((Vector2)c.transform.position - pos).sqrMagnitude < 14f * 14f)
                            c.transform.position = Vector2.Lerp(c.transform.position, pos, 0.45f);
                        else
                            c.transform.position = pos;
                        c.AimDirection = new Vector2(Mathf.Cos(aimAngle), Mathf.Sin(aimAngle));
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

        public void ReportClientChestOpenServerRpc(Vector2 chestPos)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(12, Allocator.Temp);
            writer.WriteValueSafe(chestPos);
            if (IsServer)
                SendToAllRemoteClients(MsgChestOpen, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgChestOpen, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnChestOpenMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 chestPos);
            var chests = FindObjectsByType<LootChest>(FindObjectsSortMode.None);
            for (int i = 0; i < chests.Length; i++)
            {
                if (chests[i] != null && !chests[i].IsOpened && ((Vector2)chests[i].transform.position - chestPos).sqrMagnitude < 1.2f)
                {
                    chests[i].Open(null);
                    break;
                }
            }
            if (IsServer)
            {
                using var writer = new FastBufferWriter(12, Allocator.Temp);
                writer.WriteValueSafe(chestPos);
                SendToAllRemoteClients(MsgChestOpen, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
            }
        }

        private static string SafeTruncate(string value, int maxChars)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Length <= maxChars ? value : value.Substring(0, maxChars);
        }

        public void ReportPickupClaimed(Vector2 pickupPos, int kindInt, string itemId)
        {
            if (!IsConnected) return;
            using var writer = new FastBufferWriter(56, Allocator.Temp);
            writer.WriteValueSafe(pickupPos);
            writer.WriteValueSafe((byte)kindInt);
            writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(itemId, 24)));
            if (IsServer)
                SendToAllRemoteClients(MsgPickupClaim, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgPickupClaim, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
        }

        private void OnPickupClaimMsg(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector2 pickupPos);
            reader.ReadValueSafe(out byte kindByte);
            reader.ReadValueSafe(out FixedString32Bytes fsId);
            string id = fsId.ToString();

            var pickups = FindObjectsByType<PickupItem>(FindObjectsSortMode.None);
            PickupItem best = null;
            float bestDistSq = 2.2f * 2.2f;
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
            if (best != null) Destroy(best.gameObject);

            if (IsServer)
            {
                using var writer = new FastBufferWriter(48, Allocator.Temp);
                writer.WriteValueSafe(pickupPos);
                writer.WriteValueSafe(kindByte);
                writer.WriteValueSafe(fsId);
                SendToAllRemoteClients(MsgPickupClaim, writer, NetworkDelivery.Reliable, excludeClientId: senderClientId);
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
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe(pos);
            writer.WriteValueSafe((byte)kindInt);
            writer.WriteValueSafe((byte)rarityInt);
            writer.WriteValueSafe((byte)ammoTypeInt);
            writer.WriteValueSafe(amount);
            writer.WriteValueSafe(new FixedString32Bytes(SafeTruncate(itemId, 24)));
            if (IsServer)
                SendToAllRemoteClients(MsgDropItem, writer, NetworkDelivery.Reliable);
            else
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MsgDropItem, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable);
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

            PickupKind kind = (PickupKind)kindByte;
            if (kind == PickupKind.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(id);
                if (def != null) PickupItem.SpawnWeapon(pos, def, (ItemRarity)rarityByte, amount);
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
                    for (int k = 0; k < gm.AllCombatants.Count; k++)
                    {
                        var rc = gm.AllCombatants[k];
                        if (rc != null && rc.IsRemoteHuman && rc.NetworkOwnerClientId == cid &&
                            ((Vector2)rc.transform.position - muzzlePos).sqrMagnitude <= 45f * 45f)
                        {
                            nearClient = true;
                            break;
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

        public void ReportClientHitServerRpc(int shooterIndex, int targetIndex, Vector2 shotOrigin, Vector2 shotDir, float clientShotServerTime, float damage, float range)
        {
            if (!IsConnected || IsServer) return;
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            writer.WriteValueSafe(shooterIndex);
            writer.WriteValueSafe(targetIndex);
            writer.WriteValueSafe(shotOrigin);
            writer.WriteValueSafe(shotDir);
            writer.WriteValueSafe(clientShotServerTime);
            writer.WriteValueSafe(damage);
            writer.WriteValueSafe(range);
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

            var gm = GameManager.Instance;
            if (gm == null || gm.LagComp == null) return;
            var all = gm.AllCombatants;
            if (shooterIndex < 0 || shooterIndex >= all.Count || targetIndex < 0 || targetIndex >= all.Count) return;

            var shooter = all[shooterIndex];
            var target = all[targetIndex];
            if (shooter == null || !shooter.IsRemoteHuman || shooter.NetworkOwnerClientId != senderClientId) return;

            if (gm.LagComp.ValidateClientHit(shooter, target, shotOrigin, shotDir, clientShotServerTime, range))
            {
                target.TakeDamage(damage, shooter, shotDir.normalized * 1.5f, isStormDamage: false);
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

        public void SendMatchEndToClient(ulong targetClientId, bool victory, int placement, string killerName, int kills, float damage, float duration)
        {
            if (!IsServer || !IsConnected || targetClientId == NetworkManager.ServerClientId) return;
            using var writer = new FastBufferWriter(112, Allocator.Temp);
            writer.WriteValueSafe(victory ? (byte)1 : (byte)0);
            writer.WriteValueSafe(placement);
            writer.WriteValueSafe(kills);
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
            reader.ReadValueSafe(out float damage);
            reader.ReadValueSafe(out float duration);
            reader.ReadValueSafe(out FixedString64Bytes killerFs);
            GameManager.Instance?.ApplyNetworkMatchEnd(winByte != 0, placement, killerFs.ToString(), kills, damage, duration);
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
            c.RespawnAt(pos);
            if (c == gm.LocalPlayer)
            {
                gm.LocalRespawnSecondsLeft = 0f;
                gm.FogOfWar?.Initialize(c.transform);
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
    }
}
#endif
