using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class WeaponUpgradeStation : MonoBehaviour
    {
        public static readonly List<WeaponUpgradeStation> ActiveStations = new List<WeaponUpgradeStation>(24);

        private SpriteRenderer _sr;
        private SpriteRenderer _glowSr;

        private void OnEnable()
        {
            if (!ActiveStations.Contains(this))
                ActiveStations.Add(this);
        }

        private void OnDisable()
        {
            ActiveStations.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveStations.Remove(this);
        }

        public void Initialize()
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ProceduralAssetFactory.UpgradeStationSprite;
            _sr.sortingOrder = 1;

            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.35f, 1.0f);

            GameObject shadow = new GameObject("WorkbenchShadow");
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0.10f, -0.12f, 0f);
            shadow.transform.localScale = new Vector3(1.65f, 1.25f, 1f);
            var shSr = shadow.AddComponent<SpriteRenderer>();
            shSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            shSr.color = new Color(0f, 0f, 0f, 0.44f);
            shSr.sortingOrder = -2;

            GameObject glow = new GameObject("WorkbenchGlow");
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = new Vector3(2.4f, 2.1f, 1f);
            _glowSr = glow.AddComponent<SpriteRenderer>();
            _glowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _glowSr.color = new Color(0.24f, 0.88f, 0.96f, 0.46f);
            _glowSr.sortingOrder = -1;
        }

        private void Update()
        {
            if (_glowSr != null)
            {
                float pulse = 0.40f + 0.14f * Mathf.Sin(Time.time * 3.2f);
                _glowSr.color = new Color(0.24f, 0.88f, 0.96f, pulse);
            }
        }

        public static bool TryGetNextUpgradeRarity(ItemRarity current, out ItemRarity next)
        {
            next = current;
            for (int r = (int)current + 1; r <= (int)ItemRarity.Legendary; r++)
            {
                var candidate = (ItemRarity)r;
                if (ItemCustomizationSystem.IsRarityEnabled(candidate))
                {
                    next = candidate;
                    return true;
                }
            }
            return false;
        }

        public static int GetUpgradeCost(ItemRarity targetRarity, bool isFreeRange)
        {
            if (isFreeRange) return 0;
            return targetRarity switch
            {
                ItemRarity.Uncommon => 15,
                ItemRarity.Rare => 25,
                ItemRarity.Special => 40,
                ItemRarity.Mythic => 65,
                ItemRarity.Epic => 95,
                ItemRarity.Legendary => 140,
                _ => 25
            };
        }

        public string GetPromptLabel(CharacterEntity user)
        {
            if (user == null || user.Inventory == null)
                return "[Werkbank] Waffen-Upgrade";

            var slot = user.Inventory.ActiveSlot;
            if (slot == null || slot.IsEmpty || slot.itemType != SlotItemType.Weapon)
                return "[Werkbank] Halte eine Waffe zum Aufwerten";

            var def = WeaponDatabase.Instance != null ? WeaponDatabase.Instance.GetWeapon(slot.itemId) : null;
            if (def == null)
                return "[Werkbank] Waffe nicht upgradebar";

            if (def.isRelic)
                return $"[Werkbank] {def.displayName} ist bereits Relikt";

            if (def.maxStackCount > 1)
                return $"[Werkbank] {def.displayName} nicht upgradebar";

            if (!TryGetNextUpgradeRarity(slot.rarity, out var nextRarity))
                return $"[Werkbank] {def.displayName} bereits auf Maximum";

            bool isRange = GameManager.Instance != null && GameManager.Instance.IsShootingRange;
            int cost = GetUpgradeCost(nextRarity, isRange);
            string nextName = RarityUtility.GetGermanName(nextRarity);

            if (isRange)
                return $"[E] {def.displayName} → {nextName} (Gratis)";

            if (CosmeticShopSystem.Data.coins < cost)
                return $"[Werkbank] {def.displayName} → {nextName} ({cost} Coins fehlen)";

            return $"[E] {def.displayName} → {nextName} ({cost} Coins)";
        }

        public bool TryUpgrade(CharacterEntity user)
        {
            if (user == null || !user.IsAlive || user.IsDowned || user.Inventory == null)
                return false;

            var slot = user.Inventory.ActiveSlot;
            if (slot == null || slot.IsEmpty || slot.itemType != SlotItemType.Weapon)
            {
                SoundLibrary.Play2D("empty_click", 0.50f, 0.04f);
                GameManager.Instance?.UI?.PushKillFeed("Wähle zuerst eine Waffe zum Aufwerten aus.");
                return false;
            }

            var def = WeaponDatabase.Instance != null ? WeaponDatabase.Instance.GetWeapon(slot.itemId) : null;
            if (def == null || def.isRelic || def.maxStackCount > 1)
            {
                SoundLibrary.Play2D("empty_click", 0.50f, 0.04f);
                GameManager.Instance?.UI?.PushKillFeed("Diese Waffe kann nicht an der Werkbank aufgewertet werden.");
                return false;
            }

            if (!TryGetNextUpgradeRarity(slot.rarity, out var nextRarity))
            {
                SoundLibrary.Play2D("empty_click", 0.50f, 0.04f);
                GameManager.Instance?.UI?.PushKillFeed($"{def.displayName} ist bereits auf maximaler Seltenheit!");
                return false;
            }

            bool isRange = GameManager.Instance != null && GameManager.Instance.IsShootingRange;
            int cost = GetUpgradeCost(nextRarity, isRange);

            if (!isRange && !CosmeticShopSystem.TrySpendCoins(cost))
            {
                SoundLibrary.Play2D("empty_click", 0.55f, 0.04f);
                GameManager.Instance?.UI?.PushKillFeed($"Zu wenig Coins für Upgrade ({cost} Coins benötigt)!");
                return false;
            }

            slot.rarity = nextRarity;
            if (def.UsesPercentageDurability)
            {
                slot.relicCharge = 100f;
                slot.ammoInMag = 100;
            }
            else if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable)
            {
                slot.ammoInMag = Mathf.Max(slot.ammoInMag, user.GetEffectiveMagSize(def));
            }

            user.Inventory.NotifyChanged();
            user.RefreshEquippedVisual();

            Color rCol = RarityUtility.GetColor(nextRarity);
            Projectile.SpawnImpactSparks(transform.position, Vector2.up, rCol, 14);
            EliminationRingAnim.Spawn(transform.position, rCol, 0.30f, 2.2f, 0.30f);
            SoundLibrary.Play2D("weapon_upgrade", 0.65f, 0.03f);

            string costSuffix = isRange ? "Gratis" : $"-{cost} Coins";
            GameManager.Instance?.UI?.PushKillFeed($"Werkbank: {def.displayName} → {RarityUtility.GetGermanName(nextRarity)} ({costSuffix})!");

            if (!isRange)
                ProgressionQuestSystem.RecordWeaponUpgraded();

            return true;
        }
    }
}
