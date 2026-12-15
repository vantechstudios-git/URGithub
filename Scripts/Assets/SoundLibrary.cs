using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Procedural Sound Library with automatic custom-asset override support.
    ///
    /// SO TAUSCHT DU SOUNDS SPÄTER AUS:
    /// Lege einfach eine .wav / .ogg / .mp3 Datei unter
    /// "Assets/Resources/Audio/<SoundKey>.wav" ab (z.B. Assets/Resources/Audio/shoot_ar.wav).
    /// Wenn dort ein AudioClip existiert, wird automatisch dein eigener Sound statt des
    /// prozeduralen Sounds geladen!
    ///
    /// Unterstützte Sound-Keys:
    /// shoot_pistol, shoot_silenced, shoot_smg, shoot_ar, shoot_shotgun, shoot_sniper,
    /// shoot_lmg, shoot_minigun, shoot_launcher, melee_swing, throw_grenade, place_shield,
    /// explosion, hit_flesh, hit_shield, shield_break, kill_confirm, hurt_player,
    /// reload_start, reload_finish, empty_click, chest_open, pickup, ammo_pickup,
    /// heal_finish, victory, defeat
    /// </summary>
    public class SoundLibrary : MonoBehaviour
    {
        private static SoundLibrary _runner;
        private static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        private static readonly HashSet<string> _customWeaponSoundKeys = new HashSet<string>();
        private static readonly Dictionary<string, float> _spatialLastPlayTime = new Dictionary<string, float>();
        private static readonly List<AudioSource> _playerPool = new List<AudioSource>();
        private static readonly List<AudioSource> _spatialPool = new List<AudioSource>();
        private static int _playerCursor;
        private static int _spatialCursor;
        private const int PlayerPoolSize = 14;
        private const int SpatialPoolSize = 24;

        private static void EnsureRunner()
        {
            if (_runner != null) return;

            if (FindFirstObjectByType<AudioListener>(FindObjectsInactive.Exclude) == null)
            {
                Camera cam = Camera.main;
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
            }
            AudioListener.pause = false;
            if (AudioListener.volume < 0.05f) AudioListener.volume = 1f;

#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.audioMasterMute)
            {
                Debug.LogWarning("[Circle Royale] Unity Editor 'Mute Audio' ist aktiv! Klicke im Game-Fenster oben auf das Lautsprecher-Symbol, um Waffensounds zu hören.");
            }
#endif

            GameObject go = new GameObject("CircleRoyale_SoundPool");
            DontDestroyOnLoad(go);
            if (FindFirstObjectByType<AudioListener>(FindObjectsInactive.Exclude) == null)
                go.AddComponent<AudioListener>();

            _runner = go.AddComponent<SoundLibrary>();
            _playerPool.Clear();
            _spatialPool.Clear();

            for (int i = 0; i < PlayerPoolSize; i++)
                _playerPool.Add(CreatePooledSource(go, priority: 0));

            for (int i = 0; i < SpatialPoolSize; i++)
                _spatialPool.Add(CreatePooledSource(go, priority: 160));
        }

        private static AudioSource CreatePooledSource(GameObject host, int priority)
        {
            var src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 1f;
            src.priority = priority;
            src.bypassEffects = true;
            src.bypassListenerEffects = true;
            src.bypassReverbZones = true;
            return src;
        }

        public static void Play2D(string key, float volume = 0.85f, float pitchJitter = 0.04f)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsLobbyDemo) return;
            AudioClip clip = GetClip(key);
            if (clip == null) return;
            if (_customWeaponSoundKeys.Contains(key)) volume *= 0.75f;
            EnsureRunner();
            PlayFromPool(_playerPool, ref _playerCursor, clip, volume, 1f + Random.Range(-pitchJitter, pitchJitter), allowSteal: true);
        }

        /// <summary>
        /// Plays 2D UI/Lobby feedback (case opening, shop, gambling) even while the Lobby background demo is muted.
        /// </summary>
        public static void PlayUi(string key, float volume = 0.85f, float pitchJitter = 0.04f)
        {
            AudioClip clip = GetClip(key);
            if (clip == null) return;
            EnsureRunner();
            PlayFromPool(_playerPool, ref _playerCursor, clip, volume, 1f + Random.Range(-pitchJitter, pitchJitter), allowSteal: true);
        }

        public static void PlaySpatial(string key, Vector2 worldPos, float maxDistance = 38f, float volume = 0.72f, float pitchJitter = 0.05f)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsLobbyDemo) return;
            Vector2 listenerPos = Vector2.zero;
            var gm = GameManager.Instance;
            if (gm != null && gm.LocalPlayer != null && gm.LocalPlayer.IsAlive)
                listenerPos = gm.LocalPlayer.transform.position;
            else if (gm != null && gm.SpectateTarget != null && gm.SpectateTarget.IsAlive)
                listenerPos = gm.SpectateTarget.transform.position;
            else if (Camera.main != null)
                listenerPos = Camera.main.transform.position;

            float dist = Vector2.Distance(listenerPos, worldPos);
            if (dist >= maxDistance) return;

            float linear = 1f - Mathf.Clamp01(dist / maxDistance);
            float atten = linear * linear * (0.35f + 0.65f * linear);
            float finalVol = volume * atten;
            if (finalVol <= 0.015f) return;

            // Rate-limit identical spatial sound keys so 49 bots never flood Unity's 32 real audio voices
            if (_spatialLastPlayTime.TryGetValue(key, out float lastT) && Time.unscaledTime - lastT < 0.035f)
                return;
            _spatialLastPlayTime[key] = Time.unscaledTime;

            AudioClip clip = GetClip(key);
            if (clip == null) return;
            if (_customWeaponSoundKeys.Contains(key)) finalVol *= 0.75f;
            EnsureRunner();
            PlayFromPool(_spatialPool, ref _spatialCursor, clip, finalVol, 1f + Random.Range(-pitchJitter, pitchJitter), allowSteal: false);
        }

        private static void PlayFromPool(List<AudioSource> pool, ref int cursor, AudioClip clip, float volume, float pitch, bool allowSteal)
        {
            if (pool.Count == 0 || clip == null) return;

            AudioSource chosen = null;
            for (int i = 0; i < pool.Count; i++)
            {
                int idx = (cursor + i) % pool.Count;
                AudioSource candidate = pool[idx];
                if (candidate != null && !candidate.isPlaying)
                {
                    chosen = candidate;
                    cursor = (idx + 1) % pool.Count;
                    break;
                }
            }

            if (chosen == null)
            {
                if (!allowSteal)
                {
                    // Replace only if an active spatial sound is noticeably quieter than the new one
                    float quietestVol = volume;
                    for (int i = 0; i < pool.Count; i++)
                    {
                        if (pool[i] != null && pool[i].volume < quietestVol)
                        {
                            quietestVol = pool[i].volume;
                            chosen = pool[i];
                        }
                    }
                    if (chosen == null) return;
                }
                else
                {
                    chosen = pool[cursor];
                    cursor = (cursor + 1) % pool.Count;
                }
            }

            if (chosen == null) return;
            chosen.Stop();
            chosen.clip = clip;
            chosen.volume = Mathf.Clamp01(volume);
            chosen.pitch = Mathf.Clamp(pitch, 0.5f, 1.5f);
            chosen.Play();
        }

        public static string GetWeaponSoundKey(WeaponDefinition def)
        {
            if (def == null) return "shoot_pistol";
            if (def.isRelic)
            {
                return def.id switch
                {
                    "relic_sunsniper" => "shoot_relic_sunsniper",
                    "relic_blackhole" => "shoot_relic_blackhole",
                    "relic_chronoar" => "shoot_relic_chronoar",
                    "relic_hydraprism" => "shoot_relic_hydraprism",
                    "relic_tempest" => "shoot_relic_tempest",
                    "relic_phoenixlmg" => "shoot_relic_phoenixlmg",
                    "relic_voidkatana" => "shoot_relic_voidkatana",
                    "relic_siegebeam" => "shoot_relic_siegebeam",
                    "relic_chakram" => "shoot_relic_chakram",
                    "relic_meteor" => "shoot_relic_meteor",
                    "relic_nova" => "shoot_relic_nova",
                    _ => "shoot_laser"
                };
            }
            if (def.category == WeaponCategory.Flamethrower) return "shoot_flame";
            if (def.category == WeaponCategory.Placeable) return "place_shield";
            if (def.category == WeaponCategory.HandShield) return "melee_swing";
            if (def.category == WeaponCategory.Grenade) return "throw_grenade";
            if (def.category == WeaponCategory.Melee) return def.id == "melee_chainsaw" ? "melee_chainsaw" : "melee_swing";

            if (def.specialEffect == WeaponSpecialEffect.ChainLightning) return "shoot_tesla";
            if (def.specialEffect == WeaponSpecialEffect.PiercingLaser) return "shoot_laser";
            if (def.specialEffect == WeaponSpecialEffect.FrostSlow && def.category != WeaponCategory.RocketLauncher) return "shoot_cryo";

            if (def.category == WeaponCategory.Pistol && def.noiseRadius < 12f) return "shoot_silenced";
            return def.category switch
            {
                WeaponCategory.Pistol => "shoot_pistol",
                WeaponCategory.HeavyPistol => "shoot_sniper",
                WeaponCategory.AutoPistol => "shoot_smg",
                WeaponCategory.SMG => "shoot_smg",
                WeaponCategory.AssaultRifle => "shoot_ar",
                WeaponCategory.SingleShotRifle => "shoot_ar",
                WeaponCategory.LMG => "shoot_lmg",
                WeaponCategory.Minigun => "shoot_minigun",
                WeaponCategory.DMR => "shoot_sniper",
                WeaponCategory.SniperRifle => "shoot_sniper",
                WeaponCategory.Shotgun => "shoot_shotgun",
                WeaponCategory.GrenadeLauncher => "shoot_launcher",
                WeaponCategory.RocketLauncher => "shoot_launcher",
                _ => "shoot_pistol"
            };
        }

        public static void ClearCache()
        {
            _cache.Clear();
            _customWeaponSoundKeys.Clear();
        }

        private static bool _prewarmed;
        public static void PrewarmAll()
        {
            if (_prewarmed) return;
            _prewarmed = true;
            EnsureRunner();
            foreach (var (key, _) in AudioOverrideBank.AllUsedKeys)
            {
                if (!key.StartsWith("music_"))
                    GetClip(key);
            }
        }

        public static AudioClip GetClip(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            // 1. Check AudioOverrideBank Inspector asset, then Resources/Audio/<key>
            AudioClip bankClip = AudioOverrideBank.Instance != null ? AudioOverrideBank.Instance.GetOverride(key) : null;
            if (bankClip != null)
            {
                _cache[key] = bankClip;
                if (key.StartsWith("shoot_")) _customWeaponSoundKeys.Add(key);
                return bankClip;
            }

            AudioClip custom = Resources.Load<AudioClip>($"Audio/{key}");
            if (custom != null)
            {
                _cache[key] = custom;
                if (key.StartsWith("shoot_")) _customWeaponSoundKeys.Add(key);
                return custom;
            }

            // 2. Synthesize procedural fallback
            AudioClip proc = key switch
            {
                "shoot_pistol" or "shoot_light" => CreateRealisticGunshot(key, 0.17f, 260f, 82f, 0.78f, 0.54f, 0.24f, 0.86f),
                "shoot_silenced" => CreateRealisticGunshot(key, 0.095f, 380f, 150f, 0.42f, 0.30f, 0.06f, 0.66f),
                "shoot_smg" => CreateRealisticGunshot(key, 0.13f, 290f, 95f, 0.82f, 0.60f, 0.18f, 0.80f),
                "shoot_ar" => CreateRealisticGunshot(key, 0.25f, 210f, 58f, 0.88f, 0.68f, 0.32f, 0.90f),
                "shoot_lmg" => CreateRealisticGunshot(key, 0.27f, 175f, 48f, 0.92f, 0.75f, 0.36f, 0.94f),
                "shoot_minigun" => CreateRealisticGunshot(key, 0.12f, 240f, 76f, 0.76f, 0.68f, 0.16f, 0.74f),
                "shoot_shotgun" => CreateRealisticGunshot(key, 0.35f, 145f, 34f, 0.96f, 0.88f, 0.44f, 0.98f),
                "shoot_sniper" or "shoot_heavy" => CreateRealisticGunshot(key, 0.48f, 185f, 36f, 1.00f, 0.78f, 0.58f, 1.00f),
                "shoot_launcher" => CreateRealisticGunshot(key, 0.32f, 125f, 42f, 0.44f, 0.58f, 0.30f, 0.92f),
                "shoot_flame" => CreateFlameWhoosh(key, 0.14f, 0.68f),
                "shoot_tesla" => CreateTeslaZap(key, 0.16f, 0.80f),
                "shoot_laser" => CreateLaserPulse(key, 0.24f, 0.88f),
                "shoot_cryo" => CreateCryoBurst(key, 0.16f, 0.76f),
                "shoot_relic_sunsniper" => CreateRelicSunSniper(key, 0.44f, 0.96f),
                "shoot_relic_blackhole" => CreateRelicSingularityLaunch(key, 0.48f, 0.96f),
                "shoot_relic_chronoar" => CreateRelicChronoPulse(key, 0.15f, 0.86f),
                "shoot_relic_hydraprism" => CreateRelicHydraPrism(key, 0.36f, 0.96f),
                "shoot_relic_tempest" => CreateRelicTempestThunder(key, 0.30f, 0.94f),
                "shoot_relic_phoenixlmg" => CreateRelicPhoenixRoar(key, 0.18f, 0.84f),
                "shoot_relic_voidkatana" => CreateRelicVoidSlash(key, 0.26f, 0.90f),
                "shoot_relic_siegebeam" => CreateRelicSiegeBeam(key, 0.58f, 1.00f),
                "shoot_relic_chakram" => CreateRelicChakramSpin(key, 0.28f, 0.88f),
                "shoot_relic_meteor" => CreateRelicMeteorCall(key, 0.38f, 0.88f),
                "relic_meteor_impact" => CreateRelicMeteorImpact(key, 0.62f, 0.98f),
                "shoot_relic_nova" => CreateRelicAegisNova(key, 0.42f, 0.96f),
                "melee_swing" => CreateWhoosh(key, 0.11f, 520f, 200f, 0.36f),
                "melee_chainsaw" => CreateChainsawBuzz(key, 0.11f, 0.46f),
                "throw_grenade" => CreateWhoosh(key, 0.10f, 680f, 320f, 0.30f),
                "place_shield" => CreateMetalClank(key, 0.16f, 280f, 180f, 0.50f),
                "explosion" => CreateExplosion(key, 0.52f, 0.85f),
                "hit_flesh" or "hitmarker" => CreateHitTick(key, 0.055f, 1380f, 0.38f),
                "hit_shield" or "shield_hit" => CreateShieldPing(key, 0.075f, 1780f, 2200f, 0.40f),
                "shield_block_metal" => CreateMetallicShieldBang(key, 0.28f, 0.92f),
                "shield_break" => CreateShieldBreak(key, 0.24f, 0.54f),
                "glass_break" => CreateShieldBreak(key, 0.21f, 0.50f),
                "wall_break" => CreateRealisticGunshot(key, 0.24f, 105f, 34f, 0.70f, 0.76f, 0.16f, 0.68f),
                "kill_confirm" => CreateRichChime(key, 0.22f, 880f, 1318.5f, 0.46f),
                "hurt_player" => CreateRealisticGunshot(key, 0.12f, 145f, 55f, 0.20f, 0.22f, 0.0f, 0.52f),
                "reload_start" => CreateMetalClank(key, 0.07f, 640f, 420f, 0.34f),
                "door_open" => CreateMetalClank(key, 0.11f, 320f, 190f, 0.38f),
                "reload_finish" => CreateRichChime(key, 0.13f, 520f, 880f, 0.38f),
                "empty_click" => CreateMetalClank(key, 0.04f, 1250f, 900f, 0.28f),
                "chest_open" => CreateArpeggio(key, 0.44f, new[] { 440f, 554.37f, 659.25f, 880f }, 0.36f, warmChord: true),
                "crate_tick" => CreateHitTick(key, 0.024f, 1520f, 0.28f),
                "crate_win" => CreateArpeggio(key, 0.62f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.46f, warmChord: true),
                "weapon_upgrade" => CreateArpeggio(key, 0.34f, new[] { 440f, 587.33f, 880f, 1174.66f }, 0.44f, warmChord: true),
                "pickup" => CreateRichChime(key, 0.12f, 640f, 960f, 0.32f),
                "ammo_pickup" => CreateRichChime(key, 0.09f, 920f, 1220f, 0.26f),
                "drop_fall" => CreateDropFallWhoosh(key, 0.78f, 0.62f),
                "drop_land" => CreateDropLandThump(key, 0.28f, 0.74f),
                "heal_finish" or "heal" => CreateArpeggio(key, 0.42f, new[] { 392f, 493.88f, 587.33f, 783.99f }, 0.34f, warmChord: true),
                "victory" => CreateVictoryFanfare(key, 1.55f, 0.62f),
                "defeat" => CreateArpeggio(key, 0.72f, new[] { 329.63f, 293.66f, 220f }, 0.36f, warmChord: false),
                "revive" => CreateArpeggio(key, 0.44f, new[] { 440f, 554.37f, 659.25f, 880f }, 0.38f, warmChord: true),
                "downed" => CreateArpeggio(key, 0.38f, new[] { 260f, 195f, 145f }, 0.38f, warmChord: false),
                "rank_up" => CreateVictoryFanfare(key, 1.05f, 0.48f),
                "footstep" => CreateHitTick(key, 0.035f, 180f, 0.15f),
                _ => CreateHitTick(key, 0.06f, 520f, 0.22f)
            };

            _cache[key] = proc;
            return proc;
        }

        private static AudioClip CreateRealisticGunshot(
            string name, float dur, float punchStartHz, float punchEndHz,
            float crackStrength, float noiseCutoff, float echoAmount, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] dry = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());

            float bodyPhase = 0f;
            float crackPhase = 0f;
            float lp = 0f;
            float hpPrev = 0f;

            for (int i = 0; i < n; i++)
            {
                float timeSec = i / (float)sr;
                float t = (float)i / n;

                // 1. Ultra-fast supersonic crack / firing-pin transient (first ~10 ms)
                float crackEnv = Mathf.Exp(-timeSec * 240f);
                float crackHz = Mathf.Lerp(2600f, 520f, Mathf.Clamp01(timeSec * 110f));
                crackPhase += 2f * Mathf.PI * crackHz / sr;
                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hpNoise = rawNoise - hpPrev * 0.82f;
                hpPrev = rawNoise;
                float crack = (Mathf.Sin(crackPhase) * 0.45f + hpNoise * 0.75f) * crackEnv * crackStrength;

                // 2. Low-mid chest punch (first ~70 ms)
                float punchEnv = Mathf.Exp(-timeSec * 28f);
                float bodyHz = Mathf.Lerp(punchStartHz, punchEndHz, Mathf.Clamp01(timeSec * 24f));
                bodyPhase += 2f * Mathf.PI * bodyHz / sr;
                float punch = (Mathf.Sin(bodyPhase) * 0.78f + Mathf.Sin(bodyPhase * 2.02f) * 0.22f) * punchEnv;

                // 3. Propellant blast + decaying tail
                lp = Mathf.Lerp(lp, rawNoise, noiseCutoff);
                float tailEnv = Mathf.Pow(1f - t, 2.35f) * Mathf.Exp(-timeSec * 6.5f);
                float blast = lp * tailEnv * 1.10f;

                // Soft-clip saturation for realistic punch without harsh digital clipping
                float mixed = (crack + punch * 0.92f + blast) * 1.85f;
                dry[i] = (float)System.Math.Tanh(mixed);
            }

            float[] output = dry;
            // 4. Outdoor early-reflection tail for spatial depth
            if (echoAmount > 0.01f)
            {
                int d1 = Mathf.RoundToInt(0.019f * sr);
                int d2 = Mathf.RoundToInt(0.043f * sr);
                int d3 = Mathf.RoundToInt(0.079f * sr);
                float[] wet = (float[])dry.Clone();
                for (int i = 0; i < n; i++)
                {
                    float e = 0f;
                    if (i >= d1) e += dry[i - d1] * 0.34f;
                    if (i >= d2) e += dry[i - d2] * 0.22f;
                    if (i >= d3) e += dry[i - d3] * 0.12f;
                    wet[i] = dry[i] + e * echoAmount;
                }
                output = wet;
            }

            // Peak-normalize to target gain so shots cut cleanly through speakers
            float peak = 0.001f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Abs(output[i]);
                if (a > peak) peak = a;
            }
            float norm = Mathf.Clamp(gain * 0.95f / peak, 0f, 1.4f);
            for (int i = 0; i < n; i++)
                output[i] = Mathf.Clamp(output[i] * norm, -0.98f, 0.98f);

            return BuildClip(name, output, sr);
        }

        private static AudioClip CreateFlameWhoosh(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Sin(t * Mathf.PI) * 0.85f + 0.15f * (1f - t);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, raw, 0.08f);
                lp2 = Mathf.Lerp(lp2, raw, 0.34f);
                float crackle = Mathf.Abs(raw) > 0.94f ? raw * 0.45f : 0f;
                data[i] = Mathf.Clamp((lp1 * 0.85f + lp2 * 0.35f + crackle) * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateTeslaZap(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 1.9f);
                float freq = Mathf.Lerp(950f, 220f, t) + Mathf.Sin(t * 70f) * 180f;
                phase += 2f * Mathf.PI * freq / sr;
                float buzz = Mathf.Sign(Mathf.Sin(phase)) * 0.55f;
                float spark = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
                data[i] = Mathf.Clamp((buzz + spark) * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateLaserPulse(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            float phase = 0f;
            float subPhase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Exp(-t * 4.2f);
                float freq = Mathf.Lerp(2400f, 160f, Mathf.Pow(t, 0.55f));
                phase += 2f * Mathf.PI * freq / sr;
                subPhase += 2f * Mathf.PI * Mathf.Lerp(210f, 65f, t) / sr;
                float sig = Mathf.Sin(phase) * 0.65f + Mathf.Sin(subPhase) * 0.55f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sig * 1.4f) * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateCryoBurst(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float hpPrev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 2.2f);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = raw - hpPrev * 0.85f;
                hpPrev = raw;
                float chime = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2900f, 1450f, t) * (i / (float)sr)) * 0.45f;
                data[i] = Mathf.Clamp((hp * 0.65f + chime) * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateExplosion(string name, float dur, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float subEnv = Mathf.Pow(1f - t, 1.6f);
                float freq = Mathf.Lerp(115f, 32f, t);
                phase += 2f * Mathf.PI * freq / sr;
                float sub = Mathf.Sin(phase) * subEnv;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.14f);
                float rumble = lp * Mathf.Pow(1f - t, 1.25f);
                data[i] = Mathf.Clamp((sub * 0.55f + rumble * 0.75f) * gain, -0.98f, 0.98f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateWhoosh(string name, float dur, float f1, float f2, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Sin(t * Mathf.PI);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.22f);
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(f1, f2, t) * (i / (float)sr));
                data[i] = (lp * 0.7f + tone * 0.3f) * env * gain;
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateChainsawBuzz(string name, float dur, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Sin(Mathf.Min(1f, t * 4f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 0.55f);
                float freq = 108f + Mathf.Sin(t * 28f) * 18f;
                phase += freq / sr;
                if (phase >= 1f) phase -= 1f;
                float saw = phase * 2f - 1f;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.42f);
                data[i] = Mathf.Clamp((saw * 0.62f + lp * 0.48f) * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateMetalClank(string name, float dur, float f1, float f2, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 2.8f);
                float s = i / (float)sr;
                float sig = Mathf.Sin(2f * Mathf.PI * f1 * s) * 0.6f + Mathf.Sin(2f * Mathf.PI * f2 * 1.41f * s) * 0.4f;
                data[i] = sig * env * gain;
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateHitTick(string name, float dur, float freq, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 2.5f);
                float s = i / (float)sr;
                float sig = Mathf.Sin(2f * Mathf.PI * freq * s) + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 1.5f * s);
                data[i] = sig * env * gain;
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateShieldPing(string name, float dur, float f1, float f2, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 2.0f);
                float s = i / (float)sr;
                float sig = Mathf.Sin(2f * Mathf.PI * f1 * s) * 0.55f + Mathf.Sin(2f * Mathf.PI * f2 * s) * 0.45f;
                data[i] = sig * env * gain;
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateMetallicShieldBang(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float hpPrev = 0f;
            float thumpPh = 0f;

            for (int i = 0; i < n; i++)
            {
                float s = i / (float)sr;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hpNoise = raw - hpPrev * 0.78f;
                hpPrev = raw;

                // Sharp initial bullet-on-steel impact crack
                float crack = hpNoise * Mathf.Exp(-s * 145f) * 1.15f;

                // Heavy dull steel plate punch
                float thumpHz = Mathf.Lerp(290f, 92f, Mathf.Clamp01(s * 26f));
                thumpPh += 2f * Mathf.PI * thumpHz / sr;
                float body = Mathf.Sin(thumpPh) * Mathf.Exp(-s * 34f) * 0.95f;

                // Inharmonic metallic armor resonance (bell modes of hardened steel)
                float ring = (Mathf.Sin(2f * Mathf.PI * 620f * s) * 0.52f
                            + Mathf.Sin(2f * Mathf.PI * 1145f * s) * 0.42f
                            + Mathf.Sin(2f * Mathf.PI * 1790f * s) * 0.28f
                            + Mathf.Sin(2f * Mathf.PI * 2680f * s) * 0.16f) * Mathf.Exp(-s * 18.5f);

                data[i] = crack + body + ring;
            }

            NormalizeAndTanh(data, 1.75f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateShieldBreak(string name, float dur, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 1.8f);
                float s = i / (float)sr;
                float crystal = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2100f, 650f, t) * s);
                float crackle = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (crystal * 0.55f + crackle * 0.45f) * env * gain;
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRichChime(string name, float dur, float f1, float f2, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float s = i / (float)sr;
                float freq = t < 0.42f ? f1 : f2;
                float env = Mathf.Clamp01(t * 24f) * Mathf.Pow(1f - t, 1.35f);
                float bell = Mathf.Sin(2f * Mathf.PI * freq * s) * 0.68f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2.0f * s) * 0.22f
                           + Mathf.Sin(2f * Mathf.PI * freq * 3.0f * s) * 0.10f;
                data[i] = Mathf.Clamp(bell * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateArpeggio(string name, float dur, float[] notes, float gain, bool warmChord = true)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float s = i / (float)sr;
                int idx = Mathf.Clamp(Mathf.FloorToInt(t * notes.Length), 0, notes.Length - 1);
                float localT = (t * notes.Length) - idx;
                float noteEnv = Mathf.Clamp01(localT * 10f) * Mathf.Pow(1f - Mathf.Clamp01(localT) * 0.55f, 1.1f) * (1f - t * 0.32f);
                float f = notes[idx];
                float sig = Mathf.Sin(2f * Mathf.PI * f * s) * 0.65f
                          + Mathf.Sin(2f * Mathf.PI * f * 2.0f * s) * (warmChord ? 0.22f : 0.12f)
                          + Mathf.Sin(2f * Mathf.PI * f * 0.5f * s) * (warmChord ? 0.25f : 0.18f);
                if (warmChord && idx > 0)
                {
                    float prevF = notes[idx - 1];
                    sig += Mathf.Sin(2f * Mathf.PI * prevF * s) * 0.20f * Mathf.Exp(-localT * 3.5f);
                }
                data[i] = Mathf.Clamp(sig * noteEnv * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateVictoryFanfare(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            // Celebratory brass-bell progression: C5 -> E5 -> G5 -> C6 sustained triumph chord
            float[] stepFreqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float[] stepStarts = { 0.00f, 0.14f, 0.28f, 0.44f };

            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float tNorm = (float)i / n;
                float mix = 0f;

                // Warm sub bass pad (C3 -> G2 -> C3)
                float bassHz = tSec < 0.28f ? 130.81f : (tSec < 0.44f ? 196.00f : 130.81f);
                float bassEnv = Mathf.Clamp01(tSec * 14f) * Mathf.Pow(1f - tNorm, 1.15f);
                mix += (Mathf.Sin(2f * Mathf.PI * bassHz * tSec) * 0.7f + Mathf.Sin(2f * Mathf.PI * bassHz * 2f * tSec) * 0.3f) * bassEnv * 0.32f;

                // Layered fanfare notes with chorus detune & bell shimmer
                for (int k = 0; k < stepFreqs.Length; k++)
                {
                    if (tSec < stepStarts[k]) continue;
                    float age = tSec - stepStarts[k];
                    bool isFinal = k == stepFreqs.Length - 1;
                    float decayRate = isFinal ? 1.65f : 5.2f;
                    float nEnv = Mathf.Clamp01(age * 45f) * Mathf.Exp(-age * decayRate);
                    float f = stepFreqs[k];

                    float brass = Mathf.Sin(2f * Mathf.PI * f * tSec) * 0.50f
                                + Mathf.Sin(2f * Mathf.PI * f * 1.004f * tSec) * 0.22f
                                + Mathf.Sin(2f * Mathf.PI * f * 2.0f * tSec) * 0.24f
                                + Mathf.Sin(2f * Mathf.PI * f * 3.0f * tSec) * 0.10f * Mathf.Exp(-age * 4f);
                    mix += brass * nEnv * (isFinal ? 0.48f : 0.30f);
                }

                // Shimmering fifth & octave swell on the final sustained chord
                if (tSec >= 0.44f)
                {
                    float chordAge = tSec - 0.44f;
                    float chordEnv = Mathf.Clamp01(chordAge * 12f) * Mathf.Exp(-chordAge * 1.8f);
                    mix += (Mathf.Sin(2f * Mathf.PI * 659.25f * tSec) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * 783.99f * tSec) * 0.24f
                          + Mathf.Sin(2f * Mathf.PI * 1567.98f * tSec) * 0.10f) * chordEnv;
                }

                data[i] = Mathf.Clamp((float)System.Math.Tanh(mix * 1.35f) * gain, -0.96f, 0.96f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateDropFallWhoosh(string name, float dur, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            float lp1 = 0f, lp2 = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float s = i / (float)sr;
                float env = Mathf.Clamp01(t * 5f) * Mathf.Pow(1f - t * 0.78f, 0.7f);
                float noise = (Mathf.PerlinNoise(s * 55f, 1.3f) * 2f - 1f) * 0.7f + (Mathf.Sin(s * 1700f) * 0.15f);
                float alpha = Mathf.Lerp(0.18f, 0.055f, t);
                lp1 += (noise - lp1) * alpha;
                lp2 += (lp1 - lp2) * (alpha * 1.15f);

                float whistleHz = Mathf.Lerp(680f, 210f, t * t);
                phase += (2f * Mathf.PI * whistleHz) / sr;
                float ropeZip = Mathf.Sin(phase) * 0.22f * Mathf.Sin(t * Mathf.PI);

                data[i] = Mathf.Clamp((lp2 * 1.45f + ropeZip) * env * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateDropLandThump(string name, float dur, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            float lp = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float s = i / (float)sr;
                float bodyHz = Mathf.Lerp(145f, 42f, Mathf.Clamp01(t * 2.2f));
                phase += (2f * Mathf.PI * bodyHz) / sr;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 9.5f);

                float gravel = (Mathf.PerlinNoise(s * 180f, 4.7f) * 2f - 1f);
                lp += (gravel - lp) * 0.24f;
                float crunch = (gravel - lp * 0.4f) * Mathf.Exp(-t * 14f) * 0.55f;

                float sig = thump * 0.85f + crunch;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sig * 1.3f) * gain, -0.95f, 0.95f);
            }
            return BuildClip(name, data, sr);
        }

        private static void NormalizeAndTanh(float[] data, float drive, float gain)
        {
            float peak = 0.001f;
            for (int i = 0; i < data.Length; i++)
            {
                float s = (float)System.Math.Tanh(data[i] * drive);
                data[i] = s;
                float a = Mathf.Abs(s);
                if (a > peak) peak = a;
            }
            float norm = Mathf.Clamp(gain * 0.96f / peak, 0f, 1.45f);
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.Clamp(data[i] * norm, -0.98f, 0.98f);
        }

        private static AudioClip CreateRelicSunSniper(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float beamPh = 0f, subPh = 0f, chimePh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.42f);

                float subHz = Mathf.Lerp(150f, 38f, Mathf.Pow(t, 0.45f));
                subPh += 2f * Mathf.PI * subHz / sr;
                float sub = Mathf.Sin(subPh) * Mathf.Exp(-tSec * 12f) * 1.15f;

                float beamHz = Mathf.Lerp(2800f, 360f, Mathf.Pow(t, 0.35f));
                beamPh += 2f * Mathf.PI * beamHz / sr;
                float beam = (Mathf.Sin(beamPh) * 0.6f + Mathf.Sin(beamPh * 1.5f) * 0.35f) * Mathf.Exp(-tSec * 6.5f);

                chimePh += 2f * Mathf.PI * 1046.5f / sr;
                float solarBell = (Mathf.Sin(chimePh) * 0.55f + Mathf.Sin(chimePh * 2f) * 0.25f) * Mathf.Exp(-tSec * 4.8f) * 0.45f;
                float crack = lp * Mathf.Exp(-tSec * 22f) * 0.9f;
                data[i] = sub + beam + solarBell + crack;
            }
            NormalizeAndTanh(data, 1.65f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicSingularityLaunch(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float subPh = 0f, modPh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.14f);

                // Warped gravitational bass drop
                float wub = Mathf.Sin(tSec * 36f) * 14f;
                float subHz = Mathf.Lerp(118f, 32f, Mathf.Pow(t, 0.55f)) + wub;
                subPh += 2f * Mathf.PI * Mathf.Max(24f, subHz) / sr;
                modPh += 2f * Mathf.PI * Mathf.Lerp(420f, 95f, t) / sr;
                float voidCore = Mathf.Sin(subPh + Mathf.Sin(modPh) * 0.85f) * Mathf.Exp(-tSec * 4.5f);
                float whoosh = lp * Mathf.Sin(Mathf.Clamp01(t * 2.2f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.2f) * 0.85f;
                float implosion = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 780f, t) * tSec) * Mathf.Clamp01(t * 4f) * Mathf.Pow(1f - t, 1.8f) * 0.38f;
                data[i] = voidCore * 1.15f + whoosh + implosion;
            }
            NormalizeAndTanh(data, 1.70f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicChronoPulse(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float env = Mathf.Exp(-tSec * 22f);
                float f = t < 0.35f ? Mathf.Lerp(1650f, 880f, t / 0.35f) : Mathf.Lerp(880f, 320f, (t - 0.35f) / 0.65f);
                p1 += 2f * Mathf.PI * f / sr;
                p2 += 2f * Mathf.PI * Mathf.Lerp(220f, 72f, t) / sr;
                float tick = Mathf.Sin(p1 + Mathf.Sin(p1 * 2.5f) * 0.5f) * 0.68f;
                float punch = Mathf.Sin(p2) * Mathf.Exp(-tSec * 30f) * 0.90f;
                data[i] = (tick + punch) * env;
            }
            NormalizeAndTanh(data, 1.55f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicHydraPrism(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float subPh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.55f);

                subPh += 2f * Mathf.PI * Mathf.Lerp(155f, 34f, Mathf.Clamp01(t * 2.8f)) / sr;
                float boom = Mathf.Sin(subPh) * Mathf.Exp(-tSec * 16f) * 1.25f;
                float scatter = lp * Mathf.Pow(1f - t, 1.9f) * 1.05f;
                float prism = (Mathf.Sin(2f * Mathf.PI * 980f * tSec) * 0.34f
                             + Mathf.Sin(2f * Mathf.PI * 1470f * tSec) * 0.28f
                             + Mathf.Sin(2f * Mathf.PI * 2210f * tSec) * 0.20f) * Mathf.Exp(-tSec * 11f);
                data[i] = boom + scatter + prism;
            }
            NormalizeAndTanh(data, 1.85f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicTempestThunder(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float arcPh = 0f, bassPh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.35f);

                float arcHz = Mathf.Lerp(1700f, 240f, Mathf.Pow(t, 0.5f)) + Mathf.Sin(tSec * 140f) * 260f;
                arcPh += 2f * Mathf.PI * arcHz / sr;
                bassPh += 2f * Mathf.PI * Mathf.Lerp(140f, 38f, t) / sr;
                float crackle = Mathf.Sign(Mathf.Sin(arcPh)) * 0.45f * Mathf.Exp(-tSec * 9f);
                float thunder = (Mathf.Sin(bassPh) * 0.8f + lp * 0.9f) * Mathf.Exp(-tSec * 6.5f);
                data[i] = crackle + thunder;
            }
            NormalizeAndTanh(data, 1.75f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicPhoenixRoar(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp1 = 0f, ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, raw, 0.24f);
                ph += 2f * Mathf.PI * Mathf.Lerp(260f, 75f, t) / sr;
                float punch = Mathf.Sin(ph) * Mathf.Exp(-tSec * 19f) * 0.90f;
                float flare = (lp1 + (Mathf.Abs(raw) > 0.92f ? raw * 0.4f : 0f)) * Mathf.Pow(1f - t, 1.3f) * 0.85f;
                data[i] = punch + flare;
            }
            NormalizeAndTanh(data, 1.60f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicVoidSlash(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float ringPh = 0f, whooshLp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                whooshLp = Mathf.Lerp(whooshLp, raw, 0.28f);

                float env = Mathf.Clamp01(t * 22f) * Mathf.Exp(-tSec * 8.5f);
                ringPh += 2f * Mathf.PI * Mathf.Lerp(2150f, 680f, Mathf.Pow(t, 0.45f)) / sr;
                float blade = (Mathf.Sin(ringPh) * 0.65f + Mathf.Sin(ringPh * 1.48f) * 0.35f) * env;
                float slash = whooshLp * Mathf.Sin(Mathf.Clamp01(t * 1.4f) * Mathf.PI) * 0.85f;
                float bass = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 52f, t) * tSec) * Mathf.Exp(-tSec * 15f) * 0.70f;
                data[i] = blade + slash + bass;
            }
            NormalizeAndTanh(data, 1.60f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicSiegeBeam(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float subPh = 0f, beamPh = 0f, sawPh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.32f);

                // Monumental colossus sub impact
                float subHz = Mathf.Lerp(105f, 28f, Mathf.Pow(t, 0.42f));
                subPh += 2f * Mathf.PI * subHz / sr;
                float sub = Mathf.Sin(subPh) * Mathf.Exp(-tSec * 5.2f) * 1.35f;

                // Wide roaring plasma sweep
                float beamHz = Mathf.Lerp(1450f, 190f, Mathf.Pow(t, 0.50f));
                beamPh += 2f * Mathf.PI * beamHz / sr;
                sawPh += 145f / sr;
                if (sawPh >= 1f) sawPh -= 1f;
                float saw = (sawPh * 2f - 1f) * 0.42f;
                float plasma = (Mathf.Sin(beamPh) * 0.65f + saw) * Mathf.Exp(-tSec * 3.8f);

                // Structural disintegration crackle
                float blast = lp * Mathf.Exp(-tSec * 4.5f) * 0.95f;
                data[i] = sub + plasma + blast;
            }
            NormalizeAndTanh(data, 1.95f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicChakramSpin(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.36f);

                float whirLfo = 0.65f + 0.35f * Mathf.Sin(tSec * 92f);
                float freq = Mathf.Lerp(920f, 440f, t);
                ph += 2f * Mathf.PI * freq / sr;
                float bladeHum = (Mathf.Sin(ph) * 0.6f + Mathf.Sin(ph * 2.01f) * 0.32f) * whirLfo * Mathf.Pow(1f - t, 1.15f);
                float airSlice = lp * whirLfo * Mathf.Pow(1f - t, 1.4f) * 0.55f;
                float snap = Mathf.Sin(2f * Mathf.PI * 1760f * tSec) * Mathf.Exp(-tSec * 28f) * 0.48f;
                data[i] = bladeHum + airSlice + snap;
            }
            NormalizeAndTanh(data, 1.55f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicMeteorCall(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            float whistlePh = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float chime = (Mathf.Sin(2f * Mathf.PI * 880f * tSec) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1318.5f * tSec) * 0.35f) * Mathf.Exp(-tSec * 9f);
                float descentHz = Mathf.Lerp(980f, 210f, t * t);
                whistlePh += 2f * Mathf.PI * descentHz / sr;
                float whistle = Mathf.Sin(whistlePh) * Mathf.Sin(t * Mathf.PI) * 0.65f;
                data[i] = chime + whistle;
            }
            NormalizeAndTanh(data, 1.45f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicMeteorImpact(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float subPh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.22f);

                subPh += 2f * Mathf.PI * Mathf.Lerp(112f, 26f, Mathf.Pow(t, 0.45f)) / sr;
                float sub = Mathf.Sin(subPh) * Mathf.Exp(-tSec * 4.5f) * 1.35f;
                float rumble = lp * Mathf.Pow(1f - t, 1.25f) * 1.05f;
                float shards = (Mathf.Sin(2f * Mathf.PI * 1380f * tSec) + Mathf.Sin(2f * Mathf.PI * 1940f * tSec)) * Mathf.Exp(-tSec * 12f) * 0.28f;
                data[i] = sub + rumble + shards;
            }
            NormalizeAndTanh(data, 1.90f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip CreateRelicAegisNova(string name, float dur, float gain)
        {
            int sr = 44100;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            float sweepPh = 0f, subPh = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.30f);

                subPh += 2f * Mathf.PI * Mathf.Lerp(130f, 36f, t) / sr;
                sweepPh += 2f * Mathf.PI * Mathf.Lerp(320f, 1180f, Mathf.Pow(t, 0.45f)) / sr;
                float domeBoom = Mathf.Sin(subPh) * Mathf.Exp(-tSec * 7.5f) * 1.10f;
                float pulseRing = (Mathf.Sin(sweepPh) * 0.55f + Mathf.Sin(sweepPh * 1.5f) * 0.28f) * Mathf.Exp(-tSec * 5.5f);
                float wind = lp * Mathf.Sin(Mathf.Clamp01(t * 1.3f) * Mathf.PI) * 0.72f;
                data[i] = domeBoom + pulseRing + wind;
            }
            NormalizeAndTanh(data, 1.70f, gain);
            return BuildClip(name, data, sr);
        }

        private static AudioClip BuildClip(string name, float[] data, int sampleRate)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
