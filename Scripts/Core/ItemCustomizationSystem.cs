using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class ItemCustomizationSaveData
    {
        public List<string> disabledWeaponIds = new List<string>();
        public List<int> disabledRarities = new List<int>();
    }

    public static class ItemCustomizationSystem
    {
        private static ItemCustomizationSaveData _data;
        private static readonly HashSet<string> _disabledWeaponSet = new HashSet<string>();
        private static readonly HashSet<int> _disabledRaritySet = new HashSet<int>();

        private static bool _hasMatchOverride;
        private static readonly HashSet<string> _overrideDisabledWeapons = new HashSet<string>();
        private static readonly HashSet<int> _overrideDisabledRarities = new HashSet<int>();

        private static string SavePath => Path.Combine(Application.persistentDataPath, "item_customization.json");

        public static ItemCustomizationSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        private static void EnsureLoaded()
        {
            if (_data == null) Load();
        }

        public static bool IsWeaponEnabled(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;
            EnsureLoaded();
            if (_hasMatchOverride)
                return !_overrideDisabledWeapons.Contains(weaponId);
            return !_disabledWeaponSet.Contains(weaponId);
        }

        public static bool IsWeaponEnabledLocal(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;
            EnsureLoaded();
            return !_disabledWeaponSet.Contains(weaponId);
        }

        public static bool IsRarityEnabled(ItemRarity rarity)
        {
            EnsureLoaded();
            if (_hasMatchOverride)
                return !_overrideDisabledRarities.Contains((int)rarity);
            return !_disabledRaritySet.Contains((int)rarity);
        }

        public static bool IsRarityEnabledLocal(ItemRarity rarity)
        {
            EnsureLoaded();
            return !_disabledRaritySet.Contains((int)rarity);
        }

        public static int CountEnabledRarities(bool localOnly = false)
        {
            EnsureLoaded();
            int count = 0;
            for (int i = 0; i <= (int)ItemRarity.Relic; i++)
            {
                bool en = localOnly ? IsRarityEnabledLocal((ItemRarity)i) : IsRarityEnabled((ItemRarity)i);
                if (en) count++;
            }
            return count;
        }

        public static int CountEnabledWeapons(List<WeaponDefinition> weapons, bool localOnly = false)
        {
            EnsureLoaded();
            if (weapons == null) return 0;
            int count = 0;
            for (int i = 0; i < weapons.Count; i++)
            {
                var w = weapons[i];
                if (w == null) continue;
                bool en = localOnly ? IsWeaponEnabledLocal(w.id) : IsWeaponEnabled(w.id);
                if (en) count++;
            }
            return count;
        }

        public static void SetWeaponEnabled(string weaponId, bool enabled)
        {
            if (string.IsNullOrEmpty(weaponId)) return;
            EnsureLoaded();
            if (enabled)
            {
                if (_disabledWeaponSet.Remove(weaponId))
                {
                    Data.disabledWeaponIds.RemoveAll(id => id == weaponId);
                    Save();
                }
            }
            else
            {
                if (_disabledWeaponSet.Add(weaponId))
                {
                    if (!Data.disabledWeaponIds.Contains(weaponId))
                        Data.disabledWeaponIds.Add(weaponId);
                    Save();
                }
            }
        }

        public static bool ToggleWeapon(string weaponId)
        {
            bool next = !IsWeaponEnabledLocal(weaponId);
            SetWeaponEnabled(weaponId, next);
            return next;
        }

        public static bool SetRarityEnabled(ItemRarity rarity, bool enabled)
        {
            EnsureLoaded();
            int r = (int)rarity;
            if (enabled)
            {
                if (_disabledRaritySet.Remove(r))
                {
                    Data.disabledRarities.RemoveAll(x => x == r);
                    Save();
                }
                return true;
            }

            // Guarantee at least 1 non-Relic rarity remains active so standard weapons always have a non-Relic rarity
            if (rarity != ItemRarity.Relic)
            {
                int enabledStandard = 0;
                for (int i = 0; i < (int)ItemRarity.Relic; i++)
                {
                    if (IsRarityEnabledLocal((ItemRarity)i)) enabledStandard++;
                }
                if (enabledStandard <= 1 && !_disabledRaritySet.Contains(r))
                    return false;
            }

            if (_disabledRaritySet.Add(r))
            {
                if (!Data.disabledRarities.Contains(r))
                    Data.disabledRarities.Add(r);
                Save();
            }
            return true;
        }

        public static bool ToggleRarity(ItemRarity rarity)
        {
            bool next = !IsRarityEnabledLocal(rarity);
            return SetRarityEnabled(rarity, next);
        }

        public static void SetAllWeaponsEnabled(List<WeaponDefinition> weapons, bool enabled)
        {
            EnsureLoaded();
            _disabledWeaponSet.Clear();
            Data.disabledWeaponIds.Clear();
            if (!enabled && weapons != null)
            {
                for (int i = 0; i < weapons.Count; i++)
                {
                    var w = weapons[i];
                    if (w == null || string.IsNullOrEmpty(w.id)) continue;
                    if (_disabledWeaponSet.Add(w.id))
                        Data.disabledWeaponIds.Add(w.id);
                }
            }
            Save();
        }

        public static void EnableAllRarities()
        {
            EnsureLoaded();
            _disabledRaritySet.Clear();
            Data.disabledRarities.Clear();
            Save();
        }

        public static void ResetAll(List<WeaponDefinition> weapons)
        {
            EnsureLoaded();
            _disabledWeaponSet.Clear();
            Data.disabledWeaponIds.Clear();
            _disabledRaritySet.Clear();
            Data.disabledRarities.Clear();
            Save();
        }

        public static ItemRarity GetLowestEnabledRarity(bool includeRelic = false)
        {
            int max = includeRelic ? (int)ItemRarity.Relic : (int)ItemRarity.Legendary;
            for (int i = 0; i <= max; i++)
            {
                ItemRarity r = (ItemRarity)i;
                if (IsRarityEnabled(r)) return r;
            }
            return ItemRarity.Common;
        }

        public static ItemRarity GetHighestEnabledRarity(bool includeRelic = false)
        {
            int start = includeRelic ? (int)ItemRarity.Relic : (int)ItemRarity.Legendary;
            for (int i = start; i >= 0; i--)
            {
                ItemRarity r = (ItemRarity)i;
                if (IsRarityEnabled(r)) return r;
            }
            return ItemRarity.Legendary;
        }

        public static ItemRarity ClampOrFallbackRarity(ItemRarity preferred, bool highTierFallback = false)
        {
            if (preferred == ItemRarity.Relic) preferred = ItemRarity.Legendary;
            if (IsRarityEnabled(preferred)) return preferred;
            return highTierFallback ? GetHighestEnabledRarity(includeRelic: false) : GetLowestEnabledRarity(includeRelic: false);
        }

        public static void GetLocalMasks(List<WeaponDefinition> weapons, out ulong disabledLo, out ulong disabledHi, out byte disabledRarityMask)
        {
            EnsureLoaded();
            disabledLo = 0;
            disabledHi = 0;
            disabledRarityMask = 0;

            if (weapons != null)
            {
                int max = Mathf.Min(weapons.Count, 128);
                for (int i = 0; i < max; i++)
                {
                    var w = weapons[i];
                    if (w == null || string.IsNullOrEmpty(w.id)) continue;
                    if (_disabledWeaponSet.Contains(w.id))
                    {
                        if (i < 64) disabledLo |= (1UL << i);
                        else disabledHi |= (1UL << (i - 64));
                    }
                }
            }

            for (int i = 0; i <= (int)ItemRarity.Relic; i++)
            {
                if (_disabledRaritySet.Contains(i))
                    disabledRarityMask |= (byte)(1 << i);
            }
        }

        public static void ApplyMatchOverrideFromMasks(List<WeaponDefinition> weapons, ulong disabledLo, ulong disabledHi, byte disabledRarityMask)
        {
            EnsureLoaded();
            _overrideDisabledWeapons.Clear();
            _overrideDisabledRarities.Clear();

            if (weapons != null)
            {
                int max = Mathf.Min(weapons.Count, 128);
                for (int i = 0; i < max; i++)
                {
                    var w = weapons[i];
                    if (w == null || string.IsNullOrEmpty(w.id)) continue;
                    bool disabled = i < 64 ? ((disabledLo & (1UL << i)) != 0) : ((disabledHi & (1UL << (i - 64))) != 0);
                    if (disabled) _overrideDisabledWeapons.Add(w.id);
                }
            }

            int enabledCount = 0;
            for (int i = 0; i <= (int)ItemRarity.Relic; i++)
            {
                if ((disabledRarityMask & (1 << i)) != 0)
                    _overrideDisabledRarities.Add(i);
                else
                    enabledCount++;
            }
            if (enabledCount == 0) _overrideDisabledRarities.Clear();

            _hasMatchOverride = true;
        }

        public static void ClearMatchOverride()
        {
            _hasMatchOverride = false;
            _overrideDisabledWeapons.Clear();
            _overrideDisabledRarities.Clear();
        }

        public static string GetCategoryGermanName(WeaponCategory cat)
        {
            return cat switch
            {
                WeaponCategory.Pistol => "Pistolen",
                WeaponCategory.HeavyPistol => "Schwere Pistolen",
                WeaponCategory.AutoPistol => "Autopistolen",
                WeaponCategory.SMG => "Maschinenpistolen",
                WeaponCategory.AssaultRifle => "Sturmgewehre",
                WeaponCategory.LMG => "MGs",
                WeaponCategory.Minigun => "Miniguns",
                WeaponCategory.SingleShotRifle => "Einzelschuss",
                WeaponCategory.DMR => "DMRs",
                WeaponCategory.SniperRifle => "Scharfschützen",
                WeaponCategory.Shotgun => "Schrotflinten",
                WeaponCategory.GrenadeLauncher => "Granatenwerfer",
                WeaponCategory.Melee => "Nahkampf",
                WeaponCategory.RocketLauncher => "Raketenwerfer",
                WeaponCategory.Flamethrower => "Flammenwerfer",
                WeaponCategory.Grenade => "Granaten",
                WeaponCategory.Placeable => "Platzierbar",
                WeaponCategory.HandShield => "Schilde",
                _ => cat.ToString()
            };
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<ItemCustomizationSaveData>(json) ?? new ItemCustomizationSaveData();
                }
                else
                {
                    _data = new ItemCustomizationSaveData();
                }
            }
            catch
            {
                _data = new ItemCustomizationSaveData();
            }

            if (_data.disabledWeaponIds == null) _data.disabledWeaponIds = new List<string>();
            if (_data.disabledRarities == null) _data.disabledRarities = new List<int>();

            _disabledWeaponSet.Clear();
            for (int i = 0; i < _data.disabledWeaponIds.Count; i++)
            {
                string id = _data.disabledWeaponIds[i];
                if (!string.IsNullOrEmpty(id)) _disabledWeaponSet.Add(id);
            }

            _disabledRaritySet.Clear();
            for (int i = 0; i < _data.disabledRarities.Count; i++)
            {
                int r = _data.disabledRarities[i];
                if (r >= 0 && r <= (int)ItemRarity.Relic) _disabledRaritySet.Add(r);
            }

            // Ensure at least 1 non-Relic rarity stays enabled
            int stdEnabled = 0;
            for (int i = 0; i < (int)ItemRarity.Relic; i++)
            {
                if (!_disabledRaritySet.Contains(i)) stdEnabled++;
            }
            if (stdEnabled == 0)
            {
                _disabledRaritySet.Remove((int)ItemRarity.Common);
                _data.disabledRarities.RemoveAll(x => x == (int)ItemRarity.Common);
            }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"ItemCustomizationSystem Save failed: {e.Message}");
            }
        }
    }
}
