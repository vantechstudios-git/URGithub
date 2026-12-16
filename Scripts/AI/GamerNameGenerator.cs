using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public static class GamerNameGenerator
    {
        private static readonly string[] PresetNames =
        {
            // Klassische deutsche Meme- & Fun-Namen
            "xX_KuchenLP_Xx", "NoScopeNiklas", "PizzaBaecker99", "DerEchteToast", "LaggingSince2012",
            "TryHard_Tim", "SaltyPretzel", "AimBotExe_Not", "BrotMitSenf", "TaktikSchnitzel",
            "KeksKiller_DE", "WLAN_Kabel", "BuschCamper3000", "SchwitzigerKevin", "OmaMitSniper",
            "Toastbrot_HD", "LukasHatLag", "PingVon999", "MausradDreher", "KaffeeJunkie77",
            "PixelWurst", "Gummibaer_GG", "HeadshotHannes", "KellerKind_TV", "PfannkuchenPro",
            "CurrywurstKing", "Nudelsuppe_42", "Schlafmuetze", "DonnerDöner", "Bananenbieger",
            "SockenInSandalen", "KartoffelAim", "TastaturHeld", "KühlschrankLP", "MettigelUltra",
            "Blitzbirne", "ZockerZitrone", "VollkornNinja", "SchnellfeuerMax", "LootGoblin_X",
            "ZoneRunner99", "SchildBürger", "GranatenGeorg", "CampingCarl", "RechtsklickRalf",
            "LeertasteLukas", "FPS_Frosch", "Waschbaer_YT", "KaktusInDerEcke", "RuckelRudi",

            // Ragebait / Troll / Tilt-Namen
            "SkillIssue_lol", "EZ_Clap_Bro", "GetDiffedKid", "UninstallPls", "TouchGrass_00",
            "CryingInLobby", "FreeKill_Thx", "DiffedByABot", "WhySoMad_gg", "Ratio_L_Bozo",
            "GitGud_Scrub", "GrandmaAimsBetter", "HoldThisL", "YouMissed_lol", "Reported4Aim",
            "NoHandsNeeded", "AFK_StillWon", "MadCuzBad", "1HP_Dream", "CarriedByPing",
            "PeekMeAgain", "ClippedN_Shipped", "Thanks4Loot", "BotLobbyCheck", "SitDown_Kid",
            "MonitorOff_Win", "ZeroEffort_EZ", "CryAboutIt_99", "AimAssistOff", "Outplayed_gg",

            // Internationale Namen (ES, FR, TR, JP, KR, PL, IT, SE, PT)
            "ElPolloLoco", "TacoSupremo", "ChurroSlayer", "SombraFria", "Fuego_BR",
            "CabraLoca77", "NocheOscura", "PaoDeQueijo", "BaguetteFeroce", "Croissant_GG",
            "LeFantome_FR", "PasDeChance", "PetitChien99", "KebapKomando", "AslanKral_TR",
            "GeceAvcisi", "CayVarMi", "SimitSniper", "Kitsune_Zero", "ShinobiKaze",
            "NekoPunch_JP", "Kurogane_X", "KimchiCarry", "SeoulDrifter", "TteokbokkiOP",
            "PierogiPower", "BoberKurwa_PL", "PizzaMafia_IT", "EspressoShot", "FikaViking_SE",
            "Koettbulle_GG", "CheekiBreeki_99", "PelmeniPro", "SambaSniper", "NihonDrift",

            // Moderne Gamertags (Esports / Clean / Gen-Z)
            "kuro.exe", "nyx_v2", "zqx_", "vortex.fn", "aura.diff",
            "milo.ttv", "kairo777", "vexed.gg", "zenith_01", "nova.ctrl",
            "lune_fps", "soren.val", "riku_zz", "blxze.99", "zyro_",
            "echo.aim", "kyro.live", "finn_notfound", "jaxx.mov", "oshi_04",
            "taki.w", "mori_x", "solis.gg", "drft_", "kepler.io",
            "kael.wav", "ryu.diff", "vanta_0", "nyko.gg", "arlo_xd",

            // Taktik / Arena / Sweat-Namen (DE & EN)
            "FlickShot_Jonas", "PreFirePaul", "StrafeStefan", "CornerPeek_DE", "RotateRonny",
            "ClutchKalle", "ZoneWächter", "SturmBremse", "ThirdPartyTom", "PushPaule",
            "OneTapOlaf", "SprayControl_88", "SlideCancelSam", "AirdropAnton", "BunkerBernd",
            "LootMagnet_DE", "SniperSabine", "PumpgunPiet", "SchildKröte_OP", "LaserLukas",
            "RauchGranate_X", "DashDancer", "HeadglitchHans", "WinkelWilli", "CrosshairChris",
            "LowHP_Leon", "MedkitMax", "ReloadRico", "TriggerTimo", "AimTrainer_Joe",

            // Neue Deutsche Meme- & Alltagsnamen
            "DönerMitAlles", "BrezelBoss", "SenfGlas_Pro", "Kabelsalat_99", "AluhutAlex",
            "Pfandflasche_HD", "RollmopsRoyale", "Leberkas_King", "Quarktasche_GG", "Möhrenschreck",
            "ZwiebelZorro", "BratwurstBlitz", "Kaffeepause_TV", "Bürostuhl_Racer", "SofaSniper",
            "Hauspantoffel", "KlopapierKing", "Flaschenpfand", "SpeziTrinker", "PaulanerPro",
            "Kräuterbutter", "MarmeladenMax", "Gießkanne_X", "Laubbläser_3000", "RasenmäherRalf",
            "Einkaufswagen", "BäckerBerti", "FahrradKlingel", "StauMelder_DE", "Regenschirm_OP",

            // Gaming-Trolle & Chaos-Tags
            "OopsWrongKey", "LagSpike_Enjoyer", "MouseDisconnected", "CatOnKeyboard", "BatteryLow_GG",
            "AltTabAndDied", "MutedMic_Hero", "DPI_8000", "PacketLoss_Pete", "FrameDrop_Fred",
            "Sensitivity99", "PanicGrenade", "FriendlyFireOff", "FlashbangSelf", "ReloadingNow",
            "OneMoreGame_02", "SleepyTryhard", "NoArmorRun", "PistolOnlyPls", "CheckMyVod",
            "StreamSnipedMe", "TouchWater_99", "GrassIsLava", "KeyboardWarrior", "ChairDiff_EZ",
            "ZeroPingDream", "WiFi_From_Aldi", "BluetoothAim", "TrackpadGod", "ControllerDrift",

            // Internationale & Streetwear / Esports Tags
            "Kage_Noir", "SoraWave", "Vesper_99", "Aetheris", "Krypton_BR",
            "TundraFox", "ObsidianWolf", "CinderBlade", "VoltPhantom", "ApexRaptor",
            "RogueFalcon", "Helios_GG", "OrionStrike", "Nautilus_X", "CobaltViper",
            "PyroLynx", "GlacierBear", "TempestCrow", "IronJackal", "CrimsonKite",
            "ShadowMantis", "PulseTiger", "Chronos_77", "NebulaHawk", "RiftStalker",
            "Boreal_FPS", "KrakowKid", "PragueProwler", "ViennaViper", "ZurichZero",
            "BerlinBlitz", "HamburgHaze", "MunichMamba", "CologneClutch", "FrankfurtFury",
            "NordicLynx", "FjordFighter", "OsloOutlaw", "MadridMirage", "LisbonLancer",
            "LyonLegend", "MilanMaverick", "AthensAce", "TokyoTactix", "OsakaOnyx"
        };

        private static readonly string[] Prefixes =
        {
            "Dark", "Turbo", "Hyper", "Salty", "Crispy", "Toxic", "Sneaky", "Mega",
            "Ultra", "Lazy", "Crazy", "Pro", "Noob", "Chilli", "Shadow", "Pixel",
            "nyx", "kuro", "vex", "ez", "diff", "taco", "cyber", "neo",
            "Blitz", "Frost", "Nova", "Apex", "Phantom", "Iron", "Volt", "Crimson"
        };

        private static readonly string[] Nouns =
        {
            "Wurst", "Keks", "Dachs", "Fuchs", "Tiger", "Toast", "Goblin", "Panda",
            "Krieger", "Camper", "Sniper", "Lama", "Gurke", "Nudel", "Drache", "Biber",
            "Clap", "Diff", "Baguette", "Kitsune", "Viking", "Ghost", "Aim", "Clutch",
            "Falke", "Wolf", "Viper", "Phantom", "Brezel", "Blitz", "Ninja", "Raptor"
        };

        public static List<string> GenerateUniqueNames(int count)
        {
            List<string> pool = new List<string>(PresetNames);
            // Fisher-Yates shuffle
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            List<string> result = new List<string>(count);
            HashSet<string> used = new HashSet<string>();

            foreach (var name in pool)
            {
                if (result.Count >= count) break;
                if (used.Add(name)) result.Add(name);
            }

            while (result.Count < count)
            {
                string gen = $"{Prefixes[Random.Range(0, Prefixes.Length)]}{Nouns[Random.Range(0, Nouns.Length)]}_{Random.Range(10, 999)}";
                if (used.Add(gen)) result.Add(gen);
            }

            return result;
        }
    }
}
