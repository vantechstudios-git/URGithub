using System;
using System.IO;
using UnityEngine;

namespace CircleRoyale
{
    public enum RankedTier
    {
        Holz = 0,
        Eisen = 1,
        Silber = 2,
        Gold = 3,
        Kristall = 4,
        Hoellenstahl = 5,
        Gesegnete = 6
    }

    [Serializable]
    public class RankedSaveData
    {
        public int tierIndex = 0;
        public int highestTierIndex = 0;
        public int selectedCosmeticTier = -1;
        public int points = 0;
        public int rankedMatches = 0;
        public int rankedWins = 0;
        public int rankedKills = 0;
    }

    public struct RankedDeltaReport
    {
        public bool active;
        public RankedTier oldTier;
        public int oldPoints;
        public RankedTier newTier;
        public int newPoints;
        public int delta;
    }

    public static class RankedSystem
    {
        private static RankedSaveData _data;
        public static RankedDeltaReport LastMatchReport { get; private set; }
        public static void ClearLastMatchReport() => LastMatchReport = default;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "ranked_progress.json");

        public static RankedSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static RankedTier CurrentTier => (RankedTier)Mathf.Clamp(Data.tierIndex, 0, 6);

        public static string GetTierDisplayName(RankedTier tier)
        {
            return tier switch
            {
                RankedTier.Holz => "Holz",
                RankedTier.Eisen => "Eisen",
                RankedTier.Silber => "Silber",
                RankedTier.Gold => "Gold",
                RankedTier.Kristall => "Kristall",
                RankedTier.Hoellenstahl => "Höllenstahl",
                RankedTier.Gesegnete => "Gesegnete",
                _ => "Holz"
            };
        }

        public static Color GetTierColor(RankedTier tier)
        {
            return tier switch
            {
                RankedTier.Holz => new Color(0.62f, 0.44f, 0.26f),
                RankedTier.Eisen => new Color(0.68f, 0.72f, 0.76f),
                RankedTier.Silber => new Color(0.84f, 0.88f, 0.94f),
                RankedTier.Gold => new Color(0.96f, 0.76f, 0.22f),
                RankedTier.Kristall => new Color(0.32f, 0.86f, 0.98f),
                RankedTier.Hoellenstahl => new Color(0.92f, 0.28f, 0.22f),
                RankedTier.Gesegnete => new Color(0.96f, 0.62f, 1.00f),
                _ => Color.white
            };
        }

        public static BotDifficulty RollBotDifficultyForCurrentTier()
        {
            return CurrentTier switch
            {
                RankedTier.Holz => BotDifficulty.Entspannt,
                RankedTier.Eisen => UnityEngine.Random.value < 0.5f ? BotDifficulty.Entspannt : BotDifficulty.Normal,
                RankedTier.Silber => UnityEngine.Random.value < 0.55f ? BotDifficulty.Normal : BotDifficulty.Schwitzer,
                RankedTier.Gold => UnityEngine.Random.value < 0.65f ? BotDifficulty.Schwitzer : BotDifficulty.Pro,
                RankedTier.Kristall => UnityEngine.Random.value < 0.40f ? BotDifficulty.Schwitzer : BotDifficulty.Pro,
                RankedTier.Hoellenstahl => BotDifficulty.Pro,
                RankedTier.Gesegnete => BotDifficulty.Pro,
                _ => BotDifficulty.Normal
            };
        }

        public static void GetTierScoring(RankedTier tier, out int killPts, out int survivalPts, out int winPts, out int deathMinLoss, out int deathMaxLoss)
        {
            switch (tier)
            {
                case RankedTier.Holz:
                    killPts = 6; survivalPts = 10; winPts = 30; deathMinLoss = 0; deathMaxLoss = 0; break;
                case RankedTier.Eisen:
                    killPts = 5; survivalPts = 8; winPts = 26; deathMinLoss = 3; deathMaxLoss = 5; break;
                case RankedTier.Silber:
                    killPts = 4; survivalPts = 7; winPts = 22; deathMinLoss = 6; deathMaxLoss = 9; break;
                case RankedTier.Gold:
                    killPts = 4; survivalPts = 6; winPts = 20; deathMinLoss = 10; deathMaxLoss = 13; break;
                case RankedTier.Kristall:
                    killPts = 3; survivalPts = 5; winPts = 18; deathMinLoss = 13; deathMaxLoss = 16; break;
                case RankedTier.Hoellenstahl:
                    killPts = 3; survivalPts = 4; winPts = 16; deathMinLoss = 16; deathMaxLoss = 19; break;
                default: // Gesegnete
                    killPts = 3; survivalPts = 4; winPts = 15; deathMinLoss = 18; deathMaxLoss = 22; break;
            }
        }

        public static int ApplyMatchResult(bool victory, int kills, float survivalSeconds)
        {
            var d = Data;
            d.rankedMatches++;
            d.rankedKills += kills;
            if (victory) d.rankedWins++;

            GetTierScoring(CurrentTier, out int killPts, out int survivalPts, out int winPts, out int dMin, out int dMax);
            int delta = kills * killPts;
            if (survivalSeconds >= 60f) delta += survivalPts;
            if (victory)
                delta += winPts;
            else if (dMax > 0)
                delta -= UnityEngine.Random.Range(dMin, dMax + 1);

            int oldTier = d.tierIndex;
            int oldPts = d.points;
            d.points += delta;
            while (d.points >= 100 && d.tierIndex < 6)
            {
                d.points -= 100;
                d.tierIndex++;
            }
            if (d.tierIndex > d.highestTierIndex) d.highestTierIndex = d.tierIndex;
            if (d.tierIndex > oldTier)
                SoundLibrary.Play2D("rank_up", 0.65f, 0.0f);
            if (d.tierIndex >= 6) d.points = Mathf.Min(d.points, 100);
            if (d.points < 0) d.points = 0;

            LastMatchReport = new RankedDeltaReport
            {
                active = true,
                oldTier = (RankedTier)Mathf.Clamp(oldTier, 0, 6),
                oldPoints = oldPts,
                newTier = (RankedTier)Mathf.Clamp(d.tierIndex, 0, 6),
                newPoints = d.points,
                delta = delta
            };

            Save();
            return delta;
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<RankedSaveData>(json) ?? new RankedSaveData();
                }
                else
                {
                    _data = new RankedSaveData();
                }
            }
            catch
            {
                _data = new RankedSaveData();
            }
        }

        public static void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RankedSystem Save failed: {e.Message}");
            }
        }

        public static bool IsCosmeticUnlocked(int tierIdx)
        {
            if (tierIdx < 0) return true;
            int highest = Mathf.Max(Data.tierIndex, Data.highestTierIndex);
            return highest >= tierIdx;
        }

        public static string GetCosmeticName(int tierIdx)
        {
            if (tierIdx < 0) return "Standard";
            return GetTierDisplayName((RankedTier)Mathf.Clamp(tierIdx, 0, 6)) + "-Ring";
        }

        public static Color GetCosmeticColor(int tierIdx)
        {
            if (tierIdx < 0) return new Color(0.08f, 0.08f, 0.10f);
            return GetTierColor((RankedTier)Mathf.Clamp(tierIdx, 0, 6));
        }

        public static void SelectCosmetic(int tierIdx)
        {
            if (!IsCosmeticUnlocked(tierIdx)) return;
            Data.selectedCosmeticTier = tierIdx;
            Save();
        }
    }
}
