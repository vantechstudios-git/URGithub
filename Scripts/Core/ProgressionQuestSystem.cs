using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CircleRoyale
{
    public enum QuestFrequency
    {
        Daily,
        Weekly
    }

    public enum QuestType
    {
        KillsAny,
        KillsBr,
        KillsFfa,
        KillsTdm,
        KillsRifle,
        KillsSmg,
        KillsShotgun,
        KillsSniper,
        KillsExplosive,
        KillsRelic,
        Assists,
        DamageDealt,
        ChestsOpened,
        SupplyDropsOpened,
        HealsUsed,
        StructuresDestroyed,
        ShieldBlocked,
        WeaponUpgraded,
        MatchesPlayed,
        WinsAny,
        WinsBr,
        DominationCaptures,
        Revives
    }

    [Serializable]
    public class ActiveQuestEntry
    {
        public string id;
        public string title;
        public string description;
        public QuestFrequency frequency;
        public QuestType type;
        public int target;
        public int progress;
        public int xpReward;
        public bool completed;
    }

    [Serializable]
    public class ProgressionSaveData
    {
        public int level = 1;
        public int xpIntoLevel;
        public int totalXpEarned;
        public string dailyKey = "";
        public string weeklyKey = "";
        public List<ActiveQuestEntry> dailyQuests = new List<ActiveQuestEntry>();
        public List<ActiveQuestEntry> weeklyQuests = new List<ActiveQuestEntry>();
    }

    public struct MatchXpReport
    {
        public bool active;
        public int totalXpEarned;
        public int gameplayXpEarned;
        public int questXpEarned;
        public int oldLevel;
        public int newLevel;
        public int oldXpIntoLevel;
        public int oldXpRequired;
        public int newXpIntoLevel;
        public int newXpRequired;
        public int coinsFromLevelUps;
        public int completedQuestsCount;
    }

    public static class ProgressionQuestSystem
    {
        private readonly struct QuestTemplate
        {
            public readonly string id;
            public readonly string title;
            public readonly string description;
            public readonly QuestType type;
            public readonly int target;
            public readonly int xpReward;
            public readonly string groupTag;

            public QuestTemplate(string id, string title, string description, QuestType type, int target, int xpReward, string groupTag)
            {
                this.id = id;
                this.title = title;
                this.description = description;
                this.type = type;
                this.target = target;
                this.xpReward = xpReward;
                this.groupTag = groupTag;
            }
        }

        private const float XpPerCoin = 2.0f;
        public const int DailyQuestCount = 5;
        public const int WeeklyQuestCount = 3;

        private static readonly QuestTemplate[] DailyPool =
        {
            new QuestTemplate("d_kills_8", "Jäger der Tiefe", "Erziele 8 Eliminierungen in beliebigen Modi.", QuestType.KillsAny, 8, 90, "kills_any"),
            new QuestTemplate("d_kills_15", "Kaltblütig", "Erziele 15 Eliminierungen in beliebigen Modi.", QuestType.KillsAny, 15, 130, "kills_any"),
            new QuestTemplate("d_kills_br", "Überlebenskampf", "Erziele 5 Eliminierungen in Battle Royale.", QuestType.KillsBr, 5, 105, "kills_mode"),
            new QuestTemplate("d_kills_ffa", "Endlos-Action", "Erziele 10 Eliminierungen im Modus FFA Endlos.", QuestType.KillsFfa, 10, 100, "kills_mode"),
            new QuestTemplate("d_kills_tdm", "Teamkämpfer", "Erziele 10 Eliminierungen in TDM oder Zonen.", QuestType.KillsTdm, 10, 100, "kills_mode"),
            new QuestTemplate("d_kills_rifle", "Präzisionsfeuer", "Erziele 6 Eliminierungen mit Sturmgewehr oder DMR.", QuestType.KillsRifle, 6, 105, "kills_wep"),
            new QuestTemplate("d_kills_smg", "Nahkampf-Sturm", "Erziele 6 Eliminierungen mit MP oder Auto-Pistole.", QuestType.KillsSmg, 6, 105, "kills_wep"),
            new QuestTemplate("d_kills_shotgun", "Schrot-Salve", "Erziele 4 Eliminierungen mit Schrotflinten.", QuestType.KillsShotgun, 4, 110, "kills_wep"),
            new QuestTemplate("d_kills_sniper", "Scharfschütze", "Erziele 3 Eliminierungen mit Scharfschützengewehren.", QuestType.KillsSniper, 3, 115, "kills_wep"),
            new QuestTemplate("d_kills_exp", "Sprengmeister", "Erziele 3 Eliminierungen mit Granaten oder Werfern.", QuestType.KillsExplosive, 3, 120, "kills_wep"),
            new QuestTemplate("d_assists", "Team-Vorbereiter", "Sammle 4 Assists in Matches.", QuestType.Assists, 4, 85, "assists"),
            new QuestTemplate("d_damage", "Feuerkraft", "Verursache 1.200 Schaden an Gegnern.", QuestType.DamageDealt, 1200, 95, "damage"),
            new QuestTemplate("d_chests", "Schatzsucher", "Öffne 6 Kisten auf der Karte.", QuestType.ChestsOpened, 6, 80, "chests"),
            new QuestTemplate("d_supply", "Drop-Jäger", "Öffne 1 Supply Drop in Battle Royale.", QuestType.SupplyDropsOpened, 1, 105, "supply"),
            new QuestTemplate("d_heals", "Feld-Sanitäter", "Nutze 6 Heil- oder Schild-Items.", QuestType.HealsUsed, 6, 80, "heals"),
            new QuestTemplate("d_struct", "Abbruch-Trupp", "Zerstöre 12 Wände, Felsen oder Kisten.", QuestType.StructuresDestroyed, 12, 85, "struct"),
            new QuestTemplate("d_shield", "Bollwerk", "Blocke 220 Schaden mit Hand- oder Einsatzschilden.", QuestType.ShieldBlocked, 220, 100, "shield"),
            new QuestTemplate("d_upgrade", "Meisterschmied", "Werte 2 Waffen an einer Werkbank auf.", QuestType.WeaponUpgraded, 2, 110, "upgrade"),
            new QuestTemplate("d_matches", "Stammgast", "Schließe 2 Matches ab.", QuestType.MatchesPlayed, 2, 85, "matches"),
            new QuestTemplate("d_win", "Tages-Champion", "Gewinne 1 Match in einem beliebigen Modus.", QuestType.WinsAny, 1, 130, "win"),
            new QuestTemplate("d_dom", "Zonen-Kontrolle", "Erobere 2 Zonen im Modus Zonen (A/B/C).", QuestType.DominationCaptures, 2, 110, "dom"),
            new QuestTemplate("d_revive", "Lebensretter", "Belebe 1 Teammitglied in Duo/Trio/Squad wieder.", QuestType.Revives, 1, 105, "revive")
        };

        private static readonly QuestTemplate[] WeeklyPool =
        {
            new QuestTemplate("w_kills_60", "Wochen-Eliminator", "Erziele 60 Eliminierungen in beliebigen Modi.", QuestType.KillsAny, 60, 420, "w_kills"),
            new QuestTemplate("w_wins_4", "Serien-Sieger", "Gewinne 4 Matches in beliebigen Modi.", QuestType.WinsAny, 4, 520, "w_wins"),
            new QuestTemplate("w_wins_br2", "König der Kaverne", "Gewinne 2 Battle-Royale-Matches.", QuestType.WinsBr, 2, 540, "w_wins_br"),
            new QuestTemplate("w_dmg_12k", "Schadens-Lawine", "Verursache insgesamt 12.000 Schaden an Gegnern.", QuestType.DamageDealt, 12000, 440, "w_damage"),
            new QuestTemplate("w_assists_20", "Taktischer Rückhalt", "Sammle 20 Assists.", QuestType.Assists, 20, 380, "w_assists"),
            new QuestTemplate("w_chests_38", "Plünder-Experte", "Öffne 38 Kisten.", QuestType.ChestsOpened, 38, 390, "w_chests"),
            new QuestTemplate("w_supply_5", "Luftversorgungs-Ass", "Öffne 5 Supply Drops.", QuestType.SupplyDropsOpened, 5, 450, "w_supply"),
            new QuestTemplate("w_upgrade_10", "Waffen-Ingenieur", "Werte 10 Waffen an Werkbänken auf.", QuestType.WeaponUpgraded, 10, 420, "w_upgrade"),
            new QuestTemplate("w_struct_70", "Abrisskommando", "Zerstöre 70 Strukturen, Kisten oder Felsen.", QuestType.StructuresDestroyed, 70, 380, "w_struct"),
            new QuestTemplate("w_shield_1400", "Eiserne Phalanx", "Blocke 1.400 Schaden mit Hand- oder Einsatzschilden.", QuestType.ShieldBlocked, 1400, 430, "w_shield"),
            new QuestTemplate("w_dom_10", "Gebiets-Herrscher", "Erobere 10 Zonen im Modus Zonen (A/B/C).", QuestType.DominationCaptures, 10, 460, "w_dom"),
            new QuestTemplate("w_relic_10", "Relikt-Meister", "Erziele 10 Eliminierungen mit Reliktwaffen.", QuestType.KillsRelic, 10, 480, "w_relic"),
            new QuestTemplate("w_tdm_45", "Arena-Veteran", "Erziele 45 Eliminierungen in TDM oder Zonen.", QuestType.KillsTdm, 45, 420, "w_tdm"),
            new QuestTemplate("w_matches_10", "Unermüdlich", "Schließe 10 Matches ab.", QuestType.MatchesPlayed, 10, 360, "w_matches")
        };

        private static ProgressionSaveData _data;
        private static float _ffaXpCarry;
        private static bool _matchSessionActive;
        private static int _matchStartLevel;
        private static int _matchStartXpIntoLevel;
        private static int _matchStartXpRequired;
        private static int _matchGameplayXp;
        private static int _matchQuestXp;
        private static int _matchLevelCoins;
        private static int _matchCompletedQuests;
        private static MatchXpReport _lastMatchReport;

        private static string SavePath => Path.Combine(Application.persistentDataPath, "player_progression.json");

        public static ProgressionSaveData Data
        {
            get
            {
                if (_data == null) Load();
                EnsureCurrentResets();
                return _data;
            }
        }

        public static MatchXpReport LastMatchReport => _lastMatchReport;

        public static int CurrentLevel => Data.level;
        public static int CurrentXpIntoLevel => Data.xpIntoLevel;
        public static int XpRequiredForNextLevel => GetXpRequiredForLevel(Data.level);

        public static int GetXpRequiredForLevel(int level)
        {
            if (level < 1) level = 1;
            return Mathf.RoundToInt(100f + (level - 1) * 45f + Mathf.Pow(level - 1, 1.35f) * 18f);
        }

        public static int GetLevelUpCoinReward(int newLevel)
        {
            if (newLevel <= 1) return 0;
            return 35 + Mathf.Min(115, Mathf.Max(0, newLevel - 2) * 5);
        }

        public static string GetDailyKeyNow()
        {
            return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static string GetWeeklyKeyNow()
        {
            DateTime now = DateTime.Now;
            var cal = CultureInfo.InvariantCulture.Calendar;
            DayOfWeek day = cal.GetDayOfWeek(now);
            if (day >= DayOfWeek.Monday && day <= DayOfWeek.Wednesday)
                now = now.AddDays(3);
            int week = cal.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return $"{now.Year}-W{week:00}";
        }

        public static string GetTimeUntilDailyResetText()
        {
            DateTime now = DateTime.Now;
            DateTime next = now.Date.AddDays(1);
            TimeSpan left = next - now;
            if (left.TotalSeconds < 0) left = TimeSpan.Zero;
            return $"{(int)left.TotalHours}h {left.Minutes:00}m";
        }

        public static string GetTimeUntilWeeklyResetText()
        {
            DateTime now = DateTime.Now;
            int daysUntilMon = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
            if (daysUntilMon == 0) daysUntilMon = 7;
            DateTime nextMonday = now.Date.AddDays(daysUntilMon);
            TimeSpan left = nextMonday - now;
            if (left.TotalSeconds < 0) left = TimeSpan.Zero;
            return $"{left.Days}d {left.Hours:00}h";
        }

        public static int GetCompletedQuestCount()
        {
            var d = Data;
            int count = 0;
            for (int i = 0; i < d.dailyQuests.Count; i++)
                if (d.dailyQuests[i].completed) count++;
            for (int i = 0; i < d.weeklyQuests.Count; i++)
                if (d.weeklyQuests[i].completed) count++;
            return count;
        }

        public static int GetTotalActiveQuestCount()
        {
            var d = Data;
            return d.dailyQuests.Count + d.weeklyQuests.Count;
        }

        public static void BeginMatchReport()
        {
            var d = Data;
            _matchSessionActive = true;
            _matchStartLevel = d.level;
            _matchStartXpIntoLevel = d.xpIntoLevel;
            _matchStartXpRequired = GetXpRequiredForLevel(d.level);
            _matchGameplayXp = 0;
            _matchQuestXp = 0;
            _matchLevelCoins = 0;
            _matchCompletedQuests = 0;
            _lastMatchReport = default;
        }

        public static void ClearLastMatchReport()
        {
            _lastMatchReport = default;
            _matchSessionActive = false;
        }

        public static void FinalizeMatchReport()
        {
            var d = Data;
            int total = _matchGameplayXp + _matchQuestXp;
            _lastMatchReport = new MatchXpReport
            {
                active = _matchSessionActive || total > 0,
                totalXpEarned = total,
                gameplayXpEarned = _matchGameplayXp,
                questXpEarned = _matchQuestXp,
                oldLevel = _matchSessionActive ? _matchStartLevel : d.level,
                newLevel = d.level,
                oldXpIntoLevel = _matchSessionActive ? _matchStartXpIntoLevel : d.xpIntoLevel,
                oldXpRequired = _matchSessionActive ? _matchStartXpRequired : GetXpRequiredForLevel(d.level),
                newXpIntoLevel = d.xpIntoLevel,
                newXpRequired = GetXpRequiredForLevel(d.level),
                coinsFromLevelUps = _matchLevelCoins,
                completedQuestsCount = _matchCompletedQuests
            };
        }

        public static int AwardFfaKillXp(BotDifficulty difficulty)
        {
            float coinRate = CosmeticShopSystem.GetEffectiveKillCoinsPerKill(difficulty, isTdmMode: false, isFfaMode: true);
            _ffaXpCarry += coinRate * XpPerCoin;
            int grant = Mathf.FloorToInt(_ffaXpCarry + 0.0001f);
            if (grant > 0)
            {
                _ffaXpCarry = Mathf.Max(0f, _ffaXpCarry - grant);
                GrantXpInternal(grant, fromQuest: false);
            }
            return grant;
        }

        public static int AwardFfaAssistXp(BotDifficulty difficulty)
        {
            float coinRate = CosmeticShopSystem.GetEffectiveKillCoinsPerKill(difficulty, isTdmMode: false, isFfaMode: true) * 0.5f;
            _ffaXpCarry += coinRate * XpPerCoin;
            int grant = Mathf.FloorToInt(_ffaXpCarry + 0.0001f);
            if (grant > 0)
            {
                _ffaXpCarry = Mathf.Max(0f, _ffaXpCarry - grant);
                GrantXpInternal(grant, fromQuest: false);
            }
            return grant;
        }

        public static int AwardMatchXpFromBaseCoins(int coinsEarnedBeforeBets)
        {
            if (coinsEarnedBeforeBets <= 0) return 0;
            int xp = Mathf.RoundToInt(coinsEarnedBeforeBets * XpPerCoin);
            if (xp > 0)
                GrantXpInternal(xp, fromQuest: false);
            return xp;
        }

        private static void GrantXpInternal(int amount, bool fromQuest)
        {
            if (amount <= 0) return;
            var d = Data;
            d.xpIntoLevel += amount;
            d.totalXpEarned += amount;

            if (_matchSessionActive)
            {
                if (fromQuest) _matchQuestXp += amount;
                else _matchGameplayXp += amount;
            }

            int coinsWon = 0;
            int oldLv = d.level;
            while (true)
            {
                int req = GetXpRequiredForLevel(d.level);
                if (d.xpIntoLevel < req) break;
                d.xpIntoLevel -= req;
                d.level++;
                coinsWon += GetLevelUpCoinReward(d.level);
            }

            if (coinsWon > 0)
            {
                CosmeticShopSystem.AddCoins(coinsWon);
                if (_matchSessionActive)
                    _matchLevelCoins += coinsWon;
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
                {
                    GameManager.Instance.UI?.PushKillFeed($"LEVEL UP! Lv.{d.level} erreicht (+{coinsWon} Coins)!");
                    SoundLibrary.PlayUi("rank_up", 0.58f, 0.0f);
                }
            }

            Save();
        }

        private static bool IsTrackableGameplay()
        {
            var gm = GameManager.Instance;
            if (gm == null) return false;
            if (gm.IsLobbyDemo || gm.IsShootingRange) return false;
            return gm.State == GameState.Playing || gm.State == GameState.Victory || gm.State == GameState.Defeat;
        }

        public static void RecordKill(WeaponDefinition weaponDef, bool isTdm, bool isDomination, bool isFfa)
        {
            if (!IsTrackableGameplay()) return;

            IncrementQuests(QuestType.KillsAny, 1);

            if (isTdm || isDomination)
                IncrementQuests(QuestType.KillsTdm, 1);
            else if (isFfa)
                IncrementQuests(QuestType.KillsFfa, 1);
            else
                IncrementQuests(QuestType.KillsBr, 1);

            if (weaponDef != null)
            {
                if (weaponDef.isRelic)
                    IncrementQuests(QuestType.KillsRelic, 1);

                switch (weaponDef.category)
                {
                    case WeaponCategory.AssaultRifle:
                    case WeaponCategory.SingleShotRifle:
                    case WeaponCategory.DMR:
                        IncrementQuests(QuestType.KillsRifle, 1);
                        break;
                    case WeaponCategory.SMG:
                    case WeaponCategory.AutoPistol:
                        IncrementQuests(QuestType.KillsSmg, 1);
                        break;
                    case WeaponCategory.Shotgun:
                        IncrementQuests(QuestType.KillsShotgun, 1);
                        break;
                    case WeaponCategory.SniperRifle:
                        IncrementQuests(QuestType.KillsSniper, 1);
                        break;
                    case WeaponCategory.Grenade:
                    case WeaponCategory.GrenadeLauncher:
                    case WeaponCategory.RocketLauncher:
                        IncrementQuests(QuestType.KillsExplosive, 1);
                        break;
                }
            }
        }

        public static void RecordAssist()
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.Assists, 1);
        }

        public static void RecordDamageDealt(float dmg)
        {
            if (!IsTrackableGameplay() || dmg <= 0.4f) return;
            int amt = Mathf.Max(1, Mathf.RoundToInt(dmg));
            IncrementQuests(QuestType.DamageDealt, amt);
        }

        public static void RecordShieldBlocked(float dmg)
        {
            if (!IsTrackableGameplay() || dmg <= 0.4f) return;
            int amt = Mathf.Max(1, Mathf.RoundToInt(dmg));
            IncrementQuests(QuestType.ShieldBlocked, amt);
        }

        public static void RecordStructureDestroyed()
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.StructuresDestroyed, 1);
        }

        public static void RecordChestOpened(bool isSupplyDrop)
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.ChestsOpened, 1);
            if (isSupplyDrop)
                IncrementQuests(QuestType.SupplyDropsOpened, 1);
        }

        public static void RecordHealUsed()
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.HealsUsed, 1);
        }

        public static void RecordWeaponUpgraded()
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.WeaponUpgraded, 1);
        }

        public static void RecordDominationCapture()
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.DominationCaptures, 1);
        }

        public static void RecordRevive()
        {
            if (!IsTrackableGameplay()) return;
            IncrementQuests(QuestType.Revives, 1);
        }

        public static void RecordMatchFinished(bool victory, bool isBrMode)
        {
            var gm = GameManager.Instance;
            if (gm != null && (gm.IsLobbyDemo || gm.IsShootingRange)) return;

            IncrementQuests(QuestType.MatchesPlayed, 1);
            if (victory)
            {
                IncrementQuests(QuestType.WinsAny, 1);
                if (isBrMode)
                    IncrementQuests(QuestType.WinsBr, 1);
            }
        }

        private static void IncrementQuests(QuestType type, int amount)
        {
            if (amount <= 0) return;
            var d = Data;
            bool changed = false;

            changed |= IncrementQuestList(d.dailyQuests, type, amount);
            changed |= IncrementQuestList(d.weeklyQuests, type, amount);

            if (changed)
                Save();
        }

        private static bool IncrementQuestList(List<ActiveQuestEntry> list, QuestType type, int amount)
        {
            bool changed = false;
            for (int i = 0; i < list.Count; i++)
            {
                var q = list[i];
                if (q == null || q.completed || q.type != type) continue;
                q.progress = Mathf.Min(q.target, q.progress + amount);
                changed = true;

                if (q.progress >= q.target)
                {
                    q.completed = true;
                    if (_matchSessionActive)
                        _matchCompletedQuests++;

                    string freqTag = q.frequency == QuestFrequency.Weekly ? "WOCHEN-QUEST" : "TAGES-QUEST";
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
                    {
                        GameManager.Instance.UI?.PushKillFeed($"{freqTag} fertig: {q.title} (+{q.xpReward} XP)!");
                        SoundLibrary.PlayUi("crate_win", 0.42f, 0.04f);
                    }
                    GrantXpInternal(q.xpReward, fromQuest: true);
                }
            }
            return changed;
        }

        private static void EnsureCurrentResets()
        {
            if (_data == null) return;
            bool dirty = false;

            if (_data.level < 1) { _data.level = 1; dirty = true; }
            if (_data.xpIntoLevel < 0) { _data.xpIntoLevel = 0; dirty = true; }

            string dKey = GetDailyKeyNow();
            if (_data.dailyKey != dKey || _data.dailyQuests == null || _data.dailyQuests.Count != DailyQuestCount)
            {
                _data.dailyKey = dKey;
                _data.dailyQuests = GenerateDailyQuests(dKey);
                dirty = true;
            }

            string wKey = GetWeeklyKeyNow();
            if (_data.weeklyKey != wKey || _data.weeklyQuests == null || _data.weeklyQuests.Count != WeeklyQuestCount)
            {
                _data.weeklyKey = wKey;
                _data.weeklyQuests = GenerateWeeklyQuests(wKey);
                dirty = true;
            }

            if (dirty) Save();
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < s.Length; i++)
                    hash = hash * 31 + s[i];
                return hash;
            }
        }

        private static List<ActiveQuestEntry> GenerateDailyQuests(string key)
        {
            var indices = new List<int>(DailyPool.Length);
            for (int i = 0; i < DailyPool.Length; i++) indices.Add(i);

            var rng = new System.Random(StableHash("DAILY_" + key));
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }

            var picked = new List<ActiveQuestEntry>(DailyQuestCount);
            var usedGroups = new HashSet<string>();
            int weaponCategoryQuests = 0;

            for (int i = 0; i < indices.Count && picked.Count < DailyQuestCount; i++)
            {
                var t = DailyPool[indices[i]];
                if (usedGroups.Contains(t.groupTag)) continue;
                if (t.groupTag == "kills_wep" && weaponCategoryQuests >= 2) continue;

                usedGroups.Add(t.groupTag);
                if (t.groupTag == "kills_wep") weaponCategoryQuests++;

                picked.Add(new ActiveQuestEntry
                {
                    id = t.id,
                    title = t.title,
                    description = t.description,
                    frequency = QuestFrequency.Daily,
                    type = t.type,
                    target = t.target,
                    progress = 0,
                    xpReward = t.xpReward,
                    completed = false
                });
            }

            return picked;
        }

        private static List<ActiveQuestEntry> GenerateWeeklyQuests(string key)
        {
            var indices = new List<int>(WeeklyPool.Length);
            for (int i = 0; i < WeeklyPool.Length; i++) indices.Add(i);

            var rng = new System.Random(StableHash("WEEKLY_" + key));
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }

            var picked = new List<ActiveQuestEntry>(WeeklyQuestCount);
            var usedGroups = new HashSet<string>();
            for (int i = 0; i < indices.Count && picked.Count < WeeklyQuestCount; i++)
            {
                var t = WeeklyPool[indices[i]];
                if (usedGroups.Contains(t.groupTag)) continue;
                usedGroups.Add(t.groupTag);

                picked.Add(new ActiveQuestEntry
                {
                    id = t.id,
                    title = t.title,
                    description = t.description,
                    frequency = QuestFrequency.Weekly,
                    type = t.type,
                    target = t.target,
                    progress = 0,
                    xpReward = t.xpReward,
                    completed = false
                });
            }

            return picked;
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<ProgressionSaveData>(json) ?? new ProgressionSaveData();
                }
                else
                {
                    _data = new ProgressionSaveData();
                }
            }
            catch
            {
                _data = new ProgressionSaveData();
            }

            if (_data.dailyQuests == null) _data.dailyQuests = new List<ActiveQuestEntry>();
            if (_data.weeklyQuests == null) _data.weeklyQuests = new List<ActiveQuestEntry>();
        }

        public static void Save()
        {
            if (_data == null) return;
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(_data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"ProgressionQuestSystem Save failed: {e.Message}");
            }
        }
    }
}
