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
            public static Sprite CaveWallTileSprite => GetOrCreateCaveWallTile("CaveWall_256", 256);
            public static Sprite BorderCliffDecalSprite => GetOrCreateBorderCliffDecal("BorderCliffDecal_192", 192);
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
            public static Sprite UpgradeStationSprite => GetOrCreateUpgradeStation("UpgradeStation");
            public static Sprite TreeTrunkSprite => GetOrCreateCircle("TreeTrunk_32", 32, false, 0f);
            public static Sprite TreeCanopySprite => GetTreeCanopySprite(0);
            public static Sprite CampfireSprite => GetOrCreateCampfire("Campfire_64");
            public static Sprite RockSprite => GetOrCreateRock("Rock_128", 128);
            public static Sprite ShieldPlaceableSprite => GetOrCreateShieldWall("ShieldWall_64", 64);
            public static Sprite HealCrossSprite => GetOrCreateHealIcon("HealCross_32", 32);
            public static Sprite ShieldFlaskSprite => GetOrCreateShieldFlask("ShieldFlask_32", 32);
            public static Sprite BulletSprite => GetOrCreateBullet("Bullet_48x16");
            public static Sprite RocketSprite => GetOrCreateRocket("Rocket_64x24");
            public static Sprite GrenadeSprite => GetOrCreateGrenadeSprite("Grenade_32");
            public static Sprite ShellCasingSprite => GetOrCreateShellCasing("ShellCasing_16x8");
            public static Sprite SparkSprite => GetOrCreateSpark("Spark_24x12");
            public static Sprite DebrisChunkSprite => GetOrCreateDebrisChunk("DebrisChunk_24");
            public static Sprite DamageCrackTile1Sprite => GetOrCreateDamageCrackTile("DamageCrack_Stage1_128", 1);
            public static Sprite DamageCrackTile2Sprite => GetOrCreateDamageCrackTile("DamageCrack_Stage2_128", 2);
            public static Sprite DamageCrackTile3Sprite => GetOrCreateDamageCrackTile("DamageCrack_Stage3_128", 3);
            public static Sprite GetDamageCrackSprite(int stage) =>
                stage <= 1 ? DamageCrackTile1Sprite : (stage == 2 ? DamageCrackTile2Sprite : DamageCrackTile3Sprite);
            public static Sprite GetMaskedDamageCrackSprite(int stage, Sprite maskSprite) =>
                GetOrCreateMaskedDamageCrack(Mathf.Clamp(stage, 1, 3), maskSprite);
            public static Sprite HitmarkerSprite => GetOrCreateHitmarker("Hitmarker_64");
            public static Sprite VignetteSprite => GetOrCreateVignette("DamageVignette_128");
            public static Sprite UiRoundedCardSprite => GetOrCreateRoundedRect("UI_RoundedCard_64", 64, 18f, 0.04f);
            public static Sprite UiRoundedButtonSprite => GetOrCreateRoundedRect("UI_RoundedBtn_64", 64, 12f, 0.10f);
            public static Sprite UiRoundedPillSprite => GetOrCreateRoundedRect("UI_RoundedPill_48", 48, 22f, 0.06f);
            public static Sprite UiFocusFrameSprite => GetOrCreateRoundedFrame("UI_FocusFrame_64", 64, 15f, 3.6f);
            public static Sprite UiShineSweepSprite => GetOrCreateShineSweep("UI_ShineSweep_128", 128);
            public static Sprite UiCrownSprite => GetOrCreateCrown("UI_Crown_64", 64);
            public static Sprite GetAccessoryPreviewSprite(int accIdx) => GetOrCreateAccessorySprite(accIdx);
            public static Sprite GetCosmeticPreviewSprite(CosmeticCategory cat, int idx) => GetOrCreateCosmeticPreviewSprite(cat, idx);
            public static Sprite BlackWhiteAuraSprite => GetOrCreateBlackWhiteAura("BW_Aura_64", 64);
            public static Sprite BlackWhiteBarSprite => GetOrCreateBlackWhiteBar("BW_Bar_64x8", 64, 8);
            public static Sprite RelicAuraSprite => GetOrCreateRelicAura("Relic_Aura_64", 64);
            public static Sprite RelicBarSprite => GetOrCreateRelicBar("Relic_Bar_64x8", 64, 8);

            public static Sprite GetWeaponIcon(WeaponCategory category) => GetDetailedWeaponSprite(category, null);

            public static Sprite GetDetailedWeaponSprite(WeaponCategory category, WeaponDefinition def)
            {
                string id = def != null ? def.id : "";
                string idPart = !string.IsNullOrEmpty(id) ? id : category.ToString();
                string key = $"DetailedWeapon_{idPart}";
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

                const int w = 128, h = 64;
                Texture2D tex = CreateTex(w, h);

                void Line(float x0, float y0, float x1, float y1, float halfW, Color col)
                {
                    int minX = Mathf.Max(2, Mathf.FloorToInt(Mathf.Min(x0, x1) - halfW - 1));
                    int maxX = Mathf.Min(w - 3, Mathf.CeilToInt(Mathf.Max(x0, x1) + halfW + 1));
                    int minY = Mathf.Max(2, Mathf.FloorToInt(Mathf.Min(y0, y1) - halfW - 1));
                    int maxY = Mathf.Min(h - 3, Mathf.CeilToInt(Mathf.Max(y0, y1) + halfW + 1));
                    Vector2 a = new Vector2(x0, y0);
                    Vector2 ab = new Vector2(x1 - x0, y1 - y0);
                    float abLenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);
                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int x = minX; x <= maxX; x++)
                        {
                            Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLenSq);
                            float d = Vector2.Distance(p, a + ab * t);
                            if (d <= halfW) tex.SetPixel(x, y, col);
                        }
                    }
                }

                void Ring(int cx, int cy, float rIn, float rOut, Color col)
                {
                    int rMax = Mathf.CeilToInt(rOut) + 1;
                    for (int y = Mathf.Max(2, cy - rMax); y <= Mathf.Min(h - 3, cy + rMax); y++)
                    {
                        for (int x = Mathf.Max(2, cx - rMax); x <= Mathf.Min(w - 3, cx + rMax); x++)
                        {
                            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                            if (d >= rIn && d <= rOut) tex.SetPixel(x, y, col);
                        }
                    }
                }

                void ClearRect(Texture2D t, int x, int y, int rw, int rh) => FillRect(t, x, y, rw, rh, Color.clear);

                Color primary = def != null ? def.bodyColor : new Color(0.28f, 0.30f, 0.34f);
                Color primaryHi = Color.Lerp(primary, Color.white, 0.30f);
                Color primaryLo = Color.Lerp(primary, Color.black, 0.32f);
                Color steel = new Color(0.35f, 0.38f, 0.43f);
                Color steelLight = new Color(0.68f, 0.72f, 0.78f);
                Color steelDark = new Color(0.15f, 0.17f, 0.20f);
                Color wood = new Color(0.54f, 0.34f, 0.18f);
                Color woodHi = new Color(0.68f, 0.45f, 0.25f);
                Color woodDark = new Color(0.34f, 0.20f, 0.10f);
                Color bakelite = new Color(0.66f, 0.30f, 0.14f);
                Color grip = new Color(0.13f, 0.14f, 0.16f);
                Color brass = new Color(0.92f, 0.74f, 0.24f);
                Color copper = new Color(0.84f, 0.46f, 0.22f);
                Color glass = new Color(0.36f, 0.86f, 1.0f);
                Color opticRed = new Color(0.98f, 0.24f, 0.22f);
                Color hazardYel = new Color(0.96f, 0.78f, 0.16f);
                Color accent = (def != null && def.accentColor.a > 0.1f) ? def.accentColor : glass;
                Color accentHi = Color.Lerp(accent, Color.white, 0.46f);
                bool customAccentHandled = false;

                switch (category)
                {
                    case WeaponCategory.Pistol:
                        if (id == "pistol_akimbo")
                        {
                            // Upper forward pistol (chrome/silver highlight)
                            Line(44f, 46f, 38f, 32f, 5.5f, grip);
                            FillRect(tex, 54, 41, 10, 6, steelDark);
                            FillRect(tex, 57, 43, 3, 3, steelLight);
                            FillRect(tex, 40, 44, 48, 12, primaryHi);
                            FillRect(tex, 40, 44, 48, 3, primaryLo);
                            FillRect(tex, 42, 53, 44, 3, Color.Lerp(primaryHi, Color.white, 0.25f));
                            FillRect(tex, 58, 49, 10, 4, steelLight);
                            for (int sx = 43; sx <= 51; sx += 3) FillRect(tex, sx, 48, 1, 6, steelDark);
                            FillRect(tex, 83, 56, 4, 3, opticRed);
                            // Lower trailing pistol
                            Line(27f, 23f, 21f, 9f, 5.5f, grip);
                            FillRect(tex, 37, 18, 10, 6, steelDark);
                            FillRect(tex, 40, 20, 3, 3, steelLight);
                            FillRect(tex, 23, 21, 48, 12, primary);
                            FillRect(tex, 23, 21, 48, 3, primaryLo);
                            FillRect(tex, 25, 30, 44, 3, primaryHi);
                            FillRect(tex, 41, 26, 10, 4, steelLight);
                            for (int sx = 26; sx <= 34; sx += 3) FillRect(tex, sx, 25, 1, 6, steelDark);
                            FillRect(tex, 66, 33, 4, 3, opticRed);
                        }
                        else if (id == "pistol_smart")
                        {
                            // Futuristic Smart-Link PK-9: cyber gyro chin + cyan HUD holo-optic
                            customAccentHandled = true;
                            Line(42f, 31f, 36f, 12f, 6.0f, grip);
                            FillRect(tex, 38, 15, 6, 12, accent); // glowing grip strip
                            FillRect(tex, 51, 24, 12, 7, steelDark);
                            FillRect(tex, 59, 25, 29, 7, steelDark); // bulky smart gyro under-chin
                            FillRect(tex, 64, 27, 18, 3, accent);
                            FillRect(tex, 34, 31, 56, 13, primary);
                            FillRect(tex, 34, 31, 56, 3, primaryLo);
                            FillRect(tex, 36, 41, 52, 3, primaryHi);
                            FillRect(tex, 52, 36, 28, 3, accentHi); // glowing slide rail
                            // Smart Holo HUD screen on top
                            FillRect(tex, 48, 44, 18, 7, steelDark);
                            FillRect(tex, 51, 46, 12, 4, accent);
                            FillRect(tex, 87, 34, 7, 8, steelLight); // split emitter muzzle
                        }
                        else if (id == "pistol_whisper")
                        {
                            // Slim matte stealth pistol + long stepped suppressor + tall iron sights
                            Line(37f, 31f, 32f, 12f, 5.5f, grip);
                            FillRect(tex, 46, 26, 11, 7, steelDark);
                            FillRect(tex, 50, 28, 3, 4, steelLight);
                            FillRect(tex, 30, 32, 46, 11, primary);
                            FillRect(tex, 30, 32, 46, 3, primaryLo);
                            FillRect(tex, 32, 40, 42, 2, primaryHi);
                            FillRect(tex, 48, 36, 9, 4, steel);
                            for (int sx = 33; sx <= 41; sx += 3) FillRect(tex, sx, 35, 1, 5, steelDark);
                            FillRect(tex, 33, 43, 4, 4, steelLight); // high rear sight
                            FillRect(tex, 70, 43, 4, 4, opticRed); // high front sight
                            // Long cylindrical tactical suppressor with heat bands
                            FillRect(tex, 76, 33, 38, 10, steelDark);
                            FillRect(tex, 78, 40, 34, 2, steel);
                            FillRect(tex, 84, 33, 3, 10, primaryLo);
                            FillRect(tex, 102, 33, 3, 10, steelLight);
                        }
                        else
                        {
                            // P9 Tactical + underbarrel laser module + crisp serrations
                            Line(41f, 31f, 35f, 12f, 6.2f, grip);
                            FillRect(tex, 38, 15, 6, 11, steelDark);
                            FillRect(tex, 50, 26, 12, 8, steelDark);
                            FillRect(tex, 54, 28, 3, 4, steelLight);
                            FillRect(tex, 64, 25, 16, 6, steelDark); // tactical rail laser
                            FillRect(tex, 77, 27, 3, 2, opticRed);
                            FillRect(tex, 33, 31, 52, 13, primary);
                            FillRect(tex, 33, 31, 52, 3, primaryLo);
                            FillRect(tex, 35, 41, 48, 3, primaryHi);
                            FillRect(tex, 55, 36, 10, 5, steelLight);
                            for (int sx = 36; sx <= 45; sx += 3) FillRect(tex, sx, 34, 1, 7, steelDark);
                            FillRect(tex, 36, 44, 4, 3, steelDark);
                            FillRect(tex, 79, 44, 4, 3, opticRed);
                        }
                        break;

                    case WeaponCategory.HeavyPistol:
                        if (id.Contains("sniper"))
                        {
                            // Sniper-Revolver .454: long target barrel + big scope + heavy revolver frame
                            Line(25f, 31f, 18f, 10f, 5.8f, wood);
                            FillRect(tex, 20, 14, 6, 12, woodDark);
                            FillRect(tex, 34, 25, 11, 7, steelDark);
                            FillRect(tex, 24, 31, 36, 13, primary);
                            FillRect(tex, 38, 32, 16, 12, steelLight); // fluted cylinder
                            FillRect(tex, 40, 34, 12, 2, steelDark);
                            FillRect(tex, 40, 39, 12, 2, steelDark);
                            FillRect(tex, 60, 36, 48, 8, steel); // long sniper barrel
                            FillRect(tex, 60, 31, 32, 5, steelDark); // full-length underlug
                            FillRect(tex, 62, 41, 44, 3, steelLight);
                            FillRect(tex, 108, 34, 10, 12, steelDark); // heavy brake
                            FillRect(tex, 42, 44, 4, 3, steelDark);
                            FillRect(tex, 68, 44, 4, 3, steelDark);
                            FillRect(tex, 36, 47, 42, 7, steelDark); // long eye-relief scope
                            FillRect(tex, 33, 46, 5, 9, steel);
                            FillRect(tex, 76, 46, 7, 9, glass);
                        }
                        else if (id == "hpistol_magnum")
                        {
                            // Desert Magnum .50 (iconic triangular wedge slide, heavy grip, NOT a revolver!)
                            Line(40f, 32f, 32f, 10f, 6.8f, grip);
                            FillRect(tex, 50, 26, 12, 8, steelDark);
                            FillRect(tex, 31, 31, 66, 16, primary); // thick blocky chrome frame
                            FillRect(tex, 31, 31, 66, 4, primaryLo);
                            FillRect(tex, 34, 44, 60, 3, primaryHi);
                            FillRect(tex, 60, 38, 12, 6, steelDark); // open ejection cut
                            FillRect(tex, 96, 33, 7, 13, steelDark); // angled barrel lip
                            for (int gx = 36; gx <= 46; gx += 3) FillRect(tex, gx, 36, 1, 8, steelDark);
                            FillRect(tex, 91, 47, 5, 3, opticRed);
                        }
                        else if (id == "hpistol_plasma")
                        {
                            // Helios Handkanone: split twin energy rails + glowing cyan plasma core
                            customAccentHandled = true;
                            Line(37f, 30f, 30f, 10f, 6.5f, grip);
                            FillRect(tex, 32, 13, 6, 13, accent); // glowing battery mag
                            FillRect(tex, 47, 25, 12, 7, steelDark);
                            FillRect(tex, 28, 30, 38, 15, primary);
                            FillRect(tex, 38, 34, 22, 7, accent); // glowing plasma core window
                            FillRect(tex, 41, 36, 16, 3, accentHi);
                            // Split upper & lower rails
                            FillRect(tex, 64, 40, 38, 6, steelLight);
                            FillRect(tex, 64, 29, 34, 6, steelDark);
                            FillRect(tex, 66, 35, 32, 4, accent);
                            FillRect(tex, 98, 33, 7, 9, accentHi); // glowing muzzle tips
                        }
                        else if (id == "hpistol_ricochet")
                        {
                            // Querschläger .44: brass/gold engraved revolver + glowing gold cylinder + wedge deflector brake
                            customAccentHandled = true;
                            Line(34f, 31f, 27f, 10f, 6.0f, woodDark);
                            FillRect(tex, 44, 25, 11, 7, steelDark);
                            FillRect(tex, 32, 31, 32, 14, primary);
                            FillRect(tex, 32, 42, 32, 3, brass);
                            FillRect(tex, 42, 33, 17, 11, accent); // glowing gold cylinder
                            FillRect(tex, 44, 37, 13, 2, woodDark);
                            FillRect(tex, 64, 35, 30, 8, brass); // gold-brass heavy barrel
                            FillRect(tex, 64, 32, 26, 3, steelDark);
                            // Angled wedge ricochet muzzle brake
                            FillRect(tex, 94, 32, 11, 14, steelDark);
                            FillRect(tex, 97, 34, 6, 10, accentHi);
                            FillRect(tex, 30, 44, 4, 4, brass); // hammer spur
                        }
                        else
                        {
                            // Iron Six-Shooter: classic curved wood grip, exposed hammer, silver 6-cylinder, ejector rod
                            Line(34f, 31f, 26f, 10f, 5.8f, wood);
                            FillRect(tex, 27, 14, 6, 12, woodDark);
                            FillRect(tex, 43, 25, 11, 7, steelDark);
                            FillRect(tex, 30, 43, 5, 4, steelLight); // hammer spur
                            FillRect(tex, 33, 31, 29, 13, primary);
                            FillRect(tex, 41, 32, 17, 12, steelLight); // 6-shot fluted cylinder
                            FillRect(tex, 43, 35, 13, 2, steelDark);
                            FillRect(tex, 43, 39, 13, 2, steelDark);
                            FillRect(tex, 62, 36, 36, 7, steel); // classic octagon barrel
                            FillRect(tex, 64, 41, 32, 2, steelLight);
                            FillRect(tex, 62, 32, 24, 3, steelDark); // under-barrel ejector rod
                            FillRect(tex, 94, 43, 3, 4, opticRed);
                        }
                        break;

                    case WeaponCategory.AutoPistol:
                        if (id == "apistol_viper")
                        {
                            // Viper Burst-3 (Beretta 93R): folding forward grip + 3-slot ported compensator
                            Line(38f, 31f, 32f, 12f, 5.5f, grip);
                            FillRect(tex, 37, 5, 8, 12, steelDark); // 21rd mag
                            FillRect(tex, 48, 26, 11, 7, steelDark);
                            Line(66f, 29f, 71f, 16f, 3.5f, grip); // iconic folding front grip!
                            FillRect(tex, 33, 32, 48, 13, primary);
                            FillRect(tex, 35, 42, 44, 3, primaryHi);
                            FillRect(tex, 54, 36, 10, 5, steelLight);
                            // Long ported burst compensator
                            FillRect(tex, 81, 33, 24, 10, steelDark);
                            FillRect(tex, 85, 36, 4, 5, steelLight);
                            FillRect(tex, 92, 36, 4, 5, steelLight);
                            FillRect(tex, 99, 36, 4, 5, steelLight);
                            FillRect(tex, 100, 43, 3, 3, opticRed);
                        }
                        else if (id == "apistol_vampire")
                        {
                            // Blutegel MP-7: crimson blood-vial tube + forward angled mag + spiked crimson muzzle
                            customAccentHandled = true;
                            Line(41f, 31f, 36f, 12f, 5.5f, grip);
                            Line(60f, 30f, 65f, 8f, 4.2f, steelDark); // angled MP-7 forward mag
                            FillRect(tex, 32, 31, 52, 13, primary);
                            FillRect(tex, 34, 41, 48, 3, primaryHi);
                            // Glowing crimson blood-vial chamber along top
                            FillRect(tex, 42, 44, 28, 7, steelDark);
                            FillRect(tex, 45, 45, 22, 5, accent);
                            FillRect(tex, 48, 47, 16, 2, accentHi);
                            // Needle fangs at muzzle
                            FillRect(tex, 84, 33, 18, 8, steelDark);
                            FillRect(tex, 96, 39, 9, 3, accent);
                            FillRect(tex, 96, 31, 9, 3, accent);
                        }
                        else if (id == "apistol_volt")
                        {
                            // Volt-Autopistole: cyan battery cell + twin electric shock prongs
                            customAccentHandled = true;
                            Line(38f, 31f, 33f, 11f, 5.5f, grip);
                            FillRect(tex, 37, 4, 9, 13, steelDark);
                            FillRect(tex, 39, 6, 4, 9, accent); // glowing cell strip
                            FillRect(tex, 49, 26, 11, 7, steelDark);
                            FillRect(tex, 33, 32, 52, 13, primary);
                            FillRect(tex, 52, 35, 22, 5, accent); // side arc capacitor
                            FillRect(tex, 55, 36, 16, 3, accentHi);
                            // Twin copper & cyan muzzle prongs
                            FillRect(tex, 85, 39, 18, 4, copper);
                            FillRect(tex, 85, 32, 18, 4, copper);
                            FillRect(tex, 98, 35, 8, 5, accentHi);
                        }
                        else
                        {
                            // G18 Auto-Pistol: blocky Glock slide, rear auto selector, long 24rd stick mag w/ brass strip
                            Line(39f, 31f, 33f, 12f, 5.8f, grip);
                            Line(35f, 15f, 29f, 3f, 4.2f, steelDark); // long protruding 24rd stick mag
                            FillRect(tex, 31, 6, 3, 7, brass);
                            FillRect(tex, 49, 26, 11, 7, steelDark);
                            FillRect(tex, 30, 39, 5, 5, opticRed); // rear full-auto selector switch
                            FillRect(tex, 33, 32, 54, 13, primary);
                            FillRect(tex, 33, 32, 54, 3, primaryLo);
                            FillRect(tex, 35, 42, 50, 3, primaryHi);
                            FillRect(tex, 57, 36, 11, 5, steelLight);
                            FillRect(tex, 64, 26, 16, 5, steelDark); // under-rail micro laser
                            FillRect(tex, 87, 35, 9, 6, steelDark);
                        }
                        break;

                    case WeaponCategory.SMG:
                        if (id == "smg_vector")
                        {
                            // Vector-9: iconic steep Kriss V-block receiver + angled mag + compact folding stock
                            Line(16f, 34f, 34f, 36f, 2.5f, steelDark);
                            FillRect(tex, 14, 26, 5, 14, grip);
                            FillRect(tex, 34, 28, 44, 13, primary);
                            FillRect(tex, 36, 38, 40, 3, primaryHi);
                            FillRect(tex, 35, 13, 10, 16, grip);
                            // Super-V housing + angled forward mag
                            FillRect(tex, 50, 18, 22, 13, primaryLo);
                            Line(58f, 24f, 51f, 6f, 4.6f, steelDark);
                            FillRect(tex, 46, 42, 14, 5, steelDark);
                            FillRect(tex, 50, 43, 6, 3, opticRed);
                            FillRect(tex, 78, 31, 18, 7, steel); // low-axis barrel
                            FillRect(tex, 96, 32, 8, 5, steelDark);
                        }
                        else if (id == "smg_cryo")
                        {
                            // Frostbiss P90: unmistakable bullpup thumbhole body + horizontal TOP icy magazine!
                            customAccentHandled = true;
                            FillRect(tex, 14, 22, 24, 18, primary); // bullpup rear body
                            FillRect(tex, 14, 20, 5, 22, grip);
                            FillRect(tex, 36, 22, 46, 18, primary);
                            FillRect(tex, 36, 22, 46, 4, primaryLo);
                            ClearRect(tex, 28, 25, 10, 7); // P90 thumbhole cutout!
                            ClearRect(tex, 49, 25, 10, 7); // forward grip cutout!
                            // Iconic horizontal TOP translucent magazine filled with frost cells
                            FillRect(tex, 26, 40, 54, 7, steelDark);
                            FillRect(tex, 30, 41, 46, 5, accent);
                            for (int cx = 33; cx <= 72; cx += 6) FillRect(tex, cx, 42, 3, 3, accentHi);
                            FillRect(tex, 42, 47, 14, 5, steelDark); // top reflex sight
                            FillRect(tex, 46, 48, 6, 3, glass);
                            FillRect(tex, 82, 31, 16, 7, steelLight); // frost barrel
                            FillRect(tex, 96, 30, 7, 9, accentHi);
                        }
                        else if (id == "smg_plasma")
                        {
                            // Hyperion Plasma-SMG: glowing plasma cell core + split cooling shroud
                            customAccentHandled = true;
                            Line(16f, 34f, 34f, 38f, 2.5f, steel);
                            FillRect(tex, 14, 25, 5, 16, grip);
                            FillRect(tex, 34, 27, 46, 15, primary);
                            FillRect(tex, 36, 39, 42, 3, primaryHi);
                            FillRect(tex, 37, 13, 10, 15, grip);
                            FillRect(tex, 54, 13, 15, 14, steelDark); // glowing plasma cell mag
                            FillRect(tex, 57, 16, 9, 8, accent);
                            FillRect(tex, 59, 18, 5, 4, accentHi);
                            FillRect(tex, 48, 43, 14, 6, steelDark);
                            FillRect(tex, 51, 44, 8, 4, accent);
                            FillRect(tex, 80, 30, 22, 10, steelDark);
                            FillRect(tex, 83, 34, 16, 3, accentHi); // glowing muzzle rail
                        }
                        else
                        {
                            // MP-45 Tactical: classic curved MP5 mag, perforated forearm, vertical grip, wire stock
                            FillRect(tex, 13, 34, 21, 5, steelLight); // collapsing wire stock bars
                            FillRect(tex, 13, 25, 5, 16, grip);
                            FillRect(tex, 34, 28, 42, 13, primary);
                            FillRect(tex, 34, 28, 42, 3, primaryLo);
                            FillRect(tex, 37, 12, 10, 16, grip);
                            // Curved 30rd SMG mag
                            Line(56f, 28f, 61f, 8f, 4.5f, steelDark);
                            FillRect(tex, 39, 42, 5, 4, steel); // classic rear drum sight
                            FillRect(tex, 49, 41, 14, 6, steelDark); // red dot
                            FillRect(tex, 53, 42, 6, 3, glass);
                            FillRect(tex, 76, 28, 22, 11, steelDark); // wide handguard + vertical foregrip
                            FillRect(tex, 82, 17, 7, 11, grip);
                            FillRect(tex, 98, 32, 11, 6, steel); // tri-lug barrel
                        }
                        break;

                    case WeaponCategory.AssaultRifle:
                        if (id.Contains("ak"))
                        {
                            // AK-74 Heavy: wooden buttstock + wooden handguard + curved orange Bakelite mag + slanted brake
                            FillRect(tex, 7, 21, 25, 15, wood);
                            FillRect(tex, 7, 21, 25, 4, woodDark);
                            FillRect(tex, 10, 33, 20, 3, woodHi);
                            FillRect(tex, 7, 19, 5, 17, grip);
                            FillRect(tex, 32, 27, 40, 14, steelDark); // steel receiver
                            FillRect(tex, 34, 38, 36, 4, steel); // ribbed top cover
                            Line(39f, 27f, 34f, 12f, 4.8f, woodDark); // AK wood/bakelite grip
                            Line(57f, 27f, 65f, 8f, 5.2f, bakelite); // iconic curved Bakelite magazine!
                            FillRect(tex, 72, 28, 23, 12, wood); // wood handguard + gas tube
                            FillRect(tex, 73, 37, 21, 4, woodHi);
                            FillRect(tex, 95, 33, 21, 4, steel);
                            FillRect(tex, 109, 37, 4, 6, steelDark); // hooded AK front sight
                            FillRect(tex, 115, 31, 8, 8, steelDark); // slanted AK-74 muzzle brake
                        }
                        else if (id.Contains("scar"))
                        {
                            // SCAR-L Precision: desert tan chunky Ugg-boot stock, monolithic upper, EOTech, straight mag
                            FillRect(tex, 7, 20, 25, 17, primary); // Ugg-boot folding stock
                            FillRect(tex, 10, 34, 20, 4, primaryHi);
                            FillRect(tex, 7, 19, 5, 18, grip);
                            FillRect(tex, 32, 28, 58, 15, primary); // monolithic SCAR upper
                            FillRect(tex, 32, 28, 58, 4, primaryLo);
                            FillRect(tex, 34, 41, 54, 3, steelLight); // full-length picatinny
                            FillRect(tex, 44, 44, 18, 6, steelDark); // EOTech optic
                            FillRect(tex, 49, 45, 7, 4, glass);
                            FillRect(tex, 35, 13, 10, 16, grip);
                            FillRect(tex, 54, 10, 11, 18, primaryLo); // SCAR mag
                            FillRect(tex, 76, 18, 8, 10, grip); // angled foregrip
                            FillRect(tex, 90, 33, 24, 5, steel);
                            FillRect(tex, 113, 31, 8, 9, steelDark); // tri-prong flash hider
                        }
                        else if (id == "ar_pulse")
                        {
                            // Puls-Gewehr X-12: futuristic split twin accelerator rails + glowing cyan energy mag
                            customAccentHandled = true;
                            FillRect(tex, 7, 24, 25, 14, primary);
                            FillRect(tex, 7, 22, 5, 16, grip);
                            FillRect(tex, 32, 27, 44, 15, primary);
                            FillRect(tex, 34, 39, 40, 3, primaryHi);
                            FillRect(tex, 36, 13, 10, 15, grip);
                            Line(57f, 27f, 62f, 10f, 4.8f, steelDark);
                            FillRect(tex, 57, 14, 6, 10, accent); // glowing mag core
                            FillRect(tex, 44, 43, 20, 6, steelDark);
                            FillRect(tex, 50, 44, 10, 4, accent);
                            // Split sci-fi accelerator barrel
                            FillRect(tex, 76, 38, 38, 5, steelLight);
                            FillRect(tex, 76, 28, 34, 5, steelDark);
                            FillRect(tex, 76, 33, 36, 5, accent);
                            FillRect(tex, 80, 34, 28, 2, accentHi);
                        }
                        else if (id == "ar_inferno")
                        {
                            // Inferno-Sturmgewehr: volcanic crimson AR + underslung pressurized orange flame canister!
                            customAccentHandled = true;
                            FillRect(tex, 7, 23, 25, 14, primary);
                            FillRect(tex, 7, 21, 5, 16, grip);
                            FillRect(tex, 32, 27, 42, 14, primary);
                            FillRect(tex, 32, 27, 42, 3, primaryLo);
                            FillRect(tex, 36, 13, 10, 15, grip);
                            Line(56f, 27f, 60f, 10f, 4.5f, steelDark);
                            FillRect(tex, 44, 42, 16, 6, steelDark);
                            FillRect(tex, 49, 43, 6, 3, accent);
                            // Fiery vented shroud + underslung mini fuel tank!
                            FillRect(tex, 74, 30, 28, 11, steelDark);
                            for (int vx = 77; vx <= 97; vx += 5) FillRect(tex, vx, 34, 3, 4, accent);
                            FillRect(tex, 76, 21, 22, 8, new Color(0.84f, 0.24f, 0.14f));
                            FillRect(tex, 79, 24, 16, 3, accentHi);
                            FillRect(tex, 102, 33, 16, 5, steel);
                            FillRect(tex, 114, 30, 8, 11, accent); // glowing heated muzzle prongs
                        }
                        else if (id == "relic_chronoar")
                        {
                            // Chrono-Astrolabium (Relic): Schwebender Sonnenring-Zepter ohne Waffen-Silhouette
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            Color goldHi = new Color(1.0f, 0.96f, 0.65f);
                            // Ornate sun-bronze scepter shaft
                            FillRect(tex, 10, 29, 44, 6, primaryLo);
                            FillRect(tex, 12, 31, 40, 2, relicSunYel);
                            DrawFilledCircle(tex, 12, 32, 6, relicSunYel);
                            DrawFilledCircle(tex, 12, 32, 3, relicViolet);
                            // Winged astrolabe cradle
                            Line(44f, 32f, 62f, 52f, 3.8f, primary);
                            Line(44f, 32f, 62f, 12f, 3.8f, primary);
                            // Concentric floating astrolabe sun-rings
                            Ring(74, 32, 16f, 21f, primary);
                            Ring(74, 32, 18f, 20f, relicSunYel);
                            Ring(74, 32, 10f, 13f, relicViolet);
                            DrawFilledCircle(tex, 74, 32, 7, new Color(0.18f, 0.05f, 0.32f));
                            DrawFilledCircle(tex, 74, 32, 5, relicViolet);
                            DrawFilledCircle(tex, 74, 32, 2, goldHi);
                            // Floating solar pointer prongs ahead of the ring
                            Line(94f, 44f, 114f, 36f, 3.2f, relicSunYel);
                            Line(94f, 20f, 114f, 28f, 3.2f, relicSunYel);
                            DrawFilledCircle(tex, 117, 32, 4, goldHi);
                        }
                        else
                        {
                            // M4A1 Carbine: iconic collapsible buffer-tube stock, carry handle/optic, triangular A2 front sight, vertical foregrip
                            FillRect(tex, 16, 31, 16, 6, steelDark); // buffer tube
                            FillRect(tex, 8, 23, 15, 15, grip); // collapsible SOPMOD stock
                            FillRect(tex, 32, 28, 40, 13, primary);
                            FillRect(tex, 32, 28, 40, 3, primaryLo);
                            FillRect(tex, 40, 41, 24, 7, steelDark); // ACOG/holo rail optic
                            FillRect(tex, 58, 42, 6, 5, glass);
                            Line(39f, 28f, 34f, 13f, 4.5f, grip);
                            Line(56f, 28f, 60f, 9f, 4.6f, steelDark); // curved STANAG mag
                            FillRect(tex, 72, 29, 25, 10, steelDark); // quad-rail handguard
                            FillRect(tex, 75, 33, 19, 3, steel);
                            FillRect(tex, 81, 17, 7, 12, grip); // vertical foregrip
                            FillRect(tex, 97, 33, 21, 4, steel);
                            FillRect(tex, 99, 37, 6, 7, steelDark); // iconic triangular A2 front sight post
                            FillRect(tex, 116, 31, 7, 8, steelDark);
                        }
                        break;

                    case WeaponCategory.LMG:
                        if (id == "lmg_rpk")
                        {
                            // RPK Drum LMG: clubfoot wood stock + wood handguard + HUGE steel drum mag + long barrel w/ muzzle bipod!
                            FillRect(tex, 6, 19, 25, 17, wood);
                            FillRect(tex, 6, 19, 25, 4, woodDark);
                            FillRect(tex, 10, 32, 18, 3, woodHi);
                            FillRect(tex, 6, 17, 5, 19, grip);
                            FillRect(tex, 31, 27, 42, 14, primary);
                            FillRect(tex, 31, 27, 42, 3, primaryLo);
                            FillRect(tex, 33, 39, 38, 3, steel);
                            Line(38f, 27f, 34f, 12f, 4.6f, woodDark);
                            // Massive circular steel 75-round drum mag!
                            DrawFilledCircle(tex, 58, 16, 12, steelDark);
                            Ring(58, 16, 6f, 10f, steel);
                            DrawFilledCircle(tex, 58, 16, 4, steelLight);
                            FillRect(tex, 73, 28, 20, 11, wood); // wood handguard
                            FillRect(tex, 75, 36, 16, 3, woodHi);
                            FillRect(tex, 93, 33, 26, 5, steel); // extra-long RPK heavy barrel
                            FillRect(tex, 110, 38, 4, 6, steelDark); // tall front sight
                            FillRect(tex, 103, 19, 5, 14, steelDark); // front-mounted folded bipod
                            FillRect(tex, 116, 31, 7, 8, steelDark);
                        }
                        else if (id == "lmg_negev")
                        {
                            // Negev-750 Suppressor: skeleton tactical stock + soft rounded pouch drum + foregrip + BIG SUPPRESSOR!
                            FillRect(tex, 7, 29, 23, 5, steelDark); // skeleton stock bars
                            FillRect(tex, 7, 22, 18, 4, steel);
                            FillRect(tex, 7, 21, 5, 17, grip);
                            FillRect(tex, 30, 27, 44, 15, primary);
                            FillRect(tex, 30, 27, 44, 3, primaryLo);
                            FillRect(tex, 42, 42, 15, 6, steelDark); // red-dot optic
                            FillRect(tex, 47, 43, 6, 4, glass);
                            FillRect(tex, 35, 12, 10, 15, grip);
                            // Big soft olive/khaki 150rd pouch drum
                            FillRect(tex, 48, 7, 23, 19, new Color(0.26f, 0.31f, 0.22f));
                            FillRect(tex, 50, 9, 19, 4, new Color(0.18f, 0.22f, 0.16f));
                            FillRect(tex, 52, 24, 16, 3, brass);
                            FillRect(tex, 74, 29, 16, 10, steelDark); // compact quad-rail
                            FillRect(tex, 79, 17, 7, 12, grip); // vertical foregrip
                            // Massive tactical suppressor
                            FillRect(tex, 90, 29, 32, 12, steelDark);
                            FillRect(tex, 93, 38, 26, 2, steelLight);
                            FillRect(tex, 97, 29, 3, 12, primaryLo);
                            FillRect(tex, 112, 29, 3, 12, primaryLo);
                        }
                        else if (id == "lmg_pkp")
                        {
                            // PKP Pecheneg Heavy: hollow triangular frame stock + steel ammo pan + fluted cooling jacket + top carry handle!
                            FillRect(tex, 7, 21, 24, 17, primary);
                            ClearRect(tex, 13, 25, 14, 9); // hollow triangle stock cutout!
                            FillRect(tex, 7, 19, 5, 20, grip);
                            FillRect(tex, 31, 26, 45, 16, steelDark);
                            FillRect(tex, 33, 39, 41, 3, steel);
                            FillRect(tex, 36, 12, 10, 14, grip);
                            // Heavy angular steel ammo pan + brass belt
                            FillRect(tex, 48, 7, 27, 18, steel);
                            FillRect(tex, 50, 10, 23, 4, steelDark);
                            FillRect(tex, 51, 24, 22, 4, brass);
                            // Iconic thick fluted forced-air barrel jacket + top curved carry handle!
                            FillRect(tex, 76, 28, 35, 12, primary);
                            for (int rx = 80; rx <= 106; rx += 5) FillRect(tex, rx, 29, 2, 10, steelDark);
                            FillRect(tex, 72, 42, 22, 4, steelLight); // overhead carry handle
                            FillRect(tex, 72, 40, 4, 4, steelDark);
                            FillRect(tex, 90, 40, 4, 4, steelDark);
                            FillRect(tex, 111, 31, 10, 8, steelDark);
                        }
                        else if (id == "lmg_l86")
                        {
                            // L86A2 Sturm-LMG: TRUE BULLPUP! Mag BEHIND pistol grip + raised SUSAT optic + front bipod!
                            FillRect(tex, 6, 23, 6, 18, grip); // bullpup buttpad
                            FillRect(tex, 12, 25, 68, 15, primary); // long unified green polymer bullpup chassis
                            FillRect(tex, 12, 25, 68, 3, primaryLo);
                            FillRect(tex, 15, 37, 62, 3, primaryHi);
                            // Magazine BEHIND the grip!
                            FillRect(tex, 16, 9, 11, 16, steelDark);
                            FillRect(tex, 18, 12, 7, 3, steel);
                            // Pistol grip forward of mag
                            FillRect(tex, 42, 12, 10, 14, grip);
                            // Iconic raised carry-handle rail + SUSAT scope
                            FillRect(tex, 34, 40, 32, 4, steelDark);
                            FillRect(tex, 42, 44, 18, 7, steelDark);
                            FillRect(tex, 55, 45, 5, 5, glass);
                            // Heavy barrel + forward bipod
                            FillRect(tex, 80, 32, 36, 5, steelLight);
                            FillRect(tex, 104, 17, 5, 16, steelDark); // front bipod
                            FillRect(tex, 114, 30, 8, 9, steelDark);
                        }
                        else if (id == "lmg_mg42")
                        {
                            // MG-42 Buzzsaw: steeply sloped bakelite stock + side assault drum + perforated square jacket + flared cone booster!
                            Line(10f, 22f, 32f, 32f, 5.5f, woodDark); // sloped MG-42 stock
                            FillRect(tex, 6, 16, 6, 15, grip);
                            FillRect(tex, 32, 27, 34, 14, steelDark);
                            FillRect(tex, 34, 38, 30, 3, steel);
                            FillRect(tex, 37, 13, 9, 14, grip);
                            // Iconic side Gurttrommel assault drum!
                            DrawFilledCircle(tex, 54, 21, 10, steel);
                            DrawFilledCircle(tex, 54, 21, 4, steelDark);
                            FillRect(tex, 47, 41, 4, 6, steelLight); // AA spider sight
                            // Long square perforated cooling barrel jacket
                            FillRect(tex, 66, 28, 44, 12, steelDark);
                            FillRect(tex, 68, 37, 40, 2, steelLight);
                            for (int sx = 70; sx <= 104; sx += 6) FillRect(tex, sx, 31, 3, 5, steelLight);
                            // Flared conical muzzle booster
                            FillRect(tex, 110, 29, 7, 10, steel);
                            FillRect(tex, 116, 27, 6, 14, steelDark);
                        }
                        else if (id == "lmg_tesla")
                        {
                            // Donner-MG Mk.IV: twin glowing cyan Tesla induction coils + energy tank + forked arc emitter muzzle!
                            customAccentHandled = true;
                            FillRect(tex, 8, 23, 22, 15, steelDark);
                            FillRect(tex, 8, 21, 5, 18, grip);
                            FillRect(tex, 30, 26, 46, 17, primary);
                            FillRect(tex, 32, 40, 42, 3, primaryHi);
                            FillRect(tex, 36, 12, 10, 14, grip);
                            // Glowing cyan plasma capacitor tank under receiver
                            FillRect(tex, 49, 8, 24, 17, steelDark);
                            FillRect(tex, 52, 11, 18, 11, accent);
                            FillRect(tex, 55, 14, 12, 5, accentHi);
                            // Barrel + twin copper/cyan Tesla rings!
                            FillRect(tex, 76, 31, 35, 8, steel);
                            FillRect(tex, 81, 25, 7, 20, copper);
                            FillRect(tex, 83, 27, 3, 16, accentHi);
                            FillRect(tex, 96, 25, 7, 20, copper);
                            FillRect(tex, 98, 27, 3, 16, accentHi);
                            // Forked twin emitter prongs
                            FillRect(tex, 109, 38, 13, 4, steelLight);
                            FillRect(tex, 109, 28, 13, 4, steelLight);
                            FillRect(tex, 115, 32, 6, 6, accentHi);
                        }
                        else if (id == "lmg_saw")
                        {
                            // Sägeblatt-Werfer: industrial launcher w/ hazard stripes + EXPOSED TOOTHED SAWBLADE out the front!
                            customAccentHandled = true;
                            FillRect(tex, 9, 23, 14, 18, grip); // rear industrial handle
                            FillRect(tex, 14, 41, 28, 4, steelLight); // overhead chainsaw carry bar
                            FillRect(tex, 22, 22, 56, 21, primary);
                            FillRect(tex, 24, 39, 52, 4, primaryHi);
                            FillRect(tex, 32, 25, 36, 6, hazardYel); // hazard band
                            for (int hx = 34; hx <= 64; hx += 8) FillRect(tex, hx, 25, 4, 6, steelDark);
                            FillRect(tex, 38, 11, 10, 11, grip);
                            // Wide open circular saw feed chute
                            FillRect(tex, 78, 26, 26, 14, steelDark);
                            FillRect(tex, 80, 31, 22, 4, steel);
                            // Visible toothed circular steel sawblade protruding at muzzle!
                            DrawFilledCircle(tex, 109, 33, 12, steelLight);
                            DrawFilledCircle(tex, 109, 33, 5, steelDark);
                            FillRect(tex, 107, 44, 4, 4, steelLight);
                            FillRect(tex, 107, 18, 4, 4, steelLight);
                            FillRect(tex, 119, 31, 4, 4, steelLight);
                            FillRect(tex, 116, 40, 4, 4, accentHi);
                            FillRect(tex, 116, 22, 4, 4, accentHi);
                        }
                        else if (id == "relic_siegebeam")
                        {
                            // Koloss-Sonnenspalter (Relic): Gigantische Sonnen-Plasmakanone mit 2 Violett-Gold-Kondensatorringen & breitem Projektor
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Heavy rear reactor core
                            FillRect(tex, 6, 19, 26, 26, primaryLo);
                            DrawFilledCircle(tex, 19, 32, 9, relicViolet);
                            DrawFilledCircle(tex, 19, 32, 4, relicSunYel);
                            // Thick twin siege rails
                            FillRect(tex, 32, 41, 66, 9, primary);
                            FillRect(tex, 32, 14, 66, 9, primary);
                            FillRect(tex, 34, 24, 62, 16, new Color(0.14f, 0.05f, 0.22f));
                            FillRect(tex, 36, 29, 60, 6, relicSunYel);
                            // Dual glowing violet-gold capacitor rings
                            FillRect(tex, 48, 10, 7, 44, primaryHi);
                            FillRect(tex, 50, 12, 3, 40, relicViolet);
                            FillRect(tex, 74, 10, 7, 44, primaryHi);
                            FillRect(tex, 76, 12, 3, 40, relicViolet);
                            // Wide parabolic beam projector muzzle
                            Line(96f, 46f, 118f, 56f, 4.4f, primary);
                            Line(96f, 18f, 118f, 8f, 4.4f, primary);
                            FillRect(tex, 100, 20, 12, 24, relicViolet);
                            FillRect(tex, 110, 16, 10, 32, relicSunYel);
                            FillRect(tex, 116, 24, 6, 16, Color.white);
                        }
                        else if (id == "relic_phoenixlmg")
                        {
                            // Phönix-Feuerstab (Relic): Geflügelter Glut-Stab mit loderndem Sonnenkelch
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Carved sun-bronze staff shaft & tail jewel
                            FillRect(tex, 8, 29, 68, 6, primaryLo);
                            FillRect(tex, 10, 31, 64, 2, relicSunYel);
                            DrawFilledCircle(tex, 10, 32, 6, primary);
                            DrawFilledCircle(tex, 10, 32, 3, relicSunYel);
                            // Sweeping golden phoenix wings upper & lower
                            Line(64f, 35f, 44f, 54f, 5.0f, primary);
                            Line(44f, 54f, 84f, 56f, 3.6f, relicSunYel);
                            Line(58f, 44f, 88f, 48f, 3.0f, primaryHi);
                            Line(64f, 29f, 44f, 10f, 5.0f, primary);
                            Line(44f, 10f, 84f, 8f, 3.6f, relicSunYel);
                            Line(58f, 20f, 88f, 16f, 3.0f, primaryHi);
                            // Blazing purple-gold ember chalice core at head
                            DrawFilledCircle(tex, 88, 32, 13, primaryLo);
                            DrawFilledCircle(tex, 88, 32, 10, relicViolet);
                            DrawFilledCircle(tex, 88, 32, 6, primaryHi);
                            DrawFilledCircle(tex, 88, 32, 3, relicSunYel);
                            // Triple flame tongues surging forward
                            Line(96f, 38f, 120f, 44f, 4.0f, primary);
                            Line(98f, 32f, 124f, 32f, 4.5f, relicSunYel);
                            Line(96f, 26f, 120f, 20f, 4.0f, primary);
                        }
                        else
                        {
                            // M249 SAW: skeleton tubular stock + green 100rd ammo box + brass belt + perforated heatshield + carry handle + bipod
                            FillRect(tex, 8, 31, 22, 6, steelDark); // tubular stock
                            FillRect(tex, 12, 23, 18, 4, steel);
                            FillRect(tex, 8, 22, 5, 17, grip);
                            FillRect(tex, 30, 26, 48, 17, primary);
                            FillRect(tex, 30, 26, 48, 4, primaryLo);
                            FillRect(tex, 34, 40, 40, 3, primaryHi);
                            FillRect(tex, 40, 43, 18, 6, steelDark); // top carry handle
                            ClearRect(tex, 44, 43, 10, 3);
                            FillRect(tex, 36, 12, 10, 14, grip);
                            FillRect(tex, 50, 7, 24, 19, new Color(0.22f, 0.34f, 0.21f)); // olive 100rd box
                            FillRect(tex, 53, 24, 20, 4, brass); // brass belt
                            FillRect(tex, 78, 29, 32, 11, steelDark); // perforated barrel heatshield
                            for (int vx = 81; vx <= 105; vx += 5) FillRect(tex, vx, 32, 3, 5, steelLight);
                            FillRect(tex, 96, 17, 5, 12, steelDark); // folded bipod
                            FillRect(tex, 110, 32, 11, 5, steel);
                            FillRect(tex, 117, 30, 5, 9, steelDark);
                        }
                        break;

                    case WeaponCategory.Minigun:
                        if (id == "minigun_blizzard")
                        {
                            // Blizzard-Gatling: icy frost tank on back + cryo vent fins + frosted triple barrels
                            customAccentHandled = true;
                            FillRect(tex, 10, 23, 11, 20, steelDark);
                            FillRect(tex, 14, 41, 28, 4, accentHi);
                            FillRect(tex, 21, 18, 37, 26, primary);
                            FillRect(tex, 26, 22, 22, 12, accent); // glowing frost cryo tank
                            FillRect(tex, 29, 25, 16, 5, accentHi);
                            FillRect(tex, 58, 38, 56, 4, accentHi);
                            FillRect(tex, 58, 31, 56, 4, steelLight);
                            FillRect(tex, 58, 24, 56, 4, accentHi);
                            FillRect(tex, 80, 18, 7, 27, accent); // spiked cryo clamp rings
                            FillRect(tex, 104, 18, 7, 27, steelDark);
                        }
                        else if (id == "minigun_laser")
                        {
                            // Aegis Laser-Gatling: dark violet housing + pink/magenta core + glowing laser emitter rails
                            customAccentHandled = true;
                            FillRect(tex, 11, 23, 11, 20, steelDark);
                            FillRect(tex, 16, 41, 28, 4, accent);
                            FillRect(tex, 22, 19, 36, 25, primary);
                            FillRect(tex, 28, 24, 24, 14, steelDark);
                            FillRect(tex, 32, 27, 16, 8, accent); // pink plasma core
                            FillRect(tex, 35, 29, 10, 4, accentHi);
                            FillRect(tex, 58, 38, 58, 4, steelLight);
                            FillRect(tex, 58, 31, 58, 4, accent); // glowing central laser rail
                            FillRect(tex, 58, 24, 58, 4, steelLight);
                            FillRect(tex, 84, 20, 6, 23, steelDark);
                            FillRect(tex, 108, 20, 9, 23, accent); // open prism emitter ring
                        }
                        else
                        {
                            // Vulcan M134: classic 6-barrel gunmetal cluster + underslung brass ammo chute
                            FillRect(tex, 11, 23, 11, 20, steelDark);
                            FillRect(tex, 15, 41, 28, 4, steelLight);
                            FillRect(tex, 22, 19, 36, 25, primary);
                            FillRect(tex, 22, 19, 36, 4, primaryLo);
                            FillRect(tex, 28, 39, 24, 5, primaryHi);
                            FillRect(tex, 33, 9, 20, 10, brass); // underslung feed chute
                            FillRect(tex, 58, 38, 58, 4, steel);
                            FillRect(tex, 58, 31, 58, 4, steelLight);
                            FillRect(tex, 58, 24, 58, 4, steel);
                            FillRect(tex, 84, 20, 6, 23, steelDark);
                            FillRect(tex, 106, 20, 7, 23, steelDark);
                        }
                        break;

                    case WeaponCategory.SingleShotRifle:
                        if (id.Contains("sks"))
                        {
                            // SKS Classic: continuous curved walnut rifle stock (NO pistol grip!) + internal 10rd mag + folded bayonet!
                            FillRect(tex, 6, 21, 28, 14, wood);
                            FillRect(tex, 6, 21, 28, 4, woodDark);
                            FillRect(tex, 6, 19, 5, 16, grip);
                            FillRect(tex, 34, 26, 56, 12, wood);
                            FillRect(tex, 38, 31, 34, 9, steelDark); // steel receiver
                            FillRect(tex, 48, 34, 14, 5, steelLight); // silver bolt carrier
                            FillRect(tex, 54, 21, 14, 6, steelDark); // flush internal 10rd mag
                            FillRect(tex, 90, 33, 30, 5, steel); // long rifle barrel
                            FillRect(tex, 88, 28, 28, 3, steelLight); // iconic folded silver bayonet underneath!
                        }
                        else if (id == "single_gauss")
                        {
                            // Gauss-Karabiner: futuristic split magnetic guide rails + glowing cyan core
                            customAccentHandled = true;
                            FillRect(tex, 7, 24, 25, 14, primary);
                            FillRect(tex, 7, 22, 5, 16, grip);
                            FillRect(tex, 32, 27, 38, 14, primary);
                            FillRect(tex, 36, 13, 10, 15, grip);
                            FillRect(tex, 52, 16, 12, 11, steelDark);
                            FillRect(tex, 55, 18, 6, 7, accent);
                            FillRect(tex, 40, 41, 22, 7, steelDark);
                            FillRect(tex, 56, 42, 6, 5, accent);
                            // Open split Gauss rail barrel
                            FillRect(tex, 70, 38, 48, 5, steelLight);
                            FillRect(tex, 70, 28, 44, 5, steelDark);
                            FillRect(tex, 70, 33, 46, 5, accent);
                            FillRect(tex, 74, 34, 38, 2, accentHi);
                        }
                        else if (id == "single_bloodmoon")
                        {
                            // Blutmond-Repetierer: gothic dark crimson rifle + glowing ruby blood-orb chamber + brass bands
                            customAccentHandled = true;
                            FillRect(tex, 7, 22, 25, 14, woodDark);
                            FillRect(tex, 7, 20, 5, 16, brass);
                            FillRect(tex, 32, 27, 40, 13, primary);
                            FillRect(tex, 35, 13, 10, 15, grip);
                            DrawFilledCircle(tex, 54, 33, 6, accent); // glowing ruby blood-orb
                            DrawFilledCircle(tex, 54, 33, 3, accentHi);
                            FillRect(tex, 72, 29, 24, 9, woodDark);
                            FillRect(tex, 80, 29, 3, 9, brass);
                            FillRect(tex, 96, 33, 24, 5, steel);
                            FillRect(tex, 112, 29, 10, 4, accent); // crimson bayonet spike
                        }
                        else
                        {
                            // FAL Battle Rifle: sleek black NATO battle rifle w/ carry handle + long straight 20rd mag + slotted flash hider
                            FillRect(tex, 7, 24, 25, 14, grip);
                            FillRect(tex, 32, 28, 40, 13, primary);
                            FillRect(tex, 42, 41, 18, 5, steelDark); // top carry handle
                            ClearRect(tex, 46, 41, 10, 2);
                            FillRect(tex, 35, 13, 10, 15, grip);
                            FillRect(tex, 54, 13, 12, 15, steelDark); // long straight 20rd FAL mag
                            FillRect(tex, 72, 29, 26, 10, grip); // ribbed handguard
                            FillRect(tex, 76, 33, 18, 2, steel);
                            FillRect(tex, 98, 33, 21, 4, steel);
                            FillRect(tex, 113, 32, 9, 6, steelDark); // long slotted FAL flash hider
                        }
                        break;

                    case WeaponCategory.DMR:
                        if (id == "dmr_sr25")
                        {
                            // SR-25 Recon: olive precision AR-10 + tall scope + LONG TACTICAL SUPPRESSOR + folded bipod
                            FillRect(tex, 7, 23, 24, 15, primary); // solid sniper stock
                            FillRect(tex, 7, 21, 5, 17, grip);
                            FillRect(tex, 31, 28, 38, 12, primary);
                            FillRect(tex, 36, 14, 10, 15, grip);
                            FillRect(tex, 51, 15, 12, 13, steelDark); // straight 20rd mag
                            FillRect(tex, 34, 42, 34, 7, steelDark); // big recon scope
                            FillRect(tex, 31, 41, 6, 9, steel);
                            FillRect(tex, 66, 41, 7, 9, glass);
                            FillRect(tex, 69, 30, 24, 9, steelDark); // handguard
                            FillRect(tex, 88, 18, 4, 12, steelDark); // bipod
                            FillRect(tex, 93, 30, 29, 9, steel); // long Recon suppressor!
                            FillRect(tex, 96, 36, 23, 2, steelLight);
                        }
                        else if (id == "dmr_glacier")
                        {
                            // Gletscher-DMR: frosted blue precision rifle + crystal ice scope & icy muzzle shroud
                            customAccentHandled = true;
                            FillRect(tex, 6, 24, 24, 13, primary);
                            FillRect(tex, 10, 26, 14, 4, accentHi);
                            FillRect(tex, 30, 28, 38, 12, primary);
                            FillRect(tex, 36, 14, 10, 15, grip);
                            FillRect(tex, 50, 17, 12, 11, steelDark);
                            FillRect(tex, 52, 19, 8, 6, accent);
                            FillRect(tex, 34, 42, 32, 7, accent); // ice-crystal prism scope
                            FillRect(tex, 64, 41, 7, 9, accentHi);
                            FillRect(tex, 68, 31, 46, 7, steelLight);
                            FillRect(tex, 74, 38, 18, 4, accentHi); // jagged frost fins
                            FillRect(tex, 108, 29, 13, 11, accent);
                        }
                        else if (id == "dmr_stormcaller")
                        {
                            // Stormcaller DMR: dark cobalt DMR + triple copper/cyan lightning coil rings along barrel
                            customAccentHandled = true;
                            FillRect(tex, 6, 24, 24, 13, primary);
                            FillRect(tex, 30, 28, 38, 12, primary);
                            FillRect(tex, 36, 14, 10, 15, grip);
                            FillRect(tex, 50, 17, 12, 11, steelDark);
                            FillRect(tex, 34, 42, 32, 7, steelDark);
                            FillRect(tex, 64, 41, 7, 9, accent);
                            FillRect(tex, 68, 32, 48, 5, steelLight);
                            for (int cx = 76; cx <= 104; cx += 12)
                            {
                                FillRect(tex, cx, 28, 5, 13, copper);
                                FillRect(tex, cx + 1, 30, 3, 9, accentHi);
                            }
                            FillRect(tex, 114, 30, 8, 9, accent);
                        }
                        else if (id == "relic_meteor")
                        {
                            // Astral-Kometenstab (Relic): Kometen-Astrolabium mit schwebendem Sonnenmeteor zwischen Greifklauen
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Ornate comet-rod shaft & tail crystal
                            FillRect(tex, 8, 29, 66, 6, primaryLo);
                            FillRect(tex, 10, 31, 62, 2, relicSunYel);
                            DrawFilledCircle(tex, 10, 32, 5, relicViolet);
                            // Curved orbital claws cradling a blazing meteor sphere
                            Line(68f, 34f, 84f, 54f, 4.0f, primary);
                            Line(84f, 54f, 112f, 48f, 3.2f, relicSunYel);
                            Line(68f, 30f, 84f, 10f, 4.0f, primary);
                            Line(84f, 10f, 112f, 16f, 3.2f, relicSunYel);
                            Ring(96, 32, 14f, 18f, relicViolet);
                            DrawFilledCircle(tex, 96, 32, 11, primaryHi);
                            DrawFilledCircle(tex, 96, 32, 7, relicSunYel);
                            DrawFilledCircle(tex, 96, 32, 3, Color.white);
                            // Trailing meteor sparks
                            DrawFilledCircle(tex, 116, 40, 3, relicSunYel);
                            DrawFilledCircle(tex, 116, 24, 3, relicViolet);
                        }
                        else if (id == "relic_tempest")
                        {
                            // Sturmkronen-Dreizack (Relic): Elektrisierender Gewitter-Dreizack mit Sturmkrone
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Trident shaft & lightning butt-spike
                            FillRect(tex, 10, 30, 62, 5, primaryLo);
                            FillRect(tex, 12, 31, 58, 2, relicSunYel);
                            Line(14f, 32f, 4f, 32f, 2.5f, relicViolet);
                            // Storm-crown crossguard with glowing arc rings
                            FillRect(tex, 68, 15, 7, 34, primary);
                            FillRect(tex, 70, 17, 3, 30, relicSunYel);
                            DrawFilledCircle(tex, 74, 32, 9, relicViolet);
                            DrawFilledCircle(tex, 74, 32, 5, relicSunYel);
                            // Triple crackling trident prongs
                            Line(74f, 32f, 122f, 32f, 4.2f, relicSunYel); // central lightning spear
                            Line(73f, 44f, 92f, 52f, 3.6f, primary);
                            Line(92f, 52f, 116f, 47f, 3.2f, relicViolet);
                            Line(73f, 20f, 92f, 12f, 3.6f, primary);
                            Line(92f, 12f, 116f, 17f, 3.2f, relicViolet);
                            DrawFilledCircle(tex, 121, 32, 3, Color.white);
                        }
                        else
                        {
                            // Mk14 EBR: silver-slate EBR chassis + skeletonized collapsible stock + forward scout scope
                            FillRect(tex, 7, 30, 23, 5, steelLight); // EBR sliding wire rails
                            FillRect(tex, 7, 21, 5, 16, grip);
                            FillRect(tex, 30, 27, 42, 13, primary);
                            FillRect(tex, 32, 37, 38, 3, steelLight);
                            FillRect(tex, 36, 13, 10, 15, grip);
                            FillRect(tex, 52, 14, 12, 13, steelDark); // 20rd box mag
                            FillRect(tex, 54, 42, 24, 7, steelDark); // forward scout optic
                            FillRect(tex, 76, 41, 6, 9, glass);
                            FillRect(tex, 72, 32, 46, 5, steel); // long exposed barrel
                            FillRect(tex, 96, 19, 4, 13, steelDark); // bipod
                            FillRect(tex, 115, 30, 7, 9, steelDark);
                        }
                        break;

                    case WeaponCategory.SniperRifle:
                        if (id == "sniper_barrett")
                        {
                            // Barrett .50 Cal: massive boxy upper + carry handle + oversized .50 mag + GIANT WEDGE BRAKE!
                            FillRect(tex, 6, 22, 22, 16, steelDark);
                            FillRect(tex, 6, 20, 5, 20, grip);
                            FillRect(tex, 28, 26, 44, 16, primary); // massive rectangular receiver
                            FillRect(tex, 32, 39, 36, 3, steelLight);
                            FillRect(tex, 36, 13, 10, 14, grip);
                            FillRect(tex, 52, 11, 16, 15, steelDark); // huge .50 cal box mag
                            FillRect(tex, 36, 44, 34, 8, steelDark); // heavy 12x scope
                            FillRect(tex, 68, 43, 8, 10, glass);
                            FillRect(tex, 72, 31, 38, 7, steel); // heavy fluted barrel
                            FillRect(tex, 94, 16, 5, 16, steelDark); // heavy bipod
                            // Iconic giant Barrett arrowhead muzzle brake!
                            FillRect(tex, 109, 27, 13, 15, steelDark);
                            FillRect(tex, 112, 30, 3, 9, steelLight);
                            FillRect(tex, 117, 30, 3, 9, steelLight);
                        }
                        else if (id == "sniper_railgun")
                        {
                            // Orbital-Railgun: twin split magnetic rails w/ bright cyan plasma stream + rear fusion battery pack!
                            customAccentHandled = true;
                            FillRect(tex, 6, 21, 24, 18, primaryLo); // rear fusion battery stock
                            FillRect(tex, 11, 25, 14, 9, accent);
                            FillRect(tex, 30, 26, 34, 15, primary);
                            FillRect(tex, 34, 13, 10, 14, grip);
                            FillRect(tex, 38, 42, 26, 7, steelDark); // digital rangefinder optic
                            FillRect(tex, 60, 43, 6, 5, accent);
                            // Long split twin magnetic rails spanning right out to x=122!
                            FillRect(tex, 64, 38, 58, 5, steelLight);
                            FillRect(tex, 64, 26, 54, 5, steelDark);
                            FillRect(tex, 64, 31, 56, 7, accent);
                            FillRect(tex, 68, 33, 48, 3, accentHi);
                        }
                        else if (id == "sniper_dragon")
                        {
                            // Drachenzahn .50: dark crimson & gold sniper w/ molten magma vents & serrated dragon-jaw muzzle!
                            customAccentHandled = true;
                            FillRect(tex, 6, 24, 24, 13, primary);
                            ClearRect(tex, 12, 26, 12, 5);
                            FillRect(tex, 30, 28, 38, 13, primary);
                            FillRect(tex, 38, 33, 24, 4, accent); // glowing magma core
                            FillRect(tex, 36, 14, 10, 15, grip);
                            FillRect(tex, 50, 16, 12, 12, steelDark);
                            FillRect(tex, 34, 43, 32, 7, steelDark);
                            FillRect(tex, 39, 41, 4, 10, brass); // gold scope rings
                            FillRect(tex, 57, 41, 4, 10, brass);
                            FillRect(tex, 65, 42, 7, 9, accentHi);
                            FillRect(tex, 68, 32, 42, 6, steel);
                            // Serrated dragon-fang muzzle shroud
                            FillRect(tex, 108, 28, 13, 13, primaryLo);
                            FillRect(tex, 113, 38, 9, 4, accent);
                            FillRect(tex, 113, 27, 9, 4, accent);
                        }
                        else if (id == "relic_sunsniper")
                        {
                            // Helios-Sonnenspeer (Relic): Strahlender Lichtspeer mit schwebendem Sonnenkern
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Spear shaft & golden counterweight pommel
                            FillRect(tex, 8, 30, 44, 4, primaryLo);
                            FillRect(tex, 10, 31, 40, 2, relicSunYel);
                            DrawFilledCircle(tex, 9, 32, 5, primary);
                            // Winged solar guard & suspended radiant core
                            Line(44f, 32f, 56f, 52f, 3.6f, primary);
                            Line(44f, 32f, 56f, 12f, 3.6f, primary);
                            Ring(58, 32, 9f, 12f, relicViolet);
                            DrawFilledCircle(tex, 58, 32, 7, relicSunYel);
                            DrawFilledCircle(tex, 58, 32, 3, Color.white);
                            // Twin elongated solar spear blades converging at tip
                            Line(66f, 38f, 114f, 34f, 3.8f, primaryHi);
                            Line(66f, 26f, 114f, 30f, 3.8f, primaryHi);
                            Line(66f, 32f, 124f, 32f, 3.4f, relicSunYel);
                            DrawFilledCircle(tex, 122, 32, 3, Color.white);
                        }
                        else
                        {
                            // AWP Bolt-Action: iconic Arctic Warfare olive thumbhole stock + prominent silver bolt handle + AWM brake!
                            FillRect(tex, 6, 22, 26, 15, primary);
                            ClearRect(tex, 15, 25, 11, 6); // iconic AWP thumbhole cutout!
                            FillRect(tex, 6, 20, 5, 17, grip);
                            FillRect(tex, 32, 27, 36, 13, primary);
                            FillRect(tex, 42, 36, 14, 4, steelLight); // prominent silver bolt + knob
                            FillRect(tex, 42, 32, 4, 6, steelLight);
                            FillRect(tex, 50, 16, 12, 11, steelDark);
                            FillRect(tex, 34, 42, 34, 7, steelDark); // 10x sniper scope
                            FillRect(tex, 31, 41, 6, 9, steel);
                            FillRect(tex, 66, 41, 8, 9, glass);
                            FillRect(tex, 68, 32, 46, 5, steelDark); // black free-floating barrel
                            FillRect(tex, 88, 18, 4, 12, steelDark); // bipod
                            FillRect(tex, 114, 30, 9, 9, steel); // rectangular AWP brake
                        }
                        break;

                    case WeaponCategory.Shotgun:
                        if (id == "shotgun_double")
                        {
                            // Doppelläufige Schrotflinte: classic walnut stock + TWO stacked/twin thick barrels + double brass triggers!
                            Line(9f, 20f, 36f, 30f, 6.2f, wood);
                            FillRect(tex, 7, 16, 5, 14, grip);
                            FillRect(tex, 35, 25, 24, 15, steel); // break-action steel receiver
                            FillRect(tex, 40, 21, 10, 5, brass); // double triggers
                            FillRect(tex, 59, 35, 52, 6, steelLight); // TOP barrel
                            FillRect(tex, 59, 27, 52, 6, steel); // BOTTOM barrel
                            FillRect(tex, 62, 23, 28, 5, woodDark); // sleek walnut forend
                            FillRect(tex, 106, 41, 3, 3, brass); // brass bead sight
                        }
                        else if (id == "shotgun_combat")
                        {
                            // Einsatzschrotflinte: collapsible tactical stock, pistol grip, reflex sight, vertical foregrip, long shroud
                            FillRect(tex, 7, 25, 25, 11, grip);
                            FillRect(tex, 7, 22, 5, 16, steelDark);
                            FillRect(tex, 32, 27, 38, 13, primary);
                            FillRect(tex, 36, 14, 10, 14, grip);
                            FillRect(tex, 44, 40, 15, 6, steelDark);
                            FillRect(tex, 49, 41, 5, 3, opticRed);
                            FillRect(tex, 70, 33, 46, 6, steelLight);
                            FillRect(tex, 68, 26, 36, 7, steelDark);
                            FillRect(tex, 77, 16, 8, 11, grip);
                        }
                        else if (id == "shotgun_heavy")
                        {
                            // Schwere Schrotflinte: massive armored chassis, thick bull barrel, spiked breacher choke!
                            FillRect(tex, 7, 21, 24, 16, woodDark);
                            FillRect(tex, 7, 19, 5, 20, grip);
                            FillRect(tex, 31, 25, 40, 17, primary);
                            FillRect(tex, 31, 25, 40, 4, primaryLo);
                            FillRect(tex, 35, 39, 32, 3, primaryHi);
                            FillRect(tex, 71, 32, 42, 10, steel);
                            FillRect(tex, 68, 22, 34, 9, steelDark);
                            FillRect(tex, 108, 28, 11, 16, steelDark); // heavy spiked breacher choke
                            FillRect(tex, 113, 40, 3, 3, opticRed);
                        }
                        else if (id == "shotgun_slug")
                        {
                            // Slug-Schrotflinte: long rifled barrel, 4x prism scope, sleek forend, slotted brake
                            FillRect(tex, 7, 23, 25, 13, primaryLo);
                            FillRect(tex, 32, 27, 36, 13, primary);
                            FillRect(tex, 36, 14, 9, 14, grip);
                            FillRect(tex, 41, 40, 26, 7, steelDark);
                            FillRect(tex, 62, 41, 6, 5, glass);
                            FillRect(tex, 68, 33, 52, 7, steelLight);
                            FillRect(tex, 66, 26, 36, 7, steelDark);
                            FillRect(tex, 114, 31, 7, 10, steelDark);
                        }
                        else if (id == "shotgun_drum")
                        {
                            // Trommelschrotflinte (Auto): chunky AA-12 / Striker w/ huge circular drum mag + glowing orange accents
                            customAccentHandled = true;
                            FillRect(tex, 8, 24, 24, 14, grip);
                            FillRect(tex, 32, 27, 40, 15, primary);
                            FillRect(tex, 35, 39, 34, 3, primaryHi);
                            FillRect(tex, 36, 13, 9, 14, grip);
                            DrawFilledCircle(tex, 57, 18, 12, steelDark);
                            Ring(57, 18, 6f, 9f, accent);
                            DrawFilledCircle(tex, 57, 18, 4, steelLight);
                            FillRect(tex, 72, 29, 36, 10, steelDark);
                            FillRect(tex, 104, 31, 11, 7, steel);
                            FillRect(tex, 108, 39, 3, 3, accentHi);
                        }
                        else if (id == "shotgun_dragonsbreath")
                        {
                            // Drachenatem-Flinte: crimson receiver, glowing orange vented barrel heatshield + fiery side shells!
                            customAccentHandled = true;
                            FillRect(tex, 8, 22, 24, 14, woodDark);
                            FillRect(tex, 32, 28, 36, 13, primary);
                            FillRect(tex, 40, 31, 4, 8, accent); // glowing orange side shells
                            FillRect(tex, 47, 31, 4, 8, accent);
                            FillRect(tex, 54, 31, 4, 8, accent);
                            FillRect(tex, 68, 32, 44, 9, steelDark);
                            for (int vx = 72; vx <= 104; vx += 6) FillRect(tex, vx, 35, 3, 4, accentHi); // glowing barrel vents
                            FillRect(tex, 66, 24, 34, 7, grip);
                            FillRect(tex, 109, 30, 8, 12, accent); // fiery breacher muzzle
                        }
                        else if (id == "shotgun_flak")
                        {
                            // Flak-Querschläger: olive/gold flak cannon w/ hazard stripe + WIDE FLARED RECTANGULAR FLAK MUZZLE!
                            customAccentHandled = true;
                            FillRect(tex, 8, 23, 24, 14, grip);
                            FillRect(tex, 32, 27, 40, 15, primary);
                            FillRect(tex, 36, 31, 30, 5, hazardYel);
                            FillRect(tex, 36, 14, 9, 13, grip);
                            FillRect(tex, 53, 18, 13, 9, steelDark);
                            FillRect(tex, 72, 30, 34, 11, steel);
                            FillRect(tex, 105, 25, 13, 20, steelDark); // wide rectangular flak deflector choke!
                            FillRect(tex, 108, 28, 7, 14, accent);
                        }
                        else if (id == "shotgun_tactical")
                        {
                            // Taktik-Schrotflinte: Benelli-style pistol grip + side-saddle red shells + ghost ring sight
                            FillRect(tex, 8, 24, 24, 13, grip);
                            FillRect(tex, 32, 28, 38, 13, primary);
                            FillRect(tex, 35, 13, 10, 15, grip); // tactical pistol grip
                            for (int sx = 44; sx <= 62; sx += 6) FillRect(tex, sx, 31, 4, 8, opticRed); // 4 visible red shells!
                            FillRect(tex, 42, 41, 8, 5, steelDark); // ghost ring optic
                            FillRect(tex, 70, 33, 42, 6, steelLight);
                            FillRect(tex, 68, 26, 34, 7, steelDark);
                            FillRect(tex, 108, 40, 3, 3, opticRed);
                        }
                        else if (id == "relic_nova")
                        {
                            // Aegis-Sonnenpuls (Relic): Schwebender Aegis-Pulsarkern umrahmt von Sonnen-Violett-Schwingen
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Scepter grip & golden collar
                            FillRect(tex, 12, 29, 36, 6, primaryLo);
                            FillRect(tex, 14, 31, 32, 2, relicSunYel);
                            DrawFilledCircle(tex, 12, 32, 5, primary);
                            // Curved twin Aegis wings
                            Line(46f, 35f, 66f, 56f, 5.0f, primary);
                            Line(66f, 56f, 94f, 50f, 3.8f, relicViolet);
                            Line(46f, 29f, 66f, 8f, 5.0f, primary);
                            Line(66f, 8f, 94f, 14f, 3.8f, relicViolet);
                            // Radiant Pulsar Core & Outer Shock Ring
                            Ring(74, 32, 16f, 20f, relicSunYel);
                            Ring(74, 32, 11f, 14f, relicViolet);
                            DrawFilledCircle(tex, 74, 32, 9, primaryHi);
                            DrawFilledCircle(tex, 74, 32, 5, Color.white);
                            // Forward shock emitter arcs
                            Line(96f, 44f, 112f, 36f, 3.0f, relicSunYel);
                            Line(96f, 20f, 112f, 28f, 3.0f, relicSunYel);
                        }
                        else if (id == "relic_hydraprism")
                        {
                            // Hydra-Kristallprisma (Relic): Schwebender Sonnen-Kristallmonolith mit Splitter-Scherben
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Floating crystalline aura diamond
                            Line(28f, 32f, 54f, 52f, 5.5f, primaryLo);
                            Line(28f, 32f, 54f, 12f, 5.5f, primaryLo);
                            Line(54f, 52f, 82f, 32f, 5.5f, primary);
                            Line(54f, 12f, 82f, 32f, 5.5f, primary);
                            DrawFilledCircle(tex, 54, 32, 14, primary);
                            DrawFilledCircle(tex, 54, 32, 9, relicViolet);
                            DrawFilledCircle(tex, 54, 32, 5, relicSunYel);
                            // Five floating orbiting crystal shards fanning forward
                            Line(84f, 48f, 106f, 54f, 4.0f, relicViolet);
                            Line(88f, 40f, 114f, 44f, 4.2f, relicSunYel);
                            Line(90f, 32f, 120f, 32f, 4.6f, primaryHi);
                            Line(88f, 24f, 114f, 20f, 4.2f, relicSunYel);
                            Line(84f, 16f, 106f, 10f, 4.0f, relicViolet);
                        }
                        else
                        {
                            // Pull-Up Pumpgun: classic wooden stock + ribbed wood pump + steel tube magazine
                            FillRect(tex, 8, 22, 24, 14, wood);
                            FillRect(tex, 32, 28, 36, 13, primary);
                            FillRect(tex, 32, 28, 36, 3, primaryLo);
                            FillRect(tex, 35, 39, 30, 3, primaryHi);
                            FillRect(tex, 68, 34, 44, 6, steelLight);
                            FillRect(tex, 66, 26, 36, 7, woodDark); // ribbed pump
                            for (int px = 69; px <= 96; px += 4) FillRect(tex, px, 27, 2, 5, wood);
                            FillRect(tex, 102, 28, 8, 5, steelDark);
                            FillRect(tex, 107, 40, 3, 3, opticRed);
                        }
                        break;

                    case WeaponCategory.GrenadeLauncher:
                        if (id == "gl_thumper")
                        {
                            // M79 Thumper: classic Vietnam wood stock + short thick single-shot 40mm barrel + ladder leaf sight!
                            Line(10f, 20f, 34f, 31f, 6.2f, wood);
                            FillRect(tex, 8, 16, 5, 14, grip);
                            FillRect(tex, 34, 27, 24, 14, steelDark);
                            FillRect(tex, 42, 18, 9, 9, steelDark);
                            FillRect(tex, 58, 27, 42, 15, steel); // fat 40mm barrel
                            FillRect(tex, 62, 24, 24, 5, woodDark); // wood handguard
                            FillRect(tex, 62, 42, 6, 10, steelLight); // flip-up ladder sight!
                            FillRect(tex, 96, 26, 6, 17, steelDark);
                        }
                        else if (id == "gl_cluster")
                        {
                            // Streubomben-Werfer: heavy crimson launcher w/ triple cluster pods & flared bell muzzle
                            customAccentHandled = true;
                            FillRect(tex, 10, 26, 22, 12, steelDark);
                            FillRect(tex, 10, 24, 5, 16, grip);
                            FillRect(tex, 34, 19, 30, 25, primary);
                            FillRect(tex, 38, 22, 7, 19, accent);
                            FillRect(tex, 48, 22, 7, 19, hazardYel);
                            FillRect(tex, 38, 12, 10, 8, grip);
                            FillRect(tex, 64, 27, 36, 13, steel);
                            FillRect(tex, 98, 23, 9, 21, steelDark); // wide flared bell muzzle
                        }
                        else if (id == "gl_napalm")
                        {
                            // Napalm-Werfer: dual pressurized glowing orange canisters + igniter pilot muzzle
                            customAccentHandled = true;
                            FillRect(tex, 10, 26, 22, 12, steelDark);
                            FillRect(tex, 32, 22, 34, 20, primary);
                            FillRect(tex, 36, 42, 26, 8, new Color(0.88f, 0.30f, 0.12f)); // top fuel canister
                            FillRect(tex, 40, 44, 18, 4, accentHi);
                            FillRect(tex, 38, 12, 10, 10, grip);
                            FillRect(tex, 66, 27, 34, 12, steel);
                            FillRect(tex, 98, 26, 8, 14, steelDark);
                            FillRect(tex, 106, 30, 7, 6, accentHi); // pilot flame
                        }
                        else
                        {
                            // MGL-6 Rotary: wire folding stock + big 6-shot revolving cylinder + vertical foregrip + reflex optic
                            FillRect(tex, 10, 28, 22, 7, steelDark);
                            FillRect(tex, 10, 23, 5, 16, grip);
                            FillRect(tex, 34, 19, 28, 25, primary);
                            FillRect(tex, 38, 23, 8, 17, steelLight);
                            FillRect(tex, 50, 23, 8, 17, steelDark);
                            FillRect(tex, 41, 44, 14, 6, steelDark); // red dot
                            FillRect(tex, 46, 45, 5, 3, opticRed);
                            FillRect(tex, 38, 11, 10, 8, grip);
                            FillRect(tex, 62, 28, 40, 11, steel);
                            FillRect(tex, 74, 16, 8, 12, grip); // front vertical grip
                            FillRect(tex, 98, 27, 6, 13, steelDark);
                        }
                        break;

                    case WeaponCategory.RocketLauncher:
                        if (id == "rl_at4")
                        {
                            // AT4 High-Velocity: sleek dark-green smooth tube + iconic yellow band + flared rubber front/rear bumpers (NO bulky warhead!)
                            FillRect(tex, 10, 24, 10, 20, grip); // rear rubber flare
                            FillRect(tex, 20, 27, 86, 14, primary);
                            FillRect(tex, 20, 27, 86, 3, primaryLo);
                            FillRect(tex, 26, 39, 76, 3, primaryHi);
                            FillRect(tex, 80, 27, 9, 14, hazardYel); // iconic yellow AT4 band!
                            FillRect(tex, 46, 16, 10, 11, grip);
                            FillRect(tex, 44, 41, 12, 6, steelDark); // flip-up sight
                            FillRect(tex, 104, 24, 11, 20, grip); // front rubber flare
                        }
                        else if (id == "rl_swarm")
                        {
                            // Schwarm-Werfer: boxy 4-cell quad-pod missile launcher showing multiple rocket warheads!
                            customAccentHandled = true;
                            FillRect(tex, 14, 22, 82, 24, primary); // thick quad-pod box
                            FillRect(tex, 16, 42, 78, 4, primaryHi);
                            FillRect(tex, 22, 26, 66, 3, steelDark); // divider seam
                            FillRect(tex, 46, 12, 10, 10, grip);
                            FillRect(tex, 42, 46, 18, 6, steelDark); // target laser pod
                            FillRect(tex, 54, 47, 5, 4, accent);
                            // Twin stacked visible rocket warheads sticking out!
                            FillRect(tex, 96, 36, 18, 8, steelDark);
                            FillRect(tex, 108, 37, 8, 6, accent);
                            FillRect(tex, 96, 24, 18, 8, steelDark);
                            FillRect(tex, 108, 25, 8, 6, accent);
                        }
                        else if (id == "rl_cryo")
                        {
                            // Frostnova-Werfer: glowing translucent cyan cryo core tank + icy crystal muzzle fins
                            customAccentHandled = true;
                            FillRect(tex, 10, 25, 14, 18, steelDark);
                            FillRect(tex, 24, 27, 74, 14, primary);
                            FillRect(tex, 44, 30, 34, 8, accent); // exposed cryo core tube
                            FillRect(tex, 48, 32, 26, 4, accentHi);
                            FillRect(tex, 50, 16, 10, 11, grip);
                            FillRect(tex, 98, 23, 18, 22, steelDark);
                            FillRect(tex, 106, 26, 12, 16, accent);
                            FillRect(tex, 112, 30, 8, 8, accentHi);
                        }
                        else if (id == "relic_blackhole")
                        {
                            // Singularitäts-Zepter (Relic): Schwebendes Schwarzes Loch zwischen Sonnenkrallen
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.64f, 0.20f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            Color voidBlack = new Color(0.04f, 0.02f, 0.07f);
                            // Ornate void-gold staff shaft
                            FillRect(tex, 8, 29, 52, 6, primaryLo);
                            FillRect(tex, 10, 31, 48, 2, relicViolet);
                            DrawFilledCircle(tex, 10, 32, 5, relicSunYel);
                            // Curved containment claws around floating singularity
                            Line(56f, 34f, 76f, 54f, 4.5f, primary);
                            Line(76f, 54f, 108f, 49f, 3.6f, relicSunYel);
                            Line(56f, 30f, 76f, 10f, 4.5f, primary);
                            Line(76f, 10f, 108f, 15f, 3.6f, relicSunYel);
                            // Floating accretion rings + obsidian void core
                            Ring(94, 32, 16f, 20f, relicViolet);
                            Ring(94, 32, 12f, 15f, relicSunYel);
                            DrawFilledCircle(tex, 94, 32, 10, voidBlack);
                            DrawFilledCircle(tex, 94, 32, 2, relicViolet);
                        }
                        else
                        {
                            // RPG-7: slim olive tube + WOODEN HEAT SHIELD + twin grips + BULBOUS PG-7V WARHEAD!
                            FillRect(tex, 9, 25, 14, 18, steelDark); // flared exhaust
                            FillRect(tex, 23, 29, 76, 10, steel); // slim tube
                            FillRect(tex, 42, 27, 32, 14, wood); // wooden heat-shield sleeve!
                            FillRect(tex, 44, 38, 28, 3, woodHi);
                            FillRect(tex, 46, 15, 9, 12, grip);
                            FillRect(tex, 66, 16, 8, 11, grip);
                            FillRect(tex, 44, 41, 14, 5, steelDark);
                            // Bulbous tapered green/brass RPG-7 warhead
                            FillRect(tex, 99, 26, 13, 16, new Color(0.28f, 0.42f, 0.24f));
                            FillRect(tex, 111, 29, 8, 10, new Color(0.24f, 0.36f, 0.20f));
                            FillRect(tex, 118, 32, 5, 4, brass);
                        }
                        break;

                    case WeaponCategory.Flamethrower:
                        customAccentHandled = true;
                        if (id == "flame_plasma")
                        {
                            // Plasmabrenner X9: glowing cyan plasma canister + copper magnetic nozzle coils + blue plasma flame!
                            FillRect(tex, 10, 26, 18, 12, grip);
                            FillRect(tex, 26, 28, 52, 12, primary);
                            FillRect(tex, 32, 9, 32, 19, steelDark);
                            FillRect(tex, 35, 12, 26, 13, accent); // glowing cyan plasma bottle
                            FillRect(tex, 38, 16, 20, 4, accentHi);
                            FillRect(tex, 78, 30, 30, 8, steelLight);
                            FillRect(tex, 86, 27, 5, 14, copper); // magnetic containment coils
                            FillRect(tex, 97, 27, 5, 14, copper);
                            FillRect(tex, 108, 28, 6, 12, steelDark);
                            FillRect(tex, 114, 30, 10, 8, accentHi); // bright plasma arc flame
                        }
                        else
                        {
                            // Pyro-Flammenwerfer: red pressurized fuel tank w/ hazard stripe + brass nozzle + orange pilot flame
                            FillRect(tex, 10, 26, 18, 12, grip);
                            FillRect(tex, 26, 28, 52, 12, primary);
                            FillRect(tex, 32, 9, 32, 19, new Color(0.84f, 0.20f, 0.14f));
                            FillRect(tex, 36, 14, 24, 5, hazardYel);
                            FillRect(tex, 78, 30, 32, 8, steel);
                            FillRect(tex, 106, 27, 8, 13, brass);
                            FillRect(tex, 114, 31, 10, 6, new Color(1f, 0.65f, 0.16f));
                        }
                        break;

                    case WeaponCategory.Melee:
                        if (id.Contains("chainsaw"))
                        {
                            FillRect(tex, 12, 21, 14, 15, grip);
                            FillRect(tex, 16, 25, 6, 7, opticRed);
                            FillRect(tex, 24, 19, 34, 24, primary);
                            FillRect(tex, 24, 19, 34, 5, primaryLo);
                            FillRect(tex, 28, 38, 26, 5, primaryHi);
                            FillRect(tex, 30, 26, 12, 9, steelDark);
                            FillRect(tex, 42, 43, 18, 5, steelDark);
                            FillRect(tex, 54, 18, 6, 26, steelDark);
                            FillRect(tex, 58, 26, 58, 11, steel);
                            FillRect(tex, 62, 29, 48, 5, steelLight);
                            DrawFilledCircle(tex, 114, 31, 6, steel);
                            for (int tx = 60; tx <= 114; tx += 7)
                            {
                                FillRect(tex, tx, 37, 4, 4, steelLight);
                                FillRect(tex, tx + 3, 22, 4, 4, steelLight);
                            }
                        }
                        else if (id.Contains("hammer"))
                        {
                            FillRect(tex, 10, 27, 74, 10, wood);
                            FillRect(tex, 10, 27, 74, 3, woodDark);
                            FillRect(tex, 10, 25, 24, 14, grip);
                            FillRect(tex, 8, 24, 4, 16, steelDark);
                            FillRect(tex, 74, 25, 10, 14, hazardYel);
                            FillRect(tex, 84, 10, 28, 44, steel);
                            FillRect(tex, 88, 7, 20, 50, steel);
                            FillRect(tex, 84, 46, 28, 8, steelLight);
                            FillRect(tex, 84, 10, 28, 7, steelDark);
                            FillRect(tex, 91, 20, 14, 24, steelDark);
                            FillRect(tex, 94, 24, 8, 16, hazardYel);
                        }
                        else if (id == "relic_chakram")
                        {
                            // Sonnenkranz-Bumerang (Relic): Kreisförmige Sonnen-Glaive mit Obsidian-Nabe & 4 Klingen
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Outer spinning solar-violet chakram ring
                            Ring(64, 32, 17f, 24f, primary);
                            Ring(64, 32, 20f, 23f, relicSunYel);
                            Ring(64, 32, 13f, 16f, relicViolet);
                            // Dark eclipse center hub
                            DrawFilledCircle(tex, 64, 32, 10, new Color(0.06f, 0.02f, 0.10f));
                            DrawFilledCircle(tex, 64, 32, 4, relicSunYel);
                            // 4 protruding crescent glaive blades
                            Line(64f, 54f, 80f, 60f, 3.5f, relicSunYel);
                            Line(64f, 10f, 48f, 4f, 3.5f, relicSunYel);
                            Line(86f, 32f, 104f, 22f, 4.0f, primaryHi);
                            Line(42f, 32f, 24f, 42f, 4.0f, primaryHi);
                            DrawFilledCircle(tex, 104, 22, 3, relicViolet);
                            DrawFilledCircle(tex, 24, 42, 3, relicViolet);
                        }
                        else if (id == "relic_voidkatana")
                        {
                            // Sonnenfinsternis-Sichel (Relic): Geschwungene Mond-Sichel mit Finsternis-Sonne
                            customAccentHandled = true;
                            Color relicViolet = new Color(0.68f, 0.25f, 1.0f);
                            Color relicSunYel = new Color(1.0f, 0.90f, 0.24f);
                            // Long curved scythe shaft
                            Line(10f, 18f, 70f, 34f, 4.8f, primaryLo);
                            Line(12f, 19f, 68f, 34f, 2.0f, relicSunYel);
                            // Eclipse sun-disk core at scythe head
                            DrawFilledCircle(tex, 72, 34, 10, primary);
                            DrawFilledCircle(tex, 72, 34, 7, new Color(0.06f, 0.02f, 0.10f));
                            Ring(72, 34, 7f, 10f, relicSunYel);
                            // Sweeping crescent moon-blade arcing upward & downward
                            for (int i = 0; i <= 54; i++)
                            {
                                float t = i / 54f;
                                float ang = Mathf.Lerp(-1.15f, 1.25f, t);
                                float bx = 76f + Mathf.Cos(ang) * 32f;
                                float by = 32f + Mathf.Sin(ang) * 26f;
                                int ix = Mathf.RoundToInt(bx);
                                int iy = Mathf.RoundToInt(by);
                                int bladeW = Mathf.RoundToInt(Mathf.Lerp(3f, 8f, Mathf.Sin(t * Mathf.PI)));
                                FillRect(tex, ix - bladeW / 2, iy - 2, bladeW, 5, primary);
                                FillRect(tex, ix + 1, iy - 1, Mathf.Max(2, bladeW - 2), 3, relicSunYel);
                                if (i % 5 < 2) FillRect(tex, ix - bladeW / 2, iy - 2, 3, 4, relicViolet);
                            }
                        }
                        else if (id.Contains("katana"))
                        {
                            // Taktik-Katana: long gracefully curved silver blade + gold circular tsuba + diamond-wrapped hilt
                            Line(14f, 18f, 36f, 24f, 4.0f, grip); // wrapped hilt
                            for (int kx = 17; kx <= 32; kx += 5) FillRect(tex, kx, 17 + (kx - 14) / 4, 3, 5, opticRed);
                            FillRect(tex, 35, 16, 6, 17, brass); // round tsuba handguard
                            for (int i = 0; i < 76; i++)
                            {
                                float t = i / 75f;
                                float yBase = 22f + t * 18f + t * t * 6f;
                                int yb = Mathf.RoundToInt(yBase);
                                int thick = i > 64 ? Mathf.Max(2, 7 - (i - 64) / 2) : 6;
                                FillRect(tex, 41 + i, yb, 3, thick, steel);
                                FillRect(tex, 41 + i, yb + thick - 2, 3, 2, steelLight);
                            }
                        }
                        else
                        {
                            // Kampfmesser: rugged serrated Bowie blade + brass crossguard + textured combat grip
                            FillRect(tex, 18, 26, 22, 10, grip);
                            FillRect(tex, 14, 25, 5, 12, brass); // pommel
                            FillRect(tex, 40, 21, 7, 20, brass); // crossguard
                            FillRect(tex, 47, 26, 46, 12, steel);
                            FillRect(tex, 47, 26, 46, 4, steelLight); // razor edge
                            FillRect(tex, 52, 32, 30, 3, steelDark); // fuller blood groove
                            for (int sx = 50; sx <= 68; sx += 4) FillRect(tex, sx, 38, 2, 3, steelLight); // serrated spine
                            // Clipped Bowie tip
                            FillRect(tex, 93, 26, 10, 9, steel);
                            FillRect(tex, 102, 26, 7, 5, steelLight);
                        }
                        break;

                    case WeaponCategory.Grenade:
                        customAccentHandled = true;
                        if (id == "nade_molotov")
                        {
                            // Molotov glass bottle w/ amber fuel + burning cloth rag wick!
                            FillRect(tex, 50, 10, 28, 26, new Color(0.54f, 0.24f, 0.08f)); // bottle body
                            FillRect(tex, 53, 13, 22, 16, new Color(0.98f, 0.56f, 0.14f)); // glowing amber fuel
                            FillRect(tex, 58, 36, 12, 12, new Color(0.68f, 0.42f, 0.18f)); // bottle neck
                            FillRect(tex, 60, 46, 8, 7, new Color(0.88f, 0.84f, 0.72f)); // cloth rag
                            DrawFilledCircle(tex, 64, 54, 6, new Color(1f, 0.42f, 0.08f)); // flame
                            DrawFilledCircle(tex, 64, 54, 3, hazardYel);
                        }
                        else if (id == "nade_smoke")
                        {
                            // Tall M18 smoke canister w/ light band & pull ring
                            FillRect(tex, 48, 10, 32, 38, primary);
                            FillRect(tex, 48, 24, 32, 8, steelLight);
                            FillRect(tex, 54, 48, 20, 6, steelDark);
                            Ring(74, 48, 3f, 6f, brass);
                        }
                        else if (id == "nade_flash")
                        {
                            // Perforated cylindrical flashbang w/ dark stun vent holes
                            FillRect(tex, 49, 11, 30, 36, primary);
                            FillRect(tex, 49, 25, 30, 8, steelLight);
                            for (int vy = 15; vy <= 41; vy += 13)
                            {
                                FillRect(tex, 54, vy, 5, 4, steelDark);
                                FillRect(tex, 69, vy, 5, 4, steelDark);
                            }
                            FillRect(tex, 56, 47, 16, 6, steelDark);
                        }
                        else if (id == "nade_emp")
                        {
                            // Angular tech EMP device w/ copper induction coils & bright cyan core
                            FillRect(tex, 46, 12, 36, 34, steelDark);
                            FillRect(tex, 49, 15, 30, 28, primary);
                            FillRect(tex, 44, 19, 40, 5, copper);
                            FillRect(tex, 44, 33, 40, 5, copper);
                            DrawFilledCircle(tex, 64, 28, 6, Color.white);
                            FillRect(tex, 58, 46, 12, 6, steelLight);
                        }
                        else if (id == "nade_shock")
                        {
                            // Sci-fi Shockwave sphere w/ dual orbital rings
                            DrawFilledCircle(tex, 64, 29, 16, primary);
                            Ring(64, 29, 12f, 16f, steelLight);
                            DrawFilledCircle(tex, 64, 29, 7, Color.white);
                            FillRect(tex, 58, 45, 12, 7, steelDark);
                        }
                        else if (id == "nade_cluster")
                        {
                            // Heavy red cluster bomb w/ 3 brass primer studs
                            DrawFilledCircle(tex, 64, 27, 18, primary);
                            FillRect(tex, 46, 25, 36, 5, steelDark);
                            DrawFilledCircle(tex, 54, 27, 3, hazardYel);
                            DrawFilledCircle(tex, 64, 27, 3, hazardYel);
                            DrawFilledCircle(tex, 74, 27, 3, hazardYel);
                            FillRect(tex, 57, 45, 14, 7, steelLight);
                        }
                        else if (id == "nade_contact")
                        {
                            // Orange-amber contact impact grenade w/ hazard yellow strike band & brass impact nose plunger
                            DrawFilledCircle(tex, 64, 26, 17, primary);
                            FillRect(tex, 47, 23, 34, 6, hazardYel);
                            FillRect(tex, 51, 25, 26, 2, steelDark);
                            DrawFilledCircle(tex, 64, 10, 5, brass);
                            FillRect(tex, 56, 43, 16, 8, steelDark);
                            FillRect(tex, 60, 49, 8, 5, brass);
                        }
                        else
                        {
                            // Classic embossed pineapple frag grenade w/ spoon lever & pin
                            DrawFilledCircle(tex, 64, 27, 17, primary);
                            for (int gy = 16; gy <= 38; gy += 7) FillRect(tex, 50, gy, 28, 2, primaryLo);
                            for (int gx = 53; gx <= 75; gx += 7) FillRect(tex, gx, 13, 2, 28, primaryLo);
                            FillRect(tex, 58, 43, 12, 8, steelLight);
                            FillRect(tex, 49, 28, 6, 19, steelDark); // spoon lever
                            Ring(73, 46, 3f, 5f, brass); // pull ring
                        }
                        break;

                    case WeaponCategory.Placeable:
                        customAccentHandled = true;
                        if (id == "place_riotshield")
                        {
                            // Blue tactical riot shield w/ armored cyan visor window & side handles
                            FillRect(tex, 28, 10, 72, 44, steelDark);
                            FillRect(tex, 32, 14, 64, 36, primary);
                            FillRect(tex, 36, 44, 56, 4, primaryHi);
                            FillRect(tex, 44, 27, 40, 13, glass); // armored viewport visor
                            FillRect(tex, 48, 35, 32, 3, Color.Lerp(glass, Color.white, 0.55f));
                            FillRect(tex, 23, 23, 5, 18, grip);
                            FillRect(tex, 100, 23, 5, 18, grip);
                        }
                        else if (id == "place_barricade")
                        {
                            // Heavy riveted grey steel barricade w/ hazard stripes & buttress legs
                            FillRect(tex, 20, 12, 88, 38, primary);
                            FillRect(tex, 22, 44, 84, 5, primaryHi);
                            FillRect(tex, 24, 25, 80, 7, hazardYel);
                            for (int hx = 28; hx <= 96; hx += 12) FillRect(tex, hx, 25, 6, 7, steelDark);
                            FillRect(tex, 24, 8, 14, 44, steelDark);
                            FillRect(tex, 90, 8, 14, 44, steelDark);
                        }
                        else if (id == "place_tesla")
                        {
                            // Steel base shield topped w/ twin glowing Tesla coils & cyan energy arc!
                            FillRect(tex, 26, 10, 76, 34, primary);
                            FillRect(tex, 30, 14, 68, 26, steelDark);
                            FillRect(tex, 36, 44, 12, 12, copper); // left Tesla coil
                            FillRect(tex, 80, 44, 12, 12, copper); // right Tesla coil
                            DrawFilledCircle(tex, 42, 54, 5, accentHi);
                            DrawFilledCircle(tex, 86, 54, 5, accentHi);
                            Line(44f, 54f, 64f, 50f, 1.8f, accent); // electric arc bridge
                            Line(64f, 50f, 84f, 54f, 1.8f, accent);
                            FillRect(tex, 44, 21, 40, 10, accent);
                        }
                        else if (id == "place_bunker")
                        {
                            // Heavy reinforced concrete/olive pillbox bunker w/ dark firing slit & sandbag trim
                            FillRect(tex, 16, 10, 96, 40, primary);
                            FillRect(tex, 20, 44, 88, 7, steelDark); // heavy roof slab
                            FillRect(tex, 28, 29, 72, 9, new Color(0.05f, 0.06f, 0.08f)); // armored firing slit
                            for (int sx = 18; sx <= 94; sx += 18) // sandbag row
                            {
                                FillRect(tex, sx, 10, 15, 9, new Color(0.62f, 0.54f, 0.36f));
                                FillRect(tex, sx + 2, 16, 11, 2, new Color(0.76f, 0.68f, 0.48f));
                            }
                        }
                        else if (id == "place_frostbarrier")
                        {
                            // Jagged translucent arctic ice-crystal wall rising from cryo base
                            FillRect(tex, 22, 10, 84, 12, steelDark);
                            FillRect(tex, 26, 13, 76, 6, accent);
                            FillRect(tex, 28, 22, 14, 24, primary);
                            FillRect(tex, 44, 22, 16, 34, accentHi);
                            FillRect(tex, 62, 22, 18, 30, primary);
                            FillRect(tex, 82, 22, 16, 26, accentHi);
                        }
                        else
                        {
                            FillRect(tex, 26, 10, 76, 44, primary);
                            FillRect(tex, 30, 14, 68, 36, steelDark);
                            FillRect(tex, 34, 18, 60, 28, primary);
                            FillRect(tex, 34, 42, 60, 4, primaryHi);
                            FillRect(tex, 44, 25, 40, 14, glass);
                        }
                        break;

                    case WeaponCategory.HandShield:
                        customAccentHandled = true;
                        if (id == "shield_steelplate")
                        {
                            // Heavy ballistic dark-steel plate oriented +X forward (symmetrical vertically for top-down holding)
                            FillRect(tex, 38, 18, 12, 28, grip); // heavy rear handle brace
                            FillRect(tex, 48, 3, 24, 58, steelDark); // outer thick armor edge
                            FillRect(tex, 51, 5, 22, 54, primary); // solid gunmetal plate body
                            FillRect(tex, 69, 6, 6, 52, steelLight); // hardened front strike bevel
                            // Riveted bolts & tactical hazard stripes
                            for (int ry = 9; ry <= 55; ry += 11)
                                FillRect(tex, 54, ry, 4, 4, steelLight);
                            FillRect(tex, 57, 13, 8, 10, hazardYel);
                            FillRect(tex, 57, 41, 8, 10, hazardYel);
                            FillRect(tex, 59, 16, 4, 4, steelDark);
                            FillRect(tex, 59, 44, 4, 4, steelDark);
                            FillRect(tex, 60, 26, 6, 12, steelDark); // reinforced center boss
                        }
                        else
                        {
                            // Einsatzschild: lighter curved tactical riot shield oriented +X forward w/ armored viewport slit
                            FillRect(tex, 38, 14, 10, 10, grip); // upper rear grip
                            FillRect(tex, 38, 40, 10, 10, grip); // lower rear grip
                            FillRect(tex, 46, 5, 19, 54, steelDark);
                            FillRect(tex, 49, 7, 17, 50, primary);
                            // Forward curved wings
                            FillRect(tex, 64, 5, 6, 11, primaryHi);
                            FillRect(tex, 64, 48, 6, 11, primaryHi);
                            FillRect(tex, 65, 14, 5, 36, primaryHi);
                            // Central armored cyan visor slit
                            FillRect(tex, 54, 19, 13, 26, steelDark);
                            FillRect(tex, 57, 21, 9, 22, glass);
                            FillRect(tex, 62, 23, 3, 18, Color.Lerp(glass, Color.white, 0.55f));
                        }
                        break;
                }

                // Fallback glowing trim only for any weapon with accentColor that didn't draw custom sci-fi coils
                if (!customAccentHandled && def != null && def.accentColor.a > 0.1f)
                {
                    FillRect(tex, 40, 34, 20, 3, def.accentColor);
                    FillRect(tex, 74, 35, 12, 2, accentHi);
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

            private static Sprite GetOrCreateRoundedFrame(string key, int size, float radiusPx, float borderThickness)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                Texture2D tex = CreateTex(size, size);
                float half = size * 0.5f;
                float r = Mathf.Clamp(radiusPx, 4f, half - 4f);
                float innerHalf = half - r;

                for (int y = 0; y < size; y++)
                {
                    float py = Mathf.Abs((y + 0.5f) - half);
                    float dy = Mathf.Max(0f, py - innerHalf);

                    for (int x = 0; x < size; x++)
                    {
                        float px = Mathf.Abs((x + 0.5f) - half);
                        float dx = Mathf.Max(0f, px - innerHalf);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;

                        // Crisp solid frame from [-borderThickness, 0.5] + soft outer halo out to 3.5px
                        float outerFade = Mathf.Clamp01(1f - Mathf.Max(0f, dist - 0.4f) / 3.2f);
                        float innerCut = Mathf.Clamp01((dist + borderThickness) * 1.15f);
                        float alpha = outerFade * innerCut;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                int b = Mathf.Clamp(Mathf.CeilToInt(r + 4f), 4, size / 2 - 1);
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

            private static Sprite GetOrCreateRelicAura(string key, int size)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                Texture2D tex = CreateTex(size, size);
                float half = size * 0.5f;
                float outer = half - 2f;
                float inner = half * 0.52f;
                Color sunOrange = new Color(1.00f, 0.56f, 0.08f, 1f);
                Color relicViolet = new Color(0.68f, 0.25f, 1.00f, 1f);
                Color relicYellow = new Color(1.00f, 0.90f, 0.24f, 1f);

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
                            float wave = Mathf.Sin(ang * 6f) * 0.5f + 0.5f;
                            float pulse = Mathf.Sin(ang * 3f + 1.2f) * 0.5f + 0.5f;
                            Color baseCol = Color.Lerp(relicViolet, relicYellow, wave);
                            Color col = Color.Lerp(baseCol, sunOrange, 0.35f * pulse);
                            float edge = Mathf.Clamp01(Mathf.Min(dist - inner, outer - dist) * 0.72f + 0.28f);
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

            private static Sprite GetOrCreateRelicBar(string key, int w, int h)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                Texture2D tex = CreateTex(w, h);
                Color sunOrange = new Color(1.00f, 0.56f, 0.08f, 1f);
                Color relicViolet = new Color(0.68f, 0.25f, 1.00f, 1f);
                Color relicYellow = new Color(1.00f, 0.90f, 0.24f, 1f);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int band = ((x + y) / 7) % 3;
                        Color c = band == 0 ? sunOrange : (band == 1 ? relicYellow : relicViolet);
                        tex.SetPixel(x, y, c);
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

            private static Sprite GetOrCreateUpgradeStation(string key)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                int w = 56, h = 44;
                Texture2D tex = CreateTex(w, h);

                Color frame = new Color(0.14f, 0.16f, 0.20f);
                Color steel = new Color(0.26f, 0.30f, 0.36f);
                Color benchWood = new Color(0.42f, 0.29f, 0.17f);
                Color anvilDark = new Color(0.18f, 0.20f, 0.24f);
                Color cyanCore = new Color(0.24f, 0.88f, 0.96f);
                Color goldTrim = new Color(0.96f, 0.78f, 0.24f);

                FillRect(tex, 2, 2, w - 4, h - 4, frame);
                FillRect(tex, 4, 4, w - 8, h - 8, steel);
                FillRect(tex, 6, 8, w - 12, h - 16, benchWood);

                // Left metallic anvil / vise block
                FillRect(tex, 9, 13, 13, 18, anvilDark);
                FillRect(tex, 11, 15, 9, 14, new Color(0.38f, 0.42f, 0.48f));

                // Central glowing upgrade core & blueprint slot
                FillRect(tex, 24, 14, 14, 16, new Color(0.10f, 0.18f, 0.24f));
                FillRect(tex, 26, 16, 10, 12, cyanCore);
                FillRect(tex, 28, 18, 6, 8, Color.white);

                // Right golden gauge & wrench tray
                FillRect(tex, 41, 13, 7, 18, anvilDark);
                FillRect(tex, 42, 16, 5, 4, goldTrim);
                FillRect(tex, 42, 23, 5, 5, goldTrim);

                // Corner rivets
                FillRect(tex, 5, 5, 3, 3, goldTrim);
                FillRect(tex, w - 8, 5, 3, 3, goldTrim);
                FillRect(tex, 5, h - 8, 3, 3, goldTrim);
                FillRect(tex, w - 8, h - 8, 3, 3, goldTrim);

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
                float scaleInv = 64f / size;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 d = new Vector2(x, y) - center;
                        float angle = Mathf.Atan2(d.y, d.x);
                        float rough = (Mathf.PerlinNoise(x * 0.09f + 7f, y * 0.09f + 13f) - 0.5f) * (size * 0.06f);
                        float edge = size * 0.38f + Mathf.Sin(angle * 5f) * (3.5f / scaleInv) + Mathf.Cos(angle * 3f) * (2.5f / scaleInv) + rough;
                        float dist = d.magnitude;
                        if (dist <= edge)
                        {
                            float edgeDist = edge - dist;
                            float rim = edgeDist < (3.0f / scaleInv) ? 0.56f : 1.0f;
                            float strata = Mathf.Abs(Mathf.Sin((x * 0.14f + y * 0.22f) * scaleInv + Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 2.4f));
                            float fissure = strata < 0.12f ? 0.68f : 1.0f;
                            float grain = (Mathf.PerlinNoise(x * 0.18f * scaleInv, y * 0.18f * scaleInv) - 0.5f) * 0.20f;
                            float facet = (Mathf.PerlinNoise(x * 0.42f * scaleInv, y * 0.42f * scaleInv) - 0.5f) * 0.10f;
                            float topSpec = Mathf.Clamp01((y - center.y) / (size * 0.42f)) * 0.14f;
                            float light = Mathf.Clamp01((0.76f + (y - center.y) / size * 0.36f - (x - center.x) / size * 0.16f + grain + facet + topSpec) * rim * fissure);
                            float a = Mathf.Clamp01(edgeDist + 0.6f);
                            tex.SetPixel(x, y, new Color(0.42f * light, 0.45f * light, 0.50f * light, a));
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
                        // High-resolution fractured basalt strata, secondary micro-fissures & mineral flecks
                        float warp = PeriodicSmoothNoise(x, y, size, size, 16, 1009) * 3.4f
                                   + PeriodicSmoothNoise(x, y, size, size, 8, 1031) * 1.1f;
                        float ridge = Mathf.Abs(Mathf.Sin(nx * 2f + ny * 3f + warp));
                        float crossRidge = Mathf.Abs(Mathf.Cos(nx * 4f - ny * 2f + warp * 0.7f));
                        float macro = (PeriodicSmoothNoise(x, y, size, size, 32, 1013) - 0.5f) * 0.25f;
                        float mid = (PeriodicSmoothNoise(x, y, size, size, 12, 1019) - 0.5f) * 0.15f;
                        float fine = (PeriodicSmoothNoise(x, y, size, size, 4, 1039) - 0.5f) * 0.08f;
                        float speckle = (TileHash(x, y, 1021) - 0.5f) * 0.06f;

                        float lum = 0.79f + ridge * 0.22f + macro + mid + fine + speckle;
                        if (ridge < 0.09f) lum *= 0.48f;
                        else if (ridge < 0.16f) lum += 0.07f; // Crisp fracture rim highlight
                        if (crossRidge < 0.065f) lum *= 0.68f;

                        // Subtle quartz/mineral flecks inside basalt rock
                        float mineral = TileHash(x / 2, y / 2, 1049);
                        float bBoost = mineral > 0.992f ? 0.14f : 0f;

                        lum = Mathf.Clamp(lum, 0.26f, 1.0f);
                        px[y * size + x] = new Color(lum + bBoost * 0.5f, lum + bBoost * 0.7f, Mathf.Min(1f, lum * 1.05f + bBoost), 1f);
                    }
                }
                return CreateTiledSpriteFromPixels(key, size, size, px, 36f);
            }

            private static Sprite GetOrCreateBorderCliffDecal(string key, int size)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                Texture2D tex = CreateTex(size, size);
                Color[] px = new Color[size * size];
                Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 d = new Vector2(x, y) - center;
                        float dist = d.magnitude / (size * 0.47f);
                        float ang = Mathf.Atan2(d.y, d.x);
                        float lobes = 0.74f + 0.16f * Mathf.Sin(ang * 4f + 0.8f) + 0.10f * Mathf.Cos(ang * 7f - 1.1f);
                        float n1 = Mathf.PerlinNoise(x * 0.06f + 13f, y * 0.06f + 29f);
                        float n2 = Mathf.PerlinNoise(x * 0.17f + 41f, y * 0.17f + 67f);
                        float bound = lobes + (n1 - 0.5f) * 0.24f;
                        if (dist > bound) continue;

                        float edgeFade = Mathf.Clamp01((bound - dist) * 5.5f);
                        float crackWave = Mathf.Abs(Mathf.Sin((d.x * 0.09f - d.y * 0.13f) + n1 * 4.2f));
                        float crackMask = crackWave < 0.09f ? 0.44f : 1.0f;
                        float grit = (n2 - 0.5f) * 0.22f;
                        float moss = (n1 > 0.68f && dist > bound * 0.55f) ? 0.12f : 0f;
                        float lum = Mathf.Clamp01((0.36f + grit + (y - center.y) / (size * 0.9f) * 0.14f) * crackMask);
                        px[y * size + x] = new Color(
                            Mathf.Clamp01(lum * 0.95f - moss * 0.3f),
                            Mathf.Clamp01(lum * 0.98f + moss),
                            Mathf.Clamp01(lum * 1.08f),
                            edgeFade * 0.86f);
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 5.4f);
                _spriteCache[key] = sp;
                return sp;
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
                if (_accCache.TryGetValue(accIdx, out Sprite cached) && cached != null) return cached;

                const int sz = 96;
                const float sc = sz / 64f;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                Color[] px = new Color[sz * sz];

                void Plot(int x, int y, Color c)
                {
                    if (x < 0 || x >= sz || y < 0 || y >= sz || c.a <= 0.001f) return;
                    if (c.a >= 0.995f)
                    {
                        px[y * sz + x] = c;
                        return;
                    }
                    Color dst = px[y * sz + x];
                    float outA = c.a + dst.a * (1f - c.a);
                    if (outA <= 0.0001f) return;
                    Color blended = (c * c.a + dst * dst.a * (1f - c.a)) / outA;
                    blended.a = Mathf.Clamp01(outA);
                    px[y * sz + x] = blended;
                }
                void FillRect(int x0, int y0, int x1, int y1, Color c)
                {
                    int sx0 = Mathf.RoundToInt(x0 * sc), sy0 = Mathf.RoundToInt(y0 * sc);
                    int sx1 = Mathf.RoundToInt(x1 * sc), sy1 = Mathf.RoundToInt(y1 * sc);
                    for (int y = sy0; y <= sy1; y++)
                        for (int x = sx0; x <= sx1; x++)
                            Plot(x, y, c);
                }
                void FillRotBox(float cx, float cy, float w, float h, float deg, Color c)
                {
                    cx *= sc; cy *= sc; w *= sc; h *= sc;
                    float rad = -deg * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(rad);
                    float sin = Mathf.Sin(rad);
                    float hw = w * 0.5f;
                    float hh = h * 0.5f;
                    int bound = Mathf.CeilToInt(Mathf.Sqrt(hw * hw + hh * hh)) + 1;
                    int minX = Mathf.Max(0, Mathf.FloorToInt(cx - bound));
                    int maxX = Mathf.Min(sz - 1, Mathf.CeilToInt(cx + bound));
                    int minY = Mathf.Max(0, Mathf.FloorToInt(cy - bound));
                    int maxY = Mathf.Min(sz - 1, Mathf.CeilToInt(cy + bound));
                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int x = minX; x <= maxX; x++)
                        {
                            float dx = x - cx;
                            float dy = y - cy;
                            float lx = dx * cos - dy * sin;
                            float ly = dx * sin + dy * cos;
                            if (Mathf.Abs(lx) <= hw && Mathf.Abs(ly) <= hh)
                                Plot(x, y, c);
                        }
                    }
                }
                void FillDiamond(float cx, float cy, float w, float h, float deg, Color c)
                {
                    cx *= sc; cy *= sc; w *= sc; h *= sc;
                    float rad = -deg * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(rad);
                    float sin = Mathf.Sin(rad);
                    float hw = Mathf.Max(1f, w * 0.5f);
                    float hh = Mathf.Max(1f, h * 0.5f);
                    int bound = Mathf.CeilToInt(Mathf.Sqrt(hw * hw + hh * hh)) + 1;
                    for (int y = Mathf.Max(0, Mathf.FloorToInt(cy - bound)); y <= Mathf.Min(sz - 1, Mathf.CeilToInt(cy + bound)); y++)
                        for (int x = Mathf.Max(0, Mathf.FloorToInt(cx - bound)); x <= Mathf.Min(sz - 1, Mathf.CeilToInt(cx + bound)); x++)
                        {
                            float dx = x - cx, dy = y - cy;
                            float lx = Mathf.Abs(dx * cos - dy * sin) / hw;
                            float ly = Mathf.Abs(dx * sin + dy * cos) / hh;
                            if (lx + ly <= 1f) Plot(x, y, c);
                        }
                }
                void FillCircle(float cx, float cy, float r, Color c)
                {
                    cx *= sc; cy *= sc; r *= sc;
                    float r2 = r * r;
                    for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                        for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2)
                                Plot(x, y, c);
                }
                void FillGlow(float cx, float cy, float rx, float ry, Color c)
                {
                    cx *= sc; cy *= sc; rx *= sc; ry *= sc;
                    for (int y = Mathf.Max(0, Mathf.FloorToInt(cy - ry)); y <= Mathf.Min(sz - 1, Mathf.CeilToInt(cy + ry)); y++)
                        for (int x = Mathf.Max(0, Mathf.FloorToInt(cx - rx)); x <= Mathf.Min(sz - 1, Mathf.CeilToInt(cx + rx)); x++)
                        {
                            float dx = (x - cx) / Mathf.Max(1f, rx);
                            float dy = (y - cy) / Mathf.Max(1f, ry);
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < 1f)
                            {
                                float a = Mathf.Pow(1f - d, 1.75f) * c.a;
                                Plot(x, y, new Color(c.r, c.g, c.b, a));
                            }
                        }
                }
                void DrawRing(float cx, float cy, float rx, float ry, float thickness, Color c)
                {
                    cx *= sc; cy *= sc; rx *= sc; ry *= sc; thickness *= sc;
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Mathf.Sqrt(((x - cx) * (x - cx)) / (rx * rx) + ((y - cy) * (y - cy)) / (ry * ry));
                            float innerT = 1f - thickness / Mathf.Max(1f, Mathf.Min(rx, ry));
                            if (d >= innerT && d <= 1.0f) Plot(x, y, c);
                        }
                }

                switch (accIdx)
                {
                    case 1: // Stirnlampe
                        FillGlow(36f, 32f, 24f, 18f, new Color(1f, 0.88f, 0.42f, 0.45f));
                        DrawRing(26f, 32f, 16f, 18f, 4.5f, new Color(0.16f, 0.18f, 0.22f));
                        FillRect(22, 23, 38, 41, new Color(0.22f, 0.24f, 0.28f));
                        FillCircle(35f, 32f, 7.5f, new Color(1f, 0.92f, 0.45f));
                        FillCircle(36f, 32f, 4.0f, Color.white);
                        break;
                    case 2: // Schutzbrille
                        DrawRing(27f, 32f, 20f, 19f, 4f, new Color(0.14f, 0.16f, 0.20f));
                        FillRect(8, 22, 56, 42, new Color(0.18f, 0.22f, 0.26f));
                        FillRect(12, 25, 29, 39, new Color(0.28f, 0.90f, 1f));
                        FillRect(35, 25, 52, 39, new Color(0.28f, 0.90f, 1f));
                        FillRect(14, 34, 21, 37, Color.white);
                        FillRect(37, 34, 44, 37, Color.white);
                        break;
                    case 3: // Hörner-Helm
                        FillRect(14, 14, 50, 32, new Color(0.36f, 0.38f, 0.42f));
                        FillRect(14, 20, 50, 24, new Color(0.24f, 0.26f, 0.30f));
                        FillRotBox(19f, 38f, 10f, 22f, 40f, new Color(0.86f, 0.80f, 0.68f));
                        FillCircle(12f, 46f, 4.8f, new Color(0.96f, 0.92f, 0.84f));
                        FillRotBox(45f, 38f, 10f, 22f, -40f, new Color(0.86f, 0.80f, 0.68f));
                        FillCircle(52f, 46f, 4.8f, new Color(0.96f, 0.92f, 0.84f));
                        break;
                    case 4: // Heiligenschein
                        FillGlow(32f, 32f, 28f, 15f, new Color(1f, 0.88f, 0.32f, 0.48f));
                        DrawRing(32f, 32f, 24f, 10.5f, 3.6f, new Color(1f, 0.86f, 0.28f));
                        DrawRing(32f, 32f, 19.5f, 7.2f, 2.2f, new Color(1f, 0.98f, 0.78f, 0.92f));
                        break;
                    case 5: // Krone
                        FillGlow(32f, 34f, 26f, 22f, new Color(1f, 0.80f, 0.18f, 0.36f));
                        FillRect(12, 16, 52, 27, new Color(0.98f, 0.76f, 0.16f));
                        FillRect(14, 27, 21, 43, new Color(1f, 0.84f, 0.22f));
                        FillRect(27, 27, 37, 49, new Color(1f, 0.86f, 0.24f));
                        FillRect(43, 27, 50, 43, new Color(1f, 0.84f, 0.22f));
                        FillCircle(32f, 23f, 4.5f, new Color(0.95f, 0.20f, 0.32f));
                        break;
                    case 6: // Kristall-Aura
                        FillGlow(32f, 32f, 26f, 26f, new Color(0.32f, 0.92f, 1f, 0.38f));
                        for (int k = 0; k < 3; k++)
                        {
                            float ang = k * 120f * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 18f;
                            float cy = 32f + Mathf.Sin(ang) * 18f;
                            Color cCol = k % 2 == 0 ? new Color(0.32f, 0.92f, 1f) : new Color(0.76f, 0.42f, 1f);
                            float deg = ang * Mathf.Rad2Deg - 90f;
                            FillDiamond(cx, cy, 11f, 18f, deg, cCol);
                            FillDiamond(cx, cy, 5f, 10f, deg, Color.white);
                        }
                        break;
                    case 7: // Piraten-Kopftuch
                        FillRotBox(9f, 20f, 7f, 14f, 32f, new Color(0.78f, 0.16f, 0.20f));
                        FillRect(14, 24, 54, 44, new Color(0.82f, 0.18f, 0.22f));
                        FillRect(14, 20, 55, 25, new Color(0.96f, 0.84f, 0.32f));
                        FillCircle(13f, 27f, 6.2f, new Color(0.68f, 0.12f, 0.16f));
                        break;
                    case 8: // Ninja-Stirnband
                        FillRotBox(12f, 38f, 18f, 5f, 18f, new Color(0.16f, 0.18f, 0.24f));
                        FillRotBox(13f, 26f, 16f, 4.5f, -20f, new Color(0.16f, 0.18f, 0.24f));
                        FillRect(12, 26, 56, 38, new Color(0.16f, 0.18f, 0.24f));
                        FillRect(22, 24, 46, 40, new Color(0.78f, 0.82f, 0.88f));
                        FillCircle(34f, 32f, 3.8f, new Color(0.88f, 0.22f, 0.24f));
                        break;
                    case 9: // Engel-Flügel
                        FillRotBox(17f, 34f, 18f, 36f, 24f, new Color(0.95f, 0.98f, 1f, 0.95f));
                        FillRotBox(21f, 29f, 12f, 24f, 30f, new Color(0.84f, 0.90f, 1f));
                        FillRotBox(47f, 34f, 18f, 36f, -24f, new Color(0.95f, 0.98f, 1f, 0.95f));
                        FillRotBox(43f, 29f, 12f, 24f, -30f, new Color(0.84f, 0.90f, 1f));
                        break;
                    case 10: // Teufel-Hörner
                        FillRotBox(22f, 30f, 9f, 26f, 30f, new Color(0.86f, 0.14f, 0.16f));
                        FillCircle(15f, 42f, 4.2f, new Color(0.20f, 0.06f, 0.08f));
                        FillRotBox(42f, 30f, 9f, 26f, -30f, new Color(0.86f, 0.14f, 0.16f));
                        FillCircle(49f, 42f, 4.2f, new Color(0.20f, 0.06f, 0.08f));
                        break;
                    case 11: // Laser-Visier
                        FillGlow(34f, 32f, 22f, 24f, new Color(1f, 0.18f, 0.24f, 0.48f));
                        FillRect(10, 20, 54, 44, new Color(0.16f, 0.18f, 0.22f));
                        FillRect(13, 24, 51, 40, new Color(1f, 0.22f, 0.30f));
                        FillCircle(42f, 36f, 3.2f, Color.white);
                        break;
                    case 12: // Zylinder-Hut
                        FillRect(8, 12, 56, 20, new Color(0.16f, 0.16f, 0.20f));
                        FillRect(17, 20, 47, 50, new Color(0.24f, 0.24f, 0.28f));
                        FillRect(17, 20, 47, 27, new Color(0.86f, 0.22f, 0.24f));
                        FillRect(31, 20, 39, 27, new Color(0.96f, 0.82f, 0.24f));
                        break;
                    case 13: // Katzen-Ohren
                        FillRotBox(20f, 33f, 14f, 19f, 22f, new Color(0.96f, 0.56f, 0.78f));
                        FillRotBox(20f, 31f, 7f, 11f, 22f, new Color(1f, 0.84f, 0.92f));
                        FillRotBox(44f, 33f, 14f, 19f, -22f, new Color(0.96f, 0.56f, 0.78f));
                        FillRotBox(44f, 31f, 7f, 11f, -22f, new Color(1f, 0.84f, 0.92f));
                        break;
                    case 14: // Samurai-Kamm
                        FillRect(22, 16, 42, 26, new Color(0.22f, 0.22f, 0.26f));
                        FillRotBox(21f, 36f, 7.5f, 28f, 34f, new Color(0.94f, 0.76f, 0.24f));
                        FillRotBox(43f, 36f, 7.5f, 28f, -34f, new Color(0.94f, 0.76f, 0.24f));
                        FillCircle(32f, 24f, 4.8f, new Color(0.92f, 0.22f, 0.22f));
                        break;
                    case 15: // Sternen-Kranz
                        DrawRing(32f, 32f, 21f, 21f, 2.5f, new Color(0.76f, 0.88f, 1f, 0.58f));
                        for (int k = 0; k < 4; k++)
                        {
                            float ang = k * 90f * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 20f;
                            float cy = 32f + Mathf.Sin(ang) * 20f;
                            FillCircle(cx, cy, 5.8f, new Color(0.76f, 0.88f, 1f));
                            FillCircle(cx, cy, 2.8f, Color.white);
                        }
                        break;
                    case 16: // Energie-Kern
                        FillGlow(32f, 32f, 28f, 28f, new Color(0.28f, 1f, 0.72f, 0.42f));
                        DrawRing(32f, 32f, 25f, 25f, 3.6f, new Color(0.28f, 1f, 0.72f, 0.92f));
                        DrawRing(32f, 32f, 18.5f, 18.5f, 2.6f, new Color(0.75f, 1f, 0.90f, 0.82f));
                        break;
                    case 17: // Schatten-Umhang
                        FillGlow(32f, 30f, 28f, 28f, new Color(0.46f, 0.22f, 0.72f, 0.78f));
                        DrawRing(32f, 30f, 22f, 22f, 3.2f, new Color(0.68f, 0.38f, 0.96f, 0.82f));
                        break;
                    case 18: // Phönix-Flügel
                        FillRotBox(16f, 34f, 18f, 38f, 26f, new Color(1f, 0.46f, 0.10f, 0.95f));
                        FillRotBox(19f, 28f, 11f, 25f, 34f, new Color(1f, 0.84f, 0.22f));
                        FillRotBox(48f, 34f, 18f, 38f, -26f, new Color(1f, 0.46f, 0.10f, 0.95f));
                        FillRotBox(45f, 28f, 11f, 25f, -34f, new Color(1f, 0.84f, 0.22f));
                        break;
                    case 19: // Cyber-Antennen
                        FillRect(17, 14, 23, 42, new Color(0.22f, 0.26f, 0.32f));
                        FillRect(41, 14, 47, 42, new Color(0.22f, 0.26f, 0.32f));
                        FillCircle(20f, 46f, 5.8f, new Color(0.18f, 0.94f, 1f));
                        FillCircle(44f, 46f, 5.8f, new Color(0.18f, 0.94f, 1f));
                        FillCircle(20f, 46f, 2.5f, Color.white);
                        FillCircle(44f, 46f, 2.5f, Color.white);
                        break;
                    case 20: // Platin-Tiara
                        FillRect(12, 18, 52, 28, new Color(0.84f, 0.92f, 1f));
                        FillRect(16, 28, 22, 41, new Color(0.88f, 0.94f, 1f));
                        FillRect(28, 28, 36, 48, new Color(0.95f, 0.98f, 1f));
                        FillRect(42, 28, 48, 41, new Color(0.88f, 0.94f, 1f));
                        FillCircle(32f, 25f, 4.8f, new Color(0.22f, 0.68f, 1f));
                        break;
                    case 21: // Blitz-Kranz
                        DrawRing(32f, 32f, 22f, 22f, 2.8f, new Color(0.32f, 0.86f, 1f, 0.72f));
                        for (int k = 0; k < 4; k++)
                        {
                            float ang = (k * 90f + 45f) * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 21f;
                            float cy = 32f + Mathf.Sin(ang) * 21f;
                            FillCircle(cx, cy, 6.0f, new Color(0.32f, 0.86f, 1f));
                            FillCircle(cx, cy, 3.0f, new Color(1f, 0.94f, 0.45f));
                        }
                        break;
                    case 22: // Mecha-Visier
                        FillGlow(34f, 32f, 22f, 24f, new Color(1f, 0.68f, 0.14f, 0.42f));
                        FillRect(8, 20, 56, 44, new Color(0.24f, 0.26f, 0.30f));
                        FillRect(11, 25, 29, 39, new Color(1f, 0.68f, 0.14f));
                        FillRect(35, 25, 53, 39, new Color(1f, 0.68f, 0.14f));
                        FillRect(13, 34, 21, 37, Color.white);
                        FillRect(37, 34, 45, 37, Color.white);
                        break;
                    case 23: // Dämonen-Flügel
                        FillRotBox(17f, 34f, 18f, 36f, 30f, new Color(0.76f, 0.10f, 0.18f, 0.94f));
                        FillRotBox(20f, 36f, 7f, 26f, 48f, new Color(0.24f, 0.06f, 0.10f));
                        FillRotBox(47f, 34f, 18f, 36f, -30f, new Color(0.76f, 0.10f, 0.18f, 0.94f));
                        FillRotBox(44f, 36f, 7f, 26f, -48f, new Color(0.24f, 0.06f, 0.10f));
                        break;
                    case 24: // Runen-Zirkel
                        DrawRing(32f, 32f, 22f, 22f, 3.0f, new Color(0.76f, 0.36f, 1f, 0.78f));
                        for (int k = 0; k < 6; k++)
                        {
                            float ang = k * 60f * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 21.5f;
                            float cy = 32f + Mathf.Sin(ang) * 21.5f;
                            FillRotBox(cx, cy, 5.5f, 9f, ang * Mathf.Rad2Deg - 90f, new Color(0.76f, 0.36f, 1f));
                        }
                        break;
                    case 25: // Drachen-Hörner
                        FillRotBox(21f, 32f, 10f, 30f, 36f, new Color(0.26f, 0.18f, 0.12f));
                        FillCircle(12f, 45f, 5.2f, new Color(0.98f, 0.68f, 0.16f));
                        FillRotBox(43f, 32f, 10f, 30f, -36f, new Color(0.26f, 0.18f, 0.12f));
                        FillCircle(52f, 45f, 5.2f, new Color(0.98f, 0.68f, 0.16f));
                        break;
                    case 26: // Nova-Reaktor
                        FillGlow(32f, 32f, 28f, 28f, new Color(1f, 0.78f, 0.24f, 0.44f));
                        DrawRing(32f, 32f, 24.5f, 24.5f, 3.4f, new Color(1f, 0.72f, 0.18f));
                        DrawRing(32f, 32f, 18.5f, 18.5f, 3.0f, new Color(0.38f, 0.94f, 1f));
                        break;
                    case 27: // Götter-Aura
                        FillGlow(32f, 32f, 29f, 29f, new Color(1f, 0.94f, 0.56f, 0.50f));
                        DrawRing(32f, 32f, 23f, 23f, 3.2f, new Color(1f, 0.90f, 0.42f));
                        FillRect(20, 26, 44, 34, new Color(1f, 0.92f, 0.44f));
                        FillRect(21, 34, 26, 44, new Color(1f, 0.92f, 0.44f));
                        FillRect(29, 34, 35, 48, new Color(1f, 0.92f, 0.44f));
                        FillRect(38, 34, 43, 44, new Color(1f, 0.92f, 0.44f));
                        for (int k = 0; k < 4; k++)
                        {
                            float ang = k * 90f * Mathf.Deg2Rad;
                            FillCircle(32f + Mathf.Cos(ang) * 23f, 32f + Mathf.Sin(ang) * 23f, 4.6f, Color.white);
                        }
                        break;
                    case 28: // Taktik-Helm
                        FillCircle(32f, 30f, 18f, new Color(0.28f, 0.36f, 0.24f));
                        FillRect(12, 24, 52, 31, new Color(0.18f, 0.20f, 0.18f));
                        FillRect(22, 31, 42, 41, new Color(0.16f, 0.18f, 0.20f));
                        FillCircle(26f, 37f, 4.2f, new Color(0.32f, 0.98f, 0.42f));
                        FillCircle(38f, 37f, 4.2f, new Color(0.32f, 0.98f, 0.42f));
                        break;
                    case 29: // Feuer-Kranz
                        FillGlow(32f, 32f, 27f, 27f, new Color(1f, 0.38f, 0.08f, 0.44f));
                        DrawRing(32f, 32f, 21f, 21f, 2.8f, new Color(1f, 0.56f, 0.12f, 0.85f));
                        for (int k = 0; k < 6; k++)
                        {
                            float ang = k * 60f * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 21f;
                            float cy = 32f + Mathf.Sin(ang) * 21f;
                            FillCircle(cx, cy, 5.8f, new Color(1f, 0.44f, 0.10f));
                            FillCircle(cx, cy, 3.0f, new Color(1f, 0.90f, 0.32f));
                        }
                        break;
                    case 30: // Kryo-Visier
                        FillGlow(34f, 32f, 22f, 24f, new Color(0.36f, 0.94f, 1f, 0.46f));
                        FillRect(8, 20, 56, 44, new Color(0.16f, 0.24f, 0.32f));
                        FillRect(11, 24, 53, 40, new Color(0.36f, 0.94f, 1f));
                        FillRect(15, 34, 30, 38, Color.white);
                        break;
                    case 31: // Fuchs-Ohren
                        FillRotBox(20f, 33f, 14f, 22f, 24f, new Color(0.96f, 0.48f, 0.14f));
                        FillRotBox(20f, 31f, 7f, 12f, 24f, new Color(0.98f, 0.94f, 0.88f));
                        FillRotBox(44f, 33f, 14f, 22f, -24f, new Color(0.96f, 0.48f, 0.14f));
                        FillRotBox(44f, 31f, 7f, 12f, -24f, new Color(0.98f, 0.94f, 0.88f));
                        break;
                    case 32: // Donner-Flügel
                        FillRotBox(16f, 34f, 18f, 38f, 28f, new Color(0.28f, 0.84f, 1f, 0.95f));
                        FillRotBox(19f, 36f, 7f, 27f, 44f, new Color(1f, 0.90f, 0.28f));
                        FillRotBox(48f, 34f, 18f, 38f, -28f, new Color(0.28f, 0.84f, 1f, 0.95f));
                        FillRotBox(45f, 36f, 7f, 27f, -44f, new Color(1f, 0.90f, 0.28f));
                        break;
                    case 33: // Pharao-Krone
                        FillRect(12, 14, 52, 42, new Color(0.94f, 0.78f, 0.20f));
                        FillRect(15, 16, 22, 39, new Color(0.12f, 0.34f, 0.84f));
                        FillRect(42, 16, 49, 39, new Color(0.12f, 0.34f, 0.84f));
                        FillCircle(32f, 48f, 7.8f, new Color(1f, 0.86f, 0.24f));
                        FillCircle(32f, 45f, 3.8f, new Color(0.18f, 0.90f, 1f));
                        break;
                    case 34: // Vampir-Kragen
                        FillGlow(32f, 30f, 26f, 26f, new Color(0.72f, 0.08f, 0.18f, 0.55f));
                        FillRotBox(17f, 36f, 12f, 26f, 34f, new Color(0.20f, 0.05f, 0.10f));
                        FillRotBox(47f, 36f, 12f, 26f, -34f, new Color(0.20f, 0.05f, 0.10f));
                        FillCircle(32f, 18f, 5.5f, new Color(0.96f, 0.12f, 0.26f));
                        break;
                    case 35: // Plasma-Heiligenschein
                        FillGlow(32f, 32f, 28f, 16f, new Color(0.96f, 0.30f, 1f, 0.52f));
                        DrawRing(32f, 32f, 25f, 11f, 3.4f, new Color(0.96f, 0.32f, 1f));
                        DrawRing(32f, 32f, 18f, 7.2f, 2.8f, new Color(0.28f, 0.96f, 1f));
                        break;
                    case 36: // Orbital-Satelliten
                        DrawRing(32f, 32f, 23f, 23f, 2.5f, new Color(0.42f, 0.86f, 1f, 0.72f));
                        DrawRing(32f, 32f, 18f, 18f, 2.0f, new Color(0.92f, 0.96f, 1f, 0.50f));
                        for (int k = 0; k < 3; k++)
                        {
                            float ang = (k * 120f + 30f) * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 23f;
                            float cy = 32f + Mathf.Sin(ang) * 23f;
                            int bx = Mathf.RoundToInt(cx);
                            int by = Mathf.RoundToInt(cy);
                            FillRect(bx - 4, by - 4, bx + 4, by + 4, new Color(0.84f, 0.90f, 0.98f));
                            FillCircle(cx, cy, 2.5f, new Color(0.26f, 0.94f, 1f));
                        }
                        break;
                    case 37: // Mecha-Hörner
                        FillRect(24, 18, 40, 29, new Color(0.88f, 0.20f, 0.22f));
                        FillRotBox(21f, 36f, 7f, 26f, 52f, new Color(0.96f, 0.96f, 1f));
                        FillRotBox(43f, 36f, 7f, 26f, -52f, new Color(0.96f, 0.96f, 1f));
                        FillCircle(32f, 25f, 4.2f, new Color(0.28f, 0.94f, 1f));
                        break;
                    case 38: // Void-Portal
                        FillGlow(32f, 32f, 28f, 28f, new Color(0.46f, 0.14f, 0.92f, 0.56f));
                        DrawRing(32f, 32f, 24f, 24f, 3.6f, new Color(0.70f, 0.28f, 1f));
                        DrawRing(32f, 32f, 18.5f, 18.5f, 3.2f, new Color(0.14f, 0.06f, 0.24f));
                        for (int k = 0; k < 4; k++)
                        {
                            float ang = (k * 90f + 45f) * Mathf.Deg2Rad;
                            FillCircle(32f + Mathf.Cos(ang) * 22f, 32f + Mathf.Sin(ang) * 22f, 4.0f, new Color(0.84f, 0.46f, 1f));
                        }
                        break;
                    case 39: // Smaragd-Flügel
                        FillRotBox(16f, 34f, 17f, 37f, 28f, new Color(0.16f, 0.92f, 0.52f, 0.92f));
                        FillRotBox(19f, 29f, 10f, 25f, 36f, new Color(0.48f, 1f, 0.74f));
                        FillRotBox(48f, 34f, 17f, 37f, -28f, new Color(0.16f, 0.92f, 0.52f, 0.92f));
                        FillRotBox(45f, 29f, 10f, 25f, -36f, new Color(0.48f, 1f, 0.74f));
                        break;
                    case 40: // Ritter-Helm
                        FillRect(14, 14, 50, 42, new Color(0.66f, 0.72f, 0.80f));
                        FillRect(14, 34, 50, 38, new Color(0.96f, 0.80f, 0.24f));
                        FillRect(20, 22, 44, 28, new Color(0.12f, 0.14f, 0.18f));
                        FillCircle(32f, 48f, 7.5f, new Color(0.90f, 0.18f, 0.24f));
                        break;
                    case 41: // Sonnen-Korona
                        FillGlow(32f, 32f, 28f, 28f, new Color(1f, 0.74f, 0.16f, 0.52f));
                        DrawRing(32f, 32f, 19f, 19f, 3.2f, new Color(1f, 0.86f, 0.26f));
                        for (int k = 0; k < 8; k++)
                        {
                            float ang = k * 45f * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 23f;
                            float cy = 32f + Mathf.Sin(ang) * 23f;
                            FillRotBox(cx, cy, 4.5f, 10f, ang * Mathf.Rad2Deg - 90f, new Color(1f, 0.88f, 0.30f));
                        }
                        break;
                    case 42: // Cyber-Samurai
                        FillRect(12, 18, 52, 37, new Color(0.14f, 0.16f, 0.24f));
                        FillRotBox(22f, 43f, 6.5f, 22f, 36f, new Color(0.22f, 0.96f, 1f));
                        FillRotBox(42f, 43f, 6.5f, 22f, -36f, new Color(0.22f, 0.96f, 1f));
                        FillRect(16, 22, 48, 28, new Color(1f, 0.22f, 0.38f));
                        break;
                    case 43: // Blut-Katana-Kranz
                        DrawRing(32f, 32f, 20f, 20f, 2.8f, new Color(0.92f, 0.16f, 0.24f, 0.78f));
                        for (int k = 0; k < 4; k++)
                        {
                            float ang = (k * 90f + 45f) * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 21f;
                            float cy = 32f + Mathf.Sin(ang) * 21f;
                            float deg = ang * Mathf.Rad2Deg;
                            FillRotBox(cx, cy, 4.2f, 18f, deg, new Color(0.94f, 0.96f, 1f));
                            FillRotBox(cx, cy, 8f, 3.5f, deg, new Color(0.92f, 0.18f, 0.24f));
                        }
                        break;
                    case 44: // Galaxie-Nebel
                        FillGlow(32f, 32f, 29f, 29f, new Color(0.46f, 0.24f, 0.96f, 0.50f));
                        DrawRing(32f, 32f, 24f, 24f, 3.2f, new Color(0.32f, 0.88f, 1f));
                        DrawRing(32f, 32f, 18f, 18f, 2.8f, new Color(1f, 0.42f, 0.88f));
                        for (int k = 0; k < 6; k++)
                        {
                            float ang = k * 60f * Mathf.Deg2Rad;
                            Color starCol = k % 2 == 0 ? new Color(0.56f, 0.92f, 1f) : new Color(1f, 0.78f, 0.96f);
                            FillCircle(32f + Mathf.Cos(ang) * 22f, 32f + Mathf.Sin(ang) * 22f, 3.6f, starCol);
                        }
                        break;
                    case 45: // Seraphim-Flügel
                        FillGlow(32f, 32f, 28f, 28f, new Color(1f, 0.94f, 0.68f, 0.45f));
                        FillRotBox(15f, 37f, 18f, 38f, 24f, new Color(1f, 0.96f, 0.76f));
                        FillRotBox(19f, 25f, 13f, 28f, 40f, new Color(1f, 0.86f, 0.36f));
                        FillRotBox(49f, 37f, 18f, 38f, -24f, new Color(1f, 0.96f, 0.76f));
                        FillRotBox(45f, 25f, 13f, 28f, -40f, new Color(1f, 0.86f, 0.36f));
                        break;
                    case 46: // Kaiser-Krone
                        FillGlow(32f, 32f, 27f, 23f, new Color(1f, 0.84f, 0.22f, 0.45f));
                        FillRect(10, 14, 54, 28, new Color(1f, 0.84f, 0.22f));
                        FillRect(12, 28, 20, 44, new Color(1f, 0.88f, 0.30f));
                        FillRect(26, 28, 38, 52, new Color(1f, 0.88f, 0.30f));
                        FillRect(44, 28, 52, 44, new Color(1f, 0.88f, 0.30f));
                        FillCircle(32f, 22f, 4.5f, new Color(0.28f, 0.94f, 1f));
                        FillCircle(18f, 21f, 3.5f, new Color(0.98f, 0.22f, 0.34f));
                        FillCircle(46f, 21f, 3.5f, new Color(0.98f, 0.22f, 0.34f));
                        break;
                    case 47: // Apex-Singularität
                        FillGlow(32f, 32f, 29f, 29f, new Color(0.78f, 0.52f, 1f, 0.52f));
                        DrawRing(32f, 32f, 24.5f, 24.5f, 3.2f, new Color(0.32f, 0.96f, 1f));
                        DrawRing(32f, 32f, 18f, 18f, 2.8f, new Color(1f, 0.84f, 0.26f));
                        FillRect(21, 27, 43, 35, Color.white);
                        FillRect(22, 35, 27, 44, Color.white);
                        FillRect(29, 35, 35, 48, Color.white);
                        FillRect(37, 35, 42, 44, Color.white);
                        for (int k = 0; k < 6; k++)
                        {
                            float ang = k * 60f * Mathf.Deg2Rad;
                            float cx = 32f + Mathf.Cos(ang) * 24f;
                            float cy = 32f + Mathf.Sin(ang) * 24f;
                            Color qc = (k % 3 == 0) ? new Color(0.32f, 0.96f, 1f) : (k % 3 == 1 ? new Color(1f, 0.36f, 0.86f) : new Color(1f, 0.88f, 0.28f));
                            FillCircle(cx, cy, 4.8f, qc);
                            FillCircle(cx, cy, 2.2f, Color.white);
                        }
                        break;
                    default:
                        FillCircle(32f, 32f, 16f, Color.white);
                        break;
                }

                // Detail-Pass: sanfte 3D-Lichtschattierung + knackige Kanten-Kontur auf opaken Elementen
                Color[] shaded = (Color[])px.Clone();
                for (int y = 1; y < sz - 1; y++)
                {
                    for (int x = 1; x < sz - 1; x++)
                    {
                        int idx = y * sz + x;
                        Color c = px[idx];
                        if (c.a > 0.72f)
                        {
                            bool edgeBelow = px[(y - 1) * sz + x].a < 0.35f;
                            bool edgeTop = px[(y + 1) * sz + x].a < 0.35f;
                            float shade = edgeBelow ? 0.74f : (edgeTop ? 1.12f : (0.90f + 0.20f * (y / (float)sz)));
                            shaded[idx] = new Color(Mathf.Clamp01(c.r * shade), Mathf.Clamp01(c.g * shade), Mathf.Clamp01(c.b * shade), c.a);
                        }
                    }
                }

                tex.SetPixels(shaded);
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

            private static Sprite GetOrCreateDebrisChunk(string key)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                const int sz = 24;
                Texture2D tex = CreateTex(sz, sz);
                Color[] px = new Color[sz * sz];
                Vector2 center = new Vector2(11.5f, 11.5f);

                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        Vector2 d = new Vector2(x, y) - center;
                        float ang = Mathf.Atan2(d.y, d.x);
                        // Faceted asymmetric stone/splinter silhouette
                        float edge = 8.4f
                            + Mathf.Sin(ang * 3f + 0.7f) * 1.9f
                            + Mathf.Cos(ang * 5f - 1.1f) * 1.1f;
                        float dist = d.magnitude;
                        if (dist <= edge)
                        {
                            float normDist = dist / Mathf.Max(0.1f, edge);
                            float topLight = Mathf.Clamp01((-d.x * 0.45f + d.y * 0.65f) / 14f + 0.88f);
                            float borderDark = normDist > 0.76f ? 0.62f : 1.0f;
                            float lum = Mathf.Clamp(topLight * borderDark, 0.44f, 1.0f);
                            px[y * sz + x] = new Color(lum, lum, lum, 1f);
                        }
                    }
                }

                tex.SetPixels(px);
                tex.Apply();
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
                _spriteCache[key] = sp;
                return sp;
            }

            private static Sprite GetOrCreateDamageCrackTile(string key, int stage)
            {
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                const int size = 128;
                Color[] px = GenerateCrackTilePixels(size, stage);
                return CreateTiledSpriteFromPixels(key, size, size, px, 112f);
            }

            private static Sprite GetOrCreateMaskedDamageCrack(int stage, Sprite maskSprite)
            {
                if (maskSprite == null || maskSprite.texture == null)
                    return GetDamageCrackSprite(stage);

                bool isCircle = maskSprite == CircleSprite || maskSprite == TreeTrunkSprite;
                bool isRock = maskSprite == RockSprite;
                string shapeKey = isCircle ? "Circle" : (isRock ? "Rock" : maskSprite.name);
                string key = $"DamageCrackMasked_{shapeKey}_S{stage}";
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

                int size = isCircle ? 96 : 128;
                float ppu = isCircle ? 96f : (isRock ? 128f / 2.6f : maskSprite.pixelsPerUnit * (128f / Mathf.Max(1f, maskSprite.rect.width)));

                Color[] px = GenerateCrackTilePixels(size, stage);
                Texture2D maskTex = maskSprite.texture;
                Rect r = maskSprite.rect;
                float texW = Mathf.Max(1f, maskTex.width);
                float texH = Mathf.Max(1f, maskTex.height);

                for (int y = 0; y < size; y++)
                {
                    float v = (r.y + ((y + 0.5f) / size) * r.height) / texH;
                    for (int x = 0; x < size; x++)
                    {
                        int idx = y * size + x;
                        if (px[idx].a <= 0.005f) continue;

                        float u = (r.x + ((x + 0.5f) / size) * r.width) / texW;
                        float maskA = maskTex.GetPixelBilinear(u, v).a;
                        float edgeMask = Mathf.Clamp01((maskA - 0.14f) / 0.32f);
                        if (edgeMask <= 0.01f)
                        {
                            px[idx] = Color.clear;
                        }
                        else
                        {
                            Color c = px[idx];
                            c.a *= edgeMask;
                            px[idx] = c;
                        }
                    }
                }

                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels(px);
                tex.Apply();
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
                _spriteCache[key] = sp;
                return sp;
            }

            private static Color[] GenerateCrackTilePixels(int size, int stage)
            {
                Color[] px = new Color[size * size];

                void PlotCrack(int x, int y, Color col)
                {
                    int wx = ((x % size) + size) % size;
                    int wy = ((y % size) + size) % size;
                    int idx = wy * size + wx;
                    Color prev = px[idx];
                    if (col.a >= prev.a)
                        px[idx] = col;
                }

                void DrawFissure(Vector2 a, Vector2 b, float halfWidth, float alpha, bool highlightEdge)
                {
                    Vector2 ab = b - a;
                    float len = ab.magnitude;
                    int steps = Mathf.Max(4, Mathf.CeilToInt(len * 2.2f));
                    int rad = Mathf.CeilToInt(halfWidth) + 1;
                    for (int s = 0; s <= steps; s++)
                    {
                        float t = s / (float)steps;
                        float jitter = Mathf.Sin(t * Mathf.PI * 5f + (a.x + b.y) * 0.25f) * 1.35f;
                        Vector2 perp = len > 0.01f ? new Vector2(-ab.y / len, ab.x / len) : Vector2.up;
                        Vector2 p = Vector2.Lerp(a, b, t) + perp * jitter;
                        int cx = Mathf.RoundToInt(p.x);
                        int cy = Mathf.RoundToInt(p.y);
                        if (highlightEdge)
                            PlotCrack(cx + 1, cy + 1, new Color(0.92f, 0.90f, 0.88f, alpha * 0.52f));
                        for (int dy = -rad; dy <= rad; dy++)
                        {
                            for (int dx = -rad; dx <= rad; dx++)
                            {
                                float dd = Mathf.Sqrt(dx * dx + dy * dy);
                                if (dd <= halfWidth)
                                {
                                    float edgeA = Mathf.Clamp01(1f - dd / (halfWidth + 0.5f)) * alpha;
                                    PlotCrack(cx + dx, cy + dy, new Color(0.05f, 0.04f, 0.04f, edgeA));
                                }
                            }
                        }
                    }
                }

                void DrawChipPit(float cx, float cy, float r, float alpha)
                {
                    int ri = Mathf.CeilToInt(r) + 1;
                    for (int dy = -ri; dy <= ri; dy++)
                    {
                        for (int dx = -ri; dx <= ri; dx++)
                        {
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d <= r)
                            {
                                float edge = d > r * 0.65f ? 0.22f : 0.04f;
                                PlotCrack(Mathf.RoundToInt(cx) + dx, Mathf.RoundToInt(cy) + dy, new Color(edge, edge * 0.9f, edge * 0.85f, alpha));
                            }
                        }
                    }
                }

                // Deterministic fracture clusters tiled seamlessly; first 5 cover center + 4 quadrants so narrow walls/doors always show cracks
                int clusterCount = stage == 1 ? 6 : (stage == 2 ? 9 : 13);
                float baseWidth = stage == 1 ? 0.95f : (stage == 2 ? 1.25f : 1.55f);
                float baseAlpha = stage == 1 ? 0.74f : (stage == 2 ? 0.88f : 0.96f);

                for (int c = 0; c < clusterCount; c++)
                {
                    Vector2 hub = c switch
                    {
                        0 => new Vector2(size * 0.50f, size * 0.52f),
                        1 => new Vector2(size * (0.16f + TileHash(c, stage, 1291) * 0.10f), size * (0.18f + TileHash(c, stage, 1297) * 0.10f)),
                        2 => new Vector2(size * (0.76f + TileHash(c, stage, 1291) * 0.10f), size * (0.74f + TileHash(c, stage, 1297) * 0.10f)),
                        3 => new Vector2(size * (0.18f + TileHash(c, stage, 1291) * 0.10f), size * (0.76f + TileHash(c, stage, 1297) * 0.10f)),
                        4 => new Vector2(size * (0.74f + TileHash(c, stage, 1291) * 0.10f), size * (0.16f + TileHash(c, stage, 1297) * 0.10f)),
                        _ => new Vector2(
                            TileHash(c, 11 + stage * 3, 1301) * size,
                            TileHash(c, 29 + stage * 5, 1307) * size)
                    };

                    if (stage >= 2)
                        DrawChipPit(hub.x, hub.y, stage == 2 ? 2.1f : 3.2f, baseAlpha * 0.88f);

                    int arms = stage == 1 ? 3 : (stage == 2 ? 4 : 5);
                    for (int a = 0; a < arms; a++)
                    {
                        float baseAng = TileHash(c * 13 + a, stage, 1319) * Mathf.PI * 2f;
                        float len1 = (11f + TileHash(c, a + 41, 1321) * 14f) * (stage == 3 ? 1.25f : 1.0f);
                        Vector2 mid = hub + new Vector2(Mathf.Cos(baseAng), Mathf.Sin(baseAng)) * (len1 * 0.55f);
                        float bend = (TileHash(a, c + 7, 1327) - 0.5f) * 1.15f;
                        Vector2 tip = mid + new Vector2(Mathf.Cos(baseAng + bend), Mathf.Sin(baseAng + bend)) * (len1 * 0.55f);

                        DrawFissure(hub, mid, baseWidth, baseAlpha, highlightEdge: true);
                        DrawFissure(mid, tip, baseWidth * 0.75f, baseAlpha * 0.9f, highlightEdge: true);

                        if (stage >= 2 && a % 2 == 0)
                        {
                            float forkAng = baseAng + (a % 4 == 0 ? 0.72f : -0.78f);
                            Vector2 forkTip = mid + new Vector2(Mathf.Cos(forkAng), Mathf.Sin(forkAng)) * (len1 * 0.45f);
                            DrawFissure(mid, forkTip, baseWidth * 0.65f, baseAlpha * 0.82f, highlightEdge: false);
                        }
                    }
                }

                // Stage 3 adds faint scorch soot speckles around heavy fractures
                if (stage >= 3)
                {
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            int idx = y * size + x;
                            if (px[idx].a < 0.05f)
                            {
                                float soot = PeriodicSmoothNoise(x, y, size, size, 16, 1361);
                                if (soot > 0.66f)
                                {
                                    float sa = Mathf.Clamp01((soot - 0.66f) * 1.45f) * 0.34f;
                                    px[idx] = new Color(0.08f, 0.06f, 0.05f, sa);
                                }
                            }
                        }
                    }
                }

                return px;
            }

            private static readonly Dictionary<int, Sprite> _playerSkinCache = new Dictionary<int, Sprite>();

            public static bool TryGetPlayerColorSkinSprite(int colorIndex, out Sprite sprite)
            {
                sprite = null;
                if (colorIndex < 0 || colorIndex >= CosmeticShopSystem.Colors.Length)
                    return false;
                if (CosmeticShopSystem.Colors[colorIndex].price < 450)
                    return false;

                if (_playerSkinCache.TryGetValue(colorIndex, out sprite) && sprite != null)
                    return true;

                sprite = GetOrCreatePlayerColorSkin(colorIndex);
                if (sprite != null)
                {
                    _playerSkinCache[colorIndex] = sprite;
                    return true;
                }
                return false;
            }

            private static Sprite GetOrCreatePlayerColorSkin(int colorIndex)
            {
                const int sz = 96;
                Texture2D tex = CreateTex(sz, sz);
                Color[] px = new Color[sz * sz];
                float half = sz * 0.5f;
                float r = sz * 0.5f - 1.8f;

                float Hash2D(int ix, int iy, int seed)
                {
                    uint h = (uint)(ix * 374761393 + iy * 668265263 + seed * 1442695041);
                    h = (h ^ (h >> 13)) * 1274126177u;
                    h ^= h >> 16;
                    return (h & 0x00FFFFFFu) / 16777215f;
                }

                float SmoothNoise(float u, float v, int seed)
                {
                    int x0 = Mathf.FloorToInt(u);
                    int y0 = Mathf.FloorToInt(v);
                    float fx = u - x0;
                    float fy = v - y0;
                    float sx = fx * fx * (3f - 2f * fx);
                    float sy = fy * fy * (3f - 2f * fy);
                    float n00 = Hash2D(x0, y0, seed);
                    float n10 = Hash2D(x0 + 1, y0, seed);
                    float n01 = Hash2D(x0, y0 + 1, seed);
                    float n11 = Hash2D(x0 + 1, y0 + 1, seed);
                    float nx0 = Mathf.Lerp(n00, n10, sx);
                    float nx1 = Mathf.Lerp(n01, n11, sx);
                    return Mathf.Lerp(nx0, nx1, sy);
                }

                float Fbm(float u, float v, int seed)
                {
                    float sum = 0f;
                    float amp = 0.55f;
                    float freq = 1f;
                    for (int o = 0; o < 3; o++)
                    {
                        sum += SmoothNoise(u * freq, v * freq, seed + o * 97) * amp;
                        freq *= 2.05f;
                        amp *= 0.48f;
                    }
                    return sum;
                }

                void EvalVoronoi(float u, float v, int seed, out float edgeDist, out float cellHash)
                {
                    int gx = Mathf.FloorToInt(u);
                    int gy = Mathf.FloorToInt(v);
                    float d1 = 99f, d2 = 99f;
                    float bestH = 0f;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int cx = gx + ox;
                            int cy = gy + oy;
                            float pxOff = cx + 0.15f + 0.70f * Hash2D(cx, cy, seed);
                            float pyOff = cy + 0.15f + 0.70f * Hash2D(cx, cy, seed + 53);
                            float dx = u - pxOff;
                            float dy = v - pyOff;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < d1)
                            {
                                d2 = d1;
                                d1 = d;
                                bestH = Hash2D(cx, cy, seed + 131);
                            }
                            else if (d < d2)
                            {
                                d2 = d;
                            }
                        }
                    }
                    edgeDist = d2 - d1;
                    cellHash = bestH;
                }

                float StarSparkle(float nx, float ny, float sx, float sy, float radius)
                {
                    float dx = Mathf.Abs(nx - sx);
                    float dy = Mathf.Abs(ny - sy);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float cross = Mathf.Exp(-(dx * 34f)) * Mathf.Exp(-(dy * 9f))
                                + Mathf.Exp(-(dy * 34f)) * Mathf.Exp(-(dx * 9f));
                    float core = Mathf.Clamp01(1f - d / Mathf.Max(0.01f, radius));
                    return Mathf.Clamp01(core * core + cross * 0.55f * Mathf.Clamp01(1f - d / (radius * 2.4f)));
                }

                Color baseSwatch = CosmeticShopSystem.Colors[colorIndex].color;

                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float pxCenter = x + 0.5f;
                        float pyCenter = y + 0.5f;
                        float dx = pxCenter - half;
                        float dy = pyCenter - half;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(r - dist + 0.8f);
                        if (alpha <= 0.001f)
                        {
                            px[y * sz + x] = Color.clear;
                            continue;
                        }

                        float nx = dx / r;
                        float ny = dy / r;
                        float rr = Mathf.Clamp01(dist / r);
                        float ang = Mathf.Atan2(ny, nx);
                        float nz = Mathf.Sqrt(Mathf.Max(0.02f, 1f - rr * rr));
                        float sphereLight = Mathf.Clamp01(0.74f + 0.30f * (-0.42f * nx + 0.55f * ny + 0.72f * nz));
                        float rimShade = Mathf.Lerp(1.0f, 0.72f, Mathf.SmoothStep(0.74f, 1.0f, rr));

                        Color col = baseSwatch;

                        switch (colorIndex)
                        {
                            case 12: // Blut-Karmin: dunkle Karmin-Adern & Rubinrand
                            {
                                EvalVoronoi(nx * 2.8f + 1.2f, ny * 2.8f - 0.8f, 1201, out float ed, out float ch);
                                float vein = 1f - Mathf.SmoothStep(0.02f, 0.14f, ed);
                                Color deepVelvet = new Color(0.32f, 0.02f, 0.06f);
                                Color brightRuby = new Color(0.88f, 0.12f, 0.22f);
                                col = Color.Lerp(deepVelvet, brightRuby, 0.45f + 0.35f * (1f - rr) + ch * 0.20f);
                                col = Color.Lerp(col, new Color(0.14f, 0.01f, 0.03f), vein * 0.78f);
                                float spec = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.34f, 0.38f)) * 1.6f), 2.5f);
                                col += new Color(0.95f, 0.32f, 0.40f) * (spec * 0.42f);
                                break;
                            }
                            case 13: // Abyss-Indigo: tiefer Wirbel & Violett-Schimmer
                            {
                                float swirl = Mathf.Sin(ang * 3f + rr * 7.2f + Fbm(nx * 2.4f, ny * 2.4f, 1303) * 2.4f) * 0.5f + 0.5f;
                                Color abyssCore = new Color(0.06f, 0.04f, 0.22f);
                                Color electricIndigo = new Color(0.28f, 0.20f, 0.84f);
                                Color violetRim = new Color(0.58f, 0.28f, 0.96f);
                                col = Color.Lerp(abyssCore, electricIndigo, Mathf.SmoothStep(0.08f, 0.88f, rr));
                                col = Color.Lerp(col, violetRim, swirl * 0.42f * rr);
                                float innerRing = Mathf.Exp(-Mathf.Pow((rr - 0.62f) * 10f, 2f));
                                col = Color.Lerp(col, new Color(0.62f, 0.52f, 1f), innerRing * 0.45f);
                                break;
                            }
                            case 14: // Aurora-Türkis: Polarlicht-Wellen
                            {
                                float wave1 = Mathf.Sin((nx * 2.2f + ny * 3.1f) + Fbm(nx * 2.5f, ny * 2.5f, 1409) * 3.2f) * 0.5f + 0.5f;
                                float wave2 = Mathf.Cos((nx * -2.8f + ny * 2.1f) * 1.4f) * 0.5f + 0.5f;
                                Color deepTeal = new Color(0.04f, 0.38f, 0.42f);
                                Color auroraCyan = new Color(0.14f, 0.98f, 0.80f);
                                Color auroraGreen = new Color(0.24f, 0.90f, 0.54f);
                                Color auroraViolet = new Color(0.46f, 0.40f, 0.98f);
                                col = Color.Lerp(deepTeal, auroraCyan, wave1);
                                col = Color.Lerp(col, auroraGreen, wave2 * 0.48f);
                                col = Color.Lerp(col, auroraViolet, Mathf.SmoothStep(0.55f, 1.0f, rr) * (1f - wave1) * 0.58f);
                                break;
                            }
                            case 15: // Plasma-Violett: heißer Plasma-Kern & Lichtbögen
                            {
                                float arc = Mathf.Sin(ang * 4f + rr * 10f) * Mathf.Cos(ang * 2f - rr * 6f);
                                float ring1 = Mathf.Exp(-Mathf.Pow((rr - 0.56f + arc * 0.06f) * 14f, 2f));
                                float ring2 = Mathf.Exp(-Mathf.Pow((rr - 0.80f - arc * 0.04f) * 16f, 2f));
                                Color outerViolet = new Color(0.44f, 0.08f, 0.72f);
                                Color midPlasma = new Color(0.88f, 0.24f, 1.00f);
                                Color hotCore = new Color(1.00f, 0.86f, 1.00f);
                                col = Color.Lerp(midPlasma, outerViolet, Mathf.SmoothStep(0.35f, 1.0f, rr));
                                col = Color.Lerp(col, hotCore, Mathf.Pow(Mathf.Clamp01(1f - rr * 1.15f), 1.8f));
                                col = Color.Lerp(col, new Color(0.98f, 0.74f, 1f), Mathf.Clamp01(ring1 * 0.72f + ring2 * 0.55f));
                                break;
                            }
                            case 16: // Solargold: gebürstetes Sonnengold & Glanz
                            {
                                float rays = Mathf.Sin(ang * 12f) * 0.5f + 0.5f;
                                float band = Mathf.Exp(-Mathf.Pow((nx * 0.7f - ny * 0.7f + 0.12f) * 4.5f, 2f));
                                Color darkAmber = new Color(0.68f, 0.42f, 0.05f);
                                Color richGold = new Color(1.00f, 0.80f, 0.16f);
                                Color paleGold = new Color(1.00f, 0.96f, 0.64f);
                                col = Color.Lerp(richGold, darkAmber, Mathf.SmoothStep(0.30f, 1.0f, rr) * 0.82f);
                                col = Color.Lerp(col, paleGold, rays * 0.18f * (1f - rr * 0.3f));
                                col = Color.Lerp(col, Color.white, band * 0.55f);
                                break;
                            }
                            case 17: // Phantom-Schwarz: Carbon-Wabenmuster & Gunmetal-Rim
                            {
                                float hx = nx * 9.5f;
                                float hy = ny * 9.5f;
                                float diag1 = Mathf.Abs(Mathf.Sin(hx * 1.4f + hy * 0.8f));
                                float diag2 = Mathf.Abs(Mathf.Sin(hx * 1.4f - hy * 0.8f));
                                float weave = Mathf.Clamp01(diag1 * 0.55f + diag2 * 0.45f);
                                Color carbonDark = new Color(0.08f, 0.09f, 0.12f);
                                Color carbonSheen = new Color(0.24f, 0.27f, 0.34f);
                                col = Color.Lerp(carbonDark, carbonSheen, Mathf.SmoothStep(0.35f, 0.88f, weave));
                                float bevel = Mathf.Exp(-Mathf.Pow((rr - 0.88f) * 16f, 2f));
                                col = Color.Lerp(col, new Color(0.46f, 0.52f, 0.64f), bevel * 0.65f);
                                break;
                            }
                            case 18: // Nebel-Grau: rauchiger Titan-Marmor
                            {
                                float smoke = Fbm(nx * 2.8f + 4.1f, ny * 2.8f - 1.7f, 1811);
                                float swirl = Fbm(nx * 3.8f + smoke * 1.8f, ny * 3.8f - smoke * 1.6f, 1823);
                                Color slate = new Color(0.26f, 0.29f, 0.35f);
                                Color silverMist = new Color(0.70f, 0.75f, 0.82f);
                                col = Color.Lerp(slate, silverMist, Mathf.SmoothStep(0.25f, 0.82f, swirl));
                                float glint = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.30f, 0.34f)) * 1.4f), 2.2f);
                                col = Color.Lerp(col, new Color(0.92f, 0.95f, 0.99f), glint * 0.42f);
                                break;
                            }
                            case 19: // Rubin-Glanz: geschliffene Rubin-Kristallfacetten
                            {
                                EvalVoronoi(nx * 2.6f + 0.4f, ny * 2.6f + 0.7f, 1901, out float ed, out float ch);
                                float facetEdge = 1f - Mathf.SmoothStep(0.01f, 0.09f, ed);
                                Color deepGarnet = new Color(0.44f, 0.04f, 0.14f);
                                Color vividRuby = new Color(0.96f, 0.14f, 0.38f);
                                Color roseGlint = new Color(1.00f, 0.64f, 0.76f);
                                col = Color.Lerp(deepGarnet, vividRuby, ch);
                                if (ch > 0.74f) col = Color.Lerp(col, roseGlint, (ch - 0.74f) * 3.2f);
                                col = Color.Lerp(col, new Color(1f, 0.78f, 0.86f), facetEdge * 0.65f);
                                break;
                            }
                            case 20: // Tiefsee-Azur: Tiefsee-Verlauf & Biolumineszenz
                            {
                                EvalVoronoi(nx * 3.1f - 1.3f, ny * 3.1f + 0.9f, 2003, out float ed, out _);
                                float caustic = 1f - Mathf.SmoothStep(0.02f, 0.16f, ed);
                                Color abyssBlue = new Color(0.03f, 0.12f, 0.36f);
                                Color oceanAzur = new Color(0.08f, 0.48f, 0.92f);
                                Color bioCyan = new Color(0.32f, 0.94f, 1.00f);
                                col = Color.Lerp(oceanAzur, abyssBlue, Mathf.SmoothStep(0.25f, 1.0f, rr));
                                col = Color.Lerp(col, bioCyan, caustic * (1f - rr * 0.45f) * 0.75f);
                                break;
                            }
                            case 21: // Jade-Kaiser: Jade-Maserung & Goldring
                            {
                                float vein = Mathf.Abs(Mathf.Sin(nx * 3.4f + ny * 2.6f + Fbm(nx * 2.7f, ny * 2.7f, 2111) * 4.5f));
                                Color darkJade = new Color(0.05f, 0.34f, 0.26f);
                                Color brightJade = new Color(0.22f, 0.86f, 0.64f);
                                col = Color.Lerp(darkJade, brightJade, Mathf.SmoothStep(0.15f, 0.85f, vein));
                                float goldRing = Mathf.Exp(-Mathf.Pow((rr - 0.78f) * 20f, 2f));
                                col = Color.Lerp(col, new Color(0.98f, 0.82f, 0.24f), goldRing * 0.92f);
                                break;
                            }
                            case 22: // Kirschblüte: Sakura-Blüten auf Pastell-Verlauf
                            {
                                Color softPink = new Color(1.00f, 0.84f, 0.92f);
                                Color sakuraPink = new Color(0.94f, 0.44f, 0.68f);
                                col = Color.Lerp(softPink, sakuraPink, Mathf.SmoothStep(0.15f, 0.98f, rr));
                                // Center 5-petal sakura blossom
                                float petalWave = Mathf.Cos(ang * 5f);
                                float blossomEdge = 0.24f + 0.17f * petalWave;
                                if (rr < blossomEdge)
                                {
                                    float pFade = Mathf.Clamp01((blossomEdge - rr) * 16f);
                                    Color petalCol = rr < 0.085f ? new Color(1.00f, 0.82f, 0.30f) : new Color(1.00f, 0.96f, 0.98f);
                                    col = Color.Lerp(col, petalCol, pFade * 0.92f);
                                }
                                // Two orbiting small sakura petals
                                Vector2 p1 = new Vector2(0.48f, 0.38f);
                                Vector2 p2 = new Vector2(-0.50f, -0.34f);
                                float dPet = Mathf.Min(Vector2.Distance(new Vector2(nx, ny), p1), Vector2.Distance(new Vector2(nx, ny), p2));
                                if (dPet < 0.13f)
                                    col = Color.Lerp(col, new Color(1f, 0.94f, 0.97f), Mathf.Clamp01((0.13f - dPet) * 20f) * 0.88f);
                                break;
                            }
                            case 23: // Säure-Lime: Bio-Strudel & Neongas-Blasen
                            {
                                float swirl = Mathf.Sin(ang * 3f + rr * 6f + Fbm(nx * 2.5f, ny * 2.5f, 2309) * 2.2f) * 0.5f + 0.5f;
                                Color toxicDark = new Color(0.12f, 0.36f, 0.04f);
                                Color acidLime = new Color(0.76f, 1.00f, 0.14f);
                                col = Color.Lerp(toxicDark, acidLime, Mathf.SmoothStep(0.18f, 0.88f, swirl));
                                float b1 = Mathf.Clamp01((0.17f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.28f, 0.26f))) * 18f);
                                float b2 = Mathf.Clamp01((0.13f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.32f, -0.22f))) * 18f);
                                float b3 = Mathf.Clamp01((0.10f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.12f, 0.38f))) * 18f);
                                col = Color.Lerp(col, new Color(0.95f, 1.00f, 0.52f), Mathf.Clamp01(b1 + b2 + b3) * 0.90f);
                                col = Color.Lerp(col, new Color(0.06f, 0.16f, 0.04f), Mathf.SmoothStep(0.80f, 1.0f, rr) * 0.72f);
                                break;
                            }
                            case 24: // Vulkanglut: Obsidiangestein mit glühenden Magma-Rissen
                            {
                                EvalVoronoi(nx * 2.7f + 0.5f, ny * 2.7f - 0.5f, 2407, out float ed, out _);
                                float magmaGlow = 1f - Mathf.SmoothStep(0.02f, 0.22f, ed);
                                float magmaHot = 1f - Mathf.SmoothStep(0.00f, 0.08f, ed);
                                float stoneNoise = Fbm(nx * 5f, ny * 5f, 2411);
                                Color basalt = Color.Lerp(new Color(0.10f, 0.08f, 0.09f), new Color(0.24f, 0.18f, 0.16f), stoneNoise);
                                Color lavaOrange = new Color(1.00f, 0.32f, 0.04f);
                                Color lavaYellow = new Color(1.00f, 0.92f, 0.38f);
                                col = Color.Lerp(basalt, lavaOrange, magmaGlow);
                                col = Color.Lerp(col, lavaYellow, magmaHot);
                                break;
                            }
                            case 25: // Mitternacht-Blau: Sternenhimmel & Mondlicht
                            {
                                float neb = Fbm(nx * 2.4f - 1.1f, ny * 2.4f + 2.2f, 2503);
                                Color nightDark = new Color(0.04f, 0.07f, 0.22f);
                                Color nightBlue = new Color(0.14f, 0.26f, 0.64f);
                                col = Color.Lerp(nightDark, nightBlue, Mathf.SmoothStep(0.25f, 0.85f, neb));
                                // Crescent moon highlight upper-left
                                float crescent = Mathf.Exp(-Mathf.Pow((Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.34f, 0.34f)) - 0.18f) * 11f, 2f))
                                               * Mathf.Clamp01((-nx + ny) * 1.4f);
                                col = Color.Lerp(col, new Color(0.84f, 0.92f, 1.00f), crescent * 0.78f);
                                float stars = StarSparkle(nx, ny, 0.34f, 0.28f, 0.11f)
                                            + StarSparkle(nx, ny, -0.32f, -0.36f, 0.09f)
                                            + StarSparkle(nx, ny, 0.18f, -0.22f, 0.08f)
                                            + StarSparkle(nx, ny, -0.05f, 0.14f, 0.08f)
                                            + StarSparkle(nx, ny, 0.52f, -0.08f, 0.07f);
                                col = Color.Lerp(col, new Color(0.95f, 0.98f, 1f), Mathf.Clamp01(stars));
                                break;
                            }
                            case 26: // Rosenquarz: Perlmutt-Rosenquarz Kristall-Schliff
                            {
                                EvalVoronoi(nx * 2.9f - 0.6f, ny * 2.9f + 0.3f, 2609, out float ed, out float ch);
                                float facetEdge = 1f - Mathf.SmoothStep(0.01f, 0.08f, ed);
                                Color deepRose = new Color(0.76f, 0.30f, 0.48f);
                                Color roseQuartz = new Color(0.98f, 0.60f, 0.74f);
                                Color champagne = new Color(1.00f, 0.88f, 0.84f);
                                col = Color.Lerp(deepRose, roseQuartz, ch);
                                if (ch > 0.62f) col = Color.Lerp(col, champagne, (ch - 0.62f) * 2.5f);
                                col = Color.Lerp(col, new Color(1.00f, 0.96f, 0.98f), facetEdge * 0.62f);
                                break;
                            }
                            case 27: // Titan-Chrom: Flüssiger Spiegel-Chrom & Metallband
                            {
                                float horizon = ny + 0.06f * Mathf.Sin(nx * 3.0f);
                                Color skyLight = new Color(0.94f, 0.97f, 1.00f);
                                Color midSilver = new Color(0.62f, 0.69f, 0.78f);
                                Color horizonDark = new Color(0.14f, 0.17f, 0.24f);
                                Color groundChrome = new Color(0.46f, 0.54f, 0.66f);
                                if (horizon >= 0f)
                                    col = Color.Lerp(midSilver, skyLight, Mathf.SmoothStep(0.02f, 0.68f, horizon));
                                else
                                    col = Color.Lerp(horizonDark, groundChrome, Mathf.SmoothStep(-0.04f, -0.75f, horizon));
                                float horizonLine = Mathf.Exp(-Mathf.Pow(horizon * 22f, 2f));
                                col = Color.Lerp(col, new Color(0.08f, 0.10f, 0.16f), horizonLine * 0.85f);
                                float diagBand = Mathf.Exp(-Mathf.Pow((nx * 0.68f - ny * 0.72f + 0.10f) * 5.2f, 2f));
                                col = Color.Lerp(col, Color.white, diagBand * 0.62f);
                                float bezel = Mathf.Exp(-Mathf.Pow((rr - 0.90f) * 18f, 2f));
                                col = Color.Lerp(col, new Color(0.98f, 0.99f, 1f), bezel * 0.75f);
                                break;
                            }
                            case 28: // Laser-Magenta: Cyber-Neon-Gitter & Laser-Kern
                            {
                                Color cyberBg = new Color(0.16f, 0.03f, 0.22f);
                                float gx = Mathf.Abs(Mathf.Repeat(nx * 3.5f + 0.5f, 1f) - 0.5f);
                                float gy = Mathf.Abs(Mathf.Repeat(ny * 3.5f + 0.5f, 1f) - 0.5f);
                                float grid = Mathf.Max(1f - Mathf.SmoothStep(0.03f, 0.09f, gx), 1f - Mathf.SmoothStep(0.03f, 0.09f, gy));
                                col = Color.Lerp(cyberBg, new Color(1.00f, 0.16f, 0.84f), grid * 0.88f);
                                float coreGlow = Mathf.Pow(Mathf.Clamp01(1f - rr * 1.25f), 2.1f);
                                col = Color.Lerp(col, new Color(1.00f, 0.86f, 0.98f), coreGlow);
                                float neonRim = Mathf.Exp(-Mathf.Pow((rr - 0.88f) * 16f, 2f));
                                col = Color.Lerp(col, new Color(0.28f, 0.96f, 1.00f), neonRim * 0.88f);
                                break;
                            }
                            case 29: // Elektro-Mint: Hochspannungs-Blitze auf Smaragd-Kern
                            {
                                Color darkMint = new Color(0.04f, 0.20f, 0.16f);
                                Color brightMint = new Color(0.18f, 0.94f, 0.64f);
                                col = Color.Lerp(brightMint, darkMint, Mathf.SmoothStep(0.05f, 0.95f, rr));
                                float zig = Mathf.Abs(Mathf.Sin(ang * 5f + Fbm(nx * 5f, ny * 5f, 2903) * 5.2f));
                                float bolt = Mathf.Pow(Mathf.Clamp01(1f - zig), 4.0f) * Mathf.Clamp01(1.1f - rr * 0.5f);
                                float zig2 = Mathf.Abs(Mathf.Cos(ang * 3f - Fbm(ny * 4f, nx * 4f, 2917) * 4.6f));
                                float bolt2 = Mathf.Pow(Mathf.Clamp01(1f - zig2), 5.0f);
                                float bolts = Mathf.Clamp01(bolt + bolt2 * 0.8f);
                                col = Color.Lerp(col, new Color(0.70f, 1.00f, 0.92f), bolts);
                                float core = Mathf.Pow(Mathf.Clamp01(1f - rr * 1.7f), 2.2f);
                                col = Color.Lerp(col, Color.white, core * 0.85f);
                                break;
                            }
                            case 30: // Sternenstaub: Galaxienstaub & Nebelkern
                            {
                                float dust = Fbm(nx * 2.8f + 1.4f, ny * 2.8f - 2.1f, 3001);
                                Color deepSpace = new Color(0.14f, 0.18f, 0.48f);
                                Color starBlue = new Color(0.56f, 0.72f, 1.00f);
                                Color roseDust = new Color(0.96f, 0.68f, 0.96f);
                                col = Color.Lerp(deepSpace, starBlue, Mathf.SmoothStep(0.20f, 0.82f, dust));
                                float ribbon = Mathf.Exp(-Mathf.Pow((nx * 0.55f + ny * 0.83f + (dust - 0.5f) * 0.45f) * 3.8f, 2f));
                                col = Color.Lerp(col, roseDust, ribbon * 0.55f);
                                float sp = StarSparkle(nx, ny, 0f, 0f, 0.14f)
                                         + StarSparkle(nx, ny, -0.40f, 0.28f, 0.10f)
                                         + StarSparkle(nx, ny, 0.36f, -0.30f, 0.10f)
                                         + StarSparkle(nx, ny, -0.24f, -0.42f, 0.08f)
                                         + StarSparkle(nx, ny, 0.42f, 0.36f, 0.08f);
                                col = Color.Lerp(col, Color.white, Mathf.Clamp01(sp));
                                break;
                            }
                            case 31: // Blutmond: Dunkle Mondfinsternis mit Blut-Korona
                            {
                                float flare = Fbm(nx * 4.5f, ny * 4.5f, 3107);
                                float eclipseDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.08f, -0.06f));
                                Color eclipseBlack = new Color(0.05f, 0.02f, 0.04f);
                                Color bloodCrimson = new Color(0.84f, 0.06f, 0.12f);
                                Color coronaBright = new Color(1.00f, 0.42f, 0.20f);
                                col = Color.Lerp(bloodCrimson, coronaBright, Mathf.Clamp01(flare * 1.1f) * Mathf.SmoothStep(0.55f, 0.92f, rr));
                                if (eclipseDist < 0.62f)
                                {
                                    float mask = Mathf.SmoothStep(0.46f, 0.64f, eclipseDist);
                                    col = Color.Lerp(eclipseBlack, col, mask);
                                }
                                float crescentRim = Mathf.Exp(-Mathf.Pow((eclipseDist - 0.61f) * 16f, 2f)) * Mathf.Clamp01((nx + ny + 0.6f));
                                col = Color.Lerp(col, new Color(1.00f, 0.62f, 0.40f), crescentRim * 0.90f);
                                break;
                            }
                            case 32: // Astral-Platin: Diamant-Facetten & Platin-Prisma
                            {
                                float sector = Mathf.Floor((ang + Mathf.PI) / (Mathf.PI * 0.25f));
                                float radialRing = Mathf.Floor(rr * 3.0f);
                                float facetTone = Hash2D((int)sector, (int)radialRing, 3209);
                                float spoke = Mathf.Abs(Mathf.Sin(ang * 4f));
                                float cutLine = Mathf.Max(
                                    1f - Mathf.SmoothStep(0.01f, 0.06f, spoke),
                                    Mathf.Exp(-Mathf.Pow((rr - 0.34f) * 26f, 2f)) + Mathf.Exp(-Mathf.Pow((rr - 0.68f) * 26f, 2f))
                                );
                                Color platinum = new Color(0.80f, 0.88f, 0.96f);
                                Color iceBlue = new Color(0.62f, 0.94f, 1.00f);
                                Color lilacPrism = new Color(0.96f, 0.80f, 1.00f);
                                col = Color.Lerp(platinum, facetTone > 0.5f ? iceBlue : lilacPrism, 0.48f);
                                col = Color.Lerp(col, Color.white, Mathf.Clamp01(cutLine * 0.72f + (1f - rr) * 0.30f));
                                break;
                            }
                            case 33: // Kosmisch-Violett: Galaxie-Spirale & Sternenlicht
                            {
                                float spiral = Mathf.Sin(ang * 2f - rr * 8.5f + Fbm(nx * 2.5f, ny * 2.5f, 3307) * 1.6f) * 0.5f + 0.5f;
                                Color voidPurple = new Color(0.14f, 0.04f, 0.34f);
                                Color cosmicViolet = new Color(0.58f, 0.18f, 1.00f);
                                Color nebulaPink = new Color(1.00f, 0.34f, 0.88f);
                                Color starCyan = new Color(0.36f, 0.94f, 1.00f);
                                col = Color.Lerp(voidPurple, cosmicViolet, Mathf.SmoothStep(0.20f, 0.85f, spiral));
                                col = Color.Lerp(col, nebulaPink, Mathf.Pow(spiral, 2.2f) * (1f - rr * 0.4f) * 0.75f);
                                col = Color.Lerp(col, starCyan, (1f - spiral) * 0.30f * rr);
                                float core = Mathf.Pow(Mathf.Clamp01(1f - rr * 1.55f), 2.2f);
                                col = Color.Lerp(col, new Color(0.96f, 0.92f, 1f), core);
                                float stars = StarSparkle(nx, ny, -0.45f, 0.32f, 0.08f)
                                            + StarSparkle(nx, ny, 0.46f, -0.28f, 0.08f)
                                            + StarSparkle(nx, ny, -0.28f, -0.44f, 0.07f);
                                col = Color.Lerp(col, Color.white, Mathf.Clamp01(stars));
                                break;
                            }
                            case 34: // Mythisch-Solar: Strahlende Sonnen-Mandala & Gold-Korona
                            {
                                float mandala = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 1.6f);
                                float mandalaInner = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 8f)), 2.0f);
                                Color solarCore = new Color(1.00f, 0.99f, 0.84f);
                                Color mythGold = new Color(1.00f, 0.84f, 0.20f);
                                Color solarFlame = new Color(1.00f, 0.44f, 0.10f);
                                col = Color.Lerp(mythGold, solarFlame, Mathf.SmoothStep(0.45f, 1.0f, rr));
                                col = Color.Lerp(col, solarCore, mandala * 0.42f * (1f - rr * 0.45f) + mandalaInner * 0.22f);
                                float ring1 = Mathf.Exp(-Mathf.Pow((rr - 0.54f) * 24f, 2f));
                                float ring2 = Mathf.Exp(-Mathf.Pow((rr - 0.84f) * 20f, 2f));
                                col = Color.Lerp(col, solarCore, Mathf.Clamp01(ring1 * 0.78f + ring2 * 0.88f));
                                float sunCore = Mathf.Pow(Mathf.Clamp01(1f - rr * 1.9f), 2.0f);
                                col = Color.Lerp(col, Color.white, sunCore);
                                break;
                            }
                            case 36: // Violett-Sturm: Dunkle Sturmwolken & Magenta-Blitzader
                            {
                                float cloud = Fbm(nx * 3.4f, ny * 3.4f, 3607);
                                Color stormDark = new Color(0.18f, 0.07f, 0.42f);
                                Color stormMid = new Color(0.56f, 0.24f, 0.98f);
                                col = Color.Lerp(stormDark, stormMid, Mathf.SmoothStep(0.22f, 0.80f, cloud));
                                float arc = Mathf.Abs(Mathf.Sin(ang * 3f + cloud * 5.2f));
                                float bolt = Mathf.Pow(Mathf.Clamp01(1f - arc), 4.6f);
                                col = Color.Lerp(col, new Color(0.96f, 0.68f, 1.00f), bolt * 0.90f);
                                float eye = Mathf.Pow(Mathf.Clamp01(1f - rr * 1.65f), 2.0f);
                                col = Color.Lerp(col, new Color(0.90f, 0.82f, 1.00f), eye * 0.55f);
                                break;
                            }
                            case 37: // Smaragd-Monarch: Edelstein-Facetten mit Gold-Filigran
                            {
                                float facet = Mathf.Floor((ang + Mathf.PI) / (Mathf.PI * 0.333f));
                                float fNoise = Hash2D((int)facet, Mathf.FloorToInt(rr * 3f), 3713);
                                Color deepEm = new Color(0.05f, 0.36f, 0.24f);
                                Color brightEm = new Color(0.18f, 0.94f, 0.58f);
                                col = Color.Lerp(deepEm, brightEm, 0.35f + fNoise * 0.65f);
                                float goldRing = Mathf.Exp(-Mathf.Pow((rr - 0.58f) * 22f, 2f)) + Mathf.Exp(-Mathf.Pow((rr - 0.86f) * 24f, 2f));
                                float goldFiligree = Mathf.Clamp01(goldRing + Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 7f) * 0.65f);
                                col = Color.Lerp(col, new Color(1.00f, 0.84f, 0.24f), goldFiligree * 0.82f);
                                float gemCore = Mathf.Pow(Mathf.Clamp01(1f - rr * 2.0f), 2.2f);
                                col = Color.Lerp(col, new Color(0.76f, 1.00f, 0.88f), gemCore * 0.85f);
                                break;
                            }
                            case 38: // Cyber-Phantom: Obsidian-Platinen mit Neon-Cyan & Magenta-Leiterbahnen
                            {
                                Color hull = new Color(0.06f, 0.09f, 0.16f);
                                Color traceCyan = new Color(0.16f, 0.96f, 1.00f);
                                Color tracePink = new Color(1.00f, 0.22f, 0.78f);
                                float gx = Mathf.Abs(Mathf.Repeat(nx * 2.8f + 0.25f, 1f) - 0.5f);
                                float gy = Mathf.Abs(Mathf.Repeat(ny * 2.8f + 0.25f, 1f) - 0.5f);
                                float circuit = Mathf.Max(1f - Mathf.SmoothStep(0.02f, 0.08f, gx), 1f - Mathf.SmoothStep(0.02f, 0.08f, gy));
                                float diag = 1f - Mathf.SmoothStep(0.02f, 0.08f, Mathf.Abs(nx - ny));
                                col = Color.Lerp(hull, traceCyan, circuit * 0.90f);
                                col = Color.Lerp(col, tracePink, diag * 0.75f);
                                float ringGlow = Mathf.Exp(-Mathf.Pow((rr - 0.84f) * 18f, 2f));
                                col = Color.Lerp(col, traceCyan, ringGlow * 0.85f);
                                float node = Mathf.Pow(Mathf.Clamp01(1f - rr * 2.2f), 2.4f);
                                col = Color.Lerp(col, Color.white, node);
                                break;
                            }
                            case 39: // Götter-Äther: Perlmutt-Lichtkern, Gold-Mandala & Himmelssaphir-Korona
                            {
                                float wave = Fbm(nx * 2.6f, ny * 2.6f, 3919);
                                float petals = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 6f)), 2.2f);
                                Color pearl = new Color(0.92f, 0.97f, 1.00f);
                                Color aetherCyan = new Color(0.42f, 0.90f, 1.00f);
                                Color divineGold = new Color(1.00f, 0.88f, 0.34f);
                                col = Color.Lerp(pearl, aetherCyan, Mathf.SmoothStep(0.30f, 0.90f, rr) * 0.58f + wave * 0.22f);
                                float haloRing = Mathf.Exp(-Mathf.Pow((rr - 0.62f) * 20f, 2f)) + Mathf.Exp(-Mathf.Pow((rr - 0.88f) * 22f, 2f));
                                col = Color.Lerp(col, divineGold, Mathf.Clamp01(haloRing * 0.85f + petals * 0.32f * rr));
                                float star = StarSparkle(nx, ny, 0f, 0f, 0.24f) + StarSparkle(nx, ny, 0.42f, 0.42f, 0.09f) + StarSparkle(nx, ny, -0.42f, -0.42f, 0.09f);
                                col = Color.Lerp(col, Color.white, Mathf.Clamp01(star));
                                break;
                            }
                        }

                        // Apply crisp spherical depth shading (gentler on chrome/laser/mythic self-lit skins)
                        float lightStrength = (colorIndex == 27 || colorIndex == 28 || colorIndex == 34 || colorIndex == 38 || colorIndex == 39) ? 0.25f : 0.75f;
                        float finalShade = Mathf.Lerp(1f, sphereLight * rimShade, lightStrength);
                        col.r = Mathf.Clamp01(col.r * finalShade);
                        col.g = Mathf.Clamp01(col.g * finalShade);
                        col.b = Mathf.Clamp01(col.b * finalShade);
                        col.a = alpha;
                        px[y * sz + x] = col;
                    }
                }

                tex.SetPixels(px);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
            }
        }
    }
