using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Networking;

namespace CircleRoyale.EditorTools
{
    /// <summary>
    /// Unity Editor tools for installing &amp; configuring:
    /// 1) Tebex Unity SDK (direct GitHub ZIP install into Assets/Tebex — no UPM package.json required) &amp; Headless API
    /// 2) Unity IAP 5.6.2 (Android / iOS / App Stores)
    /// </summary>
    [InitializeOnLoad]
    public static class SimpleRoyaleIapSetup
    {
        private static readonly string[] TebexZipUrls =
        {
            "https://github.com/tebexio/Tebex-Unity/archive/refs/heads/main.zip",
            "https://github.com/tebexio/Tebex-Unity/archive/refs/heads/master.zip"
        };

        public const string IapPackage = "com.unity.purchasing@5.6.2";
        public const string Iap5DefineSymbol = "UNITY_IAP_5_ENABLED";

        private static UnityWebRequest _tebexDownloadReq;
        private static UnityWebRequestAsyncOperation _tebexDownloadOp;
        private static int _tebexUrlIndex;
        private static string _tebexInstallLog = "";

        private static AddRequest _iapRequest;

        public static bool IsTebexInstalling => _tebexDownloadOp != null && !_tebexDownloadOp.isDone;
        public static float TebexInstallProgress => _tebexDownloadOp != null ? Mathf.Clamp01(_tebexDownloadOp.progress) : 0f;
        public static string LastTebexInstallLog => _tebexInstallLog;
        public static bool IsIapInstalling => _iapRequest != null && !_iapRequest.IsCompleted;

        static SimpleRoyaleIapSetup()
        {
            EditorApplication.delayCall += SyncIap5DefineSymbol;
        }

        [MenuItem("Simple Royale/Shop/Tebex Setup & Installation")]
        public static void OpenTebexSetupWindow()
        {
            TebexSetupWindow.ShowWindow();
        }

        [MenuItem("Simple Royale/Shop/Tebex SDK installieren")]
        public static void InstallTebexSdk()
        {
            if (IsTebexInstalling)
            {
                Debug.Log("Tebex Unity SDK Download läuft bereits...");
                return;
            }

            _tebexUrlIndex = 0;
            StartTebexZipDownload();
        }

        [MenuItem("Simple Royale/Shop/Unity IAP 5.6 installieren (Mobile)")]
        public static void InstallUnityIap()
        {
            if (IsIapInstalling)
            {
                Debug.Log("Unity IAP 5.6 Installation läuft bereits...");
                return;
            }

            Debug.Log($"Installiere {IapPackage}...");
            _iapRequest = Client.Add(IapPackage);
            EditorApplication.update += OnIapProgress;
        }

        public static bool HasDefineSymbol(string symbol)
        {
            var target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            string existing = PlayerSettings.GetScriptingDefineSymbols(target);
            if (string.IsNullOrEmpty(existing)) return false;
            var parts = existing.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Trim() == symbol) return true;
            }
            return false;
        }

        public static bool IsTebexSdkInstalled()
        {
            string tebexDir = Path.Combine(Application.dataPath, "Tebex");
            if (Directory.Exists(tebexDir) && Directory.GetFiles(tebexDir, "*.cs", SearchOption.AllDirectories).Length > 0)
                return true;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                string name = assemblies[i].GetName().Name ?? "";
                if (name.IndexOf("Tebex", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        public static bool IsUnityIap5Present()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (assemblies[i].GetType("UnityEngine.Purchasing.StoreController", false) != null)
                    return true;
            }
            return false;
        }

        private static void SyncIap5DefineSymbol()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            bool hasIap5 = IsUnityIap5Present();
            bool hasDefine = HasDefineSymbol(Iap5DefineSymbol);
            if (hasIap5 && !hasDefine)
                EnableDefineSymbol(Iap5DefineSymbol);
            else if (!hasIap5 && hasDefine)
                DisableDefineSymbol(Iap5DefineSymbol);
        }

        private static void StartTebexZipDownload()
        {
            CleanupTebexRequest();
            string url = TebexZipUrls[_tebexUrlIndex];
            _tebexInstallLog = $"Lade Tebex Unity SDK herunter ({url})...";
            Debug.Log($"Simple Royale: {_tebexInstallLog}");

            _tebexDownloadReq = UnityWebRequest.Get(url);
            _tebexDownloadReq.timeout = 45;
            _tebexDownloadOp = _tebexDownloadReq.SendWebRequest();
            EditorApplication.update += OnTebexDownloadProgress;
        }

        private static void OnTebexDownloadProgress()
        {
            if (_tebexDownloadOp == null)
            {
                EditorApplication.update -= OnTebexDownloadProgress;
                return;
            }

            if (!_tebexDownloadOp.isDone) return;

            EditorApplication.update -= OnTebexDownloadProgress;

            bool ok = _tebexDownloadReq != null && _tebexDownloadReq.result == UnityWebRequest.Result.Success;
            if (!ok)
            {
                string err = _tebexDownloadReq != null ? _tebexDownloadReq.error : "Unbekannter Fehler";
                CleanupTebexRequest();

                if (_tebexUrlIndex + 1 < TebexZipUrls.Length)
                {
                    _tebexUrlIndex++;
                    StartTebexZipDownload();
                    return;
                }

                _tebexInstallLog = $"Tebex Download fehlgeschlagen: {err}";
                Debug.LogError($"Simple Royale: {_tebexInstallLog}");
                return;
            }

            byte[] zipBytes = _tebexDownloadReq.downloadHandler != null ? _tebexDownloadReq.downloadHandler.data : null;
            CleanupTebexRequest();

            if (zipBytes == null || zipBytes.Length < 100)
            {
                _tebexInstallLog = "Tebex Archiv war leer oder ungültig.";
                Debug.LogError($"Simple Royale: {_tebexInstallLog}");
                return;
            }

            try
            {
                int extractedCount = ExtractTebexSdkFromZip(zipBytes);
                if (extractedCount <= 0)
                {
                    _tebexInstallLog = "Keine Tebex-SDK-Dateien im GitHub-Archiv gefunden.";
                    Debug.LogError($"Simple Royale: {_tebexInstallLog}");
                    return;
                }

                EnableDefineSymbol("TEBEX_SDK_ENABLED");
                AssetDatabase.Refresh();
                _tebexInstallLog = $"Tebex Unity SDK erfolgreich installiert ({extractedCount} Dateien in Assets/Tebex)!";
                Debug.Log($"Simple Royale: {_tebexInstallLog}");
            }
            catch (Exception ex)
            {
                _tebexInstallLog = $"Entpacken fehlgeschlagen: {ex.Message}";
                Debug.LogError($"Simple Royale Tebex Setup Fehler: {ex}");
            }
        }

        private static int ExtractTebexSdkFromZip(byte[] zipBytes)
        {
            string destRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "Tebex"));
            string destRootWithSep = destRoot.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? destRoot
                : destRoot + Path.DirectorySeparatorChar;

            using (var ms = new MemoryStream(zipBytes))
            using (var archive = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                // Detect SDK folder prefix inside the GitHub archive (e.g. "Tebex-Unity-main/Assets/Tebex/")
                string sdkPrefix = null;
                foreach (var entry in archive.Entries)
                {
                    string norm = entry.FullName.Replace('\\', '/');
                    int idx = norm.IndexOf("/Assets/Tebex/", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        sdkPrefix = norm.Substring(0, idx + "/Assets/Tebex/".Length);
                        break;
                    }
                }

                if (sdkPrefix == null)
                {
                    // Fallback: check for "<repo>/Tebex/" or "<repo>/Assets/"
                    foreach (var entry in archive.Entries)
                    {
                        string norm = entry.FullName.Replace('\\', '/');
                        int idx = norm.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase);
                        if (idx >= 0)
                        {
                            sdkPrefix = norm.Substring(0, idx + "/Assets/".Length);
                            break;
                        }
                    }
                }

                if (sdkPrefix == null)
                {
                    // Last fallback: strip only the top-level GitHub archive folder
                    foreach (var entry in archive.Entries)
                    {
                        string norm = entry.FullName.Replace('\\', '/');
                        int slash = norm.IndexOf('/');
                        if (slash > 0)
                        {
                            sdkPrefix = norm.Substring(0, slash + 1);
                            break;
                        }
                    }
                }

                if (string.IsNullOrEmpty(sdkPrefix)) return 0;

                if (!Directory.Exists(destRoot))
                    Directory.CreateDirectory(destRoot);

                int count = 0;
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue; // Directory entry

                    string norm = entry.FullName.Replace('\\', '/');
                    if (!norm.StartsWith(sdkPrefix, StringComparison.OrdinalIgnoreCase)) continue;

                    string relPath = norm.Substring(sdkPrefix.Length);
                    if (string.IsNullOrEmpty(relPath)) continue;

                    // Skip Veilborn demo game & editor sample scenes so the main game stays clean
                    if (relPath.StartsWith("Veilborn/", StringComparison.OrdinalIgnoreCase) ||
                        relPath.Equals("Veilborn.meta", StringComparison.OrdinalIgnoreCase) ||
                        relPath.StartsWith("Samples/", StringComparison.OrdinalIgnoreCase) ||
                        relPath.StartsWith("Demo/", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // Skip non-Unity repository root dotfiles/docs if falling back to root
                    if (relPath.StartsWith(".", StringComparison.Ordinal)) continue;

                    string targetPath = Path.GetFullPath(Path.Combine(destRoot, relPath));
                    // Zip-Slip path traversal guard
                    if (!targetPath.StartsWith(destRootWithSep, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string parentDir = Path.GetDirectoryName(targetPath);
                    if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                        Directory.CreateDirectory(parentDir);

                    using (var inStream = entry.Open())
                    using (var outStream = File.Create(targetPath))
                    {
                        inStream.CopyTo(outStream);
                    }
                    count++;
                }

                return count;
            }
        }

        private static void CleanupTebexRequest()
        {
            if (_tebexDownloadReq != null)
            {
                _tebexDownloadReq.Dispose();
                _tebexDownloadReq = null;
            }
            _tebexDownloadOp = null;
        }

        private static void OnIapProgress()
        {
            if (_iapRequest == null || !_iapRequest.IsCompleted) return;
            EditorApplication.update -= OnIapProgress;

            if (_iapRequest.Status == StatusCode.Success)
            {
                EnableDefineSymbol(Iap5DefineSymbol);
                Debug.Log("Simple Royale: Unity IAP 5.6.2 installiert & UNITY_IAP_5_ENABLED gesetzt!");
            }
            else
            {
                Debug.LogError($"Simple Royale Unity IAP Setup failed: {_iapRequest.Error?.message}");
            }
        }

        private static void EnableDefineSymbol(string symbol)
        {
            var target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            string existing = PlayerSettings.GetScriptingDefineSymbols(target);
            if (!HasDefineSymbol(symbol))
            {
                string updated = string.IsNullOrEmpty(existing) ? symbol : $"{existing};{symbol}";
                PlayerSettings.SetScriptingDefineSymbols(target, updated);
            }
        }

        private static void DisableDefineSymbol(string symbol)
        {
            var target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            string existing = PlayerSettings.GetScriptingDefineSymbols(target);
            if (string.IsNullOrEmpty(existing)) return;
            var parts = existing.Split(';');
            var kept = new List<string>(parts.Length);
            bool changed = false;
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (string.IsNullOrEmpty(p)) continue;
                if (p == symbol) { changed = true; continue; }
                kept.Add(p);
            }
            if (changed)
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", kept));
        }
    }

    public class TebexSetupWindow : EditorWindow
    {
        private CoinStoreTebexConfig _cfg;
        private Vector2 _scroll;
        private string _statusNotice = "";

        private static string ConfigFilePath =>
            Path.Combine(Application.dataPath, "Resources", "coin_store_config.json");

        public static void ShowWindow()
        {
            var wnd = GetWindow<TebexSetupWindow>("Tebex & Shop Setup");
            wnd.minSize = new Vector2(560f, 600f);
            wnd.LoadConfig();
            wnd.Show();
        }

        private void OnEnable()
        {
            LoadConfig();
        }

        private void OnInspectorUpdate()
        {
            if (SimpleRoyaleIapSetup.IsTebexInstalling || SimpleRoyaleIapSetup.IsIapInstalling)
                Repaint();
        }

        private void LoadConfig()
        {
            _cfg = null;
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    string json = File.ReadAllText(ConfigFilePath);
                    _cfg = JsonUtility.FromJson<CoinStoreTebexConfig>(json);
                }
            }
            catch
            {
                _cfg = null;
            }
            if (_cfg == null)
                _cfg = new CoinStoreTebexConfig();
            _cfg.Normalize(CoinStoreIAPManager.Packs.Length);
        }

        private void SaveConfig()
        {
            _cfg.Normalize(CoinStoreIAPManager.Packs.Length);
            string dir = Path.GetDirectoryName(ConfigFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(ConfigFilePath, JsonUtility.ToJson(_cfg, true));
            AssetDatabase.Refresh();

            if (Application.isPlaying && CoinStoreIAPManager.Instance != null)
            {
                CoinStoreIAPManager.Instance.ReloadConfig();
                CoinStoreIAPManager.Instance.InitializeStore();
            }
            _statusNotice = $"Gespeichert in Assets/Resources/coin_store_config.json ({DateTime.Now:HH:mm:ss})";
        }

        private void OnGUI()
        {
            if (_cfg == null) LoadConfig();
            _cfg.Normalize(CoinStoreIAPManager.Packs.Length);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Circle Royale — Tebex Checkout & SDK Setup", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "• Desktop (Windows / macOS / Linux / itch.io): Nutzt die Tebex Headless API + optional In-Game QR-Code Overlay (via Tebex SDK).\n" +
                "• Browser (WebGL): Öffnet Tebex.js direkt als In-Game Checkout Popup ohne die Seite zu verlassen.\n" +
                "• Mobile (Android / iOS): Nutzt Unity IAP 5.6.2 (Google Play / Apple App Store).",
                MessageType.Info);

            // One-Click SDK Installation Section
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("1. Pakete installieren", EditorStyles.boldLabel);

            bool tebexInstalled = SimpleRoyaleIapSetup.IsTebexSdkInstalled();
            string tebexStatus = SimpleRoyaleIapSetup.IsTebexInstalling
                ? $"Lade Tebex Unity SDK herunter... ({Mathf.RoundToInt(SimpleRoyaleIapSetup.TebexInstallProgress * 100f)}%)"
                : (tebexInstalled
                    ? "Tebex Unity SDK: Installiert in Assets/Tebex (In-Game QR-Support bereit)"
                    : "Tebex Unity SDK: Noch nicht installiert (optional für In-Game QR-Checkout; Web-Checkout läuft auch ohne)");
            EditorGUILayout.LabelField(tebexStatus, EditorStyles.miniLabel);

            EditorGUI.BeginDisabledGroup(SimpleRoyaleIapSetup.IsTebexInstalling);
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.32f, 0.85f, 0.56f);
            string installLabel = tebexInstalled ? "Tebex Unity SDK aktualisieren / neu installieren" : "Tebex Unity SDK installieren (Assets/Tebex)";
            if (GUILayout.Button(installLabel, GUILayout.Height(36)))
            {
                SimpleRoyaleIapSetup.InstallTebexSdk();
                _statusNotice = "Lade Tebex Unity SDK direkt von GitHub nach Assets/Tebex...";
            }
            GUI.backgroundColor = prevBg;
            EditorGUI.EndDisabledGroup();

            if (!string.IsNullOrEmpty(SimpleRoyaleIapSetup.LastTebexInstallLog))
                EditorGUILayout.HelpBox(SimpleRoyaleIapSetup.LastTebexInstallLog, MessageType.None);

            EditorGUILayout.Space(2);
            bool iap5Present = SimpleRoyaleIapSetup.IsUnityIap5Present();
            EditorGUILayout.LabelField(
                iap5Present ? "Unity IAP 5.6+: Installiert & aktiv (Mobile)" : "Unity IAP 5.6+: Noch nicht aktiv (optional, nur für Android/iOS)",
                EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Tebex GitHub / Docs öffnen", GUILayout.Height(26)))
                Application.OpenURL("https://github.com/tebexio/Tebex-Unity");

            EditorGUI.BeginDisabledGroup(SimpleRoyaleIapSetup.IsIapInstalling);
            if (GUILayout.Button("Unity IAP 5.6.2 installieren (Mobile)", GUILayout.Height(26)))
            {
                SimpleRoyaleIapSetup.InstallUnityIap();
                _statusNotice = "Unity IAP 5.6.2 Installation gestartet (siehe Console)...";
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            // Tebex Store Configuration
            EditorGUILayout.Space(8);
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("2. Tebex Store Zugangsdaten (Headless API)", EditorStyles.boldLabel);

            _cfg.tebexPublicToken = EditorGUILayout.TextField(
                new GUIContent("Tebex Public Token", "Zu finden im Tebex Creator Dashboard unter Integrations / API Keys (Public Token)"),
                _cfg.tebexPublicToken);
            _cfg.tebexStoreUrl = EditorGUILayout.TextField(
                new GUIContent("Tebex Webstore URL (Fallback)", "z. B. https://simpleroyale.tebex.io"),
                _cfg.tebexStoreUrl);
            _cfg.tebexCompleteUrl = EditorGUILayout.TextField(
                new GUIContent("Complete Redirect URL (Optional)", "Optionale HTTPS-Zielseite nach erfolgreichem Browser-Checkout"),
                _cfg.tebexCompleteUrl);
            _cfg.tebexCancelUrl = EditorGUILayout.TextField(
                new GUIContent("Cancel Redirect URL (Optional)", "Optionale HTTPS-Zielseite bei Abbruch"),
                _cfg.tebexCancelUrl);
            _cfg.useNativeStoreOnDesktop = EditorGUILayout.ToggleLeft(
                "Unity IAP auf Desktop erzwingen (nur für Mac App Store / Windows MS Store aktivieren!)",
                _cfg.useNativeStoreOnDesktop);
            EditorGUILayout.EndVertical();

            // Tebex Package IDs
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("3. Tebex Package-IDs pro Coin-Paket", EditorStyles.boldLabel);

            var packs = CoinStoreIAPManager.Packs;
            for (int i = 0; i < packs.Length; i++)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField($"{packs[i].coins:N0} Coins  ({packs[i].titleDe} / {packs[i].fallbackPriceEur})", EditorStyles.boldLabel);
                _cfg.tebexPackageIds[i] = EditorGUILayout.TextField("Tebex Package ID", _cfg.tebexPackageIds[i]);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(8);
            if (!string.IsNullOrEmpty(_statusNotice))
                EditorGUILayout.HelpBox(_statusNotice, MessageType.None);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Konfiguration speichern", GUILayout.Height(34)))
                SaveConfig();
            if (GUILayout.Button("Neu laden", GUILayout.Height(34), GUILayout.Width(120)))
                LoadConfig();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
        }
    }
}
