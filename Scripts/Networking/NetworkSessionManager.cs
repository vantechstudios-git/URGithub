using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

#if UNITY_RELAY_ENABLED
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
#endif

namespace CircleRoyale
{
    public enum NetSessionRole
    {
        Offline,
        Host,
        Client
    }

    /// <summary>
    /// Manages Multiplayer Lobbies via Unity Relay (Host = Lobby Leader, runs AI & Lag Compensation).
    /// Supports Solo, Duo, and Squad modes with 200ms lag-compensation tolerance.
    /// Activate full Unity Relay transport via Editor menu: Simple Royale -> Multiplayer -> Install Unity Relay & Netcode.
    /// </summary>
    public class NetworkSessionManager : MonoBehaviour
    {
        public static NetworkSessionManager Instance { get; private set; }

        public NetSessionRole Role { get; private set; } = NetSessionRole.Offline;
        public string CurrentJoinCode { get; private set; } = "";
        public string StatusMessage { get; private set; } = "Offline (Einzelspieler)";
        public int ConnectedPlayersCount { get; private set; } = 1;
        public int SyncedMapSeed { get; private set; }
        public string PendingLocalPlayerName { get; private set; }

        public string GetLocalPreferredPlayerName(string fallback = "Spieler")
        {
            if (!string.IsNullOrWhiteSpace(PendingLocalPlayerName))
                return PendingLocalPlayerName.Trim();
            string saved = PlayerPrefs.GetString("CR_PlayerName", "");
            return string.IsNullOrWhiteSpace(saved) ? fallback : saved.Trim();
        }

        public void SetSyncedMapSeed(int seed)
        {
            SyncedMapSeed = seed;
        }
        public bool IsRelayPackageActive
        {
            get
            {
#if UNITY_RELAY_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        public struct DiscoveredLobby
        {
            public string hostName;
            public string joinCode;
            public string modeName;
            public int playerCount;
            public float lastSeenTime;
            public bool isGlobal;
            public string lobbyId;
        }

        public struct ClientProfile
        {
            public string displayName;
            public int colorIndex;
            public int accessoryIndex;
            public int rankedTier;
            public int killFxIndex;
            public int runTrailIndex;
            public int dashTrailIndex;
            public int tracerIndex;
        }

        public TeamMode HostedTeamMode { get; private set; } = TeamMode.Solo;
        public TeamMode SyncedTeamMode { get; private set; } = TeamMode.Solo;
        public MatchModeType HostedMatchMode { get; private set; } = MatchModeType.Royale;
        public MatchModeType SyncedMatchMode { get; private set; } = MatchModeType.Royale;
        public bool HostedIsFfa { get; private set; }
        public bool SyncedIsFfa { get; private set; }
        public int HostedTdmTeams { get; private set; }
        public int SyncedTdmTeams { get; private set; }
        public bool HostedIsDomination { get; private set; }
        public bool SyncedIsDomination { get; private set; }
        public bool IsPublicLobby { get; private set; } = true;
        public bool IsGlobalBrowserBusy { get; private set; }
        public string GlobalBrowserStatus { get; private set; } = "";

        public readonly List<string> LobbyMembers = new List<string>();
        public readonly List<ulong> ConnectedClientIds = new List<ulong>();
        public readonly List<DiscoveredLobby> DiscoveredLobbies = new List<DiscoveredLobby>();
        private readonly Dictionary<ulong, string> _clientDisplayNames = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, ClientProfile> _clientProfiles = new Dictionary<ulong, ClientProfile>();
        public event Action OnSessionStateChanged;

        private const int DiscoveryPort = 47779;
        private UdpClient _udpBroadcaster;
        private UdpClient _udpListener;
        private float _nextBroadcastTime;
        private string _hostedModeName = "Solo";
        private string _activeGlobalLobbyId;
        private float _nextGlobalHeartbeatTime;
        private bool _lastGlobalLockedState;

        private static string FormatHostedModeLabel(MatchModeType matchMode, TeamMode teamMode)
        {
            return matchMode switch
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

        private void ApplyHostedModeInternal(TeamMode mode, bool isFfa, int tdmTeams, bool isDomination, MatchModeType? matchMode)
        {
            MatchModeType resolved = matchMode ?? GameManager.DeriveMatchMode(isFfa, tdmTeams, isDomination);
            HostedMatchMode = resolved;
            HostedIsDomination = resolved == MatchModeType.Domination;
            HostedTdmTeams = HostedIsDomination ? 2 : (resolved == MatchModeType.Tdm2 ? 2 : (resolved == MatchModeType.Tdm4 ? 4 : 0));
            HostedIsFfa = resolved == MatchModeType.FfaEndless || resolved == MatchModeType.Ffa100 || resolved == MatchModeType.Ffa300 || resolved == MatchModeType.GunGame;
            HostedTeamMode = (HostedIsFfa || HostedTdmTeams > 0 || resolved == MatchModeType.EndlessRoyale) ? TeamMode.Solo : mode;
            _hostedModeName = FormatHostedModeLabel(resolved, HostedTeamMode);
        }

        public void SetHostedMode(TeamMode mode, bool isFfa, int tdmTeams = 0, bool isDomination = false, MatchModeType? matchMode = null)
        {
            ApplyHostedModeInternal(mode, isFfa, tdmTeams, isDomination, matchMode);
#if UNITY_RELAY_ENABLED
            if (Role == NetSessionRole.Host)
            {
                RelayMatchSync.Instance?.BroadcastLobbyInfo(ConnectedPlayersCount);
                _ = UpdateGlobalLobbyMetadataAsync();
            }
#endif
        }

        public void SetPublicLobby(bool isPublic)
        {
            IsPublicLobby = isPublic;
            PlayerPrefs.SetInt("CR_PublicLobby", isPublic ? 1 : 0);
            PlayerPrefs.Save();
#if UNITY_RELAY_ENABLED
            if (Role == NetSessionRole.Host && !string.IsNullOrEmpty(CurrentJoinCode))
            {
                if (isPublic && string.IsNullOrEmpty(_activeGlobalLobbyId))
                {
                    string hName = LobbyMembers.Count > 0 ? LobbyMembers[0].Replace(" (Host / Leader)", "") : GetLocalPreferredPlayerName("Host");
                    _ = CreateGlobalLobbyAsync(hName);
                }
                else if (!isPublic && !string.IsNullOrEmpty(_activeGlobalLobbyId))
                {
                    string idToDelete = _activeGlobalLobbyId;
                    _activeGlobalLobbyId = null;
                    _ = DeleteGlobalLobbyAsync(idToDelete);
                }
            }
#endif
            OnSessionStateChanged?.Invoke();
        }

        public void SetHostedTeamMode(TeamMode mode)
        {
            SetHostedMode(mode, HostedIsFfa, HostedTdmTeams, HostedIsDomination, HostedMatchMode);
        }

        public void RegisterLocalHostProfile(string hostName)
        {
            string clean = string.IsNullOrWhiteSpace(hostName) ? GetLocalPreferredPlayerName("Host") : hostName.Trim();
            PendingLocalPlayerName = clean;
            _clientProfiles[0] = new ClientProfile
            {
                displayName = clean,
                colorIndex = CosmeticShopSystem.Data.selectedColorIndex,
                accessoryIndex = CosmeticShopSystem.GetSelectedAccessoryIndex(),
                rankedTier = RankedSystem.Data.selectedCosmeticTier,
                killFxIndex = CosmeticShopSystem.GetSelectedKillFxIndex(),
                runTrailIndex = CosmeticShopSystem.GetSelectedRunTrailIndex(),
                dashTrailIndex = CosmeticShopSystem.GetSelectedDashTrailIndex(),
                tracerIndex = CosmeticShopSystem.GetSelectedTracerIndex()
            };
            _clientDisplayNames[0] = clean;
            if (LobbyMembers.Count > 0)
                LobbyMembers[0] = $"{clean} (Host / Leader)";
        }

        public void NotifyLocalProfileUpdated(string playerName)
        {
            string clean = string.IsNullOrWhiteSpace(playerName) ? GetLocalPreferredPlayerName("Spieler_1") : playerName.Trim();
            PendingLocalPlayerName = clean;
            PlayerPrefs.SetString("CR_PlayerName", clean);
            PlayerPrefs.Save();

            if (Role == NetSessionRole.Host)
            {
                RegisterLocalHostProfile(clean);
#if UNITY_RELAY_ENABLED
                RelayMatchSync.Instance?.BroadcastLobbyInfo(ConnectedPlayersCount);
#endif
                OnSessionStateChanged?.Invoke();
            }
            else if (Role == NetSessionRole.Client)
            {
#if UNITY_RELAY_ENABLED
                if (RelayMatchSync.Instance != null && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
                {
                    RelayMatchSync.Instance.SendClientHello(
                        clean,
                        CosmeticShopSystem.Data.selectedColorIndex,
                        CosmeticShopSystem.GetSelectedAccessoryIndex(),
                        RankedSystem.Data.selectedCosmeticTier,
                        CosmeticShopSystem.GetSelectedKillFxIndex(),
                        CosmeticShopSystem.GetSelectedRunTrailIndex(),
                        CosmeticShopSystem.GetSelectedDashTrailIndex(),
                        CosmeticShopSystem.GetSelectedTracerIndex());
                }
#endif
            }
        }

        public bool TryGetClientProfile(ulong clientId, out ClientProfile profile)
        {
            return _clientProfiles.TryGetValue(clientId, out profile);
        }

        public void ApplySyncedProfiles(ulong[] clientIds, ClientProfile[] profiles)
        {
            if (clientIds == null || profiles == null) return;
            int len = Mathf.Min(clientIds.Length, profiles.Length);
            for (int i = 0; i < len; i++)
                _clientProfiles[clientIds[i]] = profiles[i];
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsPublicLobby = PlayerPrefs.GetInt("CR_PublicLobby", 1) == 1;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            StopLanDiscovery();
            if (!string.IsNullOrEmpty(_activeGlobalLobbyId))
            {
                string id = _activeGlobalLobbyId;
                _activeGlobalLobbyId = null;
                _ = DeleteGlobalLobbyAsync(id);
            }
        }

        private void OnApplicationQuit()
        {
            if (!string.IsNullOrEmpty(_activeGlobalLobbyId))
            {
                string id = _activeGlobalLobbyId;
                _activeGlobalLobbyId = null;
                _ = DeleteGlobalLobbyAsync(id);
            }
        }

        private void Update()
        {
            bool inLobbyState = GameManager.Instance == null || GameManager.Instance.State == GameState.Lobby;

            // Host broadcasts active Relay lobby over LAN for the Lobby Browser
            if (Role == NetSessionRole.Host && !string.IsNullOrEmpty(CurrentJoinCode) && inLobbyState)
            {
                if (Time.unscaledTime >= _nextBroadcastTime)
                {
                    _nextBroadcastTime = Time.unscaledTime + 1.5f;
                    BroadcastLanBeacon();
                }
            }

            // Host keeps Global UGS Lobby alive + updates lock status when match starts/ends
            if (Role == NetSessionRole.Host && !string.IsNullOrEmpty(_activeGlobalLobbyId))
            {
                bool shouldLock = !inLobbyState;
                if (shouldLock != _lastGlobalLockedState)
                {
                    _lastGlobalLockedState = shouldLock;
                    _ = UpdateGlobalLobbyMetadataAsync();
                }
                if (Time.unscaledTime >= _nextGlobalHeartbeatTime)
                {
                    _nextGlobalHeartbeatTime = Time.unscaledTime + 15f;
                    _ = SendGlobalHeartbeatAsync();
                }
            }

            // Poll incoming LAN lobby beacons
            if (_udpListener != null)
            {
                try
                {
                    bool changed = false;
                    while (_udpListener.Available > 0)
                    {
                        IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = _udpListener.Receive(ref ep);
                        string msg = Encoding.UTF8.GetString(data);
                        if (!msg.StartsWith("SR_LOBBY|")) continue;
                        string[] parts = msg.Split('|');
                        if (parts.Length < 5) continue;
                        string jCode = parts[2];
                        if (string.IsNullOrEmpty(jCode) || jCode == CurrentJoinCode) continue;

                        int pCount = int.TryParse(parts[4], out int pc) ? pc : 1;
                        var entry = new DiscoveredLobby
                        {
                            hostName = parts[1],
                            joinCode = jCode,
                            modeName = parts[3],
                            playerCount = pCount,
                            lastSeenTime = Time.unscaledTime,
                            isGlobal = false,
                            lobbyId = null
                        };

                        int existing = DiscoveredLobbies.FindIndex(l => l.joinCode == jCode && !l.isGlobal);
                        if (existing >= 0) DiscoveredLobbies[existing] = entry;
                        else
                        {
                            // Keep LAN or Global without duplicates (prefer upgrading slot cleanly)
                            int globalIdx = DiscoveredLobbies.FindIndex(l => l.joinCode == jCode);
                            if (globalIdx < 0)
                                DiscoveredLobbies.Add(entry);
                        }
                        changed = true;
                    }

                    for (int i = DiscoveredLobbies.Count - 1; i >= 0; i--)
                    {
                        float timeout = DiscoveredLobbies[i].isGlobal ? 45f : 5f;
                        if (Time.unscaledTime - DiscoveredLobbies[i].lastSeenTime > timeout)
                        {
                            DiscoveredLobbies.RemoveAt(i);
                            changed = true;
                        }
                    }

                    if (changed) OnSessionStateChanged?.Invoke();
                }
                catch { }
            }
        }

        public void StartLanListener()
        {
            if (_udpListener != null) return;
            try
            {
                _udpListener = new UdpClient();
                _udpListener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _udpListener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                _udpListener.EnableBroadcast = true;
            }
            catch
            {
                _udpListener = null;
            }
        }

        public void StopLanDiscovery()
        {
            try { _udpBroadcaster?.Close(); } catch { }
            try { _udpListener?.Close(); } catch { }
            _udpBroadcaster = null;
            _udpListener = null;
        }

        private void BroadcastLanBeacon()
        {
            try
            {
                if (_udpBroadcaster == null)
                {
                    _udpBroadcaster = new UdpClient();
                    _udpBroadcaster.EnableBroadcast = true;
                }
                string hostName = LobbyMembers.Count > 0 ? LobbyMembers[0].Replace(" (Host / Leader)", "") : "Host";
                string payload = $"SR_LOBBY|{hostName}|{CurrentJoinCode}|{_hostedModeName}|{ConnectedPlayersCount}";
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                _udpBroadcaster.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
            }
            catch { }
        }

        public async Task<bool> StartHostRelayAsync(string hostName, TeamMode mode, bool isFfa = false, int tdmTeams = 0, bool isDomination = false, MatchModeType? matchMode = null)
        {
            ApplyHostedModeInternal(mode, isFfa, tdmTeams, isDomination, matchMode);
            const int maxConnections = 7; // Up to 8 human players across Solo, Duo, Trio, Squad, FFA, and TDM
            Disconnect();
            LobbyMembers.Clear();
            _clientDisplayNames.Clear();
            _clientProfiles.Clear();
            RegisterLocalHostProfile(hostName);
            LobbyMembers.Add($"{hostName} (Host / Leader)");
            ConnectedClientIds.Clear();
            ConnectedPlayersCount = 1;
            SyncedMapSeed = UnityEngine.Random.Range(10000, 999999);

#if UNITY_RELAY_ENABLED
            try
            {
                StatusMessage = "Initialisiere Unity Services...";
                OnSessionStateChanged?.Invoke();

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                StatusMessage = "Erstelle Relay-Allocation...";
                OnSessionStateChanged?.Invoke();

                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
                CurrentJoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                var transport = EnsureNetworkTransport();
                if (transport != null)
                {
                    string host = allocation.RelayServer.IpV4;
                    ushort port = (ushort)allocation.RelayServer.Port;
                    bool isSecure = false;
                    if (allocation.ServerEndpoints != null)
                    {
                        foreach (var ep in allocation.ServerEndpoints)
                        {
                            if (ep.ConnectionType == "dtls")
                            {
                                host = ep.Host;
                                port = (ushort)ep.Port;
                                isSecure = true;
                                break;
                            }
                        }
                    }

                    var relayData = new RelayServerData(
                        host,
                        port,
                        allocation.AllocationIdBytes,
                        allocation.ConnectionData,
                        allocation.ConnectionData,
                        allocation.Key,
                        isSecure);
                    transport.SetRelayServerData(relayData);
                    Role = NetSessionRole.Host;
                    EnsureRelaySync();
                    bool hostStarted = NetworkManager.Singleton.StartHost();
                    Debug.Log($"[RelayDiag] StartHost={hostStarted}, IsListening={NetworkManager.Singleton.IsListening}, Endpoint={host}:{port}, DTLS={isSecure}, Code={CurrentJoinCode}");
                    if (!hostStarted)
                    {
                        Disconnect();
                        StatusMessage = "Relay-Fehler: StartHost fehlgeschlagen";
                        OnSessionStateChanged?.Invoke();
                        return false;
                    }
                }

                Role = NetSessionRole.Host;
                if (IsPublicLobby)
                    await CreateGlobalLobbyAsync(hostName);

                string pubTag = !string.IsNullOrEmpty(_activeGlobalLobbyId) ? " [Global]" : "";
                StatusMessage = $"Host aktiv (Relay{pubTag}) • Join-Code: {CurrentJoinCode}";
                OnSessionStateChanged?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                Disconnect();
                StatusMessage = $"Relay-Fehler: {e.Message}";
                OnSessionStateChanged?.Invoke();
                return false;
            }
#else
            await Task.Yield();
            Role = NetSessionRole.Host;
            CurrentJoinCode = GenerateLocalCode();
            StatusMessage = $"Host bereit (Code: {CurrentJoinCode})";
            OnSessionStateChanged?.Invoke();
            return true;
#endif
        }

        public async Task<bool> JoinClientRelayAsync(string playerName, string joinCode)
        {
            if (string.IsNullOrWhiteSpace(joinCode))
            {
                StatusMessage = "Bitte gültigen Join-Code eingeben!";
                OnSessionStateChanged?.Invoke();
                return false;
            }

            string cleanName = string.IsNullOrWhiteSpace(playerName) ? GetLocalPreferredPlayerName("Spieler_1") : playerName.Trim();
            PendingLocalPlayerName = cleanName;
            PlayerPrefs.SetString("CR_PlayerName", cleanName);
            PlayerPrefs.Save();

            joinCode = joinCode.Trim().ToUpperInvariant();
            Disconnect();
            PendingLocalPlayerName = cleanName;

#if UNITY_RELAY_ENABLED
            try
            {
                StatusMessage = $"Verbinde mit Relay ({joinCode})...";
                OnSessionStateChanged?.Invoke();

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
                var transport = EnsureNetworkTransport();
                if (transport != null)
                {
                    string host = joinAllocation.RelayServer.IpV4;
                    ushort port = (ushort)joinAllocation.RelayServer.Port;
                    bool isSecure = false;
                    if (joinAllocation.ServerEndpoints != null)
                    {
                        foreach (var ep in joinAllocation.ServerEndpoints)
                        {
                            if (ep.ConnectionType == "dtls")
                            {
                                host = ep.Host;
                                port = (ushort)ep.Port;
                                isSecure = true;
                                break;
                            }
                        }
                    }

                    var relayData = new RelayServerData(
                        host,
                        port,
                        joinAllocation.AllocationIdBytes,
                        joinAllocation.ConnectionData,
                        joinAllocation.HostConnectionData,
                        joinAllocation.Key,
                        isSecure);
                    transport.SetRelayServerData(relayData);
                    Role = NetSessionRole.Client;
                    CurrentJoinCode = joinCode;
                    LobbyMembers.Clear();
                    LobbyMembers.Add("Host (Leader)");
                    LobbyMembers.Add($"{playerName} (Client)");
                    ConnectedPlayersCount = 1;
                    StatusMessage = $"Verbinde mit Host ({joinCode})...";
                    EnsureRelaySync();
                    bool clientStarted = NetworkManager.Singleton.StartClient();
                    Debug.Log($"[RelayDiag] StartClient={clientStarted}, IsListening={NetworkManager.Singleton.IsListening}, Endpoint={host}:{port}, DTLS={isSecure}, Code={joinCode}");
                    if (!clientStarted)
                    {
                        Disconnect();
                        StatusMessage = "Beitritt fehlgeschlagen: StartClient fehlgeschlagen";
                        OnSessionStateChanged?.Invoke();
                        return false;
                    }
                }

                OnSessionStateChanged?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                Disconnect();
                StatusMessage = $"Beitritt fehlgeschlagen: {e.Message}";
                OnSessionStateChanged?.Invoke();
                return false;
            }
#else
            await Task.Yield();
            Role = NetSessionRole.Client;
            CurrentJoinCode = joinCode;
            LobbyMembers.Clear();
            LobbyMembers.Add("Host (Leader)");
            LobbyMembers.Add($"{playerName} (Client)");
            ConnectedPlayersCount = 2;
            StatusMessage = $"Client bereit ({joinCode})";
            OnSessionStateChanged?.Invoke();
            return true;
#endif
        }

        public void Disconnect()
        {
            if (!string.IsNullOrEmpty(_activeGlobalLobbyId))
            {
                string idToDelete = _activeGlobalLobbyId;
                _activeGlobalLobbyId = null;
                _ = DeleteGlobalLobbyAsync(idToDelete);
            }
#if UNITY_RELAY_ENABLED
            if (RelayMatchSync.Instance != null)
                RelayMatchSync.Instance.ResetSessionState();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();
#endif
            Role = NetSessionRole.Offline;
            CurrentJoinCode = "";
            ConnectedPlayersCount = 1;
            SyncedMatchMode = MatchModeType.Royale;
            SyncedIsFfa = false;
            SyncedTdmTeams = 0;
            SyncedIsDomination = false;
            ConnectedClientIds.Clear();
            LobbyMembers.Clear();
            _clientDisplayNames.Clear();
            _clientProfiles.Clear();
            StatusMessage = "Offline (Einzelspieler)";
            OnSessionStateChanged?.Invoke();
        }

        public void ApplyClientLobbyInfo(int playerCount, string[] memberNames = null, TeamMode hostTeamMode = TeamMode.Solo, bool hostIsFfa = false, int hostTdmTeams = 0, bool hostIsDomination = false, MatchModeType? hostMatchMode = null)
        {
            if (Role != NetSessionRole.Client) return;
            ConnectedPlayersCount = Mathf.Max(1, playerCount);
            MatchModeType resolved = hostMatchMode ?? GameManager.DeriveMatchMode(hostIsFfa, hostTdmTeams, hostIsDomination);
            SyncedMatchMode = resolved;
            SyncedIsDomination = resolved == MatchModeType.Domination;
            SyncedTdmTeams = SyncedIsDomination ? 2 : (resolved == MatchModeType.Tdm2 ? 2 : (resolved == MatchModeType.Tdm4 ? 4 : 0));
            SyncedIsFfa = resolved == MatchModeType.FfaEndless || resolved == MatchModeType.Ffa100 || resolved == MatchModeType.Ffa300 || resolved == MatchModeType.GunGame;
            SyncedTeamMode = (SyncedIsFfa || SyncedTdmTeams > 0 || resolved == MatchModeType.EndlessRoyale) ? TeamMode.Solo : hostTeamMode;
            if (memberNames != null && memberNames.Length > 0)
            {
                LobbyMembers.Clear();
                for (int i = 0; i < memberNames.Length; i++)
                    if (!string.IsNullOrEmpty(memberNames[i])) LobbyMembers.Add(memberNames[i]);
            }
            StatusMessage = $"Verbunden mit Host! ({CurrentJoinCode}) • Warte auf Host-Start";
            OnSessionStateChanged?.Invoke();
        }

        public void RegisterClientProfile(ulong clientId, string displayName, int colorIndex, int accessoryIndex, int rankedTier, int killFxIndex = 0, int runTrailIndex = 0, int dashTrailIndex = 0, int tracerIndex = 0)
        {
            if (Role != NetSessionRole.Host) return;
            string clean = string.IsNullOrWhiteSpace(displayName) ? $"Spieler_{clientId}" : displayName.Trim();
            string oldLabel = _clientDisplayNames.TryGetValue(clientId, out string prev) ? prev : $"Spieler_{clientId}";
            _clientDisplayNames[clientId] = clean;
            _clientProfiles[clientId] = new ClientProfile
            {
                displayName = clean,
                colorIndex = Mathf.Clamp(colorIndex, 0, CosmeticShopSystem.Colors.Length - 1),
                accessoryIndex = Mathf.Clamp(accessoryIndex, 0, CosmeticShopSystem.Accessories.Length - 1),
                rankedTier = Mathf.Clamp(rankedTier, -1, 6),
                killFxIndex = Mathf.Clamp(killFxIndex, 0, CosmeticShopSystem.KillFxOptions.Length - 1),
                runTrailIndex = Mathf.Clamp(runTrailIndex, 0, CosmeticShopSystem.RunTrailOptions.Length - 1),
                dashTrailIndex = Mathf.Clamp(dashTrailIndex, 0, CosmeticShopSystem.DashTrailOptions.Length - 1),
                tracerIndex = Mathf.Clamp(tracerIndex, 0, CosmeticShopSystem.TracerOptions.Length - 1)
            };

            int idx = LobbyMembers.IndexOf(oldLabel);
            if (idx >= 0) LobbyMembers[idx] = clean;
            else if (!LobbyMembers.Contains(clean)) LobbyMembers.Add(clean);

#if UNITY_RELAY_ENABLED
            RelayMatchSync.Instance?.BroadcastLobbyInfo(ConnectedPlayersCount);
#endif
            OnSessionStateChanged?.Invoke();
        }

        public void RegisterClientDisplayName(ulong clientId, string displayName)
        {
            RegisterClientProfile(clientId, displayName, 0, 0, -1);
        }

#if UNITY_RELAY_ENABLED
        private NetworkManager _hookedNm;

        private UnityTransport EnsureNetworkTransport()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
            {
                var nmGo = new GameObject("NetworkManager");
                DontDestroyOnLoad(nmGo);
                nm = nmGo.AddComponent<NetworkManager>();
            }
            if (nm.NetworkConfig == null)
                nm.NetworkConfig = new NetworkConfig();

            if (_hookedNm != nm)
            {
                if (_hookedNm != null)
                {
                    _hookedNm.OnClientConnectedCallback -= OnNetClientConnected;
                    _hookedNm.OnClientDisconnectCallback -= OnNetClientDisconnected;
                    _hookedNm.OnTransportFailure -= OnNetTransportFailure;
                }
                _hookedNm = nm;
                nm.OnClientConnectedCallback += OnNetClientConnected;
                nm.OnClientDisconnectCallback += OnNetClientDisconnected;
                nm.OnTransportFailure += OnNetTransportFailure;
            }

            var transport = nm.GetComponent<UnityTransport>();
            if (transport == null)
                transport = nm.gameObject.AddComponent<UnityTransport>();
            nm.NetworkConfig.NetworkTransport = transport;
            return transport;
        }

        private void OnNetClientConnected(ulong clientId)
        {
            Debug.Log($"[RelayDiag] OnNetClientConnected: clientId={clientId}, Role={Role}, IsServer={NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer}");
            if (!ConnectedClientIds.Contains(clientId))
                ConnectedClientIds.Add(clientId);

            if (Role == NetSessionRole.Host)
            {
                ConnectedPlayersCount = Mathf.Max(1, ConnectedClientIds.Count);
                if (clientId != NetworkManager.ServerClientId && !LobbyMembers.Contains($"Spieler_{clientId}"))
                    LobbyMembers.Add($"Spieler_{clientId}");
                StatusMessage = $"Host aktiv • Code: {CurrentJoinCode} ({ConnectedPlayersCount} Spieler)";
                if (RelayMatchSync.Instance != null)
                {
                    RelayMatchSync.Instance.RegisterHandlers();
                    RelayMatchSync.Instance.BroadcastLobbyInfo(ConnectedPlayersCount);
                }
            }
            else if (Role == NetSessionRole.Client)
            {
                ConnectedPlayersCount = Mathf.Max(2, ConnectedPlayersCount);
                StatusMessage = $"Verbunden mit Host! ({CurrentJoinCode}) • Warte auf Host-Start";
                if (RelayMatchSync.Instance != null)
                {
                    RelayMatchSync.Instance.RegisterHandlers();
                    RelayMatchSync.Instance.SendClientHello(
                        GetLocalPreferredPlayerName("Spieler"),
                        CosmeticShopSystem.Data.selectedColorIndex,
                        CosmeticShopSystem.GetSelectedAccessoryIndex(),
                        RankedSystem.Data.selectedCosmeticTier,
                        CosmeticShopSystem.GetSelectedKillFxIndex(),
                        CosmeticShopSystem.GetSelectedRunTrailIndex(),
                        CosmeticShopSystem.GetSelectedDashTrailIndex(),
                        CosmeticShopSystem.GetSelectedTracerIndex());
                }
            }
            OnSessionStateChanged?.Invoke();
        }

        private void OnNetClientDisconnected(ulong clientId)
        {
            Debug.LogWarning($"[RelayDiag] OnNetClientDisconnected: clientId={clientId}, Role={Role}, Reason={NetworkManager.Singleton?.DisconnectReason}");
            ConnectedClientIds.Remove(clientId);
            if (Role == NetSessionRole.Host)
            {
                ConnectedPlayersCount = Mathf.Max(1, ConnectedClientIds.Count);
                string label = _clientDisplayNames.TryGetValue(clientId, out string dn) ? dn : $"Spieler_{clientId}";
                _clientDisplayNames.Remove(clientId);
                _clientProfiles.Remove(clientId);
                LobbyMembers.Remove(label);
                StatusMessage = $"Host aktiv • Code: {CurrentJoinCode} ({ConnectedPlayersCount} Spieler)";
                RelayMatchSync.Instance?.BroadcastLobbyInfo(ConnectedPlayersCount);
                OnSessionStateChanged?.Invoke();
            }
            else if (Role == NetSessionRole.Client)
            {
                string reason = NetworkManager.Singleton?.DisconnectReason;
                if (string.IsNullOrEmpty(reason)) reason = "Host getrennt";
                Disconnect();
                StatusMessage = $"Verbindung getrennt: {reason}";
                OnSessionStateChanged?.Invoke();
                GameManager.Instance?.HandleClientDisconnectedInMatch(reason);
            }
        }

        private void OnNetTransportFailure()
        {
            Debug.LogError("[RelayDiag] OnTransportFailure triggered!");
            StatusMessage = "Transport-Fehler (Relay-Verbindung fehlgeschlagen)";
            OnSessionStateChanged?.Invoke();
        }

        private void EnsureRelaySync()
        {
            if (RelayMatchSync.Instance == null)
            {
                var syncGo = new GameObject("RelayMatchSync");
                syncGo.AddComponent<RelayMatchSync>();
            }
            RelayMatchSync.Instance.RegisterHandlers();
        }
#endif

        // ────────────────────── GLOBAL UGS LOBBY BROWSER ──────────────────────

        private static bool _lobbyTypesResolved;
        private static Type _lobbyServiceType;
        private static Type _createLobbyOptionsType;
        private static Type _updateLobbyOptionsType;
        private static Type _queryLobbiesOptionsType;
        private static Type _dataObjectType;
        private static Type _visibilityOptionsType;

        private static bool EnsureLobbyReflectionTypes()
        {
            if (_lobbyTypesResolved) return _lobbyServiceType != null;
            _lobbyTypesResolved = true;
            try
            {
                _lobbyServiceType = Type.GetType("Unity.Services.Lobbies.LobbyService, Unity.Services.Lobbies");
                if (_lobbyServiceType == null)
                {
                    var asms = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < asms.Length; i++)
                    {
                        var t = asms[i].GetType("Unity.Services.Lobbies.LobbyService", false);
                        if (t != null)
                        {
                            _lobbyServiceType = t;
                            break;
                        }
                    }
                }
                if (_lobbyServiceType == null) return false;
                var asm = _lobbyServiceType.Assembly;
                _createLobbyOptionsType = asm.GetType("Unity.Services.Lobbies.CreateLobbyOptions", false);
                _updateLobbyOptionsType = asm.GetType("Unity.Services.Lobbies.UpdateLobbyOptions", false);
                _queryLobbiesOptionsType = asm.GetType("Unity.Services.Lobbies.QueryLobbiesOptions", false);
                _dataObjectType = asm.GetType("Unity.Services.Lobbies.Models.DataObject", false);
                _visibilityOptionsType = asm.GetType("Unity.Services.Lobbies.Models.DataObject+VisibilityOptions", false);
                return _createLobbyOptionsType != null && _queryLobbiesOptionsType != null && _dataObjectType != null && _visibilityOptionsType != null;
            }
            catch
            {
                _lobbyServiceType = null;
                return false;
            }
        }

        private static object GetLobbyServiceInstance()
        {
            if (!EnsureLobbyReflectionTypes()) return null;
            return _lobbyServiceType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        }

        private static object CreatePublicDataObject(string value)
        {
            if (_dataObjectType == null || _visibilityOptionsType == null) return null;
            object visPublic = Enum.Parse(_visibilityOptionsType, "Public");
            var ctors = _dataObjectType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            for (int i = 0; i < ctors.Length; i++)
            {
                var p = ctors[i].GetParameters();
                if (p.Length == 2 && p[0].ParameterType == _visibilityOptionsType && p[1].ParameterType == typeof(string))
                    return ctors[i].Invoke(new object[] { visPublic, value ?? "" });
            }
            for (int i = 0; i < ctors.Length; i++)
            {
                var p = ctors[i].GetParameters();
                if (p.Length == 3 && p[0].ParameterType == _visibilityOptionsType && p[1].ParameterType == typeof(string) && p[2].ParameterType.IsEnum)
                    return ctors[i].Invoke(new object[] { visPublic, value ?? "", Enum.GetValues(p[2].ParameterType).GetValue(0) });
            }
            return null;
        }

        private static IDictionary BuildLobbyDataDictionary(string hostName, string joinCode, string modeName, int playerCount, bool inMatch)
        {
            var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), _dataObjectType);
            var dict = (IDictionary)Activator.CreateInstance(dictType);
            dict["JoinCode"] = CreatePublicDataObject(joinCode ?? "");
            dict["HostName"] = CreatePublicDataObject(hostName ?? "Host");
            dict["ModeName"] = CreatePublicDataObject(modeName ?? "Solo");
            dict["Players"] = CreatePublicDataObject(Mathf.Max(1, playerCount).ToString());
            dict["MatchState"] = CreatePublicDataObject(inMatch ? "INGAME" : "LOBBY");
            return dict;
        }

        private static async Task<object> AwaitGenericTask(Task task)
        {
            if (task == null) return null;
            await task;
            return task.GetType().GetProperty("Result", BindingFlags.Public | BindingFlags.Instance)?.GetValue(task);
        }

        private async Task CreateGlobalLobbyAsync(string hostName)
        {
#if UNITY_RELAY_ENABLED
            try
            {
                object svc = GetLobbyServiceInstance();
                if (svc == null || string.IsNullOrEmpty(CurrentJoinCode)) return;

                string cleanHost = string.IsNullOrWhiteSpace(hostName) ? GetLocalPreferredPlayerName("Host") : hostName.Trim();
                if (cleanHost.Length > 24) cleanHost = cleanHost.Substring(0, 24);
                string lobbyTitle = $"{cleanHost} ({_hostedModeName})";

                object opts = Activator.CreateInstance(_createLobbyOptionsType);
                _createLobbyOptionsType.GetProperty("IsPrivate")?.SetValue(opts, false);
                bool inMatch = GameManager.Instance != null && GameManager.Instance.State != GameState.Lobby;
                var data = BuildLobbyDataDictionary(cleanHost, CurrentJoinCode, _hostedModeName, ConnectedPlayersCount, inMatch);
                _createLobbyOptionsType.GetProperty("Data")?.SetValue(opts, data);

                var m = _lobbyServiceType.GetMethod("CreateLobbyAsync", new[] { typeof(string), typeof(int), _createLobbyOptionsType });
                if (m == null) return;
                object taskObj = m.Invoke(svc, new object[] { lobbyTitle, 8, opts });
                object lobby = await AwaitGenericTask(taskObj as Task);
                if (lobby != null)
                {
                    _activeGlobalLobbyId = lobby.GetType().GetProperty("Id")?.GetValue(lobby) as string;
                    _nextGlobalHeartbeatTime = Time.unscaledTime + 15f;
                    _lastGlobalLockedState = inMatch;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GlobalLobby] Create skipped: {e.Message}");
            }
#else
            await Task.CompletedTask;
#endif
        }

        private async Task SendGlobalHeartbeatAsync()
        {
#if UNITY_RELAY_ENABLED
            if (string.IsNullOrEmpty(_activeGlobalLobbyId)) return;
            try
            {
                object svc = GetLobbyServiceInstance();
                if (svc == null) return;
                var m = _lobbyServiceType.GetMethod("SendHeartbeatPingAsync", new[] { typeof(string) });
                if (m?.Invoke(svc, new object[] { _activeGlobalLobbyId }) is Task t)
                    await t;
            }
            catch { }
#else
            await Task.CompletedTask;
#endif
        }

        private async Task UpdateGlobalLobbyMetadataAsync()
        {
#if UNITY_RELAY_ENABLED
            if (string.IsNullOrEmpty(_activeGlobalLobbyId) || Role != NetSessionRole.Host) return;
            try
            {
                object svc = GetLobbyServiceInstance();
                if (svc == null || _updateLobbyOptionsType == null) return;
                string hostName = LobbyMembers.Count > 0 ? LobbyMembers[0].Replace(" (Host / Leader)", "") : GetLocalPreferredPlayerName("Host");
                bool inMatch = GameManager.Instance != null && GameManager.Instance.State != GameState.Lobby;
                object opts = Activator.CreateInstance(_updateLobbyOptionsType);
                _updateLobbyOptionsType.GetProperty("IsLocked")?.SetValue(opts, inMatch);
                _updateLobbyOptionsType.GetProperty("Data")?.SetValue(opts, BuildLobbyDataDictionary(hostName, CurrentJoinCode, _hostedModeName, ConnectedPlayersCount, inMatch));
                var m = _lobbyServiceType.GetMethod("UpdateLobbyAsync", new[] { typeof(string), _updateLobbyOptionsType });
                if (m?.Invoke(svc, new object[] { _activeGlobalLobbyId, opts }) is Task t)
                    await t;
            }
            catch { }
#else
            await Task.CompletedTask;
#endif
        }

        private static async Task DeleteGlobalLobbyAsync(string lobbyId)
        {
            if (string.IsNullOrEmpty(lobbyId)) return;
#if UNITY_RELAY_ENABLED
            try
            {
                object svc = GetLobbyServiceInstance();
                if (svc == null) return;
                var m = _lobbyServiceType.GetMethod("DeleteLobbyAsync", new[] { typeof(string) });
                if (m?.Invoke(svc, new object[] { lobbyId }) is Task t)
                    await t;
            }
            catch { }
#else
            await Task.CompletedTask;
#endif
        }

        public async Task RefreshGlobalLobbiesAsync()
        {
            if (IsGlobalBrowserBusy) return;
            IsGlobalBrowserBusy = true;
#if !UNITY_RELAY_ENABLED
            GlobalBrowserStatus = "Nur LAN-Suche aktiv (Relay/Lobby-Paket noch nicht installiert).";
            OnSessionStateChanged?.Invoke();
            await Task.Yield();
            IsGlobalBrowserBusy = false;
            return;
#else
            GlobalBrowserStatus = "Suche globale Relay-Lobbys...";
            OnSessionStateChanged?.Invoke();
            try
            {
                object svc = GetLobbyServiceInstance();
                if (svc == null)
                {
                    GlobalBrowserStatus = "Globale Lobbys: Bitte 'Simple Royale -> Multiplayer -> Install Unity Relay & Netcode' ausführen.";
                    return;
                }

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                object qOpts = Activator.CreateInstance(_queryLobbiesOptionsType);
                _queryLobbiesOptionsType.GetProperty("Count")?.SetValue(qOpts, 25);
                var m = _lobbyServiceType.GetMethod("QueryLobbiesAsync", new[] { _queryLobbiesOptionsType });
                if (m == null)
                {
                    GlobalBrowserStatus = "Lobby-Abfrage nicht verfügbar.";
                    return;
                }

                object resp = await AwaitGenericTask(m.Invoke(svc, new object[] { qOpts }) as Task);
                for (int i = DiscoveredLobbies.Count - 1; i >= 0; i--)
                {
                    if (DiscoveredLobbies[i].isGlobal)
                        DiscoveredLobbies.RemoveAt(i);
                }

                int added = 0;
                if (resp != null)
                {
                    var results = resp.GetType().GetProperty("Results")?.GetValue(resp) as IEnumerable;
                    if (results != null)
                    {
                        foreach (object lobby in results)
                        {
                            if (lobby == null) continue;
                            Type lt = lobby.GetType();
                            bool isLocked = (lt.GetProperty("IsLocked")?.GetValue(lobby) as bool?) == true;
                            if (isLocked) continue;

                            var dataDict = lt.GetProperty("Data")?.GetValue(lobby) as IDictionary;
                            string joinCode = ReadLobbyDataValue(dataDict, "JoinCode");
                            if (string.IsNullOrEmpty(joinCode) || joinCode == CurrentJoinCode) continue;

                            string matchState = ReadLobbyDataValue(dataDict, "MatchState");
                            if (matchState == "INGAME") continue;

                            string hostName = ReadLobbyDataValue(dataDict, "HostName");
                            if (string.IsNullOrEmpty(hostName))
                                hostName = lt.GetProperty("Name")?.GetValue(lobby) as string ?? "Host";

                            string modeName = ReadLobbyDataValue(dataDict, "ModeName");
                            if (string.IsNullOrEmpty(modeName)) modeName = "Royale";

                            int pCount = 1;
                            if (int.TryParse(ReadLobbyDataValue(dataDict, "Players"), out int parsedCnt))
                                pCount = parsedCnt;
                            else if (lt.GetProperty("Players")?.GetValue(lobby) is ICollection pCol)
                                pCount = Mathf.Max(1, pCol.Count);

                            string lobbyId = lt.GetProperty("Id")?.GetValue(lobby) as string;
                            // Deduplicate against same join code from LAN
                            int lanIdx = DiscoveredLobbies.FindIndex(l => l.joinCode == joinCode);
                            var entry = new DiscoveredLobby
                            {
                                hostName = hostName,
                                joinCode = joinCode,
                                modeName = modeName,
                                playerCount = pCount,
                                lastSeenTime = Time.unscaledTime,
                                isGlobal = true,
                                lobbyId = lobbyId
                            };
                            if (lanIdx >= 0) DiscoveredLobbies[lanIdx] = entry;
                            else DiscoveredLobbies.Add(entry);
                            added++;
                        }
                    }
                }
                GlobalBrowserStatus = added > 0
                    ? $"Global: {added} aktive Lobby(s) gefunden"
                    : "Keine öffentlichen globalen Lobbys gefunden (LAN-Suche läuft parallel).";
            }
            catch (Exception e)
            {
                GlobalBrowserStatus = $"Globale Suche fehlgeschlagen: {e.Message}";
            }
            finally
            {
                IsGlobalBrowserBusy = false;
                OnSessionStateChanged?.Invoke();
            }
#endif
        }

        private static string ReadLobbyDataValue(IDictionary dict, string key)
        {
            if (dict == null || !dict.Contains(key)) return null;
            object dataObj = dict[key];
            if (dataObj == null) return null;
            return dataObj.GetType().GetProperty("Value")?.GetValue(dataObj) as string;
        }

        private static string GenerateLocalCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            char[] code = new char[6];
            for (int i = 0; i < 6; i++)
                code[i] = chars[UnityEngine.Random.Range(0, chars.Length)];
            return new string(code);
        }
    }
}
