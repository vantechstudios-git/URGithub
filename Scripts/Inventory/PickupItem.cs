using UnityEngine;

namespace CircleRoyale
{
    public enum PickupKind
    {
        Weapon,
        Heal,
        Ammo
    }

    public class PickupItem : MonoBehaviour
    {
        public PickupKind kind;
        public string itemId;
        public ItemRarity rarity;
        public int amount;
        public AmmoType ammoType;

        private SpriteRenderer _iconSr;
        private SpriteRenderer _glowSr;
        private SpriteRenderer _auraRingSr;
        private float _baseGlowScale = 1.4f;
        private float _baseRingScale = 1.15f;
        private float _pulsePhase;

        public static PickupItem SpawnWeapon(Vector2 pos, WeaponDefinition def, ItemRarity rarity, int ammoOrCount)
        {
            GameObject go = new GameObject($"Pickup_{def.displayName}");
            go.transform.position = pos;
            var p = go.AddComponent<PickupItem>();
            p.kind = PickupKind.Weapon;
            p.itemId = def.id;
            p.rarity = rarity;
            p.amount = ammoOrCount;
            p.BuildVisuals(ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def), RarityUtility.GetColor(rarity), 1.05f);
            return p;
        }

        public static PickupItem SpawnHeal(Vector2 pos, HealItemDefinition heal, int count)
        {
            GameObject go = new GameObject($"Pickup_{heal.displayName}");
            go.transform.position = pos;
            var p = go.AddComponent<PickupItem>();
            p.kind = PickupKind.Heal;
            p.itemId = heal.id;
            p.rarity = heal.rarity;
            p.amount = count;
            p.BuildVisuals(ProceduralAssetFactory.GetHealSprite(heal.healType), heal.iconColor, 0.85f);
            return p;
        }

        public static PickupItem SpawnAmmo(Vector2 pos, AmmoType ammoType, int count)
        {
            GameObject go = new GameObject($"Pickup_Ammo_{ammoType}");
            go.transform.position = pos;
            var p = go.AddComponent<PickupItem>();
            p.kind = PickupKind.Ammo;
            p.ammoType = ammoType;
            p.amount = count;
            p.rarity = ItemRarity.Common;
            Color c = ammoType switch
            {
                AmmoType.Light => new Color(0.95f, 0.82f, 0.30f),
                AmmoType.Medium => new Color(0.35f, 0.78f, 0.42f),
                AmmoType.Heavy => new Color(0.86f, 0.36f, 0.28f),
                AmmoType.Shells => new Color(0.90f, 0.22f, 0.22f),
                AmmoType.Explosive => new Color(0.92f, 0.52f, 0.18f),
                _ => Color.white
            };
            p.BuildVisuals(ProceduralAssetFactory.GetAmmoSprite(ammoType), c, 0.72f);
            return p;
        }

        private void BuildVisuals(Sprite icon, Color accent, float scale)
        {
            gameObject.layer = GameLayers.PickupLayer;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.75f;

            _pulsePhase = Random.Range(0f, Mathf.PI * 2f);
            float rarityBoost = kind == PickupKind.Ammo ? 0f : (int)rarity * 0.10f;
            _baseGlowScale = (kind == PickupKind.Weapon ? 1.28f : 1.12f) + rarityBoost;
            _baseRingScale = _baseGlowScale * 0.62f;
            float glowAlpha = kind == PickupKind.Ammo ? 0.34f : Mathf.Clamp(0.32f + (int)rarity * 0.08f, 0.32f, 0.78f);

            // Soft outer radial aura (no noisy rings)
            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(transform);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = new Vector3(_baseGlowScale, _baseGlowScale, 1f);
            _glowSr = glow.AddComponent<SpriteRenderer>();
            _glowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _glowSr.color = rarity == ItemRarity.Legendary
                ? new Color(1f, 1f, 1f, 0.88f)
                : new Color(accent.r, accent.g, accent.b, glowAlpha);
            _glowSr.sortingOrder = -3;

            // Crisp inner core glow behind the item silhouette (pitch-black core for Legendary)
            if (kind != PickupKind.Ammo && rarity >= ItemRarity.Uncommon)
            {
                GameObject core = new GameObject("RarityCoreGlow");
                core.transform.SetParent(transform);
                core.transform.localPosition = Vector3.zero;
                core.transform.localScale = new Vector3(_baseRingScale, _baseRingScale, 1f);
                _auraRingSr = core.AddComponent<SpriteRenderer>();
                if (rarity == ItemRarity.Legendary)
                {
                    _auraRingSr.sprite = ProceduralAssetFactory.CircleSprite;
                    _auraRingSr.color = new Color(0.02f, 0.02f, 0.03f, 0.90f);
                }
                else
                {
                    _auraRingSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                    _auraRingSr.color = new Color(
                        Mathf.Lerp(accent.r, 1f, 0.28f),
                        Mathf.Lerp(accent.g, 1f, 0.28f),
                        Mathf.Lerp(accent.b, 1f, 0.28f),
                        Mathf.Clamp(0.45f + (int)rarity * 0.07f, 0.45f, 0.85f));
                }
                _auraRingSr.sortingOrder = -2;
            }

            // Sleek rarity underline bar for Rare+ items instead of distracting circles
            if (kind != PickupKind.Ammo && rarity >= ItemRarity.Rare)
            {
                GameObject bar = new GameObject("RarityUnderline");
                bar.transform.SetParent(transform);
                bar.transform.localPosition = new Vector3(0f, -0.34f, 0f);
                bar.transform.localScale = new Vector3(0.76f, 0.09f, 1f);
                var bsr = bar.AddComponent<SpriteRenderer>();
                bsr.sprite = rarity == ItemRarity.Legendary
                    ? ProceduralAssetFactory.BlackWhiteBarSprite
                    : ProceduralAssetFactory.SquareSprite;
                bsr.color = rarity == ItemRarity.Legendary ? Color.white : new Color(accent.r, accent.g, accent.b, 0.95f);
                bsr.sortingOrder = -1;
            }

            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(transform);
            iconObj.transform.localPosition = Vector3.zero;
            iconObj.transform.localScale = new Vector3(scale, scale, 1f);
            _iconSr = iconObj.AddComponent<SpriteRenderer>();
            _iconSr.sprite = icon;
            _iconSr.color = Color.white;
            _iconSr.sortingOrder = -1;

            // Disable MonoBehaviour Update completely on Ammo, Common & Uncommon pickups (~80% of items)
            enabled = (kind != PickupKind.Ammo && rarity >= ItemRarity.Rare);
        }

        private float _pulseTimer;

        private void Update()
        {
            if (kind == PickupKind.Ammo || rarity < ItemRarity.Rare)
            {
                enabled = false;
                return;
            }

            _pulseTimer -= Time.deltaTime;
            if (_pulseTimer > 0f) return;
            _pulseTimer = 0.04f; // 25 Hz aura pulse only when near local viewer

            var gm = GameManager.Instance;
            if (gm != null && gm.LocalPlayer != null)
            {
                if (((Vector2)gm.LocalPlayer.transform.position - (Vector2)transform.position).sqrMagnitude > 26f * 26f)
                    return;
            }

            float pulse = 1f + Mathf.Sin(Time.time * 4.2f + _pulsePhase) * 0.10f;
            if (_glowSr != null)
                _glowSr.transform.localScale = new Vector3(_baseGlowScale * pulse, _baseGlowScale * pulse, 1f);
            if (_auraRingSr != null)
                _auraRingSr.transform.localScale = new Vector3(_baseRingScale * pulse, _baseRingScale * pulse, 1f);
        }

        public string GetPromptLabel()
        {
            if (kind == PickupKind.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(itemId);
                string n = def != null ? def.displayName : itemId;
                return $"[E] {n} ({RarityUtility.GetGermanName(rarity)}) aufheben";
            }
            if (kind == PickupKind.Heal)
            {
                var h = WeaponDatabase.Instance.GetHeal(itemId);
                string n = h != null ? h.displayName : itemId;
                return $"[E] {n} x{amount} aufheben";
            }
            return $"[E] Munition ({ammoType}) +{amount}";
        }

        private void SyncClaimAndDestroy(CharacterEntity picker)
        {
#if UNITY_RELAY_ENABLED
            if (RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                if (picker.IsHumanPlayer || NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                    RelayMatchSync.Instance.ReportPickupClaimed(transform.position, (int)kind, itemId ?? "");
            }
#endif
            Destroy(gameObject);
        }

        public bool TryPickUp(CharacterEntity picker, bool allowSwapActive)
        {
            if (picker == null || !picker.IsAlive) return false;
            var inv = picker.Inventory;

            if (kind == PickupKind.Ammo)
            {
                inv.AddAmmo(ammoType, amount);
                if (picker.IsHumanPlayer) picker.PlayLocalSound("ammo_pickup");
                SyncClaimAndDestroy(picker);
                return true;
            }
            if (kind == PickupKind.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(itemId);
                if (inv.TryAddWeapon(def, rarity, amount, allowSwapActive, picker.transform.position))
                {
                    // Also grant a small starter ammo pack on weapon pickup if player has low reserve
                    if (def != null && def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable)
                    {
                        if (inv.GetAmmoReserve(def.ammoType) < def.magazineSize)
                            inv.AddAmmo(def.ammoType, def.magazineSize);
                    }
                    picker.PlayLocalSound("pickup");
                    SyncClaimAndDestroy(picker);
                    return true;
                }
            }
            if (kind == PickupKind.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(itemId);
                if (inv.TryAddHeal(heal, amount, allowSwapActive, picker.transform.position))
                {
                    picker.PlayLocalSound("pickup");
                    SyncClaimAndDestroy(picker);
                    return true;
                }
            }
            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var ce = other.GetComponent<CharacterEntity>();
            if (ce == null || !ce.IsAlive || ce.IsDowned) return;
            if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo && !ce.IsHumanPlayer)
                return;

            if (kind == PickupKind.Ammo)
            {
                TryPickUp(ce, false);
                return;
            }
            if (kind == PickupKind.Heal)
            {
                var h = WeaponDatabase.Instance.GetHeal(itemId);
                if (h != null && ce.Inventory.HasStackSpaceFor(SlotItemType.Heal, itemId, h.maxStackCount))
                    TryPickUp(ce, false);
                return;
            }
            if (kind == PickupKind.Weapon)
            {
                var w = WeaponDatabase.Instance.GetWeapon(itemId);
                if (w != null && w.maxStackCount > 1 && ce.Inventory.HasStackSpaceFor(SlotItemType.Weapon, itemId, w.maxStackCount))
                    TryPickUp(ce, false);
            }
        }
    }
}
