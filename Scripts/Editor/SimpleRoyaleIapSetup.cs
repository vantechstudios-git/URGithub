using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace CircleRoyale.EditorTools
{
    /// <summary>
    /// Installs Unity In-App Purchasing (com.unity.purchasing@4.12.2) and enables UNITY_IAP_ENABLED
    /// so the Real-Money Coin Store connects live to Google Play, Apple App Store, and Microsoft Store.
    /// </summary>
    public static class SimpleRoyaleIapSetup
    {
        private const string IapPackage = "com.unity.purchasing@4.12.2";
        private static AddRequest _request;

        [MenuItem("Simple Royale/Shop/Install Unity IAP (Echtgeld-Shop)")]
        public static void InstallUnityIap()
        {
            if (_request != null && !_request.IsCompleted)
            {
                Debug.Log("Unity IAP installation already in progress...");
                return;
            }

            Debug.Log($"Installing {IapPackage}...");
            _request = Client.Add(IapPackage);
            EditorApplication.update += OnProgress;
        }

        private static void OnProgress()
        {
            if (_request == null || !_request.IsCompleted) return;
            EditorApplication.update -= OnProgress;

            if (_request.Status == StatusCode.Success)
            {
                EnableDefineSymbol("UNITY_IAP_ENABLED");
                Debug.Log("Simple Royale: Unity IAP installed & UNITY_IAP_ENABLED defined! Configure product IDs (com.simpleroyale.coins.500 .. 50000) in Google Play Console / App Store Connect.");
            }
            else
            {
                Debug.LogError($"Simple Royale Unity IAP Setup failed: {_request.Error?.message}");
            }
        }

        private static void EnableDefineSymbol(string symbol)
        {
            var target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
            string existing = PlayerSettings.GetScriptingDefineSymbols(target);
            if (!existing.Contains(symbol))
            {
                string updated = string.IsNullOrEmpty(existing) ? symbol : $"{existing};{symbol}";
                PlayerSettings.SetScriptingDefineSymbols(target, updated);
            }
        }
    }
}
