using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    [Serializable]
    public class AudioOverrideEntry
    {
        public string key;
        public string description;
        public AudioClip overrideClip;
    }

    /// <summary>
    /// Holds optional AudioClip overrides for every sound key used in Simple Royale.
    /// Any slot left empty (null) automatically falls back to SoundLibrary's procedural audio.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioOverrideBank", menuName = "Simple Royale/Audio Override Bank")]
    public class AudioOverrideBank : ScriptableObject
    {
        public static readonly (string key, string desc)[] AllUsedKeys =
        {
            ("shoot_pistol", "Pistolen-Schuss"),
            ("shoot_silenced", "Schallgedämpfter Schuss"),
            ("shoot_smg", "SMG-Schuss"),
            ("shoot_ar", "Sturmgewehr-Schuss"),
            ("shoot_lmg", "LMG-Schuss"),
            ("shoot_minigun", "Minigun-Schuss"),
            ("shoot_shotgun", "Schrotflinten-Schuss"),
            ("shoot_sniper", "Scharfschützen- / DMR-Schuss"),
            ("shoot_launcher", "Granat- / Raketenwerfer"),
            ("shoot_flame", "Flammenwerfer"),
            ("shoot_tesla", "Tesla- / Kettenblitz-Schuss"),
            ("shoot_laser", "Laser- / Railgun-Schuss"),
            ("shoot_cryo", "Kryo- / Frost-Schuss"),
            ("shoot_relic_sunsniper", "Relikt: Helios-Sonnenlanze"),
            ("shoot_relic_blackhole", "Relikt: Singularitäts-Kern"),
            ("shoot_relic_chronoar", "Relikt: Chrono-Pulsar"),
            ("shoot_relic_hydraprism", "Relikt: Hydra-Prisma"),
            ("shoot_relic_tempest", "Relikt: Sturmkrone"),
            ("shoot_relic_phoenixlmg", "Relikt: Phönix-Schwinge"),
            ("shoot_relic_voidkatana", "Relikt: Sonnenfinsternis-Klinge"),
            ("shoot_relic_siegebeam", "Relikt: Koloss-Sonnenspalter"),
            ("shoot_relic_chakram", "Relikt: Sonnenkranz-Bumerang"),
            ("shoot_relic_meteor", "Relikt: Astral-Kometenstab (Ruf)"),
            ("relic_meteor_impact", "Relikt: Astral-Kometenstab (Einschlag)"),
            ("shoot_relic_nova", "Relikt: Aegis-Sonnenpuls"),
            ("melee_swing", "Nahkampf-Schwung"),
            ("melee_chainsaw", "Kettensäge"),
            ("throw_grenade", "Granate werfen"),
            ("place_shield", "Barriere / Schild platzieren"),
            ("explosion", "Explosion (Granate / Rakete)"),
            ("hit_flesh", "Treffer (Leben)"),
            ("hit_shield", "Treffer (Schild)"),
            ("shield_hit", "Taktik- / Signal-Ping (Drop & UI)"),
            ("shield_break", "Schild gebrochen"),
            ("shield_block_metal", "Einsatzschild / Stahlplatte Abpraller (Metall)"),
            ("glass_break", "Glas / Fenster / Kristallbruch"),
            ("wall_break", "Wand / Hindernis / Baum zerstört"),
            ("kill_confirm", "Kill-Bestätigung"),
            ("hurt_player", "Eigener Treffer erhalten"),
            ("reload_start", "Nachladen Start"),
            ("door_open", "Tür öffnen / schließen"),
            ("reload_finish", "Nachladen Fertig"),
            ("empty_click", "Leeres Magazin Klick"),
            ("chest_open", "Loot-Kiste öffnen"),
            ("crate_tick", "Kisten-Glücksrad Tick"),
            ("crate_win", "Kisten-Gewinn Fanfare"),
            ("weapon_upgrade", "Waffen-Werkbank Upgrade"),
            ("pickup", "Item / Waffe aufheben"),
            ("ammo_pickup", "Munition aufheben"),
            ("heal_finish", "Heilung / Kristall abgeschlossen"),
            ("victory", "Victory Royale Fanfare"),
            ("defeat", "Niederlage"),
            ("revive", "Teammate wiederbelebt"),
            ("downed", "Ausgeknockt (Downed)"),
            ("rank_up", "Ranked Rang-Aufstieg"),
            ("footstep", "Sprint-Schritt"),
            ("drop_fall", "Fall-Wind vor der Landung"),
            ("drop_land", "Landung im Höhlenschacht"),
            ("music_lobby", "Lobby- & Schießstand-Musik"),
            ("music_match", "Normale Match-Musik"),
            ("music_match_phase4", "Match-Musik ab Zone Phase 4"),
            ("music_combat", "Kampf-Musik (Combat)"),
            ("music_near_death", "Near-Death-Musik (Sehr wenig Leben)")
        };

        public List<AudioOverrideEntry> entries = new List<AudioOverrideEntry>();

        private static AudioOverrideBank _instance;
        private Dictionary<string, AudioClip> _lookup;

        public static AudioOverrideBank Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<AudioOverrideBank>("AudioOverrideBank");
                return _instance;
            }
        }

        public void SyncAllKeys()
        {
            var existing = new Dictionary<string, AudioOverrideEntry>();
            foreach (var e in entries)
            {
                if (e != null && !string.IsNullOrEmpty(e.key) && !existing.ContainsKey(e.key))
                    existing[e.key] = e;
            }

            var synced = new List<AudioOverrideEntry>(AllUsedKeys.Length);
            foreach (var (key, desc) in AllUsedKeys)
            {
                if (existing.TryGetValue(key, out var found))
                {
                    found.description = desc;
                    synced.Add(found);
                }
                else
                {
                    synced.Add(new AudioOverrideEntry { key = key, description = desc, overrideClip = null });
                }
            }
            entries = synced;
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            _lookup = new Dictionary<string, AudioClip>(entries.Count);
            foreach (var e in entries)
            {
                if (e != null && !string.IsNullOrEmpty(e.key) && e.overrideClip != null)
                    _lookup[e.key] = e.overrideClip;
            }
        }

        public AudioClip GetOverride(string key)
        {
            if (_lookup == null) RebuildLookup();
            return _lookup.TryGetValue(key, out var clip) ? clip : null;
        }
    }
}
