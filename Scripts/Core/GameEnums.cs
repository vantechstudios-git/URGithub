using System;
using UnityEngine;

namespace CircleRoyale
{
    public enum WeaponCategory
    {
        Pistol,             // Pistolen
        HeavyPistol,        // Schwere Pistolen
        AutoPistol,         // Autopistolen
        SMG,                // Maschinenpistolen
        AssaultRifle,       // Sturmgewehre
        LMG,                // MGs
        Minigun,            // Miniguns
        SingleShotRifle,    // Einzelschussgewehre
        DMR,                // DMRs
        SniperRifle,        // Scharfschützengewehre
        Shotgun,            // Schrotflinten
        GrenadeLauncher,    // Granatenwerfer
        Melee,              // Nahkampfwaffen
        RocketLauncher,     // Raketenwerfer
        Flamethrower,       // Flammenwerfer
        Grenade,            // Granaten
        Placeable,          // Platzierbare Objekte wie Schilde
        HandShield          // Getragene Schilde (Einsatzschild, Stahlplatte)
    }

    public enum WeaponFireMode
    {
        SemiAuto,
        FullAuto,
        Burst,
        SpinUpAuto,
        MeleeSwing,
        ThrowArc,
        PlaceObject,
        ShieldBash
    }

    public enum AmmoType
    {
        None,
        Light,      // Pistols, AutoPistols, SMGs
        Medium,     // ARs, LMGs, Minigun, SingleShot
        Heavy,      // HeavyPistols, DMRs, Snipers
        Shells,     // Shotguns
        Explosive,  // GrenadeLauncher, RocketLauncher
        Consumable  // Grenades, Placeables (uses stack count)
    }

    public enum BotDifficulty
    {
        Entspannt,  // Fortnite-Bot Niveau
        Normal,     // Durchschnittlicher Spieler
        Schwitzer,  // Schwer & taktisch, ohne Aimbot
        Pro,        // Pro-Niveau: Vorhalten, Cover-Peeking, Jiggle-Strafe & Top-Taktik (ohne Cheats)
        Mixed,      // Gemischte KI-Stärken in der Lobby
        Ranked      // KI-Stärke passt sich deinem aktuellen Ranked-Rang an
    }

    public enum TeamMode
    {
        Solo = 1,
        Duo = 2,
        Trio = 3,
        Squad = 4
    }

    public enum ItemRarity
    {
        Common = 0,     // Grau
        Uncommon = 1,   // Blau
        Rare = 2,       // Grün
        Special = 3,    // Gelb
        Mythic = 4,     // Rot
        Epic = 5,       // Lila
        Legendary = 6,  // Gold
        Relic = 7       // Sonnenorange (Relikt)
    }

    public enum HealType
    {
        Bandage,
        Medkit,
        MiniShield,
        BigShield,
        SlurpJuice,
        ChugSplash,
        MedMist,
        ShieldKeg,
        ChugJug,
        OvershieldStim
    }

    public enum SlotItemType
    {
        Empty,
        Weapon,
        Heal
    }

    public enum GameState
    {
        Lobby,
        Generating,
        Playing,
        Victory,
        Defeat
    }

    public enum BotState
    {
        Loot,
        RotateToZone,
        Combat,
        SeekCoverAndHeal,
        InvestigateSound
    }

    public enum BotPersonality
    {
        Coward,
        Camper,
        Rusher,
        Confident,
        Proud,
        Prepared,
        Stalker,
        ThirdPartyLover,
        CloseRangeAce,
        MidRangeAce,
        LongRangeAce
    }

    public enum GrenadeEffectType
    {
        FragExplosion,
        SmokeCloud,
        ShockwavePush,
        MolotovFire
    }

    public enum WeaponSpecialEffect
    {
        None,
        Burn,
        ChainLightning,
        PiercingLaser,
        Ricochet,
        FrostSlow,
        Lifesteal,
        ClusterBomb,
        Homing,
        FlameStream,
        GravityVortex,
        ChronoSurge
    }

    public static class RarityUtility
    {
        public static Color GetColor(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => new Color(0.62f, 0.65f, 0.70f),    // Schiefer (Grau)
                ItemRarity.Uncommon => new Color(0.84f, 0.52f, 0.26f),  // Kupfer (Bronze)
                ItemRarity.Rare => new Color(0.18f, 0.84f, 0.66f),      // Smaragd (Türkis)
                ItemRarity.Special => new Color(0.24f, 0.58f, 1.00f),   // Saphir (Blau)
                ItemRarity.Mythic => new Color(0.72f, 0.34f, 0.96f),    // Amethyst (Violett)
                ItemRarity.Epic => new Color(0.96f, 0.24f, 0.28f),      // Rubin (Glutrot)
                ItemRarity.Legendary => Color.white,                    // Obsidian-Licht (Schwarz-Weiß)
                ItemRarity.Relic => new Color(1.00f, 0.56f, 0.08f),     // Sonnenorange (Relikt)
                _ => Color.white
            };
        }

        public static string GetGermanName(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => "Schiefer",
                ItemRarity.Uncommon => "Kupfer",
                ItemRarity.Rare => "Smaragd",
                ItemRarity.Special => "Saphir",
                ItemRarity.Mythic => "Amethyst",
                ItemRarity.Epic => "Rubin",
                ItemRarity.Legendary => "Schwarz-Weiß",
                ItemRarity.Relic => "Relikt",
                _ => ""
            };
        }

        public static float GetDamageMultiplier(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => 1.00f,
                ItemRarity.Uncommon => 1.06f,
                ItemRarity.Rare => 1.12f,
                ItemRarity.Special => 1.18f,
                ItemRarity.Mythic => 1.25f,
                ItemRarity.Epic => 1.33f,
                ItemRarity.Legendary => 1.42f,
                ItemRarity.Relic => 1.54f,
                _ => 1.0f
            };
        }
    }

    public enum TdmKillstreakType
    {
        ReconUav = 0,
        CarePackage = 1,
        MortarAirstrike = 2,
        CombatOverdrive = 3,
        OrbitalStrike = 4
    }

    public enum MatchModeType : byte
    {
        Royale = 0,
        EndlessRoyale = 1,
        FfaEndless = 2,
        Ffa100 = 3,
        Ffa300 = 4,
        GunGame = 5,
        Tdm2 = 6,
        Tdm4 = 7,
        Domination = 8
    }

    public static class GameLayers
    {
        public const int DefaultLayer = 0;
        public const int RockLayer = 8;   // Rocks & intact glass windows: block bullets/movement, not Fog of War vision
        public const int PickupLayer = 9; // Ground pickups: ignored by line-of-sight & Fog of War raycasts
        public const int WallObstacleMask = 1 << 0; // Uses Default layer with Physics2D collider tags/checks
    }
}
