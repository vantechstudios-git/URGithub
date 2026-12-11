using System;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class HealItemDefinition
    {
        public string id;
        public string displayName;
        public HealType healType;
        public ItemRarity rarity;
        public float healthRestore;
        public float shieldRestore;
        public float maxHealthCap = 100f;
        public float maxShieldCap = 100f;
        public float overshieldGrant = 0f;
        public float overshieldDuration = 0f;
        public float castTime = 2.0f;
        public float moveSpeedMultiplier = 0.55f;
        public int maxStackCount = 5;
        public float dropWeight = 1.0f;
        public Color iconColor = Color.green;
    }
}
