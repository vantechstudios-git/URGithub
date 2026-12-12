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
                description = "6 schwere Mörsergranaten bombardieren den Zielbereich.",
                accentColor = new Color(1.00f, 0.62f, 0.22f)
            },
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.CombatOverdrive,
                killsRequired = 9,
                shortLabel = "Overdrive",
                title = "Kampf-Overdrive",
                description = "100 HP, +50 Schild & +50 OV sowie +20% Tempo & +22% Feuerrate (16s).",
                accentColor = new Color(0.84f, 0.44f, 1.00f)
            },
            new TdmKillstreakDef
            {
                type = TdmKillstreakType.OrbitalStrike,
                killsRequired = 12,
                shortLabel = "Orbital",
                title = "Orbital-Sturm",
                description = "Verheerender 10-fach Laser- & Explosionssturm über dem Zielgebiet.",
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
            var gm = GameManager.Instance;
            Transform parent = gm != null ? gm.MatchRoot : null;

            int strikeCount = isOrbital ? 10 : 6;
            float scatterRadius = isOrbital ? 6.6f : 4.8f;
            float warningLead = isOrbital ? 1.25f : 0.95f;
            Color beaconCol = isOrbital ? new Color(1f, 0.22f, 0.42f, 0.90f) : new Color(1f, 0.48f, 0.16f, 0.85f);

            // Initial outer target telegraph ring + targeting chime
            SpawnTelegraphRing(center, scatterRadius + 1.8f, warningLead + 0.55f, beaconCol, parent, isOrbital);
            SoundLibrary.PlaySpatial(isOrbital ? "shoot_laser" : "shoot_launcher", center, 44f, isOrbital ? 0.72f : 0.56f, 0.05f);

            // Deterministic staggered target offsets around target center
            var points = new List<Vector2>(strikeCount);
            if (isOrbital)
                points.Add(center);
            for (int i = points.Count; i < strikeCount; i++)
            {
                float ang = (i / (float)strikeCount) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
                float rad = Random.Range(1.2f, scatterRadius);
                points.Add(center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad);
            }

            // Spawn per-shell impact warning markers
            for (int i = 0; i < points.Count; i++)
            {
                bool isCenterOrbital = isOrbital && i == 0;
                float blastR = isCenterOrbital ? 5.2f : (isOrbital ? 4.0f : 3.3f);
                float shellDelay = warningLead + i * (isOrbital ? 0.16f : 0.19f);
                SpawnTelegraphRing(points[i], blastR, shellDelay, beaconCol, parent, isCenterOrbital);
            }

            yield return new WaitForSeconds(warningLead);

            for (int i = 0; i < points.Count; i++)
            {
                if (gm == null || gm.State != GameState.Playing) yield break;

                Vector2 hitPos = points[i];
                bool isCenterOrbital = isOrbital && i == 0;
                float radius = isCenterOrbital ? 5.2f : (isOrbital ? 4.0f : 3.3f);
                float maxDmg = isCenterOrbital ? 105f : (isOrbital ? 74f : 58f);

                DetonateStrikeShell(caller, hitPos, radius, maxDmg, isOrbital, isVisualOnly, parent);

                if (i < points.Count - 1)
                    yield return new WaitForSeconds(isOrbital ? 0.16f : 0.19f);
            }
        }

        private static void DetonateStrikeShell(CharacterEntity caller, Vector2 pos, float radius, float maxDmg, bool isOrbital, bool isVisualOnly, Transform parent)
        {
            Color flashCol = isOrbital ? new Color(1f, 0.26f, 0.58f) : new Color(1f, 0.52f, 0.14f);
            SpawnStrikeExplosionVfx(pos, radius, flashCol, isOrbital, parent);
            SoundLibrary.PlaySpatial("explosion", pos, 46f, isOrbital ? 0.92f : 0.80f, 0.07f);
            GameManager.Instance?.NotifyGunfire(pos, 42f, caller);

            var lp = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
            if (lp != null)
            {
                float dLocal = Vector2.Distance(pos, lp.transform.position);
                if (dLocal < 28f)
                {
                    float shake = Mathf.Clamp01(1f - dLocal / 28f) * (isOrbital ? 0.55f : 0.42f);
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
                    ce.TakeDamage(dmg, caller, pushDir * (isOrbital ? 8.5f : 6.5f) * falloff, isStormDamage: false);
                    if (isOrbital && ce.IsAlive)
                        ce.ApplyBurn(10f, 3.0f, caller);
                }

                var shield = h.GetComponent<DeployableShield>();
                if (shield != null) shield.TakeDamage(maxDmg * 2.2f * falloff);

                var prop = h.GetComponent<DestructibleProp>();
                if (prop != null) prop.TakeDamage(maxDmg * 2.2f * falloff, isExplosive: true);
            }
        }

        private static void SpawnTelegraphRing(Vector2 pos, float radius, float duration, Color color, Transform parent, bool emphasized)
        {
            GameObject go = new GameObject("StrikeWarningRing");
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var anim = go.AddComponent<KillstreakWarningRing>();
            anim.Init(radius, duration, color, emphasized);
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

            Projectile.SpawnImpactSparks(pos, Vector2.up, color, isOrbital ? 14 : 9);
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
        private SpriteRenderer _outerSr;
        private SpriteRenderer _fillSr;
        private Transform _fillTf;
        private float _duration;
        private float _age;
        private float _targetDiameter;
        private Color _color;

        public void Init(float radius, float duration, Color color, bool emphasized)
        {
            _duration = Mathf.Max(0.15f, duration);
            _targetDiameter = radius * 2f;
            _color = color;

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
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _duration);
            if (_fillTf != null)
                _fillTf.localScale = new Vector3(t, t, 1f);
            if (_outerSr != null)
            {
                float pulse = 0.65f + Mathf.Sin(Time.time * 18f) * 0.25f;
                _outerSr.color = new Color(_color.r, _color.g, _color.b, pulse);
            }
            if (_fillSr != null)
                _fillSr.color = new Color(_color.r, _color.g, _color.b, Mathf.Lerp(0.10f, 0.36f, t));
            if (_age >= _duration)
                Destroy(gameObject);
        }
    }
}
