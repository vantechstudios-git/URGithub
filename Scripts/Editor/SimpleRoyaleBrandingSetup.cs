using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CircleRoyale.EditorTools
{
    /// <summary>
    /// One-click Unity PlayerSettings icon &amp; splash helper for Underground Royale.
    /// Expects the generated Branding folder to be copied into Assets/Branding/
    /// (Icons/, Android/, StoreAndSplash/).
    /// </summary>
    public static class SimpleRoyaleBrandingSetup
    {
        private const string Icon1024Path = "Assets/Branding/Icons/Icon_1024x1024.png";
        private const string Icon512Path = "Assets/Branding/Icons/Icon_512x512.png";
        private const string Icon256Path = "Assets/Branding/Icons/Icon_256x256.png";
        private const string Icon128Path = "Assets/Branding/Icons/Icon_128x128.png";
        private const string Icon64Path = "Assets/Branding/Icons/Icon_64x64.png";
        private const string Icon48Path = "Assets/Branding/Icons/Icon_48x48.png";
        private const string Icon32Path = "Assets/Branding/Icons/Icon_32x32.png";
        private const string Icon16Path = "Assets/Branding/Icons/Icon_16x16.png";
        private const string AndroidLegacyPath = "Assets/Branding/Android/Android_Legacy_192.png";
        private const string AndroidRoundPath = "Assets/Branding/Android/Android_Round_512.png";
        private const string AndroidFgPath = "Assets/Branding/Android/Android_Adaptive_Foreground_1024.png";
        private const string AndroidBgPath = "Assets/Branding/Android/Android_Adaptive_Background_1024.png";
        private const string SplashPath = "Assets/Branding/StoreAndSplash/Unity_Splash_1920x1080.png";

        [MenuItem("Simple Royale/Branding/App-Icons & Splash automatisch zuweisen")]
        public static void ApplyAllIconsAndSplash()
        {
            var icon1024 = LoadIconTexture(Icon1024Path);
            if (icon1024 == null)
            {
                EditorUtility.DisplayDialog(
                    "Branding-Ordner fehlt",
                    "Bitte kopiere den Ordner 'Branding' zuerst nach 'Assets/Branding/' in dein Unity-Projekt und führe diesen Menüpunkt danach erneut aus.",
                    "OK");
                return;
            }

            // Ensure crisp uncompressed icon import settings
            EnsureIconImportSettings(Icon1024Path, 1024);
            EnsureIconImportSettings(Icon512Path, 512);
            EnsureIconImportSettings(Icon256Path, 256);
            EnsureIconImportSettings(Icon128Path, 128);
            EnsureIconImportSettings(Icon64Path, 64);
            EnsureIconImportSettings(Icon48Path, 48);
            EnsureIconImportSettings(Icon32Path, 32);
            EnsureIconImportSettings(Icon16Path, 16);
            EnsureIconImportSettings(AndroidLegacyPath, 256);
            EnsureIconImportSettings(AndroidRoundPath, 512);
            EnsureIconImportSettings(AndroidFgPath, 1024);
            EnsureIconImportSettings(AndroidBgPath, 1024);
            EnsureSplashImportSettings(SplashPath);

            icon1024 = LoadIconTexture(Icon1024Path);

            // 1. Default Icon (applies as fallback to all platforms)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon1024 }, IconKind.Any);

            // 2. Desktop Standalone (Windows / macOS / Linux) exact multi-size icon set
            ApplyPlatformIcons(NamedBuildTarget.Standalone, IconKind.Application, icon1024);

            // 3. iOS App Icons
            ApplyPlatformIcons(NamedBuildTarget.iOS, IconKind.Application, icon1024);

            // 4. Android Legacy / Round / Adaptive Icons (if Android module is installed)
            ApplyAndroidIcons(icon1024);

            // 5. Splash Screen Background (optional if Pro/Personal splash is enabled)
            var splashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SplashPath);
            if (splashSprite != null)
                PlayerSettings.SplashScreen.background = splashSprite;

            AssetDatabase.SaveAssets();
            Debug.Log("Simple Royale: Alle App-Icons (Desktop, Android, iOS) & Splash wurden erfolgreich in PlayerSettings zugewiesen!");
        }

        private static void ApplyPlatformIcons(NamedBuildTarget target, IconKind kind, Texture2D fallback)
        {
            try
            {
                int[] sizes = PlayerSettings.GetIconSizes(target, kind);
                if (sizes == null || sizes.Length == 0) return;

                var icons = new Texture2D[sizes.Length];
                for (int i = 0; i < sizes.Length; i++)
                    icons[i] = PickBestIconForSize(sizes[i], fallback);

                PlayerSettings.SetIcons(target, icons, kind);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Icons für {target.TargetName} übersprungen: {ex.Message}");
            }
        }

        private static void ApplyAndroidIcons(Texture2D fallback)
        {
            try
            {
                var kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
                if (kinds == null || kinds.Length == 0) return;

                var legacyTex = LoadIconTexture(AndroidLegacyPath) ?? fallback;
                var roundTex = LoadIconTexture(AndroidRoundPath) ?? fallback;
                var fgTex = LoadIconTexture(AndroidFgPath) ?? fallback;
                var bgTex = LoadIconTexture(AndroidBgPath) ?? fallback;

                for (int k = 0; k < kinds.Length; k++)
                {
                    var kind = kinds[k];
                    var platformIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                    if (platformIcons == null || platformIcons.Length == 0) continue;

                    string kindStr = kind.ToString();
                    for (int i = 0; i < platformIcons.Length; i++)
                    {
                        if (kindStr.IndexOf("Adaptive", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            platformIcons[i].SetTextures(new[] { bgTex, fgTex });
                        }
                        else if (kindStr.IndexOf("Round", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            platformIcons[i].SetTexture(roundTex);
                        }
                        else
                        {
                            platformIcons[i].SetTexture(legacyTex);
                        }
                    }
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, platformIcons);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Android-Icons übersprungen: {ex.Message}");
            }
        }

        private static Texture2D PickBestIconForSize(int size, Texture2D fallback)
        {
            if (size <= 16) return LoadIconTexture(Icon16Path) ?? fallback;
            if (size <= 32) return LoadIconTexture(Icon32Path) ?? fallback;
            if (size <= 48) return LoadIconTexture(Icon48Path) ?? fallback;
            if (size <= 64) return LoadIconTexture(Icon64Path) ?? fallback;
            if (size <= 128) return LoadIconTexture(Icon128Path) ?? fallback;
            if (size <= 256) return LoadIconTexture(Icon256Path) ?? fallback;
            if (size <= 512) return LoadIconTexture(Icon512Path) ?? fallback;
            return fallback;
        }

        private static Texture2D LoadIconTexture(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void EnsureIconImportSettings(string assetPath, int maxSize)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.maxTextureSize < maxSize) { imp.maxTextureSize = maxSize; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        private static void EnsureSplashImportSettings(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }
    }
}
