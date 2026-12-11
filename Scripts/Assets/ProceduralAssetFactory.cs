using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Generates all 2D Sprites, Textures, and synthesized AudioClips purely from C# code.
    /// Zero external PNG/WAV assets required.
    /// </summary>
    public static class ProceduralAssetFactory
    {
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> _audioCache = new Dictionary<string, AudioClip>();

        public static Sprite CircleSprite => GetOrCreateCircle("Circle_64", 64, false, 0f);
        public static Sprite CircleOutlineSprite => GetOrCreateCircle("CircleOutline_64", 64, true, 0.12f);
        public static Sprite SoftGlowSprite => GetOrCreateSoftGlow("SoftGlow_64", 64);
        public static Sprite SquareSprite => GetOrCreateSquare("Square_16", 16);
        public static Sprite GrassTileSprite => GetOrCreateGrassTile("GrassTile_128", 128);
        public static Sprite ArrowSprite => GetOrCreateArrow("Arrow_32", 32);
        public static Sprite ChestClosedSprite => GetOrCreateChest("ChestClosed", false);
        public static Sprite ChestOpenSprite => GetOrCreateChest("ChestOpen", true);
        public static Sprite TreeTrunkSprite => GetOrCreateCircle("TreeTrunk_32", 32, false, 0f);
        public static Sprite TreeCanopySprite => GetTreeCanopySprite(0);
        public static Sprite CampfireSprite => GetOrCreateCampfire("Campfire_64");
        public static Sprite RockSprite => GetOrCreateRock("Rock_64", 64);
        public static Sprite ShieldPlaceableSprite => GetOrCreateShieldWall("ShieldWall_64", 64);
        public static Sprite HealCrossSprite => GetOrCreateHealIcon("HealCross_32", 32);
        public static Sprite ShieldFlaskSprite => GetOrCreateShieldFlask("ShieldFlask_32", 32);
        public static Sprite BulletSprite => GetOrCreateBullet("Bullet_48x16");
        public static Sprite RocketSprite => GetOrCreateRocket("Rocket_64x24");
        public static Sprite GrenadeSprite => GetOrCreateGrenadeSprite("Grenade_32");
        public static Sprite ShellCasingSprite => GetOrCreateShellCasing("ShellCasing_16x8");
        public static Sprite SparkSprite => GetOrCreateSpark("Spark_24x12");
        public static Sprite HitmarkerSprite => GetOrCreateHitmarker("Hitmarker_64");
        public static Sprite VignetteSprite => GetOrCreateVignette("DamageVignette_128");
        public static Sprite UiRoundedCardSprite => GetOrCreateRoundedRect("UI_RoundedCard_64", 64, 18f, 0.04f);
        public static Sprite UiRoundedButtonSprite => GetOrCreateRoundedRect("UI_RoundedBtn_64", 64, 12f, 0.10f);
        public static Sprite UiRoundedPillSprite => GetOrCreateRoundedRect("UI_RoundedPill_48", 48, 22f, 0.06f);
        public static Sprite UiShineSweepSprite => GetOrCreateShineSweep("UI_ShineSweep_128", 128);
        public static Sprite UiCrownSprite => GetOrCreateCrown("UI_Crown_64", 64);
        public static Sprite GetAccessoryPreviewSprite(int accIdx) => GetOrCreateAccessorySprite(accIdx);
        public static Sprite BlackWhiteAuraSprite => GetOrCreateBlackWhiteAura("BW_Aura_64", 64);
        public static Sprite BlackWhiteBarSprite => GetOrCreateBlackWhiteBar("BW_Bar_64x8", 64, 8);

        public static Sprite GetWeaponIcon(WeaponCategory category) => GetDetailedWeaponSprite(category, null);

        public static Sprite GetDetailedWeaponSprite(WeaponCategory category, WeaponDefinition def)
        {
            string idPart = def != null ? def.id : category.ToString();
            string key = $"DetailedWeapon_{idPart}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int w = 128, h = 64;
            Texture2D tex = CreateTex(w, h);

            Color primary = def != null ? def.bodyColor : new Color(0.28f, 0.30f, 0.34f);
            Color primaryHi = Color.Lerp(primary, Color.white, 0.28f);
            Color primaryLo = Color.Lerp(primary, Color.black, 0.30f);
            Color steel = new Color(0.32f, 0.35f, 0.39f);
            Color steelLight = new Color(0.62f, 0.66f, 0.72f);
            Color steelDark = new Color(0.16f, 0.18f, 0.21f);
            Color wood = new Color(0.52f, 0.33f, 0.18f);
            Color woodDark = new Color(0.34f, 0.20f, 0.10f);
            Color grip = new Color(0.14f, 0.15f, 0.17f);
            Color brass = new Color(0.88f, 0.70f, 0.26f);
            Color glass = new Color(0.35f, 0.82f, 0.98f);
            Color opticRed = new Color(0.96f, 0.25f, 0.22f);

            switch (category)
            {
                case WeaponCategory.Pistol:
                    FillRect(tex, 35, 11, 16, 22, grip); // grip
                    FillRect(tex, 37, 14, 10, 14, steelDark); // grip texture panel
                    FillRect(tex, 50, 26, 12, 8, steelDark); // trigger guard
                    FillRect(tex, 54, 28, 3, 4, steelLight); // trigger
                    FillRect(tex, 33, 31, 50, 13, primary); // frame/slide
                    FillRect(tex, 33, 31, 50, 3, primaryLo); // lower rail shadow
                    FillRect(tex, 35, 41, 46, 3, primaryHi); // top slide bevel
                    FillRect(tex, 54, 36, 10, 5, steelLight); // ejection port
                    FillRect(tex, 36, 44, 4, 3, steelDark); // rear iron sight
                    FillRect(tex, 77, 44, 4, 3, opticRed); // fiber front sight
                    if (def != null && def.noiseRadius < 12f)
                    {
                        FillRect(tex, 83, 33, 25, 10, steelDark); // suppressor
                        FillRect(tex, 85, 40, 21, 2, steel);
                    }
                    break;

                case WeaponCategory.HeavyPistol:
                    FillRect(tex, 29, 10, 16, 24, wood); // wood grip
                    FillRect(tex, 31, 13, 10, 16, woodDark);
                    FillRect(tex, 47, 26, 12, 8, steelDark);
                    FillRect(tex, 32, 32, 58, 14, primary); // heavy frame
                    FillRect(tex, 32, 32, 58, 3, primaryLo);
                    FillRect(tex, 34, 43, 54, 3, primaryHi);
                    FillRect(tex, 48, 35, 17, 9, steelLight); // cylinder/rib
                    FillRect(tex, 52, 37, 9, 2, steelDark);
                    FillRect(tex, 90, 34, 11, 11, steelDark); // vented compensator
                    FillRect(tex, 84, 46, 4, 3, opticRed); // front sight
                    break;

                case WeaponCategory.AutoPistol:
                    FillRect(tex, 35, 12, 15, 22, grip);
                    FillRect(tex, 41, 3, 10, 15, steelDark); // extended stick mag
                    FillRect(tex, 43, 6, 4, 9, brass);
                    FillRect(tex, 34, 32, 53, 13, primary);
                    FillRect(tex, 36, 42, 49, 3, primaryHi);
                    FillRect(tex, 62, 35, 22, 5, steelLight); // vented shroud
                    FillRect(tex, 66, 36, 3, 3, steelDark);
                    FillRect(tex, 73, 36, 3, 3, steelDark);
                    FillRect(tex, 87, 35, 10, 6, steelDark); // micro comp
                    break;

                case WeaponCategory.SMG:
                    FillRect(tex, 15, 29, 19, 10, steelDark); // tactical PDW stock
                    FillRect(tex, 15, 24, 5, 16, grip); // buttpad
                    FillRect(tex, 34, 28, 46, 14, primary);
                    FillRect(tex, 34, 28, 46, 3, primaryLo);
                    FillRect(tex, 36, 39, 42, 3, primaryHi);
                    FillRect(tex, 38, 13, 11, 16, grip); // pistol grip
                    FillRect(tex, 57, 7, 10, 21, steelDark); // angled stick mag
                    FillRect(tex, 46, 43, 14, 5, steelDark); // compact reflex sight
                    FillRect(tex, 50, 44, 6, 3, glass);
                    FillRect(tex, 80, 32, 18, 7, steel); // shroud/barrel
                    FillRect(tex, 98, 33, 8, 5, steelDark); // flash hider
                    break;

                case WeaponCategory.AssaultRifle:
                case WeaponCategory.SingleShotRifle:
                    Color stockCol = (def != null && (def.id.Contains("ak") || def.id.Contains("sks"))) ? wood : primary;
                    Color stockLo = Color.Lerp(stockCol, Color.black, 0.28f);
                    FillRect(tex, 7, 24, 25, 14, stockCol); // ergonomic stock
                    FillRect(tex, 7, 24, 25, 4, stockLo);
                    FillRect(tex, 7, 22, 5, 16, grip); // rubber buttpad
                    FillRect(tex, 32, 28, 42, 14, primary); // receiver
                    FillRect(tex, 32, 28, 42, 3, primaryLo);
                    FillRect(tex, 35, 40, 37, 3, steelLight); // picatinny top rail
                    FillRect(tex, 44, 43, 16, 5, steelDark); // holo/reflex optic
                    FillRect(tex, 49, 44, 6, 3, glass);
                    FillRect(tex, 36, 13, 11, 16, grip); // pistol grip
                    if (category == WeaponCategory.AssaultRifle)
                    {
                        FillRect(tex, 54, 9, 11, 19, steelDark); // curved 30rd mag
                        FillRect(tex, 56, 12, 7, 3, steel);
                    }
                    else
                    {
                        FillRect(tex, 54, 19, 12, 9, steelDark); // DMR/semi mag
                    }
                    FillRect(tex, 74, 30, 23, 10, stockCol == wood ? woodDark : steelDark); // handguard
                    FillRect(tex, 78, 34, 15, 2, steelLight); // M-LOK vents
                    FillRect(tex, 97, 33, 21, 5, steel); // precision barrel
                    FillRect(tex, 114, 31, 8, 9, steelDark); // tactical muzzle brake
                    break;

                case WeaponCategory.LMG:
                    FillRect(tex, 8, 23, 22, 15, steelDark); // heavy stock
                    FillRect(tex, 8, 21, 5, 18, grip);
                    FillRect(tex, 30, 26, 48, 17, primary); // heavy receiver
                    FillRect(tex, 30, 26, 48, 4, primaryLo);
                    FillRect(tex, 34, 40, 40, 3, primaryHi);
                    FillRect(tex, 38, 12, 11, 15, grip);
                    FillRect(tex, 51, 7, 24, 19, new Color(0.22f, 0.30f, 0.21f)); // ammo box
                    FillRect(tex, 55, 24, 18, 4, brass); // visible ammo belt
                    FillRect(tex, 78, 29, 34, 10, steel); // heavy barrel shroud
                    FillRect(tex, 82, 33, 24, 3, steelLight);
                    FillRect(tex, 95, 18, 5, 12, steelDark); // folded bipod
                    FillRect(tex, 112, 31, 8, 7, steelDark);
                    break;

                case WeaponCategory.Minigun:
                    FillRect(tex, 11, 23, 11, 20, steelDark); // rear chainsaw grip
                    FillRect(tex, 15, 40, 28, 4, steelLight); // top carry bar
                    FillRect(tex, 22, 19, 36, 25, primary); // motor housing
                    FillRect(tex, 22, 19, 36, 4, primaryLo);
                    FillRect(tex, 28, 39, 24, 5, primaryHi);
                    FillRect(tex, 58, 37, 58, 4, steel); // barrel 1
                    FillRect(tex, 58, 30, 58, 4, steelLight); // barrel 2
                    FillRect(tex, 58, 23, 58, 4, steel); // barrel 3
                    FillRect(tex, 84, 20, 6, 23, steelDark); // clamp ring
                    FillRect(tex, 106, 20, 7, 23, steelDark); // front ring
                    break;

                case WeaponCategory.DMR:
                case WeaponCategory.SniperRifle:
                    FillRect(tex, 6, 24, 24, 13, primary); // precision stock
                    FillRect(tex, 10, 26, 14, 4, steelDark); // cheek cutout
                    FillRect(tex, 6, 22, 5, 16, grip);
                    FillRect(tex, 30, 28, 38, 12, primary);
                    FillRect(tex, 30, 28, 38, 3, primaryLo);
                    FillRect(tex, 36, 14, 10, 15, grip);
                    FillRect(tex, 50, 17, 12, 11, steelDark); // mag
                    FillRect(tex, 68, 32, 51, 5, steelLight); // fluted long barrel
                    FillRect(tex, 113, 30, 10, 9, steelDark); // heavy brake
                    // Multi-part precision optic
                    FillRect(tex, 38, 40, 4, 4, steel);
                    FillRect(tex, 56, 40, 4, 4, steel);
                    FillRect(tex, 34, 43, 32, 7, steelDark);
                    FillRect(tex, 31, 42, 6, 9, steel);
                    FillRect(tex, 65, 42, 8, 9, glass);
                    break;

                case WeaponCategory.Shotgun:
                    bool isDrum = def != null && (def.id.Contains("drum") || def.id.Contains("auto"));
                    FillRect(tex, 8, 22, 24, 14, isDrum ? grip : wood); // stock
                    FillRect(tex, 32, 28, 36, 13, primary); // receiver
                    FillRect(tex, 32, 28, 36, 3, primaryLo);
                    FillRect(tex, 35, 39, 30, 3, primaryHi);
                    if (isDrum)
                    {
                        DrawFilledCircle(tex, 56, 19, 11, steelDark); // drum mag!
                        DrawFilledCircle(tex, 56, 19, 5, steel);
                    }
                    FillRect(tex, 68, 34, 44, 6, steelLight); // top barrel
                    FillRect(tex, 64, 26, 38, 7, isDrum ? steelDark : woodDark); // forend / pump
                    FillRect(tex, 102, 28, 8, 5, steelDark); // tube cap
                    FillRect(tex, 107, 40, 3, 3, opticRed); // bead sight
                    break;

                case WeaponCategory.GrenadeLauncher:
                    FillRect(tex, 10, 26, 22, 12, steelDark);
                    FillRect(tex, 10, 24, 5, 16, grip);
                    FillRect(tex, 34, 19, 28, 25, primary); // revolving drum
                    FillRect(tex, 38, 23, 8, 17, steelLight);
                    FillRect(tex, 50, 23, 8, 17, steelDark);
                    FillRect(tex, 38, 14, 10, 8, grip);
                    FillRect(tex, 62, 28, 40, 11, steel);
                    FillRect(tex, 98, 27, 6, 13, steelDark);
                    break;

                case WeaponCategory.RocketLauncher:
                    FillRect(tex, 9, 25, 15, 18, steelDark); // flared exhaust
                    FillRect(tex, 24, 27, 78, 14, primary); // launch tube
                    FillRect(tex, 24, 27, 78, 3, primaryLo);
                    FillRect(tex, 34, 39, 60, 3, primaryHi);
                    FillRect(tex, 50, 16, 10, 12, grip);
                    FillRect(tex, 42, 41, 14, 6, steelDark); // side optic
                    FillRect(tex, 102, 25, 18, 18, new Color(0.80f, 0.24f, 0.16f)); // warhead
                    FillRect(tex, 115, 29, 7, 10, brass); // warhead tip
                    break;

                case WeaponCategory.Flamethrower:
                    FillRect(tex, 10, 26, 18, 12, grip); // rear grip
                    FillRect(tex, 26, 28, 52, 12, primary); // main pipe body
                    FillRect(tex, 32, 9, 32, 19, new Color(0.84f, 0.20f, 0.14f)); // pressurized red fuel tank
                    FillRect(tex, 36, 14, 24, 5, new Color(0.98f, 0.58f, 0.20f)); // hazard stripe
                    FillRect(tex, 78, 30, 32, 8, steel); // nozzle barrel
                    FillRect(tex, 106, 27, 8, 13, steelDark); // igniter shroud
                    FillRect(tex, 114, 31, 9, 6, def != null && def.accentColor.a > 0.1f ? def.accentColor : new Color(1f, 0.65f, 0.16f)); // pilot flame
                    break;

                case WeaponCategory.Melee:
                    if (def != null && def.id.Contains("hammer"))
                    {
                        FillRect(tex, 20, 10, 8, 38, wood); // handle
                        FillRect(tex, 10, 40, 36, 16, steel); // hammer head
                        FillRect(tex, 10, 51, 36, 5, steelLight);
                        FillRect(tex, 10, 40, 36, 3, steelDark);
                    }
                    else
                    {
                        for (int i = 0; i < 44; i++)
                        {
                            FillRect(tex, 34 + i, 14 + i / 2, 6, 9, steel);
                            FillRect(tex, 34 + i, 21 + i / 2, 4, 3, steelLight);
                        }
                        FillRect(tex, 26, 14, 12, 16, brass); // crossguard
                        FillRect(tex, 17, 9, 13, 9, grip); // hilt
                        FillRect(tex, 14, 9, 4, 9, brass); // pommel
                    }
                    break;

                case WeaponCategory.Grenade:
                    Color bodyCol = primary;
                    DrawFilledCircle(tex, 64, 28, 17, bodyCol);
                    DrawFilledCircle(tex, 60, 32, 9, Color.Lerp(bodyCol, Color.white, 0.28f));
                    FillRect(tex, 50, 26, 28, 4, steelDark); // band
                    FillRect(tex, 58, 43, 12, 9, steelLight);
                    FillRect(tex, 70, 44, 9, 5, brass); // pin
                    break;

                case WeaponCategory.Placeable:
                    FillRect(tex, 26, 10, 76, 44, primary);
                    FillRect(tex, 30, 14, 68, 36, steelDark);
                    FillRect(tex, 34, 18, 60, 28, primary);
                    FillRect(tex, 34, 42, 60, 4, primaryHi);
                    FillRect(tex, 44, 25, 40, 14, def != null && def.accentColor.a > 0.1f ? def.accentColor : glass);
                    break;
            }

            // Optional sci-fi / elemental energy coils & glowing highlights on creative guns
            if (def != null && def.accentColor.a > 0.1f && category != WeaponCategory.Flamethrower && category != WeaponCategory.Placeable && category != WeaponCategory.Grenade)
            {
                FillRect(tex, 40, 33, 26, 4, def.accentColor);
                FillRect(tex, 74, 34, 16, 3, Color.Lerp(def.accentColor, Color.white, 0.42f));
            }

            ApplyPixelOutline(tex, new Color(0.06f, 0.07f, 0.09f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 86f);
            _spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetHealSprite(HealType type)
        {
            string key = $"DetailedHeal_{type}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int size = 64;
            Texture2D tex = CreateTex(size, size);

            switch (type)
            {
                case HealType.Bandage:
                    DrawFilledCircle(tex, 28, 32, 15, new Color(0.94f, 0.93f, 0.90f));
                    FillRect(tex, 28, 17, 22, 10, new Color(0.86f, 0.85f, 0.80f));
                    FillRect(tex, 24, 29, 8, 6, new Color(0.86f, 0.22f, 0.22f));
                    FillRect(tex, 26, 27, 4, 10, new Color(0.86f, 0.22f, 0.22f));
                    break;

                case HealType.Medkit:
                    FillRect(tex, 22, 46, 20, 6, new Color(0.82f, 0.84f, 0.88f)); // handle
                    FillRect(tex, 10, 14, 44, 32, new Color(0.86f, 0.20f, 0.20f)); // red case
                    FillRect(tex, 10, 40, 44, 6, new Color(0.96f, 0.34f, 0.34f)); // highlight
                    FillRect(tex, 28, 20, 8, 20, Color.white);
                    FillRect(tex, 22, 26, 20, 8, Color.white);
                    break;

                case HealType.MiniShield:
                    DrawCrystal(tex, 32, 32, 11, 18, new Color(0.96f, 0.30f, 0.76f), new Color(1.0f, 0.72f, 0.92f));
                    break;

                case HealType.BigShield:
                    DrawCrystal(tex, 32, 32, 16, 23, new Color(0.92f, 0.18f, 0.66f), new Color(1.0f, 0.64f, 0.88f));
                    break;

                case HealType.SlurpJuice:
                    DrawCrystal(tex, 25, 30, 10, 18, new Color(0.94f, 0.34f, 0.78f), new Color(1.0f, 0.78f, 0.94f));
                    DrawCrystal(tex, 39, 34, 9, 15, new Color(0.28f, 0.86f, 0.72f), new Color(0.75f, 1.0f, 0.92f));
                    break;

                case HealType.ChugSplash:
                    DrawCrystal(tex, 19, 28, 7, 14, new Color(0.98f, 0.36f, 0.80f), new Color(1.0f, 0.75f, 0.94f));
                    DrawCrystal(tex, 32, 35, 8, 17, new Color(0.94f, 0.24f, 0.72f), new Color(1.0f, 0.68f, 0.90f));
                    DrawCrystal(tex, 45, 28, 7, 14, new Color(0.98f, 0.36f, 0.80f), new Color(1.0f, 0.75f, 0.94f));
                    break;

                case HealType.MedMist:
                    FillRect(tex, 18, 10, 24, 34, new Color(0.24f, 0.78f, 0.40f));
                    FillRect(tex, 20, 14, 7, 26, new Color(0.58f, 0.96f, 0.66f));
                    FillRect(tex, 23, 44, 14, 6, new Color(0.90f, 0.92f, 0.94f));
                    FillRect(tex, 28, 50, 14, 5, new Color(0.85f, 0.25f, 0.25f)); // nozzle
                    break;

                case HealType.ShieldKeg:
                    DrawCrystal(tex, 32, 32, 18, 25, new Color(0.86f, 0.14f, 0.62f), new Color(1.0f, 0.58f, 0.88f));
                    DrawCrystal(tex, 16, 24, 7, 13, new Color(0.98f, 0.42f, 0.82f), new Color(1.0f, 0.80f, 0.95f));
                    DrawCrystal(tex, 48, 24, 7, 13, new Color(0.98f, 0.42f, 0.82f), new Color(1.0f, 0.80f, 0.95f));
                    break;

                case HealType.ChugJug:
                    // Golden Full-Heal Jug
                    FillRect(tex, 14, 10, 36, 36, new Color(0.96f, 0.70f, 0.14f));
                    FillRect(tex, 18, 14, 10, 26, new Color(1.0f, 0.90f, 0.45f));
                    FillRect(tex, 48, 18, 7, 20, new Color(0.84f, 0.56f, 0.10f)); // handle
                    FillRect(tex, 20, 46, 24, 7, new Color(0.32f, 0.85f, 0.98f)); // glowing cap
                    FillRect(tex, 28, 22, 8, 12, Color.white);
                    FillRect(tex, 26, 25, 12, 6, Color.white);
                    break;

                case HealType.OvershieldStim:
                    // Purple/Gold Energy Injector
                    FillRect(tex, 24, 14, 16, 32, new Color(0.64f, 0.26f, 0.94f));
                    FillRect(tex, 27, 18, 5, 24, new Color(0.92f, 0.72f, 1.0f));
                    FillRect(tex, 20, 46, 24, 6, new Color(0.96f, 0.76f, 0.20f)); // gold collar
                    FillRect(tex, 30, 52, 4, 8, new Color(0.84f, 0.88f, 0.94f));  // tip
                    FillRect(tex, 26, 8, 12, 6, new Color(0.96f, 0.76f, 0.20f));  // plunger
                    break;
            }

            ApplyPixelOutline(tex, new Color(0.08f, 0.09f, 0.12f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetAmmoSprite(AmmoType type)
        {
            string key = $"DetailedAmmo_{type}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int size = 48;
            Texture2D tex = CreateTex(size, size);
            Color boxCol = type switch
            {
                AmmoType.Light => new Color(0.86f, 0.70f, 0.22f),
                AmmoType.Medium => new Color(0.28f, 0.62f, 0.34f),
                AmmoType.Heavy => new Color(0.76f, 0.28f, 0.22f),
                AmmoType.Shells => new Color(0.82f, 0.18f, 0.18f),
                AmmoType.Explosive => new Color(0.85f, 0.46f, 0.14f),
                _ => Color.gray
            };

            FillRect(tex, 10, 10, 28, 24, boxCol);
            FillRect(tex, 10, 28, 28, 6, Color.Lerp(boxCol, Color.white, 0.25f));
            // Bullet/shell stripes
            for (int i = 0; i < 3; i++)
                FillRect(tex, 14 + i * 8, 14, 4, 12, new Color(0.92f, 0.82f, 0.38f));

            ApplyPixelOutline(tex, new Color(0.08f, 0.09f, 0.11f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static void ApplyPixelOutline(Texture2D tex, Color outlineColor)
        {
            int w = tex.width, h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = (Color[])src.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    if (src[y * w + x].a > 0.1f) continue;
                    bool neighborOpaque =
                        src[(y - 1) * w + x].a > 0.2f ||
                        src[(y + 1) * w + x].a > 0.2f ||
                        src[y * w + (x - 1)].a > 0.2f ||
                        src[y * w + (x + 1)].a > 0.2f;
                    if (neighborOpaque)
                        dst[y * w + x] = outlineColor;
                }
            }
            tex.SetPixels(dst);
        }

        private static Sprite GetOrCreateCircle(string key, int size, bool outlineOnly, float thicknessRatio)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            float r = size * 0.5f - 1.5f;
            float innerR = outlineOnly ? r * (1f - thicknessRatio) : 0f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alphaOuter = Mathf.Clamp01(r - d + 0.75f);
                    float alphaInner = outlineOnly ? Mathf.Clamp01(d - innerR + 0.75f) : 1f;
                    float a = alphaOuter * alphaInner;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateRoundedRect(string key, int size, float radiusPx, float topShadeBoost)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            float half = size * 0.5f;
            float r = Mathf.Clamp(radiusPx, 2f, half - 2f);
            float innerHalf = half - r;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float shade = 1f - (1f - ny) * topShadeBoost;
                float py = Mathf.Abs((y + 0.5f) - half);
                float dy = Mathf.Max(0f, py - innerHalf);

                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half);
                    float dx = Mathf.Max(0f, px - innerHalf);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }
            tex.Apply();
            int b = Mathf.Clamp(Mathf.CeilToInt(r + 1f), 2, size / 2 - 1);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShineSweep(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float diag = (nx - 0.5f) * 0.85f + (ny - 0.5f) * 0.35f;
                    float beam = Mathf.Exp(-diag * diag * 28f);
                    float edgeFade = Mathf.Sin(ny * Mathf.PI);
                    tex.SetPixel(x, y, new Color(1f, 0.98f, 0.88f, beam * edgeFade * 0.78f));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateCrown(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            Color gold = new Color(1f, 0.84f, 0.22f);
            Color goldHi = new Color(1f, 0.96f, 0.62f);
            Color goldDark = new Color(0.76f, 0.50f, 0.08f);
            Color gem = new Color(0.28f, 0.88f, 1f);

            FillRect(tex, 10, 12, 44, 10, goldDark);
            FillRect(tex, 12, 16, 40, 10, gold);
            // 3 peaks
            FillRect(tex, 11, 24, 10, 18, gold);
            FillRect(tex, 26, 24, 12, 24, gold);
            FillRect(tex, 43, 24, 10, 18, gold);
            // highlights + jewel
            FillRect(tex, 28, 28, 6, 18, goldHi);
            DrawFilledCircle(tex, 16, 43, 4, goldHi);
            DrawFilledCircle(tex, 32, 49, 5, goldHi);
            DrawFilledCircle(tex, 48, 43, 4, goldHi);
            DrawFilledCircle(tex, 32, 21, 3, gem);

            ApplyPixelOutline(tex, new Color(0.18f, 0.11f, 0.02f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateBlackWhiteAura(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            float half = size * 0.5f;
            float outer = half - 2f;
            float inner = half * 0.56f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= inner && dist <= outer)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (2f * Mathf.PI)) * 8f);
                        bool whiteSeg = (seg % 2 == 0);
                        Color col = whiteSeg ? Color.white : new Color(0.02f, 0.02f, 0.03f, 1f);
                        float edge = Mathf.Clamp01(Mathf.Min(dist - inner, outer - dist) * 0.8f + 0.3f);
                        col.a = edge;
                        tex.SetPixel(x, y, col);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateBlackWhiteBar(string key, int w, int h)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool whiteSeg = ((x + y) / 8) % 2 == 0;
                    tex.SetPixel(x, y, whiteSeg ? Color.white : new Color(0.02f, 0.02f, 0.03f, 1f));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateSoftGlow(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            float r = size * 0.5f;
            Vector2 center = new Vector2(r, r);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, t * t));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateSquare(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateArrow(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                float halfW = (1f - ny) * (size * 0.42f);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - size * 0.5f);
                    bool inside = dx <= halfW && y >= 4;
                    if (inside && y < 10 && dx < 3) inside = false; // subtle notch
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateChest(string key, bool opened)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 48, h = 40;
            Texture2D tex = CreateTex(w, h);
            Color wood = opened ? new Color(0.42f, 0.27f, 0.14f) : new Color(0.58f, 0.37f, 0.18f);
            Color trim = new Color(0.88f, 0.70f, 0.22f);
            Color dark = new Color(0.18f, 0.12f, 0.08f);

            FillRect(tex, 4, 4, 40, 30, dark);
            FillRect(tex, 6, 6, 36, 26, wood);
            FillRect(tex, 6, 17, 36, 4, trim);
            FillRect(tex, 12, 6, 3, 26, trim);
            FillRect(tex, 33, 6, 3, 26, trim);
            FillRect(tex, 21, 14, 6, 9, trim);
            if (opened)
            {
                FillRect(tex, 8, 8, 32, 16, new Color(0.10f, 0.07f, 0.05f));
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
            _spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetTreeCanopySprite(int variant)
        {
            int v = Mathf.Abs(variant) % 4;
            string key = $"TreeCanopy_v{v}_128";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int size = 128;
            Texture2D tex = CreateTex(size, size);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            if (v == 1)
            {
                // Pine / Nadelbaum (star-branched dark evergreen)
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 d = new Vector2(x, y) - center;
                        float ang = Mathf.Atan2(d.y, d.x);
                        float dist = d.magnitude;
                        float spikes = Mathf.Sin(ang * 7f) * 8f + Mathf.Cos(ang * 14f) * 4f;
                        float edge = size * 0.38f + spikes;
                        if (dist <= edge)
                        {
                            float shade = Mathf.Clamp01(0.54f + (1f - dist / edge) * 0.40f + ((y - center.y) / size) * 0.16f);
                            if (dist > edge - 2.4f) shade *= 0.68f; // Crisp foliage rim
                            float a = Mathf.Clamp01(edge - dist + 0.5f);
                            tex.SetPixel(x, y, new Color(0.10f * shade, 0.36f * shade, 0.19f * shade, a));
                        }
                    }
                }
            }
            else
            {
                // Lobed broadleaf canopy: v0=Oak (rich green), v2=Autumn (amber/gold), v3=Birch (bright lime)
                Color baseCol = v switch
                {
                    2 => new Color(0.76f, 0.44f, 0.14f),
                    3 => new Color(0.34f, 0.64f, 0.24f),
                    _ => new Color(0.18f, 0.48f, 0.22f)
                };
                float baseR = size * (v == 3 ? 0.37f : 0.42f);
                int lobeCount = v == 3 ? 5 : 7;
                Random.State prev = Random.state;
                Random.InitState(4219 + v * 137);
                Vector2[] lobes = new Vector2[lobeCount];
                float[] lobeR = new float[lobeCount];
                for (int i = 0; i < lobeCount; i++)
                {
                    float ang = i * (Mathf.PI * 2f / lobeCount);
                    lobes[i] = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (baseR * 0.35f);
                    lobeR[i] = baseR * Random.Range(0.52f, 0.68f);
                }
                Random.state = prev;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 p = new Vector2(x, y);
                        float d = Vector2.Distance(p, center) - baseR * 0.72f;
                        for (int i = 0; i < lobeCount; i++)
                            d = Mathf.Min(d, Vector2.Distance(p, lobes[i]) - lobeR[i]);

                        if (d <= 0.5f)
                        {
                            float rim = d > -2.5f ? 0.74f : 1.0f;
                            float highlight = ((y - center.y) - (x - center.x) * 0.4f) / size * 0.28f;
                            float shade = Mathf.Clamp01((0.68f + (y / (float)size) * 0.32f + highlight - Mathf.Max(0, d + 4f) * 0.025f) * rim);
                            float alpha = Mathf.Clamp01(0.8f - d);
                            tex.SetPixel(x, y, new Color(baseCol.r * shade, baseCol.g * shade, baseCol.b * shade, alpha));
                        }
                    }
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 4.2f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateCampfire(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 64;
            Texture2D tex = CreateTex(s, s);
            // Stone ring
            for (int i = 0; i < 10; i++)
            {
                float ang = i * Mathf.PI * 2f / 10f;
                int sx = Mathf.RoundToInt(32 + Mathf.Cos(ang) * 20);
                int sy = Mathf.RoundToInt(32 + Mathf.Sin(ang) * 20);
                DrawFilledCircle(tex, sx, sy, 5, new Color(0.42f, 0.44f, 0.46f));
            }
            // Logs & Flame
            FillRect(tex, 18, 29, 28, 6, new Color(0.38f, 0.22f, 0.12f));
            FillRect(tex, 29, 18, 6, 28, new Color(0.34f, 0.20f, 0.10f));
            DrawFilledCircle(tex, 32, 32, 11, new Color(0.98f, 0.42f, 0.10f));
            DrawFilledCircle(tex, 32, 33, 6, new Color(1.0f, 0.85f, 0.24f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateRock(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x, y) - center;
                    float angle = Mathf.Atan2(d.y, d.x);
                    float edge = size * 0.38f + Mathf.Sin(angle * 5f) * 3.5f + Mathf.Cos(angle * 3f) * 2.5f;
                    float dist = d.magnitude;
                    if (dist <= edge)
                    {
                        float rim = dist > edge - 2.5f ? 0.62f : 1.0f;
                        float grain = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.16f - 0.08f;
                        float light = Mathf.Clamp01((0.76f + (y - center.y) / size * 0.34f - (x - center.x) / size * 0.15f + grain) * rim);
                        float a = Mathf.Clamp01(edge - dist + 0.5f);
                        tex.SetPixel(x, y, new Color(0.43f * light, 0.45f * light, 0.49f * light, a));
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2.6f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShieldWall(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, 16);
            FillRect(tex, 0, 0, size, 16, new Color(0.15f, 0.22f, 0.30f));
            FillRect(tex, 2, 3, size - 4, 10, new Color(0.28f, 0.62f, 0.92f));
            FillRect(tex, 6, 6, size - 12, 4, new Color(0.65f, 0.88f, 1.0f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, 16), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateHealIcon(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            FillRect(tex, 3, 3, size - 6, size - 6, new Color(0.18f, 0.20f, 0.24f));
            FillRect(tex, 5, 5, size - 10, size - 10, new Color(0.96f, 0.97f, 0.98f));
            FillRect(tex, size / 2 - 3, 7, 6, size - 14, new Color(0.88f, 0.18f, 0.20f));
            FillRect(tex, 7, size / 2 - 3, size - 14, 6, new Color(0.88f, 0.18f, 0.20f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShieldFlask(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            DrawCrystal(tex, size / 2, size / 2, size / 3, size / 2 - 3, new Color(0.96f, 0.28f, 0.76f), new Color(1f, 0.74f, 0.94f));
            ApplyPixelOutline(tex, new Color(0.12f, 0.05f, 0.14f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static void DrawCrystal(Texture2D tex, int cx, int cy, int rx, int ry, Color baseCol, Color lightCol)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                float ny = Mathf.Abs(y - cy) / Mathf.Max(1f, (float)ry);
                int halfW = Mathf.RoundToInt(rx * (1f - ny * 0.85f));
                for (int x = cx - halfW; x <= cx + halfW; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    // Faceted left-top highlight vs right-bottom depth
                    bool highlightFacet = x < cx && y >= cy - ry / 4;
                    Color c = highlightFacet ? lightCol : (x > cx + halfW / 3 ? Color.Lerp(baseCol, Color.black, 0.22f) : baseCol);
                    tex.SetPixel(x, y, c);
                }
            }
        }

        private static Sprite GetOrCreateGrassTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;

            Color baseGrass = new Color(0.26f, 0.47f, 0.23f, 1f);
            Color darkGrass = new Color(0.21f, 0.40f, 0.19f, 1f);
            Color lightGrass = new Color(0.32f, 0.54f, 0.26f, 1f);

            Random.State prev = Random.state;
            Random.InitState(7711);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Seamless periodic noise approximation using sin/cos harmonics
                    float nx = x / (float)size * Mathf.PI * 2f;
                    float ny = y / (float)size * Mathf.PI * 2f;
                    float n = Mathf.Sin(nx * 2f + ny) * 0.25f + Mathf.Cos(ny * 3f - nx * 2f) * 0.25f + 0.5f;
                    Color c = Color.Lerp(darkGrass, baseGrass, n);
                    if (Random.value < 0.045f)
                        c = Color.Lerp(c, lightGrass, 0.65f);
                    else if (Random.value < 0.035f)
                        c = Color.Lerp(c, darkGrass, 0.55f);
                    tex.SetPixel(x, y, c);
                }
            }
            Random.state = prev;
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Texture2D CreateTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            for (int py = Mathf.Max(0, y); py < Mathf.Min(tex.height, y + h); py++)
                for (int px = Mathf.Max(0, x); px < Mathf.Min(tex.width, x + w); px++)
                    tex.SetPixel(px, py, c);
        }

        private static void DrawFilledCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, c);
                }
            }
        }

        private static Sprite GetOrCreateBullet(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 48, h = 16;
            Texture2D tex = CreateTex(w, h);
            float cy = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1); // 0 = tail, 1 = nose tip
                    // Tapered aerodynamic profile: thin tail -> wider mid -> pointed tip
                    float halfHeight = nx < 0.72f
                        ? Mathf.Lerp(1.6f, 5.2f, nx / 0.72f)
                        : Mathf.Lerp(5.2f, 0.4f, (nx - 0.72f) / 0.28f);

                    float dy = Mathf.Abs(y + 0.5f - cy);
                    if (dy <= halfHeight)
                    {
                        float edgeDist = halfHeight - dy;
                        float coreRatio = Mathf.Clamp01(edgeDist / Mathf.Max(1f, halfHeight * 0.65f));
                        float tailAlpha = Mathf.Clamp01(nx * 1.45f + 0.15f);
                        // White-hot core tinted by SpriteRenderer.color at runtime
                        Color c = Color.Lerp(new Color(0.85f, 0.85f, 0.85f, tailAlpha * 0.85f), new Color(1f, 1f, 1f, tailAlpha), coreRatio);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateRocket(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 64, h = 24;
            Texture2D tex = CreateTex(w, h);

            // Stabilizer fins
            FillRect(tex, 6, 3, 12, 18, new Color(0.28f, 0.32f, 0.36f));
            // Olive rocket body
            FillRect(tex, 12, 7, 32, 10, new Color(0.36f, 0.42f, 0.30f));
            FillRect(tex, 14, 13, 28, 3, new Color(0.55f, 0.62f, 0.48f));
            // Tapered red warhead nose
            for (int x = 44; x < 60; x++)
            {
                float t = (x - 44) / 16f;
                int half = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(6f, 1f, t)));
                FillRect(tex, x, 12 - half, 1, half * 2, new Color(0.88f, 0.26f, 0.18f));
            }
            ApplyPixelOutline(tex, new Color(0.08f, 0.08f, 0.10f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 56f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateGrenadeSprite(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 32;
            Texture2D tex = CreateTex(s, s);
            DrawFilledCircle(tex, 16, 14, 9, Color.white);
            DrawFilledCircle(tex, 14, 16, 4, new Color(1f, 1f, 1f, 1f));
            FillRect(tex, 13, 22, 6, 4, new Color(0.75f, 0.78f, 0.82f));
            ApplyPixelOutline(tex, new Color(0.08f, 0.09f, 0.10f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShellCasing(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 16, h = 8;
            Texture2D tex = CreateTex(w, h);
            FillRect(tex, 2, 2, 12, 4, new Color(0.92f, 0.74f, 0.24f));
            FillRect(tex, 2, 2, 3, 4, new Color(0.68f, 0.50f, 0.16f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateSpark(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 24, h = 12;
            Texture2D tex = CreateTex(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = Mathf.Abs(y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float a = Mathf.Clamp01(1f - (dx * 0.85f + dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateHitmarker(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 64;
            Texture2D tex = CreateTex(s, s);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - c);
                    float dy = Mathf.Abs(y + 0.5f - c);
                    float distCenter = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distCenter >= 9f && distCenter <= 25f && Mathf.Abs(dx - dy) <= 2.4f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            ApplyPixelOutline(tex, new Color(0f, 0f, 0f, 0.75f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateVignette(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 128;
            Texture2D tex = CreateTex(s, s);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - half) / half;
                    float ny = Mathf.Abs(y + 0.5f - half) / half;
                    float edge = Mathf.Clamp01(Mathf.Max(nx, ny) * 0.65f + Mathf.Sqrt(nx * nx + ny * ny) * 0.35f);
                    float a = Mathf.Pow(Mathf.Clamp01((edge - 0.38f) / 0.62f), 2.0f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            _spriteCache[key] = sp;
            return sp;
        }

        public static AudioClip GetSound(string soundKey)
        {
            return SoundLibrary.GetClip(soundKey);
        }

        private static AudioClip CreateNoiseBurst(string name, float duration, float baseFreq, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 2.2f);
                float tone = Mathf.Sin(2f * Mathf.PI * baseFreq * (1f - t * 0.5f) * (i / (float)sampleRate));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (tone * 0.45f + noise * 0.55f) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTone(string name, float duration, float freq, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = 1f - t;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChime(string name, float duration, float f1, float f2, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(f1, f2, t > 0.45f ? 1f : 0f);
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static readonly System.Collections.Generic.Dictionary<int, Sprite> _accCache = new System.Collections.Generic.Dictionary<int, Sprite>();

        private static Sprite GetOrCreateAccessorySprite(int accIdx)
        {
            if (accIdx == 5) return UiCrownSprite;
            if (_accCache.TryGetValue(accIdx, out Sprite cached) && cached != null) return cached;

            const int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] px = new Color[sz * sz];

            void Plot(int x, int y, Color c)
            {
                if (x >= 0 && x < sz && y >= 0 && y < sz) px[y * sz + x] = c;
            }
            void FillRect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        Plot(x, y, c);
            }
            void FillCircle(float cx, float cy, float r, Color c)
            {
                float r2 = r * r;
                for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                    for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2)
                            Plot(x, y, c);
            }

            switch (accIdx)
            {
                case 1: // Stirnlampe
                    FillRect(14, 24, 50, 40, new Color(0.22f, 0.24f, 0.28f));
                    FillCircle(32f, 32f, 11f, new Color(1f, 0.92f, 0.45f));
                    FillCircle(32f, 32f, 6f, Color.white);
                    break;
                case 2: // Schutzbrille
                case 11: // Laser-Visier
                {
                    Color lens = accIdx == 11 ? new Color(1f, 0.22f, 0.30f) : new Color(0.28f, 0.90f, 1f);
                    FillRect(6, 22, 58, 42, new Color(0.16f, 0.18f, 0.22f));
                    FillRect(10, 25, 28, 39, lens);
                    FillRect(36, 25, 54, 39, lens);
                    FillRect(12, 34, 18, 37, Color.white);
                    FillRect(38, 34, 44, 37, Color.white);
                    break;
                }
                case 3: // Hörner-Helm
                case 10: // Teufel-Hörner
                {
                    Color hornCol = accIdx == 10 ? new Color(0.88f, 0.14f, 0.16f) : new Color(0.90f, 0.84f, 0.72f);
                    for (int i = 0; i < 24; i++)
                    {
                        float t = i / 23f;
                        float r = Mathf.Lerp(7f, 1.5f, t);
                        FillCircle(20f - t * 11f, 14f + t * 38f, r, hornCol);
                        FillCircle(44f + t * 11f, 14f + t * 38f, r, hornCol);
                    }
                    break;
                }
                case 4: // Heiligenschein
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float dx = (x - 32f) / 24f;
                            float dy = (y - 32f) / 10f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d >= 0.72f && d <= 1.0f) Plot(x, y, new Color(1f, 0.88f, 0.28f));
                        }
                    break;
                case 6: // Kristall-Aura
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = (k * 120f + 90f) * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 18f;
                        float cy = 32f + Mathf.Sin(ang) * 18f;
                        Color c = k % 2 == 0 ? new Color(0.32f, 0.92f, 1f) : new Color(0.76f, 0.42f, 1f);
                        FillCircle(cx, cy, 8f, c);
                        FillCircle(cx, cy, 3.5f, Color.white);
                    }
                    break;
                case 7: // Piraten-Kopftuch
                    FillRect(10, 24, 54, 44, new Color(0.82f, 0.18f, 0.22f));
                    FillRect(10, 20, 54, 24, new Color(0.96f, 0.84f, 0.32f));
                    FillCircle(10f, 28f, 7f, new Color(0.68f, 0.12f, 0.16f));
                    break;
                case 8: // Ninja-Stirnband
                    FillRect(6, 24, 58, 40, new Color(0.16f, 0.18f, 0.24f));
                    FillRect(20, 22, 44, 42, new Color(0.78f, 0.82f, 0.88f));
                    FillCircle(32f, 32f, 4f, new Color(0.88f, 0.22f, 0.24f));
                    break;
                case 9: // Engel-Flügel
                    for (int i = 0; i < 20; i++)
                    {
                        float t = i / 19f;
                        FillCircle(24f - t * 16f, 22f + t * 22f, Mathf.Lerp(8f, 3f, t), new Color(0.95f, 0.98f, 1f));
                        FillCircle(40f + t * 16f, 22f + t * 22f, Mathf.Lerp(8f, 3f, t), new Color(0.95f, 0.98f, 1f));
                    }
                    break;
                case 12: // Zylinder-Hut
                    FillRect(8, 12, 56, 20, new Color(0.16f, 0.16f, 0.20f));
                    FillRect(18, 20, 46, 52, new Color(0.24f, 0.24f, 0.28f));
                    FillRect(18, 20, 46, 27, new Color(0.86f, 0.22f, 0.24f));
                    FillRect(29, 20, 35, 27, new Color(0.96f, 0.82f, 0.24f));
                    break;
                case 13: // Katzen-Ohren
                    for (int i = 0; i < 22; i++)
                    {
                        float t = i / 21f;
                        int half = Mathf.RoundToInt(Mathf.Lerp(9f, 1f, t));
                        FillRect(18 - half, 18 + i, 18 + half, 18 + i, new Color(0.96f, 0.56f, 0.78f));
                        FillRect(46 - half, 18 + i, 46 + half, 18 + i, new Color(0.96f, 0.56f, 0.78f));
                        if (i > 3 && i < 16)
                        {
                            int inH = Mathf.Max(1, half - 4);
                            FillRect(18 - inH, 18 + i, 18 + inH, 18 + i, new Color(1f, 0.84f, 0.92f));
                            FillRect(46 - inH, 18 + i, 46 + inH, 18 + i, new Color(1f, 0.84f, 0.92f));
                        }
                    }
                    break;
                case 14: // Samurai-Kamm
                    FillRect(22, 14, 42, 24, new Color(0.22f, 0.22f, 0.26f));
                    for (int i = 0; i < 24; i++)
                    {
                        float t = i / 23f;
                        FillCircle(26f - t * 14f, 22f + t * 28f, 3.5f, new Color(0.94f, 0.76f, 0.24f));
                        FillCircle(38f + t * 14f, 22f + t * 28f, 3.5f, new Color(0.94f, 0.76f, 0.24f));
                    }
                    FillCircle(32f, 22f, 5f, new Color(0.92f, 0.22f, 0.22f));
                    break;
                case 15: // Sternen-Kranz
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 90f * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 20f;
                        float cy = 32f + Mathf.Sin(ang) * 20f;
                        FillCircle(cx, cy, 6.5f, new Color(0.76f, 0.88f, 1f));
                        FillCircle(cx, cy, 3f, Color.white);
                    }
                    break;
                case 16: // Energie-Kern
                case 17: // Schatten-Umhang
                {
                    Color ringCol = accIdx == 16 ? new Color(0.28f, 1f, 0.72f) : new Color(0.58f, 0.28f, 0.88f);
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 20f && d <= 27f) Plot(x, y, ringCol);
                        }
                    break;
                }
                default:
                    FillCircle(32f, 32f, 16f, Color.white);
                    break;
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
            _accCache[accIdx] = sp;
            return sp;
        }
    }
}
