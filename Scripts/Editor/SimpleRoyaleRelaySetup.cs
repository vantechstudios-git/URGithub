using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace CircleRoyale.EditorTools
{
    /// <summary>
    /// Installs official Unity Relay, Lobby + Netcode for GameObjects packages and enables UNITY_RELAY_ENABLED &amp; UNITY_LOBBY_ENABLED.
    /// </summary>
    public static class SimpleRoyaleRelaySetup
    {
        private static readonly string[] RequiredPackages =
        {
            "com.unity.services.core",
            "com.unity.services.authentication",
            "com.unity.services.relay",
            "com.unity.services.lobby",
            "com.unity.transport",
            "com.unity.netcode.gameobjects"
        };

        private static AddAndRemoveRequest _request;

        [MenuItem("Simple Royale/Multiplayer/Install Unity Relay & Netcode")]
        public static void InstallRelayPackages()
        {
            if (_request != null && !_request.IsCompleted)
            {
                Debug.Log("Package installation already in progress...");
                return;
            }

            Debug.Log("Installing Unity Relay, Lobby, Authentication, Transport, and Netcode for GameObjects...");
            _request = Client.AddAndRemove(RequiredPackages);
            EditorApplication.update += OnPackageProgress;
        }

        private static void OnPackageProgress()
        {
            if (_request == null || !_request.IsCompleted) return;
            EditorApplication.update -= OnPackageProgress;

            if (_request.Status == StatusCode.Success)
            {
                EnableDefineSymbol("UNITY_RELAY_ENABLED");
                EnableDefineSymbol("UNITY_LOBBY_ENABLED");
                Debug.Log("Simple Royale: Unity Relay, Lobby & Netcode installed! Link your Unity Project ID in Project Settings -> Services to go live.");
            }
            else
            {
                Debug.LogError($"Simple Royale Relay Setup failed: {_request.Error?.message}");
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
