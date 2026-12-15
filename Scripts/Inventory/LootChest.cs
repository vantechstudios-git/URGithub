using UnityEngine;

namespace CircleRoyale
{
    public class LootChest : MonoBehaviour
    {
        public bool IsOpened { get; private set; }
        public bool IsSupplyDrop { get; private set; }

        private SpriteRenderer _sr;
        private SpriteRenderer _glowSr;

        public void Initialize(bool supplyDrop = false)
        {
            IsSupplyDrop = supplyDrop;
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ProceduralAssetFactory.ChestClosedSprite;
            _sr.color = supplyDrop ? new Color(0.45f, 0.92f, 1.0f) : Color.white;
            if (supplyDrop) transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            _sr.sortingOrder = 0;

            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 0.9f);

            GameObject shadow = new GameObject("ChestShadow");
            shadow.transform.SetParent(transform);
            shadow.transform.localPosition = new Vector3(0.08f, -0.10f, 0f);
            shadow.transform.localScale = new Vector3(1.35f, 1.05f, 1f);
            var shSr = shadow.AddComponent<SpriteRenderer>();
            shSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            shSr.color = new Color(0f, 0f, 0f, 0.42f);
            shSr.sortingOrder = -2;

            GameObject glow = new GameObject("ChestGlow");
            glow.transform.SetParent(transform);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = new Vector3(2.1f, 2.1f, 1f);
            _glowSr = glow.AddComponent<SpriteRenderer>();
            _glowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _glowSr.color = supplyDrop ? new Color(0.32f, 0.88f, 1f, 0.78f) : new Color(1f, 0.84f, 0.28f, 0.55f);
            _glowSr.sortingOrder = -1;
        }

        public string GetPromptLabel() => IsSupplyDrop ? "[E] Supply Drop öffnen" : "[E] Kiste öffnen";

        public void Open(CharacterEntity opener)
        {
            if (IsOpened) return;
            IsOpened = true;

            _sr.sprite = ProceduralAssetFactory.ChestOpenSprite;
            if (_glowSr != null) _glowSr.enabled = false;
            Projectile.SpawnImpactSparks(transform.position, Vector2.up, IsSupplyDrop ? new Color(0.35f, 0.92f, 1f) : new Color(1f, 0.85f, 0.28f), 10);
#if UNITY_RELAY_ENABLED
            if (opener != null && RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                if (opener.IsHumanPlayer || NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance.ReportClientChestOpenServerRpc(transform.position);
            }
#endif

            if (opener != null)
            {
                opener.ChestsOpened++;
                if (opener.IsHumanPlayer)
                {
                    opener.PlayLocalSound("chest_open");
                    ProgressionQuestSystem.RecordChestOpened(IsSupplyDrop);
                }
            }

            Vector2 origin = transform.position;

            var prevRandState = Random.state;
            bool useSyncedSeed = NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;
            if (useSyncedSeed)
            {
                int chestSeed = NetworkSessionManager.Instance.SyncedMapSeed ^
                    (Mathf.RoundToInt(origin.x * 100f) * 73856093) ^
                    (Mathf.RoundToInt(origin.y * 100f) * 19349663);
                Random.InitState(chestSeed);
            }

            // 1. Guaranteed Weapon (no melee weapons from chests; Supply Drop gives highest enabled high-tier rarity!)
            if (WeaponDatabase.Instance.RollLootWeaponAndRarity(isChest: true, isSupplyDrop: IsSupplyDrop, allowHighTier: true, allowMelee: false, out var weapon, out var rarity) && weapon != null)
            {
                int magOrStack = weapon.maxStackCount > 1 ? Random.Range(1, weapon.maxStackCount + 1) : (weapon.UsesPercentageDurability ? 100 : weapon.magazineSize);
                PickupItem.SpawnWeapon(origin + ScatterOffset(0), weapon, rarity, magOrStack);

                // 2. Guaranteed Matching Ammo + extra bonus ammo pack alongside the weapon
                if (weapon.ammoType != AmmoType.None && weapon.ammoType != AmmoType.Consumable)
                {
                    int ammoAmt = weapon.ammoType == AmmoType.Explosive ? 3 : weapon.magazineSize * 2;
                    int bonusAmmoAmt = weapon.ammoType == AmmoType.Explosive ? 2 : Mathf.Max(6, weapon.magazineSize);
                    PickupItem.SpawnAmmo(origin + ScatterOffset(1), weapon.ammoType, ammoAmt);
                    PickupItem.SpawnAmmo(origin + ScatterOffset(4), weapon.ammoType, bonusAmmoAmt);
                }
            }

            // 3. Guaranteed Heal/Shield
            var heal = WeaponDatabase.Instance.GetRandomHeal();
            int healCnt = heal.healType switch
            {
                HealType.Bandage => 4,
                HealType.MiniShield => 2,
                HealType.ChugSplash => 2,
                HealType.MedMist => 2,
                _ => 1
            };
            PickupItem.SpawnHeal(origin + ScatterOffset(2), heal, healCnt);

            // 4. Optional Bonus Throwable / Shield (40%)
            if (Random.value < 0.40f)
            {
                var bonusPool = new[] { "nade_frag", "nade_contact", "nade_smoke", "nade_shock", "nade_molotov", "nade_cluster", "place_riotshield", "place_barricade", "place_tesla", "shield_riot", "shield_steelplate" };
                var enabledBonus = new System.Collections.Generic.List<string>(bonusPool.Length);
                for (int i = 0; i < bonusPool.Length; i++)
                {
                    if (ItemCustomizationSystem.IsWeaponEnabled(bonusPool[i]))
                        enabledBonus.Add(bonusPool[i]);
                }
                if (enabledBonus.Count > 0)
                {
                    string bonusId = enabledBonus[Random.Range(0, enabledBonus.Count)];
                    var bonusDef = WeaponDatabase.Instance.GetWeapon(bonusId);
                    if (bonusDef != null)
                    {
                        int bAmt = bonusDef.UsesPercentageDurability ? 100 : Random.Range(1, bonusDef.maxStackCount + 1);
                        PickupItem.SpawnWeapon(origin + ScatterOffset(3), bonusDef, WeaponDatabase.RollRarity(isChest: true, allowRelic: false), bAmt);
                    }
                }
            }
            if (useSyncedSeed) Random.state = prevRandState;
            Physics2D.SyncTransforms();
        }

        private Vector2 ScatterOffset(int index)
        {
            float angle = (index * 90f + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.05f, 1.45f);
        }
    }
}
