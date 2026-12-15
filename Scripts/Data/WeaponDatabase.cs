using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    [CreateAssetMenu(fileName = "CircleRoyaleDatabase", menuName = "Circle Royale/Weapon & Heal Database")]
    public class WeaponDatabase : ScriptableObject
    {
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();
        public List<HealItemDefinition> healItems = new List<HealItemDefinition>();

        private Dictionary<string, WeaponDefinition> _weaponMap;
        private Dictionary<string, HealItemDefinition> _healMap;

        private static WeaponDatabase _runtimeInstance;

        public static WeaponDatabase Instance
        {
            get
            {
                if (_runtimeInstance == null)
                {
                    _runtimeInstance = Resources.Load<WeaponDatabase>("Data/CircleRoyaleDatabase");
                    if (_runtimeInstance == null)
                    {
                        _runtimeInstance = CreateInstance<WeaponDatabase>();
                        _runtimeInstance.PopulateDefaults();
                    }
                    _runtimeInstance.RebuildLookup();
                }
                return _runtimeInstance;
            }
        }

        public void RebuildLookup()
        {
            _weaponMap = new Dictionary<string, WeaponDefinition>();
            foreach (var w in weapons)
            {
                if (!string.IsNullOrEmpty(w.id))
                    _weaponMap[w.id] = w;
            }

            _healMap = new Dictionary<string, HealItemDefinition>();
            foreach (var h in healItems)
            {
                if (!string.IsNullOrEmpty(h.id))
                    _healMap[h.id] = h;
            }
        }

        public WeaponDefinition GetWeapon(string id)
        {
            if (_weaponMap == null) RebuildLookup();
            return id != null && _weaponMap.TryGetValue(id, out var w) ? w : null;
        }

        public int GetWeaponIndex(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i] != null && weapons[i].id == id) return i;
            }
            return -1;
        }

        public WeaponDefinition GetWeaponByIndex(int index)
        {
            return index >= 0 && index < weapons.Count ? weapons[index] : null;
        }

        public HealItemDefinition GetHeal(string id)
        {
            if (_healMap == null) RebuildLookup();
            return id != null && _healMap.TryGetValue(id, out var h) ? h : null;
        }

        public int GetHealIndex(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < healItems.Count; i++)
            {
                if (healItems[i] != null && healItems[i].id == id) return i;
            }
            return -1;
        }

        public HealItemDefinition GetHealByIndex(int index)
        {
            return index >= 0 && index < healItems.Count ? healItems[index] : null;
        }

        public WeaponDefinition GetRandomWeapon(bool allowHighTier = true, bool allowMelee = true)
        {
            if (weapons.Count == 0) PopulateDefaults();
            WeaponDefinition Pick(bool checkHighTier, bool checkMelee, bool includeRelics)
            {
                float total = 0f;
                foreach (var w in weapons)
                {
                    if (w == null || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                    if (!includeRelics && w.isRelic) continue;
                    if (w.isRelic && IsRelicWeaponInMatch(w.id)) continue;
                    if (!checkMelee && w.category == WeaponCategory.Melee) continue;
                    if (!checkHighTier && (w.category == WeaponCategory.Minigun || w.category == WeaponCategory.RocketLauncher || w.category == WeaponCategory.SniperRifle || w.category == WeaponCategory.Flamethrower))
                        continue;
                    total += Mathf.Max(0.05f, w.dropWeight);
                }
                if (total <= 0f) return null;

                float roll = Random.Range(0f, total);
                float acc = 0f;
                WeaponDefinition lastMatch = null;
                foreach (var w in weapons)
                {
                    if (w == null || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                    if (!includeRelics && w.isRelic) continue;
                    if (w.isRelic && IsRelicWeaponInMatch(w.id)) continue;
                    if (!checkMelee && w.category == WeaponCategory.Melee) continue;
                    if (!checkHighTier && (w.category == WeaponCategory.Minigun || w.category == WeaponCategory.RocketLauncher || w.category == WeaponCategory.SniperRifle || w.category == WeaponCategory.Flamethrower))
                        continue;
                    lastMatch = w;
                    acc += Mathf.Max(0.05f, w.dropWeight);
                    if (roll <= acc) return w;
                }
                return lastMatch;
            }

            var picked = Pick(allowHighTier, allowMelee, includeRelics: false);
            if (picked == null && !allowHighTier) picked = Pick(true, allowMelee, includeRelics: false);
            if (picked == null && !allowMelee) picked = Pick(true, true, includeRelics: false);
            if (picked == null && ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Relic))
                picked = Pick(true, true, includeRelics: true);
            return picked;
        }

        private static readonly HashSet<string> _networkSyncedRelics = new HashSet<string>();
        private static readonly HashSet<string> _networkSyncedHeldRelics = new HashSet<string>();

        public static void ClearSyncedMatchRelics()
        {
            _networkSyncedRelics.Clear();
            _networkSyncedHeldRelics.Clear();
        }

        public static void RegisterSyncedMatchRelic(string weaponId, bool heldByCombatant = false)
        {
            if (string.IsNullOrEmpty(weaponId)) return;
            _networkSyncedRelics.Add(weaponId);
            if (heldByCombatant) _networkSyncedHeldRelics.Add(weaponId);
        }

        public static void UnregisterSyncedMatchRelic(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return;
            _networkSyncedRelics.Remove(weaponId);
            _networkSyncedHeldRelics.Remove(weaponId);
        }

        public static void SetSyncedMatchRelics(IEnumerable<string> allRelics, IEnumerable<string> heldRelics)
        {
            _networkSyncedRelics.Clear();
            _networkSyncedHeldRelics.Clear();
            if (allRelics != null)
            {
                foreach (var id in allRelics)
                {
                    if (!string.IsNullOrEmpty(id)) _networkSyncedRelics.Add(id);
                }
            }
            if (heldRelics != null)
            {
                foreach (var id in heldRelics)
                {
                    if (!string.IsNullOrEmpty(id)) _networkSyncedHeldRelics.Add(id);
                }
            }
        }

        public bool IsRelicWeaponInMatch(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;
            if (_networkSyncedRelics.Contains(weaponId)) return true;

            if (GameManager.Instance != null)
            {
                var all = GameManager.Instance.AllCombatants;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    if (c == null || !c.IsAlive) continue;
                    if (!string.IsNullOrEmpty(c.LastRemoteWeaponId) && c.LastRemoteWeaponId == weaponId)
                        return true;
                    if (c.Inventory == null) continue;
                    var slots = c.Inventory.slots;
                    if (slots == null) continue;
                    for (int s = 0; s < slots.Length; s++)
                    {
                        var sl = slots[s];
                        if (sl != null && !sl.IsEmpty && sl.itemType == SlotItemType.Weapon && sl.itemId == weaponId)
                            return true;
                    }
                }
            }

            var pickups = PickupItem.ActivePickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                var p = pickups[i];
                if (p == null) continue;
                if (p.kind == PickupKind.Weapon && p.itemId == weaponId)
                    return true;
            }
            return false;
        }

        public bool IsRelicHeldByOtherCombatant(string weaponId, CharacterEntity excludeCombatant)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;
            bool callerHolds = false;
            if (excludeCombatant != null && excludeCombatant.Inventory != null && excludeCombatant.Inventory.slots != null)
            {
                var slots = excludeCombatant.Inventory.slots;
                for (int s = 0; s < slots.Length; s++)
                {
                    if (slots[s] != null && !slots[s].IsEmpty && slots[s].itemType == SlotItemType.Weapon && slots[s].itemId == weaponId)
                    {
                        callerHolds = true;
                        break;
                    }
                }
            }
            if (callerHolds) return true;
            if (_networkSyncedHeldRelics.Contains(weaponId)) return true;

            if (GameManager.Instance != null)
            {
                var all = GameManager.Instance.AllCombatants;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    if (c == null || !c.IsAlive || c == excludeCombatant) continue;
                    if (!string.IsNullOrEmpty(c.LastRemoteWeaponId) && c.LastRemoteWeaponId == weaponId)
                        return true;
                    if (c.Inventory == null || c.Inventory.slots == null) continue;
                    var slots = c.Inventory.slots;
                    for (int s = 0; s < slots.Length; s++)
                    {
                        var sl = slots[s];
                        if (sl != null && !sl.IsEmpty && sl.itemType == SlotItemType.Weapon && sl.itemId == weaponId)
                            return true;
                    }
                }
            }
            return false;
        }

        public WeaponDefinition GetAvailableRelicWeapon(bool allowMelee = true)
        {
            if (weapons.Count == 0) PopulateDefaults();
            if (!ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Relic)) return null;
            float total = 0f;
            for (int i = 0; i < weapons.Count; i++)
            {
                var w = weapons[i];
                if (w == null || !w.isRelic || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                if (!allowMelee && w.category == WeaponCategory.Melee) continue;
                if (IsRelicWeaponInMatch(w.id)) continue;
                total += Mathf.Max(0.05f, w.dropWeight);
            }
            if (total <= 0f) return null;

            float roll = Random.Range(0f, total);
            float acc = 0f;
            WeaponDefinition last = null;
            for (int i = 0; i < weapons.Count; i++)
            {
                var w = weapons[i];
                if (w == null || !w.isRelic || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                if (!allowMelee && w.category == WeaponCategory.Melee) continue;
                if (IsRelicWeaponInMatch(w.id)) continue;
                last = w;
                acc += Mathf.Max(0.05f, w.dropWeight);
                if (roll <= acc) return w;
            }
            return last;
        }

        public bool RollLootWeaponAndRarity(bool isChest, bool isSupplyDrop, bool allowHighTier, bool allowMelee, out WeaponDefinition weapon, out ItemRarity rarity)
        {
            rarity = isSupplyDrop ? RollHighTierRarity(allowRelic: true) : RollRarity(isChest, allowRelic: true);
            if (rarity == ItemRarity.Relic)
            {
                weapon = GetAvailableRelicWeapon(allowMelee);
                if (weapon != null) return true;
                // All unique relics already present in this match (or disabled): reroll standard tier
                rarity = isSupplyDrop ? RollHighTierRarity(allowRelic: false) : RollRarity(isChest, allowRelic: false);
            }

            weapon = GetRandomWeapon(allowHighTier, allowMelee);
            if (weapon != null)
            {
                if (weapon.isRelic)
                    rarity = ItemRarity.Relic;
                else if (rarity == ItemRarity.Relic)
                    rarity = isSupplyDrop ? RollHighTierRarity(allowRelic: false) : RollRarity(isChest, allowRelic: false);
            }
            return weapon != null;
        }

        public WeaponDefinition GetRandomFfaStarterWeapon()
        {
            if (weapons.Count == 0) PopulateDefaults();
            float total = 0f;
            foreach (var w in weapons)
            {
                if (w == null || w.isRelic || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                if (w.category == WeaponCategory.Melee || w.category == WeaponCategory.Grenade || w.category == WeaponCategory.Placeable || w.category == WeaponCategory.HandShield)
                    continue;
                total += Mathf.Max(0.05f, w.dropWeight);
            }
            if (total <= 0f) return GetRandomWeapon(allowHighTier: true, allowMelee: true);

            float roll = Random.Range(0f, total);
            float acc = 0f;
            WeaponDefinition lastMatch = null;
            foreach (var w in weapons)
            {
                if (w == null || w.isRelic || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                if (w.category == WeaponCategory.Melee || w.category == WeaponCategory.Grenade || w.category == WeaponCategory.Placeable || w.category == WeaponCategory.HandShield)
                    continue;
                lastMatch = w;
                acc += Mathf.Max(0.05f, w.dropWeight);
                if (roll <= acc) return w;
            }
            return lastMatch;
        }

        public HealItemDefinition GetRandomHeal()
        {
            if (healItems.Count == 0) PopulateDefaults();
            float total = 0f;
            foreach (var h in healItems) total += Mathf.Max(0.05f, h.dropWeight);
            float roll = Random.Range(0f, total);
            float acc = 0f;
            foreach (var h in healItems)
            {
                acc += Mathf.Max(0.05f, h.dropWeight);
                if (roll <= acc) return h;
            }
            return healItems[0];
        }

        private static readonly ItemRarity[] RarityOrderDesc =
        {
            ItemRarity.Relic,
            ItemRarity.Legendary,
            ItemRarity.Epic,
            ItemRarity.Mythic,
            ItemRarity.Special,
            ItemRarity.Rare,
            ItemRarity.Uncommon,
            ItemRarity.Common
        };

        private static readonly float[] ChestRarityWeights = { 0.012f, 0.048f, 0.080f, 0.118f, 0.176f, 0.218f, 0.225f, 0.123f };
        private static readonly float[] FloorRarityWeights = { 0.0015f, 0.0060f, 0.0150f, 0.0350f, 0.0750f, 0.1500f, 0.2700f, 0.4475f };

        public static ItemRarity RollRarity(bool isChest, bool allowRelic = true)
        {
            float[] weights = isChest ? ChestRarityWeights : FloorRarityWeights;
            float total = 0f;
            for (int i = 0; i < RarityOrderDesc.Length; i++)
            {
                if (!allowRelic && RarityOrderDesc[i] == ItemRarity.Relic) continue;
                if (ItemCustomizationSystem.IsRarityEnabled(RarityOrderDesc[i]))
                    total += weights[i];
            }
            if (total <= 0f)
                return ItemCustomizationSystem.GetLowestEnabledRarity(includeRelic: allowRelic);

            float r = Random.Range(0f, total);
            float acc = 0f;
            ItemRarity lastEnabled = ItemCustomizationSystem.GetLowestEnabledRarity(includeRelic: allowRelic);
            for (int i = 0; i < RarityOrderDesc.Length; i++)
            {
                if (!allowRelic && RarityOrderDesc[i] == ItemRarity.Relic) continue;
                if (!ItemCustomizationSystem.IsRarityEnabled(RarityOrderDesc[i])) continue;
                lastEnabled = RarityOrderDesc[i];
                acc += weights[i];
                if (r <= acc) return RarityOrderDesc[i];
            }
            return lastEnabled;
        }

        public static ItemRarity RollHighTierRarity(bool allowRelic = true)
        {
            bool rel = allowRelic && ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Relic);
            bool leg = ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Legendary);
            bool epi = ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Epic);
            if (rel && Random.value < (leg || epi ? 0.12f : 1f))
                return ItemRarity.Relic;
            if (leg && epi) return Random.value < 0.45f ? ItemRarity.Legendary : ItemRarity.Epic;
            if (leg) return ItemRarity.Legendary;
            if (epi) return ItemRarity.Epic;
            return ItemCustomizationSystem.GetHighestEnabledRarity(includeRelic: allowRelic);
        }

        public static ItemRarity RollPreferredRarity(ItemRarity primary, float primaryChance, ItemRarity secondary, bool fallbackChest)
        {
            bool enA = ItemCustomizationSystem.IsRarityEnabled(primary);
            bool enB = ItemCustomizationSystem.IsRarityEnabled(secondary);
            if (enA && enB) return Random.value < primaryChance ? primary : secondary;
            if (enA) return primary;
            if (enB) return secondary;
            return RollRarity(fallbackChest, allowRelic: false);
        }

        [ContextMenu("Populate Balanced Default Weapons & Heals")]
        public void PopulateDefaults()
        {
            weapons.Clear();
            healItems.Clear();

            // 1. Pistolen
            weapons.Add(new WeaponDefinition
            {
                id = "pistol_p9", displayName = "P9 Tactical", category = WeaponCategory.Pistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Light,
                baseDamage = 13f, fireRate = 6.2f, magazineSize = 15, reloadTime = 1.25f,
                projectileSpeed = 38f, range = 20f, spreadDegrees = 2.6f, moveSpeedMultiplier = 1.04f,
                noiseRadius = 20f, botPreferredMinRange = 2f, botPreferredMaxRange = 14f, dropWeight = 1.4f,
                bodyColor = new Color(0.28f, 0.30f, 0.34f), barrelLength = 0.45f, barrelWidth = 0.11f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "pistol_whisper", displayName = "Whisper .22 (Schallgedämpft)", category = WeaponCategory.Pistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Light,
                baseDamage = 11.5f, fireRate = 6.8f, magazineSize = 12, reloadTime = 1.15f,
                projectileSpeed = 40f, range = 21f, spreadDegrees = 1.8f, moveSpeedMultiplier = 1.05f,
                noiseRadius = 8f, botPreferredMinRange = 2f, botPreferredMaxRange = 15f, dropWeight = 1.0f,
                bodyColor = new Color(0.18f, 0.20f, 0.22f), barrelLength = 0.56f, barrelWidth = 0.10f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "pistol_smart", displayName = "Smart-Link PK-9", category = WeaponCategory.Pistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Light,
                specialEffect = WeaponSpecialEffect.Homing, specialPower = 1f,
                baseDamage = 12.0f, fireRate = 5.4f, magazineSize = 12, reloadTime = 1.35f,
                projectileSpeed = 32f, range = 22f, spreadDegrees = 4.0f, moveSpeedMultiplier = 1.05f,
                noiseRadius = 18f, botPreferredMinRange = 3f, botPreferredMaxRange = 16f, dropWeight = 0.72f,
                bodyColor = new Color(0.22f, 0.30f, 0.38f), accentColor = new Color(0.28f, 0.92f, 1.0f),
                barrelLength = 0.48f, barrelWidth = 0.12f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "pistol_akimbo", displayName = "Akimbo Dual-9mm", category = WeaponCategory.Pistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Light,
                baseDamage = 10.5f, pelletsPerShot = 2, fireRate = 5.0f, magazineSize = 18, reloadTime = 1.55f,
                projectileSpeed = 39f, range = 18.5f, spreadDegrees = 4.2f, knockbackForce = 0.8f,
                moveSpeedMultiplier = 1.05f, noiseRadius = 23f, botPreferredMinRange = 1.5f, botPreferredMaxRange = 13f, dropWeight = 0.90f,
                bodyColor = new Color(0.34f, 0.37f, 0.42f), barrelLength = 0.46f, barrelWidth = 0.14f
            });

            // 2. Schwere Pistolen
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_magnum", displayName = "Desert Magnum .50", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 31f, fireRate = 2.0f, magazineSize = 7, reloadTime = 1.75f,
                projectileSpeed = 48f, range = 26f, spreadDegrees = 2.2f, knockbackForce = 3.0f,
                moveSpeedMultiplier = 0.99f, noiseRadius = 32f, botPreferredMinRange = 4f, botPreferredMaxRange = 19f, dropWeight = 0.85f,
                bodyColor = new Color(0.72f, 0.74f, 0.78f), barrelLength = 0.55f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_revolver", displayName = "Iron Six-Shooter", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 28f, fireRate = 2.5f, magazineSize = 6, reloadTime = 1.6f,
                projectileSpeed = 45f, range = 24f, spreadDegrees = 2.0f, knockbackForce = 2.4f,
                moveSpeedMultiplier = 1.0f, noiseRadius = 29f, botPreferredMinRange = 3f, botPreferredMaxRange = 17f, dropWeight = 0.9f,
                bodyColor = new Color(0.45f, 0.35f, 0.26f), barrelLength = 0.52f, barrelWidth = 0.13f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_ricochet", displayName = "Querschläger .44", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                specialEffect = WeaponSpecialEffect.Ricochet, specialPower = 2f,
                baseDamage = 27f, fireRate = 2.3f, magazineSize = 6, reloadTime = 1.65f,
                projectileSpeed = 42f, range = 34f, spreadDegrees = 1.8f, knockbackForce = 2.5f,
                moveSpeedMultiplier = 1.0f, noiseRadius = 28f, botPreferredMinRange = 3f, botPreferredMaxRange = 18f, dropWeight = 0.68f,
                bodyColor = new Color(0.76f, 0.60f, 0.22f), accentColor = new Color(1.0f, 0.88f, 0.26f),
                barrelLength = 0.56f, barrelWidth = 0.13f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_plasma", displayName = "Helios Handkanone", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 1,
                baseDamage = 33f, fireRate = 1.75f, magazineSize = 5, reloadTime = 1.85f,
                projectileSpeed = 68f, range = 30f, spreadDegrees = 1.0f, knockbackForce = 3.6f,
                moveSpeedMultiplier = 0.98f, noiseRadius = 26f, botPreferredMinRange = 4f, botPreferredMaxRange = 22f, dropWeight = 0.52f,
                bodyColor = new Color(0.24f, 0.26f, 0.34f), accentColor = new Color(0.32f, 0.92f, 1.0f),
                barrelLength = 0.58f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_sniper", displayName = "Sniper-Revolver .454", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 48f, fireRate = 1.05f, magazineSize = 5, reloadTime = 2.15f,
                projectileSpeed = 74f, range = 42f, spreadDegrees = 0.32f, knockbackForce = 4.2f,
                moveSpeedMultiplier = 0.96f, noiseRadius = 35f, botPreferredMinRange = 10f, botPreferredMaxRange = 30f, dropWeight = 0.56f,
                bodyColor = new Color(0.30f, 0.33f, 0.38f), barrelLength = 0.78f, barrelWidth = 0.14f
            });

            // 3. Autopistolen
            weapons.Add(new WeaponDefinition
            {
                id = "apistol_g18", displayName = "G18 Auto-Pistol", category = WeaponCategory.AutoPistol,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                baseDamage = 8.0f, fireRate = 12.0f, magazineSize = 24, reloadTime = 1.35f,
                projectileSpeed = 36f, range = 16f, spreadDegrees = 6.2f, moveSpeedMultiplier = 1.03f,
                noiseRadius = 22f, botPreferredMinRange = 1.5f, botPreferredMaxRange = 11f, dropWeight = 1.15f,
                bodyColor = new Color(0.22f, 0.24f, 0.28f), barrelLength = 0.48f, barrelWidth = 0.12f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "apistol_viper", displayName = "Viper Burst-3", category = WeaponCategory.AutoPistol,
                fireMode = WeaponFireMode.Burst, ammoType = AmmoType.Light,
                baseDamage = 9.0f, fireRate = 3.6f, burstCount = 3, burstInterval = 0.055f,
                magazineSize = 21, reloadTime = 1.4f, projectileSpeed = 38f, range = 18f, spreadDegrees = 3.8f,
                moveSpeedMultiplier = 1.02f, noiseRadius = 21f, botPreferredMinRange = 2f, botPreferredMaxRange = 13f, dropWeight = 0.95f,
                bodyColor = new Color(0.28f, 0.34f, 0.30f), barrelLength = 0.50f, barrelWidth = 0.12f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "apistol_vampire", displayName = "Blutegel MP-7", category = WeaponCategory.AutoPistol,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                specialEffect = WeaponSpecialEffect.Lifesteal, specialPower = 0.24f,
                baseDamage = 7.5f, fireRate = 11.2f, magazineSize = 24, reloadTime = 1.4f,
                projectileSpeed = 37f, range = 17f, spreadDegrees = 5.4f, moveSpeedMultiplier = 1.04f,
                noiseRadius = 20f, botPreferredMinRange = 2f, botPreferredMaxRange = 12f, dropWeight = 0.65f,
                bodyColor = new Color(0.32f, 0.14f, 0.18f), accentColor = new Color(1.0f, 0.20f, 0.38f),
                barrelLength = 0.49f, barrelWidth = 0.12f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "apistol_volt", displayName = "Volt-Autopistole", category = WeaponCategory.AutoPistol,
                fireMode = WeaponFireMode.Burst, ammoType = AmmoType.Light,
                specialEffect = WeaponSpecialEffect.ChainLightning, specialPower = 1f,
                baseDamage = 8.8f, fireRate = 3.6f, burstCount = 3, burstInterval = 0.05f,
                magazineSize = 21, reloadTime = 1.45f, projectileSpeed = 42f, range = 19f, spreadDegrees = 3.5f,
                moveSpeedMultiplier = 1.02f, noiseRadius = 20f, botPreferredMinRange = 2f, botPreferredMaxRange = 14f, dropWeight = 0.65f,
                bodyColor = new Color(0.20f, 0.30f, 0.42f), accentColor = new Color(0.45f, 0.90f, 1.0f),
                barrelLength = 0.51f, barrelWidth = 0.12f
            });

            // 4. Maschinenpistolen (SMGs)
            weapons.Add(new WeaponDefinition
            {
                id = "smg_vector", displayName = "Vector-9 SMG", category = WeaponCategory.SMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                baseDamage = 8.5f, fireRate = 13.5f, magazineSize = 32, reloadTime = 1.6f,
                projectileSpeed = 40f, range = 18f, spreadDegrees = 4.8f, moveSpeedMultiplier = 1.01f,
                noiseRadius = 24f, botPreferredMinRange = 1.5f, botPreferredMaxRange = 13f, dropWeight = 1.25f,
                bodyColor = new Color(0.20f, 0.22f, 0.25f), barrelLength = 0.62f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "smg_mp45", displayName = "MP-45 Tactical", category = WeaponCategory.SMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                baseDamage = 10.5f, fireRate = 10.0f, magazineSize = 30, reloadTime = 1.55f,
                projectileSpeed = 42f, range = 20f, spreadDegrees = 3.8f, moveSpeedMultiplier = 1.00f,
                noiseRadius = 23f, botPreferredMinRange = 2f, botPreferredMaxRange = 15f, dropWeight = 1.25f,
                bodyColor = new Color(0.26f, 0.28f, 0.30f), barrelLength = 0.64f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "smg_plasma", displayName = "Hyperion Plasma-SMG", category = WeaponCategory.SMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                specialEffect = WeaponSpecialEffect.ChainLightning, specialPower = 1f,
                baseDamage = 9.0f, fireRate = 11.0f, magazineSize = 32, reloadTime = 1.65f,
                projectileSpeed = 45f, range = 20f, spreadDegrees = 4.2f, moveSpeedMultiplier = 1.01f,
                noiseRadius = 22f, botPreferredMinRange = 2f, botPreferredMaxRange = 15f, dropWeight = 0.62f,
                bodyColor = new Color(0.22f, 0.26f, 0.38f), accentColor = new Color(0.42f, 0.90f, 1.0f),
                barrelLength = 0.63f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "smg_cryo", displayName = "Frostbiss P90", category = WeaponCategory.SMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.32f,
                baseDamage = 7.8f, fireRate = 12.0f, magazineSize = 40, reloadTime = 1.80f,
                projectileSpeed = 41f, range = 19f, spreadDegrees = 4.5f, moveSpeedMultiplier = 1.01f,
                noiseRadius = 21f, botPreferredMinRange = 2f, botPreferredMaxRange = 14f, dropWeight = 0.65f,
                bodyColor = new Color(0.32f, 0.56f, 0.72f), accentColor = new Color(0.55f, 0.95f, 1.0f),
                barrelLength = 0.62f, barrelWidth = 0.16f
            });

            // 5. Sturmgewehre (Assault Rifles)
            weapons.Add(new WeaponDefinition
            {
                id = "ar_m4a1", displayName = "M4A1 Carbine", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 15.5f, fireRate = 7.8f, magazineSize = 30, reloadTime = 1.95f,
                projectileSpeed = 50f, range = 32f, spreadDegrees = 2.6f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 28f, botPreferredMinRange = 5f, botPreferredMaxRange = 25f, dropWeight = 1.35f,
                bodyColor = new Color(0.24f, 0.25f, 0.27f), barrelLength = 0.78f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "ar_ak74", displayName = "AK-74 Heavy", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 19.0f, fireRate = 6.2f, magazineSize = 30, reloadTime = 2.15f,
                projectileSpeed = 49f, range = 31f, spreadDegrees = 3.4f, moveSpeedMultiplier = 0.95f,
                noiseRadius = 31f, botPreferredMinRange = 5f, botPreferredMaxRange = 24f, dropWeight = 1.25f,
                bodyColor = new Color(0.46f, 0.29f, 0.17f), barrelLength = 0.80f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "ar_scar", displayName = "SCAR-L Precision", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 17.5f, fireRate = 7.0f, magazineSize = 30, reloadTime = 1.85f,
                projectileSpeed = 52f, range = 34f, spreadDegrees = 2.0f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 29f, botPreferredMinRange = 6f, botPreferredMaxRange = 27f, dropWeight = 0.95f,
                bodyColor = new Color(0.76f, 0.67f, 0.45f), barrelLength = 0.80f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "ar_pulse", displayName = "Puls-Gewehr X-12", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 1,
                baseDamage = 16.5f, fireRate = 6.8f, magazineSize = 28, reloadTime = 1.9f,
                projectileSpeed = 74f, range = 36f, spreadDegrees = 1.5f, moveSpeedMultiplier = 0.97f,
                noiseRadius = 25f, botPreferredMinRange = 6f, botPreferredMaxRange = 28f, dropWeight = 0.60f,
                bodyColor = new Color(0.24f, 0.30f, 0.38f), accentColor = new Color(0.28f, 0.95f, 1.0f),
                barrelLength = 0.82f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "ar_inferno", displayName = "Inferno-Sturmgewehr", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 7.5f,
                baseDamage = 15.0f, fireRate = 6.6f, magazineSize = 28, reloadTime = 2.0f,
                projectileSpeed = 50f, range = 32f, spreadDegrees = 2.7f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 29f, botPreferredMinRange = 5f, botPreferredMaxRange = 25f, dropWeight = 0.62f,
                bodyColor = new Color(0.42f, 0.18f, 0.14f), accentColor = new Color(1.0f, 0.48f, 0.12f),
                barrelLength = 0.80f, barrelWidth = 0.15f
            });

            // 6. MGs (LMGs)
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_m249", displayName = "M249 SAW", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 12.5f, fireRate = 9.4f, magazineSize = 100, reloadTime = 3.6f,
                projectileSpeed = 46f, range = 27f, spreadDegrees = 4.6f, structureDamageMultiplier = 1.5f,
                moveSpeedMultiplier = 0.84f, noiseRadius = 34f, botPreferredMinRange = 5f, botPreferredMaxRange = 21f, dropWeight = 0.65f,
                bodyColor = new Color(0.28f, 0.32f, 0.26f), barrelLength = 0.88f, barrelWidth = 0.19f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_rpk", displayName = "RPK Drum LMG", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 14.5f, fireRate = 7.5f, magazineSize = 75, reloadTime = 2.95f,
                projectileSpeed = 47f, range = 28f, spreadDegrees = 3.9f, structureDamageMultiplier = 1.4f,
                moveSpeedMultiplier = 0.87f, noiseRadius = 33f, botPreferredMinRange = 6f, botPreferredMaxRange = 22f, dropWeight = 0.70f,
                bodyColor = new Color(0.38f, 0.28f, 0.20f), barrelLength = 0.86f, barrelWidth = 0.17f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_negev", displayName = "Negev-750 Suppressor", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 10.5f, fireRate = 11.8f, magazineSize = 150, reloadTime = 4.1f,
                projectileSpeed = 46f, range = 26f, spreadDegrees = 5.1f, structureDamageMultiplier = 1.65f,
                moveSpeedMultiplier = 0.81f, noiseRadius = 36f, botPreferredMinRange = 5f, botPreferredMaxRange = 20f, dropWeight = 0.55f,
                bodyColor = new Color(0.24f, 0.27f, 0.24f), barrelLength = 0.90f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_pkp", displayName = "PKP Pecheneg Heavy", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 20.5f, fireRate = 5.4f, magazineSize = 80, reloadTime = 3.45f,
                projectileSpeed = 52f, range = 31f, spreadDegrees = 3.1f, structureDamageMultiplier = 1.6f, knockbackForce = 1.6f,
                moveSpeedMultiplier = 0.83f, noiseRadius = 35f, botPreferredMinRange = 7f, botPreferredMaxRange = 25f, dropWeight = 0.58f,
                bodyColor = new Color(0.30f, 0.29f, 0.25f), barrelLength = 0.92f, barrelWidth = 0.19f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_l86", displayName = "L86A2 Sturm-LMG", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 13.8f, fireRate = 8.4f, magazineSize = 50, reloadTime = 2.25f,
                projectileSpeed = 50f, range = 30f, spreadDegrees = 2.6f, structureDamageMultiplier = 1.25f,
                moveSpeedMultiplier = 0.91f, noiseRadius = 30f, botPreferredMinRange = 6f, botPreferredMaxRange = 24f, dropWeight = 0.68f,
                bodyColor = new Color(0.28f, 0.34f, 0.29f), barrelLength = 0.82f, barrelWidth = 0.16f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_mg42", displayName = "MG-42 Buzzsaw", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 8.8f, fireRate = 14.5f, magazineSize = 90, reloadTime = 3.4f,
                projectileSpeed = 48f, range = 25f, spreadDegrees = 4.9f, structureDamageMultiplier = 1.55f,
                moveSpeedMultiplier = 0.84f, noiseRadius = 37f, botPreferredMinRange = 4f, botPreferredMaxRange = 19f, dropWeight = 0.52f,
                bodyColor = new Color(0.22f, 0.23f, 0.26f), barrelLength = 0.91f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_tesla", displayName = "Donner-MG Mk.IV", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.ChainLightning, specialPower = 2f,
                baseDamage = 12.0f, fireRate = 8.0f, magazineSize = 80, reloadTime = 3.3f,
                projectileSpeed = 50f, range = 26f, spreadDegrees = 4.0f, structureDamageMultiplier = 1.5f,
                moveSpeedMultiplier = 0.85f, noiseRadius = 33f, botPreferredMinRange = 5f, botPreferredMaxRange = 21f, dropWeight = 0.42f,
                bodyColor = new Color(0.22f, 0.28f, 0.40f), accentColor = new Color(0.45f, 0.90f, 1.0f),
                barrelLength = 0.90f, barrelWidth = 0.19f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_saw", displayName = "Sägeblatt-Werfer", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.Ricochet, specialPower = 2f,
                baseDamage = 16.5f, fireRate = 5.4f, magazineSize = 50, reloadTime = 2.9f,
                projectileSpeed = 35f, range = 32f, spreadDegrees = 3.4f, structureDamageMultiplier = 2.2f,
                moveSpeedMultiplier = 0.86f, noiseRadius = 29f, botPreferredMinRange = 4f, botPreferredMaxRange = 20f, dropWeight = 0.40f,
                bodyColor = new Color(0.56f, 0.34f, 0.16f), accentColor = new Color(0.95f, 0.82f, 0.30f),
                barrelLength = 0.88f, barrelWidth = 0.21f
            });

            // 7. Miniguns
            weapons.Add(new WeaponDefinition
            {
                id = "minigun_vulcan", displayName = "Vulcan M134 Minigun", category = WeaponCategory.Minigun,
                fireMode = WeaponFireMode.SpinUpAuto, ammoType = AmmoType.Medium,
                baseDamage = 9.0f, fireRate = 18.0f, spinUpTime = 0.60f, magazineSize = 180, reloadTime = 4.2f,
                projectileSpeed = 45f, range = 24f, spreadDegrees = 6.2f, structureDamageMultiplier = 1.85f,
                moveSpeedMultiplier = 0.74f, noiseRadius = 38f, botPreferredMinRange = 4f, botPreferredMaxRange = 17f, dropWeight = 0.35f,
                bodyColor = new Color(0.18f, 0.20f, 0.23f), barrelLength = 0.94f, barrelWidth = 0.24f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "minigun_blizzard", displayName = "Blizzard-Gatling", category = WeaponCategory.Minigun,
                fireMode = WeaponFireMode.SpinUpAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.42f,
                baseDamage = 8.2f, fireRate = 16.5f, spinUpTime = 0.50f, magazineSize = 160, reloadTime = 3.9f,
                projectileSpeed = 46f, range = 24f, spreadDegrees = 5.4f, structureDamageMultiplier = 1.4f,
                moveSpeedMultiplier = 0.76f, noiseRadius = 34f, botPreferredMinRange = 4f, botPreferredMaxRange = 18f, dropWeight = 0.28f,
                bodyColor = new Color(0.28f, 0.54f, 0.76f), accentColor = new Color(0.58f, 0.96f, 1.0f),
                barrelLength = 0.94f, barrelWidth = 0.24f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "minigun_laser", displayName = "Aegis Laser-Gatling", category = WeaponCategory.Minigun,
                fireMode = WeaponFireMode.SpinUpAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 1,
                baseDamage = 8.4f, fireRate = 15.0f, spinUpTime = 0.42f, magazineSize = 150, reloadTime = 3.8f,
                projectileSpeed = 68f, range = 28f, spreadDegrees = 3.5f, structureDamageMultiplier = 1.9f,
                moveSpeedMultiplier = 0.76f, noiseRadius = 32f, botPreferredMinRange = 5f, botPreferredMaxRange = 21f, dropWeight = 0.24f,
                bodyColor = new Color(0.22f, 0.22f, 0.30f), accentColor = new Color(1.0f, 0.28f, 0.55f),
                barrelLength = 0.96f, barrelWidth = 0.24f
            });

            // 8. Einzelschussgewehre
            weapons.Add(new WeaponDefinition
            {
                id = "single_sks", displayName = "SKS Classic", category = WeaponCategory.SingleShotRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Medium,
                baseDamage = 26f, fireRate = 4.0f, magazineSize = 12, reloadTime = 1.9f,
                projectileSpeed = 55f, range = 35f, spreadDegrees = 1.4f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 29f, botPreferredMinRange = 8f, botPreferredMaxRange = 28f, dropWeight = 0.95f,
                bodyColor = new Color(0.50f, 0.33f, 0.20f), barrelLength = 0.84f, barrelWidth = 0.13f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "single_fal", displayName = "FAL Battle Rifle", category = WeaponCategory.SingleShotRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Medium,
                baseDamage = 29f, fireRate = 3.5f, magazineSize = 16, reloadTime = 2.1f,
                projectileSpeed = 56f, range = 36f, spreadDegrees = 1.6f, moveSpeedMultiplier = 0.95f,
                noiseRadius = 31f, botPreferredMinRange = 8f, botPreferredMaxRange = 29f, dropWeight = 0.85f,
                bodyColor = new Color(0.25f, 0.26f, 0.26f), barrelLength = 0.86f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "single_gauss", displayName = "Gauss-Karabiner", category = WeaponCategory.SingleShotRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 2,
                baseDamage = 32f, fireRate = 2.9f, magazineSize = 10, reloadTime = 2.0f,
                projectileSpeed = 84f, range = 40f, spreadDegrees = 0.8f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 29f, botPreferredMinRange = 9f, botPreferredMaxRange = 31f, dropWeight = 0.55f,
                bodyColor = new Color(0.22f, 0.32f, 0.42f), accentColor = new Color(0.32f, 0.94f, 1.0f),
                barrelLength = 0.88f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "single_bloodmoon", displayName = "Blutmond-Repetierer", category = WeaponCategory.SingleShotRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.Lifesteal, specialPower = 0.22f,
                baseDamage = 27f, fireRate = 3.6f, magazineSize = 12, reloadTime = 1.95f,
                projectileSpeed = 57f, range = 35f, spreadDegrees = 1.2f, moveSpeedMultiplier = 0.97f,
                noiseRadius = 27f, botPreferredMinRange = 8f, botPreferredMaxRange = 28f, dropWeight = 0.52f,
                bodyColor = new Color(0.38f, 0.14f, 0.18f), accentColor = new Color(0.96f, 0.22f, 0.36f),
                barrelLength = 0.85f, barrelWidth = 0.13f
            });

            // 9. DMRs
            weapons.Add(new WeaponDefinition
            {
                id = "dmr_mk14", displayName = "Mk14 EBR", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 33f, fireRate = 3.0f, magazineSize = 10, reloadTime = 2.2f,
                projectileSpeed = 62f, range = 40f, spreadDegrees = 0.9f, moveSpeedMultiplier = 0.93f,
                noiseRadius = 33f, botPreferredMinRange = 11f, botPreferredMaxRange = 30f, dropWeight = 0.70f,
                bodyColor = new Color(0.32f, 0.34f, 0.36f), barrelLength = 0.92f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "dmr_sr25", displayName = "SR-25 Recon", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 36f, fireRate = 2.5f, magazineSize = 10, reloadTime = 2.25f,
                projectileSpeed = 64f, range = 42f, spreadDegrees = 0.6f, moveSpeedMultiplier = 0.92f,
                noiseRadius = 16f, botPreferredMinRange = 12f, botPreferredMaxRange = 32f, dropWeight = 0.60f,
                bodyColor = new Color(0.22f, 0.25f, 0.22f), barrelLength = 0.96f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "dmr_glacier", displayName = "Gletscher-DMR", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.42f,
                baseDamage = 32f, fireRate = 2.8f, magazineSize = 10, reloadTime = 2.15f,
                projectileSpeed = 66f, range = 41f, spreadDegrees = 0.7f, moveSpeedMultiplier = 0.94f,
                noiseRadius = 26f, botPreferredMinRange = 11f, botPreferredMaxRange = 31f, dropWeight = 0.48f,
                bodyColor = new Color(0.30f, 0.56f, 0.74f), accentColor = new Color(0.55f, 0.96f, 1.0f),
                barrelLength = 0.94f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "dmr_stormcaller", displayName = "Stormcaller DMR", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                specialEffect = WeaponSpecialEffect.ChainLightning, specialPower = 2f,
                baseDamage = 31f, fireRate = 2.6f, magazineSize = 10, reloadTime = 2.2f,
                projectileSpeed = 68f, range = 40f, spreadDegrees = 0.8f, moveSpeedMultiplier = 0.93f,
                noiseRadius = 30f, botPreferredMinRange = 11f, botPreferredMaxRange = 30f, dropWeight = 0.44f,
                bodyColor = new Color(0.24f, 0.26f, 0.38f), accentColor = new Color(0.45f, 0.88f, 1.0f),
                barrelLength = 0.95f, barrelWidth = 0.14f
            });

            // 10. Scharfschützengewehre
            weapons.Add(new WeaponDefinition
            {
                id = "sniper_awp", displayName = "AWP Bolt-Action", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 64f, fireRate = 0.82f, magazineSize = 5, reloadTime = 2.7f,
                projectileSpeed = 76f, range = 52f, spreadDegrees = 0.2f, knockbackForce = 4.0f,
                moveSpeedMultiplier = 0.88f, noiseRadius = 40f, botPreferredMinRange = 15f, botPreferredMaxRange = 36f, dropWeight = 0.45f,
                bodyColor = new Color(0.25f, 0.42f, 0.26f), barrelLength = 1.06f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "sniper_barrett", displayName = "Barrett .50 Cal", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 76f, fireRate = 0.62f, magazineSize = 4, reloadTime = 3.2f,
                projectileSpeed = 82f, range = 56f, spreadDegrees = 0.15f, structureDamageMultiplier = 2.8f, knockbackForce = 5.5f,
                moveSpeedMultiplier = 0.82f, noiseRadius = 46f, botPreferredMinRange = 16f, botPreferredMaxRange = 38f, dropWeight = 0.30f,
                bodyColor = new Color(0.20f, 0.21f, 0.24f), barrelLength = 1.15f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "sniper_railgun", displayName = "Orbital-Railgun", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 3,
                baseDamage = 68f, fireRate = 0.72f, magazineSize = 4, reloadTime = 2.9f,
                projectileSpeed = 115f, range = 60f, spreadDegrees = 0.08f, structureDamageMultiplier = 3.2f, knockbackForce = 6.0f,
                moveSpeedMultiplier = 0.85f, noiseRadius = 42f, botPreferredMinRange = 16f, botPreferredMaxRange = 40f, dropWeight = 0.26f,
                bodyColor = new Color(0.22f, 0.28f, 0.38f), accentColor = new Color(0.24f, 0.96f, 1.0f),
                barrelLength = 1.18f, barrelWidth = 0.17f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "sniper_dragon", displayName = "Drachenzahn .50", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 8.5f,
                baseDamage = 58f, fireRate = 0.76f, magazineSize = 5, reloadTime = 2.75f,
                projectileSpeed = 78f, range = 52f, spreadDegrees = 0.25f, knockbackForce = 4.2f,
                moveSpeedMultiplier = 0.87f, noiseRadius = 40f, botPreferredMinRange = 15f, botPreferredMaxRange = 36f, dropWeight = 0.28f,
                bodyColor = new Color(0.46f, 0.18f, 0.14f), accentColor = new Color(1.0f, 0.50f, 0.12f),
                barrelLength = 1.08f, barrelWidth = 0.16f
            });

            // 10b. Schrotflinten (Shotguns)
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_pump", displayName = "Pull-Up Pumpgun", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 9.8f, pelletsPerShot = 9, fireRate = 1.05f, magazineSize = 6, reloadTime = 2.25f,
                projectileSpeed = 39f, range = 10.8f, spreadDegrees = 7.8f, knockbackForce = 3.4f,
                moveSpeedMultiplier = 0.96f, noiseRadius = 30f, botPreferredMinRange = 1f, botPreferredMaxRange = 7.8f, dropWeight = 1.15f,
                bodyColor = new Color(0.32f, 0.26f, 0.20f), barrelLength = 0.78f, barrelWidth = 0.17f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_tactical", displayName = "Taktik-Schrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 7.2f, pelletsPerShot = 8, fireRate = 1.85f, magazineSize = 8, reloadTime = 2.35f,
                projectileSpeed = 38f, range = 10.0f, spreadDegrees = 9.5f, knockbackForce = 2.3f,
                moveSpeedMultiplier = 0.98f, noiseRadius = 29f, botPreferredMinRange = 1f, botPreferredMaxRange = 7.2f, dropWeight = 1.15f,
                bodyColor = new Color(0.24f, 0.26f, 0.29f), barrelLength = 0.74f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_combat", displayName = "Einsatzschrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 7.0f, pelletsPerShot = 7, fireRate = 2.25f, magazineSize = 10, reloadTime = 2.30f,
                projectileSpeed = 44f, range = 14.5f, spreadDegrees = 4.4f, knockbackForce = 2.4f,
                moveSpeedMultiplier = 0.97f, noiseRadius = 30f, botPreferredMinRange = 1.5f, botPreferredMaxRange = 11.0f, dropWeight = 0.85f,
                bodyColor = new Color(0.19f, 0.22f, 0.24f), barrelLength = 0.86f, barrelWidth = 0.16f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_double", displayName = "Doppelläufige Schrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 8.8f, pelletsPerShot = 10, fireRate = 2.4f, magazineSize = 2, reloadTime = 2.15f,
                projectileSpeed = 36f, range = 8.0f, spreadDegrees = 12.0f, knockbackForce = 4.2f,
                moveSpeedMultiplier = 0.99f, noiseRadius = 33f, botPreferredMinRange = 0.8f, botPreferredMaxRange = 5.5f, dropWeight = 0.65f,
                bodyColor = new Color(0.48f, 0.30f, 0.18f), barrelLength = 0.68f, barrelWidth = 0.19f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_dragonsbreath", displayName = "Drachenatem-Flinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 7.5f,
                baseDamage = 7.4f, pelletsPerShot = 8, fireRate = 1.25f, magazineSize = 6, reloadTime = 2.4f,
                projectileSpeed = 35f, range = 10.0f, spreadDegrees = 10.5f, knockbackForce = 2.8f,
                moveSpeedMultiplier = 0.97f, noiseRadius = 31f, botPreferredMinRange = 1f, botPreferredMaxRange = 7.5f, dropWeight = 0.55f,
                bodyColor = new Color(0.48f, 0.20f, 0.14f), accentColor = new Color(1.0f, 0.48f, 0.10f),
                barrelLength = 0.76f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_flak", displayName = "Flak-Querschläger", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                specialEffect = WeaponSpecialEffect.Ricochet, specialPower = 2f,
                baseDamage = 8.2f, pelletsPerShot = 7, fireRate = 1.35f, magazineSize = 6, reloadTime = 2.35f,
                projectileSpeed = 39f, range = 15.0f, spreadDegrees = 9.5f, knockbackForce = 3.0f,
                moveSpeedMultiplier = 0.97f, noiseRadius = 31f, botPreferredMinRange = 1f, botPreferredMaxRange = 8.5f, dropWeight = 0.52f,
                bodyColor = new Color(0.50f, 0.44f, 0.22f), accentColor = new Color(1.0f, 0.88f, 0.30f),
                barrelLength = 0.76f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_drum", displayName = "Trommelschrotflinte (Auto)", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Shells,
                baseDamage = 4.6f, pelletsPerShot = 7, fireRate = 3.7f, magazineSize = 12, reloadTime = 2.65f,
                projectileSpeed = 38f, range = 11.5f, spreadDegrees = 6.8f, knockbackForce = 1.6f,
                moveSpeedMultiplier = 0.95f, noiseRadius = 31f, botPreferredMinRange = 1.0f, botPreferredMaxRange = 8.0f, dropWeight = 0.78f,
                bodyColor = new Color(0.20f, 0.22f, 0.25f), accentColor = new Color(0.95f, 0.42f, 0.22f),
                barrelLength = 0.72f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_heavy", displayName = "Schwere Schrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 10.8f, pelletsPerShot = 11, fireRate = 0.82f, magazineSize = 5, reloadTime = 2.75f,
                projectileSpeed = 37f, range = 8.2f, spreadDegrees = 8.5f, structureDamageMultiplier = 1.8f, knockbackForce = 5.2f,
                moveSpeedMultiplier = 0.92f, noiseRadius = 35f, botPreferredMinRange = 0.8f, botPreferredMaxRange = 5.5f, dropWeight = 0.52f,
                bodyColor = new Color(0.26f, 0.20f, 0.18f), barrelLength = 0.82f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_slug", displayName = "Slug-Schrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 58f, pelletsPerShot = 1, fireRate = 1.35f, magazineSize = 6, reloadTime = 2.35f,
                projectileSpeed = 62f, range = 28f, spreadDegrees = 0.65f, structureDamageMultiplier = 1.6f, knockbackForce = 4.6f,
                moveSpeedMultiplier = 0.96f, noiseRadius = 32f, botPreferredMinRange = 6f, botPreferredMaxRange = 22f, dropWeight = 0.62f,
                bodyColor = new Color(0.30f, 0.34f, 0.32f), barrelLength = 0.92f, barrelWidth = 0.16f
            });

            // 11. Granatenwerfer
            weapons.Add(new WeaponDefinition
            {
                id = "gl_thumper", displayName = "M79 Thumper", category = WeaponCategory.GrenadeLauncher,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Explosive,
                baseDamage = 55f, fireRate = 0.9f, magazineSize = 1, reloadTime = 2.0f,
                projectileSpeed = 20f, range = 20f, spreadDegrees = 2.0f, explosionRadius = 4.2f,
                fuseTime = 1.35f, grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.8f,
                knockbackForce = 6f, moveSpeedMultiplier = 0.92f, noiseRadius = 35f,
                botPreferredMinRange = 7f, botPreferredMaxRange = 18f, dropWeight = 0.45f,
                bodyColor = new Color(0.42f, 0.32f, 0.22f), barrelLength = 0.72f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "gl_mgl6", displayName = "MGL-6 Rotary", category = WeaponCategory.GrenadeLauncher,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Explosive,
                baseDamage = 44f, fireRate = 1.85f, magazineSize = 6, reloadTime = 3.4f,
                projectileSpeed = 21f, range = 21f, spreadDegrees = 3.2f, explosionRadius = 3.6f,
                fuseTime = 1.25f, grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.5f,
                knockbackForce = 5f, moveSpeedMultiplier = 0.88f, noiseRadius = 36f,
                botPreferredMinRange = 7f, botPreferredMaxRange = 19f, dropWeight = 0.32f,
                bodyColor = new Color(0.24f, 0.26f, 0.28f), barrelLength = 0.76f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "gl_cluster", displayName = "Streubomben-Werfer", category = WeaponCategory.GrenadeLauncher,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Explosive,
                specialEffect = WeaponSpecialEffect.ClusterBomb, specialPower = 4f,
                baseDamage = 40f, fireRate = 1.0f, magazineSize = 4, reloadTime = 3.1f,
                projectileSpeed = 20f, range = 20f, spreadDegrees = 2.5f, explosionRadius = 3.6f,
                fuseTime = 1.25f, grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.6f,
                knockbackForce = 5.5f, moveSpeedMultiplier = 0.89f, noiseRadius = 36f,
                botPreferredMinRange = 8f, botPreferredMaxRange = 19f, dropWeight = 0.28f,
                bodyColor = new Color(0.46f, 0.24f, 0.20f), accentColor = new Color(1.0f, 0.35f, 0.25f),
                barrelLength = 0.76f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "gl_napalm", displayName = "Napalm-Werfer", category = WeaponCategory.GrenadeLauncher,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Explosive,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 11f,
                baseDamage = 38f, fireRate = 1.15f, magazineSize = 4, reloadTime = 2.9f,
                projectileSpeed = 21f, range = 21f, spreadDegrees = 2.8f, explosionRadius = 4.2f,
                fuseTime = 1.15f, grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.2f,
                knockbackForce = 4.0f, moveSpeedMultiplier = 0.90f, noiseRadius = 35f,
                botPreferredMinRange = 7f, botPreferredMaxRange = 19f, dropWeight = 0.28f,
                bodyColor = new Color(0.52f, 0.24f, 0.14f), accentColor = new Color(1.0f, 0.56f, 0.12f),
                barrelLength = 0.75f, barrelWidth = 0.22f
            });

            // 12. Nahkampfwaffen
            weapons.Add(new WeaponDefinition
            {
                id = "melee_knife", displayName = "Kampfmesser", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                baseDamage = 25f, fireRate = 2.4f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.1f, meleeArcDegrees = 90f, knockbackForce = 2.5f,
                moveSpeedMultiplier = 1.12f, noiseRadius = 5f, botPreferredMinRange = 0.5f, botPreferredMaxRange = 2.0f, dropWeight = 0.85f,
                bodyColor = new Color(0.68f, 0.72f, 0.75f), barrelLength = 0.45f, barrelWidth = 0.10f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "melee_katana", displayName = "Taktik-Katana", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                baseDamage = 36f, fireRate = 1.8f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.75f, meleeArcDegrees = 115f, knockbackForce = 3.5f,
                moveSpeedMultiplier = 1.09f, noiseRadius = 6f, botPreferredMinRange = 0.5f, botPreferredMaxRange = 2.5f, dropWeight = 0.65f,
                bodyColor = new Color(0.82f, 0.86f, 0.90f), barrelLength = 0.85f, barrelWidth = 0.08f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "melee_hammer", displayName = "Vorschlaghammer", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                baseDamage = 48f, fireRate = 1.1f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.45f, meleeArcDegrees = 120f, structureDamageMultiplier = 4.0f, knockbackForce = 7.0f,
                moveSpeedMultiplier = 0.96f, noiseRadius = 9f, botPreferredMinRange = 0.5f, botPreferredMaxRange = 2.2f, dropWeight = 0.55f,
                bodyColor = new Color(0.45f, 0.35f, 0.25f), barrelLength = 0.78f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "melee_chainsaw", displayName = "Kettensäge", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.None,
                baseDamage = 13.5f, fireRate = 9.0f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.35f, meleeArcDegrees = 85f, structureDamageMultiplier = 4.8f, knockbackForce = 1.2f,
                moveSpeedMultiplier = 0.94f, noiseRadius = 22f, botPreferredMinRange = 0.4f, botPreferredMaxRange = 2.2f, dropWeight = 0.48f,
                bodyColor = new Color(0.88f, 0.34f, 0.10f), barrelLength = 0.86f, barrelWidth = 0.22f
            });

            // 13. Raketenwerfer (kein Splash-/Distanz-Dropoff, dafür fair balancierter Grundschaden)
            weapons.Add(new WeaponDefinition
            {
                id = "rl_rpg7", displayName = "RPG-7", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Explosive,
                baseDamage = 58f, fireRate = 0.72f, magazineSize = 1, reloadTime = 2.75f,
                projectileSpeed = 25f, range = 34f, spreadDegrees = 1.0f, explosionRadius = 4.5f,
                structureDamageMultiplier = 3.5f, knockbackForce = 7.5f,
                moveSpeedMultiplier = 0.86f, noiseRadius = 42f, botPreferredMinRange = 8f, botPreferredMaxRange = 24f, dropWeight = 0.35f,
                bodyColor = new Color(0.34f, 0.38f, 0.26f), barrelLength = 0.98f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "rl_at4", displayName = "AT4 High-Velocity", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Explosive,
                baseDamage = 54f, fireRate = 0.85f, magazineSize = 1, reloadTime = 2.35f,
                projectileSpeed = 34f, range = 38f, spreadDegrees = 0.6f, explosionRadius = 4.0f,
                structureDamageMultiplier = 3.2f, knockbackForce = 6.2f,
                moveSpeedMultiplier = 0.88f, noiseRadius = 40f, botPreferredMinRange = 9f, botPreferredMaxRange = 28f, dropWeight = 0.30f,
                bodyColor = new Color(0.28f, 0.34f, 0.24f), barrelLength = 0.96f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "rl_swarm", displayName = "Schwarm-Werfer", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Explosive,
                specialEffect = WeaponSpecialEffect.Homing, specialPower = 1f,
                baseDamage = 21f, pelletsPerShot = 3, fireRate = 0.68f, magazineSize = 3, reloadTime = 3.1f,
                projectileSpeed = 23f, range = 34f, spreadDegrees = 14.0f, explosionRadius = 2.9f,
                structureDamageMultiplier = 2.2f, knockbackForce = 3.8f,
                moveSpeedMultiplier = 0.86f, noiseRadius = 40f, botPreferredMinRange = 9f, botPreferredMaxRange = 26f, dropWeight = 0.24f,
                bodyColor = new Color(0.32f, 0.36f, 0.44f), accentColor = new Color(0.98f, 0.72f, 0.22f),
                barrelLength = 0.94f, barrelWidth = 0.24f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "rl_cryo", displayName = "Frostnova-Werfer", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Explosive,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.48f,
                baseDamage = 48f, fireRate = 0.78f, magazineSize = 1, reloadTime = 2.55f,
                projectileSpeed = 26f, range = 35f, spreadDegrees = 0.8f, explosionRadius = 5.0f,
                structureDamageMultiplier = 2.4f, knockbackForce = 5.0f,
                moveSpeedMultiplier = 0.87f, noiseRadius = 38f, botPreferredMinRange = 9f, botPreferredMaxRange = 25f, dropWeight = 0.24f,
                bodyColor = new Color(0.28f, 0.56f, 0.74f), accentColor = new Color(0.55f, 0.95f, 1.0f),
                barrelLength = 0.96f, barrelWidth = 0.21f
            });

            // 14. Flammenwerfer (Flamethrower Category!)
            weapons.Add(new WeaponDefinition
            {
                id = "flame_pyro", displayName = "Pyro-Flammenwerfer", category = WeaponCategory.Flamethrower,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.FlameStream, specialPower = 9.5f,
                baseDamage = 7.2f, fireRate = 15.0f, magazineSize = 75, reloadTime = 2.8f,
                projectileSpeed = 16.5f, range = 9.5f, spreadDegrees = 10.0f, structureDamageMultiplier = 1.9f,
                knockbackForce = 0.4f, moveSpeedMultiplier = 0.90f, noiseRadius = 24f,
                botPreferredMinRange = 1.5f, botPreferredMaxRange = 7.5f, dropWeight = 0.50f,
                bodyColor = new Color(0.32f, 0.34f, 0.36f), accentColor = new Color(1.0f, 0.58f, 0.14f),
                barrelLength = 0.90f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "flame_plasma", displayName = "Plasmabrenner X9", category = WeaponCategory.Flamethrower,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                specialEffect = WeaponSpecialEffect.FlameStream, specialPower = 11.0f,
                baseDamage = 7.6f, fireRate = 13.5f, magazineSize = 65, reloadTime = 2.7f,
                projectileSpeed = 20.5f, range = 12.2f, spreadDegrees = 6.5f, structureDamageMultiplier = 2.2f,
                knockbackForce = 0.6f, moveSpeedMultiplier = 0.91f, noiseRadius = 24f,
                botPreferredMinRange = 2.0f, botPreferredMaxRange = 10.0f, dropWeight = 0.34f,
                bodyColor = new Color(0.20f, 0.28f, 0.38f), accentColor = new Color(0.28f, 0.88f, 1.0f),
                barrelLength = 0.92f, barrelWidth = 0.20f
            });

            // 15. Granaten
            weapons.Add(new WeaponDefinition
            {
                id = "nade_frag", displayName = "Splittergranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                baseDamage = 62f, fireRate = 1.3f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 16f, range = 16f, explosionRadius = 4.6f, fuseTime = 1.9f,
                grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.8f,
                knockbackForce = 7.5f, maxStackCount = 4, moveSpeedMultiplier = 1.04f, noiseRadius = 35f,
                botPreferredMinRange = 6f, botPreferredMaxRange = 15f, dropWeight = 1.0f,
                bodyColor = new Color(0.28f, 0.40f, 0.26f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_smoke", displayName = "Rauchgranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.4f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 16f, range = 16f, explosionRadius = 5.5f, fuseTime = 1.2f,
                grenadeEffect = GrenadeEffectType.SmokeCloud, maxStackCount = 4, moveSpeedMultiplier = 1.05f, noiseRadius = 14f,
                botPreferredMinRange = 4f, botPreferredMaxRange = 14f, dropWeight = 0.75f,
                bodyColor = new Color(0.62f, 0.65f, 0.68f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_shock", displayName = "Schockwellengranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                baseDamage = 10f, fireRate = 1.4f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 17f, range = 16f, explosionRadius = 5.0f, fuseTime = 1.1f,
                grenadeEffect = GrenadeEffectType.ShockwavePush, selfDamageFactor = 0f, knockbackForce = 15.0f,
                maxStackCount = 3, moveSpeedMultiplier = 1.05f, noiseRadius = 26f,
                botPreferredMinRange = 3f, botPreferredMaxRange = 13f, dropWeight = 0.65f,
                bodyColor = new Color(0.28f, 0.65f, 0.92f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_molotov", displayName = "Molotow-Cocktail", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 14f,
                baseDamage = 18f, fireRate = 1.35f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 17f, range = 16f, explosionRadius = 4.5f, fuseTime = 0.95f,
                grenadeEffect = GrenadeEffectType.MolotovFire, structureDamageMultiplier = 1.8f,
                knockbackForce = 1.0f, maxStackCount = 3, moveSpeedMultiplier = 1.05f, noiseRadius = 24f,
                botPreferredMinRange = 5f, botPreferredMaxRange = 15f, dropWeight = 0.65f,
                bodyColor = new Color(0.95f, 0.45f, 0.14f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_cluster", displayName = "Cluster-Granate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                specialEffect = WeaponSpecialEffect.ClusterBomb, specialPower = 4f,
                baseDamage = 44f, fireRate = 1.25f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 16f, range = 16f, explosionRadius = 4.0f, fuseTime = 1.65f,
                grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.6f,
                knockbackForce = 6.5f, maxStackCount = 3, moveSpeedMultiplier = 1.03f, noiseRadius = 35f,
                botPreferredMinRange = 6f, botPreferredMaxRange = 15f, dropWeight = 0.48f,
                bodyColor = new Color(0.84f, 0.26f, 0.22f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_flash", displayName = "Blendgranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable, grenadeEffect = GrenadeEffectType.ShockwavePush,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.45f,
                baseDamage = 12f, fireRate = 1.4f, magazineSize = 1, maxStackCount = 3, reloadTime = 0.5f,
                projectileSpeed = 16f, range = 16f, fuseTime = 1.0f, explosionRadius = 5.2f, knockbackForce = 2.5f,
                noiseRadius = 26f, botPreferredMinRange = 3.5f, botPreferredMaxRange = 14f,
                bodyColor = new Color(0.92f, 0.94f, 0.98f), dropWeight = 0.48f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_emp", displayName = "EMP-Granate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable, grenadeEffect = GrenadeEffectType.FragExplosion,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.35f,
                baseDamage = 38f, fireRate = 1.3f, magazineSize = 1, maxStackCount = 3, reloadTime = 0.5f,
                projectileSpeed = 15f, range = 16f, fuseTime = 1.25f, explosionRadius = 5.0f, knockbackForce = 4.0f,
                structureDamageMultiplier = 2.5f, noiseRadius = 24f, botPreferredMinRange = 4f, botPreferredMaxRange = 14f,
                bodyColor = new Color(0.24f, 0.72f, 0.96f), dropWeight = 0.44f
            });

            weapons.Add(new WeaponDefinition
            {
                id = "nade_contact", displayName = "Kontaktgranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable, detonateOnImpact = true,
                baseDamage = 52f, fireRate = 1.45f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 19.5f, range = 17f, explosionRadius = 3.9f, fuseTime = 2.4f,
                grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.4f,
                knockbackForce = 6.8f, maxStackCount = 4, moveSpeedMultiplier = 1.04f, noiseRadius = 34f,
                botPreferredMinRange = 4.5f, botPreferredMaxRange = 15f, dropWeight = 0.85f,
                bodyColor = new Color(0.90f, 0.52f, 0.14f), accentColor = new Color(1.00f, 0.86f, 0.22f),
                barrelLength = 0.26f, barrelWidth = 0.22f
            });

            // 16. Platzierbare Objekte wie Schilde
            weapons.Add(new WeaponDefinition
            {
                id = "place_riotshield", displayName = "Klapp-Barriere", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.5f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.0f, placeableHP = 260f, placeableWidth = 2.6f, maxStackCount = 3,
                moveSpeedMultiplier = 1.0f, noiseRadius = 8f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.85f,
                bodyColor = new Color(0.20f, 0.50f, 0.82f), barrelLength = 0.34f, barrelWidth = 0.42f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "place_barricade", displayName = "Stahl-Barrikade", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.2f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.2f, placeableHP = 450f, placeableWidth = 3.4f, maxStackCount = 2,
                moveSpeedMultiplier = 0.97f, noiseRadius = 10f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.55f,
                bodyColor = new Color(0.45f, 0.48f, 0.52f), barrelLength = 0.34f, barrelWidth = 0.46f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "place_tesla", displayName = "Tesla-Spulen-Schild", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                specialEffect = WeaponSpecialEffect.ChainLightning,
                baseDamage = 10f, fireRate = 1.3f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.2f, placeableHP = 320f, placeableWidth = 2.8f, maxStackCount = 2,
                moveSpeedMultiplier = 0.98f, noiseRadius = 12f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.45f,
                bodyColor = new Color(0.20f, 0.34f, 0.56f), accentColor = new Color(0.45f, 0.94f, 1.0f),
                barrelLength = 0.34f, barrelWidth = 0.44f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "place_bunker", displayName = "Mini-Bunker", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.0f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.4f, placeableHP = 620f, placeableWidth = 4.2f, maxStackCount = 2,
                moveSpeedMultiplier = 0.95f, noiseRadius = 14f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.36f,
                bodyColor = new Color(0.32f, 0.36f, 0.30f), accentColor = new Color(0.64f, 0.68f, 0.54f),
                barrelLength = 0.42f, barrelWidth = 0.50f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "place_frostbarrier", displayName = "Kryo-Barriere", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.45f,
                baseDamage = 6f, fireRate = 1.3f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.2f, placeableHP = 360f, placeableWidth = 3.0f, maxStackCount = 2,
                moveSpeedMultiplier = 0.98f, noiseRadius = 11f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.40f,
                bodyColor = new Color(0.26f, 0.68f, 0.92f), accentColor = new Color(0.75f, 0.96f, 1.0f),
                barrelLength = 0.34f, barrelWidth = 0.44f
            });

            // 16b. Getragene Hand-Schilde mit prozentualer Haltbarkeit (normale Seltenheiten)
            weapons.Add(new WeaponDefinition
            {
                id = "shield_riot", displayName = "Einsatzschild", category = WeaponCategory.HandShield,
                fireMode = WeaponFireMode.ShieldBash, ammoType = AmmoType.None,
                usesDurability = true, shieldBlockArcDegrees = 136f, shieldDurabilityPool = 125f, shieldExplosionDamageMultiplier = 2.60f,
                baseDamage = 24f, fireRate = 1.65f, magazineSize = 100, reloadTime = 0.1f,
                range = 1.85f, meleeArcDegrees = 95f, structureDamageMultiplier = 1.6f, knockbackForce = 7.5f,
                moveSpeedMultiplier = 1.00f, noiseRadius = 10f, botPreferredMinRange = 1.2f, botPreferredMaxRange = 4.5f, dropWeight = 0.72f,
                bodyColor = new Color(0.18f, 0.44f, 0.78f), accentColor = new Color(0.56f, 0.88f, 1.0f),
                barrelLength = 0.36f, barrelWidth = 0.48f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shield_steelplate", displayName = "Stahlplatte", category = WeaponCategory.HandShield,
                fireMode = WeaponFireMode.ShieldBash, ammoType = AmmoType.None,
                usesDurability = true, shieldBlockArcDegrees = 152f, shieldDurabilityPool = 295f, shieldExplosionDamageMultiplier = 2.85f,
                baseDamage = 34f, fireRate = 1.05f, magazineSize = 100, reloadTime = 0.1f,
                range = 1.95f, meleeArcDegrees = 105f, structureDamageMultiplier = 2.4f, knockbackForce = 10.5f,
                moveSpeedMultiplier = 0.78f, noiseRadius = 12f, botPreferredMinRange = 1.2f, botPreferredMaxRange = 4.0f, dropWeight = 0.58f,
                bodyColor = new Color(0.38f, 0.42f, 0.48f), accentColor = new Color(0.95f, 0.76f, 0.22f),
                barrelLength = 0.40f, barrelWidth = 0.56f
            });

            // 17. Reliktwaffen (maximal 1 Exemplar pro Waffe gleichzeitig in jeder Runde, prozentualer Energieverbrauch 100% -> 0%)
            weapons.Add(new WeaponDefinition
            {
                id = "relic_sunsniper", displayName = "Helios-Sonnenlanze", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 6, specialPower = 10f,
                isRelic = true, pierceWalls = true, relicDrainPercent = 4.1f,
                relicTraitSummary = "Sonnenstrahl durchschlägt Wände, verbrennt Ziele & zerstört Deckung",
                baseDamage = 68f, fireRate = 0.64f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 118f, range = 52f, spreadDegrees = 0f, structureDamageMultiplier = 2.8f,
                knockbackForce = 4.8f, moveSpeedMultiplier = 0.94f, noiseRadius = 38f,
                botPreferredMinRange = 12f, botPreferredMaxRange = 48f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.56f, 0.08f), accentColor = new Color(1.00f, 0.90f, 0.24f),
                barrelLength = 1.24f, barrelWidth = 0.16f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_blackhole", displayName = "Singularitäts-Kern", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.GravityVortex, specialPower = 7.8f,
                isRelic = true, relicDrainPercent = 6.6f,
                relicTraitSummary = "Reißt Gebäude im Flug & beim Einschlag nieder; bildet 2.2s ein tödliches Gravitationsfeld",
                baseDamage = 52f, fireRate = 0.68f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 24f, range = 36f, spreadDegrees = 0f, explosionRadius = 6.5f,
                structureDamageMultiplier = 7.5f, knockbackForce = -5.5f, selfDamageFactor = 0.30f,
                moveSpeedMultiplier = 0.90f, noiseRadius = 38f, botPreferredMinRange = 9f, botPreferredMaxRange = 28f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.52f, 0.08f), accentColor = new Color(0.68f, 0.25f, 1.00f),
                barrelLength = 0.98f, barrelWidth = 0.24f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_chronoar", displayName = "Chrono-Pulsar", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.ChronoSurge, specialPower = 0.45f,
                isRelic = true, relicDrainPercent = 0.83f,
                relicTraitSummary = "Zwillings-Helixblitze: Chrono-Tempo-Boost & Zeit-Echo-Explosion alle 3 Treffer",
                baseDamage = 8.5f, pelletsPerShot = 2, fireRate = 7.8f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 56f, range = 32f, spreadDegrees = 0.6f, structureDamageMultiplier = 1.3f,
                knockbackForce = 0.8f, moveSpeedMultiplier = 1.07f, noiseRadius = 22f,
                botPreferredMinRange = 4f, botPreferredMaxRange = 26f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.58f, 0.10f), accentColor = new Color(1.00f, 0.90f, 0.24f),
                barrelLength = 0.80f, barrelWidth = 0.16f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_hydraprism", displayName = "Hydra-Prisma", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.Ricochet, specialPower = 4f,
                isRelic = true, relicDrainPercent = 2.8f,
                relicTraitSummary = "6 Prisma-Strahlen: 4x Abprall (+28% dmg/Abprall), Frost-Schock & Teilung am Hindernis",
                baseDamage = 14.5f, pelletsPerShot = 6, fireRate = 1.75f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 50f, range = 26f, spreadDegrees = 15f, structureDamageMultiplier = 2.4f,
                knockbackForce = 3.4f, moveSpeedMultiplier = 1.02f, noiseRadius = 28f,
                botPreferredMinRange = 1.5f, botPreferredMaxRange = 15f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.54f, 0.08f), accentColor = new Color(0.70f, 0.28f, 1.00f),
                barrelLength = 0.78f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_tempest", displayName = "Sturmkrone", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.ChainLightning, specialPower = 4f,
                isRelic = true, relicDrainPercent = 2.3f,
                relicTraitSummary = "Hochspannungs-Blitz mit Kettenblitz auf bis zu 4 Gegner + Schock-Verlangsamung",
                baseDamage = 32f, fireRate = 2.65f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 112f, range = 38f, spreadDegrees = 0.4f, structureDamageMultiplier = 1.6f,
                knockbackForce = 2.2f, moveSpeedMultiplier = 0.99f, noiseRadius = 28f,
                botPreferredMinRange = 7f, botPreferredMaxRange = 33f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.56f, 0.08f), accentColor = new Color(1.00f, 0.88f, 0.24f),
                barrelLength = 0.96f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_phoenixlmg", displayName = "Phönix-Schwinge", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 10f,
                isRelic = true, relicDrainPercent = 0.83f,
                relicTraitSummary = "Lenkbare Phönix-Flammenkugeln mit Brandfeldern & Lebens-/Schildraub",
                baseDamage = 13.5f, fireRate = 7.6f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 38f, range = 28f, spreadDegrees = 6.5f, structureDamageMultiplier = 1.6f,
                knockbackForce = 0.8f, moveSpeedMultiplier = 0.96f, noiseRadius = 29f,
                botPreferredMinRange = 4f, botPreferredMaxRange = 23f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.50f, 0.06f), accentColor = new Color(1.00f, 0.86f, 0.20f),
                barrelLength = 0.90f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_voidkatana", displayName = "Sonnenfinsternis-Klinge", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 4,
                isRelic = true, pierceWalls = true, relicDrainPercent = 2.65f,
                relicTraitSummary = "Phasen-Vorstoß, 160° Rundumschlag & 3 wanddurchdringende Mond-Sicheln mit Heilung",
                baseDamage = 40f, fireRate = 1.65f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 30f, range = 3.4f, meleeArcDegrees = 160f, structureDamageMultiplier = 3.2f,
                knockbackForce = 4.6f, moveSpeedMultiplier = 1.15f, noiseRadius = 10f,
                botPreferredMinRange = 0.6f, botPreferredMaxRange = 11.0f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.56f, 0.08f), accentColor = new Color(0.72f, 0.26f, 1.00f),
                barrelLength = 0.98f, barrelWidth = 0.12f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_siegebeam", displayName = "Koloss-Sonnenspalter", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.PiercingLaser, pierceCount = 10, specialPower = 9f,
                isRelic = true, pierceWalls = true, relicDrainPercent = 5.5f,
                relicTraitSummary = "3.4m breiter Plasmakanon-Strahl: vernichtet ganze Gebäude & versengt Gegner hindurch",
                baseDamage = 48f, fireRate = 1.15f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 120f, range = 28f, spreadDegrees = 0f, structureDamageMultiplier = 14f,
                knockbackForce = 6.5f, moveSpeedMultiplier = 0.89f, noiseRadius = 44f,
                botPreferredMinRange = 3f, botPreferredMaxRange = 25f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.52f, 0.06f), accentColor = new Color(0.76f, 0.28f, 1.00f),
                barrelLength = 1.18f, barrelWidth = 0.28f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_chakram", displayName = "Sonnenkranz-Bumerang", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.Lifesteal, specialPower = 0.20f,
                isRelic = true, relicDrainPercent = 3.2f,
                relicTraitSummary = "Durchschlagendes Sonnenrad: kehrt zum Träger zurück & gibt +4 Schild je Rückweg-Treffer",
                baseDamage = 42f, fireRate = 1.55f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 34f, range = 20f, spreadDegrees = 0f, structureDamageMultiplier = 3.0f,
                knockbackForce = 3.8f, moveSpeedMultiplier = 1.12f, noiseRadius = 20f,
                botPreferredMinRange = 2.5f, botPreferredMaxRange = 19f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.58f, 0.10f), accentColor = new Color(1.00f, 0.90f, 0.24f),
                barrelLength = 0.72f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_meteor", displayName = "Astral-Kometenstab", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.Burn, specialPower = 10f,
                isRelic = true, relicDrainPercent = 5.8f,
                relicTraitSummary = "Beschwört einen Himmelskometen über Wände auf das Ziel + 4 abprallende Splitter",
                baseDamage = 76f, fireRate = 0.85f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 30f, range = 28f, spreadDegrees = 0f, explosionRadius = 5.0f, structureDamageMultiplier = 6.5f,
                knockbackForce = 6.2f, moveSpeedMultiplier = 0.95f, noiseRadius = 40f,
                botPreferredMinRange = 6f, botPreferredMaxRange = 26f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.54f, 0.08f), accentColor = new Color(0.72f, 0.26f, 1.00f),
                barrelLength = 1.02f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "relic_nova", displayName = "Aegis-Sonnenpuls", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.None,
                specialEffect = WeaponSpecialEffect.FrostSlow, specialPower = 0.34f,
                isRelic = true, relicDrainPercent = 4.5f,
                relicTraitSummary = "360°-Schockwelle: löscht feindliche Kugeln/Raketen im Flug, +14 Schild & Tempo-Schub",
                baseDamage = 54f, fireRate = 1.15f, magazineSize = 100, reloadTime = 0.1f,
                projectileSpeed = 40f, range = 9.5f, spreadDegrees = 0f, explosionRadius = 9.5f, structureDamageMultiplier = 4.0f,
                knockbackForce = 10.5f, moveSpeedMultiplier = 1.08f, noiseRadius = 34f,
                botPreferredMinRange = 0.5f, botPreferredMaxRange = 8.5f, dropWeight = 1.0f,
                bodyColor = new Color(1.00f, 0.60f, 0.12f), accentColor = new Color(1.00f, 0.92f, 0.28f),
                barrelLength = 0.76f, barrelWidth = 0.24f
            });

            // Heal & Shield Items (100/100 system + temporary Overshield)
            healItems.Add(new HealItemDefinition
            {
                id = "heal_bandage", displayName = "Verband", healType = HealType.Bandage, rarity = ItemRarity.Common,
                healthRestore = 15f, shieldRestore = 0f, maxHealthCap = 75f, maxShieldCap = 0f,
                castTime = 1.5f, moveSpeedMultiplier = 0.68f, maxStackCount = 10, dropWeight = 1.7f,
                iconColor = new Color(0.94f, 0.94f, 0.92f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_minishield", displayName = "Mini-Schildkristall", healType = HealType.MiniShield, rarity = ItemRarity.Uncommon,
                healthRestore = 0f, shieldRestore = 25f, maxHealthCap = 100f, maxShieldCap = 50f,
                castTime = 1.5f, moveSpeedMultiplier = 0.68f, maxStackCount = 6, dropWeight = 1.6f,
                iconColor = new Color(1.0f, 0.36f, 0.78f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_chugsplash", displayName = "Kristall-Cluster", healType = HealType.ChugSplash, rarity = ItemRarity.Uncommon,
                healthRestore = 20f, shieldRestore = 20f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 0.95f, moveSpeedMultiplier = 0.85f, maxStackCount = 6, dropWeight = 1.2f,
                iconColor = new Color(0.98f, 0.42f, 0.84f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_medkit", displayName = "Medikit", healType = HealType.Medkit, rarity = ItemRarity.Rare,
                healthRestore = 100f, shieldRestore = 0f, maxHealthCap = 100f, maxShieldCap = 0f,
                castTime = 3.8f, moveSpeedMultiplier = 0.48f, maxStackCount = 3, dropWeight = 0.95f,
                iconColor = new Color(0.90f, 0.25f, 0.25f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_medmist", displayName = "Med-Spray", healType = HealType.MedMist, rarity = ItemRarity.Rare,
                healthRestore = 35f, shieldRestore = 0f, maxHealthCap = 100f, maxShieldCap = 0f,
                castTime = 1.15f, moveSpeedMultiplier = 0.88f, maxStackCount = 4, dropWeight = 1.0f,
                iconColor = new Color(0.30f, 0.86f, 0.44f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_bigshield", displayName = "Großer Schildkristall", healType = HealType.BigShield, rarity = ItemRarity.Special,
                healthRestore = 0f, shieldRestore = 50f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 2.8f, moveSpeedMultiplier = 0.52f, maxStackCount = 3, dropWeight = 0.85f,
                iconColor = new Color(0.95f, 0.22f, 0.68f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_shieldkeg", displayName = "Kristall-Kern", healType = HealType.ShieldKeg, rarity = ItemRarity.Mythic,
                healthRestore = 0f, shieldRestore = 100f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 2.6f, moveSpeedMultiplier = 0.48f, maxStackCount = 1, dropWeight = 0.42f,
                iconColor = new Color(0.92f, 0.16f, 0.64f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_slurp", displayName = "Prisma-Kristall", healType = HealType.SlurpJuice, rarity = ItemRarity.Epic,
                healthRestore = 50f, shieldRestore = 50f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 2.2f, moveSpeedMultiplier = 0.62f, maxStackCount = 2, dropWeight = 0.55f,
                iconColor = new Color(0.98f, 0.46f, 0.82f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_overshield", displayName = "Overshield-Stim", healType = HealType.OvershieldStim, rarity = ItemRarity.Epic,
                healthRestore = 0f, shieldRestore = 0f, maxHealthCap = 100f, maxShieldCap = 100f,
                overshieldGrant = 50f, overshieldDuration = 25f,
                castTime = 1.25f, moveSpeedMultiplier = 0.78f, maxStackCount = 2, dropWeight = 0.48f,
                iconColor = new Color(0.76f, 0.34f, 0.98f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_chugjug", displayName = "Goldener Kelch", healType = HealType.ChugJug, rarity = ItemRarity.Legendary,
                healthRestore = 100f, shieldRestore = 100f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 4.2f, moveSpeedMultiplier = 0.42f, maxStackCount = 1, dropWeight = 0.24f,
                iconColor = new Color(0.98f, 0.74f, 0.16f)
            });

            // Assign class-tuned damage dropoff profiles
            for (int i = 0; i < weapons.Count; i++)
            {
                var w = weapons[i];
                switch (w.category)
                {
                    case WeaponCategory.AssaultRifle:
                        w.damageDropoffStartRatio = 0.74f;
                        w.minDamageAtMaxRange = 0.86f;
                        break;
                    case WeaponCategory.SingleShotRifle:
                        w.damageDropoffStartRatio = 0.78f;
                        w.minDamageAtMaxRange = 0.90f;
                        break;
                    case WeaponCategory.DMR:
                        w.damageDropoffStartRatio = 0.82f;
                        w.minDamageAtMaxRange = 0.92f;
                        break;
                    case WeaponCategory.SniperRifle:
                        w.damageDropoffStartRatio = 0.88f;
                        w.minDamageAtMaxRange = 0.95f;
                        break;
                    case WeaponCategory.LMG:
                        w.damageDropoffStartRatio = 0.56f;
                        w.minDamageAtMaxRange = 0.72f;
                        break;
                    case WeaponCategory.Minigun:
                        w.damageDropoffStartRatio = 0.48f;
                        w.minDamageAtMaxRange = 0.62f;
                        break;
                    case WeaponCategory.SMG:
                        w.damageDropoffStartRatio = 0.45f;
                        w.minDamageAtMaxRange = 0.54f;
                        break;
                    case WeaponCategory.AutoPistol:
                        w.damageDropoffStartRatio = 0.44f;
                        w.minDamageAtMaxRange = 0.54f;
                        break;
                    case WeaponCategory.Pistol:
                        w.damageDropoffStartRatio = 0.50f;
                        w.minDamageAtMaxRange = 0.62f;
                        break;
                    case WeaponCategory.HeavyPistol:
                        w.damageDropoffStartRatio = 0.58f;
                        w.minDamageAtMaxRange = 0.72f;
                        break;
                    case WeaponCategory.Shotgun:
                        w.damageDropoffStartRatio = 0.42f;
                        w.minDamageAtMaxRange = 0.46f;
                        break;
                    default:
                        w.damageDropoffStartRatio = 1.0f;
                        w.minDamageAtMaxRange = 1.0f;
                        break;
                }

                if (w.id == "hpistol_sniper")
                {
                    w.damageDropoffStartRatio = 0.84f;
                    w.minDamageAtMaxRange = 0.92f;
                }
                else if (w.id == "shotgun_slug")
                {
                    w.damageDropoffStartRatio = 0.72f;
                    w.minDamageAtMaxRange = 0.82f;
                }
                else if (w.id == "shotgun_combat")
                {
                    w.damageDropoffStartRatio = 0.55f;
                    w.minDamageAtMaxRange = 0.62f;
                }

                if (w.isRelic)
                {
                    w.damageDropoffStartRatio = 1.0f;
                    w.minDamageAtMaxRange = 1.0f;
                }
            }

            RebuildLookup();
        }
    }
}
