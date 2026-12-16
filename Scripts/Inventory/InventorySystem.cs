using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class ItemSlot
    {
        public SlotItemType itemType = SlotItemType.Empty;
        public string itemId;
        public ItemRarity rarity = ItemRarity.Common;
        public int ammoInMag;
        public int stackCount;
        public float relicCharge;

        public bool IsEmpty => itemType == SlotItemType.Empty || string.IsNullOrEmpty(itemId);

        public void Clear()
        {
            itemType = SlotItemType.Empty;
            itemId = null;
            rarity = ItemRarity.Common;
            ammoInMag = 0;
            stackCount = 0;
            relicCharge = 0f;
        }

        public ItemSlot Clone()
        {
            return new ItemSlot
            {
                itemType = itemType,
                itemId = itemId,
                rarity = rarity,
                ammoInMag = ammoInMag,
                stackCount = stackCount,
                relicCharge = relicCharge
            };
        }

        public void CopyFrom(ItemSlot other)
        {
            itemType = other.itemType;
            itemId = other.itemId;
            rarity = other.rarity;
            ammoInMag = other.ammoInMag;
            stackCount = other.stackCount;
            relicCharge = other.relicCharge;
        }
    }

    public class InventorySystem : MonoBehaviour
    {
        public const int SlotCount = 5;
        public ItemSlot[] slots = new ItemSlot[SlotCount];
        public int activeSlotIndex = 0;

        public Dictionary<AmmoType, int> ammoReserve = new Dictionary<AmmoType, int>
        {
            { AmmoType.Light, 30 },
            { AmmoType.Medium, 30 },
            { AmmoType.Heavy, 10 },
            { AmmoType.Shells, 12 },
            { AmmoType.Explosive, 2 }
        };

        public event Action OnInventoryChanged;

        private void Awake()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i] == null) slots[i] = new ItemSlot();
            }
        }

        public ItemSlot ActiveSlot => slots[Mathf.Clamp(activeSlotIndex, 0, SlotCount - 1)];

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= SlotCount) return;
            if (activeSlotIndex != index)
            {
                activeSlotIndex = index;
                OnInventoryChanged?.Invoke();
            }
        }

        public int GetAmmoReserve(AmmoType type)
        {
            if (type == AmmoType.None || type == AmmoType.Consumable) return 0;
            return ammoReserve.TryGetValue(type, out int v) ? v : 0;
        }

        public void AddAmmo(AmmoType type, int amount)
        {
            if (type == AmmoType.None || type == AmmoType.Consumable || amount <= 0) return;
            ammoReserve[type] = GetAmmoReserve(type) + amount;
            OnInventoryChanged?.Invoke();
        }

        public void SetAmmoReserve(AmmoType type, int amount)
        {
            if (type == AmmoType.None || type == AmmoType.Consumable) return;
            ammoReserve[type] = Mathf.Max(0, amount);
        }

        public int ConsumeAmmo(AmmoType type, int desiredAmount)
        {
            int available = GetAmmoReserve(type);
            int taken = Mathf.Min(available, desiredAmount);
            ammoReserve[type] = available - taken;
            OnInventoryChanged?.Invoke();
            return taken;
        }

        public bool HasFreeSlot()
        {
            for (int i = 0; i < SlotCount; i++)
                if (slots[i].IsEmpty) return true;
            return false;
        }

        public bool HasStackSpaceFor(SlotItemType type, string id, int maxStack)
        {
            if (maxStack <= 1 || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].itemType == type && slots[i].itemId == id && slots[i].stackCount < maxStack)
                    return true;
            }
            return false;
        }

        public bool TryAddWeapon(WeaponDefinition def, ItemRarity rarity, int ammoOrCount, bool allowSwapActive, Vector2 dropOrigin)
        {
            if (def == null) return false;
            ItemRarity effectiveRarity = def.isRelic
                ? ItemRarity.Relic
                : (rarity == ItemRarity.Relic ? ItemCustomizationSystem.GetHighestEnabledRarity(includeRelic: false) : rarity);

            // Stack grenades & placeables if matching
            if (def.maxStackCount > 1)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (slots[i].itemType == SlotItemType.Weapon && slots[i].itemId == def.id && slots[i].stackCount < def.maxStackCount)
                    {
                        int space = def.maxStackCount - slots[i].stackCount;
                        int add = Mathf.Min(space, Mathf.Max(1, ammoOrCount));
                        slots[i].stackCount += add;
                        OnInventoryChanged?.Invoke();
                        return true;
                    }
                }
            }

            int magInit = def.UsesPercentageDurability
                ? Mathf.Clamp(ammoOrCount <= 0 ? 100 : ammoOrCount, 1, 100)
                : (def.maxStackCount > 1 ? 1 : Mathf.Clamp(ammoOrCount, 0, def.magazineSize));
            float chargeInit = def.UsesPercentageDurability ? magInit : 0f;

            // Empty slot
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty)
                {
                    slots[i].itemType = SlotItemType.Weapon;
                    slots[i].itemId = def.id;
                    slots[i].rarity = effectiveRarity;
                    slots[i].ammoInMag = magInit;
                    slots[i].relicCharge = chargeInit;
                    slots[i].stackCount = def.maxStackCount > 1 ? Mathf.Clamp(ammoOrCount, 1, def.maxStackCount) : 1;
                    if (ActiveSlot.IsEmpty) activeSlotIndex = i;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // Swap with active slot if requested
            if (allowSwapActive)
            {
                DropSlot(activeSlotIndex, dropOrigin);
                slots[activeSlotIndex].itemType = SlotItemType.Weapon;
                slots[activeSlotIndex].itemId = def.id;
                slots[activeSlotIndex].rarity = effectiveRarity;
                slots[activeSlotIndex].ammoInMag = magInit;
                slots[activeSlotIndex].relicCharge = chargeInit;
                slots[activeSlotIndex].stackCount = def.maxStackCount > 1 ? Mathf.Clamp(ammoOrCount, 1, def.maxStackCount) : 1;
                OnInventoryChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool TryAddHeal(HealItemDefinition heal, int count, bool allowSwapActive, Vector2 dropOrigin)
        {
            if (heal == null || count <= 0) return false;

            // Stack existing heal
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].itemType == SlotItemType.Heal && slots[i].itemId == heal.id && slots[i].stackCount < heal.maxStackCount)
                {
                    int space = heal.maxStackCount - slots[i].stackCount;
                    int add = Mathf.Min(space, count);
                    slots[i].stackCount += add;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // Empty slot
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty)
                {
                    slots[i].itemType = SlotItemType.Heal;
                    slots[i].itemId = heal.id;
                    slots[i].rarity = heal.rarity;
                    slots[i].stackCount = Mathf.Min(count, heal.maxStackCount);
                    slots[i].ammoInMag = 0;
                    slots[i].relicCharge = 0f;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            if (allowSwapActive)
            {
                DropSlot(activeSlotIndex, dropOrigin);
                slots[activeSlotIndex].itemType = SlotItemType.Heal;
                slots[activeSlotIndex].itemId = heal.id;
                slots[activeSlotIndex].rarity = heal.rarity;
                slots[activeSlotIndex].stackCount = Mathf.Min(count, heal.maxStackCount);
                slots[activeSlotIndex].ammoInMag = 0;
                slots[activeSlotIndex].relicCharge = 0f;
                OnInventoryChanged?.Invoke();
                return true;
            }

            return false;
        }

        public void SwapSlots(int indexA, int indexB)
        {
            if (indexA < 0 || indexA >= SlotCount || indexB < 0 || indexB >= SlotCount || indexA == indexB) return;
            ItemSlot temp = slots[indexA].Clone();
            slots[indexA].CopyFrom(slots[indexB]);
            slots[indexB].CopyFrom(temp);
            OnInventoryChanged?.Invoke();
        }

        private bool CanBroadcastDrop()
        {
#if UNITY_RELAY_ENABLED
            if (RelayMatchSync.Instance == null || NetworkSessionManager.Instance == null ||
                NetworkSessionManager.Instance.Role == NetSessionRole.Offline ||
                GameManager.Instance == null || GameManager.Instance.IsLobbyDemo)
                return false;
            var ce = GetComponent<CharacterEntity>();
            return ce == null || ce.IsHumanPlayer || NetworkSessionManager.Instance.Role == NetSessionRole.Host;
#else
            return false;
#endif
        }

        public void DropSlot(int index, Vector2 worldPos)
        {
            if (index < 0 || index >= SlotCount || slots[index].IsEmpty) return;
            ItemSlot slot = slots[index];
            if (slot.itemType == SlotItemType.Weapon && GameManager.Instance != null && GameManager.Instance.IsGunGameMode)
                return;
            Vector2 dropPos = worldPos + UnityEngine.Random.insideUnitCircle.normalized * 0.9f;

            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    int amount = def.UsesPercentageDurability
                        ? Mathf.Clamp(slot.relicCharge > 0.01f ? Mathf.CeilToInt(slot.relicCharge) : slot.ammoInMag, 1, 100)
                        : (def.maxStackCount > 1 ? slot.stackCount : slot.ammoInMag);
                    ItemRarity dropRarity = def.isRelic
                        ? ItemRarity.Relic
                        : (slot.rarity == ItemRarity.Relic ? ItemRarity.Legendary : slot.rarity);
                    PickupItem.SpawnWeapon(dropPos, def, dropRarity, amount);
                    Physics2D.SyncTransforms();
#if UNITY_RELAY_ENABLED
                    if (CanBroadcastDrop())
                        RelayMatchSync.Instance.ReportItemDropped(dropPos, (int)PickupKind.Weapon, def.id, (int)dropRarity, amount, (int)AmmoType.None);
#endif
                }
            }
            else if (slot.itemType == SlotItemType.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
                if (heal != null)
                {
                    PickupItem.SpawnHeal(dropPos, heal, slot.stackCount);
                    Physics2D.SyncTransforms();
#if UNITY_RELAY_ENABLED
                    if (CanBroadcastDrop())
                        RelayMatchSync.Instance.ReportItemDropped(dropPos, (int)PickupKind.Heal, heal.id, (int)heal.rarity, slot.stackCount, (int)AmmoType.None);
#endif
                }
            }

            slot.Clear();
            OnInventoryChanged?.Invoke();
        }

        public void DropAllOnDeath(Vector2 worldPos)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty) continue;
                // Nobody drops their default starter knife on death
                if (slots[i].itemType == SlotItemType.Weapon && slots[i].itemId == "melee_knife")
                {
                    slots[i].Clear();
                    continue;
                }
                DropSlot(i, worldPos);
            }
            foreach (var kvp in ammoReserve)
            {
                if (kvp.Value > 0)
                {
                    Vector2 ammoPos = worldPos + UnityEngine.Random.insideUnitCircle * 1.1f;
                    PickupItem.SpawnAmmo(ammoPos, kvp.Key, kvp.Value);
#if UNITY_RELAY_ENABLED
                    if (CanBroadcastDrop())
                        RelayMatchSync.Instance.ReportItemDropped(ammoPos, (int)PickupKind.Ammo, "", 0, kvp.Value, (int)kvp.Key);
#endif
                }
            }
            Physics2D.SyncTransforms();
        }

        public void DropAmmoOnlyOnDeath(Vector2 worldPos)
        {
            AmmoType fallbackAmmo = AmmoType.None;
            int fallbackAmount = 0;

            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].itemType == SlotItemType.Weapon && slots[i].itemId != "melee_knife")
                {
                    var def = WeaponDatabase.Instance.GetWeapon(slots[i].itemId);
                    if (def != null && def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable)
                    {
                        fallbackAmmo = def.ammoType;
                        fallbackAmount = Mathf.Max(4, def.magazineSize / 2);
                        break;
                    }
                }
            }

            bool droppedAny = false;
            foreach (var kvp in ammoReserve)
            {
                if (kvp.Value > 0)
                {
                    droppedAny = true;
                    Vector2 ammoPos = worldPos + UnityEngine.Random.insideUnitCircle * 1.1f;
                    PickupItem.SpawnAmmo(ammoPos, kvp.Key, kvp.Value);
#if UNITY_RELAY_ENABLED
                    if (CanBroadcastDrop())
                        RelayMatchSync.Instance.ReportItemDropped(ammoPos, (int)PickupKind.Ammo, "", 0, kvp.Value, (int)kvp.Key);
#endif
                }
            }

            if (!droppedAny && fallbackAmmo != AmmoType.None && fallbackAmount > 0)
            {
                Vector2 ammoPos = worldPos + UnityEngine.Random.insideUnitCircle * 0.9f;
                PickupItem.SpawnAmmo(ammoPos, fallbackAmmo, fallbackAmount);
#if UNITY_RELAY_ENABLED
                if (CanBroadcastDrop())
                    RelayMatchSync.Instance.ReportItemDropped(ammoPos, (int)PickupKind.Ammo, "", 0, fallbackAmount, (int)fallbackAmmo);
#endif
            }

            ClearAll();
            Physics2D.SyncTransforms();
        }

        public void ClearAll()
        {
            for (int i = 0; i < SlotCount; i++)
                slots[i].Clear();
            ammoReserve[AmmoType.Light] = 0;
            ammoReserve[AmmoType.Medium] = 0;
            ammoReserve[AmmoType.Heavy] = 0;
            ammoReserve[AmmoType.Shells] = 0;
            ammoReserve[AmmoType.Explosive] = 0;
            activeSlotIndex = 0;
            OnInventoryChanged?.Invoke();
        }

        public void NotifyChanged() => OnInventoryChanged?.Invoke();

        public bool RemoveItemById(SlotItemType type, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i] != null && !slots[i].IsEmpty && slots[i].itemType == type && slots[i].itemId == id)
                {
                    slots[i].Clear();
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }
            return false;
        }
    }
}
