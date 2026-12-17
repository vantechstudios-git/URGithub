using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace CircleRoyale.EditorTools
{
    /// <summary>
    /// Unity Editor tools for installing &amp; configuring:
    /// 1) Tebex Unity SDK &amp; Headless API (Desktop Windows/macOS/Linux &amp; Browser WebGL)
    /// 2) Unity IAP 5.6.2 (Android / iOS / App Stores)
    /// </summary>
    public static class SimpleRoyaleIapSetup
    {
        public const string TebexPackageGitUrl = "https://github.com/tebexio/Tebex-Unity.git";
        public const string IapPackage = "com.unity.purchasing@5.6.2";

        private static AddRequest _tebexRequest;
        private static AddRequest _iapRequest;

        public static bool IsTebexInstalling => _tebexRequest != null && !_tebexRequest.IsCompleted;
        public static bool IsIapInstalling => _iapRequest != null && !_iapRequest.IsCompleted;

        [MenuItem("Simple Royale/Shop/Tebex Setup & Installation")]
        public static void OpenTebexSetupWindow()
        {
            TebexSetupWindow.ShowWindow();
        }

        [MenuItem("Simple Royale/Shop/Tebex SDK installieren (UPM)")]
        public static void InstallTebexSdk()
        {
            if (IsTebexInstalling)
            {
                Debug.Log("Tebex Unity SDK Installation läuft bereits...");
                return;
            }

            Debug.Log($"Installiere Tebex Unity SDK via UPM ({TebexPackageGitUrl})...");
            _tebexRequest = Client.Add(TebexPackageGitUrl);
            EditorApplication.update += OnTebexProgress;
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

        public static bool IsTebexAssemblyPresent()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                string name = assemblies[i].GetName().Name ?? "";
                if (name.IndexOf("Tebex", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static void OnTebexProgress()
        {
            if (_tebexRequest == null || !_tebexRequest.IsCompleted) return;
            EditorApplication.update -= OnTebexProgress;

            if (_tebexRequest.Status == StatusCode.Success)
            {
                EnableDefineSymbol("TEBEX_SDK_ENABLED");
                Debug.Log("Simple Royale: Tebex Unity SDK erfolgreich installiert & TEBEX_SDK_ENABLED gesetzt!");
            }
            else
            {
                Debug.LogError($"Simple Royale Tebex Installation fehlgeschlagen: {_tebexRequest.Error?.message}\nTipp: Prüfe ob Git auf deinem PC installiert ist (UPM benötigt Git für GitHub-URLs).");
            }
        }

        private static void OnIapProgress()
        {
            if (_iapRequest == null || !_iapRequest.IsCompleted) return;
            EditorApplication.update -= OnIapProgress;

            if (_iapRequest.Status == StatusCode.Success)
            {
                EnableDefineSymbol("UNITY_IAP_ENABLED");
                Debug.Log("Simple Royale: Unity IAP 5.6.2 installiert & UNITY_IAP_ENABLED gesetzt!");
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
            wnd.minSize = new Vector2(560f, 580f);
            wnd.LoadConfig();
            wnd.Show();
        }

        private void OnEnable()
        {
            LoadConfig();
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
                "• Desktop (Windows / macOS / Linux / itch.io): Nutzt Tebex Headless API + optional QR-Code Overlay (über Tebex Unity SDK).\n" +
                "• Browser (WebGL): Öffnet Tebex.js direkt als In-Game Checkout Popup ohne die Seite zu verlassen.\n" +
                "• Mobile (Android / iOS): Nutzt weiterhin Unity IAP 5.6.2 (Google Play / Apple App Store).",
                MessageType.Info);

            // One-Click SDK Installation Section
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("1. Pakete installieren", EditorStyles.boldLabel);

            bool tebexInstalled = SimpleRoyaleIapSetup.IsTebexAssemblyPresent() || SimpleRoyaleIapSetup.HasDefineSymbol("TEBEX_SDK_ENABLED");
            string tebexStatus = SimpleRoyaleIapSetup.IsTebexInstalling
                ? "Tebex Unity SDK wird installiert..."
                : (tebexInstalled ? "Tebex Unity SDK: Installiert / Aktiv (QR-Support bereit)" : "Tebex Unity SDK: Noch nicht installiert (optional für QR-Checkout)");
            EditorGUILayout.LabelField(tebexStatus, EditorStyles.miniLabel);

            EditorGUI.BeginDisabledGroup(SimpleRoyaleIapSetup.IsTebexInstalling);
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.32f, 0.85f, 0.56f);
            if (GUILayout.Button("Tebex Unity SDK installieren (UPM)", GUILayout.Height(36)))
            {
                SimpleRoyaleIapSetup.InstallTebexSdk();
                _statusNotice = "Tebex Unity SDK Installation via UPM gestartet (siehe Console)...";
            }
            GUI.backgroundColor = prevBg;
            EditorGUI.EndDisabledGroup();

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
