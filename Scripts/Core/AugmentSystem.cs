using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public enum AugmentId
    {
        QuickHands,       // +10% Nachladetempo
        LightFoot,        // +4% Bewegungstempo
        AdrenalineRush,   // +12 HP pro Kill
        ShieldSiphon,     // +12 Schild pro Kill
        PrecisionBarrel,  // -10% Streuung
        HollowPoint,      // +5% Waffenschaden
        StormWalker,      // -24% Sturmschaden
        KineticDash,      // -15% Dash-Cooldown
        IronSkin,         // -5% erlittener Schaden
        FieldMedic,       // +18% schnelleres Heilen
        RapidFire,        // +6% Feuerrate
        Breacher,         // +25% Struktur-/Wand-Schaden
        AmmoSaver,        // 14% Basis-Chance auf Gratis-Schuss (abnehmend)
        VampireTouch,     // +8% Lebensraub auf Treffer
        Headhunter,       // +8% Schaden ab 14m Distanz
        CloseQuarters,    // +8% Schaden unter 7m Distanz
        HeavyImpact,      // +30% Knockback & +20% Schildbruch
        Demolitionist,    // +18% Explosions-Schaden & Radius
        ShadowRunner,     // +8% Sprint-Tempo
        CombatRegen,      // +1.5 HP/s Regen nach 6s ohne Schaden
        KillMagRefund,    // +35% Magazin-Füllung pro Kill
        Executioner,      // +18% Schaden gegen Ziele unter 50% HP
        LastStand,        // +18% Schaden unter 50% eigenem Leben
        FortressShield,   // -12% Schild-Schaden erlitten
        DashResetOnKill,  // -70% Dash-Cooldown pro Kill
        LongBarrel,       // +15% Projektiltempo & +12% Reichweite
        QuickDraw,        // -25% Waffenwechsel-Zeit
        Scavenger,        // +45% Munition beim Aufheben
        OverchargeShield, // +15 Überschild pro Kill (12s)
        CryoTip,          // Treffer verlangsamen Ziele kurz
        EmberTip,         // Treffer verursachen Brandschaden
        TitanGrip         // +16% Magazingröße
    }

    public class AugmentDefinition
    {
        public AugmentId id;
        public string title;
        public string description;
        public Color accentColor;
    }

    public static class AugmentDatabase
    {
        public static readonly AugmentDefinition[] All =
        {
            new AugmentDefinition { id = AugmentId.QuickHands, title = "Schnellfinger", description = "+10% Nachladetempo", accentColor = new Color(0.35f, 0.85f, 1f) },
            new AugmentDefinition { id = AugmentId.LightFoot, title = "Leichtfuß", description = "+4% Bewegungstempo", accentColor = new Color(0.45f, 0.95f, 0.65f) },
            new AugmentDefinition { id = AugmentId.AdrenalineRush, title = "Adrenalin-Rausch", description = "+12 HP bei jedem Kill", accentColor = new Color(0.96f, 0.36f, 0.36f) },
            new AugmentDefinition { id = AugmentId.ShieldSiphon, title = "Schild-Siphon", description = "+12 Schild bei jedem Kill", accentColor = new Color(0.96f, 0.36f, 0.78f) },
            new AugmentDefinition { id = AugmentId.PrecisionBarrel, title = "Präzisionslauf", description = "-10% Waffenstreuung", accentColor = new Color(0.42f, 0.76f, 1f) },
            new AugmentDefinition { id = AugmentId.HollowPoint, title = "Hohlspitz", description = "+5% Waffenschaden", accentColor = new Color(1f, 0.56f, 0.24f) },
            new AugmentDefinition { id = AugmentId.StormWalker, title = "Sturmwandler", description = "-24% Sturmschaden", accentColor = new Color(0.68f, 0.42f, 1f) },
            new AugmentDefinition { id = AugmentId.KineticDash, title = "Kinetik-Dash", description = "-15% Dash-Cooldown", accentColor = new Color(0.32f, 0.92f, 0.96f) },
            new AugmentDefinition { id = AugmentId.IronSkin, title = "Eisenhaut", description = "-5% erlittener Schaden", accentColor = new Color(0.72f, 0.78f, 0.86f) },
            new AugmentDefinition { id = AugmentId.FieldMedic, title = "Feldarzt", description = "+18% Heil- & Kristall-Tempo", accentColor = new Color(0.34f, 0.92f, 0.52f) },
            new AugmentDefinition { id = AugmentId.RapidFire, title = "Schnellfeuer", description = "+6% Feuerrate", accentColor = new Color(1f, 0.76f, 0.26f) },
            new AugmentDefinition { id = AugmentId.Breacher, title = "Brecher", description = "+25% Wand- & Türschaden", accentColor = new Color(0.92f, 0.48f, 0.22f) },
            new AugmentDefinition { id = AugmentId.AmmoSaver, title = "Munitions-Sparer", description = "+14% Gratis-Schuss-Chance (abnehmend)", accentColor = new Color(0.88f, 0.82f, 0.36f) },
            new AugmentDefinition { id = AugmentId.VampireTouch, title = "Vampir-Klingen", description = "+8% Lebensraub auf Treffer", accentColor = new Color(0.92f, 0.22f, 0.38f) },
            new AugmentDefinition { id = AugmentId.Headhunter, title = "Kopfjäger", description = "+8% Schaden ab 14m Distanz", accentColor = new Color(0.36f, 0.88f, 1f) },
            new AugmentDefinition { id = AugmentId.CloseQuarters, title = "Nahkampf-Wut", description = "+8% Schaden unter 7m Distanz", accentColor = new Color(1f, 0.40f, 0.24f) },
            new AugmentDefinition { id = AugmentId.HeavyImpact, title = "Schwerer Rückstoß", description = "+30% Rückstoß & +20% Schildbruch", accentColor = new Color(0.78f, 0.62f, 0.36f) },
            new AugmentDefinition { id = AugmentId.Demolitionist, title = "Sprengmeister", description = "+18% Explosions-Schaden & Radius", accentColor = new Color(1f, 0.46f, 0.14f) },
            new AugmentDefinition { id = AugmentId.ShadowRunner, title = "Schattenläufer", description = "+8% Sprint-Tempo", accentColor = new Color(0.56f, 0.74f, 1f) },
            new AugmentDefinition { id = AugmentId.CombatRegen, title = "Überlebenskünstler", description = "+1.5 HP/s außerhalb Kampf", accentColor = new Color(0.46f, 0.96f, 0.64f) },
            new AugmentDefinition { id = AugmentId.KillMagRefund, title = "Magazin-Erstattung", description = "+35% Magazin-Füllung pro Kill", accentColor = new Color(1f, 0.84f, 0.28f) },
            new AugmentDefinition { id = AugmentId.Executioner, title = "Scharfrichter", description = "+18% Schaden unter 50% Ziel-HP", accentColor = new Color(0.96f, 0.24f, 0.30f) },
            new AugmentDefinition { id = AugmentId.LastStand, title = "Letztes Gefecht", description = "+18% Schaden unter 50% HP", accentColor = new Color(1f, 0.42f, 0.18f) },
            new AugmentDefinition { id = AugmentId.FortressShield, title = "Bollwerk", description = "-12% Schild-Schaden erlitten", accentColor = new Color(0.32f, 0.78f, 1f) },
            new AugmentDefinition { id = AugmentId.DashResetOnKill, title = "Sprint-Refresh", description = "-70% Dash-Cooldown pro Kill", accentColor = new Color(0.26f, 0.96f, 0.88f) },
            new AugmentDefinition { id = AugmentId.LongBarrel, title = "Langlauf", description = "+15% Tempo & +12% Reichweite", accentColor = new Color(0.52f, 0.84f, 1f) },
            new AugmentDefinition { id = AugmentId.QuickDraw, title = "Schnellzug", description = "-25% Waffenwechsel-Zeit", accentColor = new Color(0.92f, 0.74f, 0.40f) },
            new AugmentDefinition { id = AugmentId.Scavenger, title = "Plünderer", description = "+45% Munition beim Aufheben", accentColor = new Color(0.84f, 0.88f, 0.32f) },
            new AugmentDefinition { id = AugmentId.OverchargeShield, title = "Überladung", description = "+15 Überschild pro Kill (12s)", accentColor = new Color(0.76f, 0.40f, 1f) },
            new AugmentDefinition { id = AugmentId.CryoTip, title = "Kryo-Spitze", description = "Treffer verlangsamen Ziele kurz", accentColor = new Color(0.42f, 0.92f, 1f) },
            new AugmentDefinition { id = AugmentId.EmberTip, title = "Glut-Spitze", description = "Treffer verursachen Brandschaden", accentColor = new Color(1f, 0.48f, 0.14f) },
            new AugmentDefinition { id = AugmentId.TitanGrip, title = "Titan-Griff", description = "+16% Magazingröße", accentColor = new Color(0.78f, 0.82f, 0.92f) }
        };

        private static readonly Dictionary<AugmentId, AugmentDefinition> _map = new Dictionary<AugmentId, AugmentDefinition>();

        static AugmentDatabase()
        {
            for (int i = 0; i < All.Length; i++)
                _map[All[i].id] = All[i];
        }

        public static AugmentDefinition Get(AugmentId id)
        {
            return _map.TryGetValue(id, out var d) ? d : All[0];
        }

        public static List<AugmentId> RollOptions(int count = 5)
        {
            bool allowStorm = GameManager.Instance == null || !GameManager.Instance.IsFfaMode;
            var pool = new List<AugmentId>(All.Length);
            for (int i = 0; i < All.Length; i++)
            {
                if (!allowStorm && All[i].id == AugmentId.StormWalker) continue;
                pool.Add(All[i].id);
            }

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            int take = Mathf.Clamp(count, 1, pool.Count);
            var res = new List<AugmentId>(take);
            for (int i = 0; i < take; i++)
                res.Add(pool[i]);
            return res;
        }

        public static List<AugmentId> RollThreeOptions() => RollOptions(3);

        public static AugmentId PickBestForPersonality(BotPersonality personality, List<AugmentId> options)
        {
            if (options == null || options.Count == 0) return AugmentId.HollowPoint;
            AugmentId best = options[0];
            int bestScore = int.MinValue;
            for (int i = 0; i < options.Count; i++)
            {
                int sc = ScoreForPersonality(personality, options[i]);
                if (sc > bestScore)
                {
                    bestScore = sc;
                    best = options[i];
                }
            }
            return best;
        }

        private static int ScoreForPersonality(BotPersonality p, AugmentId id)
        {
            return p switch
            {
                BotPersonality.Rusher or BotPersonality.CloseRangeAce => id switch
                {
                    AugmentId.CloseQuarters => 100,
                    AugmentId.KillMagRefund => 94,
                    AugmentId.DashResetOnKill => 92,
                    AugmentId.ShadowRunner => 90,
                    AugmentId.OverchargeShield => 88,
                    AugmentId.KineticDash => 85,
                    AugmentId.AdrenalineRush => 80,
                    AugmentId.RapidFire => 75,
                    AugmentId.EmberTip => 74,
                    AugmentId.Breacher => 70,
                    _ => 20
                },
                BotPersonality.LongRangeAce or BotPersonality.Stalker => id switch
                {
                    AugmentId.Headhunter => 100,
                    AugmentId.LongBarrel => 97,
                    AugmentId.PrecisionBarrel => 95,
                    AugmentId.Executioner => 90,
                    AugmentId.HollowPoint => 85,
                    AugmentId.CryoTip => 80,
                    AugmentId.AmmoSaver => 70,
                    _ => 20
                },
                BotPersonality.Coward or BotPersonality.Camper => id switch
                {
                    AugmentId.IronSkin => 95,
                    AugmentId.FortressShield => 94,
                    AugmentId.CombatRegen => 92,
                    AugmentId.FieldMedic => 88,
                    AugmentId.LastStand => 84,
                    AugmentId.StormWalker => 82,
                    AugmentId.KineticDash => 75,
                    _ => 20
                },
                BotPersonality.Prepared => id switch
                {
                    AugmentId.FieldMedic => 95,
                    AugmentId.FortressShield => 92,
                    AugmentId.ShieldSiphon => 90,
                    AugmentId.TitanGrip => 88,
                    AugmentId.Scavenger => 86,
                    AugmentId.IronSkin => 85,
                    AugmentId.AmmoSaver => 82,
                    _ => 25
                },
                BotPersonality.ThirdPartyLover or BotPersonality.Confident => id switch
                {
                    AugmentId.Executioner => 95,
                    AugmentId.KillMagRefund => 93,
                    AugmentId.AdrenalineRush => 92,
                    AugmentId.OverchargeShield => 91,
                    AugmentId.ShieldSiphon => 90,
                    AugmentId.DashResetOnKill => 87,
                    AugmentId.ShadowRunner => 85,
                    AugmentId.HollowPoint => 80,
                    AugmentId.VampireTouch => 78,
                    _ => 25
                },
                BotPersonality.Proud or BotPersonality.MidRangeAce => id switch
                {
                    AugmentId.HollowPoint => 95,
                    AugmentId.TitanGrip => 90,
                    AugmentId.RapidFire => 88,
                    AugmentId.QuickDraw => 86,
                    AugmentId.QuickHands => 85,
                    AugmentId.LongBarrel => 84,
                    AugmentId.PrecisionBarrel => 82,
                    AugmentId.EmberTip => 79,
                    _ => 25
                },
                _ => 30
            };
        }
    }
}
