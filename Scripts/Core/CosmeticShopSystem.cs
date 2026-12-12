using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class CosmeticSaveData
    {
        public int coins = 0;
        public int selectedColorIndex = 0;
        public int selectedAccessoryIndex = 0;
        public List<int> unlockedColors = new List<int> { 0 };
        public List<int> unlockedAccessories = new List<int> { 0 };
    }

    public struct ShopColorOption
    {
        public string name;
        public Color color;
        public int price;
    }

    public struct ShopAccessoryOption
    {
        public string name;
        public int price;
        public Color previewColor;
    }

    public static class CosmeticShopSystem
    {
        private static CosmeticSaveData _data;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "cosmetics_shop.json");

        public static int LastEarnedCoins { get; private set; }
        public static void ClearLastEarnedCoins() => LastEarnedCoins = 0;

        public static readonly ShopColorOption[] Colors =
        {
            new ShopColorOption { name = "Kobalt-Blau", color = new Color(0.24f, 0.62f, 0.96f), price = 0 },
            new ShopColorOption { name = "Smaragd-Grün", color = new Color(0.22f, 0.80f, 0.46f), price = 60 },
            new ShopColorOption { name = "Glut-Rot", color = new Color(0.92f, 0.26f, 0.24f), price = 90 },
            new ShopColorOption { name = "Bernstein-Gold", color = new Color(0.96f, 0.72f, 0.20f), price = 120 },
            new ShopColorOption { name = "Amethyst-Lila", color = new Color(0.68f, 0.34f, 0.96f), price = 150 },
            new ShopColorOption { name = "Eis-Cyan", color = new Color(0.22f, 0.92f, 0.98f), price = 180 },
            new ShopColorOption { name = "Neon-Pink", color = new Color(0.98f, 0.32f, 0.76f), price = 220 },
            new ShopColorOption { name = "Obsidian-Weiß", color = new Color(0.94f, 0.95f, 0.98f), price = 300 },
            new ShopColorOption { name = "Gift-Grün", color = new Color(0.56f, 0.98f, 0.18f), price = 140 },
            new ShopColorOption { name = "Kupfer-Bronze", color = new Color(0.78f, 0.44f, 0.24f), price = 160 },
            new ShopColorOption { name = "Polar-Silber", color = new Color(0.74f, 0.80f, 0.88f), price = 200 },
            new ShopColorOption { name = "Magma-Orange", color = new Color(1.00f, 0.46f, 0.12f), price = 250 },
            new ShopColorOption { name = "Blut-Karmin", color = new Color(0.68f, 0.08f, 0.14f), price = 450 },
            new ShopColorOption { name = "Abyss-Indigo", color = new Color(0.24f, 0.18f, 0.72f), price = 550 },
            new ShopColorOption { name = "Aurora-Türkis", color = new Color(0.12f, 0.96f, 0.78f), price = 700 },
            new ShopColorOption { name = "Plasma-Violett", color = new Color(0.86f, 0.24f, 1.00f), price = 900 },
            new ShopColorOption { name = "Solargold", color = new Color(1.00f, 0.84f, 0.16f), price = 1200 },
            new ShopColorOption { name = "Phantom-Schwarz", color = new Color(0.14f, 0.15f, 0.19f), price = 1500 },
            new ShopColorOption { name = "Nebel-Grau", color = new Color(0.46f, 0.50f, 0.56f), price = 1800 },
            new ShopColorOption { name = "Rubin-Glanz", color = new Color(0.90f, 0.14f, 0.36f), price = 2200 },
            new ShopColorOption { name = "Tiefsee-Azur", color = new Color(0.08f, 0.42f, 0.88f), price = 2600 },
            new ShopColorOption { name = "Jade-Kaiser", color = new Color(0.14f, 0.72f, 0.58f), price = 3100 },
            new ShopColorOption { name = "Kirschblüte", color = new Color(1.00f, 0.64f, 0.82f), price = 3600 },
            new ShopColorOption { name = "Säure-Lime", color = new Color(0.76f, 1.00f, 0.14f), price = 4200 },
            new ShopColorOption { name = "Vulkanglut", color = new Color(0.84f, 0.24f, 0.08f), price = 4800 },
            new ShopColorOption { name = "Mitternacht-Blau", color = new Color(0.10f, 0.16f, 0.44f), price = 5500 },
            new ShopColorOption { name = "Rosenquarz", color = new Color(0.94f, 0.48f, 0.62f), price = 6200 },
            new ShopColorOption { name = "Titan-Chrom", color = new Color(0.82f, 0.88f, 0.94f), price = 7000 },
            new ShopColorOption { name = "Laser-Magenta", color = new Color(1.00f, 0.14f, 0.78f), price = 8000 },
            new ShopColorOption { name = "Elektro-Mint", color = new Color(0.20f, 1.00f, 0.66f), price = 9000 },
            new ShopColorOption { name = "Sternenstaub", color = new Color(0.62f, 0.72f, 1.00f), price = 10200 },
            new ShopColorOption { name = "Blutmond", color = new Color(0.56f, 0.06f, 0.12f), price = 11400 },
            new ShopColorOption { name = "Astral-Platin", color = new Color(0.90f, 0.96f, 1.00f), price = 12600 },
            new ShopColorOption { name = "Kosmisch-Violett", color = new Color(0.52f, 0.14f, 0.98f), price = 13800 },
            new ShopColorOption { name = "Mythisch-Solar", color = new Color(1.00f, 0.92f, 0.36f), price = 15000 }
        };

        public static readonly ShopAccessoryOption[] Accessories =
        {
            new ShopAccessoryOption { name = "Keine", price = 0, previewColor = new Color(0.6f, 0.6f, 0.65f) },
            new ShopAccessoryOption { name = "Stirnlampe", price = 80, previewColor = new Color(1f, 0.88f, 0.34f) },
            new ShopAccessoryOption { name = "Schutzbrille", price = 120, previewColor = new Color(0.32f, 0.88f, 1f) },
            new ShopAccessoryOption { name = "Hörner-Helm", price = 180, previewColor = new Color(0.88f, 0.82f, 0.72f) },
            new ShopAccessoryOption { name = "Heiligenschein", price = 240, previewColor = new Color(1f, 0.84f, 0.26f) },
            new ShopAccessoryOption { name = "Krone", price = 320, previewColor = new Color(0.98f, 0.76f, 0.16f) },
            new ShopAccessoryOption { name = "Kristall-Aura", price = 400, previewColor = new Color(0.42f, 0.94f, 1f) },
            new ShopAccessoryOption { name = "Piraten-Kopftuch", price = 100, previewColor = new Color(0.82f, 0.18f, 0.22f) },
            new ShopAccessoryOption { name = "Ninja-Stirnband", price = 130, previewColor = new Color(0.18f, 0.20f, 0.26f) },
            new ShopAccessoryOption { name = "Engel-Flügel", price = 340, previewColor = new Color(0.94f, 0.97f, 1.00f) },
            new ShopAccessoryOption { name = "Teufel-Hörner", price = 260, previewColor = new Color(0.88f, 0.14f, 0.16f) },
            new ShopAccessoryOption { name = "Laser-Visier", price = 280, previewColor = new Color(1.00f, 0.22f, 0.30f) },
            new ShopAccessoryOption { name = "Zylinder-Hut", price = 210, previewColor = new Color(0.22f, 0.22f, 0.26f) },
            new ShopAccessoryOption { name = "Katzen-Ohren", price = 170, previewColor = new Color(0.96f, 0.56f, 0.78f) },
            new ShopAccessoryOption { name = "Samurai-Kamm", price = 300, previewColor = new Color(0.92f, 0.74f, 0.24f) },
            new ShopAccessoryOption { name = "Sternen-Kranz", price = 360, previewColor = new Color(0.76f, 0.88f, 1.00f) },
            new ShopAccessoryOption { name = "Energie-Kern", price = 420, previewColor = new Color(0.28f, 1.00f, 0.72f) },
            new ShopAccessoryOption { name = "Schatten-Umhang", price = 450, previewColor = new Color(0.46f, 0.22f, 0.72f) },
            new ShopAccessoryOption { name = "Phönix-Flügel", price = 600, previewColor = new Color(1.00f, 0.44f, 0.14f) },
            new ShopAccessoryOption { name = "Cyber-Antennen", price = 680, previewColor = new Color(0.18f, 0.94f, 1.00f) },
            new ShopAccessoryOption { name = "Platin-Tiara", price = 780, previewColor = new Color(0.84f, 0.92f, 1.00f) },
            new ShopAccessoryOption { name = "Blitz-Kranz", price = 900, previewColor = new Color(0.42f, 0.88f, 1.00f) },
            new ShopAccessoryOption { name = "Mecha-Visier", price = 1050, previewColor = new Color(1.00f, 0.68f, 0.14f) },
            new ShopAccessoryOption { name = "Dämonen-Flügel", price = 1200, previewColor = new Color(0.80f, 0.12f, 0.20f) },
            new ShopAccessoryOption { name = "Runen-Zirkel", price = 1450, previewColor = new Color(0.76f, 0.36f, 1.00f) },
            new ShopAccessoryOption { name = "Drachen-Hörner", price = 1700, previewColor = new Color(0.96f, 0.62f, 0.14f) },
            new ShopAccessoryOption { name = "Nova-Reaktor", price = 2000, previewColor = new Color(1.00f, 0.78f, 0.22f) },
            new ShopAccessoryOption { name = "Götter-Aura", price = 2500, previewColor = new Color(1.00f, 0.94f, 0.62f) },
            new ShopAccessoryOption { name = "Taktik-Helm", price = 2900, previewColor = new Color(0.52f, 0.68f, 0.44f) },
            new ShopAccessoryOption { name = "Feuer-Kranz", price = 3300, previewColor = new Color(1.00f, 0.46f, 0.12f) },
            new ShopAccessoryOption { name = "Kryo-Visier", price = 3700, previewColor = new Color(0.36f, 0.94f, 1.00f) },
            new ShopAccessoryOption { name = "Fuchs-Ohren", price = 4200, previewColor = new Color(0.98f, 0.56f, 0.18f) },
            new ShopAccessoryOption { name = "Donner-Flügel", price = 4700, previewColor = new Color(0.44f, 0.88f, 1.00f) },
            new ShopAccessoryOption { name = "Pharao-Krone", price = 5200, previewColor = new Color(0.98f, 0.82f, 0.22f) },
            new ShopAccessoryOption { name = "Vampir-Kragen", price = 5800, previewColor = new Color(0.84f, 0.14f, 0.24f) },
            new ShopAccessoryOption { name = "Plasma-Heiligenschein", price = 6400, previewColor = new Color(0.96f, 0.32f, 1.00f) },
            new ShopAccessoryOption { name = "Orbital-Satelliten", price = 7000, previewColor = new Color(0.42f, 0.86f, 1.00f) },
            new ShopAccessoryOption { name = "Mecha-Hörner", price = 7700, previewColor = new Color(0.94f, 0.96f, 1.00f) },
            new ShopAccessoryOption { name = "Void-Portal", price = 8400, previewColor = new Color(0.64f, 0.24f, 1.00f) },
            new ShopAccessoryOption { name = "Smaragd-Flügel", price = 9100, previewColor = new Color(0.24f, 0.96f, 0.58f) },
            new ShopAccessoryOption { name = "Ritter-Helm", price = 9800, previewColor = new Color(0.76f, 0.82f, 0.90f) },
            new ShopAccessoryOption { name = "Sonnen-Korona", price = 10600, previewColor = new Color(1.00f, 0.82f, 0.18f) },
            new ShopAccessoryOption { name = "Cyber-Samurai", price = 11400, previewColor = new Color(0.22f, 0.96f, 1.00f) },
            new ShopAccessoryOption { name = "Blut-Katana-Kranz", price = 12200, previewColor = new Color(0.94f, 0.18f, 0.26f) },
            new ShopAccessoryOption { name = "Galaxie-Nebel", price = 13000, previewColor = new Color(0.68f, 0.54f, 1.00f) },
            new ShopAccessoryOption { name = "Seraphim-Flügel", price = 13800, previewColor = new Color(1.00f, 0.94f, 0.68f) },
            new ShopAccessoryOption { name = "Kaiser-Krone", price = 14400, previewColor = new Color(1.00f, 0.84f, 0.24f) },
            new ShopAccessoryOption { name = "Apex-Singularität", price = 15000, previewColor = new Color(0.88f, 0.78f, 1.00f) }
        };

        public static CosmeticSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static Color GetSelectedPlayerColor()
        {
            int idx = Mathf.Clamp(Data.selectedColorIndex, 0, Colors.Length - 1);
            return Colors[idx].color;
        }

        public static int GetSelectedAccessoryIndex()
        {
            return Mathf.Clamp(Data.selectedAccessoryIndex, 0, Accessories.Length - 1);
        }

        public static bool IsColorUnlocked(int idx) => Data.unlockedColors.Contains(idx);
        public static bool IsAccessoryUnlocked(int idx) => Data.unlockedAccessories.Contains(idx);

        public static bool TryBuyOrSelectColor(int idx)
        {
            if (idx < 0 || idx >= Colors.Length) return false;
            if (IsColorUnlocked(idx))
            {
                Data.selectedColorIndex = idx;
                Save();
                return true;
            }
            int price = Colors[idx].price;
            if (Data.coins < price) return false;
            Data.coins -= price;
            Data.unlockedColors.Add(idx);
            Data.selectedColorIndex = idx;
            SoundLibrary.Play2D("pickup", 0.62f, 0.04f);
            Save();
            return true;
        }

        public static bool TryBuyOrSelectAccessory(int idx)
        {
            if (idx < 0 || idx >= Accessories.Length) return false;
            if (IsAccessoryUnlocked(idx))
            {
                Data.selectedAccessoryIndex = idx;
                Save();
                return true;
            }
            int price = Accessories[idx].price;
            if (Data.coins < price) return false;
            Data.coins -= price;
            Data.unlockedAccessories.Add(idx);
            Data.selectedAccessoryIndex = idx;
            SoundLibrary.Play2D("pickup", 0.62f, 0.04f);
            Save();
            return true;
        }

        public static int AwardMatchCoins(bool victory, int kills, bool isRanked)
        {
            int earned = 15; // Match played
            earned += Mathf.Max(0, kills) * 8;
            if (victory)
            {
                earned += 45;
                if (isRanked)
                    earned += 15 * ((int)RankedSystem.CurrentTier + 1);
            }
            Data.coins += earned;
            LastEarnedCoins = earned;
            Save();
            return earned;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins += amount;
            Save();
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<CosmeticSaveData>(json) ?? new CosmeticSaveData();
                }
                else
                {
                    _data = new CosmeticSaveData();
                }
            }
            catch
            {
                _data = new CosmeticSaveData();
            }
            if (_data.unlockedColors == null) _data.unlockedColors = new List<int> { 0 };
            if (!_data.unlockedColors.Contains(0)) _data.unlockedColors.Add(0);
            if (_data.unlockedAccessories == null) _data.unlockedAccessories = new List<int> { 0 };
            if (!_data.unlockedAccessories.Contains(0)) _data.unlockedAccessories.Add(0);
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"CosmeticShopSystem Save failed: {e.Message}");
            }
        }
    }
}
