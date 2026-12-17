using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CircleRoyale
{
    public enum CosmeticCategory
    {
        Color = 0,
        Accessory = 1,
        KillFx = 2,
        RunTrail = 3,
        DashTrail = 4,
        Crosshair = 5,
        Tracer = 6
    }

    public enum MatchBetGoal
    {
        WinOrFirst = 0,
        TopThree = 1,
        Kills5 = 2,
        Kills10 = 3
    }

    [Serializable]
    public class CosmeticSaveData
    {
        public int coins = 0;
        public int selectedColorIndex = 0;
        public int selectedAccessoryIndex = 0;
        public int selectedKillFxIndex = 0;
        public int selectedTrailIndex = 0;
        public int selectedDashIndex = 0;
        public int selectedCrosshairIndex = 0;
        public int selectedTracerIndex = 0;

        public List<int> unlockedColors = new List<int> { 0 };
        public List<int> unlockedAccessories = new List<int> { 0 };
        public List<int> unlockedKillFx = new List<int> { 0 };
        public List<int> unlockedTrails = new List<int> { 0 };
        public List<int> unlockedDashes = new List<int> { 0 };
        public List<int> unlockedCrosshairs = new List<int> { 0 };
        public List<int> unlockedTracers = new List<int> { 0 };

        public int booster2xCharges = 0;
        public int booster3xCharges = 0;
        public int activeBoosterTier = 0; // 0 = Aus, 2 = 2x, 3 = 3x

        public int matchBetAmount = 0;
        public int matchBetGoal = 0;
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

    public struct ShopCosmeticOption
    {
        public string name;
        public int price;
        public Color primaryColor;
        public Color secondaryColor;
        public string description;
    }

    public struct ShopCrateOption
    {
        public string name;
        public int price;
        public int minItemPrice;
        public int maxItemPrice;
        public Color accentColor;
        public string description;
    }

    public struct CrateRollResult
    {
        public bool success;
        public CosmeticCategory category;
        public int itemIndex;
        public string itemName;
        public int itemPrice;
        public Color itemColor;
        public bool isDuplicate;
        public int refundCoins;
    }

    public struct CratePoolEntry
    {
        public CosmeticCategory category;
        public int itemIndex;
        public ShopCosmeticOption option;
    }

    public static class CosmeticShopSystem
    {
        private static CosmeticSaveData _data;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "cosmetics_shop.json");

        public const int Booster2xPrice = 180;
        public const int Booster3xPrice = 450;

        public static int LastEarnedCoins { get; private set; }
        public static int LastWinBonusCoins { get; private set; }
        public static int LastBoosterUsed { get; private set; } = 1;
        public static int LastBetStake { get; private set; }
        public static int LastBetPayout { get; private set; }
        public static bool LastBetWon { get; private set; }

        private static int _committedBetAmount;
        private static int _committedBetGoal;
        private static float _ffaCoinCarry;
        public static bool HasCommittedBet => _committedBetAmount > 0;

        public static void ClearLastEarnedCoins()
        {
            LastEarnedCoins = 0;
            LastWinBonusCoins = 0;
            LastBoosterUsed = 1;
            LastBetStake = 0;
            LastBetPayout = 0;
            LastBetWon = false;
            _ffaCoinCarry = 0f;
        }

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
            new ShopColorOption { name = "Mythisch-Solar", color = new Color(1.00f, 0.92f, 0.36f), price = 15000 },
            new ShopColorOption { name = "Korallen-Glut", color = new Color(1.00f, 0.42f, 0.46f), price = 260 },
            new ShopColorOption { name = "Violett-Sturm", color = new Color(0.54f, 0.24f, 0.96f), price = 780 },
            new ShopColorOption { name = "Smaragd-Monarch", color = new Color(0.16f, 0.88f, 0.56f), price = 2400 },
            new ShopColorOption { name = "Cyber-Phantom", color = new Color(0.16f, 0.92f, 0.98f), price = 5000 },
            new ShopColorOption { name = "Götter-Äther", color = new Color(0.92f, 0.96f, 1.00f), price = 16500 }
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

        public static readonly ShopCosmeticOption[] KillFxOptions =
        {
            new ShopCosmeticOption { name = "Standard-Ring", price = 0, primaryColor = new Color(1f, 0.86f, 0.28f), secondaryColor = Color.white, description = "Standard" },
            new ShopCosmeticOption { name = "Gold-Regen", price = 220, primaryColor = new Color(1f, 0.84f, 0.16f), secondaryColor = new Color(1f, 0.96f, 0.62f), description = "Goldmünzen" },
            new ShopCosmeticOption { name = "Blitzschlag", price = 380, primaryColor = new Color(0.32f, 0.92f, 1f), secondaryColor = Color.white, description = "Blitzeffekt" },
            new ShopCosmeticOption { name = "Seelen-Flammen", price = 580, primaryColor = new Color(1f, 0.42f, 0.08f), secondaryColor = new Color(1f, 0.86f, 0.22f), description = "Feuerstoß" },
            new ShopCosmeticOption { name = "Frost-Nova", price = 850, primaryColor = new Color(0.42f, 0.94f, 1f), secondaryColor = new Color(0.86f, 0.98f, 1f), description = "Eiskristalle" },
            new ShopCosmeticOption { name = "Pixel-Konfetti", price = 1200, primaryColor = new Color(1f, 0.34f, 0.78f), secondaryColor = new Color(0.28f, 0.96f, 0.62f), description = "Konfetti" },
            new ShopCosmeticOption { name = "Gift-Wolke", price = 1800, primaryColor = new Color(0.54f, 0.98f, 0.18f), secondaryColor = new Color(0.18f, 0.54f, 0.12f), description = "Säurenebel" },
            new ShopCosmeticOption { name = "Cyber-Glitch", price = 2800, primaryColor = new Color(0.98f, 0.22f, 0.88f), secondaryColor = new Color(0.20f, 0.96f, 1f), description = "Glitch-Effekt" },
            new ShopCosmeticOption { name = "Blut-Vortex", price = 4500, primaryColor = new Color(0.88f, 0.10f, 0.22f), secondaryColor = new Color(0.16f, 0.04f, 0.08f), description = "Blutwirbel" },
            new ShopCosmeticOption { name = "Schwarzes Loch", price = 7200, primaryColor = new Color(0.58f, 0.20f, 1f), secondaryColor = new Color(0.08f, 0.04f, 0.14f), description = "Void-Ring" },
            new ShopCosmeticOption { name = "Sternen-Supernova", price = 11000, primaryColor = new Color(1f, 0.88f, 0.34f), secondaryColor = new Color(0.32f, 0.96f, 1f), description = "Supernova" }
        };

        public static readonly ShopCosmeticOption[] RunTrailOptions =
        {
            new ShopCosmeticOption { name = "Standard-Staub", price = 0, primaryColor = new Color(0.76f, 0.72f, 0.62f), secondaryColor = new Color(0.55f, 0.52f, 0.45f), description = "Standard" },
            new ShopCosmeticOption { name = "Feuer-Spur", price = 180, primaryColor = new Color(1f, 0.44f, 0.10f), secondaryColor = new Color(1f, 0.86f, 0.22f), description = "Funken" },
            new ShopCosmeticOption { name = "Eis-Kristalle", price = 320, primaryColor = new Color(0.45f, 0.94f, 1f), secondaryColor = Color.white, description = "Eiskristalle" },
            new ShopCosmeticOption { name = "Gift-Tropfen", price = 500, primaryColor = new Color(0.56f, 0.98f, 0.18f), secondaryColor = new Color(0.22f, 0.62f, 0.14f), description = "Säuretropfen" },
            new ShopCosmeticOption { name = "Neon-Cyan", price = 750, primaryColor = new Color(0.20f, 0.96f, 1f), secondaryColor = new Color(0.18f, 0.52f, 1f), description = "Lichtspur" },
            new ShopCosmeticOption { name = "Goldstaub", price = 1150, primaryColor = new Color(1f, 0.84f, 0.22f), secondaryColor = new Color(1f, 0.96f, 0.68f), description = "Goldglitzer" },
            new ShopCosmeticOption { name = "Sakura-Blüten", price = 1750, primaryColor = new Color(1f, 0.62f, 0.82f), secondaryColor = Color.white, description = "Kirschblüten" },
            new ShopCosmeticOption { name = "Schatten-Nebel", price = 2600, primaryColor = new Color(0.50f, 0.20f, 0.88f), secondaryColor = new Color(0.12f, 0.08f, 0.18f), description = "Schattenrauch" },
            new ShopCosmeticOption { name = "Blitz-Funken", price = 4200, primaryColor = new Color(0.38f, 0.90f, 1f), secondaryColor = new Color(1f, 0.90f, 0.30f), description = "Lichtbögen" },
            new ShopCosmeticOption { name = "Matrix-Code", price = 6800, primaryColor = new Color(0.22f, 1f, 0.44f), secondaryColor = new Color(0.75f, 1f, 0.82f), description = "Pixel-Spur" },
            new ShopCosmeticOption { name = "Regenbogen-Prisma", price = 9800, primaryColor = new Color(1f, 0.38f, 0.82f), secondaryColor = new Color(0.32f, 0.96f, 1f), description = "Prisma" }
        };

        public static readonly ShopCosmeticOption[] DashTrailOptions =
        {
            new ShopCosmeticOption { name = "Standard-Impuls", price = 0, primaryColor = new Color(0.85f, 0.92f, 1f), secondaryColor = Color.white, description = "Standard" },
            new ShopCosmeticOption { name = "Phantom-Nachbild", price = 240, primaryColor = new Color(0.45f, 0.88f, 1f), secondaryColor = new Color(0.85f, 0.96f, 1f), description = "Echo-Kreise" },
            new ShopCosmeticOption { name = "Flammen-Jet", price = 420, primaryColor = new Color(1f, 0.40f, 0.08f), secondaryColor = new Color(1f, 0.88f, 0.26f), description = "Feuerstoß" },
            new ShopCosmeticOption { name = "Blitz-Warp", price = 680, primaryColor = new Color(0.32f, 0.94f, 1f), secondaryColor = Color.white, description = "Blitzbogen" },
            new ShopCosmeticOption { name = "Frost-Gleiter", price = 950, primaryColor = new Color(0.48f, 0.94f, 1f), secondaryColor = new Color(0.86f, 0.98f, 1f), description = "Eissplitter" },
            new ShopCosmeticOption { name = "Gold-Komet", price = 1450, primaryColor = new Color(1f, 0.84f, 0.22f), secondaryColor = new Color(1f, 0.62f, 0.14f), description = "Kometenschweif" },
            new ShopCosmeticOption { name = "Blut-Schritt", price = 2300, primaryColor = new Color(0.90f, 0.14f, 0.24f), secondaryColor = new Color(0.20f, 0.04f, 0.08f), description = "Blut-Nachbild" },
            new ShopCosmeticOption { name = "Cyber-Streifen", price = 3600, primaryColor = new Color(0.98f, 0.24f, 0.88f), secondaryColor = new Color(0.24f, 0.96f, 1f), description = "Neon-Streifen" },
            new ShopCosmeticOption { name = "Smaragd-Warp", price = 5400, primaryColor = new Color(0.22f, 0.96f, 0.58f), secondaryColor = new Color(0.70f, 1f, 0.86f), description = "Kristall-Warp" },
            new ShopCosmeticOption { name = "Void-Riss", price = 7800, primaryColor = new Color(0.62f, 0.22f, 1f), secondaryColor = new Color(0.12f, 0.06f, 0.20f), description = "Portal-Riss" },
            new ShopCosmeticOption { name = "Sternen-Warp", price = 10500, primaryColor = new Color(1f, 0.88f, 0.34f), secondaryColor = new Color(0.96f, 0.42f, 0.92f), description = "Sternen-Warp" }
        };

        public static readonly ShopCosmeticOption[] CrosshairOptions =
        {
            new ShopCosmeticOption { name = "Standard-Taktik", price = 0, primaryColor = new Color(0.96f, 0.98f, 1f), secondaryColor = Color.white, description = "4 Balken + Punkt" },
            new ShopCosmeticOption { name = "Präzisions-Punkt", price = 120, primaryColor = new Color(0.30f, 0.94f, 1f), secondaryColor = Color.white, description = "Nur Punkt" },
            new ShopCosmeticOption { name = "Offenes Kreuz", price = 260, primaryColor = new Color(0.42f, 1f, 0.48f), secondaryColor = Color.white, description = "Ohne Mittelpunkt" },
            new ShopCosmeticOption { name = "Kreis-Visier", price = 480, primaryColor = new Color(1f, 0.86f, 0.26f), secondaryColor = Color.white, description = "Ring + Punkt" },
            new ShopCosmeticOption { name = "X-Jäger", price = 850, primaryColor = new Color(1f, 0.56f, 0.18f), secondaryColor = Color.white, description = "X-Kreuz" },
            new ShopCosmeticOption { name = "Neon-Viereck", price = 1500, primaryColor = new Color(0.98f, 0.34f, 0.84f), secondaryColor = Color.white, description = "Rahmen" },
            new ShopCosmeticOption { name = "Doppel-Ring", price = 2900, primaryColor = new Color(0.24f, 0.96f, 1f), secondaryColor = new Color(0.98f, 0.38f, 0.92f), description = "Doppelring" },
            new ShopCosmeticOption { name = "Laser-Sniper", price = 5200, primaryColor = new Color(1f, 0.28f, 0.30f), secondaryColor = Color.white, description = "Dünnes Kreuz" },
            new ShopCosmeticOption { name = "Apex-Visier", price = 8500, primaryColor = new Color(1f, 0.84f, 0.24f), secondaryColor = new Color(0.32f, 0.96f, 1f), description = "Ring + X" }
        };

        public static readonly ShopCosmeticOption[] TracerOptions =
        {
            new ShopCosmeticOption { name = "Standard-Waffe", price = 0, primaryColor = new Color(1f, 0.88f, 0.36f), secondaryColor = Color.white, description = "Standard" },
            new ShopCosmeticOption { name = "Laser-Pink", price = 250, primaryColor = new Color(1f, 0.24f, 0.78f), secondaryColor = new Color(1f, 0.72f, 0.94f), description = "Pink" },
            new ShopCosmeticOption { name = "Plasma-Cyan", price = 450, primaryColor = new Color(0.20f, 0.94f, 1f), secondaryColor = Color.white, description = "Cyan" },
            new ShopCosmeticOption { name = "Gift-Säure", price = 720, primaryColor = new Color(0.56f, 1f, 0.18f), secondaryColor = new Color(0.84f, 1f, 0.62f), description = "Neongrün" },
            new ShopCosmeticOption { name = "Glut-Rot", price = 1100, primaryColor = new Color(1f, 0.22f, 0.24f), secondaryColor = new Color(1f, 0.66f, 0.22f), description = "Feuerrot" },
            new ShopCosmeticOption { name = "Eis-Weiß", price = 1700, primaryColor = new Color(0.76f, 0.96f, 1f), secondaryColor = Color.white, description = "Eisweiß" },
            new ShopCosmeticOption { name = "Schatten-Violett", price = 2700, primaryColor = new Color(0.68f, 0.22f, 1f), secondaryColor = new Color(0.34f, 0.12f, 0.62f), description = "Violett" },
            new ShopCosmeticOption { name = "Gold-Spur", price = 4400, primaryColor = new Color(1f, 0.84f, 0.20f), secondaryColor = new Color(1f, 0.98f, 0.72f), description = "Gold" },
            new ShopCosmeticOption { name = "Cyber-Duotone", price = 6800, primaryColor = new Color(0.22f, 0.96f, 1f), secondaryColor = new Color(1f, 0.22f, 0.86f), description = "Duotone" },
            new ShopCosmeticOption { name = "Regenbogen-Prisma", price = 9500, primaryColor = new Color(1f, 0.42f, 0.86f), secondaryColor = new Color(0.28f, 0.96f, 1f), description = "Prisma" }
        };

        public static readonly ShopCrateOption[] Crates =
        {
            new ShopCrateOption
            {
                name = "Standard-Kiste",
                price = 350,
                minItemPrice = 60,
                maxItemPrice = 2000,
                accentColor = new Color(0.34f, 0.78f, 0.98f),
                description = "60–2.000 Coins"
            },
            new ShopCrateOption
            {
                name = "Elite-Kiste",
                price = 1400,
                minItemPrice = 900,
                maxItemPrice = 6200,
                accentColor = new Color(0.78f, 0.36f, 1.00f),
                description = "900–6.200 Coins"
            },
            new ShopCrateOption
            {
                name = "Mythische Kiste",
                price = 4000,
                minItemPrice = 4000,
                maxItemPrice = 15000,
                accentColor = new Color(1.00f, 0.80f, 0.20f),
                description = "4.000–15.000 Coins"
            }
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

        public static int GetSelectedColorIndex() => Mathf.Clamp(Data.selectedColorIndex, 0, Colors.Length - 1);
        public static int GetSelectedAccessoryIndex() => Mathf.Clamp(Data.selectedAccessoryIndex, 0, Accessories.Length - 1);
        public static int GetSelectedKillFxIndex() => Mathf.Clamp(Data.selectedKillFxIndex, 0, KillFxOptions.Length - 1);
        public static int GetSelectedRunTrailIndex() => Mathf.Clamp(Data.selectedTrailIndex, 0, RunTrailOptions.Length - 1);
        public static int GetSelectedDashTrailIndex() => Mathf.Clamp(Data.selectedDashIndex, 0, DashTrailOptions.Length - 1);
        public static int GetSelectedCrosshairIndex() => Mathf.Clamp(Data.selectedCrosshairIndex, 0, CrosshairOptions.Length - 1);
        public static int GetSelectedTracerIndex() => Mathf.Clamp(Data.selectedTracerIndex, 0, TracerOptions.Length - 1);

        public static string GetCategoryDisplayName(CosmeticCategory cat)
        {
            return cat switch
            {
                CosmeticCategory.Color => "Farbe",
                CosmeticCategory.Accessory => "Accessoire",
                CosmeticCategory.KillFx => "Kill-FX",
                CosmeticCategory.RunTrail => "Lauf-Trail",
                CosmeticCategory.DashTrail => "Dash-Spur",
                CosmeticCategory.Crosshair => "Fadenkreuz",
                CosmeticCategory.Tracer => "Schuss-Tracer",
                _ => "Kosmetik"
            };
        }

        public static int GetCategoryCount(CosmeticCategory cat)
        {
            return cat switch
            {
                CosmeticCategory.Color => Colors.Length,
                CosmeticCategory.Accessory => Accessories.Length,
                CosmeticCategory.KillFx => KillFxOptions.Length,
                CosmeticCategory.RunTrail => RunTrailOptions.Length,
                CosmeticCategory.DashTrail => DashTrailOptions.Length,
                CosmeticCategory.Crosshair => CrosshairOptions.Length,
                CosmeticCategory.Tracer => TracerOptions.Length,
                _ => 0
            };
        }

        public static ShopCosmeticOption GetOption(CosmeticCategory cat, int idx)
        {
            int count = GetCategoryCount(cat);
            if (count <= 0) return default;
            int cIdx = Mathf.Clamp(idx, 0, count - 1);
            switch (cat)
            {
                case CosmeticCategory.Color:
                    var col = Colors[cIdx];
                    return new ShopCosmeticOption
                    {
                        name = col.name,
                        price = col.price,
                        primaryColor = col.color,
                        secondaryColor = Color.white,
                        description = GetColorStyleDescription(cIdx, col.price)
                    };
                case CosmeticCategory.Accessory:
                    var acc = Accessories[cIdx];
                    return new ShopCosmeticOption
                    {
                        name = acc.name,
                        price = acc.price,
                        primaryColor = acc.previewColor,
                        secondaryColor = Color.white,
                        description = GetRarityName(acc.price)
                    };
                case CosmeticCategory.KillFx:
                    return KillFxOptions[cIdx];
                case CosmeticCategory.RunTrail:
                    return RunTrailOptions[cIdx];
                case CosmeticCategory.DashTrail:
                    return DashTrailOptions[cIdx];
                case CosmeticCategory.Crosshair:
                    return CrosshairOptions[cIdx];
                case CosmeticCategory.Tracer:
                    return TracerOptions[cIdx];
                default:
                    return default;
            }
        }

        private static string GetColorStyleDescription(int idx, int price)
        {
            if (price < 450)
                return GetRarityName(price);

            return idx switch
            {
                12 => "Textur: Rubin-Adern",
                13 => "Textur: Abyss-Wirbel",
                14 => "Textur: Polarlicht",
                15 => "Textur: Plasma-Kern",
                16 => "Textur: Sonnengold",
                17 => "Textur: Carbon-Waben",
                18 => "Textur: Titan-Marmor",
                19 => "Textur: Rubin-Facetten",
                20 => "Textur: Tiefsee",
                21 => "Textur: Jade-Maserung",
                22 => "Textur: Sakura",
                23 => "Textur: Bio-Strudel",
                24 => "Textur: Magma-Risse",
                25 => "Textur: Sternenhimmel",
                26 => "Textur: Rosenquarz",
                27 => "Textur: Spiegel-Chrom",
                28 => "Textur: Cyber-Gitter",
                29 => "Textur: Blitz-Kern",
                30 => "Textur: Galaxienstaub",
                31 => "Textur: Mondfinsternis",
                32 => "Textur: Diamant-Prisma",
                33 => "Textur: Galaxie-Spirale",
                34 => "Textur: Sonnen-Mandala",
                36 => "Textur: Sturm-Wirbel",
                37 => "Textur: Smaragd-Krone",
                38 => "Textur: Cyber-Schaltkreis",
                39 => "Textur: Äther-Aurum",
                _ => "Spezial-Textur"
            };
        }

        public static int GetSelectedIndex(CosmeticCategory cat)
        {
            return cat switch
            {
                CosmeticCategory.Color => Mathf.Clamp(Data.selectedColorIndex, 0, Colors.Length - 1),
                CosmeticCategory.Accessory => GetSelectedAccessoryIndex(),
                CosmeticCategory.KillFx => GetSelectedKillFxIndex(),
                CosmeticCategory.RunTrail => GetSelectedRunTrailIndex(),
                CosmeticCategory.DashTrail => GetSelectedDashTrailIndex(),
                CosmeticCategory.Crosshair => GetSelectedCrosshairIndex(),
                CosmeticCategory.Tracer => GetSelectedTracerIndex(),
                _ => 0
            };
        }

        private static List<int> GetUnlockedList(CosmeticCategory cat)
        {
            return cat switch
            {
                CosmeticCategory.Color => Data.unlockedColors,
                CosmeticCategory.Accessory => Data.unlockedAccessories,
                CosmeticCategory.KillFx => Data.unlockedKillFx,
                CosmeticCategory.RunTrail => Data.unlockedTrails,
                CosmeticCategory.DashTrail => Data.unlockedDashes,
                CosmeticCategory.Crosshair => Data.unlockedCrosshairs,
                CosmeticCategory.Tracer => Data.unlockedTracers,
                _ => Data.unlockedColors
            };
        }

        private static void SetSelectedIndex(CosmeticCategory cat, int idx)
        {
            switch (cat)
            {
                case CosmeticCategory.Color: Data.selectedColorIndex = idx; break;
                case CosmeticCategory.Accessory: Data.selectedAccessoryIndex = idx; break;
                case CosmeticCategory.KillFx: Data.selectedKillFxIndex = idx; break;
                case CosmeticCategory.RunTrail: Data.selectedTrailIndex = idx; break;
                case CosmeticCategory.DashTrail: Data.selectedDashIndex = idx; break;
                case CosmeticCategory.Crosshair: Data.selectedCrosshairIndex = idx; break;
                case CosmeticCategory.Tracer: Data.selectedTracerIndex = idx; break;
            }
        }

        public static bool IsUnlocked(CosmeticCategory cat, int idx) => GetUnlockedList(cat).Contains(idx);
        public static bool IsColorUnlocked(int idx) => Data.unlockedColors.Contains(idx);
        public static bool IsAccessoryUnlocked(int idx) => Data.unlockedAccessories.Contains(idx);

        public static bool TryBuyOrSelect(CosmeticCategory cat, int idx)
        {
            int count = GetCategoryCount(cat);
            if (idx < 0 || idx >= count) return false;
            var list = GetUnlockedList(cat);
            if (list.Contains(idx))
            {
                SetSelectedIndex(cat, idx);
                SoundLibrary.PlayUi("crate_tick", 0.34f, 0.04f);
                Save();
                return true;
            }

            int price = GetOption(cat, idx).price;
            if (Data.coins < price)
            {
                SoundLibrary.PlayUi("empty_click", 0.48f, 0.04f);
                return false;
            }
            Data.coins -= price;
            list.Add(idx);
            SetSelectedIndex(cat, idx);
            SoundLibrary.PlayUi("pickup", 0.62f, 0.04f);
            Save();
            return true;
        }

        public static bool TryBuyOrSelectColor(int idx) => TryBuyOrSelect(CosmeticCategory.Color, idx);
        public static bool TryBuyOrSelectAccessory(int idx) => TryBuyOrSelect(CosmeticCategory.Accessory, idx);

        public static Color GetRarityColor(int price)
        {
            if (price >= 7000) return new Color(1.00f, 0.80f, 0.18f); // Meisterstück Gold
            if (price >= 3000) return new Color(0.95f, 0.24f, 0.26f); // Covert Rot
            if (price >= 1000) return new Color(0.92f, 0.32f, 0.84f); // Classified Pink
            if (price >= 300)  return new Color(0.58f, 0.36f, 0.96f); // Restricted Lila
            return new Color(0.24f, 0.62f, 0.96f);                    // Mil-Spec Blau
        }

        public static string GetRarityName(int price)
        {
            if (price >= 7000) return "GOLD";
            if (price >= 3000) return "COVERT";
            if (price >= 1000) return "MYTHISCH";
            if (price >= 300)  return "EPISCH";
            return "SELTEN";
        }

        public static List<CratePoolEntry> GetCrateCandidatePool(int crateIdx)
        {
            var candidates = new List<CratePoolEntry>();
            if (crateIdx < 0 || crateIdx >= Crates.Length) return candidates;
            var crate = Crates[crateIdx];

            CosmeticCategory[] cats =
            {
                CosmeticCategory.Color,
                CosmeticCategory.Accessory,
                CosmeticCategory.KillFx,
                CosmeticCategory.RunTrail,
                CosmeticCategory.DashTrail,
                CosmeticCategory.Crosshair,
                CosmeticCategory.Tracer
            };

            for (int c = 0; c < cats.Length; c++)
            {
                CosmeticCategory cat = cats[c];
                int len = GetCategoryCount(cat);
                for (int i = 1; i < len; i++)
                {
                    var opt = GetOption(cat, i);
                    if (opt.price >= crate.minItemPrice && opt.price <= crate.maxItemPrice)
                        candidates.Add(new CratePoolEntry { category = cat, itemIndex = i, option = opt });
                }
            }
            return candidates;
        }

        public static bool TryOpenCrate(int crateIdx, out CrateRollResult result, bool playSound = true)
        {
            result = default;
            if (crateIdx < 0 || crateIdx >= Crates.Length) return false;
            var crate = Crates[crateIdx];
            if (Data.coins < crate.price) return false;

            var candidates = GetCrateCandidatePool(crateIdx);
            if (candidates.Count == 0) return false;

            Data.coins -= crate.price;

            // Slight bias toward unowned items so crates feel rewarding while still allowing duplicates
            var unowned = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (!IsUnlocked(candidates[i].category, candidates[i].itemIndex))
                    unowned.Add(i);
            }

            var pick = (unowned.Count > 0 && UnityEngine.Random.value < 0.72f)
                ? candidates[unowned[UnityEngine.Random.Range(0, unowned.Count)]]
                : candidates[UnityEngine.Random.Range(0, candidates.Count)];

            bool dup = IsUnlocked(pick.category, pick.itemIndex);
            int refund = 0;
            if (dup)
            {
                refund = Mathf.Max(75, Mathf.RoundToInt(pick.option.price * 0.45f));
                Data.coins += refund;
                if (playSound) SoundLibrary.PlayUi("ammo_pickup", 0.58f, 0.06f);
            }
            else
            {
                GetUnlockedList(pick.category).Add(pick.itemIndex);
                if (playSound) SoundLibrary.PlayUi("chest_open", 0.72f, 0.04f);
            }

            Save();

            result = new CrateRollResult
            {
                success = true,
                category = pick.category,
                itemIndex = pick.itemIndex,
                itemName = pick.option.name,
                itemPrice = pick.option.price,
                itemColor = pick.option.primaryColor,
                isDuplicate = dup,
                refundCoins = refund
            };
            return true;
        }

        public static bool TryPlayCoinFlip(int stake, out bool won, out int netDelta)
        {
            won = false;
            netDelta = 0;
            if (stake <= 0 || Data.coins < stake) return false;

            Data.coins -= stake;
            won = UnityEngine.Random.value < 0.50f;
            if (won)
            {
                int payout = stake * 2;
                Data.coins += payout;
                netDelta = stake;
                SoundLibrary.PlayUi("pickup", 0.65f, 0.05f);
            }
            else
            {
                netDelta = -stake;
                SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
            }
            Save();
            return true;
        }

        public static bool TryPlayVaultSpin(int stake, out int multTimes10, out int netDelta)
        {
            multTimes10 = 0;
            netDelta = 0;
            if (stake <= 0 || Data.coins < stake) return false;

            Data.coins -= stake;
            float roll = UnityEngine.Random.value;
            if (roll < 0.22f)
            {
                multTimes10 = 35; // 3.5x Jackpot
                int payout = Mathf.RoundToInt(stake * 3.5f);
                Data.coins += payout;
                netDelta = payout - stake;
                SoundLibrary.PlayUi("chest_open", 0.76f, 0.03f);
            }
            else if (roll < 0.50f)
            {
                multTimes10 = 15; // 1.5x Treffer
                int payout = Mathf.RoundToInt(stake * 1.5f);
                Data.coins += payout;
                netDelta = payout - stake;
                SoundLibrary.PlayUi("pickup", 0.60f, 0.05f);
            }
            else
            {
                multTimes10 = 0;
                netDelta = -stake;
                SoundLibrary.PlayUi("empty_click", 0.50f, 0.04f);
            }
            Save();
            return true;
        }

        public static bool TryBuyBooster(int tier)
        {
            if (tier != 2 && tier != 3) return false;
            int price = tier == 3 ? Booster3xPrice : Booster2xPrice;
            if (Data.coins < price)
            {
                SoundLibrary.PlayUi("empty_click", 0.48f, 0.04f);
                return false;
            }

            Data.coins -= price;
            if (tier == 3) Data.booster3xCharges++;
            else Data.booster2xCharges++;

            Data.activeBoosterTier = tier;
            SoundLibrary.PlayUi("pickup", 0.62f, 0.04f);
            Save();
            return true;
        }

        public static void CycleActiveBooster()
        {
            int cur = Data.activeBoosterTier;
            if (cur == 0)
            {
                if (Data.booster2xCharges > 0) Data.activeBoosterTier = 2;
                else if (Data.booster3xCharges > 0) Data.activeBoosterTier = 3;
            }
            else if (cur == 2)
            {
                Data.activeBoosterTier = Data.booster3xCharges > 0 ? 3 : 0;
            }
            else
            {
                Data.activeBoosterTier = 0;
            }
            SoundLibrary.PlayUi("crate_tick", 0.30f, 0.04f);
            Save();
        }

        public static int GetEffectiveBoosterMultiplier()
        {
            if (Data.activeBoosterTier == 3 && Data.booster3xCharges > 0) return 3;
            if (Data.activeBoosterTier == 2 && Data.booster2xCharges > 0) return 2;
            return 1;
        }

        private static void ConsumeActiveBoosterCharge()
        {
            if (Data.activeBoosterTier == 3 && Data.booster3xCharges > 0)
            {
                Data.booster3xCharges--;
                if (Data.booster3xCharges <= 0)
                    Data.activeBoosterTier = Data.booster2xCharges > 0 ? 2 : 0;
            }
            else if (Data.activeBoosterTier == 2 && Data.booster2xCharges > 0)
            {
                Data.booster2xCharges--;
                if (Data.booster2xCharges <= 0)
                    Data.activeBoosterTier = Data.booster3xCharges > 0 ? 3 : 0;
            }
        }

        public static void SetMatchBet(int amount, int goal)
        {
            Data.matchBetAmount = Mathf.Max(0, amount);
            Data.matchBetGoal = Mathf.Clamp(goal, 0, 3);
            Save();
        }

        public static string GetBetGoalLabel(int goal)
        {
            return (MatchBetGoal)Mathf.Clamp(goal, 0, 3) switch
            {
                MatchBetGoal.WinOrFirst => "Sieg / #1 (2.5x)",
                MatchBetGoal.TopThree => "Top 3 Platz (1.6x)",
                MatchBetGoal.Kills5 => "5+ Kills (2.0x)",
                MatchBetGoal.Kills10 => "10+ Kills (3.2x)",
                _ => "Sieg"
            };
        }

        public static float GetBetMultiplier(int goal, bool isTdmMode)
        {
            return (MatchBetGoal)Mathf.Clamp(goal, 0, 3) switch
            {
                MatchBetGoal.WinOrFirst => isTdmMode ? 2.0f : 2.5f,
                MatchBetGoal.TopThree => 1.6f,
                MatchBetGoal.Kills5 => 2.0f,
                MatchBetGoal.Kills10 => 3.2f,
                _ => 2.0f
            };
        }

        public static void CommitMatchBetForMatchStart()
        {
            _committedBetAmount = 0;
            _committedBetGoal = 0;
            int want = Mathf.Max(0, Data.matchBetAmount);
            if (want <= 0) return;
            if (Data.coins < want)
            {
                Data.matchBetAmount = 0;
                Save();
                return;
            }
            Data.coins -= want;
            _committedBetAmount = want;
            _committedBetGoal = Mathf.Clamp(Data.matchBetGoal, 0, 3);
            Save();
        }

        private static bool EvaluateBetWon(int goal, bool victory, int kills, int placement, bool isTdmMode)
        {
            return (MatchBetGoal)goal switch
            {
                MatchBetGoal.WinOrFirst => victory,
                MatchBetGoal.TopThree => isTdmMode ? (victory || placement <= 2 && kills >= 4 || kills >= 6) : (placement > 0 && placement <= 3),
                MatchBetGoal.Kills5 => kills >= 5,
                MatchBetGoal.Kills10 => kills >= 10,
                _ => false
            };
        }

        public static void SettleFfaBetOnExit(int kills, int placement)
        {
            if (_committedBetAmount <= 0) return;
            bool won = EvaluateBetWon(_committedBetGoal, placement == 1 && kills > 0, kills, placement, isTdmMode: false);
            if (won)
            {
                int payout = Mathf.RoundToInt(_committedBetAmount * GetBetMultiplier(_committedBetGoal, isTdmMode: false));
                Data.coins += payout;
                Save();
            }
            _committedBetAmount = 0;
            _committedBetGoal = 0;
        }

        public static float GetBaseKillCoinsForDifficulty(BotDifficulty difficulty)
        {
            return difficulty switch
            {
                BotDifficulty.Entspannt => 2f,
                BotDifficulty.Normal => 4f,
                BotDifficulty.Mixed => 5f,
                BotDifficulty.Schwitzer => 6f,
                BotDifficulty.Pro => 8f,
                BotDifficulty.Ranked => RankedSystem.CurrentTier switch
                {
                    RankedTier.Holz => 2f,
                    RankedTier.Eisen => 3f,
                    RankedTier.Silber => 5f,
                    RankedTier.Gold => 7f,
                    RankedTier.Kristall => 7f,
                    _ => 8f
                },
                _ => 4f
            };
        }

        public static float GetEffectiveKillCoinsPerKill(BotDifficulty difficulty, bool isTdmMode, bool isFfaMode)
        {
            float baseBr = GetBaseKillCoinsForDifficulty(difficulty);
            float modeScale = isFfaMode ? 0.25f : (isTdmMode ? 0.50f : 1.0f);
            float rewardBoost = (!isTdmMode && !isFfaMode) ? 2.0f : 1.15f;
            float scaled = baseBr * modeScale * rewardBoost;
            if (difficulty == BotDifficulty.Ranked)
                scaled += 1f * rewardBoost;
            return scaled;
        }

        public static int GrantFfaKillCoins(BotDifficulty difficulty)
        {
            float rate = GetEffectiveKillCoinsPerKill(difficulty, isTdmMode: false, isFfaMode: true);
            _ffaCoinCarry += rate;
            int grant = Mathf.FloorToInt(_ffaCoinCarry + 0.0001f);
            if (grant > 0)
            {
                _ffaCoinCarry = Mathf.Max(0f, _ffaCoinCarry - grant);
                AddCoins(grant);
            }
            ProgressionQuestSystem.AwardFfaKillXp(difficulty);
            return grant;
        }

        public static int GrantFfaAssistCoins(BotDifficulty difficulty)
        {
            float rate = GetEffectiveKillCoinsPerKill(difficulty, isTdmMode: false, isFfaMode: true) * 0.5f;
            _ffaCoinCarry += rate;
            int grant = Mathf.FloorToInt(_ffaCoinCarry + 0.0001f);
            if (grant > 0)
            {
                _ffaCoinCarry = Mathf.Max(0f, _ffaCoinCarry - grant);
                AddCoins(grant);
            }
            ProgressionQuestSystem.AwardFfaAssistXp(difficulty);
            return grant;
        }

        public static int AwardMatchCoins(bool victory, int kills, BotDifficulty difficulty, int placement = 1, bool isTdmMode = false, int assists = 0, bool isFfaMode = false, bool isFfaTargetMatch = false, MatchModeType matchMode = MatchModeType.Royale)
        {
            bool isRanked = difficulty == BotDifficulty.Ranked;
            int rankedFlatBonus = isRanked ? 1 : 0;
            int rankedWinExtra = isRanked ? 15 * ((int)RankedSystem.CurrentTier + 1) : 0;
            int baseEarned = 0;
            int winBonusBase = 0;

            if (matchMode == MatchModeType.GunGame || matchMode == MatchModeType.Ffa100 || matchMode == MatchModeType.Ffa300)
            {
                int matchPlayedCoins = (matchMode == MatchModeType.Ffa300 ? 45 : (matchMode == MatchModeType.Ffa100 ? 25 : 20)) + rankedFlatBonus;
                if (victory)
                {
                    int targetWinCoins = matchMode == MatchModeType.Ffa300 ? 300 : (matchMode == MatchModeType.Ffa100 ? 100 : 120);
                    winBonusBase = targetWinCoins + rankedFlatBonus + rankedWinExtra;
                }
                baseEarned = matchPlayedCoins + winBonusBase;
            }
            else
            {
                float modeRewardMult = (!isTdmMode && !isFfaMode) ? 2.0f : 1.15f;

                float flatMatchCoins = 15 + rankedFlatBonus; // Match played
                if (victory)
                {
                    float winPart = 45 + rankedFlatBonus + rankedWinExtra;
                    flatMatchCoins += winPart;
                    winBonusBase = Mathf.RoundToInt(winPart * modeRewardMult);
                }
                baseEarned = Mathf.RoundToInt(flatMatchCoins * modeRewardMult);

                if (!isFfaTargetMatch)
                {
                    float perKill = GetEffectiveKillCoinsPerKill(difficulty, isTdmMode, isFfaMode);
                    float killAssistCoins = Mathf.Max(0, kills) * perKill + Mathf.Max(0, assists) * (perKill * 0.5f);
                    baseEarned += Mathf.FloorToInt(killAssistCoins + 0.5f);
                }
            }

            int mult = GetEffectiveBoosterMultiplier();
            int earned = baseEarned * mult;
            LastWinBonusCoins = winBonusBase * mult;
            LastBoosterUsed = mult;
            if (mult > 1)
                ConsumeActiveBoosterCharge();

            int gameplayCoinsEarned = earned;

            LastBetStake = _committedBetAmount;
            LastBetPayout = 0;
            LastBetWon = false;
            if (_committedBetAmount > 0)
            {
                bool won = EvaluateBetWon(_committedBetGoal, victory, kills, placement, isTdmMode);
                if (won)
                {
                    int payout = Mathf.RoundToInt(_committedBetAmount * GetBetMultiplier(_committedBetGoal, isTdmMode));
                    LastBetWon = true;
                    LastBetPayout = payout;
                    earned += payout;
                }
                _committedBetAmount = 0;
                _committedBetGoal = 0;
            }

            ProgressionQuestSystem.AwardMatchXpFromBaseCoins(gameplayCoinsEarned);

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

        public static bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            return true;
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

            EnsureListHasZero(ref _data.unlockedColors);
            EnsureListHasZero(ref _data.unlockedAccessories);
            EnsureListHasZero(ref _data.unlockedKillFx);
            EnsureListHasZero(ref _data.unlockedTrails);
            EnsureListHasZero(ref _data.unlockedDashes);
            EnsureListHasZero(ref _data.unlockedCrosshairs);
            EnsureListHasZero(ref _data.unlockedTracers);
        }

        private static void EnsureListHasZero(ref List<int> list)
        {
            if (list == null) list = new List<int> { 0 };
            if (!list.Contains(0)) list.Add(0);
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
