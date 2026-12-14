using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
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
        public bool HostedIsFfa { get; private set; }
        public bool SyncedIsFfa { get; private set; }
        public int HostedTdmTeams { get; private set; }
        public int SyncedTdmTeams { get; private set; }
        public bool HostedIsDomination { get; private set; }
        public bool SyncedIsDomination { get; private set; }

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

        public void SetHostedMode(TeamMode mode, bool isFfa, int tdmTeams = 0, bool isDomination = false)
        {
            HostedIsDomination = isDomination;
            HostedTdmTeams = isDomination ? 2 : ((tdmTeams == 2 || tdmTeams == 4) ? tdmTeams : 0);
            HostedIsFfa = !isDomination && HostedTdmTeams == 0 && isFfa;
            HostedTeamMode = (HostedIsFfa || HostedTdmTeams > 0) ? TeamMode.Solo : mode;
            _hostedModeName = HostedIsDomination
                ? "Zonenkontrolle (A/B/C)"
                : (HostedTdmTeams > 0
                    ? $"TDM ({HostedTdmTeams} Teams)"
                    : (HostedIsFfa ? "FFA Endlos" : mode.ToString()));
#if UNITY_RELAY_ENABLED
            if (Role == NetSessionRole.Host)
                RelayMatchSync.Instance?.BroadcastLobbyInfo(ConnectedPlayersCount);
#endif
        }

        public void SetHostedTeamMode(TeamMode mode)
        {
            SetHostedMode(mode, HostedIsFfa, HostedTdmTeams, HostedIsDomination);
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
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            StopLanDiscovery();
        }

        private void Update()
        {
            // Host broadcasts active Relay lobby over LAN for the Lobby Browser
            if (Role == NetSessionRole.Host && !string.IsNullOrEmpty(CurrentJoinCode) &&
                GameManager.Instance != null && GameManager.Instance.State == GameState.Lobby)
            {
                if (Time.unscaledTime >= _nextBroadcastTime)
                {
                    _nextBroadcastTime = Time.unscaledTime + 1.5f;
                    BroadcastLanBeacon();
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
                            lastSeenTime = Time.unscaledTime
                        };

                        int existing = DiscoveredLobbies.FindIndex(l => l.joinCode == jCode);
                        if (existing >= 0) DiscoveredLobbies[existing] = entry;
                        else DiscoveredLobbies.Add(entry);
                        changed = true;
                    }

                    for (int i = DiscoveredLobbies.Count - 1; i >= 0; i--)
                    {
                        if (Time.unscaledTime - DiscoveredLobbies[i].lastSeenTime > 5f)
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

        public async Task<bool> StartHostRelayAsync(string hostName, TeamMode mode, bool isFfa = false, int tdmTeams = 0, bool isDomination = false)
        {
            HostedIsDomination = isDomination;
            HostedTdmTeams = isDomination ? 2 : ((tdmTeams == 2 || tdmTeams == 4) ? tdmTeams : 0);
            HostedIsFfa = !isDomination && HostedTdmTeams == 0 && isFfa;
            HostedTeamMode = (HostedIsFfa || HostedTdmTeams > 0) ? TeamMode.Solo : mode;
            _hostedModeName = HostedIsDomination
                ? "Zonenkontrolle (A/B/C)"
                : (HostedTdmTeams > 0
                    ? $"TDM ({HostedTdmTeams} Teams)"
                    : (HostedIsFfa ? "FFA Endlos" : mode.ToString()));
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
                StatusMessage = $"Host aktiv (Relay) • Join-Code: {CurrentJoinCode}";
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
            StatusMessage = $"Host-Lobby bereit (Code: {CurrentJoinCode}) — für Online-Relay Setup im Menü ausführen";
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
            StatusMessage = $"Client-Slot ({joinCode}) bereit — für Online-Relay Setup im Menü ausführen";
            OnSessionStateChanged?.Invoke();
            return true;
#endif
        }

        public void Disconnect()
        {
#if UNITY_RELAY_ENABLED
            if (RelayMatchSync.Instance != null)
                RelayMatchSync.Instance.ResetSessionState();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();
#endif
            Role = NetSessionRole.Offline;
            CurrentJoinCode = "";
            ConnectedPlayersCount = 1;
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

        public void ApplyClientLobbyInfo(int playerCount, string[] memberNames = null, TeamMode hostTeamMode = TeamMode.Solo, bool hostIsFfa = false, int hostTdmTeams = 0, bool hostIsDomination = false)
        {
            if (Role != NetSessionRole.Client) return;
            ConnectedPlayersCount = Mathf.Max(1, playerCount);
            SyncedIsDomination = hostIsDomination;
            SyncedTdmTeams = hostIsDomination ? 2 : ((hostTdmTeams == 2 || hostTdmTeams == 4) ? hostTdmTeams : 0);
            SyncedIsFfa = !hostIsDomination && SyncedTdmTeams == 0 && hostIsFfa;
            SyncedTeamMode = (SyncedIsFfa || SyncedTdmTeams > 0) ? TeamMode.Solo : hostTeamMode;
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
