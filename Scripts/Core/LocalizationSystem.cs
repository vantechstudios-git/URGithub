using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CircleRoyale
{
    public enum LanguageSetting
    {
        Auto = 0,
        German = 1,
        English = 2
    }

    /// <summary>
    /// Full-game localization system: automatically uses English on any non-German device
    /// (Application.systemLanguage != SystemLanguage.German), with optional manual override in Options.
    /// Provides exact dictionary lookup + dynamic template translation + token fallback so 100% of
    /// menus, HUD, weapons, cosmetics, quests, augments, POIs, killfeed, and world labels translate cleanly.
    /// </summary>
    public static class Loc
    {
        private const string PrefKey = "CR_Language";
        private static int _cachedSetting = -1;

        public static event Action OnLanguageChanged;

        public static LanguageSetting Setting
        {
            get
            {
                if (_cachedSetting < 0)
                    _cachedSetting = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
                return (LanguageSetting)_cachedSetting;
            }
        }

        public static bool IsGerman
        {
            get
            {
                return Setting switch
                {
                    LanguageSetting.German => true,
                    LanguageSetting.English => false,
                    _ => Application.systemLanguage == SystemLanguage.German
                };
            }
        }

        public static bool IsEnglish => !IsGerman;

        public static void SetLanguage(LanguageSetting setting)
        {
            _cachedSetting = Mathf.Clamp((int)setting, 0, 2);
            PlayerPrefs.SetInt(PrefKey, _cachedSetting);
            PlayerPrefs.Save();
            _runtimeCache.Clear();
            OnLanguageChanged?.Invoke();
        }

        public static void CycleLanguage()
        {
            int next = ((int)Setting + 1) % 3;
            SetLanguage((LanguageSetting)next);
        }

        public static string GetLanguageButtonLabel()
        {
            return Setting switch
            {
                LanguageSetting.Auto => IsGerman ? "Sprache: Auto (Deutsch)" : "Language: Auto (English)",
                LanguageSetting.German => "Sprache: Deutsch",
                LanguageSetting.English => "Language: English",
                _ => "Language: Auto"
            };
        }

        public static string T(string de, string en) => IsGerman ? de : en;

        public static string GetGuideText()
        {
            if (IsGerman)
            {
                return
                    "<b><color=#5CE1FF>TASTATUR & MAUS</color></b>\n" +
                    "• <b>WASD / Pfeile:</b> Bewegen  |  <b>Shift:</b> Sprint  |  <b>Leertaste:</b> Dash\n" +
                    "• <b>Maus:</b> Zielen & Schießen  |  <b>R:</b> Nachladen  |  <b>G:</b> Ablegen\n" +
                    "• <b>E:</b> Kisten, Türen, Werkbank, Loot & Revive  |  <b>Q / MMB:</b> Ping\n" +
                    "• <b>1-5 / Mausrad:</b> Slots  |  <b>TAB / I:</b> Inventar  |  <b>M:</b> Karte  |  <b>F:</b> Killstreak\n\n" +
                    "<b><color=#FFD15C>CONTROLLER-STEUERUNG (Automatisch)</color></b>\n" +
                    "• <b>Linker Stick:</b> Bewegen  |  <b>L3 (drücken):</b> Sprint  |  <b>A:</b> Dash\n" +
                    "• <b>Rechter Stick:</b> Zielen (inkl. Aim-Assist)  |  <b>LT:</b> Präzision  |  <b>RT:</b> Schießen\n" +
                    "• <b>B:</b> Aufheben / Kisten / Türen / Werkbank / Revive / Zurück  |  <b>X:</b> Nachladen\n" +
                    "• <b>Y:</b> Inventar  |  <b>LB / RB:</b> Waffen-Slots  |  <b>D-Pad ↓:</b> Waffe ablegen\n" +
                    "• <b>D-Pad ↑:</b> Ping  |  <b>D-Pad ← / Select:</b> Karte  |  <b>D-Pad →:</b> Killstreak  |  <b>Start:</b> Pause & Sens\n\n" +
                    "<b><color=#FFD15C>SPIELMODI & BIOME</color></b>\n" +
                    "• <b>Battle Royale (Solo / Duo / Trio / Squad):</b> 72 Spieler, Sturm ab 30s, " +
                    "Augments, 20s-Zone-Kills & Squad-Respawn solange ein Teammate lebt.\n" +
                    "• <b>Endlos-Royale:</b> Battle Royale in Dauerschleife nach Sieg oder Niederlage – deine gesammelten Augments bleiben rundenübergreifend erhalten!\n" +
                    "• <b>FFA (Endlos / 100 / 300):</b> Alle gegen alle mit Sofort-Respawn (ohne oder mit Kill-Ziel).\n" +
                    "• <b>Gungame:</b> Alle Spieler starten schwach und steigen mit jedem Kill 18 Waffenstufen auf – der Kill auf der letzten Stufe gewinnt!\n" +
                    "• <b>TDM (2er / 4er):</b> Team-Deathmatch bis <b>140 Kills</b>.\n" +
                    "• <b>Zonenkontrolle (A / B / C):</b> Drei Kontrollpunkte einnehmen, Ziel: <b>200 Punkte</b>.\n" +
                    "• <b>Untergrund-Biome:</b> 10 Biome insgesamt (4–5 aktiv pro Runde). Biomeffekte wie Eis-Slide oder Wasser gelten nur draußen – nicht auf Gebäudeböden.\n\n" +
                    "<b><color=#FF6B8B>KILLSTREAKS (TDM & ZONEN)</color></b>\n" +
                    "• <b>3:</b> UAV  |  <b>5:</b> Care-Package  |  <b>7:</b> Luftschlag  |  <b>9:</b> Overdrive  |  <b>12:</b> Orbital-Schlag\n\n" +
                    "<b><color=#7CF59A>WAFFEN, WERKBÄNKE, LEVEL & COINS</color></b>\n" +
                    "• <b>Seltenheiten:</b> Grau < Blau < Grün < Gelb < Rot < Lila < Schwarz-Weiß < Relikt.\n" +
                    "• <b>Werkbänke (Cyan auf der Karte):</b> Werte deine ausgerüstete Waffe mit <b>Coins</b> um +1 Stufe bis <b>Schwarz-Weiß</b> auf (im Schießstand kostenlos).\n" +
                    "• <b>Reliktwaffen:</b> 11 einzigartige Artefakte (nur Relikt-Seltenheit, 1x pro Runde, %‑Energie bis 0%).\n" +
                    "• <b>Arena-Loot:</b> In TDM, Zonen (ABC) & FFA wechseln Boden-Waffen/Items alle 60s.\n" +
                    "• <b>Item-Setup:</b> Waffen & Seltenheiten lassen sich in der Lobby an/ausschalten.\n" +
                    "• <b>Level & Quests:</b> 5 tägliche & 3 wöchentliche Quests sowie Match-Aktionen geben <b>XP</b> — jedes Level-Up belohnt dich mit <b>Coins</b>!\n" +
                    "• <b>Coins:</b> Battle Royale <b>2x Coins</b> • TDM/Zonen/FFA/Gungame <b>+15% Coins</b> • " +
                    "GunGame Sieg +120 • FFA 100/300 Sieg +100/+300 • Assists 50%.";
            }

            return
                "<b><color=#5CE1FF>KEYBOARD & MOUSE</color></b>\n" +
                "• <b>WASD / Arrows:</b> Move  |  <b>Shift:</b> Sprint  |  <b>Space:</b> Dash\n" +
                "• <b>Mouse:</b> Aim & Shoot  |  <b>R:</b> Reload  |  <b>G:</b> Drop Item\n" +
                "• <b>E:</b> Chests, Doors, Workbench, Loot & Revive  |  <b>Q / MMB:</b> Ping\n" +
                "• <b>1-5 / Wheel:</b> Slots  |  <b>TAB / I:</b> Inventory  |  <b>M:</b> Map  |  <b>F:</b> Killstreak\n\n" +
                "<b><color=#FFD15C>CONTROLLER CONTROLS (Automatic)</color></b>\n" +
                "• <b>Left Stick:</b> Move  |  <b>L3 (press):</b> Sprint  |  <b>A:</b> Dash\n" +
                "• <b>Right Stick:</b> Aim (incl. Aim Assist)  |  <b>LT:</b> Precision Aim  |  <b>RT:</b> Fire\n" +
                "• <b>B:</b> Pick Up / Chests / Doors / Workbench / Revive / Back  |  <b>X:</b> Reload\n" +
                "• <b>Y:</b> Inventory  |  <b>LB / RB:</b> Weapon Slots  |  <b>D-Pad ↓:</b> Drop Weapon\n" +
                "• <b>D-Pad ↑:</b> Ping  |  <b>D-Pad ← / Select:</b> Map  |  <b>D-Pad →:</b> Killstreak  |  <b>Start:</b> Pause & Sens\n\n" +
                "<b><color=#FFD15C>GAME MODES & BIOMES</color></b>\n" +
                "• <b>Battle Royale (Solo / Duo / Trio / Squad):</b> 72 players, storm starts at 30s, " +
                "Augments, 20s Zone Kills & Squad Respawn while a teammate survives.\n" +
                "• <b>Endless Royale:</b> Continuous Battle Royale loop after win or defeat — your collected Augments carry over across rounds!\n" +
                "• <b>FFA (Endless / 100 / 300):</b> Free-for-all with instant respawn (endless or kill target).\n" +
                "• <b>Gun Game:</b> Start weak and climb 18 weapon tiers with each kill — the final-tier kill wins!\n" +
                "• <b>TDM (2 / 4 Teams):</b> Team Deathmatch to <b>140 Kills</b>.\n" +
                "• <b>Zone Control (A / B / C):</b> Capture three control zones, goal: <b>200 Points</b>.\n" +
                "• <b>Underground Biomes:</b> 10 biomes total (4–5 active per match). Biome effects like ice slide or water only apply outdoors — never on building floors.\n\n" +
                "<b><color=#FF6B8B>KILLSTREAKS (TDM & ZONES)</color></b>\n" +
                "• <b>3:</b> UAV  |  <b>5:</b> Care Package  |  <b>7:</b> Airstrike  |  <b>9:</b> Overdrive  |  <b>12:</b> Orbital Strike\n\n" +
                "<b><color=#7CF59A>WEAPONS, WORKBENCHES, LEVELS & COINS</color></b>\n" +
                "• <b>Rarities:</b> Gray < Blue < Green < Yellow < Red < Purple < Monochrome < Relic.\n" +
                "• <b>Workbenches (Cyan on map):</b> Upgrade your equipped weapon by +1 tier up to <b>Monochrome</b> with <b>Coins</b> (free in Shooting Range).\n" +
                "• <b>Relic Weapons:</b> 11 unique artifacts (Relic rarity only, 1 per match, % energy until 0%).\n" +
                "• <b>Arena Loot:</b> In TDM, Zones (ABC) & FFA ground weapons/items refresh every 60s.\n" +
                "• <b>Item Setup:</b> Toggle individual weapons & rarities in the Lobby.\n" +
                "• <b>Levels & Quests:</b> 5 Daily & 3 Weekly quests plus match actions grant <b>XP</b> — every Level-Up awards <b>Coins</b>!\n" +
                "• <b>Coins:</b> Battle Royale <b>2x Coins</b> • TDM/Zones/FFA/Gun Game <b>+15% Coins</b> • " +
                "Gun Game Win +120 • FFA 100/300 Win +100/+300 • Assists 50%.";
        }

        private static readonly Dictionary<string, string> _runtimeCache = new Dictionary<string, string>(1024);

        public static string Tr(string input)
        {
            if (IsGerman || string.IsNullOrEmpty(input))
                return input;

            if (_runtimeCache.TryGetValue(input, out string cached))
                return cached;

            string result = TranslateInternal(input);
            if (_runtimeCache.Count > 4096)
                _runtimeCache.Clear();
            _runtimeCache[input] = result;
            return result;
        }

        private static string TranslateInternal(string s)
        {
            if (ExactMap.TryGetValue(s, out string exact))
                return exact;

            // Multi-line text: translate line-by-line if not matched verbatim
            if (s.IndexOf('\n') >= 0)
            {
                string[] lines = s.Split('\n');
                bool changed = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string trLine = TranslateSingleLine(lines[i]);
                    if (trLine != lines[i]) changed = true;
                    lines[i] = trLine;
                }
                return changed ? string.Join("\n", lines) : s;
            }

            return TranslateSingleLine(s);
        }

        private static string TranslateSingleLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            if (ExactMap.TryGetValue(line, out string exact))
                return exact;

            string r = line;

            // 1. Dynamic Regex Patterns (most specific first)
            for (int i = 0; i < DynamicRules.Length; i++)
            {
                var rule = DynamicRules[i];
                if (rule.regex.IsMatch(r))
                    r = rule.regex.Replace(r, rule.replacement);
            }

            // 2. Replace any embedded exact names (weapons, rarities, cosmetics, POIs, teams, ranks, phrases)
            for (int i = 0; i < SubstringReplacements.Length; i++)
            {
                var pair = SubstringReplacements[i];
                if (r.IndexOf(pair.de, StringComparison.Ordinal) >= 0)
                    r = r.Replace(pair.de, pair.en);
            }

            return r;
        }

        private struct RegexRule
        {
            public Regex regex;
            public string replacement;
            public RegexRule(string pattern, string rep)
            {
                regex = new Regex(pattern, RegexOptions.Compiled);
                replacement = rep;
            }
        }

        private struct SubPair
        {
            public string de;
            public string en;
            public SubPair(string d, string e) { de = d; en = e; }
        }

        private static readonly RegexRule[] DynamicRules =
        {
            // Killfeed & Eliminations
            new RegexRule(@"^(.+) hat (.+) gefinisht \(Respawn in (\d+)s\)$", "$1 finished $2 (Respawn in $3s)"),
            new RegexRule(@"^(.+) drängt (.+) in die Zone \(Respawn in (\d+)s\)$", "$1 forced $2 into the Zone (Respawn in $3s)"),
            new RegexRule(@"^(.+) im Sturm gefallen \(Respawn in (\d+)s\)$", "$1 fell in the storm (Respawn in $2s)"),
            new RegexRule(@"^(.+) eliminiert \(Respawn in (\d+)s\)$", "$1 eliminated (Respawn in $2s)"),
            new RegexRule(@"^(.+) drängt (.+) in die Zone$", "$1 forced $2 into the Zone"),
            new RegexRule(@"^(.+) hat (.+) eliminiert$", "$1 eliminated $2"),
            new RegexRule(@"^(.+) ist im Sturm gefallen$", "$1 fell in the storm"),
            new RegexRule(@"^(.+) \[(.+)\] eliminiert (.+)$", "$1 [$2] eliminated $3"),
            new RegexRule(@"^(.+) eliminiert$", "$1 eliminated"),
            new RegexRule(@"^(.+) ist zurück im Kampf!$", "$1 is back in the fight!"),
            new RegexRule(@"^(.+) erobert Zone (.+)!$", "$1 captured Zone $2!"),
            new RegexRule(@"^Zone (.+) wurde neutralisiert!$", "Zone $1 neutralized!"),
            new RegexRule(@"^(.+) aktiviert: (.+)!$", "$1 activated: $2!"),
            new RegexRule(@"^WAFFEN-AUFSTIEG \((\d+)/(\d+)\): (.+)$", "WEAPON UPGRADE ($1/$2): $3"),
            new RegexRule(@"^LEVEL UP! Lv\.(\d+) erreicht \(\+(\d+) Coins\)!$", "LEVEL UP! Reached Lv.$1 (+$2 Coins)!"),
            new RegexRule(@"^(WOCHEN-QUEST|TAGES-QUEST) fertig: (.+) \(\+(\d+) XP\)!$", "$1 complete: $2 (+$3 XP)!"),

            // End screen & Endless Royale
            new RegexRule(@"^PLATZ #(\d+)$", "PLACE #$1"),
            new RegexRule(@"^Platz #(\d+)(.*)$", "Place #$1$2"),
            new RegexRule(@"^RUNDE (\d+) GEWONNEN!$", "ROUND $1 WON!"),
            new RegexRule(@"^RUNDE (\d+) • #(\d+)$", "ROUND $1 • #$2"),
            new RegexRule(@"^Endlos-Royale • Warte auf Rundenende für Runde (\d+)\.\.\.$", "Endless Royale • Waiting for round end for Round $1..."),
            new RegexRule(@"^Runde (\d+) startet in ([0-9.,]+)s • Augments bleiben!$", "Round $1 starts in $2s • Augments carry over!"),
            new RegexRule(@"^Eliminiert von (.+)$", "Eliminated by $1"),
            new RegexRule(@"^(.+) meistert alle (\d+) Stufen(.*)$", "$1 mastered all $2 tiers$3"),
            new RegexRule(@"^(.+) erreicht (\d+) Kills(.*)$", "$1 reached $2 Kills$3"),
            new RegexRule(@"^(.+) gewinnt Gungame(.*)$", "$1 wins Gun Game$2"),
            new RegexRule(@"^(.+) gewinnt \((\d+) Pkt\)(.*)$", "$1 wins ($2 Pts)$3"),
            new RegexRule(@"^(.+) gewinnt \((\d+) Kills\)(.*)$", "$1 wins ($2 Kills)$3"),
            new RegexRule(@"^Gungame • (\d+) Waffenstufen bis zum Sieg \(\+(\d+) Win-Coins\)!$", "Gun Game • $1 weapon tiers to victory (+$2 Win Coins)!"),
            new RegexRule(@"^FFA Ziel • Erster mit (\d+) Kills gewinnt \(\+(\d+) Win-Coins\)!$", "FFA Target • First to $1 Kills wins (+$2 Win Coins)!"),
            new RegexRule(@"^Endlos-Royale • Runde (\d+) \((\d+) Augments aktiv\)$", "Endless Royale • Round $1 ($2 Augments active)"),

            // HUD, Zone, Prompts, Workbench, Pickups
            new RegexRule(@"^(\d+) Übrig$", "$1 Left"),
            new RegexRule(@"^Zone erscheint in (.+)$", "Zone appears in $1"),
            new RegexRule(@"^TIEFE: -(\d+) m$", "DEPTH: -$1 m"),
            new RegexRule(@"^\[(.+) halten\] (.+) wiederbeleben \((\d+)%\)$", "[Hold $1] Revive $2 ($3%)"),
            new RegexRule(@"^\[(.+)\] (.+) aufheben$", "[$1] Pick up $2"),
            new RegexRule(@"^\[(.+)\] Munition \((.+)\) \+(\d+)$", "[$1] Ammo ($2) +$3"),
            new RegexRule(@"^\[Werkbank\] (.+) ist bereits Relikt$", "[Workbench] $1 is already Relic"),
            new RegexRule(@"^\[Werkbank\] (.+) nicht upgradebar$", "[Workbench] $1 cannot be upgraded"),
            new RegexRule(@"^\[Werkbank\] (.+) bereits auf Maximum$", "[Workbench] $1 already at max rarity"),
            new RegexRule(@"^\[Werkbank\] (.+) → (.+) \((\d+) Coins fehlen\)$", "[Workbench] $1 → $2 ($3 Coins needed)"),
            new RegexRule(@"^Werkbank: (.+) → (.+) \((.+)\)!$", "Workbench: $1 → $2 ($3)!"),
            new RegexRule(@"^(.+) ist bereits auf maximaler Seltenheit!$", "$1 is already at max rarity!"),
            new RegexRule(@"^Zu wenig Coins für Upgrade \((\d+) Coins benötigt\)!$", "Not enough Coins for upgrade ($1 Coins needed)!"),
            new RegexRule(@"^(.+) aufgebraucht \(0%\)!$", "$1 depleted (0%)!"),
            new RegexRule(@"^(.+) zerbrochen \(0%\)!$", "$1 shattered (0%)!"),
            new RegexRule(@"^(\d+)er KILLSTREAK: (.+)!$", "$1-KILL STREAK: $2!"),
            new RegexRule(@"^Drücke (.+) oder klicke oben zum Aktivieren$", "Press $1 or click above to activate"),
            new RegexRule(@"^(\d+) AUGMENTE BEREIT \(NACH KAMPF\)$", "$1 AUGMENTS READY (AFTER COMBAT)"),
            new RegexRule(@"^Zuschauen: (.+)  •  (.+) Wechseln$", "Spectating: $1  •  $2 Switch"),
            new RegexRule(@"^GUNGAME  •  Stufe (\d+)/(\d+)$", "GUN GAME  •  Tier $1/$2"),
            new RegexRule(@"^Nächste: (.+)$", "Next: $1"),
            new RegexRule(@"^FFA ZIEL: (\d+)$", "FFA TARGET: $1"),
            new RegexRule(@"^Einschläge: (\d+)/3   •   (.+)$", "Strikes: $1/3   •   $2"),
            new RegexRule(@"^FEUER FREI \((\d+)/3\)$", "FIRE AT WILL ($1/3)"),
            new RegexRule(@"^Bis zu 3 Ziele wählen \((\d+)/3\)$", "Select up to 3 targets ($1/3)"),

            // Shop, Crates, Bets, Quests, Stats, Options, Keybinds, Online
            new RegexRule(@"^Kaufen \((\d+) Coins\)$", "Buy ($1 Coins)"),
            new RegexRule(@"^Einsatz: (\d+) Coins$", "Stake: $1 Coins"),
            new RegexRule(@"^Einsatz (\d+)  ->  Gewinn (\d+) Coins \((.+)x\)$", "Stake $1  ->  Payout $2 Coins ($3x)"),
            new RegexRule(@"^Nicht genug Coins \((\d+)\)$", "Not enough Coins ($1)"),
            new RegexRule(@"^Nicht genug Coins für (\d+) Einsatz!$", "Not enough Coins for $1 stake!"),
            new RegexRule(@"^Nicht genug Coins \((\d+) / (\d+)\)!$", "Not enough Coins ($1 / $2)!"),
            new RegexRule(@"^Zu wenig Coins für (.+) \((\d+)(?: Coins)?\)!$", "Not enough Coins for $1 ($2 Coins)!"),
            new RegexRule(@"^KOPF! Gewonnen: \+(\d+) Coins!$", "HEADS! Won: +$1 Coins!"),
            new RegexRule(@"^ZAHL! Verloren: (-?\d+) Coins\.$", "TAILS! Lost: $1 Coins."),
            new RegexRule(@"^JACKPOT 3\.5x! \+(\d+) Coins!$", "JACKPOT 3.5x! +$1 Coins!"),
            new RegexRule(@"^TREFFER 1\.5x! \+(\d+) Coins!$", "HIT 1.5x! +$1 Coins!"),
            new RegexRule(@"^TRESOR LEER! (-?\d+) Coins\.$", "VAULT EMPTY! $1 Coins."),
            new RegexRule(@"^DUPLIKAT \((.+)\) • \+(\d+) Coins$", "DUPLICATE ($1) • +$2 Coins"),
            new RegexRule(@"^DUPLIKAT: (.+)$", "DUPLICATE: $1"),
            new RegexRule(@"^NEU FREIGESCHALTET \[(.+)\]$", "NEWLY UNLOCKED [$1]"),
            new RegexRule(@"^NEU: (.+)$", "NEW: $1"),
            new RegexRule(@"^(.+)  •  Shop-Wert: (\d+) Coins$", "$1  •  Shop Value: $2 Coins"),
            new RegexRule(@"^(.+) WIRD GEÖFFNET\.\.\.$", "OPENING $1..."),
            new RegexRule(@"^Nochmal \((\d+) C\)$", "Again ($1 C)"),
            new RegexRule(@"^Aktiv: (\d+)x \(Wechseln\)$", "Active: $1x (Switch)"),
            new RegexRule(@"^(\d+)x AKTIV  •  (.+)$", "$1x ACTIVE  •  $2"),
            new RegexRule(@"^Lautstärke: (\d+)%$", "Volume: $1%"),
            new RegexRule(@"^(\d+) / (\d+) XP   •   Nächstes Level: \+(\d+) Coins(?:   •   Gesamt: (\d+) XP)?$", "$1 / $2 XP   •   Next Level: +$3 Coins"),
            new RegexRule(@"^Waffen: (\d+/\d+)   •   Seltenheiten: (\d+/\d+)$", "Weapons: $1   •   Rarities: $2"),
            new RegexRule(@"^Karriere:   (\d+) Siege   •   (\d+) Kills$", "Career:   $1 Wins   •   $2 Kills"),
            new RegexRule(@"^(\d+) / 100 Punkte$", "$1 / 100 Points"),
            new RegexRule(@"^Punkte-Regeln \((.+)\):$", "Point Rules ($1):"),
            new RegexRule(@"^• Kill: \+(\d+)   • Überleben: \+(\d+)$", "• Kill: +$1   • Survival: +$2"),
            new RegexRule(@"^• Win: \+(\d+)   • Tod: (.+)$", "• Win: +$1   • Death: $2"),
            new RegexRule(@"^Ranked-Matches: (\d+)$", "Ranked Matches: $1"),
            new RegexRule(@"^Ranked-Siege: (\d+)$", "Ranked Wins: $1"),
            new RegexRule(@"^Ranked-Kills: (\d+)$", "Ranked Kills: $1"),
            new RegexRule(@"^Neue Taste für '(.+)' drücken\.\.\.  \(ESC = Abbrechen\)$", "Press new key for '$1'...  (ESC = Cancel)"),
            new RegexRule(@"^Gespeichert: \[(.+)\]  \((.+)\)$", "Saved: [$1]  ($2)"),
            new RegexRule(@"^Rolle: (.+)  •  (.+)  •  (\d+) verb\.(.*)$", "Role: $1  •  $2  •  $3 conn.$4"),
            new RegexRule(@"^Host aktiv \(Relay(.*)\) • Join-Code: (.+)$", "Host active (Relay$1) • Join Code: $2"),
            new RegexRule(@"^Host aktiv • Code: (.+) \((\d+) Spieler\)$", "Host active • Code: $1 ($2 Players)"),
            new RegexRule(@"^Verbunden mit Host! \((.+)\) • Warte auf Host-Start$", "Connected to Host! ($1) • Waiting for Host"),
            new RegexRule(@"^Verbinde mit Relay \((.+)\)\.\.\.$", "Connecting to Relay ($1)..."),
            new RegexRule(@"^Verbinde mit Host \((.+)\)\.\.\.$", "Connecting to Host ($1)..."),
            new RegexRule(@"^Global: (\d+) aktive Lobby\(s\) gefunden$", "Global: $1 active lobby(s) found"),
            new RegexRule(@"^Globale Suche fehlgeschlagen: (.+)$", "Global search failed: $1"),
            new RegexRule(@"^Beitritt fehlgeschlagen: (.+)$", "Join failed: $1"),
            new RegexRule(@"^Relay-Fehler: (.+)$", "Relay error: $1"),
            new RegexRule(@"^Verbindung getrennt: (.+)$", "Disconnected: $1"),
            new RegexRule(@"^Ring-Skin: (.+)$", "Ring Skin: $1"),
            new RegexRule(@"^Ring: (.+)$", "Ring: $1"),
            new RegexRule(@"^Ziel: (.+)$", "Goal: $1"),
            new RegexRule(@"^Stufe (\d+) → (\d+)$", "Tier $1 → $2"),
        };

        private static readonly Dictionary<string, string> ExactMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Lobby & Primary Buttons
            { "SPIEL STARTEN", "PLAY" },
            { "Dein Spielername:", "Your Player Name:" },
            { "Spielername eingeben...", "Enter player name..." },
            { "Bot-Schwierigkeit:", "Bot Difficulty:" },
            { "Spielmodus:", "Game Mode:" },
            { "Entspannt", "Relaxed" },
            { "Normal", "Normal" },
            { "Schwitzer", "Tryhard" },
            { "Pro", "Pro" },
            { "Mixed", "Mixed" },
            { "Ranked", "Ranked" },
            { "Solo (1er)", "Solo (1P)" },
            { "Duo (2er)", "Duo (2P)" },
            { "Trio (3er)", "Trio (3P)" },
            { "Squad (4er)", "Squad (4P)" },
            { "FFA Endlos", "FFA Endless" },
            { "FFA 100", "FFA 100" },
            { "FFA 300", "FFA 300" },
            { "FFA 100 Kills", "FFA 100 Kills" },
            { "FFA 300 Kills", "FFA 300 Kills" },
            { "Gungame", "Gun Game" },
            { "TDM (2er)", "TDM (2T)" },
            { "TDM (4er)", "TDM (4T)" },
            { "Zonen (A/B/C)", "Zones (A/B/C)" },
            { "Zonenkontrolle (A/B/C)", "Zone Control (A/B/C)" },
            { "Endlos-Royale", "Endless Royale" },
            { "Schießstand", "Range" },
            { "Item-Setup", "Item Setup" },
            { "Lobbys", "Lobbies" },
            { "Optionen", "Options" },
            { "Anleitung", "Guide" },
            { "ANLEITUNG", "GUIDE" },
            { "Steuerung, Modi & Coins", "Controls, Modes & Coins" },
            { "Schließen", "Close" },
            { "Aktualisieren", "Refresh" },
            { "Beitreten", "Join" },
            { "Okay", "Okay" },
            { "Überspringen", "Skip" },
            { "Ausrüsten", "Equip" },
            { "Nochmal öffnen", "Open Again" },
            { "Auswählen", "Select" },
            { "Ausgerüstet", "Equipped" },
            { "Zurücksetzen", "Reset" },
            { "Standardwerte", "Reset Defaults" },
            { "Speichern & Schließen", "Save & Close" },
            { "Kisten", "Crates" },
            { "KISTEN", "CRATES" },
            { "Wetten", "Bets" },
            { "Shop", "Shop" },
            { "KARRIERE-STATS", "CAREER STATS" },
            { "RANKED FORTSCHRITT", "RANKED PROGRESS" },
            { "ONLINE MULTIPLAYER", "ONLINE MULTIPLAYER" },
            { "Lobby Hosten", "Host Lobby" },
            { "Öffentlich", "Public" },
            { "Privat", "Private" },
            { "Join-Code eingeben:", "Enter Join Code:" },
            { "Join-Code eingeben...", "Enter Join Code..." },
            { "Join-Code (z. B. AB12CD)", "Join Code (e.g. AB12CD)" },
            { "Per Code Beitreten", "Join by Code" },
            { "Per Code Joinen", "Join by Code" },
            { "Verbindung trennen", "Disconnect" },
            { "Status: Offline", "Status: Offline" },
            { "Offline (Einzelspieler)", "Offline (Singleplayer)" },
            { "GLOBALER LOBBY-BROWSER", "GLOBAL LOBBY BROWSER" },
            { "Globale Relay-Lobbys & lokales Netzwerk (LAN)", "Global Relay Lobbies & Local Network (LAN)" },
            { "Keine aktiven Lobbys gefunden.\nUnten per Join-Code beitreten oder 'Aktualisieren' drücken.", "No active lobbies found.\nJoin via code below or press 'Refresh'." },
            { "Keine aktiven Lobbys gefunden.", "No active lobbies found." },
            { "Unten per Join-Code beitreten oder 'Aktualisieren' drücken.", "Join via code below or press 'Refresh'." },
            { "Du bist als Client verbunden.\nDer Host startet das Match (oder 'Verbindung trennen').", "You are connected as a Client.\nThe Host starts the match (or click 'Disconnect')." },
            { "Controller:  [Stick / D-Pad] Navigieren   •   [A] Auswählen   •   [B] Zurück   •   [LB / RB] Bereich wechseln", "Controller:  [Stick / D-Pad] Navigate   •   [A] Select   •   [B] Back   •   [LB / RB] Switch Panel" },

            // Shop, Crates, Gambling, Boosters, Bets, Coin Store
            { "Farbe", "Color" },
            { "Acc", "Acc" },
            { "Kreuz", "Crosshair" },
            { "Lauf-Trail", "Run Trail" },
            { "Dash-Spur", "Dash Trail" },
            { "Schuss-Tracer", "Shot Tracer" },
            { "BR: 2x Coins (Sieg +90) • GunGame Sieg +120\nFFA 100/300 Sieg +100/+300 • Kills je nach Bots", "BR: 2x Coins (Win +90) • Gun Game Win +120\nFFA 100/300 Win +100/+300 • Kills vary by Bots" },
            { "Zufalls-Item (Duplikat: 45% Coins)", "Random Item (Duplicate: 45% Coins)" },
            { "Münzwurf (2x)", "Coin Flip (2x)" },
            { "Tresor (3.5x)", "Vault (3.5x)" },
            { "Münzwurf: 50% auf 2x\nTresor: 22% 3.5x • 28% 1.5x", "Coin Flip: 50% for 2x\nVault: 22% 3.5x • 28% 1.5x" },
            { "COIN-BOOSTER", "COIN BOOSTERS" },
            { "Booster wechseln", "Switch Booster" },
            { "Booster aktivieren", "Activate Booster" },
            { "MATCH-WETTE", "MATCH BET" },
            { "Einsatz: Aus", "Stake: Off" },
            { "Keine Wette aktiv", "No bet active" },
            { "Sieg / #1 (2.5x)", "Win / #1 (2.5x)" },
            { "Top 3 Platz (1.6x)", "Top 3 Place (1.6x)" },
            { "5+ Kills (2.0x)", "5+ Kills (2.0x)" },
            { "10+ Kills (3.2x)", "10+ Kills (3.2x)" },
            { "KISTE WIRD GEÖFFNET...", "OPENING CRATE..." },
            { "Selten (Blau)  •  Episch (Lila)  •  Mythisch (Pink)  •  Covert (Rot)  •  Gold", "Rare (Blue)  •  Epic (Purple)  •  Mythic (Pink)  •  Covert (Red)  •  Gold" },
            { "NEU FREIGESCHALTET!", "NEWLY UNLOCKED!" },
            { "SELTENER DROP!", "RARE DROP!" },
            { "FREIGESCHALTET!", "UNLOCKED!" },
            { "DUPLIKAT", "DUPLICATE" },
            { "COIN-SHOP", "COIN STORE" },
            { "+ Coins", "+ Coins" },
            { "Käufe wiederherstellen", "Restore Purchases" },
            { "Zahlung prüfen / Restore", "Verify Payment / Restore" },
            { "TEBEX QR-CHECKOUT", "TEBEX QR CHECKOUT" },
            { "QR-Code mit Handy scannen oder im Browser zahlen", "Scan QR code with phone or pay in browser" },
            { "Im Browser öffnen", "Open in Browser" },
            { "QR schließen", "Close QR" },

            // Options, Keybinds, Pause, Item Setup, Quests
            { "OPTIONEN", "OPTIONS" },
            { "TASTENBELEGUNG", "KEYBINDS" },
            { "Tastatur & Maus", "Keyboard & Mouse" },
            { "Tastenbelegung (Tastatur & Controller)", "Keybinds (Keyboard & Controller)" },
            { "FPS-Anzeige: AN", "FPS Display: ON" },
            { "FPS-Anzeige: AUS", "FPS Display: OFF" },
            { "FPS-Anzeige umschalten", "Toggle FPS Display" },
            { "Button anklicken zum Ändern • Doppelbelegungen tauschen automatisch • Speichert in Datei", "Click a button to rebind • Duplicates swap automatically • Saved to file" },
            { "Standard-Tastenbelegung wiederhergestellt & gespeichert.", "Default keybinds restored & saved." },
            { "Controller-Taste wählen (Zielen bleibt auf dem rechten Stick) • Speichert in Datei", "Pick a controller button (Aim stays on Right Stick) • Saved to file" },
            { "Tastatur-/Maustaste anklicken zum Ändern • ESC bricht Eingabe ab • Speichert in Datei", "Click a key/mouse bind to change • ESC cancels • Saved to file" },
            { "Taste drücken...", "Press key..." },
            { "Eingabe abgebrochen.", "Input cancelled." },
            { "PAUSE & EINSTELLUNGEN", "PAUSE & SETTINGS" },
            { "Weiterspielen", "Resume" },
            { "Weiterspielen [Start / B]", "Resume [Start / B]" },
            { "Match verlassen", "Leave Match" },
            { "ITEM-SETUP", "ITEM SETUP" },
            { "SELTENHEITEN:", "RARITIES:" },
            { "Alle Seltenheiten AN", "All Rarities ON" },
            { "WAFFEN:", "WEAPONS:" },
            { "Alle Waffen AN", "All Weapons ON" },
            { "Alle Waffen AUS", "All Weapons OFF" },
            { "Alle Waffen deaktiviert (nur Heil-Items & Munition).", "All weapons disabled (Heal items & Ammo only)." },
            { "Alle Waffen deaktiviert", "All weapons disabled" },
            { "Präzision", "Precision" },
            { "Granaten/Nah", "Grenades/Melee" },
            { "SPIELERLEVEL & QUESTS", "PLAYER LEVEL & QUESTS" },
            { "WÖCHENTLICHE QUESTS (3)", "WEEKLY QUESTS (3)" },
            { "TÄGLICHE QUESTS (5)", "DAILY QUESTS (5)" },
            { "XP gibt es für alle Match-Aktionen (wie Coins) sowie über\nWöchentliche & Tägliche Quests. Jedes Level-Up gibt Coins!", "Earn XP from all match actions (like Coins) and from\nWeekly & Daily Quests. Every Level-Up awards Coins!" },
            { "XP gibt es für alle Match-Aktionen (wie Coins) sowie über", "Earn XP from all match actions (like Coins) and from" },
            { "Wöchentliche & Tägliche Quests. Jedes Level-Up gibt Coins!", "Weekly & Daily Quests. Every Level-Up awards Coins!" },

            // HUD, Inventory, Orbital, End Screen
            { "IM BUSCH VERSTECKT", "HIDDEN IN BUSH" },
            { "Zuschauen  •  A/D Wechseln", "Spectating  •  A/D Switch" },
            { "ELIMINIERT!", "ELIMINATED!" },
            { "WEGGERATZT!", "ELIMINATED!" },
            { "Nachladen...", "Reloading..." },
            { "[SPACE] Dash Bereit", "[SPACE] Dash Ready" },
            { "[E] Kiste öffnen", "[E] Open Chest" },
            { "[E] Supply Drop öffnen", "[E] Open Supply Drop" },
            { "[E] Tür öffnen", "[E] Open Door" },
            { "[E] Tür schließen", "[E] Close Door" },
            { "SUPPLY DROP gelandet!", "SUPPLY DROP landed!" },
            { "Neue Waffen & Items wurden auf der Karte verteilt!", "New weapons & items have spawned across the map!" },
            { "FFA Endlos • Alle gegen alle", "FFA Endless • Free-for-all" },
            { "FINALE WAFFE — Letzter Kill siegt!", "FINAL WEAPON — Final kill wins!" },
            { "AUGMENT BEREIT (NACH KAMPF)", "AUGMENT READY (AFTER COMBAT)" },
            { "KILL-MEILENSTEIN!  WÄHLE EIN AUGMENT  (CONTROLLER)", "KILL MILESTONE!  CHOOSE AN AUGMENT  (CONTROLLER)" },
            { "KILL-MEILENSTEIN!  WÄHLE EIN AUGMENT  ([1] [2] [3] [4] [5] oder Klick)", "KILL MILESTONE!  CHOOSE AN AUGMENT  ([1] [2] [3] [4] [5] or Click)" },
            { "Controller:   [LB] Karte 1   •   [D-Pad ◀] Karte 2   •   [Y / D-Pad ▼] Karte 3   •   [D-Pad ▶] Karte 4   •   [RB] Karte 5", "Controller:   [LB] Card 1   •   [D-Pad ◀] Card 2   •   [Y / D-Pad ▼] Card 3   •   [D-Pad ▶] Card 4   •   [RB] Card 5" },
            { "INVENTAR & AUGMENTS (TAB zum Schließen)", "INVENTORY & AUGMENTS (TAB to Close)" },
            { "Klicke auf zwei Slots um sie zu tauschen (Rechtsklick in Hotbar tauscht direkt)", "Click two slots to swap (Right-click in hotbar swaps directly)" },
            { "SLOT-DETAILS\nKlicke einen Slot an für detaillierte Werte.", "SLOT DETAILS\nClick a slot for detailed stats." },
            { "SLOT-DETAILS", "SLOT DETAILS" },
            { "Klicke einen Slot an für detaillierte Werte.", "Click a slot for detailed stats." },
            { "AKTIVE AUGMENTS: Keine (alle 4 Kills gibt es 5 Optionen zur Auswahl)", "ACTIVE AUGMENTS: None (choose from 5 options every 4 kills)" },
            { "Ungenutzte Streaks bleiben erhalten • Bereits eingesetzte resetten bei Tod (oder nach allen 5)!", "Unused streaks persist • Used streaks reset on death (or after all 5)!" },
            { "KARTE (M)", "MAP (M)" },
            { "ORBITAL-SCHLAG", "ORBITAL STRIKE" },
            { "ZIEL WÄHLEN (0/3)", "SELECT TARGET (0/3)" },
            { "Abbrechen [ESC]", "Cancel [ESC]" },
            { "Abbrechen [Start/B]", "Cancel [Start/B]" },
            { "Stick bewegen • [A/RT] Ziel setzen • [X] Rückgängig • [Y] Feuer", "Move Stick • [A/RT] Place Target • [X] Undo • [Y] Fire" },
            { "Linksklick: Ziel setzen • Rechtsklick: Entfernen • [Enter]: Feuer", "Left Click: Place Target • Right Click: Remove • [Enter]: Fire" },
            { "ÜBERLEBENSZEIT", "SURVIVAL TIME" },
            { "SCHADEN", "DAMAGE" },
            { "GENAUIGKEIT", "ACCURACY" },
            { "NÄCHSTER VERSUCH", "PLAY AGAIN" },
            { "ZUR LOBBY", "BACK TO LOBBY" },
            { "ZUSCHAUEN", "SPECTATE" },
            { "ZONEN-SIEG!", "ZONE VICTORY!" },
            { "TEAM-SIEG!", "TEAM VICTORY!" },
            { "GUNGAME-SIEG!", "GUN GAME VICTORY!" },
            { "FFA-SIEG!", "FFA VICTORY!" },
            { "Im Sturm eliminiert", "Eliminated in the storm" },

            // Workbench
            { "[Werkbank] Waffen-Upgrade", "[Workbench] Weapon Upgrade" },
            { "[Werkbank] Halte eine Waffe zum Aufwerten", "[Workbench] Hold a weapon to upgrade" },
            { "[Werkbank] Waffe nicht upgradebar", "[Workbench] Weapon cannot be upgraded" },
            { "Wähle zuerst eine Waffe zum Aufwerten aus.", "Select a weapon to upgrade first." },
            { "Diese Waffe kann nicht an der Werkbank aufgewertet werden.", "This weapon cannot be upgraded at the workbench." },

            // Online / Lobby Browser Status
            { "Initialisiere Unity Services...", "Initializing Unity Services..." },
            { "Erstelle Relay-Allocation...", "Creating Relay allocation..." },
            { "Relay-Fehler: StartHost fehlgeschlagen", "Relay error: StartHost failed" },
            { "Bitte gültigen Join-Code eingeben!", "Please enter a valid Join Code!" },
            { "Beitritt fehlgeschlagen: StartClient fehlgeschlagen", "Join failed: StartClient failed" },
            { "Host getrennt", "Host disconnected" },
            { "Transport-Fehler (Relay-Verbindung fehlgeschlagen)", "Transport error (Relay connection failed)" },
            { "Nur LAN-Suche aktiv (Relay/Lobby-Paket noch nicht installiert).", "LAN discovery only (Relay/Lobby package not installed yet)." },
            { "Suche globale Relay-Lobbys...", "Searching global Relay lobbies..." },
            { "Globale Lobbys: Bitte 'Simple Royale -> Multiplayer -> Install Unity Relay & Netcode' ausführen.", "Global Lobbies: Run 'Simple Royale -> Multiplayer -> Install Unity Relay & Netcode'." },
            { "Lobby-Abfrage nicht verfügbar.", "Lobby query unavailable." },
            { "Keine öffentlichen globalen Lobbys gefunden (LAN-Suche läuft parallel).", "No public global lobbies found (LAN discovery running in parallel)." },

            // Keybind Action Display Names
            { "Hoch / Vorwärts", "Move Up / Forward" },
            { "Runter / Zurück", "Move Down / Back" },
            { "Nach Links", "Move Left" },
            { "Nach Rechts", "Move Right" },
            { "Schießen / Angriff", "Fire / Attack" },
            { "Präzisions-Zielen", "Precision Aim" },
            { "Nachladen", "Reload" },
            { "Aufheben / Kiste / Revive", "Pick Up / Chest / Revive" },
            { "Dash / Ausweichen", "Dash / Dodge" },
            { "Sprinten", "Sprint" },
            { "Item ablegen", "Drop Item" },
            { "Inventar & Augments", "Inventory & Augments" },
            { "Karte öffnen", "Toggle Map" },
            { "Squad-Ping", "Squad Ping" },
            { "Killstreak aktivieren", "Activate Killstreak" },
            { "Vorheriger Slot", "Previous Slot" },
            { "Nächster Slot", "Next Slot" },
            { "Pause / Optionen", "Pause / Options" },

            // Killstreaks
            { "Aufklärungs-UAV", "Recon UAV" },
            { "Deckt 20s alle lebenden Gegner auf der Team-Minimap auf.", "Reveals all living enemies on the team minimap for 20s." },
            { "Taktik-Care-Package", "Tactical Care Package" },
            { "Ruft direkt ein High-Tier Supply Drop Paket an deine Position.", "Calls a high-tier Supply Drop right to your position." },
            { "Mörser-Luftschlag", "Mortar Airstrike" },
            { "Mörser-Bombardement auf ein Zielgebiet (10s).", "Mortar bombardment on a target area (10s)." },
            { "Kampf-Overdrive", "Combat Overdrive" },
            { "100 HP, +50 Schild/OV, +20% Tempo & +22% Feuerrate (16s).", "100 HP, +50 Shield/OV, +20% Speed & +22% Fire Rate (16s)." },
            { "Orbital-Schlag", "Orbital Strike" },
            { "Bis zu 3 Einschläge auf der Karte wählen.", "Choose up to 3 impact zones on the map." },

            // Augments
            { "+10% Nachladetempo", "+10% Reload Speed" },
            { "Leichtfuß", "Lightfoot" },
            { "+4% Bewegungstempo", "+4% Move Speed" },
            { "Adrenalin-Rausch", "Adrenaline Rush" },
            { "+12 HP bei jedem Kill", "+12 HP on every Kill" },
            { "Schild-Siphon", "Shield Siphon" },
            { "+12 Schild bei jedem Kill", "+12 Shield on every Kill" },
            { "Präzisionslauf", "Precision Barrel" },
            { "-10% Waffenstreuung", "-10% Weapon Spread" },
            { "+5% Waffenschaden", "+5% Weapon Damage" },
            { "-24% Sturmschaden", "-24% Storm Damage" },
            { "Kinetik-Dash", "Kinetic Dash" },
            { "-15% Dash-Cooldown", "-15% Dash Cooldown" },
            { "-5% erlittener Schaden", "-5% Damage Taken" },
            { "+18% Heil- & Kristall-Tempo", "+18% Heal & Crystal Speed" },
            { "+6% Feuerrate", "+6% Fire Rate" },
            { "+25% Wand- & Türschaden", "+25% Wall & Door Damage" },
            { "Munitions-Sparer", "Ammo Saver" },
            { "+14% Gratis-Schuss-Chance (abnehmend)", "+14% Free Shot Chance (diminishing)" },
            { "Vampir-Klingen", "Vampire Blades" },
            { "+8% Lebensraub auf Treffer", "+8% Lifesteal on Hit" },
            { "Kopfjäger", "Headhunter" },
            { "+8% Schaden ab 14m Distanz", "+8% Damage past 14m range" },
            { "Nahkampf-Wut", "Close-Quarters Fury" },
            { "+8% Schaden unter 7m Distanz", "+8% Damage within 7m range" },
            { "Schwerer Rückstoß", "Heavy Impact" },
            { "+30% Rückstoß & +20% Schildbruch", "+30% Knockback & +20% Shield Break" },
            { "+18% Explosions-Schaden & Radius", "+18% Explosion Damage & Radius" },
            { "Schattenläufer", "Shadow Runner" },
            { "+8% Sprint-Tempo", "+8% Sprint Speed" },
            { "Überlebenskünstler", "Survivalist" },
            { "+1.5 HP/s außerhalb Kampf", "+1.5 HP/s out of combat" },
            { "Magazin-Erstattung", "Magazine Refund" },
            { "+35% Magazin-Füllung pro Kill", "+35% Mag Refill per Kill" },
            { "+18% Schaden unter 50% Ziel-HP", "+18% Damage vs <50% HP targets" },
            { "Letztes Gefecht", "Last Stand" },
            { "+18% Schaden unter 50% HP", "+18% Damage below 50% HP" },
            { "-12% Schild-Schaden erlitten", "-12% Shield Damage Taken" },
            { "Sprint-Refresh", "Dash Refresh" },
            { "-70% Dash-Cooldown pro Kill", "-70% Dash Cooldown per Kill" },
            { "+15% Tempo & +12% Reichweite", "+15% Speed & +12% Range" },
            { "-25% Waffenwechsel-Zeit", "-25% Weapon Swap Time" },
            { "Plünderer", "Scavenger" },
            { "+45% Munition beim Aufheben", "+45% Ammo on Pickup" },
            { "Überladung", "Overcharge" },
            { "+15 Überschild pro Kill (12s)", "+15 Overshield per Kill (12s)" },
            { "Kryo-Spitze", "Cryo Rounds" },
            { "Treffer verlangsamen Ziele kurz", "Hits briefly slow targets" },
            { "Glut-Spitze", "Ember Rounds" },
            { "Treffer verursachen Brandschaden", "Hits inflict burn damage" },
            { "Titan-Griff", "Titan Grip" },
            { "+16% Magazingröße", "+16% Magazine Size" },

            // Quests
            { "Jäger der Tiefe", "Hunter of the Deep" },
            { "Erziele 8 Eliminierungen in beliebigen Modi.", "Score 8 eliminations in any mode." },
            { "Kaltblütig", "Cold-Blooded" },
            { "Erziele 15 Eliminierungen in beliebigen Modi.", "Score 15 eliminations in any mode." },
            { "Überlebenskampf", "Fight to Survive" },
            { "Erziele 5 Eliminierungen in Battle Royale.", "Score 5 eliminations in Battle Royale." },
            { "Endlos-Action", "Endless Action" },
            { "Erziele 10 Eliminierungen im Modus FFA Endlos.", "Score 10 eliminations in FFA modes." },
            { "Teamkämpfer", "Team Fighter" },
            { "Erziele 10 Eliminierungen in TDM oder Zonen.", "Score 10 eliminations in TDM or Zones." },
            { "Präzisionsfeuer", "Precision Fire" },
            { "Erziele 6 Eliminierungen mit Sturmgewehr oder DMR.", "Score 6 eliminations with Assault Rifle or DMR." },
            { "Nahkampf-Sturm", "Close-Range Storm" },
            { "Erziele 6 Eliminierungen mit MP oder Auto-Pistole.", "Score 6 eliminations with SMG or Auto-Pistol." },
            { "Schrot-Salve", "Buckshot Volley" },
            { "Erziele 4 Eliminierungen mit Schrotflinten.", "Score 4 eliminations with Shotguns." },
            { "Scharfschütze", "Sharpshooter" },
            { "Erziele 3 Eliminierungen mit Scharfschützengewehren.", "Score 3 eliminations with Sniper Rifles." },
            { "Sprengmeister", "Demolitionist" },
            { "Erziele 3 Eliminierungen mit Granaten oder Werfern.", "Score 3 eliminations with Grenades or Launchers." },
            { "Team-Vorbereiter", "Team Assist" },
            { "Sammle 4 Assists in Matches.", "Collect 4 assists in matches." },
            { "Feuerkraft", "Firepower" },
            { "Verursache 1.200 Schaden an Gegnern.", "Deal 1,200 damage to enemies." },
            { "Schatzsucher", "Treasure Hunter" },
            { "Öffne 6 Kisten auf der Karte.", "Open 6 chests on the map." },
            { "Drop-Jäger", "Drop Hunter" },
            { "Öffne 1 Supply Drop in Battle Royale.", "Open 1 Supply Drop in Battle Royale." },
            { "Feld-Sanitäter", "Field Medic" },
            { "Nutze 6 Heil- oder Schild-Items.", "Use 6 heal or shield items." },
            { "Abbruch-Trupp", "Wrecking Crew" },
            { "Zerstöre 12 Wände, Felsen oder Kisten.", "Destroy 12 walls, rocks, or crates." },
            { "Bollwerk", "Bulwark" },
            { "Blocke 220 Schaden mit Hand- oder Einsatzschilden.", "Block 220 damage with hand or deployable shields." },
            { "Meisterschmied", "Master Smith" },
            { "Werte 2 Waffen an einer Werkbank auf.", "Upgrade 2 weapons at a workbench." },
            { "Stammgast", "Regular" },
            { "Schließe 2 Matches ab.", "Complete 2 matches." },
            { "Tages-Champion", "Daily Champion" },
            { "Gewinne 1 Match in einem beliebigen Modus.", "Win 1 match in any mode." },
            { "Zonen-Kontrolle", "Zone Control" },
            { "Erobere 2 Zonen im Modus Zonen (A/B/C).", "Capture 2 zones in Zone Control (A/B/C)." },
            { "Lebensretter", "Lifesaver" },
            { "Belebe 1 Teammitglied in Duo/Trio/Squad wieder.", "Revive 1 teammate in Duo/Trio/Squad." },
            { "Wochen-Eliminator", "Weekly Eliminator" },
            { "Erziele 60 Eliminierungen in beliebigen Modi.", "Score 60 eliminations in any mode." },
            { "Serien-Sieger", "Streak Winner" },
            { "Gewinne 4 Matches in beliebigen Modi.", "Win 4 matches in any mode." },
            { "König der Kaverne", "King of the Cavern" },
            { "Gewinne 2 Battle-Royale-Matches.", "Win 2 Battle Royale matches." },
            { "Schadens-Lawine", "Damage Avalanche" },
            { "Verursache insgesamt 12.000 Schaden an Gegnern.", "Deal 12,000 total damage to enemies." },
            { "Taktischer Rückhalt", "Tactical Support" },
            { "Sammle 20 Assists.", "Collect 20 assists." },
            { "Plünder-Experte", "Loot Expert" },
            { "Öffne 38 Kisten.", "Open 38 chests." },
            { "Luftversorgungs-Ass", "Air Drop Ace" },
            { "Öffne 5 Supply Drops.", "Open 5 Supply Drops." },
            { "Waffen-Ingenieur", "Weapon Engineer" },
            { "Werte 10 Waffen an Werkbänken auf.", "Upgrade 10 weapons at workbenches." },
            { "Abrisskommando", "Demolition Squad" },
            { "Zerstöre 70 Strukturen, Kisten oder Felsen.", "Destroy 70 structures, crates, or rocks." },
            { "Eiserne Phalanx", "Iron Phalanx" },
            { "Blocke 1.400 Schaden mit Hand- oder Einsatzschilden.", "Block 1,400 damage with hand or deployable shields." },
            { "Gebiets-Herrscher", "Territory Ruler" },
            { "Erobere 10 Zonen im Modus Zonen (A/B/C).", "Capture 10 zones in Zone Control (A/B/C)." },
            { "Relikt-Meister", "Relic Master" },
            { "Erziele 10 Eliminierungen mit Reliktwaffen.", "Score 10 eliminations with Relic weapons." },
            { "Arena-Veteran", "Arena Veteran" },
            { "Erziele 45 Eliminierungen in TDM oder Zonen.", "Score 45 eliminations in TDM or Zones." },
            { "Unermüdlich", "Relentless" },
            { "Schließe 10 Matches ab.", "Complete 10 matches." },

            // Ranks & Rarities
            { "Holz", "Wood" }, { "HOLZ", "WOOD" },
            { "Eisen", "Iron" }, { "EISEN", "IRON" },
            { "Silber", "Silver" }, { "SILBER", "SILVER" },
            { "Gold", "Gold" }, { "GOLD", "GOLD" },
            { "Kristall", "Crystal" }, { "KRISTALL", "CRYSTAL" },
            { "Höllenstahl", "Hellsteel" }, { "HÖLLENSTAHL", "HELLSTEEL" },
            { "Gesegnete", "Blessed" }, { "GESEGNETE", "BLESSED" },
            { "Schiefer", "Slate" }, { "Kupfer", "Copper" }, { "Smaragd", "Emerald" },
            { "Saphir", "Sapphire" }, { "Amethyst", "Amethyst" }, { "Rubin", "Ruby" },
            { "Schwarz-Weiß", "Monochrome" }, { "Relikt", "Relic" },
            { "Grau", "Gray" }, { "Blau", "Blue" }, { "Grün", "Green" }, { "Gelb", "Yellow" },
            { "Rot", "Red" }, { "Lila", "Purple" }, { "S/W", "B/W" },
            { "Gewöhnlich", "Common" }, { "Ungewöhnlich", "Uncommon" }, { "Selten", "Rare" },
            { "Episch", "Epic" }, { "Mythisch", "Mythic" }, { "Legendär", "Legendary" },

            // Crates & Special Textures
            { "Standard-Kiste", "Standard Crate" },
            { "Elite-Kiste", "Elite Crate" },
            { "Mythische Kiste", "Mythic Crate" },
            { "Spezial-Textur", "Special Texture" },
            { "Textur: Rubin-Adern", "Texture: Ruby Veins" },
            { "Textur: Abyss-Wirbel", "Texture: Abyss Vortex" },
            { "Textur: Polarlicht", "Texture: Aurora" },
            { "Textur: Plasma-Kern", "Texture: Plasma Core" },
            { "Textur: Sonnengold", "Texture: Sun Gold" },
            { "Textur: Carbon-Waben", "Texture: Carbon Hex" },
            { "Textur: Titan-Marmor", "Texture: Titan Marble" },
            { "Textur: Rubin-Facetten", "Texture: Ruby Facets" },
            { "Textur: Tiefsee", "Texture: Deep Sea" },
            { "Textur: Jade-Maserung", "Texture: Jade Grain" },
            { "Textur: Sakura", "Texture: Sakura" },
            { "Textur: Bio-Strudel", "Texture: Bio Swirl" },
            { "Textur: Magma-Risse", "Texture: Magma Cracks" },
            { "Textur: Sternenhimmel", "Texture: Starfield" },
            { "Textur: Rosenquarz", "Texture: Rose Quartz" },
            { "Textur: Spiegel-Chrom", "Texture: Mirror Chrome" },
            { "Textur: Cyber-Gitter", "Texture: Cyber Grid" },
            { "Textur: Blitz-Kern", "Texture: Lightning Core" },
            { "Textur: Galaxienstaub", "Texture: Galaxy Dust" },
            { "Textur: Mondfinsternis", "Texture: Lunar Eclipse" },
            { "Textur: Diamant-Prisma", "Texture: Diamond Prism" },
            { "Textur: Galaxie-Spirale", "Texture: Galaxy Spiral" },
            { "Textur: Sonnen-Mandala", "Texture: Solar Mandala" },
            { "Textur: Sturm-Wirbel", "Texture: Storm Vortex" },
            { "Textur: Smaragd-Krone", "Texture: Emerald Crown" },
            { "Textur: Cyber-Schaltkreis", "Texture: Cyber Circuit" },
            { "Textur: Äther-Aurum", "Texture: Aether Aurum" },
        };

        // Ordered longest/most-specific first for clean embedded replacements inside dynamic strings
        private static readonly SubPair[] SubstringReplacements =
        {
            // Relic weapon descriptions & names
            new SubPair("Sonnenstrahl durchschlägt Wände, verbrennt Ziele & zerstört Deckung", "Solar beam pierces walls, burns targets & destroys cover"),
            new SubPair("Reißt Gebäude im Flug & beim Einschlag nieder; bildet 2.2s ein tödliches Gravitationsfeld", "Tears down buildings in flight & on impact; forms a deadly 2.2s gravity field"),
            new SubPair("Zwillings-Helixblitze: Chrono-Tempo-Boost & Zeit-Echo-Explosion alle 3 Treffer", "Twin helix bolts: Chrono speed boost & time-echo blast every 3 hits"),
            new SubPair("6 Prisma-Strahlen: 4x Abprall (+28% dmg/Abprall), Frost-Schock & Teilung am Hindernis", "6 prism beams: 4x bounce (+28% dmg/bounce), frost shock & obstacle split"),
            new SubPair("Hochspannungs-Blitz mit Kettenblitz auf bis zu 4 Gegner + Schock-Verlangsamung", "High-voltage bolt chaining to up to 4 enemies + shock slow"),
            new SubPair("Lenkbare Phönix-Flammenkugeln mit Brandfeldern & Lebens-/Schildraub", "Guided phoenix fireballs with burn fields & health/shield steal"),
            new SubPair("Phasen-Vorstoß, 160° Rundumschlag & 3 wanddurchdringende Mond-Sicheln mit Heilung", "Phase lunge, 160° cleave & 3 wall-piercing moon crescents with healing"),
            new SubPair("3.4m breiter Plasmakanon-Strahl: vernichtet ganze Gebäude & versengt Gegner hindurch", "3.4m plasma cannon beam: obliterates buildings & scorches enemies behind"),
            new SubPair("Durchschlagendes Sonnenrad: kehrt zum Träger zurück & gibt +4 Schild je Rückweg-Treffer", "Piercing solar disc: returns to wielder & grants +4 Shield per return hit"),
            new SubPair("Beschwört einen Himmelskometen über Wände auf das Ziel + 4 abprallende Splitter", "Summons a sky comet over walls onto the target + 4 bouncing shards"),
            new SubPair("360°-Schockwelle: löscht feindliche Kugeln/Raketen im Flug, +14 Schild & Tempo-Schub", "360° shockwave: deletes enemy bullets/rockets mid-air, +14 Shield & speed burst"),

            // Weapons & Heals
            new SubPair("Whisper .22 (Schallgedämpft)", "Whisper .22 (Silenced)"),
            new SubPair("Doppelläufige Schrotflinte", "Double-Barrel Shotgun"),
            new SubPair("Trommelschrotflinte (Auto)", "Drum Shotgun (Auto)"),
            new SubPair("Taktik-Schrotflinte", "Tactical Shotgun"),
            new SubPair("Drachenatem-Flinte", "Dragon's Breath Shotgun"),
            new SubPair("Schwere Schrotflinte", "Heavy Shotgun"),
            new SubPair("Slug-Schrotflinte", "Slug Shotgun"),
            new SubPair("Flak-Querschläger", "Flak Ricochet"),
            new SubPair("Querschläger .44", "Ricochet .44"),
            new SubPair("Helios Handkanone", "Helios Hand Cannon"),
            new SubPair("Blutegel MP-7", "Leech MP-7"),
            new SubPair("Volt-Autopistole", "Volt Auto-Pistol"),
            new SubPair("Frostbiss P90", "Frostbite P90"),
            new SubPair("Puls-Gewehr X-12", "Pulse Rifle X-12"),
            new SubPair("Inferno-Sturmgewehr", "Inferno Assault Rifle"),
            new SubPair("L86A2 Sturm-LMG", "L86A2 Assault LMG"),
            new SubPair("Donner-MG Mk.IV", "Thunder MG Mk.IV"),
            new SubPair("Sägeblatt-Werfer", "Sawblade Launcher"),
            new SubPair("Gauss-Karabiner", "Gauss Carbine"),
            new SubPair("Blutmond-Repetierer", "Bloodmoon Repeater"),
            new SubPair("Gletscher-DMR", "Glacier DMR"),
            new SubPair("Drachenzahn .50", "Dragonfang .50"),
            new SubPair("Streubomben-Werfer", "Cluster Launcher"),
            new SubPair("Napalm-Werfer", "Napalm Launcher"),
            new SubPair("Taktik-Katana", "Tactical Katana"),
            new SubPair("Kettensäge", "Chainsaw"),
            new SubPair("Schwarm-Werfer", "Swarm Launcher"),
            new SubPair("Frostnova-Werfer", "Frostnova Launcher"),
            new SubPair("Pyro-Flammenwerfer", "Pyro Flamethrower"),
            new SubPair("Plasmabrenner X9", "Plasma Burner X9"),
            new SubPair("Molotow-Cocktail", "Molotov Cocktail"),
            new SubPair("Cluster-Granate", "Cluster Grenade"),
            new SubPair("EMP-Granate", "EMP Grenade"),
            new SubPair("Klapp-Barriere", "Folding Barrier"),
            new SubPair("Stahl-Barrikade", "Steel Barricade"),
            new SubPair("Tesla-Spulen-Schild", "Tesla Coil Shield"),
            new SubPair("Kryo-Barriere", "Cryo Barrier"),
            new SubPair("Helios-Sonnenlanze", "Helios Sunlance"),
            new SubPair("Singularitäts-Kern", "Singularity Core"),
            new SubPair("Hydra-Prisma", "Hydra Prism"),
            new SubPair("Phönix-Schwinge", "Phoenix Wing"),
            new SubPair("Sonnenfinsternis-Klinge", "Eclipse Blade"),
            new SubPair("Koloss-Sonnenspalter", "Colossus Sunsplitter"),
            new SubPair("Sonnenkranz-Bumerang", "Suncrest Boomerang"),
            new SubPair("Astral-Kometenstab", "Astral Comet Staff"),
            new SubPair("Aegis-Sonnenpuls", "Aegis Sunpulse"),
            new SubPair("Mini-Schildkristall", "Mini Shield Crystal"),
            new SubPair("Großer Schildkristall", "Large Shield Crystal"),
            new SubPair("Kristall-Cluster", "Crystal Cluster"),
            new SubPair("Kristall-Kern", "Crystal Core"),
            new SubPair("Prisma-Kristall", "Prism Crystal"),
            new SubPair("Goldener Kelch", "Golden Chalice"),

            // Cosmetics (Colors, Accessories, KillFX, Trails, Dashes, Crosshairs, Tracers)
            new SubPair("Kobalt-Blau", "Cobalt Blue"), new SubPair("Smaragd-Grün", "Emerald Green"),
            new SubPair("Glut-Rot", "Ember Red"), new SubPair("Bernstein-Gold", "Amber Gold"),
            new SubPair("Amethyst-Lila", "Amethyst Purple"), new SubPair("Eis-Cyan", "Ice Cyan"),
            new SubPair("Obsidian-Weiß", "Obsidian White"), new SubPair("Gift-Grün", "Venom Green"),
            new SubPair("Kupfer-Bronze", "Copper Bronze"), new SubPair("Polar-Silber", "Polar Silver"),
            new SubPair("Blut-Karmin", "Blood Crimson"), new SubPair("Aurora-Türkis", "Aurora Turquoise"),
            new SubPair("Plasma-Violett", "Plasma Violet"), new SubPair("Phantom-Schwarz", "Phantom Black"),
            new SubPair("Nebel-Grau", "Mist Gray"), new SubPair("Rubin-Glanz", "Ruby Gleam"),
            new SubPair("Tiefsee-Azur", "Deepsea Azure"), new SubPair("Jade-Kaiser", "Jade Emperor"),
            new SubPair("Kirschblüte", "Cherry Blossom"), new SubPair("Säure-Lime", "Acid Lime"),
            new SubPair("Mitternacht-Blau", "Midnight Blue"), new SubPair("Titan-Chrom", "Titan Chrome"),
            new SubPair("Elektro-Mint", "Electro Mint"), new SubPair("Astral-Platin", "Astral Platinum"),
            new SubPair("Kosmisch-Violett", "Cosmic Violet"), new SubPair("Mythisch-Solar", "Mythic Solar"),
            new SubPair("Korallen-Glut", "Coral Ember"), new SubPair("Violett-Sturm", "Violet Storm"),
            new SubPair("Smaragd-Monarch", "Emerald Monarch"), new SubPair("Götter-Äther", "Divine Aether"),
            new SubPair("Hörner-Helm", "Horned Helm"), new SubPair("Kristall-Aura", "Crystal Aura"),
            new SubPair("Piraten-Kopftuch", "Pirate Bandana"), new SubPair("Ninja-Stirnband", "Ninja Headband"),
            new SubPair("Engel-Flügel", "Angel Wings"), new SubPair("Teufel-Hörner", "Devil Horns"),
            new SubPair("Laser-Visier", "Laser Visor"), new SubPair("Zylinder-Hut", "Top Hat"),
            new SubPair("Katzen-Ohren", "Cat Ears"), new SubPair("Samurai-Kamm", "Samurai Crest"),
            new SubPair("Sternen-Kranz", "Star Halo"), new SubPair("Energie-Kern", "Energy Core"),
            new SubPair("Schatten-Umhang", "Shadow Cloak"), new SubPair("Phönix-Flügel", "Phoenix Wings"),
            new SubPair("Cyber-Antennen", "Cyber Antennae"), new SubPair("Platin-Tiara", "Platinum Tiara"),
            new SubPair("Blitz-Kranz", "Lightning Halo"), new SubPair("Mecha-Visier", "Mecha Visor"),
            new SubPair("Dämonen-Flügel", "Demon Wings"), new SubPair("Runen-Zirkel", "Rune Circle"),
            new SubPair("Drachen-Hörner", "Dragon Horns"), new SubPair("Nova-Reaktor", "Nova Reactor"),
            new SubPair("Götter-Aura", "Divine Aura"), new SubPair("Taktik-Helm", "Tactical Helm"),
            new SubPair("Feuer-Kranz", "Fire Halo"), new SubPair("Kryo-Visier", "Cryo Visor"),
            new SubPair("Fuchs-Ohren", "Fox Ears"), new SubPair("Donner-Flügel", "Thunder Wings"),
            new SubPair("Pharao-Krone", "Pharaoh Crown"), new SubPair("Vampir-Kragen", "Vampire Collar"),
            new SubPair("Plasma-Heiligenschein", "Plasma Halo"), new SubPair("Orbital-Satelliten", "Orbital Satellites"),
            new SubPair("Mecha-Hörner", "Mecha Horns"), new SubPair("Smaragd-Flügel", "Emerald Wings"),
            new SubPair("Ritter-Helm", "Knight Helm"), new SubPair("Sonnen-Korona", "Solar Corona"),
            new SubPair("Blut-Katana-Kranz", "Blood Katana Halo"), new SubPair("Galaxie-Nebel", "Galaxy Nebula"),
            new SubPair("Seraphim-Flügel", "Seraphim Wings"), new SubPair("Kaiser-Krone", "Emperor Crown"),
            new SubPair("Apex-Singularität", "Apex Singularity"), new SubPair("Gold-Regen", "Gold Rain"),
            new SubPair("Goldmünzen", "Gold Coins"), new SubPair("Seelen-Flammen", "Soul Flames"),
            new SubPair("Feuerstoß", "Fire Burst"), new SubPair("Pixel-Konfetti", "Pixel Confetti"),
            new SubPair("Gift-Wolke", "Venom Cloud"), new SubPair("Säurenebel", "Acid Mist"),
            new SubPair("Glitch-Effekt", "Glitch Effect"), new SubPair("Blut-Vortex", "Blood Vortex"),
            new SubPair("Schwarzes Loch", "Black Hole"), new SubPair("Sternen-Supernova", "Star Supernova"),
            new SubPair("Standard-Staub", "Default Dust"), new SubPair("Feuer-Spur", "Fire Trail"),
            new SubPair("Eis-Kristalle", "Ice Crystals"), new SubPair("Gift-Tropfen", "Venom Drops"),
            new SubPair("Säuretropfen", "Acid Drops"), new SubPair("Sakura-Blüten", "Sakura Petals"),
            new SubPair("Kirschblüten", "Cherry Blossoms"), new SubPair("Schatten-Nebel", "Shadow Mist"),
            new SubPair("Blitz-Funken", "Lightning Sparks"), new SubPair("Lichtbögen", "Electric Arcs"),
            new SubPair("Pixel-Spur", "Pixel Trail"), new SubPair("Regenbogen-Prisma", "Rainbow Prism"),
            new SubPair("Standard-Impuls", "Default Impulse"), new SubPair("Phantom-Nachbild", "Phantom Afterimage"),
            new SubPair("Echo-Kreise", "Echo Rings"), new SubPair("Flammen-Jet", "Flame Jet"),
            new SubPair("Blitz-Warp", "Lightning Warp"), new SubPair("Frost-Gleiter", "Frost Glider"),
            new SubPair("Gold-Komet", "Gold Comet"), new SubPair("Blut-Schritt", "Blood Step"),
            new SubPair("Blut-Nachbild", "Blood Afterimage"), new SubPair("Cyber-Streifen", "Cyber Streaks"),
            new SubPair("Neon-Streifen", "Neon Streaks"), new SubPair("Smaragd-Warp", "Emerald Warp"),
            new SubPair("Kristall-Warp", "Crystal Warp"), new SubPair("Void-Riss", "Void Rift"),
            new SubPair("Portal-Riss", "Portal Rift"), new SubPair("Sternen-Warp", "Star Warp"),
            new SubPair("Standard-Taktik", "Default Tactical"), new SubPair("4 Balken + Punkt", "4 Bars + Dot"),
            new SubPair("Präzisions-Punkt", "Precision Dot"), new SubPair("Nur Punkt", "Dot Only"),
            new SubPair("Offenes Kreuz", "Open Cross"), new SubPair("Ohne Mittelpunkt", "No Center Dot"),
            new SubPair("Kreis-Visier", "Circle Sight"), new SubPair("Ring + Punkt", "Ring + Dot"),
            new SubPair("X-Jäger", "X-Hunter"), new SubPair("X-Kreuz", "X-Cross"),
            new SubPair("Neon-Viereck", "Neon Square"), new SubPair("Doppel-Ring", "Double Ring"),
            new SubPair("Dünnes Kreuz", "Thin Cross"), new SubPair("Apex-Visier", "Apex Sight"),
            new SubPair("Standard-Waffe", "Default Weapon"), new SubPair("Gift-Säure", "Venom Acid"),
            new SubPair("Neongrün", "Neon Green"), new SubPair("Eis-Weiß", "Ice White"),
            new SubPair("Eisweiß", "Ice White"), new SubPair("Schatten-Violett", "Shadow Violet"),
            new SubPair("Gold-Spur", "Gold Trail"),

            // Map POIs & World Labels
            new SubPair("Neo Kreisstadt", "Neo Circle City"), new SubPair("Zentral-Plaza", "Central Plaza"),
            new SubPair("Kristall-Metro", "Crystal Metro"), new SubPair("Basalt-Viertel", "Basalt District"),
            new SubPair("Mühlenbach", "Millbrook"), new SubPair("Eichenbrück", "Oakbridge"),
            new SubPair("Silbersee-Camp", "Silverlake Camp"), new SubPair("Lagerfeuer-Bucht", "Campfire Cove"),
            new SubPair("Flüsterwald", "Whisperwood"), new SubPair("Jäger-Dickicht", "Hunter's Thicket"),
            new SubPair("Eisenwall-Basis", "Ironwall Base"), new SubPair("Sektor-7 Bunker", "Sector-7 Bunker"),
            new SubPair("Taktik-Depot", "Tactical Depot"), new SubPair("Kraftwerk Süd", "South Power Plant"),
            new SubPair("Sonnen-Ruine", "Sun Ruins"), new SubPair("Stein-Zitadelle", "Stone Citadel"),
            new SubPair("Altes Heiligtum", "Ancient Sanctum"), new SubPair("Güterbahnhof", "Freight Yard"),
            new SubPair("Nord-Bahnhof", "North Station"), new SubPair("Bio-Labor", "Bio Lab"),
            new SubPair("Alpha-Forschung", "Alpha Research"), new SubPair("Cryo-Sektor", "Cryo Sector"),
            new SubPair("Tiefe Festung", "Deep Fortress"), new SubPair("Stahl-Bunker", "Steel Bunker"),
            new SubPair("Nord-Stützpunkt", "North Outpost"), new SubPair("Wachposten Ost", "East Watchpost"),
            new SubPair("Feld-Kommando", "Field Command"), new SubPair("Späher-Bastion", "Scout Bastion"),
            new SubPair("Saphir-Schacht", "Sapphire Shaft"), new SubPair("Tiefe Ader", "Deep Vein"),
            new SubPair("Quarz-Grube", "Quartz Pit"), new SubPair("Schatten-Basar", "Shadow Bazaar"),
            new SubPair("Händler-Halle", "Merchant Hall"), new SubPair("Reaktor Nord", "North Reactor"),
            new SubPair("Geothermie-Werk", "Geothermal Plant"), new SubPair("Metro-Knoten", "Metro Hub"),
            new SubPair("Alte U-Bahn", "Old Subway"), new SubPair("Schacht-Station", "Shaft Station"),
            new SubPair("Sporen-Kuppel", "Spore Dome"), new SubPair("Grün-Gewölbe", "Green Vault"),
            new SubPair("Flora-Sektor", "Flora Sector"), new SubPair("Rost-Zitadelle", "Rust Citadel"),
            new SubPair("Schrott-Bastion", "Scrap Bastion"), new SubPair("Eisen-Ring", "Iron Ring"),
            new SubPair("Großstadt-Zentrum", "Metropolis Center"), new SubPair("Kapitol-Sektor", "Capitol Sector"),
            new SubPair("Großstadt", "Metropolis"), new SubPair("Wildnis-Sektor", "Wilderness Sector"),
            new SubPair("NORD-GANG", "NORTH LANE"), new SubPair("SÜD-GANG", "SOUTH LANE"),
            new SubPair("NW-FLANKBASIS", "NW FLANK BASE"), new SubPair("SO-FLANKBASIS", "SE FLANK BASE"),
            new SubPair("SW-FLANKBASIS", "SW FLANK BASE"), new SubPair("NO-FLANKBASIS", "NE FLANK BASE"),
            new SubPair("NORD-BASTION", "NORTH BASTION"), new SubPair("SÜD-BASTION", "SOUTH BASTION"),
            new SubPair("OST-DEPOT", "EAST DEPOT"), new SubPair("WEST-WACHE", "WEST WATCH"),
            new SubPair("[UMKÄMPFT]", "[CONTESTED]"),

            // Teams, Categories, Common Phrases
            new SubPair("Team Blau", "Team Blue"), new SubPair("TEAM BLAU", "TEAM BLUE"),
            new SubPair("Team Rot", "Team Red"), new SubPair("TEAM ROT", "TEAM RED"),
            new SubPair("Team Grün", "Team Green"), new SubPair("TEAM GRÜN", "TEAM GREEN"),
            new SubPair("Team Gold", "Team Gold"), new SubPair("TEAM GOLD", "TEAM GOLD"),
            new SubPair("Zonenkontrolle (A / B / C) • Ziel:", "Zone Control (A / B / C) • Goal:"),
            new SubPair("Zonenkontrolle (A/B/C)", "Zone Control (A/B/C)"),
            new SubPair("Team Deathmatch", "Team Deathmatch"),
            new SubPair("Standard-Kiste", "Standard Crate"),
            new SubPair("Elite-Kiste", "Elite Crate"),
            new SubPair("Mythische Kiste", "Mythic Crate"),
            new SubPair("Dein Team", "Your Team"),
            new SubPair("Gegnerteam", "Enemy Team"),
            new SubPair("Leichte Bots", "Easy Bots"),
            new SubPair("Mittlere Bots", "Normal Bots"),
            new SubPair("Schwere Bots", "Hard Bots"),
            new SubPair("Gemischte Bots", "Mixed Bots"),
            new SubPair("Sturm bewegt sich", "Storm moving"),
            new SubPair("Nächste Zone", "Next Zone"),
            new SubPair("AM BODEN • Wiederbeleben:", "DOWNED • Revive:"),
            new SubPair("Wiederbeleben...", "Reviving..."),
            new SubPair("RANG-AUFSTIEG!", "RANK UP!"),
            new SubPair("WOCHEN-QUEST", "WEEKLY QUEST"),
            new SubPair("TAGES-QUEST", "DAILY QUEST"),
            new SubPair("INVENTAR & KILLSTREAKS", "INVENTORY & KILLSTREAKS"),
            new SubPair("INVENTAR & AUGMENTS", "INVENTORY & AUGMENTS"),
            new SubPair("MUNITIONSRESERVE", "AMMO RESERVE"),
            new SubPair("WAFFEN-DETAILS:", "WEAPON DETAILS:"),
            new SubPair("KRISTALL / HEAL:", "CRYSTAL / HEAL:"),
            new SubPair("AKTIVE AUGMENTS:", "ACTIVE AUGMENTS:"),
            new SubPair("• Relikt-Kraft:", "• Relic Power:"),
            new SubPair("• Spezial:", "• Special:"),
            new SubPair("• Energie:", "• Energy:"),
            new SubPair("/Einsatz)", "/Use)"),
            new SubPair("• Reichweite:", "• Range:"),
            new SubPair("• Magazin:", "• Mag:"),
            new SubPair("• Schaden:", "• Damage:"),
            new SubPair("• Streuung:", "• Spread:"),
            new SubPair("• Tempo dabei:", "• Move Speed:"),
            new SubPair("• Tempo:", "• Speed:"),
            new SubPair("• Schild:", "• Shield:"),
            new SubPair("• Anwendung:", "• Cast Time:"),
            new SubPair("• Leicht:", "• Light:"),
            new SubPair("• Mittel:", "• Medium:"),
            new SubPair("• Schwer:", "• Heavy:"),
            new SubPair("• Schrot:", "• Shells:"),
            new SubPair("• Explosiv:", "• Explosive:"),
            new SubPair("Aktive Waffe ablegen", "Drop active weapon"),
            new SubPair("Slot wechseln", "Switch slot"),
            new SubPair("Schließen", "Close"),
            new SubPair("Aufheben", "Pick Up"),
            new SubPair("Nachladen", "Reload"),
            new SubPair("Nachl.", "Reload"),
            new SubPair("Inventar", "Inventory"),
            new SubPair("Karte", "Map"),
            new SubPair("KARTE", "MAP"),
            new SubPair("Bereit", "Ready"),
            new SubPair("Deine Kills:", "Your Kills:"),
            new SubPair("SERIE:", "STREAK:"),
            new SubPair("ZONEN  •", "ZONES  •"),
            new SubPair("(TOT)", "(DEAD)"),
            new SubPair("Wette +", "Bet +"),
            new SubPair("Wette -", "Bet -"),
            new SubPair("inkl. +", "incl. +"),
            new SubPair("FARBE ", "COLOR "),
            new SubPair("ACCESSOIRE ", "ACCESSORY "),
            new SubPair("Accessoire", "Accessory"),
            new SubPair("LAUF-TRAIL ", "RUN TRAIL "),
            new SubPair("DASH-SPUR ", "DASH TRAIL "),
            new SubPair("FADENKREUZ ", "CROSSHAIR "),
            new SubPair("Fadenkreuz", "Crosshair"),
            new SubPair("SCHUSS-TRACER ", "SHOT TRACER "),
            new SubPair("Kreuz:", "Cross:"),
            new SubPair("Aktiv:", "Active:"),
            new SubPair("Spieler:", "Players:"),
            new SubPair("Ziel:", "Goal:"),
            new SubPair("Gratis", "Free"),
            new SubPair("Stufe ", "Tier "),
            new SubPair("St.", "T."),
            new SubPair(" Pkt", " Pts"),
            new SubPair("bis ", "to "),
            new SubPair("Schwarz-Weiß", "Monochrome"),
            new SubPair("Schiefer", "Slate"),
            new SubPair("Kupfer", "Copper"),
            new SubPair("Smaragd", "Emerald"),
            new SubPair("Saphir", "Sapphire"),
            new SubPair("Amethyst", "Amethyst"),
            new SubPair("Rubin", "Ruby"),
            new SubPair("Relikt", "Relic"),
            new SubPair("Holz", "Wood"),
            new SubPair("Eisen", "Iron"),
            new SubPair("Silber", "Silver"),
            new SubPair("Kristall", "Crystal"),
            new SubPair("Höllenstahl", "Hellsteel"),
            new SubPair("Gesegnete", "Blessed"),
            new SubPair("HOLZ", "WOOD"),
            new SubPair("EISEN", "IRON"),
            new SubPair("SILBER", "SILVER"),
            new SubPair("KRISTALL", "CRYSTAL"),
            new SubPair("HÖLLENSTAHL", "HELLSTEEL"),
            new SubPair("GESEGNETE", "BLESSED"),
            new SubPair("Gewöhnlich", "Common"),
            new SubPair("Ungewöhnlich", "Uncommon"),
            new SubPair("Selten", "Rare"),
            new SubPair("Episch", "Epic"),
            new SubPair("Mythisch", "Mythic"),
            new SubPair("Legendär", "Legendary"),
            new SubPair("Endlos-Royale", "Endless Royale"),
            new SubPair("FFA Endlos", "FFA Endless"),
            new SubPair("Gungame", "Gun Game"),
            new SubPair("Gegner", "Enemy"),
            new SubPair("Spieler", "Player"),
            new SubPair("Sturm", "Storm"),
            new SubPair("Luftschlag", "Airstrike"),
            new SubPair("Orbital-Karte", "Orbital Map"),
        };
    }
}
