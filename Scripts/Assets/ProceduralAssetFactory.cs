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
        public static Sprite WoodPlankFloorTileSprite => GetOrCreateWoodPlankTile("WoodPlankFloor_128", 128);
        public static Sprite StoneTileFloorSprite => GetOrCreateStoneFloorTile("StoneTileFloor_128", 128);
        public static Sprite CarpetTileSprite => GetOrCreateCarpetTile("CarpetTile_128", 128);
        public static Sprite MetalGrateFloorSprite => GetOrCreateMetalGrateTile("MetalGrateFloor_128", 128);
        public static Sprite ConcretePlazaTileSprite => GetOrCreateConcretePlazaTile("ConcretePlaza_128", 128);
        public static Sprite AsphaltRoadTileSprite => GetOrCreateAsphaltRoadTile("AsphaltRoad_128", 128);
        public static Sprite CobbleDirtGroundTileSprite => GetOrCreateCobbleDirtTile("CobbleDirtGround_128", 128);
        public static Sprite RuinsStoneTileSprite => GetOrCreateRuinsStoneTile("RuinsStone_128", 128);
        public static Sprite HazardStripeTileSprite => GetOrCreateHazardStripeTile("HazardStripe_64", 64);
        public static Sprite BrickWallTileSprite => GetOrCreateBrickWallTile("BrickWall_H_128", false);
        public static Sprite BrickWallTileVertSprite => GetOrCreateBrickWallTile("BrickWall_V_128", true);
        public static Sprite InteriorWallTileSprite => GetOrCreateInteriorWallTile("InteriorWall_H_64", false);
        public static Sprite InteriorWallTileVertSprite => GetOrCreateInteriorWallTile("InteriorWall_V_64", true);
        public static Sprite BunkerWallTileSprite => GetOrCreateBunkerWallTile("BunkerWall_H_128", false);
        public static Sprite BunkerWallTileVertSprite => GetOrCreateBunkerWallTile("BunkerWall_V_128", true);
        public static Sprite CaveWallTileSprite => GetOrCreateCaveWallTile("CaveWall_128", 128);
        public static Sprite FurnitureCrateTileSprite => GetOrCreateFurnitureCrateTile("FurnitureCrate_64", 64);
        public static Sprite WoodDoorPanelSprite => GetOrCreateDoorPanel("WoodDoor_H_96", false, false);
        public static Sprite WoodDoorPanelVertSprite => GetOrCreateDoorPanel("WoodDoor_V_96", true, false);
        public static Sprite BunkerDoorPanelSprite => GetOrCreateDoorPanel("BunkerDoor_H_96", false, true);
        public static Sprite BunkerDoorPanelVertSprite => GetOrCreateDoorPanel("BunkerDoor_V_96", true, true);
        public static Sprite WindowGlassSprite => GetOrCreateWindowGlass("WindowGlass_H_96", false);
        public static Sprite WindowGlassVertSprite => GetOrCreateWindowGlass("WindowGlass_V_96", true);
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
        public static Sprite GetCosmeticPreviewSprite(CosmeticCategory cat, int idx) => GetOrCreateCosmeticPreviewSprite(cat, idx);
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
                    if (def != null && def.id == "pistol_akimbo")
                    {
                        // Upper forward pistol
                        FillRect(tex, 42, 32, 13, 14, grip);
                        FillRect(tex, 54, 41, 10, 6, steelDark);
                        FillRect(tex, 40, 44, 46, 11, primaryHi);
                        FillRect(tex, 40, 44, 46, 3, primaryLo);
                        FillRect(tex, 58, 48, 8, 4, steelLight);
                        FillRect(tex, 81, 55, 4, 3, opticRed);
                        // Lower trailing pistol
                        FillRect(tex, 24, 9, 13, 14, grip);
                        FillRect(tex, 36, 18, 10, 6, steelDark);
                        FillRect(tex, 22, 21, 46, 11, primary);
                        FillRect(tex, 22, 21, 46, 3, primaryLo);
                        FillRect(tex, 40, 25, 8, 4, steelLight);
                        FillRect(tex, 63, 32, 4, 3, opticRed);
                        break;
                    }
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
                    if (def != null && def.id.Contains("sniper"))
                    {
                        FillRect(tex, 18, 10, 14, 22, wood); // sculpted revolver grip
                        FillRect(tex, 20, 13, 8, 14, woodDark);
                        FillRect(tex, 34, 25, 11, 7, steelDark);
                        FillRect(tex, 24, 31, 36, 13, primary); // revolver frame
                        FillRect(tex, 38, 32, 16, 12, steelLight); // cylinder
                        FillRect(tex, 41, 35, 10, 3, steelDark);
                        FillRect(tex, 60, 36, 48, 8, steel); // extra-long sniper barrel
                        FillRect(tex, 62, 41, 44, 3, steelLight);
                        FillRect(tex, 108, 34, 9, 12, steelDark); // heavy brake
                        // Top scope mount & optic
                        FillRect(tex, 42, 44, 4, 3, steelDark);
                        FillRect(tex, 66, 44, 4, 3, steelDark);
                        FillRect(tex, 37, 47, 38, 7, steelDark);
                        FillRect(tex, 34, 46, 5, 9, steel);
                        FillRect(tex, 73, 46, 6, 9, glass);
                        break;
                    }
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
                    bool isCombat = def != null && def.id.Contains("combat");
                    bool isHeavy = def != null && def.id.Contains("heavy");
                    bool isSlug = def != null && def.id.Contains("slug");
                    if (isCombat)
                    {
                        FillRect(tex, 7, 25, 25, 11, grip); // collapsible tactical stock
                        FillRect(tex, 7, 22, 5, 16, steelDark);
                        FillRect(tex, 32, 27, 38, 13, primary);
                        FillRect(tex, 36, 14, 10, 14, grip); // pistol grip
                        FillRect(tex, 44, 40, 15, 6, steelDark); // reflex optic
                        FillRect(tex, 49, 41, 5, 3, opticRed);
                        FillRect(tex, 70, 33, 46, 6, steelLight); // precision combat barrel
                        FillRect(tex, 68, 26, 36, 7, steelDark); // vented shroud
                        FillRect(tex, 77, 16, 8, 11, grip); // vertical foregrip
                        break;
                    }
                    if (isHeavy)
                    {
                        FillRect(tex, 7, 21, 24, 16, woodDark); // heavy stock
                        FillRect(tex, 7, 19, 5, 20, grip);
                        FillRect(tex, 31, 25, 40, 17, primary); // massive armored receiver
                        FillRect(tex, 31, 25, 40, 4, primaryLo);
                        FillRect(tex, 35, 39, 32, 3, primaryHi);
                        FillRect(tex, 71, 32, 42, 10, steel); // thick bull barrel
                        FillRect(tex, 68, 22, 34, 9, steelDark); // heavy ribbed pump
                        FillRect(tex, 108, 29, 9, 15, steelDark); // breacher choke
                        FillRect(tex, 113, 40, 3, 3, opticRed);
                        break;
                    }
                    if (isSlug)
                    {
                        FillRect(tex, 7, 23, 25, 13, primaryLo); // precision stock
                        FillRect(tex, 32, 27, 36, 13, primary);
                        FillRect(tex, 36, 14, 9, 14, grip);
                        FillRect(tex, 41, 40, 26, 7, steelDark); // prism scope
                        FillRect(tex, 62, 41, 6, 5, glass);
                        FillRect(tex, 68, 33, 52, 7, steelLight); // long rifled slug barrel
                        FillRect(tex, 66, 26, 36, 7, steelDark); // sleek forend
                        FillRect(tex, 114, 31, 7, 10, steelDark); // muzzle brake
                        break;
                    }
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
                    if (def != null && def.id.Contains("chainsaw"))
                    {
                        FillRect(tex, 12, 21, 14, 15, grip); // rear throttle handle
                        FillRect(tex, 16, 25, 6, 7, opticRed); // trigger
                        FillRect(tex, 24, 19, 34, 24, primary); // chainsaw motor body
                        FillRect(tex, 24, 19, 34, 5, primaryLo);
                        FillRect(tex, 28, 38, 26, 5, primaryHi);
                        FillRect(tex, 30, 26, 12, 9, steelDark); // cooling vents
                        FillRect(tex, 42, 43, 18, 5, steelDark); // wrap-around front bar
                        FillRect(tex, 54, 18, 6, 26, steelDark); // handguard
                        // Guide bar + toothed chain
                        FillRect(tex, 58, 26, 58, 11, steel);
                        FillRect(tex, 62, 29, 48, 5, steelLight);
                        DrawFilledCircle(tex, 114, 31, 6, steel);
                        for (int tx = 60; tx <= 114; tx += 7)
                        {
                            FillRect(tex, tx, 37, 4, 4, steelLight); // top chain teeth
                            FillRect(tex, tx + 3, 22, 4, 4, steelLight); // bottom chain teeth
                        }
                    }
                    else if (def != null && def.id.Contains("hammer"))
                    {
                        // Redesigned heavy tactical sledgehammer aligned cleanly along weapon axis
                        FillRect(tex, 10, 27, 74, 10, wood); // reinforced shaft
                        FillRect(tex, 10, 27, 74, 3, woodDark);
                        FillRect(tex, 10, 25, 24, 14, grip); // textured rubber grip
                        FillRect(tex, 8, 24, 4, 16, steelDark); // pommel cap
                        FillRect(tex, 74, 25, 10, 14, new Color(0.95f, 0.72f, 0.14f)); // steel/hazard overstrike collar
                        // Massive chamfered steel sledge head
                        FillRect(tex, 84, 10, 28, 44, steel);
                        FillRect(tex, 88, 7, 20, 50, steel);
                        FillRect(tex, 84, 46, 28, 8, steelLight); // top strike bevel
                        FillRect(tex, 84, 10, 28, 7, steelDark);  // bottom strike bevel
                        FillRect(tex, 91, 20, 14, 24, steelDark); // recessed side anvil cheek
                        FillRect(tex, 94, 24, 8, 16, new Color(0.95f, 0.72f, 0.14f)); // gold impact inlay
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

        private static float TileHash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7FFFFFFF) / 2147483647f;
            }
        }

        private static float PeriodicSmoothNoise(int x, int y, int w, int h, int cellSize, int seed)
        {
            int gx = w / cellSize;
            int gy = h / cellSize;
            float fx = (x % cellSize) / (float)cellSize;
            float fy = (y % cellSize) / (float)cellSize;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x0 = (x / cellSize) % gx;
            int y0 = (y / cellSize) % gy;
            int x1 = (x0 + 1) % gx;
            int y1 = (y0 + 1) % gy;

            float a = TileHash(x0, y0, seed);
            float b = TileHash(x1, y0, seed);
            float c = TileHash(x0, y1, seed);
            float d = TileHash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static Sprite CreateTiledSpriteFromPixels(string key, int w, int h, Color[] pixels, float pixelsPerUnit)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.SetPixels(pixels);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateWoodPlankTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];
            int plankH = 16; // 8 rows of planks per 128px tile (0.5m plank height at PPU 32)

            for (int y = 0; y < size; y++)
            {
                int row = y / plankH;
                int localY = y % plankH;
                int jointOffset = ((row * 47 + 19) % size);
                int halfSpan = size / 2;

                for (int x = 0; x < size; x++)
                {
                    int sx = (x + jointOffset) % size;
                    int segIdx = sx / halfSpan;
                    int localX = sx % halfSpan;

                    // Subtle per-plank tone variation
                    float plankTone = 0.87f + (TileHash(segIdx, row, 101) - 0.5f) * 0.14f;
                    // Flowing periodic wood grain along plank length
                    float nx = x / (float)size * Mathf.PI * 2f;
                    float ny = y / (float)size * Mathf.PI * 2f;
                    float grainWave = Mathf.Sin(localY * 0.85f + Mathf.Sin(nx * 2f + row * 1.7f) * 2.4f + Mathf.Cos(nx * 5f + ny) * 0.7f);
                    float fineFiber = (TileHash(x, y / 2, 107) - 0.5f) * 0.045f;
                    float lum = plankTone + grainWave * 0.042f + fineFiber;

                    // Plank bevels & dark recessed seams
                    bool horizSeam = localY == 0;
                    bool horizHighlight = localY == plankH - 1;
                    bool vertSeam = localX == 0;
                    if (horizSeam || vertSeam)
                        lum *= 0.54f;
                    else if (localY == 1 || localX == 1)
                        lum *= 0.86f;
                    else if (horizHighlight)
                        lum *= 1.07f;

                    // Subtle nail dots near plank ends
                    bool nearNailX = localX == 3 || localX == halfSpan - 4;
                    bool nearNailY = localY == 4 || localY == plankH - 5;
                    if (nearNailX && nearNailY)
                        lum *= 0.62f;

                    lum = Mathf.Clamp(lum, 0.35f, 1.0f);
                    // Slight warm-neutral tint so wood grain stays rich under SpriteRenderer tint
                    px[y * size + x] = new Color(lum, lum * 0.985f, lum * 0.96f, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateStoneFloorTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];
            int tileSz = 32; // 4x4 stone tiles per 128px (1m x 1m per tile at PPU 32)

            for (int y = 0; y < size; y++)
            {
                int ty = y / tileSz;
                int ly = y % tileSz;
                for (int x = 0; x < size; x++)
                {
                    int tx = x / tileSz;
                    int lx = x % tileSz;

                    float tileVar = 0.89f + (TileHash(tx, ty, 211) - 0.5f) * 0.10f;
                    float mottle = (PeriodicSmoothNoise(x, y, size, size, 16, 223) - 0.5f) * 0.09f;
                    float grain = (TileHash(x, y, 229) - 0.5f) * 0.04f;
                    float lum = tileVar + mottle + grain;

                    // Crisp grout mortar lines + subtle bevel highlight on top-left
                    if (lx == 0 || ly == 0)
                        lum *= 0.58f;
                    else if (lx == 1 || ly == 1)
                        lum *= 0.84f;
                    else if (lx == tileSz - 1 || ly == tileSz - 1)
                        lum *= 1.07f;

                    lum = Mathf.Clamp(lum, 0.38f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateCarpetTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Woven cross-hatch fabric threads
                    float weaveA = ((x + y) % 4 == 0) ? 0.055f : -0.025f;
                    float weaveB = (((x - y) & 3) == 0) ? 0.04f : -0.02f;
                    // Subtle repeating diamond rug motif (every 32px)
                    int dx = Mathf.Abs((x % 32) - 16);
                    int dy = Mathf.Abs((y % 32) - 16);
                    int manhattan = dx + dy;
                    float pattern = (manhattan == 12 || manhattan == 13) ? 0.09f : ((manhattan == 6) ? -0.06f : 0f);
                    float tuft = (TileHash(x, y, 307) - 0.5f) * 0.065f;

                    float lum = Mathf.Clamp(0.88f + weaveA + weaveB + pattern + tuft, 0.52f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateMetalGrateTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];
            int plateSz = 64; // 2x2 bolted steel panels

            for (int y = 0; y < size; y++)
            {
                int py = y / plateSz;
                int ly = y % plateSz;
                for (int x = 0; x < size; x++)
                {
                    int pxIdx = x / plateSz;
                    int lx = x % plateSz;

                    float baseTone = 0.86f + (TileHash(pxIdx, py, 401) - 0.5f) * 0.07f;
                    float brush = (TileHash(x / 3, y, 409) - 0.5f) * 0.045f;
                    float lum = baseTone + brush;

                    // Raised diamond-plate tread ribs (alternating 45° dashes)
                    int cellX = lx / 16;
                    int cellY = ly / 16;
                    int cx = lx % 16 - 8;
                    int cy = ly % 16 - 8;
                    bool flip = ((cellX + cellY) & 1) == 0;
                    int u = flip ? (cx + cy) : (cx - cy);
                    int v = flip ? (cx - cy) : (cx + cy);
                    if (Mathf.Abs(u) <= 5 && Mathf.Abs(v) <= 1)
                        lum += (v < 0 ? 0.13f : -0.08f);

                    // Plate seams & edge bevel
                    if (lx == 0 || ly == 0 || lx == plateSz - 1 || ly == plateSz - 1)
                        lum *= 0.52f;
                    else if (lx == 1 || ly == 1)
                        lum *= 1.09f;
                    else if (lx == plateSz - 2 || ly == plateSz - 2)
                        lum *= 0.80f;

                    // Corner rivets
                    int rx = Mathf.Min(lx, plateSz - 1 - lx);
                    int ry = Mathf.Min(ly, plateSz - 1 - ly);
                    float rDist = Mathf.Sqrt((rx - 6) * (rx - 6) + (ry - 6) * (ry - 6));
                    if (rDist < 2.2f)
                        lum = rDist < 1.1f ? 1.0f : 0.48f;

                    lum = Mathf.Clamp(lum, 0.34f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, Mathf.Min(1f, lum * 1.02f), 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateConcretePlazaTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];
            int slab = 64; // 2x2 concrete pavement slabs

            for (int y = 0; y < size; y++)
            {
                int sy = y / slab;
                int ly = y % slab;
                for (int x = 0; x < size; x++)
                {
                    int sx = x / slab;
                    int lx = x % slab;

                    float slabVar = 0.90f + (TileHash(sx, sy, 503) - 0.5f) * 0.06f;
                    float cloud = (PeriodicSmoothNoise(x, y, size, size, 16, 509) - 0.5f) * 0.10f;
                    float fine = (PeriodicSmoothNoise(x, y, size, size, 8, 521) - 0.5f) * 0.06f;
                    float aggregate = (TileHash(x, y, 523) - 0.5f) * 0.065f;
                    float lum = slabVar + cloud + fine + aggregate;

                    // Subtle expansion joints between slabs
                    if (lx == 0 || ly == 0)
                        lum *= 0.64f;
                    else if (lx == 1 || ly == 1)
                        lum *= 1.06f;

                    // Faint organic weathering crack line inside one slab
                    float crackWave = Mathf.Abs((lx - 26) + Mathf.Sin(ly * 0.22f) * 3.5f);
                    if (sx == 1 && sy == 0 && ly > 10 && ly < 48 && crackWave < 0.75f)
                        lum *= 0.72f;

                    lum = Mathf.Clamp(lum, 0.42f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 24f);
        }

        private static Sprite GetOrCreateAsphaltRoadTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)size * Mathf.PI * 2f;
                // Subtle longitudinal tire wear grooves
                float wheelTrack = (Mathf.Cos(ny * 2f) * 0.5f + 0.5f) * 0.045f;
                for (int x = 0; x < size; x++)
                {
                    float patch = (PeriodicSmoothNoise(x, y, size, size, 16, 601) - 0.5f) * 0.09f;
                    float grit = (TileHash(x, y, 607) - 0.5f) * 0.11f;
                    float pebble = TileHash(x, y, 613) > 0.94f ? 0.11f : (TileHash(x, y, 617) < 0.06f ? -0.10f : 0f);
                    float lum = Mathf.Clamp(0.88f + patch + grit + pebble - wheelTrack, 0.50f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateCobbleDirtTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];

            // Precompute periodic pebble/cobble centers
            const int pebbleCount = 36;
            Vector2[] centers = new Vector2[pebbleCount];
            float[] radii = new float[pebbleCount];
            float[] tones = new float[pebbleCount];
            for (int i = 0; i < pebbleCount; i++)
            {
                centers[i] = new Vector2(TileHash(i, 1, 701) * size, TileHash(i, 2, 709) * size);
                radii[i] = 3.2f + TileHash(i, 3, 719) * 5.2f;
                tones[i] = 0.84f + TileHash(i, 4, 727) * 0.18f;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float earth = (PeriodicSmoothNoise(x, y, size, size, 16, 733) - 0.5f) * 0.13f;
                    float fine = (PeriodicSmoothNoise(x, y, size, size, 8, 739) - 0.5f) * 0.08f;
                    float sand = (TileHash(x, y, 743) - 0.5f) * 0.08f;
                    float lum = 0.87f + earth + fine + sand;

                    // Embed rounded periodic pebbles/cobbles
                    for (int i = 0; i < pebbleCount; i++)
                    {
                        float dx = Mathf.Abs(x - centers[i].x);
                        if (dx > size * 0.5f) dx = size - dx;
                        float dy = Mathf.Abs(y - centers[i].y);
                        if (dy > size * 0.5f) dy = size - dy;
                        float r = radii[i];
                        float dSq = dx * dx + dy * dy;
                        if (dSq < r * r)
                        {
                            float d = Mathf.Sqrt(dSq) / r;
                            float shade = d > 0.78f ? 0.76f : (1.0f + (1f - d) * 0.08f);
                            lum = Mathf.Lerp(lum, tones[i] * shade, 0.65f);
                        }
                    }

                    lum = Mathf.Clamp(lum, 0.46f, 1.0f);
                    px[y * size + x] = new Color(lum, lum * 0.99f, lum * 0.96f, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 28f);
        }

        private static Sprite GetOrCreateRuinsStoneTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];
            int rowH = 32; // 4 irregular ashlar courses

            for (int y = 0; y < size; y++)
            {
                int row = y / rowH;
                int ly = y % rowH;
                int offset = (row * 37 + 11) % size;
                int stoneW = (row % 2 == 0) ? 42 : 32;

                for (int x = 0; x < size; x++)
                {
                    int sx = (x + offset) % size;
                    int colIdx = sx / stoneW;
                    int lx = sx % stoneW;

                    // Organic wobble on mortar edges so flagstones look hand-hewn
                    float wobbleX = Mathf.Sin(y * 0.35f + colIdx * 2.1f) * 1.1f;
                    float wobbleY = Mathf.Cos(x * 0.30f + row * 1.9f) * 1.1f;
                    bool mortar = (lx + wobbleX < 1.8f) || (ly + wobbleY < 1.8f);

                    float blockTone = 0.86f + (TileHash(colIdx, row, 809) - 0.5f) * 0.16f;
                    float rough = (PeriodicSmoothNoise(x, y, size, size, 8, 811) - 0.5f) * 0.12f;
                    float speck = (TileHash(x, y, 821) - 0.5f) * 0.06f;
                    float lum = blockTone + rough + speck;

                    if (mortar)
                        lum *= 0.50f;
                    else if (lx < 4 || ly < 4)
                        lum *= 0.88f;
                    else if (ly > rowH - 3)
                        lum *= 1.08f;

                    lum = Mathf.Clamp(lum, 0.34f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateHazardStripeTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int band = ((x + y) / 16) % 2;
                    float scuff = (TileHash(x, y, 853) - 0.5f) * 0.08f;
                    float lum = band == 0 ? Mathf.Clamp01(0.96f + scuff) : Mathf.Clamp01(0.24f + scuff * 0.5f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 48f);
        }

        private static Sprite GetOrCreateBrickWallTile(string key, bool vertical)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = vertical ? 64 : 128;
            int h = vertical ? 128 : 64;
            Color[] px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Map (u = along wall length, v = across wall thickness)
                    int u = vertical ? y : x;
                    int v = vertical ? x : y;
                    int uMax = 128;
                    int vMax = 64;

                    // 2 staggered brick courses across the wall cap (32px each in v, 32px wide in u)
                    int course = v / 32;
                    int lv = v % 32;
                    int su = (u + course * 16) % uMax;
                    int brickIdx = su / 32;
                    int lu = su % 32;

                    float brickTone = 0.90f + (TileHash(brickIdx, course, 907) - 0.5f) * 0.16f;
                    float stoneGrain = (PeriodicSmoothNoise(x, y, w, h, 8, 911) - 0.5f) * 0.10f;
                    float grit = (TileHash(x, y, 919) - 0.5f) * 0.06f;
                    float lum = brickTone + stoneGrain + grit;

                    // Crisp mortar seams between bricks
                    if (lu <= 1 || lv <= 1)
                        lum *= 0.56f;
                    else if (lu == 2 || lv == 2)
                        lum *= 0.88f;
                    else if (lv >= 29)
                        lum *= 1.08f;

                    // Subtle architectural wall-cap edge shading (consistent top-left lighting)
                    if (v < 3 || v >= vMax - 3)
                        lum *= 0.62f;
                    else if (v >= vMax - 6)
                        lum *= 1.07f;

                    lum = Mathf.Clamp(lum, 0.34f, 1.0f);
                    px[y * w + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, w, h, px, 48f);
        }

        private static Sprite GetOrCreateInteriorWallTile(string key, bool vertical)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int size = 64;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int u = vertical ? y : x;
                    int v = vertical ? x : y;

                    float stucco = (PeriodicSmoothNoise(x, y, size, size, 8, 941) - 0.5f) * 0.07f;
                    float fine = (TileHash(x, y, 947) - 0.5f) * 0.045f;
                    float lum = 0.93f + stucco + fine;

                    // Faint drywall panel seam every 64px along wall
                    if (u == 0) lum *= 0.82f;

                    // Crisp baseboard / cap edge trim
                    if (v < 4 || v >= size - 4)
                        lum *= 0.66f;
                    else if (v >= size - 8)
                        lum *= 1.06f;

                    lum = Mathf.Clamp(lum, 0.45f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 64f);
        }

        private static Sprite GetOrCreateBunkerWallTile(string key, bool vertical)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = vertical ? 64 : 128;
            int h = vertical ? 128 : 64;
            Color[] px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int u = vertical ? y : x;
                    int v = vertical ? x : y;
                    int segIdx = u / 64;
                    int lu = u % 64;

                    float armorTone = 0.89f + (TileHash(segIdx, 0, 971) - 0.5f) * 0.09f;
                    float concrete = (PeriodicSmoothNoise(x, y, w, h, 8, 977) - 0.5f) * 0.09f;
                    float grit = (TileHash(x, y, 983) - 0.5f) * 0.05f;
                    float lum = armorTone + concrete + grit;

                    // Heavy armor plate expansion groove + center rib
                    if (lu <= 2 || lu >= 62)
                        lum *= 0.52f;
                    else if (lu == 3)
                        lum *= 1.08f;

                    // Thick beveled wall border
                    if (v < 5 || v >= 59)
                        lum *= 0.54f;
                    else if (v >= 54)
                        lum *= 1.10f;
                    else if (v == 31 || v == 32)
                        lum *= 0.78f; // central reinforced rib seam

                    // Steel bolt heads near segment corners
                    int bu = Mathf.Min(lu, 63 - lu);
                    int bv = Mathf.Min(v, 63 - v);
                    float bDist = Mathf.Sqrt((bu - 10) * (bu - 10) + (bv - 12) * (bv - 12));
                    if (bDist < 2.6f)
                        lum = bDist < 1.3f ? 1.0f : 0.45f;

                    lum = Mathf.Clamp(lum, 0.32f, 1.0f);
                    px[y * w + x] = new Color(lum, lum, Mathf.Min(1f, lum * 1.02f), 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, w, h, px, 48f);
        }

        private static Sprite GetOrCreateCaveWallTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)size * Mathf.PI * 2f;
                    float ny = y / (float)size * Mathf.PI * 2f;
                    // Diagonal fractured basalt/bedrock strata
                    float ridge = Mathf.Abs(Mathf.Sin(nx * 2f + ny * 3f + PeriodicSmoothNoise(x, y, size, size, 16, 1009) * 3.2f));
                    float macro = (PeriodicSmoothNoise(x, y, size, size, 32, 1013) - 0.5f) * 0.24f;
                    float mid = (PeriodicSmoothNoise(x, y, size, size, 8, 1019) - 0.5f) * 0.14f;
                    float speckle = (TileHash(x, y, 1021) - 0.5f) * 0.08f;

                    float lum = 0.80f + ridge * 0.22f + macro + mid + speckle;
                    // Deep dark rock fissures
                    if (ridge < 0.10f) lum *= 0.54f;

                    lum = Mathf.Clamp(lum, 0.30f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, Mathf.Min(1f, lum * 1.04f), 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 18f);
        }

        private static Sprite GetOrCreateFurnitureCrateTile(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = (PeriodicSmoothNoise(x, y, size, size, 8, 1051) - 0.5f) * 0.09f;
                    float fiber = (TileHash(x / 2, y, 1061) - 0.5f) * 0.05f;
                    float lum = 0.91f + grain + fiber;

                    // Horizontal slats
                    int slat = y % 16;
                    if (slat == 0) lum *= 0.72f;
                    else if (slat == 15) lum *= 1.06f;

                    // Framed crate/furniture rim & subtle inner shadow
                    bool outer = x < 4 || x >= size - 4 || y < 4 || y >= size - 4;
                    bool innerRim = !outer && (x < 6 || x >= size - 6 || y < 6 || y >= size - 6);
                    if (outer)
                        lum *= (x < 2 || y < 2) ? 0.68f : 0.86f;
                    else if (innerRim)
                        lum *= 0.76f;

                    lum = Mathf.Clamp(lum, 0.38f, 1.0f);
                    px[y * size + x] = new Color(lum, lum, lum, 1f);
                }
            }
            return CreateTiledSpriteFromPixels(key, size, size, px, 32f);
        }

        private static Sprite GetOrCreateDoorPanel(string key, bool vertical, bool isBunker)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = vertical ? 24 : 96;
            int h = vertical ? 96 : 24;
            Color[] px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int u = vertical ? y : x; // 0..95 along door length
                    int v = vertical ? x : y; // 0..23 across door thickness
                    bool border = u < 2 || u >= 94 || v < 2 || v >= 22;

                    float lum;
                    if (isBunker)
                    {
                        lum = 0.84f + (TileHash(x / 2, y / 2, 1103) - 0.5f) * 0.06f;
                        // Armor panel seams
                        if (u == 31 || u == 32 || u == 63 || u == 64) lum *= 0.58f;
                        if (v == 11 || v == 12) lum *= 0.78f;
                        // Heavy edge bevel & rivets
                        if (border) lum *= 0.45f;
                        else if (v >= 19) lum *= 1.12f;
                        else if (v <= 4) lum *= 0.76f;
                        if ((u == 8 || u == 87 || u == 47) && (v == 6 || v == 17)) lum = 1.0f;
                    }
                    else
                    {
                        // Wooden door planks + dark frame + hinge metal straps at hinge side (u near 0..14)
                        float grain = Mathf.Sin(v * 0.9f + u * 0.14f) * 0.05f + (TileHash(x, y / 2, 1117) - 0.5f) * 0.05f;
                        lum = 0.90f + grain;
                        if (v == 8 || v == 15) lum *= 0.74f; // wood lamination lines
                        if (u >= 3 && u <= 13 && (v >= 5 && v <= 18)) lum = 0.52f; // dark iron hinge plate
                        if (border) lum *= 0.50f;
                        else if (v >= 19) lum *= 1.08f;
                    }

                    lum = Mathf.Clamp(lum, 0.25f, 1.0f);
                    px[y * w + x] = new Color(lum, lum, lum, 1f);
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply();
            // FullRect with 9-slice border so the frame stays crisp when stretched to any door width
            Vector4 borderVec = vertical ? new Vector4(4, 6, 4, 6) : new Vector4(6, 4, 6, 4);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f, 0, SpriteMeshType.FullRect, borderVec);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateWindowGlass(string key, bool vertical)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = vertical ? 24 : 96;
            int h = vertical ? 96 : 24;
            Color[] px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int u = vertical ? y : x; // 0..95 along window span
                    int v = vertical ? x : y; // 0..23 across sill thickness
                    bool frame = u < 3 || u >= 93 || v < 3 || v >= 21;
                    if (frame)
                    {
                        px[y * w + x] = new Color(0.28f, 0.34f, 0.40f, 1f);
                        continue;
                    }

                    // Diagonal glossy sky-reflection streaks across the pane
                    int diag = (u + v * 2) % 36;
                    bool brightGlint = diag >= 8 && diag <= 12;
                    bool softGlint = diag >= 16 && diag <= 18;
                    float edgeHighlight = (v == 19 || v == 20) ? 0.14f : 0f;

                    float baseLum = 0.84f + edgeHighlight;
                    float alpha = 0.72f;
                    if (brightGlint)
                    {
                        baseLum = 1.0f;
                        alpha = 0.96f;
                    }
                    else if (softGlint)
                    {
                        baseLum = 0.95f;
                        alpha = 0.86f;
                    }
                    px[y * w + x] = new Color(baseLum, baseLum, 1f, alpha);
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply();
            Vector4 borderVec = vertical ? new Vector4(4, 5, 4, 5) : new Vector4(5, 4, 5, 4);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f, 0, SpriteMeshType.FullRect, borderVec);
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
                case 18: // Phönix-Flügel
                    for (int i = 0; i < 20; i++)
                    {
                        float t = i / 19f;
                        Color wingCol = Color.Lerp(new Color(1f, 0.34f, 0.08f), new Color(1f, 0.86f, 0.24f), t);
                        FillCircle(24f - t * 16f, 20f + t * 24f, Mathf.Lerp(8f, 3f, t), wingCol);
                        FillCircle(40f + t * 16f, 20f + t * 24f, Mathf.Lerp(8f, 3f, t), wingCol);
                    }
                    break;
                case 19: // Cyber-Antennen
                    FillRect(16, 12, 22, 42, new Color(0.20f, 0.24f, 0.30f));
                    FillRect(42, 12, 48, 42, new Color(0.20f, 0.24f, 0.30f));
                    FillCircle(19f, 46f, 6f, new Color(0.18f, 0.94f, 1f));
                    FillCircle(45f, 46f, 6f, new Color(0.18f, 0.94f, 1f));
                    FillCircle(19f, 46f, 2.5f, Color.white);
                    FillCircle(45f, 46f, 2.5f, Color.white);
                    break;
                case 20: // Platin-Tiara
                    FillRect(12, 18, 52, 28, new Color(0.84f, 0.92f, 1f));
                    FillRect(16, 28, 22, 40, new Color(0.92f, 0.96f, 1f));
                    FillRect(28, 28, 36, 48, new Color(0.95f, 0.98f, 1f));
                    FillRect(42, 28, 48, 40, new Color(0.92f, 0.96f, 1f));
                    FillCircle(32f, 26f, 5f, new Color(0.24f, 0.68f, 1f));
                    break;
                case 21: // Blitz-Kranz
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = (k * 90f + 45f) * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 20f;
                        float cy = 32f + Mathf.Sin(ang) * 20f;
                        FillCircle(cx, cy, 6.5f, new Color(0.32f, 0.86f, 1f));
                        FillCircle(cx, cy, 3f, new Color(1f, 0.94f, 0.45f));
                    }
                    break;
                case 22: // Mecha-Visier
                    FillRect(6, 20, 58, 44, new Color(0.24f, 0.26f, 0.30f));
                    FillRect(10, 26, 29, 38, new Color(1f, 0.68f, 0.14f));
                    FillRect(35, 26, 54, 38, new Color(1f, 0.68f, 0.14f));
                    FillRect(12, 33, 20, 36, Color.white);
                    FillRect(37, 33, 45, 36, Color.white);
                    break;
                case 23: // Dämonen-Flügel
                    for (int i = 0; i < 20; i++)
                    {
                        float t = i / 19f;
                        Color dCol = Color.Lerp(new Color(0.26f, 0.06f, 0.10f), new Color(0.84f, 0.12f, 0.20f), t);
                        FillCircle(25f - t * 18f, 24f + t * 22f, Mathf.Lerp(8f, 2.5f, t), dCol);
                        FillCircle(39f + t * 18f, 24f + t * 22f, Mathf.Lerp(8f, 2.5f, t), dCol);
                    }
                    break;
                case 24: // Runen-Zirkel
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * 60f * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 21f;
                        float cy = 32f + Mathf.Sin(ang) * 21f;
                        FillCircle(cx, cy, 4.5f, new Color(0.76f, 0.36f, 1f));
                        FillCircle(cx, cy, 2f, Color.white);
                    }
                    break;
                case 25: // Drachen-Hörner
                    for (int i = 0; i < 26; i++)
                    {
                        float t = i / 25f;
                        float r = Mathf.Lerp(8f, 1.8f, t);
                        Color dc = Color.Lerp(new Color(0.22f, 0.16f, 0.12f), new Color(0.98f, 0.68f, 0.16f), t);
                        FillCircle(20f - t * 13f, 12f + t * 40f, r, dc);
                        FillCircle(44f + t * 13f, 12f + t * 40f, r, dc);
                    }
                    break;
                case 26: // Nova-Reaktor
                {
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 21f && d <= 27f) Plot(x, y, new Color(1f, 0.72f, 0.18f));
                            else if (d >= 13f && d <= 17f) Plot(x, y, new Color(0.38f, 0.94f, 1f));
                        }
                    FillCircle(32f, 32f, 5f, Color.white);
                    break;
                }
                case 27: // Götter-Aura
                {
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 22f && d <= 27f) Plot(x, y, new Color(1f, 0.92f, 0.52f));
                        }
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 90f * Mathf.Deg2Rad;
                        FillCircle(32f + Mathf.Cos(ang) * 24f, 32f + Mathf.Sin(ang) * 24f, 5f, Color.white);
                    }
                    FillRect(22, 26, 42, 34, new Color(1f, 0.86f, 0.24f));
                    break;
                }
                case 28: // Taktik-Helm
                    FillCircle(32f, 30f, 18f, new Color(0.28f, 0.36f, 0.24f));
                    FillRect(12, 22, 52, 28, new Color(0.16f, 0.18f, 0.18f));
                    FillCircle(24f, 38f, 5f, new Color(0.32f, 0.98f, 0.42f));
                    FillCircle(40f, 38f, 5f, new Color(0.32f, 0.98f, 0.42f));
                    break;
                case 29: // Feuer-Kranz
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * 60f * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 21f;
                        float cy = 32f + Mathf.Sin(ang) * 21f;
                        FillCircle(cx, cy, 6f, new Color(1f, 0.42f, 0.08f));
                        FillCircle(cx, cy, 3f, new Color(1f, 0.90f, 0.30f));
                    }
                    break;
                case 30: // Kryo-Visier
                    FillRect(6, 20, 58, 44, new Color(0.16f, 0.24f, 0.32f));
                    FillRect(10, 25, 54, 39, new Color(0.36f, 0.94f, 1f));
                    FillRect(14, 33, 28, 37, Color.white);
                    break;
                case 31: // Fuchs-Ohren
                    for (int i = 0; i < 24; i++)
                    {
                        float t = i / 23f;
                        int half = Mathf.RoundToInt(Mathf.Lerp(9f, 1f, t));
                        FillRect(18 - half, 16 + i, 18 + half, 16 + i, new Color(0.96f, 0.48f, 0.14f));
                        FillRect(46 - half, 16 + i, 46 + half, 16 + i, new Color(0.96f, 0.48f, 0.14f));
                        if (i > 2 && i < 16)
                        {
                            int inH = Mathf.Max(1, half - 4);
                            FillRect(18 - inH, 16 + i, 18 + inH, 16 + i, new Color(0.98f, 0.94f, 0.88f));
                            FillRect(46 - inH, 16 + i, 46 + inH, 16 + i, new Color(0.98f, 0.94f, 0.88f));
                        }
                    }
                    break;
                case 32: // Donner-Flügel
                    for (int i = 0; i < 20; i++)
                    {
                        float t = i / 19f;
                        Color tc = Color.Lerp(new Color(0.24f, 0.78f, 1f), new Color(1f, 0.90f, 0.28f), t);
                        FillCircle(24f - t * 16f, 20f + t * 24f, Mathf.Lerp(8f, 3f, t), tc);
                        FillCircle(40f + t * 16f, 20f + t * 24f, Mathf.Lerp(8f, 3f, t), tc);
                    }
                    break;
                case 33: // Pharao-Krone
                    FillRect(12, 14, 52, 42, new Color(0.94f, 0.78f, 0.20f));
                    FillRect(14, 14, 20, 40, new Color(0.12f, 0.34f, 0.84f));
                    FillRect(44, 14, 50, 40, new Color(0.12f, 0.34f, 0.84f));
                    FillCircle(32f, 48f, 8f, new Color(1f, 0.86f, 0.24f));
                    FillCircle(32f, 44f, 4f, new Color(0.18f, 0.90f, 1f));
                    break;
                case 34: // Vampir-Kragen
                    FillRect(10, 20, 24, 50, new Color(0.22f, 0.05f, 0.10f));
                    FillRect(40, 20, 54, 50, new Color(0.22f, 0.05f, 0.10f));
                    FillRect(14, 14, 50, 24, new Color(0.56f, 0.08f, 0.16f));
                    FillCircle(32f, 18f, 6f, new Color(0.96f, 0.12f, 0.26f));
                    break;
                case 35: // Plasma-Heiligenschein
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float dx = (x - 32f) / 25f;
                            float dy = (y - 32f) / 11f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d >= 0.78f && d <= 1.0f) Plot(x, y, new Color(0.96f, 0.32f, 1f));
                            else if (d >= 0.48f && d <= 0.66f) Plot(x, y, new Color(0.28f, 0.96f, 1f));
                        }
                    break;
                case 36: // Orbital-Satelliten
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 21f && d <= 24f) Plot(x, y, new Color(0.42f, 0.86f, 1f));
                        }
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = (k * 120f + 30f) * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 22f;
                        float cy = 32f + Mathf.Sin(ang) * 22f;
                        FillCircle(cx, cy, 5f, new Color(0.84f, 0.90f, 0.98f));
                        FillCircle(cx, cy, 2.5f, new Color(0.26f, 0.94f, 1f));
                    }
                    break;
                case 37: // Mecha-Hörner
                    for (int i = 0; i < 24; i++)
                    {
                        float t = i / 23f;
                        FillCircle(28f - t * 20f, 22f + t * 26f, 4f, new Color(0.96f, 0.96f, 1f));
                        FillCircle(36f + t * 20f, 22f + t * 26f, 4f, new Color(0.96f, 0.96f, 1f));
                    }
                    FillRect(24, 16, 40, 26, new Color(0.88f, 0.20f, 0.22f));
                    FillCircle(32f, 22f, 4f, new Color(0.28f, 0.94f, 1f));
                    break;
                case 38: // Void-Portal
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 20f && d <= 27f) Plot(x, y, new Color(0.70f, 0.28f, 1f));
                            else if (d >= 12f && d <= 18f) Plot(x, y, new Color(0.18f, 0.06f, 0.30f));
                        }
                    FillCircle(32f, 32f, 6f, new Color(0.84f, 0.46f, 1f));
                    break;
                case 39: // Smaragd-Flügel
                    for (int i = 0; i < 20; i++)
                    {
                        float t = i / 19f;
                        Color ec = Color.Lerp(new Color(0.14f, 0.72f, 0.40f), new Color(0.48f, 1f, 0.74f), t);
                        FillCircle(24f - t * 16f, 20f + t * 24f, Mathf.Lerp(8f, 2.8f, t), ec);
                        FillCircle(40f + t * 16f, 20f + t * 24f, Mathf.Lerp(8f, 2.8f, t), ec);
                    }
                    break;
                case 40: // Ritter-Helm
                    FillRect(14, 12, 50, 44, new Color(0.66f, 0.72f, 0.80f));
                    FillRect(20, 26, 44, 32, new Color(0.12f, 0.14f, 0.18f));
                    FillRect(14, 36, 50, 40, new Color(0.96f, 0.80f, 0.24f));
                    FillCircle(32f, 50f, 9f, new Color(0.90f, 0.18f, 0.24f));
                    break;
                case 41: // Sonnen-Korona
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 16f && d <= 21f) Plot(x, y, new Color(1f, 0.82f, 0.18f));
                        }
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * 45f * Mathf.Deg2Rad;
                        FillCircle(32f + Mathf.Cos(ang) * 24f, 32f + Mathf.Sin(ang) * 24f, 4f, new Color(1f, 0.90f, 0.34f));
                    }
                    break;
                case 42: // Cyber-Samurai
                    FillRect(12, 16, 52, 34, new Color(0.14f, 0.16f, 0.24f));
                    FillRect(16, 20, 48, 26, new Color(1f, 0.22f, 0.38f));
                    for (int i = 0; i < 20; i++)
                    {
                        float t = i / 19f;
                        FillCircle(24f - t * 14f, 32f + t * 22f, 3.2f, new Color(0.22f, 0.96f, 1f));
                        FillCircle(40f + t * 14f, 32f + t * 22f, 3.2f, new Color(0.22f, 0.96f, 1f));
                    }
                    break;
                case 43: // Blut-Katana-Kranz
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 19f && d <= 23f) Plot(x, y, new Color(0.92f, 0.16f, 0.24f));
                        }
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = (k * 90f + 45f) * Mathf.Deg2Rad;
                        float cx = 32f + Mathf.Cos(ang) * 22f;
                        float cy = 32f + Mathf.Sin(ang) * 22f;
                        FillCircle(cx, cy, 5f, Color.white);
                        FillCircle(cx, cy, 2.5f, new Color(0.92f, 0.18f, 0.24f));
                    }
                    break;
                case 44: // Galaxie-Nebel
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 21f && d <= 26f) Plot(x, y, new Color(0.32f, 0.88f, 1f));
                            else if (d >= 14f && d <= 18f) Plot(x, y, new Color(1f, 0.42f, 0.88f));
                        }
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * 60f * Mathf.Deg2Rad;
                        FillCircle(32f + Mathf.Cos(ang) * 22f, 32f + Mathf.Sin(ang) * 22f, 3.5f, Color.white);
                    }
                    break;
                case 45: // Seraphim-Flügel
                    for (int i = 0; i < 22; i++)
                    {
                        float t = i / 21f;
                        Color sc = Color.Lerp(new Color(1f, 0.84f, 0.28f), new Color(1f, 0.98f, 0.86f), t);
                        FillCircle(24f - t * 18f, 18f + t * 28f, Mathf.Lerp(9f, 3f, t), sc);
                        FillCircle(40f + t * 18f, 18f + t * 28f, Mathf.Lerp(9f, 3f, t), sc);
                    }
                    break;
                case 46: // Kaiser-Krone
                    FillRect(10, 14, 54, 28, new Color(1f, 0.84f, 0.22f));
                    FillRect(12, 28, 20, 44, new Color(1f, 0.88f, 0.30f));
                    FillRect(26, 28, 38, 52, new Color(1f, 0.88f, 0.30f));
                    FillRect(44, 28, 52, 44, new Color(1f, 0.88f, 0.30f));
                    FillCircle(32f, 22f, 4.5f, new Color(0.28f, 0.94f, 1f));
                    FillCircle(18f, 21f, 3.5f, new Color(0.98f, 0.22f, 0.34f));
                    FillCircle(46f, 21f, 3.5f, new Color(0.98f, 0.22f, 0.34f));
                    break;
                case 47: // Apex-Singularität
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f));
                            if (d >= 22f && d <= 27f) Plot(x, y, new Color(0.32f, 0.96f, 1f));
                            else if (d >= 15f && d <= 19f) Plot(x, y, new Color(1f, 0.84f, 0.26f));
                        }
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * 60f * Mathf.Deg2Rad;
                        Color qc = (k % 3 == 0) ? new Color(0.32f, 0.96f, 1f) : (k % 3 == 1 ? new Color(1f, 0.36f, 0.86f) : new Color(1f, 0.88f, 0.28f));
                        FillCircle(32f + Mathf.Cos(ang) * 24f, 32f + Mathf.Sin(ang) * 24f, 4.5f, qc);
                    }
                    FillCircle(32f, 32f, 6f, Color.white);
                    break;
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

        private static readonly Dictionary<string, Sprite> _cosmeticPrevCache = new Dictionary<string, Sprite>();

        private static Sprite GetOrCreateCosmeticPreviewSprite(CosmeticCategory cat, int idx)
        {
            string key = $"{(int)cat}_{idx}";
            if (_cosmeticPrevCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int sz = 64;
            Texture2D tex = CreateTex(sz, sz);
            Color[] px = new Color[sz * sz];

            void Plot(int x, int y, Color c)
            {
                if (x < 0 || x >= sz || y < 0 || y >= sz) return;
                px[y * sz + x] = c;
            }
            void FillCircle(float cx, float cy, float r, Color c)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r));
                int x1 = Mathf.Min(sz - 1, Mathf.CeilToInt(cx + r));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r));
                int y1 = Mathf.Min(sz - 1, Mathf.CeilToInt(cy + r));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                        if (d <= r)
                        {
                            float a = Mathf.Clamp01((r - d) * 1.4f + 0.35f) * c.a;
                            Color prev = px[y * sz + x];
                            px[y * sz + x] = new Color(
                                Mathf.Lerp(prev.r, c.r, a),
                                Mathf.Lerp(prev.g, c.g, a),
                                Mathf.Lerp(prev.b, c.b, a),
                                Mathf.Max(prev.a, a));
                        }
                    }
            }
            void FillRect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(sz - 1, y1); y++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(sz - 1, x1); x++)
                        px[y * sz + x] = c;
            }
            void DrawRing(float cx, float cy, float rIn, float rOut, Color c)
            {
                for (int y = 0; y < sz; y++)
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                        if (d >= rIn && d <= rOut) px[y * sz + x] = c;
                    }
            }

            var opt = CosmeticShopSystem.GetOption(cat, idx);
            Color c1 = opt.primaryColor;
            Color c2 = opt.secondaryColor;

            switch (cat)
            {
                case CosmeticCategory.KillFx:
                    DrawRing(32f, 32f, 20f, 24f, c1);
                    DrawRing(32f, 32f, 11f, 14f, c2);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * 45f * Mathf.Deg2Rad;
                        Color sc = k % 2 == 0 ? c1 : c2;
                        FillCircle(32f + Mathf.Cos(ang) * 25f, 32f + Mathf.Sin(ang) * 25f, 3.6f, sc);
                    }
                    FillCircle(32f, 32f, 6f, idx == 9 ? new Color(0.06f, 0.03f, 0.10f) : c2);
                    break;

                case CosmeticCategory.RunTrail:
                    for (int i = 0; i < 6; i++)
                    {
                        float t = i / 5f;
                        Color tc = idx == 10 ? Color.HSVToRGB(t * 0.85f, 0.95f, 1f) : Color.Lerp(c2, c1, t);
                        float cx = 12f + t * 38f;
                        float cy = 22f + Mathf.Sin(t * 4.5f) * 9f;
                        FillCircle(cx, cy, Mathf.Lerp(3.2f, 7.5f, t), tc);
                    }
                    break;

                case CosmeticCategory.DashTrail:
                    for (int i = 0; i < 4; i++)
                    {
                        float t = i / 3f;
                        Color dc = Color.Lerp(c2, c1, t);
                        dc.a = Mathf.Lerp(0.32f, 0.95f, t);
                        FillCircle(14f + t * 32f, 32f, 8f + t * 5f, dc);
                    }
                    FillRect(14, 30, 50, 34, c2);
                    break;

                case CosmeticCategory.Crosshair:
                {
                    if (idx == 1) // Präzisions-Punkt
                    {
                        FillCircle(32f, 32f, 5.5f, c1);
                    }
                    else if (idx == 3 || idx == 6 || idx == 8) // Ring styles
                    {
                        DrawRing(32f, 32f, 16f, 20f, c1);
                        if (idx == 6) DrawRing(32f, 32f, 9f, 12f, c2);
                        FillCircle(32f, 32f, 3.2f, c2);
                        if (idx == 8)
                        {
                            for (int s = -18; s <= 18; s++)
                            {
                                if (Mathf.Abs(s) < 7) continue;
                                Plot(32 + s, 32 + s, c2); Plot(32 + s, 32 - s, c2);
                                Plot(32 + s, 33 + s, c2); Plot(32 + s, 31 - s, c2);
                            }
                        }
                    }
                    else if (idx == 4) // X-Jäger
                    {
                        for (int s = -20; s <= 20; s++)
                        {
                            if (Mathf.Abs(s) < 6) continue;
                            FillRect(31 + s, 31 + s, 33 + s, 33 + s, c1);
                            FillRect(31 + s, 31 - s, 33 + s, 33 - s, c1);
                        }
                        FillCircle(32f, 32f, 3f, c2);
                    }
                    else if (idx == 5) // Neon-Viereck
                    {
                        FillRect(14, 14, 50, 17, c1);
                        FillRect(14, 47, 50, 50, c1);
                        FillRect(14, 14, 17, 50, c1);
                        FillRect(47, 14, 50, 50, c1);
                        FillCircle(32f, 32f, 3f, c2);
                    }
                    else // Standard / Offenes Kreuz / Laser-Sniper
                    {
                        int thick = idx == 7 ? 1 : 2;
                        FillRect(32 - thick, 40, 32 + thick, 54, c1);
                        FillRect(32 - thick, 10, 32 + thick, 24, c1);
                        FillRect(10, 32 - thick, 24, 32 + thick, c1);
                        FillRect(40, 32 - thick, 54, 32 + thick, c1);
                        if (idx != 2) FillCircle(32f, 32f, 3f, c2);
                    }
                    break;
                }

                case CosmeticCategory.Tracer:
                    for (int x = 8; x <= 54; x++)
                    {
                        float t = (x - 8f) / 46f;
                        Color tc = idx == 9 ? Color.HSVToRGB(t * 0.9f, 0.95f, 1f) : Color.Lerp(c2, c1, t);
                        int halfH = Mathf.RoundToInt(Mathf.Lerp(1.5f, 5.5f, t));
                        FillRect(x, 32 - halfH, x, 32 + halfH, tc);
                    }
                    FillCircle(53f, 32f, 6f, Color.white);
                    break;

                default:
                    FillCircle(32f, 32f, 14f, c1);
                    break;
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
            _cosmeticPrevCache[key] = sp;
            return sp;
        }
    }
}
