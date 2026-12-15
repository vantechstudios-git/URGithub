using System;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class WeaponDefinition
    {
        public string id;
        public string displayName;
        public WeaponCategory category;
        public WeaponFireMode fireMode;
        public AmmoType ammoType;

        [Header("Combat Stats")]
        public float baseDamage = 25f;
        public float fireRate = 6f;             // Shots per second
        public int magazineSize = 30;
        public float reloadTime = 1.8f;
        public float projectileSpeed = 42f;
        public float range = 28f;
        public float spreadDegrees = 3.5f;
        public int pelletsPerShot = 1;
        public int burstCount = 3;
        public float burstInterval = 0.06f;
        public float spinUpTime = 0f;           // Used by Minigun

        [Header("Damage Dropoff")]
        [Range(0.2f, 1.0f)] public float damageDropoffStartRatio = 0.72f;
        [Range(0.3f, 1.0f)] public float minDamageAtMaxRange = 0.82f;

        [Header("Explosive / Creative Special")]
        public WeaponSpecialEffect specialEffect = WeaponSpecialEffect.None;
        public float specialPower = 1f;         // Burn DPS, bounce count, slow ratio, lifesteal %, etc.
        public int pierceCount = 0;             // >0 for railguns / lasers
        public float explosionRadius = 0f;
        public float selfDamageFactor = 0.5f;
        public float knockbackForce = 1.5f;
        public float structureDamageMultiplier = 1f;
        public float meleeArcDegrees = 95f;
        public float placeableHP = 250f;
        public float placeableWidth = 2.4f;
        public GrenadeEffectType grenadeEffect = GrenadeEffectType.FragExplosion;
        public float fuseTime = 2.0f;
        public bool isRelic = false;
        public bool pierceWalls = false;
        public float relicDrainPercent = 0f;
        public string relicTraitSummary = "";

        [Header("Shield & Impact")]
        public bool usesDurability = false;
        public float shieldBlockArcDegrees = 135f;
        public float shieldDurabilityPool = 140f;
        public float shieldExplosionDamageMultiplier = 2.65f;
        public bool detonateOnImpact = false;

        public bool UsesPercentageDurability => isRelic || usesDurability;

        [Header("Handling & Stealth")]
        public float moveSpeedMultiplier = 1.0f;
        public float noiseRadius = 26f;         // How far bots can hear shots
        public float botPreferredMinRange = 2f;
        public float botPreferredMaxRange = 18f;
        public int maxStackCount = 1;           // >1 for Grenades & Placeables
        public float dropWeight = 1.0f;         // Spawn probability weight

        [Header("Visuals")]
        public Color bodyColor = new Color(0.25f, 0.27f, 0.30f);
        public Color accentColor = Color.clear; // Optional creative tracer/energy accent
        public float barrelLength = 0.65f;
        public float barrelWidth = 0.14f;
    }
}
