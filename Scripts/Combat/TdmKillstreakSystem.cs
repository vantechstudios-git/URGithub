using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public struct TdmKillstreakDef
    {
        public TdmKillstreakType type;
        public int killsRequired;
        public string shortLabel;
        public string title;
        public string description;
        public Color accentColor;
    }

    public static class TdmKillstreakDatabase
    {
        public static readonly TdmKillstreakDef[] All = new TdmKillstreakDef[]
        {
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.ReconUav,
                killsRequired = 3,
                shortLabel = "UAV",
                title = "Aufklärungs-UAV",
                description = "Deckt 20s alle lebenden Gegner auf der Team-Minimap auf.",
                accentColor = new Color(0.28f, 0.86f, 1.00f)
            },
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.CarePackage,
                killsRequired = 5,
                shortLabel = "Paket",
                title = "Taktik-Care-Package",
                description = "Ruft direkt ein High-Tier Supply Drop Paket an deine Position.",
                accentColor = new Color(0.35f, 0.94f, 0.56f)
            },
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.MortarAirstrike,
                killsRequired = 7,
                shortLabel = "Luftschlag",
                title = "Mörser-Luftschlag",
                description = "Mörser-Bombardement auf ein Zielgebiet (10s).",
                accentColor = new Color(1.00f, 0.62f, 0.22f)
            },
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.CombatOverdrive,
                killsRequired = 9,
                shortLabel = "Overdrive",
                title = "Kampf-Overdrive",
                description = "100 HP, +50 Schild/OV, +20% Tempo & +22% Feuerrate (16s).",
                accentColor = new Color(0.84f, 0.44f, 1.00f)
            },
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.OrbitalStrike,
                killsRequired = 12,
                shortLabel = "Orbital",
                title = "Orbital-Schlag",
                description = "Bis zu 3 Einschläge auf der Karte wählen.",
                accentColor = new Color(1.00f, 0.26f, 0.34f)
            }
        };

        public static TdmKillstreakDef Get(TdmKillstreakType type)
        {
            int idx = Mathf.Clamp((int)type, 0, All.Length - 1);
            return All[idx];
        }
    }

    public static class TdmKillstreakExecutor
    {
        public static Vector2 FindNearbyCarePackageSpot(Vector2 origin)
        {
            var map = GameManager.Instance != null ? GameManager.Instance.MapGenerator : null;
            for (int attempt = 0; attempt < 14; attempt++)
            {
                float ang = (attempt / 14f) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                float dist = attempt < 7 ? 2.1f : 3.2f;
                Vector2 cand = origin + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                if (map != null && !map.IsInsidePlayableMap(cand, 2f)) continue;
                var hit = Physics2D.OverlapCircle(cand, 0.65f);
                if (hit == null || hit.isTrigger)
                    return cand;
            }
            return origin;
        }

        public static IEnumerator ExecuteBombardmentRoutine(CharacterEntity caller, Vector2 center, bool isOrbital, bool isVisualOnly)
        {
            if (isOrbital)
            {
                yield return ExecuteOrbitalTargetsRoutine(caller, new List<Vector2> { center }, isVisualOnly);
                yield break;
            }

            var gm = GameManager.Instance;
            Transform parent = gm != null ? gm.MatchRoot : null;

            const int strikeCount = 18;
            const float scatterRadius = 14.5f;
            const float blastRadius = 3.3f;
            const float warningLead = 1.00f;
            const float shellInterval = 0.54f; // 1.00s + 17 * 0.54s = 10.18s total airstrike duration
            const float maxDmg = 58f;
            Color beaconCol = new Color(1f, 0.48f, 0.16f, 0.85f);

            int safeTeam = caller != null ? caller.TeamId : -1;
            // Outer zone perimeter ring visible across the full 10s bombardment
            SpawnTelegraphRing(center, scatterRadius + 2.2f, warningLead + (strikeCount - 1) * shellInterval, new Color(1f, 0.48f, 0.16f, 0.45f), parent, emphasized: false, safeTeamId: safeTeam);
            SoundLibrary.PlaySpatial("shoot_launcher", center, 52f, 0.62f, 0.05f);

            // Generate widely spaced impact points across the 14.5m zone using golden-angle spiral + separation check
            var points = new List<Vector2>(strikeCount);
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            const float goldenAngle = 2.39996323f;
            for (int i = 0; i < strikeCount; i++)
            {
                Vector2 chosen = center;
                float bestMinDist = -1f;
                int tries = 10;
                for (int a = 0; a < tries; a++)
                {
                    float radialT = Mathf.Sqrt((i + 0.5f) / strikeCount);
                    float rad = Mathf.Lerp(2.4f, scatterRadius, Mathf.Clamp01(radialT + Random.Range(-0.16f, 0.16f)));
                    float ang = baseAngle + i * goldenAngle + Random.Range(-0.42f, 0.42f) + a * 0.65f;
                    Vector2 cand = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;

                    float minDist = float.MaxValue;
                    for (int p = 0; p < points.Count; p++)
                    {
                        float d = Vector2.Distance(cand, points[p]);
                        if (d < minDist) minDist = d;
                    }
                    // Prefer points well separated from recent & overall impacts
                    if (points.Count > 0 && Vector2.Distance(cand, points[points.Count - 1]) < 6.5f)
                        minDist *= 0.45f;

                    if (minDist > bestMinDist)
                    {
                        bestMinDist = minDist;
                        chosen = cand;
                    }
                    if (minDist >= 5.5f) break;
                }
                points.Add(chosen);
            }

            // Spawn each shell's telegraph ring 1.0s before its impact so warnings stay clean over 10s
            for (int i = 0; i < points.Count; i++)
            {
                float startDelay = i * shellInterval;
                SpawnTelegraphRing(points[i], blastRadius, warningLead, beaconCol, parent, emphasized: false, startDelay: startDelay, safeTeamId: safeTeam);
            }

            yield return new WaitForSeconds(warningLead);

            for (int i = 0; i < points.Count; i++)
            {
                if (gm == null || gm.State != GameState.Playing) yield break;

                DetonateStrikeShell(caller, points[i], blastRadius, maxDmg, isOrbital: false, isVisualOnly, parent);

                if (i < points.Count - 1)
                    yield return new WaitForSeconds(shellInterval);
            }
        }

        public static IEnumerator ExecuteOrbitalTargetsRoutine(CharacterEntity caller, List<Vector2> targets, bool isVisualOnly)
        {
            if (targets == null || targets.Count == 0) yield break;

            var gm = GameManager.Instance;
            Transform parent = gm != null ? gm.MatchRoot : null;

            const float warningLead = 1.15f;
            const float clusterStagger = 0.46f;
            const float subShellInterval = 0.11f;
            Color beaconCol = new Color(1f, 0.22f, 0.44f, 0.92f);

            var scheduled = new List<(Vector2 pos, float landTime, float radius, float dmg, bool isCenter)>();

            int orbSafeTeam = caller != null ? caller.TeamId : -1;
            int count = Mathf.Min(targets.Count, 3);
            for (int t = 0; t < count; t++)
            {
                Vector2 center = targets[t];
                float baseLand = warningLead + t * clusterStagger;

                // Outer cluster telegraph & audio cue
                SpawnTelegraphRing(center, 7.6f, warningLead + 0.55f, beaconCol, parent, emphasized: true, startDelay: t * 0.25f, safeTeamId: orbSafeTeam);
                SoundLibrary.PlaySpatial("shoot_laser", center, 54f, 0.76f, 0.05f);

                // Primary center mega laser strike
                scheduled.Add((center, baseLand, 5.6f, 115f, true));
                SpawnTelegraphRing(center, 5.6f, warningLead, beaconCol, parent, emphasized: true, startDelay: baseLand - warningLead, safeTeamId: orbSafeTeam);

                // 3 wide satellite orbital strikes around the chosen target
                float angOff = Random.Range(0f, Mathf.PI * 2f);
                for (int s = 0; s < 3; s++)
                {
                    float ang = angOff + s * (Mathf.PI * 2f / 3f) + Random.Range(-0.22f, 0.22f);
                    float dist = Random.Range(4.4f, 6.2f);
                    Vector2 satPos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                    float land = baseLand + (s + 1) * subShellInterval;
                    scheduled.Add((satPos, land, 3.9f, 74f, false));
                    SpawnTelegraphRing(satPos, 3.9f, warningLead, beaconCol, parent, emphasized: false, startDelay: land - warningLead, safeTeamId: orbSafeTeam);
                }
            }

            scheduled.Sort((a, b) => a.landTime.CompareTo(b.landTime));

            float elapsed = 0f;
            for (int i = 0; i < scheduled.Count; i++)
            {
                float wait = scheduled[i].landTime - elapsed;
                if (wait > 0.001f)
                {
                    yield return new WaitForSeconds(wait);
                    elapsed += wait;
                }

                if (gm == null || gm.State != GameState.Playing) yield break;

                var item = scheduled[i];
                DetonateStrikeShell(caller, item.pos, item.radius, item.dmg, isOrbital: true, isVisualOnly, parent);
            }
        }

        private static void DetonateStrikeShell(CharacterEntity caller, Vector2 pos, float radius, float maxDmg, bool isOrbital, bool isVisualOnly, Transform parent)
        {
            Color flashCol = isOrbital ? new Color(1f, 0.26f, 0.58f) : new Color(1f, 0.52f, 0.14f);
            SpawnStrikeExplosionVfx(pos, radius, flashCol, isOrbital, parent);
            SoundLibrary.PlaySpatial("explosion", pos, 48f, isOrbital ? 0.92f : 0.80f, 0.07f);
            GameManager.Instance?.NotifyGunfire(pos, 42f, caller);

            var lp = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
            if (lp != null)
            {
                float dLocal = Vector2.Distance(pos, lp.transform.position);
                if (dLocal < 30f)
                {
                    float shake = Mathf.Clamp01(1f - dLocal / 30f) * (isOrbital ? 0.58f : 0.44f);
                    lp.GetComponent<PlayerController>()?.AddCameraShake(shake);
                }
            }

            if (isVisualOnly) return;

            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null) continue;
                float dist = Vector2.Distance(pos, h.transform.position);
                float falloff = Mathf.Clamp01(1f - (dist / Mathf.Max(0.1f, radius)) * 0.55f);
                Vector2 pushDir = ((Vector2)h.transform.position - pos).normalized;
                if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.up;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive)
                {
                    // Killstreak strikes never damage teammates or the caller
                    if (ce == caller || (caller != null && caller.IsSameTeam(ce)))
                        continue;

                    float dmg = maxDmg * falloff;
                    bool blocked = ce.TryBlockIncomingAttack(pos, dmg, isExplosion: true, caller, isVisualOnly: false, out float bleedDmg);
                    if (!blocked || bleedDmg > 0.5f)
                    {
                        ce.TakeDamage(blocked ? bleedDmg : dmg, caller, pushDir * ((isOrbital ? 8.5f : 6.5f) * falloff * (blocked ? 0.45f : 1f)), isStormDamage: false);
                        if (!blocked && isOrbital && ce.IsAlive)
                            ce.ApplyBurn(10f, 3.0f, caller);
                    }
                }

                var shield = h.GetComponent<DeployableShield>();
                if (shield != null) shield.TakeDamage(maxDmg * 2.2f * falloff);

                var prop = h.GetComponent<DestructibleProp>();
                if (prop != null) prop.TakeDamage(maxDmg * 2.2f * falloff, isExplosive: true);
            }
        }

        private static void SpawnTelegraphRing(Vector2 pos, float radius, float duration, Color color, Transform parent, bool emphasized, float startDelay = 0f, int safeTeamId = -1)
        {
            GameObject go = new GameObject("StrikeWarningRing");
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var anim = go.AddComponent<KillstreakWarningRing>();
            anim.Init(radius, duration, color, emphasized, startDelay, safeTeamId);
        }

        private static void SpawnStrikeExplosionVfx(Vector2 pos, float radius, Color color, bool isOrbital, Transform parent)
        {
            GameObject scorch = new GameObject("StrikeScorch");
            if (parent != null) scorch.transform.SetParent(parent, true);
            scorch.transform.position = pos;
            var scorchSr = scorch.AddComponent<SpriteRenderer>();
            scorchSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            scorchSr.color = new Color(0.05f, 0.04f, 0.05f, 0.60f);
            scorchSr.sortingOrder = 2;
            scorch.transform.localScale = new Vector3(radius * 1.9f, radius * 1.9f, 1f);
            scorch.AddComponent<ExplosionScorchFade>().Init(6.5f);

            GameObject vfx = new GameObject("StrikeExplosionVFX");
            if (parent != null) vfx.transform.SetParent(parent, true);
            vfx.transform.position = pos;
            vfx.AddComponent<ExplosionVfxRunner>().Init(radius, color);

            Projectile.SpawnImpactSparks(pos, Vector2.up, color, isOrbital ? 14 : 10);
            EliminationRingAnim.Spawn(pos, color, 0.6f, radius * 2.0f, 0.34f);

            if (isOrbital)
            {
                // Brief vertical orbital laser pillar flash
                GameObject beam = new GameObject("OrbitalLaserBeam");
                if (parent != null) beam.transform.SetParent(parent, true);
                beam.transform.position = pos + new Vector2(0f, 6.5f);
                beam.transform.localScale = new Vector3(radius * 0.65f, 14f, 1f);
                var bSr = beam.AddComponent<SpriteRenderer>();
                bSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                bSr.color = new Color(1f, 0.45f, 0.85f, 0.82f);
                bSr.sortingOrder = 29;
                Object.Destroy(beam, 0.22f);
            }
        }
    }

    public class KillstreakWarningRing : MonoBehaviour
    {
        public static readonly List<KillstreakWarningRing> ActiveRings = new List<KillstreakWarningRing>(32);
        public float Radius => _targetDiameter * 0.5f;
        public int SafeTeamId { get; private set; } = -1;
        public bool IsImminent => _delayLeft <= 0.85f;

        private SpriteRenderer _outerSr;
        private SpriteRenderer _fillSr;
        private Transform _fillTf;
        private float _duration;
        private float _delayLeft;
        private float _age;
        private float _targetDiameter;
        private Color _color;
        private bool _emphasized;

        private void OnEnable()
        {
            if (!ActiveRings.Contains(this)) ActiveRings.Add(this);
        }

        private void OnDisable()
        {
            ActiveRings.Remove(this);
        }

        public void Init(float radius, float duration, Color color, bool emphasized, float startDelay = 0f, int safeTeamId = -1)
        {
            SafeTeamId = safeTeamId;
            _duration = Mathf.Max(0.15f, duration);
            _delayLeft = Mathf.Max(0f, startDelay);
            _targetDiameter = radius * 2f;
            _color = color;
            _emphasized = emphasized;

            _outerSr = gameObject.AddComponent<SpriteRenderer>();
            _outerSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            _outerSr.color = new Color(color.r, color.g, color.b, emphasized ? 0.92f : 0.78f);
            _outerSr.sortingOrder = 19;
            transform.localScale = new Vector3(_targetDiameter, _targetDiameter, 1f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(transform, false);
            _fillTf = fill.transform;
            _fillTf.localScale = Vector3.zero;
            _fillSr = fill.AddComponent<SpriteRenderer>();
            _fillSr.sprite = ProceduralAssetFactory.CircleSprite;
            _fillSr.color = new Color(color.r, color.g, color.b, 0.20f);
            _fillSr.sortingOrder = 18;

            if (_delayLeft > 0f)
            {
                _outerSr.enabled = false;
                _fillSr.enabled = false;
            }
        }

        private void Update()
        {
            if (_delayLeft > 0f)
            {
                _delayLeft -= Time.deltaTime;
                if (_delayLeft > 0f) return;
                if (_outerSr != null) _outerSr.enabled = true;
                if (_fillSr != null) _fillSr.enabled = true;
            }

            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _duration);
            if (_fillTf != null)
                _fillTf.localScale = new Vector3(t, t, 1f);
            if (_outerSr != null)
            {
                float pulse = (_emphasized ? 0.72f : 0.65f) + Mathf.Sin(Time.time * 18f) * 0.25f;
                _outerSr.color = new Color(_color.r, _color.g, _color.b, pulse * Mathf.Clamp01(_color.a + 0.2f));
            }
            if (_fillSr != null)
                _fillSr.color = new Color(_color.r, _color.g, _color.b, Mathf.Lerp(0.10f, 0.36f, t));
            if (_age >= _duration)
                Destroy(gameObject);
        }
    }
}
