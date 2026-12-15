using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public static class RelicWeaponSystem
    {
        private static Material _lineMat;

        private static Material GetLineMaterial()
        {
            if (_lineMat != null) return _lineMat;
            Shader sh = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                ?? Shader.Find("UI/Default");
            _lineMat = new Material(sh);
            return _lineMat;
        }

        public static bool IsCustomRelicHandled(string weaponId)
        {
            return weaponId == "relic_siegebeam"
                || weaponId == "relic_chakram"
                || weaponId == "relic_meteor"
                || weaponId == "relic_nova";
        }

        public static bool TryExecuteRelic(
            CharacterEntity owner,
            WeaponDefinition def,
            ItemSlot slot,
            ItemRarity rarity,
            Vector2 muzzlePos,
            Vector2 aimDir,
            bool isVisualOnly,
            float dmgMult,
            float structMult,
            float kbMult,
            bool notifyBots = false)
        {
            if (owner == null || def == null || !IsCustomRelicHandled(def.id))
                return false;

            Vector2 dir = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : Vector2.right;
            float baseDmg = isVisualOnly ? 0f : def.baseDamage * dmgMult;
            float effStructMult = def.structureDamageMultiplier * structMult;
            float effKb = def.knockbackForce * kbMult;
            Vector2 broadcastPos = muzzlePos;

            switch (def.id)
            {
                case "relic_siegebeam":
                    ExecuteSiegeBeam(owner, def, muzzlePos, dir, baseDmg, effStructMult, effKb, isVisualOnly);
                    break;

                case "relic_chakram":
                    ExecuteChakram(owner, def, muzzlePos, dir, baseDmg, effStructMult, effKb, isVisualOnly);
                    break;

                case "relic_meteor":
                {
                    Vector2 targetPos = isVisualOnly
                        ? muzzlePos
                        : ResolveMeteorTargetPos(owner, def, dir);
                    broadcastPos = targetPos;
                    ExecuteMeteorStrike(owner, def, targetPos, baseDmg, effStructMult, effKb, isVisualOnly);
                    break;
                }

                case "relic_nova":
                    broadcastPos = owner.transform.position;
                    ExecuteAegisNova(owner, def, owner.transform.position, baseDmg, effStructMult, effKb, isVisualOnly);
                    break;
            }

            // Audio
            string sndKey = SoundLibrary.GetWeaponSoundKey(def);
            if (!isVisualOnly && owner.IsHumanPlayer)
            {
                SoundLibrary.Play2D(sndKey, 0.92f, 0.04f);
                float shake = def.id == "relic_siegebeam" ? 0.36f : (def.id == "relic_nova" ? 0.24f : 0.14f);
                owner.GetComponent<PlayerController>()?.AddCameraShake(shake);
                GameManager.Instance?.UI?.TriggerCrosshairRecoil(def);
            }
            else
            {
                float maxDist = Mathf.Clamp(def.noiseRadius * 0.95f, 22f, 40f);
                SoundLibrary.PlaySpatial(sndKey, broadcastPos, maxDist, 0.72f, 0.05f);
            }

            if (!isVisualOnly)
            {
                GameManager.Instance?.NotifyGunfire(owner.transform.position, def.noiseRadius, owner);
#if UNITY_RELAY_ENABLED
                if (RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                    NetworkSessionManager.Instance.Role != NetSessionRole.Offline &&
                    GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                {
                    if (NetworkSessionManager.Instance.Role == NetSessionRole.Client && owner.IsHumanPlayer)
                        RelayMatchSync.Instance.SendClientFire(owner.CombatantIndex, def.id, (int)rarity, broadcastPos, dir);
                    else if (NetworkSessionManager.Instance.Role == NetSessionRole.Host)
                        RelayMatchSync.Instance.BroadcastHostShotVfx(owner.CombatantIndex, def.id, (int)rarity, broadcastPos, dir);
                }
#endif
                owner.ConsumeRelicEnergyPublic(def, slot);
            }
            else
            {
                if (notifyBots)
                    GameManager.Instance?.NotifyGunfire(owner.transform.position, def.noiseRadius, owner);
                else
                    GameManager.Instance?.NotifyRemoteGunfirePing(owner.transform.position, def.noiseRadius, owner);
            }

            return true;
        }

        private static Vector2 ResolveMeteorTargetPos(CharacterEntity owner, WeaponDefinition def, Vector2 dir)
        {
            Vector2 origin = owner.transform.position;
            var pc = owner.GetComponent<PlayerController>();
            if (pc != null)
                return pc.GetAimWorldTarget(def.range);

            float d = Mathf.Clamp(owner.DesiredAimDistance, 4.5f, def.range);
            return origin + dir * d;
        }

        // ─────────────────────────────────────────────────────────────────────────────
        // 1. KOLOSS-SONNENSPALTER (relic_siegebeam): 3.4m wide building-vaporizing beam
        // ─────────────────────────────────────────────────────────────────────────────
        private static void ExecuteSiegeBeam(
            CharacterEntity owner,
            WeaponDefinition def,
            Vector2 origin,
            Vector2 dir,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly)
        {
            const float beamWidth = 3.4f;
            float range = Mathf.Max(14f, def.range);

            SpawnSiegeBeamVfx(origin, dir, range, beamWidth);

            if (isVisualOnly) return;

            bool isClient = NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;

            Vector2 boxCenter = origin + dir * (range * 0.5f);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, new Vector2(range, beamWidth), angleDeg);

            var seenObjects = new HashSet<GameObject>();
            float structDmg = dmg * structMult;

            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null || h.gameObject == owner.gameObject || h.isTrigger) continue;
                if (!seenObjects.Add(h.gameObject)) continue;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && !owner.IsSameTeam(ce))
                {
#if UNITY_RELAY_ENABLED
                    if (isClient && owner.IsHumanPlayer && RelayMatchSync.Instance != null)
                    {
                        RelayMatchSync.Instance.ReportClientHitServerRpc(
                            owner.CombatantIndex, ce.CombatantIndex, origin, dir,
                            LagCompensationSystem.GetSyncTime(), dmg, range + 1.5f,
                            knockback, (byte)WeaponSpecialEffect.Burn, 9f, isExplosion: false);
                        bool visBlocked = ce.TryBlockIncomingAttack(origin, dmg, false, owner, isVisualOnly: true, out _);
                        if (!visBlocked)
                        {
                            owner.RecordHumanDamageDealt(dmg);
                            bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                            SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                            GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                            FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(dmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                            Projectile.SpawnImpactSparks(ce.transform.position, -dir, new Color(1f, 0.74f, 0.16f), 6);
                        }
                    }
                    else
#endif
                    if (!isClient)
                    {
                        bool blocked = ce.TryBlockIncomingAttack(origin, dmg, false, owner, isVisualOnly: false, out float bleedDmg);
                        if (!blocked || bleedDmg > 0.5f)
                        {
                            ce.TakeDamage(blocked ? bleedDmg : dmg, owner, dir * (knockback * (blocked ? 0.45f : 1f)), isStormDamage: false, isDotTick: false, isFireDamage: !blocked);
                            if (!blocked)
                                ce.ApplyBurn(9f, 2.5f, owner);
                        }
                        if (!blocked)
                            Projectile.SpawnImpactSparks(ce.transform.position, -dir, new Color(1f, 0.74f, 0.16f), 6);
                    }
                    continue;
                }

                var shield = h.GetComponent<DeployableShield>();
                if (shield != null)
                {
                    shield.TakeDamage(structDmg);
                    Projectile.SpawnImpactSparks(h.transform.position, -dir, new Color(0.84f, 0.36f, 1f), 5);
                    continue;
                }

                var prop = h.GetComponent<DestructibleProp>();
                if (prop != null)
                {
                    prop.TakeDamage(structDmg, fromNetwork: false, isExplosive: true, attacker: owner);
                    Projectile.SpawnImpactSparks(h.transform.position, -dir, new Color(1f, 0.62f, 0.14f), 5);
                }
            }
        }

        private static void SpawnSiegeBeamVfx(Vector2 origin, Vector2 dir, float length, float width)
        {
            GameObject go = new GameObject("ColossusSiegeBeam");
            var anim = go.AddComponent<SiegeBeamVfxRunner>();
            anim.Init(origin, origin + dir * length, width, GetLineMaterial());

            // Shockwave rings along beam corridor
            for (float d = 1.5f; d < length; d += 5.2f)
            {
                Vector2 p = origin + dir * d;
                EliminationRingAnim.Spawn(p, new Color(1.0f, 0.62f, 0.14f, 0.85f), 0.55f, width * 0.95f, 0.30f);
            }

            // Streaming embers across the wide beam corridor
            for (int i = 0; i < 20; i++)
            {
                float d = Random.Range(0.4f, length);
                Vector2 perp = new Vector2(-dir.y, dir.x);
                Vector2 p = origin + dir * d + perp * Random.Range(-width * 0.45f, width * 0.45f);
                Color col = i % 3 == 0 ? new Color(0.76f, 0.30f, 1.0f) : new Color(1.0f, 0.82f, 0.22f);
                var fx = QuickParticle.Rent(p, Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg),
                    new Vector3(0.9f, 0.42f, 1f), ProceduralAssetFactory.SparkSprite, col, 27);
                fx.velocity = dir * Random.Range(8f, 18f) + perp * Random.Range(-3f, 3f);
                fx.drag = 7f;
                fx.lifetime = Random.Range(0.18f, 0.34f);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────
        // 2. SONNENKRANZ-BUMERANG (relic_chakram): Spinning returning solar-void glaive
        // ─────────────────────────────────────────────────────────────────────────────
        private static void ExecuteChakram(
            CharacterEntity owner,
            WeaponDefinition def,
            Vector2 origin,
            Vector2 dir,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly)
        {
            GameObject go = new GameObject("RelicSunChakram");
            go.transform.position = origin;
            var runner = go.AddComponent<RelicChakramRunner>();
            runner.Initialize(owner, def, origin, dir, dmg, structMult, knockback, isVisualOnly, GetLineMaterial());
        }

        // ─────────────────────────────────────────────────────────────────────────────
        // 3. ASTRAL-KOMETENSTAB (relic_meteor): Targeted wall-bypassing sky meteor
        // ─────────────────────────────────────────────────────────────────────────────
        private static void ExecuteMeteorStrike(
            CharacterEntity owner,
            WeaponDefinition def,
            Vector2 targetPos,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly)
        {
            GameObject go = new GameObject("RelicMeteorStrike");
            go.transform.position = targetPos;
            var runner = go.AddComponent<RelicMeteorRunner>();
            runner.Initialize(owner, def, targetPos, dmg, structMult, knockback, isVisualOnly, GetLineMaterial());
        }

        // ─────────────────────────────────────────────────────────────────────────────
        // 4. AEGIS-SONNENPULS (relic_nova): 360° projectile-erasing & blast nova
        // ─────────────────────────────────────────────────────────────────────────────
        private static void ExecuteAegisNova(
            CharacterEntity owner,
            WeaponDefinition def,
            Vector2 origin,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly)
        {
            GameObject go = new GameObject("RelicAegisNova");
            go.transform.position = origin;
            var runner = go.AddComponent<RelicNovaRunner>();
            runner.Initialize(owner, def, dmg, structMult, knockback, isVisualOnly);
        }
    }

    public class SiegeBeamVfxRunner : MonoBehaviour
    {
        private LineRenderer _outerLr;
        private LineRenderer _midLr;
        private LineRenderer _coreLr;
        private float _width;
        private float _age;
        private const float Life = 0.42f;

        public void Init(Vector2 from, Vector2 to, float width, Material mat)
        {
            _width = width;
            _outerLr = CreateBeamLayer("OuterViolet", mat, from, to, width, width * 0.90f,
                new Color(0.68f, 0.22f, 1.0f, 0.72f), new Color(0.84f, 0.32f, 1.0f, 0.56f), 25);
            _midLr = CreateBeamLayer("MidSolar", mat, from, to, width * 0.66f, width * 0.56f,
                new Color(1.0f, 0.54f, 0.08f, 0.90f), new Color(1.0f, 0.72f, 0.16f, 0.78f), 26);
            _coreLr = CreateBeamLayer("CoreWhiteGold", mat, from, to, width * 0.30f, width * 0.22f,
                Color.white, new Color(1.0f, 0.96f, 0.55f, 0.95f), 27);
        }

        private LineRenderer CreateBeamLayer(string n, Material mat, Vector2 from, Vector2 to, float sw, float ew, Color c0, Color c1, int order)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.material = mat;
            lr.positionCount = 2;
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startWidth = sw;
            lr.endWidth = ew;
            lr.startColor = c0;
            lr.endColor = c1;
            lr.sortingOrder = order;
            return lr;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Life)
            {
                Destroy(gameObject);
                return;
            }
            float t = 1f - (_age / Life);
            float pulse = t * (0.92f + 0.08f * Mathf.Sin(_age * 55f));

            if (_outerLr != null)
            {
                _outerLr.startWidth = _width * pulse;
                _outerLr.endWidth = _width * 0.90f * pulse;
                _outerLr.startColor = new Color(0.68f, 0.22f, 1.0f, 0.72f * t);
                _outerLr.endColor = new Color(0.84f, 0.32f, 1.0f, 0.56f * t);
            }
            if (_midLr != null)
            {
                _midLr.startWidth = _width * 0.66f * pulse;
                _midLr.endWidth = _width * 0.56f * pulse;
                _midLr.startColor = new Color(1.0f, 0.54f, 0.08f, 0.90f * t);
                _midLr.endColor = new Color(1.0f, 0.72f, 0.16f, 0.78f * t);
            }
            if (_coreLr != null)
            {
                _coreLr.startWidth = _width * 0.30f * t;
                _coreLr.endWidth = _width * 0.22f * t;
                _coreLr.startColor = new Color(1f, 1f, 1f, t);
                _coreLr.endColor = new Color(1.0f, 0.96f, 0.55f, 0.95f * t);
            }
        }
    }

    public class RelicChakramRunner : MonoBehaviour
    {
        private CharacterEntity _owner;
        private float _maxRange;
        private float _dmg;
        private float _structMult;
        private float _knockback;
        private bool _isVisualOnly;

        private Vector2 _dir;
        private float _traveled;
        private int _phase; // 0 = outbound, 1 = apex hover, 2 = returning
        private float _hoverLeft;
        private float _age;
        private float _hitRadius = 0.95f;

        private readonly HashSet<GameObject> _hitOut = new HashSet<GameObject>();
        private readonly HashSet<GameObject> _hitBack = new HashSet<GameObject>();
        private Transform _visualSpinRoot;
        private float _sparkTimer;

        public void Initialize(
            CharacterEntity owner,
            WeaponDefinition def,
            Vector2 origin,
            Vector2 dir,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly,
            Material trailMat)
        {
            _owner = owner;
            _maxRange = Mathf.Max(10f, def.range);
            _dmg = dmg;
            _structMult = structMult;
            _knockback = knockback;
            _isVisualOnly = isVisualOnly;
            _dir = dir.normalized;

            _visualSpinRoot = new GameObject("ChakramVisual").transform;
            _visualSpinRoot.SetParent(transform, false);

            // Outer golden ring + purple aura + central obsidian eclipse core + 4 crescent blades
            AddSprite("Aura", _visualSpinRoot, Vector3.zero, 2.2f, ProceduralAssetFactory.RelicAuraSprite, new Color(0.76f, 0.30f, 1.0f, 0.78f), 20);
            AddSprite("GoldRing", _visualSpinRoot, Vector3.zero, 1.55f, ProceduralAssetFactory.CircleOutlineSprite, new Color(1.0f, 0.86f, 0.22f, 0.98f), 22);
            AddSprite("Core", _visualSpinRoot, Vector3.zero, 0.56f, ProceduralAssetFactory.CircleSprite, new Color(0.08f, 0.03f, 0.14f, 0.95f), 23);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                var blade = AddSprite($"Blade_{i}", _visualSpinRoot, new Vector3(Mathf.Cos(a) * 0.68f, Mathf.Sin(a) * 0.68f, 0f),
                    0.55f, ProceduralAssetFactory.SparkSprite, i % 2 == 0 ? new Color(1f, 0.58f, 0.10f) : new Color(1f, 0.94f, 0.42f), 24);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f + 45f);
            }

            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.material = trailMat;
            trail.time = 0.22f;
            trail.startWidth = 0.48f;
            trail.endWidth = 0.05f;
            trail.sortingOrder = 19;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.90f, 0.24f), 0f), new GradientColorKey(new Color(0.70f, 0.25f, 1.0f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = g;
        }

        private static SpriteRenderer AddSprite(string n, Transform p, Vector3 localPos, float scale, Sprite sp, Color col, int order)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = col;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age > 3.6f || _owner == null || !_owner.IsAlive)
            {
                Destroy(gameObject);
                return;
            }

            if (_visualSpinRoot != null)
                _visualSpinRoot.Rotate(0f, 0f, (_phase == 1 ? -1350f : -980f) * Time.deltaTime);

            _sparkTimer -= Time.deltaTime;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.055f;
                var fx = QuickParticle.Rent((Vector2)transform.position + Random.insideUnitCircle * 0.4f, Quaternion.identity,
                    new Vector3(0.45f, 0.45f, 1f), ProceduralAssetFactory.SoftGlowSprite,
                    Random.value < 0.5f ? new Color(1f, 0.84f, 0.20f, 0.72f) : new Color(0.76f, 0.30f, 1.0f, 0.72f), 20);
                fx.velocity = Random.insideUnitCircle * 1.8f;
                fx.lifetime = 0.16f;
            }

            if (_phase == 0)
            {
                float step = 32f * Time.deltaTime;
                transform.position += (Vector3)(_dir * step);
                _traveled += step;
                ScanHits(_hitOut, isReturnPass: false);
                if (_traveled >= _maxRange)
                {
                    _phase = 1;
                    _hoverLeft = 0.15f;
                }
            }
            else if (_phase == 1)
            {
                _hoverLeft -= Time.deltaTime;
                ScanHits(_hitOut, isReturnPass: false);
                if (_hoverLeft <= 0f)
                    _phase = 2;
            }
            else
            {
                Vector2 toOwner = (Vector2)_owner.transform.position - (Vector2)transform.position;
                float dist = toOwner.magnitude;
                if (dist <= 0.85f)
                {
                    // Caught back!
                    if (!_isVisualOnly && _hitBack.Count > 0)
                        _owner.HealFromLifesteal(4f, overflowToShield: true);
                    EliminationRingAnim.Spawn(_owner.transform.position, new Color(1f, 0.86f, 0.22f, 0.8f), 0.3f, 1.3f, 0.20f);
                    if (_owner.IsHumanPlayer) SoundLibrary.Play2D("ammo_pickup", 0.48f, 0.06f);
                    Destroy(gameObject);
                    return;
                }
                _dir = toOwner / dist;
                float retSpeed = Mathf.Lerp(32f, 44f, Mathf.Clamp01(_age * 0.8f));
                transform.position += (Vector3)(_dir * Mathf.Min(dist, retSpeed * Time.deltaTime));
                ScanHits(_hitBack, isReturnPass: true);
            }
        }

        private void ScanHits(HashSet<GameObject> hitSet, bool isReturnPass)
        {
            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, _hitRadius);
            bool hitSolidBorder = false;

            bool isClient = NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;

            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null || c.isTrigger) continue;
                if (_owner != null && c.gameObject == _owner.gameObject) continue;

                var prop = c.GetComponent<DestructibleProp>();
                var shield = c.GetComponent<DeployableShield>();
                if (c.CompareTag("Wall") && prop == null)
                {
                    hitSolidBorder = true;
                    continue;
                }

                if (!hitSet.Add(c.gameObject)) continue;

                var ce = c.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && (_owner == null || !_owner.IsSameTeam(ce)))
                {
                    if (!_isVisualOnly)
                    {
#if UNITY_RELAY_ENABLED
                        if (isClient && _owner != null && _owner.IsHumanPlayer && RelayMatchSync.Instance != null)
                        {
                            RelayMatchSync.Instance.ReportClientHitServerRpc(
                                _owner.CombatantIndex, ce.CombatantIndex, transform.position, _dir,
                                LagCompensationSystem.GetSyncTime(), _dmg, _maxRange + 4f,
                                _knockback, (byte)WeaponSpecialEffect.Lifesteal, 0.16f, isExplosion: false);
                            bool visBlocked = ce.TryBlockIncomingAttack(transform.position, _dmg, false, _owner, isVisualOnly: true, out _);
                            if (!visBlocked)
                            {
                                _owner.RecordHumanDamageDealt(_dmg);
                                bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                                SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                                GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                                FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(_dmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                            }
                        }
                        else
#endif
                        if (!isClient)
                        {
                            bool blocked = ce.TryBlockIncomingAttack(transform.position, _dmg, false, _owner, isVisualOnly: false, out float bleedDmg);
                            if (!blocked || bleedDmg > 0.5f)
                            {
                                ce.TakeDamage(blocked ? bleedDmg : _dmg, _owner, _dir * (_knockback * (blocked ? 0.45f : 1f)), isStormDamage: false);
                                if (!blocked && isReturnPass && _owner != null && _owner.IsAlive)
                                    _owner.HealFromLifesteal(4f, overflowToShield: true);
                            }
                        }
                    }
                    else
                    {
                        ce.TryBlockIncomingAttack(transform.position, _dmg, false, _owner, isVisualOnly: true, out _);
                    }
                    Projectile.SpawnImpactSparks(ce.transform.position, -_dir, new Color(1f, 0.86f, 0.22f), 5);
                    continue;
                }

                if (!_isVisualOnly)
                {
                    if (shield != null) shield.TakeDamage(_dmg * _structMult);
                    else if (prop != null) prop.TakeDamage(_dmg * _structMult, fromNetwork: false, isExplosive: true, attacker: _owner);
                }
                if (shield != null || prop != null)
                    Projectile.SpawnImpactSparks(c.ClosestPoint(transform.position), -_dir, new Color(0.76f, 0.32f, 1f), 4);
            }

            if (hitSolidBorder && _phase == 0)
            {
                Projectile.SpawnImpactSparks(transform.position, -_dir, new Color(1f, 0.86f, 0.22f), 6);
                _phase = 2;
            }
        }
    }

    public class RelicMeteorRunner : MonoBehaviour
    {
        private CharacterEntity _owner;
        private WeaponDefinition _def;
        private Vector2 _targetPos;
        private float _dmg;
        private float _structMult;
        private float _knockback;
        private bool _isVisualOnly;

        private float _age;
        private const float ImpactDelay = 0.42f;
        private const float ImpactRadius = 5.0f;

        private SpriteRenderer _outerRingSr;
        private SpriteRenderer _innerRingSr;
        private SpriteRenderer _meteorSr;
        private Vector2 _meteorStartPos;
        private bool _impacted;

        public void Initialize(
            CharacterEntity owner,
            WeaponDefinition def,
            Vector2 targetPos,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly,
            Material trailMat)
        {
            _owner = owner;
            _def = def;
            _targetPos = targetPos;
            _dmg = dmg;
            _structMult = structMult;
            _knockback = knockback;
            _isVisualOnly = isVisualOnly;

            // Ground targeting sigil
            GameObject outer = new GameObject("MeteorOuterSigil");
            outer.transform.SetParent(transform, false);
            outer.transform.localScale = new Vector3(ImpactRadius * 2f, ImpactRadius * 2f, 1f);
            _outerRingSr = outer.AddComponent<SpriteRenderer>();
            _outerRingSr.sprite = ProceduralAssetFactory.RelicAuraSprite;
            _outerRingSr.color = new Color(0.76f, 0.28f, 1.0f, 0.72f);
            _outerRingSr.sortingOrder = 19;

            GameObject inner = new GameObject("MeteorInnerRing");
            inner.transform.SetParent(transform, false);
            inner.transform.localScale = new Vector3(ImpactRadius * 1.9f, ImpactRadius * 1.9f, 1f);
            _innerRingSr = inner.AddComponent<SpriteRenderer>();
            _innerRingSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            _innerRingSr.color = new Color(1.0f, 0.78f, 0.16f, 0.92f);
            _innerRingSr.sortingOrder = 20;

            // Descending Meteor
            _meteorStartPos = targetPos + new Vector2(-4.2f, 13.5f);
            GameObject meteor = new GameObject("DescendingMeteor");
            meteor.transform.position = _meteorStartPos;
            meteor.transform.localScale = new Vector3(1.9f, 1.9f, 1f);
            _meteorSr = meteor.AddComponent<SpriteRenderer>();
            _meteorSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _meteorSr.color = new Color(1.0f, 0.62f, 0.10f, 0.98f);
            _meteorSr.sortingOrder = 29;

            GameObject core = new GameObject("MeteorCore");
            core.transform.SetParent(meteor.transform, false);
            core.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralAssetFactory.CircleSprite;
            csr.color = new Color(0.95f, 0.88f, 1f, 1f);
            csr.sortingOrder = 30;

            var trail = meteor.AddComponent<TrailRenderer>();
            trail.material = trailMat;
            trail.time = 0.25f;
            trail.startWidth = 1.0f;
            trail.endWidth = 0.12f;
            trail.sortingOrder = 28;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.86f, 0.22f), 0f), new GradientColorKey(new Color(0.68f, 0.22f, 1.0f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = g;
        }

        private void Update()
        {
            if (_impacted) return;
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / ImpactDelay);

            if (_outerRingSr != null)
                _outerRingSr.transform.Rotate(0f, 0f, 180f * Time.deltaTime);

            if (_innerRingSr != null)
            {
                float s = Mathf.Lerp(ImpactRadius * 1.9f, 0.45f, t);
                _innerRingSr.transform.localScale = new Vector3(s, s, 1f);
            }

            if (_meteorSr != null)
            {
                float ease = t * t;
                _meteorSr.transform.position = Vector2.Lerp(_meteorStartPos, _targetPos, ease);
            }

            if (t >= 1f)
            {
                _impacted = true;
                Impact();
            }
        }

        private void Impact()
        {
            if (_meteorSr != null) Destroy(_meteorSr.gameObject);

            // Visual impact burst + scorch
            GameObject scorch = new GameObject("MeteorScorch");
            scorch.transform.position = _targetPos;
            var scSr = scorch.AddComponent<SpriteRenderer>();
            scSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            scSr.color = new Color(0.09f, 0.03f, 0.12f, 0.68f);
            scSr.sortingOrder = 2;
            scorch.transform.localScale = new Vector3(ImpactRadius * 2.1f, ImpactRadius * 2.1f, 1f);
            scorch.AddComponent<ExplosionScorchFade>().Init(7.0f);

            GameObject vfx = new GameObject("MeteorExplosionVfx");
            vfx.transform.position = _targetPos;
            vfx.AddComponent<ExplosionVfxRunner>().Init(ImpactRadius, new Color(1.0f, 0.56f, 0.10f));

            EliminationRingAnim.Spawn(_targetPos, new Color(0.78f, 0.30f, 1.0f, 0.92f), 0.6f, ImpactRadius * 2.3f, 0.38f);
            Projectile.SpawnImpactSparks(_targetPos, Vector2.up, new Color(1.0f, 0.82f, 0.22f), 14);
            SoundLibrary.PlaySpatial("relic_meteor_impact", _targetPos, 40f, 0.92f, 0.05f);

            if (GameManager.Instance != null && GameManager.Instance.LocalPlayer != null)
            {
                float dLocal = Vector2.Distance(_targetPos, GameManager.Instance.LocalPlayer.transform.position);
                if (dLocal < 22f)
                    GameManager.Instance.LocalPlayer.GetComponent<PlayerController>()?.AddCameraShake(Mathf.Clamp01(1f - dLocal / 22f) * 0.48f);
            }

            if (!_isVisualOnly)
            {
                bool isClient = NetworkSessionManager.Instance != null &&
                    NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                    GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;

                Collider2D[] hits = Physics2D.OverlapCircleAll(_targetPos, ImpactRadius);
                float structDmg = _dmg * _structMult;

                for (int i = 0; i < hits.Length; i++)
                {
                    var h = hits[i];
                    if (h == null) continue;

                    var ce = h.GetComponent<CharacterEntity>();
                    if (ce != null && ce.IsAlive)
                    {
                        if (_owner != null && ce != _owner && _owner.IsSameTeam(ce)) continue;
                        float effDmg = (_owner != null && ce == _owner) ? _dmg * 0.30f : _dmg;
                        Vector2 push = ((Vector2)ce.transform.position - _targetPos).normalized;
                        if (push.sqrMagnitude < 0.01f) push = Vector2.up;

#if UNITY_RELAY_ENABLED
                        if (isClient && _owner != null && _owner.IsHumanPlayer && ce != _owner && RelayMatchSync.Instance != null)
                        {
                            RelayMatchSync.Instance.ReportClientHitServerRpc(
                                _owner.CombatantIndex, ce.CombatantIndex, _targetPos, push,
                                LagCompensationSystem.GetSyncTime(), effDmg, ImpactRadius + 1.5f,
                                _knockback, (byte)WeaponSpecialEffect.Burn, 10f, isExplosion: true);
                            bool visBlocked = ce.TryBlockIncomingAttack(_targetPos, effDmg, isExplosion: true, _owner, isVisualOnly: true, out _);
                            if (!visBlocked)
                            {
                                _owner.RecordHumanDamageDealt(effDmg);
                                bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                                SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                                GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                                FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(effDmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                            }
                        }
                        else
#endif
                        if (!isClient)
                        {
                            bool blocked = ce.TryBlockIncomingAttack(_targetPos, effDmg, isExplosion: true, _owner, isVisualOnly: false, out float bleedDmg);
                            if (!blocked || bleedDmg > 0.5f)
                            {
                                ce.TakeDamage(blocked ? bleedDmg : effDmg, _owner, push * (_knockback * (blocked ? 0.45f : 1f)), isStormDamage: false, isDotTick: false, isFireDamage: !blocked);
                                if (!blocked)
                                    ce.ApplyBurn(10f, 3.0f, _owner);
                            }
                        }
                        continue;
                    }

                    var sh = h.GetComponent<DeployableShield>();
                    if (sh != null) { sh.TakeDamage(structDmg); continue; }

                    var dp = h.GetComponent<DestructibleProp>();
                    if (dp != null) dp.TakeDamage(structDmg, fromNetwork: false, isExplosive: true, attacker: _owner);
                }

                // 4 bouncing solar shards bursting out from the crater
                for (int s = 0; s < 4; s++)
                {
                    float ang = (s * 90f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                    Vector2 sDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Projectile.SpawnBullet(_owner, _targetPos + sDir * 0.4f, sDir, 30f, _dmg * 0.24f, 8.5f,
                        1.5f, 1.5f, new Color(1.0f, 0.78f, 0.18f), 1.1f, 1.2f,
                        WeaponSpecialEffect.Ricochet, 1f, 0, isVisualOnly: false, 1f, 1f, 0,
                        pierceWalls: false, isRelicShot: true, relicId: _def != null ? _def.id : "relic_meteor", canSplitBounce: false);
                }
            }

            Destroy(gameObject);
        }
    }

    public class RelicNovaRunner : MonoBehaviour
    {
        private CharacterEntity _owner;
        private float _maxRadius;
        private float _dmg;
        private float _structMult;
        private float _knockback;
        private bool _isVisualOnly;

        private float _age;
        private const float Duration = 0.32f;
        private SpriteRenderer _outerRingSr;
        private SpriteRenderer _fillGlowSr;

        private readonly HashSet<GameObject> _hitSet = new HashSet<GameObject>();
        private bool _selfBuffApplied;

        public void Initialize(
            CharacterEntity owner,
            WeaponDefinition def,
            float dmg,
            float structMult,
            float knockback,
            bool isVisualOnly)
        {
            _owner = owner;
            _maxRadius = Mathf.Max(6f, def.range);
            _dmg = dmg;
            _structMult = structMult;
            _knockback = knockback;
            _isVisualOnly = isVisualOnly;

            GameObject ring = new GameObject("NovaRing");
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = Vector3.one * 0.6f;
            _outerRingSr = ring.AddComponent<SpriteRenderer>();
            _outerRingSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            _outerRingSr.color = new Color(1.0f, 0.78f, 0.18f, 0.96f);
            _outerRingSr.sortingOrder = 26;

            GameObject glow = new GameObject("NovaGlow");
            glow.transform.SetParent(transform, false);
            glow.transform.localScale = Vector3.one * 0.6f;
            _fillGlowSr = glow.AddComponent<SpriteRenderer>();
            _fillGlowSr.sprite = ProceduralAssetFactory.RelicAuraSprite;
            _fillGlowSr.color = new Color(0.72f, 0.24f, 1.0f, 0.68f);
            _fillGlowSr.sortingOrder = 25;
        }

        private void Update()
        {
            if (_owner != null && _owner.IsAlive)
                transform.position = _owner.transform.position;

            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / Duration);
            float ease = 1f - Mathf.Pow(1f - t, 2.2f);
            float curRadius = Mathf.Lerp(0.8f, _maxRadius, ease);

            if (_outerRingSr != null)
            {
                _outerRingSr.transform.localScale = new Vector3(curRadius * 2f, curRadius * 2f, 1f);
                _outerRingSr.color = new Color(1.0f, 0.80f, 0.20f, (1f - t * 0.85f));
            }
            if (_fillGlowSr != null)
            {
                _fillGlowSr.transform.localScale = new Vector3(curRadius * 2.1f, curRadius * 2.1f, 1f);
                _fillGlowSr.transform.Rotate(0f, 0f, -240f * Time.deltaTime);
                _fillGlowSr.color = new Color(0.72f, 0.24f, 1.0f, 0.66f * (1f - t));
            }

            if (!_isVisualOnly && _owner != null && _owner.IsAlive)
            {
                if (!_selfBuffApplied)
                {
                    _selfBuffApplied = true;
                    _owner.HealFromLifesteal(14f, overflowToShield: true);
                    _owner.GrantChronoHaste(1.1f);
                    _owner.ReduceDashCooldown(0.8f);
                }

                ScanExpandingWave(curRadius);
            }

            if (t >= 1f)
                Destroy(gameObject);
        }

        private void ScanExpandingWave(float curRadius)
        {
            Vector2 center = transform.position;

            // 1. Vaporize hostile bullets, rockets & grenades inside the solar-void wave!
            var allProjs = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            for (int i = 0; i < allProjs.Length; i++)
            {
                var p = allProjs[i];
                if (p == null) continue;
                if (p.Owner != null && (p.Owner == _owner || _owner.IsSameTeam(p.Owner))) continue;
                if (((Vector2)p.transform.position - center).sqrMagnitude <= curRadius * curRadius)
                    p.VaporizeInMidAir(new Color(0.82f, 0.36f, 1.0f));
            }

            // 2. Blast enemies & shatter cover
            bool isClient = NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;

            Collider2D[] cols = Physics2D.OverlapCircleAll(center, curRadius);
            float structDmg = _dmg * _structMult;

            for (int i = 0; i < cols.Length; i++)
            {
                var h = cols[i];
                if (h == null || h.gameObject == _owner.gameObject) continue;
                if (!_hitSet.Add(h.gameObject)) continue;

                Vector2 push = ((Vector2)h.transform.position - center).normalized;
                if (push.sqrMagnitude < 0.01f) push = Vector2.up;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && !_owner.IsSameTeam(ce))
                {
#if UNITY_RELAY_ENABLED
                    if (isClient && _owner.IsHumanPlayer && RelayMatchSync.Instance != null)
                    {
                        RelayMatchSync.Instance.ReportClientHitServerRpc(
                            _owner.CombatantIndex, ce.CombatantIndex, center, push,
                            LagCompensationSystem.GetSyncTime(), _dmg, _maxRadius + 1.5f,
                            _knockback, (byte)WeaponSpecialEffect.FrostSlow, 0.34f, isExplosion: true);
                        bool visBlocked = ce.TryBlockIncomingAttack(center, _dmg, isExplosion: true, _owner, isVisualOnly: true, out _);
                        if (!visBlocked)
                        {
                            _owner.RecordHumanDamageDealt(_dmg);
                            bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                            SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                            GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                            FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(_dmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                        }
                    }
                    else
#endif
                    if (!isClient)
                    {
                        bool blocked = ce.TryBlockIncomingAttack(center, _dmg, isExplosion: true, _owner, isVisualOnly: false, out float bleedDmg);
                        if (!blocked || bleedDmg > 0.5f)
                        {
                            ce.TakeDamage(blocked ? bleedDmg : _dmg, _owner, push * (_knockback * (blocked ? 0.45f : 1f)), isStormDamage: false);
                            if (!blocked)
                                ce.ApplyFrostSlow(0.34f, 1.4f);
                        }
                    }
                    Projectile.SpawnImpactSparks(ce.transform.position, push, new Color(1f, 0.80f, 0.18f), 6);
                    continue;
                }

                if (((Vector2)h.transform.position - center).sqrMagnitude <= 7.2f * 7.2f)
                {
                    var sh = h.GetComponent<DeployableShield>();
                    if (sh != null) { sh.TakeDamage(structDmg); continue; }
                    var dp = h.GetComponent<DestructibleProp>();
                    if (dp != null) dp.TakeDamage(structDmg, fromNetwork: false, isExplosive: true, attacker: _owner);
                }
            }
        }
    }
}
