using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class Projectile : MonoBehaviour
    {
        private CharacterEntity _owner;
        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private float _maxRange;
        private float _traveled;
        private float _knockback;
        private float _structureMult;

        // Creative Special Effects
        private WeaponSpecialEffect _specialEffect;
        private float _specialPower;
        private int _bouncesLeft;
        private int _piercesLeft;
        private bool _isFlameStream;
        private bool _isVisualOnly;
        private bool _pierceWalls;
        private bool _isRelicShot;
        private string _relicId;
        private float _helicalSign;
        private float _helicalPhase;
        private float _flameFlickerPhase;
        private bool _canSplitBounce = true;
        private float _initialSpeed;
        private float _dropoffStartRatio = 0.72f;
        private float _minDamageRatio = 0.82f;
        private HashSet<GameObject> _hitTargets;

        // Explosive / Grenade properties
        private bool _isExplosive;
        private bool _noSplashDropoff;
        private static readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[16];
        private static ContactFilter2D _solidFilter;
        private static bool _filterInit;

        private bool _isThrownGrenade;
        private bool _detonateOnImpact;
        private float _spawnTime;
        private float _fuseTimer;
        private float _explosionRadius;
        private float _selfDamageFactor;
        private GrenadeEffectType _effectType;
        private float _vortexFlightTickTimer;

        public static readonly List<Projectile> ActiveGrenadeThreats = new List<Projectile>(16);
        public float ExplosionRadius => _explosionRadius;
        public CharacterEntity Owner => _owner;
        public GrenadeEffectType EffectType => _effectType;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Color _baseColor;

        private static Material _trailMat;

        private static Material GetTrailMaterial()
        {
            if (_trailMat != null) return _trailMat;
            Shader sh = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                ?? Shader.Find("UI/Default");
            _trailMat = new Material(sh);
            return _trailMat;
        }

        public static void SpawnBullet(
            CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float range,
            float knockback, float structureMult, Color color, float lengthScale = 1.0f, float widthScale = 1.0f,
            WeaponSpecialEffect special = WeaponSpecialEffect.None, float specialPower = 1f, int pierceCount = 0, bool isVisualOnly = false,
            float dropoffStartRatio = 0.72f, float minDamageRatio = 0.82f, int tracerIndex = 0, bool pierceWalls = false, bool isRelicShot = false,
            string relicId = null, float helicalSign = 0f, bool canSplitBounce = true)
        {
            bool isFlame = special == WeaponSpecialEffect.FlameStream;
            bool isPhoenixOrb = relicId == "relic_phoenixlmg";
            bool isTempestOrb = relicId == "relic_tempest";

            Color baseElementCol = color;
            Color tracerHeadCol = baseElementCol;
            Color tracerTailCol = baseElementCol;
            float tracerLenBonus = 1.0f;
            float tracerWidthBonus = 1.0f;
            bool hasCustomTracer = !isFlame && tracerIndex > 0 && tracerIndex < CosmeticShopSystem.TracerOptions.Length;
            bool isElementalShot = special != WeaponSpecialEffect.None;
            if (hasCustomTracer)
            {
                if (tracerIndex == 9) // Regenbogen-Prisma
                {
                    float hue = Mathf.Repeat(Time.time * 1.45f + (pos.x + pos.y) * 0.08f, 1f);
                    tracerHeadCol = Color.HSVToRGB(hue, 0.92f, 1f);
                    tracerTailCol = Color.HSVToRGB(Mathf.Repeat(hue + 0.35f, 1f), 0.92f, 1f);
                    tracerLenBonus = 1.38f;
                    tracerWidthBonus = 1.25f;
                }
                else
                {
                    var trOpt = CosmeticShopSystem.TracerOptions[tracerIndex];
                    tracerHeadCol = trOpt.primaryColor;
                    tracerTailCol = trOpt.secondaryColor;
                    tracerLenBonus = tracerIndex >= 7 ? 1.35f : 1.18f;
                    tracerWidthBonus = tracerIndex >= 7 ? 1.22f : 1.12f;
                }
                // Enhance fired element/ammo instead of covering it up
                color = Color.Lerp(baseElementCol, tracerHeadCol, isElementalShot ? 0.22f : 0.52f);
            }

            GameObject go = new GameObject(isFlame ? "FlamePuff" : "Bullet");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            var sr = go.AddComponent<SpriteRenderer>();
            if (isFlame)
            {
                sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                sr.color = new Color(color.r, color.g, color.b, 0.92f);
                sr.sortingOrder = 16;
                go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            }
            else
            {
                sr.sprite = (isPhoenixOrb || isTempestOrb) ? ProceduralAssetFactory.SoftGlowSprite : ProceduralAssetFactory.BulletSprite;
                sr.color = isPhoenixOrb ? new Color(1.0f, 0.76f, 0.22f, 0.98f) : color;
                sr.sortingOrder = 15;
                go.transform.localScale = isPhoenixOrb
                    ? new Vector3(0.86f * widthScale, 0.86f * widthScale, 1f)
                    : (isTempestOrb
                        ? new Vector3(0.95f * lengthScale, 0.72f * widthScale, 1f)
                        : new Vector3(0.72f * lengthScale, 0.55f * widthScale, 1f));

                // Soft glowing halo around bullet (frames element core with tracer shimmer)
                GameObject halo = new GameObject("BulletGlow");
                halo.transform.SetParent(go.transform, false);
                halo.transform.localScale = new Vector3(1.6f * tracerWidthBonus, 2.2f * tracerWidthBonus, 1f);
                var hsr = halo.AddComponent<SpriteRenderer>();
                hsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                Color haloCol = hasCustomTracer
                    ? Color.Lerp(baseElementCol, tracerHeadCol, isElementalShot ? 0.48f : 0.78f)
                    : color;
                hsr.color = new Color(haloCol.r, haloCol.g, haloCol.b, hasCustomTracer ? 0.56f : 0.44f);
                hsr.sortingOrder = 14;

                var trail = go.AddComponent<TrailRenderer>();
                trail.material = GetTrailMaterial();
                trail.time = (special == WeaponSpecialEffect.PiercingLaser ? 0.22f : (speed > 60f ? 0.13f : 0.085f)) * tracerLenBonus;
                trail.startWidth = 0.14f * widthScale * tracerWidthBonus;
                trail.endWidth = hasCustomTracer ? 0.03f : 0.01f;
                trail.minVertexDistance = 0.08f;
                trail.sortingOrder = 14;
                Gradient grad = new Gradient();
                if (hasCustomTracer)
                {
                    Color key0 = isElementalShot
                        ? Color.Lerp(baseElementCol, Color.white, 0.28f)
                        : Color.Lerp(Color.Lerp(baseElementCol, tracerHeadCol, 0.65f), Color.white, 0.30f);
                    Color key1 = Color.Lerp(baseElementCol, tracerHeadCol, isElementalShot ? 0.55f : 0.88f);
                    Color key2 = isElementalShot
                        ? Color.Lerp(tracerTailCol, baseElementCol, 0.28f)
                        : tracerTailCol;
                    Color key3 = isElementalShot
                        ? Color.Lerp(tracerTailCol, baseElementCol, 0.36f)
                        : tracerTailCol;
                    grad.SetKeys(
                        new[]
                        {
                            new GradientColorKey(key0, 0f),
                            new GradientColorKey(key1, 0.30f),
                            new GradientColorKey(key2, 0.72f),
                            new GradientColorKey(key3, 1f)
                        },
                        new[]
                        {
                            new GradientAlphaKey(0.96f, 0f),
                            new GradientAlphaKey(0.82f, 0.32f),
                            new GradientAlphaKey(0.45f, 0.72f),
                            new GradientAlphaKey(0f, 1f)
                        }
                    );
                }
                else
                {
                    grad.SetKeys(
                        new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.45f), 0f), new GradientColorKey(color, 1f) },
                        new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0f, 1f) }
                    );
                }
                trail.colorGradient = grad;
            }

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = isFlame ? 0.42f : (pierceWalls ? 0.24f : 0.16f);

            var p = go.AddComponent<Projectile>();
            p._sr = sr;
            p._baseColor = color;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._initialSpeed = speed;
            p._damage = damage;
            p._maxRange = range;
            p._dropoffStartRatio = Mathf.Clamp(dropoffStartRatio, 0.15f, 1.0f);
            p._minDamageRatio = Mathf.Clamp(minDamageRatio, 0.25f, 1.0f);
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._specialEffect = special;
            p._specialPower = specialPower;
            p._isFlameStream = isFlame;
            p._isVisualOnly = isVisualOnly;
            p._pierceWalls = pierceWalls;
            p._isRelicShot = isRelicShot || !string.IsNullOrEmpty(relicId);
            p._relicId = relicId;
            p._helicalSign = helicalSign;
            p._canSplitBounce = canSplitBounce;
            p._bouncesLeft = special == WeaponSpecialEffect.Ricochet ? Mathf.Max(1, Mathf.RoundToInt(specialPower)) : 0;
            p._piercesLeft = isFlame ? 3 : (special == WeaponSpecialEffect.PiercingLaser ? Mathf.Max(1, pierceCount) : 0);
            if (p._piercesLeft > 0 || pierceWalls) p._hitTargets = new HashSet<GameObject>();

            if (pierceWalls && range >= 6f)
                SpawnSolarBeam(pos, dir.normalized, range);
        }

        public static void SpawnRocket(
            CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float range,
            float radius, float knockback, float structureMult, float selfDmg,
            WeaponSpecialEffect special = WeaponSpecialEffect.None, float specialPower = 1f, Color accent = default, bool isVisualOnly = false, bool isRelicShot = false)
        {
            GameObject go = new GameObject(special == WeaponSpecialEffect.GravityVortex ? "SingularityOrb" : "Rocket");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            Color trailHead = accent.a > 0.1f ? accent : new Color(1f, 0.65f, 0.18f);

            var sr = go.AddComponent<SpriteRenderer>();
            bool isSwarm = special == WeaponSpecialEffect.Homing;
            bool isGravity = special == WeaponSpecialEffect.GravityVortex;
            if (isGravity)
            {
                sr.sprite = ProceduralAssetFactory.CircleSprite;
                sr.color = new Color(0.06f, 0.02f, 0.12f, 0.98f);
                sr.sortingOrder = 17;
                go.transform.localScale = new Vector3(0.74f, 0.74f, 1f);

                GameObject accRing = new GameObject("SingularityHalo");
                accRing.transform.SetParent(go.transform, false);
                accRing.transform.localScale = new Vector3(2.3f, 2.3f, 1f);
                var rsr = accRing.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralAssetFactory.RelicAuraSprite;
                rsr.color = new Color(0.84f, 0.36f, 1.0f, 0.92f);
                rsr.sortingOrder = 16;
            }
            else
            {
                sr.sprite = ProceduralAssetFactory.RocketSprite;
                sr.color = accent.a > 0.1f ? Color.Lerp(Color.white, accent, 0.55f) : Color.white;
                sr.sortingOrder = 16;
                go.transform.localScale = isSwarm ? new Vector3(0.68f, 0.68f, 1f) : new Vector3(0.95f, 0.95f, 1f);
            }

            var trail = go.AddComponent<TrailRenderer>();
            trail.material = GetTrailMaterial();
            trail.time = isSwarm ? 0.18f : (isGravity ? 0.30f : 0.24f);
            trail.startWidth = isSwarm ? 0.15f : (isGravity ? 0.30f : 0.24f);
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.1f;
            trail.sortingOrder = 15;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(trailHead, 0f),
                    new GradientColorKey(isGravity ? new Color(1f, 0.68f, 0.16f) : new Color(0.75f, 0.72f, 0.70f), 0.35f),
                    new GradientColorKey(isGravity ? new Color(0.55f, 0.18f, 0.92f) : new Color(0.45f, 0.45f, 0.48f), 1f)
                },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = isSwarm ? 0.18f : 0.25f;

            var p = go.AddComponent<Projectile>();
            p._sr = sr;
            p._baseColor = sr.color;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._initialSpeed = speed;
            p._damage = damage;
            p._maxRange = range;
            p._dropoffStartRatio = 1.0f;
            p._minDamageRatio = 1.0f;
            p._isExplosive = true;
            p._noSplashDropoff = true;
            p._explosionRadius = radius;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._selfDamageFactor = selfDmg;
            p._effectType = GrenadeEffectType.FragExplosion;
            p._specialEffect = special;
            p._specialPower = specialPower;
            p._isVisualOnly = isVisualOnly;
            p._isRelicShot = isRelicShot || isGravity;
        }

        public static void SpawnGrenade(
            CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float fuseTime,
            float radius, float knockback, float structureMult, float selfDmg, GrenadeEffectType effect,
            WeaponSpecialEffect special = WeaponSpecialEffect.None, float specialPower = 1f, bool isVisualOnly = false, bool detonateOnImpact = false)
        {
            GameObject go = new GameObject("Grenade");
            go.transform.position = pos;

            Color tint = detonateOnImpact
                ? new Color(1.00f, 0.62f, 0.16f)
                : effect switch
                {
                    GrenadeEffectType.SmokeCloud => new Color(0.62f, 0.66f, 0.70f),
                    GrenadeEffectType.ShockwavePush => new Color(0.28f, 0.80f, 1f),
                    GrenadeEffectType.MolotovFire => new Color(1.00f, 0.44f, 0.12f),
                    _ => special == WeaponSpecialEffect.ClusterBomb ? new Color(0.88f, 0.28f, 0.24f) : new Color(0.32f, 0.56f, 0.26f)
                };

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.GrenadeSprite;
            sr.color = tint;
            sr.sortingOrder = 16;
            go.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = detonateOnImpact ? 1.15f : 2.6f;
            rb.linearVelocity = dir.normalized * speed;
#else
            rb.drag = detonateOnImpact ? 1.15f : 2.6f;
            rb.velocity = dir.normalized * speed;
#endif

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.18f;
            if (owner != null)
            {
                var ownerCol = owner.GetComponent<Collider2D>();
                if (ownerCol != null)
                    Physics2D.IgnoreCollision(col, ownerCol, true);
            }

            var p = go.AddComponent<Projectile>();
            p._rb = rb;
            p._sr = sr;
            p._baseColor = tint;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._initialSpeed = speed;
            p._damage = damage;
            p._isExplosive = true;
            p._isThrownGrenade = true;
            p._detonateOnImpact = detonateOnImpact;
            p._spawnTime = Time.time;
            p._fuseTimer = fuseTime;
            p._explosionRadius = radius;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._selfDamageFactor = selfDmg;
            p._effectType = effect;
            p._specialEffect = special;
            p._specialPower = specialPower;
            p._isVisualOnly = isVisualOnly;
            if (!isVisualOnly && effect != GrenadeEffectType.SmokeCloud)
                ActiveGrenadeThreats.Add(p);
        }

        private void OnDestroy()
        {
            ActiveGrenadeThreats.Remove(this);
        }

        public void VaporizeInMidAir(Color sparkCol)
        {
            ActiveGrenadeThreats.Remove(this);
            SpawnImpactSparks(transform.position, -_direction, sparkCol, 5);
            EliminationRingAnim.Spawn(transform.position, sparkCol, 0.14f, 0.75f, 0.16f);
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_isThrownGrenade)
            {
                _fuseTimer -= Time.deltaTime;
                if (_rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    float spd = _rb.linearVelocity.magnitude;
#else
                    float spd = _rb.velocity.magnitude;
#endif
                    transform.Rotate(0f, 0f, spd * 35f * Time.deltaTime);
                }

                if (_sr != null && _fuseTimer < 0.6f)
                {
                    bool blink = Mathf.FloorToInt(_fuseTimer * 16f) % 2 == 0;
                    _sr.color = blink ? new Color(1f, 0.28f, 0.22f) : _baseColor;
                }

                if (_fuseTimer <= 0f) Detonate();
                return;
            }

            // Flame stream expands, flickers & sheds rising embers along flight
            if (_isFlameStream)
            {
                float progress = Mathf.Clamp01(_traveled / Mathf.Max(0.5f, _maxRange));
                _speed = Mathf.Lerp(_initialSpeed, _initialSpeed * 0.42f, progress);
                float flicker = 1f + 0.14f * Mathf.Sin(Time.time * 42f + _flameFlickerPhase);
                float scale = Mathf.Lerp(0.72f, 2.35f, progress) * flicker;
                transform.localScale = new Vector3(scale, scale * 0.92f, 1f);
                if (_sr != null)
                {
                    Color hotCore = new Color(1.0f, 0.92f, 0.34f, 0.95f);
                    Color midFlame = new Color(1.0f, 0.46f, 0.06f, 0.88f);
                    Color tailFlame = new Color(0.88f, 0.16f, 0.03f, 0.25f);
                    Color fc = progress < 0.38f
                        ? Color.Lerp(hotCore, midFlame, progress / 0.38f)
                        : Color.Lerp(midFlame, tailFlame, (progress - 0.38f) / 0.62f);
                    fc.a = Mathf.Lerp(0.95f, 0.16f, progress * progress);
                    _sr.color = fc;
                }
                if (Random.value < 0.26f)
                {
                    var ember = QuickParticle.Rent((Vector2)transform.position + Random.insideUnitCircle * (0.28f * scale),
                        Quaternion.identity, new Vector3(0.18f, 0.18f, 1f), ProceduralAssetFactory.SoftGlowSprite,
                        Random.value < 0.45f ? new Color(1f, 0.86f, 0.24f, 0.9f) : new Color(1f, 0.40f, 0.06f, 0.85f), 19);
                    ember.velocity = _direction * Random.Range(1.2f, 2.8f) + new Vector2(Random.Range(-1.1f, 1.1f), Random.Range(1.2f, 2.4f));
                    ember.lifetime = Random.Range(0.14f, 0.28f);
                    ember.drag = 4f;
                }
            }

            // Homing smart-bullet / swarm-rocket / phoenix-ember gentle steering
            if (_specialEffect == WeaponSpecialEffect.Homing || _relicId == "relic_phoenixlmg")
            {
                ApplyHomingSteering();
            }
            else if (_specialEffect == WeaponSpecialEffect.GravityVortex)
            {
                if (transform.childCount > 0)
                    transform.GetChild(0).Rotate(0f, 0f, -380f * Time.deltaTime);

                // Singularity orb pulls nearby enemies inward & tears down buildings/cover while in flight
                if (!_isVisualOnly)
                {
                    _vortexFlightTickTimer -= Time.deltaTime;
                    bool doFlightDamage = false;
                    if (_vortexFlightTickTimer <= 0f)
                    {
                        _vortexFlightTickTimer = 0.06f;
                        doFlightDamage = true;
                    }

                    Collider2D[] near = Physics2D.OverlapCircleAll(transform.position, 5.6f);
                    for (int i = 0; i < near.Length; i++)
                    {
                        var col = near[i];
                        if (col == null) continue;
                        var ce = col.GetComponent<CharacterEntity>();
                        if (ce != null && ce.IsAlive && ce != _owner && (_owner == null || !_owner.IsSameTeam(ce)))
                        {
                            Vector2 pull = ((Vector2)transform.position - (Vector2)ce.transform.position).normalized;
                            ce.transform.position += (Vector3)(pull * (4.2f * Time.deltaTime));
                            continue;
                        }

                        if (doFlightDamage && ((Vector2)col.ClosestPoint(transform.position) - (Vector2)transform.position).sqrMagnitude <= 4.6f * 4.6f)
                        {
                            var dp = col.GetComponent<DestructibleProp>();
                            if (dp != null && dp.currentHealth > 0f)
                            {
                                dp.TakeDamage(Mathf.Max(34f, _damage * 0.70f), fromNetwork: false, isExplosive: true);
                                SpawnImpactSparks(col.ClosestPoint(transform.position), Vector2.up, new Color(0.76f, 0.30f, 1.0f), 2);
                                continue;
                            }
                            var sh = col.GetComponent<DeployableShield>();
                            if (sh != null)
                            {
                                float shieldBreakMult = _owner != null ? 1f + 0.20f * _owner.GetAugmentRank(AugmentId.HeavyImpact) : 1f;
                                sh.TakeDamage(Mathf.Max(34f, _damage * 0.70f) * shieldBreakMult);
                                SpawnImpactSparks(col.ClosestPoint(transform.position), Vector2.up, new Color(0.76f, 0.30f, 1.0f), 2);
                            }
                        }
                    }
                }
            }

            float step = _speed * Time.deltaTime;
            Vector2 prevPos = transform.position;
            Vector2 nextPos = prevPos + _direction * step;
            if (_relicId == "relic_chronoar" && Mathf.Abs(_helicalSign) > 0.01f)
            {
                _helicalPhase += Time.deltaTime * 20f;
                Vector2 perp = new Vector2(-_direction.y, _direction.x);
                float latVel = Mathf.Cos(_helicalPhase) * 3.8f * _helicalSign;
                nextPos += perp * (latVel * Time.deltaTime);
            }

            if (!_filterInit)
            {
                _solidFilter = new ContactFilter2D();
                _solidFilter.NoFilter();
                _solidFilter.useTriggers = false;
                _filterInit = true;
            }

            Vector2 castDelta = nextPos - prevPos;
            float castDist = castDelta.magnitude;
            Vector2 castDir = castDist > 0.0001f ? (castDelta / castDist) : _direction;
            int hitCount = Physics2D.Raycast(prevPos, castDir, _solidFilter, _hitBuffer, castDist + 0.14f);
            RaycastHit2D closestHit = default;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var h = _hitBuffer[i];
                if (h.collider == null || h.collider.isTrigger) continue;
                if (_owner != null && h.collider.gameObject == _owner.gameObject) continue;
                if (_hitTargets != null && _hitTargets.Contains(h.collider.gameObject)) continue;
                var dpCheck = h.collider.GetComponent<DestructibleProp>();
                if (dpCheck != null && dpCheck.currentHealth <= 0f) continue;

                // Singularity Orb blasts through destructible walls/furniture/shields if it can shatter them in flight
                if (_specialEffect == WeaponSpecialEffect.GravityVortex && !_isVisualOnly)
                {
                    if (dpCheck != null)
                    {
                        dpCheck.TakeDamage(_damage * _structureMult, fromNetwork: false, isExplosive: true);
                        if (dpCheck.currentHealth <= 0f)
                        {
                            SpawnImpactSparks(h.point, -castDir, new Color(0.80f, 0.34f, 1.0f), 6);
                            continue;
                        }
                    }
                    var shCheck = h.collider.GetComponent<DeployableShield>();
                    if (shCheck != null)
                    {
                        float shieldBreakMult = _owner != null ? 1f + 0.20f * _owner.GetAugmentRank(AugmentId.HeavyImpact) : 1f;
                        shCheck.TakeDamage(_damage * _structureMult * shieldBreakMult);
                        SpawnImpactSparks(h.point, -castDir, new Color(0.80f, 0.34f, 1.0f), 5);
                        continue;
                    }
                }

                if (_pierceWalls && (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle") || h.collider.GetComponent<LootChest>() != null))
                    continue;
                var hitEntity = h.collider.GetComponent<CharacterEntity>();
                if (hitEntity != null && _owner != null && _owner.IsSameTeam(hitEntity)) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    closestHit = h;
                }
            }

            if (closestHit.collider != null)
            {
                HandleImpact(closestHit.collider, closestHit.point, closestHit.normal);
                if (!this || gameObject == null) return;
                if (_pierceWalls || _piercesLeft > 0)
                {
                    transform.position = nextPos;
                    _traveled += step;
                    if (_traveled >= _maxRange) Destroy(gameObject);
                }
                return;
            }

            transform.position = nextPos;
            _traveled += step;
            if (_traveled >= _maxRange)
            {
                if (_isExplosive) Detonate();
                else Destroy(gameObject);
            }
        }

        private void ApplyHomingSteering()
        {
            float searchRange = _isExplosive ? 13f : 9f;
            float turnRate = _isExplosive ? 3.8f : 4.6f;
            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, searchRange);
            CharacterEntity best = null;
            float bestScore = 999f;
            for (int i = 0; i < cols.Length; i++)
            {
                var ce = cols[i].GetComponent<CharacterEntity>();
                if (ce == null || !ce.IsAlive || ce == _owner || (_owner != null && _owner.IsSameTeam(ce))) continue;
                Vector2 toTarget = ((Vector2)ce.transform.position - (Vector2)transform.position).normalized;
                float dot = Vector2.Dot(_direction, toTarget);
                if (dot < 0.35f) continue; // Only steer inside forward cone
                float dist = Vector2.Distance(transform.position, ce.transform.position);
                if (dist < bestScore)
                {
                    bestScore = dist;
                    best = ce;
                }
            }

            if (best != null)
            {
                Vector2 desired = ((Vector2)best.transform.position - (Vector2)transform.position).normalized;
                _direction = Vector2.Lerp(_direction, desired, Time.deltaTime * turnRate).normalized;
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!_isThrownGrenade || !_detonateOnImpact) return;
            if (collision.collider == null || collision.collider.isTrigger) return;
            if (_owner != null && collision.collider.gameObject == _owner.gameObject) return;
            if ((Time.time - _spawnTime) < 0.03f) return;
            Detonate();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isThrownGrenade) return;
            if (other.isTrigger) return;
            if (_owner != null && other.gameObject == _owner.gameObject) return;
            if (_hitTargets != null && _hitTargets.Contains(other.gameObject)) return;
            Vector2 approxNormal = ((Vector2)transform.position - (Vector2)other.ClosestPoint(transform.position)).normalized;
            HandleImpact(other, transform.position, approxNormal);
        }

        private float GetEffectiveDamageAtDistance(float travelDistance)
        {
            if (_isFlameStream || _maxRange <= 0.1f || _dropoffStartRatio >= 0.999f || _minDamageRatio >= 0.999f)
                return _damage;

            float distRatio = Mathf.Clamp01(travelDistance / _maxRange);
            if (distRatio <= _dropoffStartRatio)
                return _damage;

            float t = Mathf.Clamp01((distRatio - _dropoffStartRatio) / Mathf.Max(0.01f, 1f - _dropoffStartRatio));
            return _damage * Mathf.Lerp(1f, _minDamageRatio, t);
        }

        private void HandleImpact(Collider2D other, Vector2 hitPos, Vector2 hitNormal)
        {
            if (_isExplosive)
            {
                transform.position = hitPos;
                Detonate();
                return;
            }

            float hitDist = _traveled + Vector2.Distance(transform.position, hitPos);
            float effectiveDmg = GetEffectiveDamageAtDistance(hitDist);

            var target = other.GetComponent<CharacterEntity>();
            if (target != null && target.IsAlive)
            {
                if (_owner != null && _owner != target && _owner.IsSameTeam(target))
                    return;
                Vector2 incomingOrigin = _owner != null ? (Vector2)_owner.transform.position : (hitPos - _direction);
                if (_isVisualOnly)
                {
                    target.TryBlockIncomingAttack(incomingOrigin, effectiveDmg, false, _owner, isVisualOnly: true, out _);
                    SpawnImpactSparks(hitPos, -_direction, _baseColor, 4);
                    Destroy(gameObject);
                    return;
                }
                bool blockedByHandShield = false;
#if UNITY_RELAY_ENABLED
                if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                    GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo &&
                    _owner != null && _owner.IsHumanPlayer && RelayMatchSync.Instance != null)
                {
                    int sIdx = _owner.CombatantIndex >= 0 ? _owner.CombatantIndex : GameManager.Instance.AllCombatants.IndexOf(_owner);
                    int tIdx = target.CombatantIndex >= 0 ? target.CombatantIndex : GameManager.Instance.AllCombatants.IndexOf(target);
                    if (sIdx >= 0 && tIdx >= 0 && !_owner.IsSameTeam(target))
                    {
                        RelayMatchSync.Instance.ReportClientHitServerRpc(sIdx, tIdx, _owner.transform.position, _direction, LagCompensationSystem.GetSyncTime(), effectiveDmg, _maxRange, _knockback, (byte)_specialEffect, _specialPower, isExplosion: false);
                        blockedByHandShield = target.TryBlockIncomingAttack(_owner.transform.position, effectiveDmg, false, _owner, isVisualOnly: true, out _);
                        if (!blockedByHandShield)
                        {
                            _owner.RecordHumanDamageDealt(effectiveDmg);
                            bool pureShield = target.Shield > 0.5f || target.Overshield > 0.5f;
                            SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                            GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                            FloatingDamagePopup.SpawnForTarget(target, (Vector2)target.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(effectiveDmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                            SpawnImpactSparks(hitPos, -_direction, pureShield ? new Color(0.32f, 0.82f, 1f) : new Color(1f, 0.35f, 0.28f), 5);
                        }
                    }
                }
                else
#endif
                {
                    blockedByHandShield = target.TryBlockIncomingAttack(incomingOrigin, effectiveDmg, false, _owner, isVisualOnly: false, out float bleedDmg);
                    if (!blockedByHandShield || bleedDmg > 0.5f)
                    {
                        float dmgApplied = blockedByHandShield ? bleedDmg : effectiveDmg;
                        float kbScale = blockedByHandShield ? 0.45f : 1.0f;
                        bool fireHit = _isFlameStream || _specialEffect == WeaponSpecialEffect.Burn || _specialEffect == WeaponSpecialEffect.FlameStream;
                        target.TakeDamage(dmgApplied, _owner, _direction * (_knockback * kbScale), isStormDamage: false, isDotTick: false, isFireDamage: fireHit);
                        ApplySpecialOnCharacterHit(target, hitPos, dmgApplied);
                    }
                }

                if (blockedByHandShield)
                {
                    if (!_pierceWalls && TryRicochet(hitPos, -_direction)) return;
                    Destroy(gameObject);
                    return;
                }

                if (_piercesLeft > 0 && _hitTargets != null)
                {
                    _piercesLeft--;
                    _hitTargets.Add(other.gameObject);
                    _damage *= 0.85f;
                    return;
                }

                Destroy(gameObject);
                return;
            }

            var shield = other.GetComponent<DeployableShield>();
            if (shield != null)
            {
                float shieldBreakMult = _owner != null ? 1f + 0.20f * _owner.GetAugmentRank(AugmentId.HeavyImpact) : 1f;
                if (!_isVisualOnly) shield.TakeDamage(effectiveDmg * _structureMult * shieldBreakMult);
                SpawnImpactSparks(hitPos, -_direction, new Color(0.35f, 0.85f, 1f), 4);
                if (_pierceWalls && _hitTargets != null) { _hitTargets.Add(other.gameObject); return; }
                if (TryRicochet(hitPos, hitNormal)) return;
                Destroy(gameObject);
                return;
            }

            var prop = other.GetComponent<DestructibleProp>();
            if (prop != null)
            {
                if (!_isVisualOnly) prop.TakeDamage(effectiveDmg * _structureMult, false, false, _owner);
                SpawnImpactSparks(hitPos, -_direction, _isFlameStream ? new Color(1f, 0.42f, 0.1f) : new Color(1f, 0.80f, 0.35f), 4);
                if (_pierceWalls && _hitTargets != null) { _hitTargets.Add(other.gameObject); return; }
                if (TryRicochet(hitPos, hitNormal)) return;
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag("Wall") || other.CompareTag("Obstacle") || other.GetComponent<LootChest>() != null)
            {
                if (_pierceWalls)
                {
                    if (_hitTargets != null) _hitTargets.Add(other.gameObject);
                    SpawnImpactSparks(hitPos, -_direction, new Color(1.0f, 0.72f, 0.16f), 4);
                    return;
                }
                SpawnImpactSparks(hitPos, -_direction, _baseColor, 4);
                if (TryRicochet(hitPos, hitNormal)) return;
                Destroy(gameObject);
                return;
            }

            // Fallback: despawn on any other solid non-trigger collider so bullets never get stuck
            if (!other.isTrigger)
            {
                if (_pierceWalls)
                {
                    if (_hitTargets != null) _hitTargets.Add(other.gameObject);
                    return;
                }
                SpawnImpactSparks(hitPos, -_direction, _baseColor, 3);
                Destroy(gameObject);
            }
        }

        private bool TryRicochet(Vector2 hitPos, Vector2 hitNormal)
        {
            if (_bouncesLeft <= 0 || hitNormal.sqrMagnitude < 0.01f) return false;
            _bouncesLeft--;
            _direction = Vector2.Reflect(_direction, hitNormal.normalized).normalized;
            transform.position = hitPos + _direction * 0.12f;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            _damage *= _isRelicShot ? 1.28f : 1.08f; // Bankshot bonus (Relic Hydra-Prisma ramps sharply!)

            if (_isRelicShot && _relicId == "relic_hydraprism" && _canSplitBounce && _bouncesLeft >= 1)
            {
                _canSplitBounce = false;
                Vector2 splitDir = Quaternion.Euler(0f, 0f, 22f) * _direction;
                Color prismCol = Color.Lerp(new Color(0.74f, 0.28f, 1.0f), new Color(1.0f, 0.88f, 0.22f), Random.value);
                SpawnBullet(_owner, hitPos + splitDir * 0.16f, splitDir, _speed * 1.04f, _damage * 0.72f,
                    Mathf.Max(4.5f, _maxRange - _traveled), _knockback * 0.8f, _structureMult, prismCol,
                    0.95f, 1.15f, WeaponSpecialEffect.Ricochet, 1f, 0, _isVisualOnly, 1.0f, 1.0f, 0,
                    pierceWalls: false, isRelicShot: true, relicId: _relicId, helicalSign: 0f, canSplitBounce: false);
            }

            SpawnImpactSparks(hitPos, hitNormal, _isRelicShot ? new Color(0.78f, 0.34f, 1.0f) : new Color(1f, 0.92f, 0.35f), 5);
            return true;
        }

        private void ApplySpecialOnCharacterHit(CharacterEntity target, Vector2 hitPos, float effectiveDmg)
        {
            switch (_specialEffect)
            {
                case WeaponSpecialEffect.Burn:
                case WeaponSpecialEffect.FlameStream:
                    float dps = _specialEffect == WeaponSpecialEffect.FlameStream ? Mathf.Max(6f, _specialPower) : Mathf.Max(5f, _specialPower);
                    target.ApplyBurn(dps, 3.0f, _owner);
                    if (_isRelicShot && _owner != null && _owner.IsAlive)
                    {
                        _owner.HealFromLifesteal(Mathf.Max(2.2f, effectiveDmg * 0.22f), overflowToShield: true);
                        if (_relicId == "relic_phoenixlmg" && !_isVisualOnly && Random.value < 0.45f)
                        {
                            GameObject fire = new GameObject("PhoenixEmberPatch");
                            fire.transform.position = hitPos;
                            var fz = fire.AddComponent<FireHazardZone>();
                            fz.Initialize(_owner, 2.3f, 7f, 2.1f);
                        }
                    }
                    SpawnImpactSparks(hitPos, -_direction, new Color(1f, 0.45f, 0.08f), 4);
                    break;

                case WeaponSpecialEffect.FrostSlow:
                    target.ApplyFrostSlow(Mathf.Clamp(_specialPower, 0.20f, 0.55f), 1.8f);
                    SpawnImpactSparks(hitPos, -_direction, new Color(0.45f, 0.92f, 1f), 5);
                    break;

                case WeaponSpecialEffect.Lifesteal:
                    if (_owner != null && _owner.IsAlive)
                        _owner.HealFromLifesteal(effectiveDmg * Mathf.Clamp(_specialPower, 0.12f, 0.50f), overflowToShield: _isRelicShot);
                    SpawnImpactSparks(hitPos, -_direction, new Color(0.95f, 0.16f, 0.32f), 4);
                    break;

                case WeaponSpecialEffect.ChainLightning:
                    TriggerChainLightning(target, hitPos, effectiveDmg);
                    break;

                case WeaponSpecialEffect.ChronoSurge:
                    if (_owner != null && _owner.IsAlive)
                    {
                        _owner.ReduceDashCooldown(Mathf.Clamp(_specialPower, 0.2f, 1.5f));
                        _owner.GrantChronoHaste(0.95f);
                    }
                    if (_isRelicShot && !_isVisualOnly)
                        target.ApplyChronoEchoHit(_owner);
                    SpawnImpactSparks(hitPos, -_direction, new Color(0.78f, 0.42f, 1f), 5);
                    break;

                case WeaponSpecialEffect.Ricochet:
                    if (_isRelicShot)
                    {
                        target.ApplyFrostSlow(0.24f, 1.15f);
                        SpawnImpactSparks(hitPos, -_direction, new Color(0.70f, 0.28f, 1.0f), 4);
                    }
                    break;
            }
        }

        private void TriggerChainLightning(CharacterEntity primaryTarget, Vector2 hitPos, float effectiveDmg)
        {
            if (_isRelicShot && primaryTarget != null && primaryTarget.IsAlive)
                primaryTarget.ApplyFrostSlow(0.32f, 0.9f);

            float jumpRadius = _isRelicShot ? 7.8f : 6.5f;
            Collider2D[] nearby = Physics2D.OverlapCircleAll(hitPos, jumpRadius);
            int maxJumps = _isRelicShot ? 4 : 3;
            int jumpsLeft = Mathf.Clamp(Mathf.RoundToInt(_specialPower), 1, maxJumps);
            float dmgRatio = _isRelicShot ? 0.65f : 0.55f;
            Color arcCol = _isRelicShot ? new Color(0.76f, 0.36f, 1.0f) : new Color(0.42f, 0.88f, 1f);

            for (int i = 0; i < nearby.Length && jumpsLeft > 0; i++)
            {
                var sec = nearby[i].GetComponent<CharacterEntity>();
                if (sec == null || !sec.IsAlive || sec == _owner || sec == primaryTarget || (_owner != null && _owner.IsSameTeam(sec))) continue;

                sec.TakeDamage(effectiveDmg * dmgRatio, _owner, Vector2.zero, isStormDamage: false);
                if (_isRelicShot) sec.ApplyFrostSlow(0.32f, 0.9f);
                SpawnLightningArc(hitPos, sec.transform.position, arcCol);
                jumpsLeft--;
            }
        }

        public static void SpawnLightningArc(Vector2 from, Vector2 to, Color color)
        {
            GameObject go = new GameObject("LightningArc");
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.material = GetTrailMaterial();
            lr.startWidth = 0.12f;
            lr.endWidth = 0.08f;
            lr.startColor = Color.white;
            lr.endColor = color;
            lr.sortingOrder = 26;

            const int pts = 7;
            lr.positionCount = pts;
            Vector2 delta = to - from;
            Vector2 perp = new Vector2(-delta.y, delta.x).normalized;
            for (int i = 0; i < pts; i++)
            {
                float t = i / (float)(pts - 1);
                Vector2 p = Vector2.Lerp(from, to, t);
                if (i > 0 && i < pts - 1)
                    p += perp * Random.Range(-0.45f, 0.45f);
                lr.SetPosition(i, new Vector3(p.x, p.y, 0f));
            }
            Destroy(go, 0.12f);
        }

        public static void SpawnImpactSparks(Vector2 pos, Vector2 normalDir, Color color, int count)
        {
            Vector2 baseDir = normalDir.sqrMagnitude > 0.01f ? normalDir.normalized : Vector2.up;
            int capped = Mathf.Min(count, 10);
            for (int i = 0; i < capped; i++)
            {
                float angleJitter = Random.Range(-65f, 65f);
                Vector2 velDir = (Quaternion.Euler(0, 0, angleJitter) * baseDir).normalized;
                float len = Random.Range(0.35f, 0.65f);
                var fx = QuickParticle.Rent(pos, Quaternion.Euler(0, 0, Mathf.Atan2(velDir.y, velDir.x) * Mathf.Rad2Deg),
                    new Vector3(len, 0.32f, 1f), ProceduralAssetFactory.SparkSprite, color, 24);
                fx.velocity = velDir * Random.Range(4.5f, 9.5f);
                fx.lifetime = Random.Range(0.11f, 0.19f);
                fx.drag = 10f;
            }
        }

        private void Detonate()
        {
            Vector2 center = transform.position;

            if (_effectType == GrenadeEffectType.SmokeCloud)
            {
                SpawnSmokeCloud(center, _explosionRadius);
                SoundLibrary.PlaySpatial("throw_grenade", center, 24f, 0.5f, 0.08f);
                Destroy(gameObject);
                return;
            }

            if (_effectType == GrenadeEffectType.MolotovFire)
            {
                SpawnFirePatch(center, _explosionRadius, _owner, Mathf.Max(12f, _specialPower));
                SpawnImpactSparks(center, Vector2.up, new Color(1f, 0.45f, 0.1f), 12);
                SoundLibrary.PlaySpatial("shoot_flame", center, 22f, 0.65f, 0.06f);
                GameManager.Instance?.NotifyGunfire(center, 26f, _owner);
                Destroy(gameObject);
                return;
            }

            // Visual explosion flash + sparks
            Color flashCol = _effectType == GrenadeEffectType.ShockwavePush
                ? Color.cyan
                : (_specialEffect == WeaponSpecialEffect.GravityVortex
                    ? new Color(0.68f, 0.26f, 1.0f)
                    : (_specialEffect == WeaponSpecialEffect.FrostSlow ? new Color(0.45f, 0.92f, 1f) : new Color(1f, 0.55f, 0.15f)));
            SpawnExplosionFlash(center, _explosionRadius, flashCol);
            SoundLibrary.PlaySpatial("explosion", center, 36f, 0.85f, 0.06f);
            GameManager.Instance?.NotifyGunfire(center, 38f, _owner);

            if (GameManager.Instance != null && GameManager.Instance.LocalPlayer != null)
            {
                float dLocal = Vector2.Distance(center, GameManager.Instance.LocalPlayer.transform.position);
                if (dLocal < 22f)
                {
                    float shake = Mathf.Clamp01(1f - dLocal / 22f) * 0.50f;
                    GameManager.Instance.LocalPlayer.GetComponent<PlayerController>()?.AddCameraShake(shake);
                }
            }

            if (_specialEffect == WeaponSpecialEffect.Burn)
                SpawnFirePatch(center, _explosionRadius * 0.85f, _owner, Mathf.Max(8f, _specialPower));

            if (_specialEffect == WeaponSpecialEffect.GravityVortex && !_isVisualOnly)
                SpawnGravityVortex(center, Mathf.Max(6.4f, _specialPower), _owner, 2.2f);

            if (_specialEffect == WeaponSpecialEffect.ClusterBomb)
            {
                for (int b = 0; b < 4; b++)
                {
                    float ang = (b * 90f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                    Vector2 subDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    SpawnGrenade(_owner, center + subDir * 0.4f, subDir, Random.Range(7f, 10.5f), _damage * 0.45f, 0.55f, 2.5f, 3.2f, _structureMult, _selfDamageFactor, GrenadeEffectType.FragExplosion, WeaponSpecialEffect.None, 0f, _isVisualOnly);
                }
            }

            if (_isVisualOnly)
            {
                Collider2D[] visHits = Physics2D.OverlapCircleAll(center, _explosionRadius);
                for (int i = 0; i < visHits.Length; i++)
                {
                    var ce = visHits[i] != null ? visHits[i].GetComponent<CharacterEntity>() : null;
                    if (ce != null && ce.IsAlive)
                        ce.TryBlockIncomingAttack(center, _damage, isExplosion: true, _owner, isVisualOnly: true, out _);
                }
                Destroy(gameObject);
                return;
            }

            bool isClientOwner = NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;

            Collider2D[] hits = Physics2D.OverlapCircleAll(center, _explosionRadius);
            foreach (var h in hits)
            {
                float dist = Vector2.Distance(center, h.transform.position);
                float falloff = _noSplashDropoff ? 1.0f : Mathf.Clamp01(1f - (dist / Mathf.Max(0.1f, _explosionRadius)) * 0.6f);
                Vector2 pushDir = ((Vector2)h.transform.position - center).normalized;
                if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.up;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive)
                {
                    if (ce != _owner && _owner != null && _owner.IsSameTeam(ce))
                        continue;

                    float dmg = _damage * falloff;
                    if (ce == _owner) dmg *= _selfDamageFactor;
                    if (isClientOwner)
                    {
#if UNITY_RELAY_ENABLED
                        if (_owner != null && _owner.IsHumanPlayer && ce != _owner && !_owner.IsSameTeam(ce) && RelayMatchSync.Instance != null)
                        {
                            int sIdx = _owner.CombatantIndex;
                            int tIdx = ce.CombatantIndex;
                            if (sIdx >= 0 && tIdx >= 0)
                            {
                                RelayMatchSync.Instance.ReportClientHitServerRpc(sIdx, tIdx, center, pushDir, LagCompensationSystem.GetSyncTime(), dmg, _explosionRadius + 1.5f, _knockback * falloff, (byte)_specialEffect, _specialPower, isExplosion: true);
                                bool visBlocked = ce.TryBlockIncomingAttack(center, dmg, isExplosion: true, _owner, isVisualOnly: true, out _);
                                if (!visBlocked)
                                {
                                    _owner.RecordHumanDamageDealt(dmg);
                                    bool pureShield = ce.Shield > 0.5f || ce.Overshield > 0.5f;
                                    SoundLibrary.Play2D(pureShield ? "hit_shield" : "hit_flesh", 0.56f, 0.05f);
                                    GameManager.Instance?.UI?.TriggerHitmarker(pureShield, false, false);
                                    FloatingDamagePopup.SpawnForTarget(ce, (Vector2)ce.transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(dmg), pureShield ? new Color(0.95f, 0.38f, 0.78f) : Color.white, false);
                                }
                            }
                        }
#endif
                    }
                    else
                    {
                        bool blocked = ce.TryBlockIncomingAttack(center, dmg, isExplosion: true, _owner, isVisualOnly: false, out float bleedDmg);
                        if (!blocked || bleedDmg > 0.5f)
                        {
                            float appliedDmg = blocked ? bleedDmg : dmg;
                            float kbScale = blocked ? 0.45f : 1.0f;
                            ce.TakeDamage(appliedDmg, _owner, pushDir * (_knockback * falloff * kbScale), isStormDamage: false, isDotTick: false, isFireDamage: _specialEffect == WeaponSpecialEffect.Burn);
                            if (!blocked)
                            {
                                if (_specialEffect == WeaponSpecialEffect.Burn)
                                    ce.ApplyBurn(Mathf.Max(6f, _specialPower), 3.5f, _owner);
                                else if (_specialEffect == WeaponSpecialEffect.FrostSlow)
                                    ce.ApplyFrostSlow(0.45f, 3.0f);
                            }
                        }
                    }
                }

                var shield = h.GetComponent<DeployableShield>();
                if (shield != null)
                {
                    float shieldBreakMult = _owner != null ? 1f + 0.20f * _owner.GetAugmentRank(AugmentId.HeavyImpact) : 1f;
                    shield.TakeDamage(_damage * _structureMult * shieldBreakMult * falloff);
                }

                var prop = h.GetComponent<DestructibleProp>();
                if (prop != null) prop.TakeDamage(_damage * _structureMult * falloff, isExplosive: true, attacker: _owner);
            }

            Destroy(gameObject);
        }

        private void SpawnExplosionFlash(Vector2 pos, float radius, Color color)
        {
            // 1. Scorch Mark auf dem Boden
            GameObject scorch = new GameObject("ExplosionScorch");
            scorch.transform.position = pos;
            var scorchSr = scorch.AddComponent<SpriteRenderer>();
            scorchSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            scorchSr.color = new Color(0.06f, 0.05f, 0.04f, 0.58f);
            scorchSr.sortingOrder = 2;
            scorch.transform.localScale = new Vector3(radius * 1.9f, radius * 1.9f, 1f);
            scorch.AddComponent<ExplosionScorchFade>().Init(6.5f);

            // 2. Animierter Kern-Blitz + Feuerball + Schockwelle
            GameObject vfx = new GameObject("ExplosionVFX");
            vfx.transform.position = pos;
            vfx.AddComponent<ExplosionVfxRunner>().Init(radius, color);

            // 3. 360°-Funken & Trümmer
            int sparkCount = Mathf.Clamp(Mathf.RoundToInt(radius * 5f), 14, 28);
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                bool isDebris = i % 4 == 0;
                GameObject sp = new GameObject(isDebris ? "ExpDebris" : "ExpSpark");
                sp.transform.position = pos + dir * Random.Range(0.05f, radius * 0.25f);
                var sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = isDebris ? ProceduralAssetFactory.SquareSprite : ProceduralAssetFactory.CircleSprite;
                sr.color = isDebris
                    ? new Color(0.22f, 0.18f, 0.16f, 0.95f)
                    : Color.Lerp(color, Color.white, Random.Range(0.2f, 0.85f));
                sr.sortingOrder = 26;
                float sz = isDebris ? Random.Range(0.14f, 0.24f) : Random.Range(0.09f, 0.18f);
                sp.transform.localScale = new Vector3(sz, sz, 1f);
                sp.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                var rb = sp.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.linearDamping = isDebris ? 5.5f : 7.5f;
                rb.linearVelocity = dir * Random.Range(radius * 3.2f, radius * 7.5f);
                Destroy(sp, isDebris ? Random.Range(0.32f, 0.55f) : Random.Range(0.18f, 0.34f));
            }
        }

        private void SpawnSmokeCloud(Vector2 pos, float radius)
        {
            GameObject smoke = new GameObject("SmokeCloud");
            smoke.transform.position = pos;
            smoke.tag = "Obstacle";
            var sr = smoke.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(0.75f, 0.78f, 0.82f, 0.88f);
            sr.sortingOrder = 28;
            smoke.transform.localScale = new Vector3(radius * 2.1f, radius * 2.1f, 1f);

            var col = smoke.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            Destroy(smoke, 9.5f);
        }

        private void SpawnFirePatch(Vector2 pos, float radius, CharacterEntity owner, float dps)
        {
            GameObject fire = new GameObject("MolotovFirePatch");
            fire.transform.position = pos;
            var zone = fire.AddComponent<FireHazardZone>();
            zone.Initialize(owner, radius, dps, 4.5f);
        }

        private void SpawnGravityVortex(Vector2 pos, float radius, CharacterEntity owner, float duration)
        {
            GameObject vortex = new GameObject("GravityVortexZone");
            vortex.transform.position = pos;
            var zone = vortex.AddComponent<GravityVortexZone>();
            zone.Initialize(owner, radius, duration);
        }

        public static void SpawnSolarBeam(Vector2 start, Vector2 dir, float length)
        {
            GameObject go = new GameObject("SolarSunbeamVfx");
            var beam = go.AddComponent<SolarBeamFade>();
            beam.Init(start, start + dir.normalized * length);
        }
    }

    public class SolarBeamFade : MonoBehaviour
    {
        private LineRenderer _outerLr;
        private LineRenderer _coreLr;
        private float _age;
        private const float Life = 0.26f;

        public void Init(Vector2 from, Vector2 to)
        {
            Shader sh = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                ?? Shader.Find("UI/Default");
            Material mat = new Material(sh);

            GameObject outerGo = new GameObject("Outer");
            outerGo.transform.SetParent(transform, false);
            _outerLr = outerGo.AddComponent<LineRenderer>();
            _outerLr.useWorldSpace = true;
            _outerLr.material = mat;
            _outerLr.positionCount = 2;
            _outerLr.SetPosition(0, from);
            _outerLr.SetPosition(1, to);
            _outerLr.startWidth = 0.44f;
            _outerLr.endWidth = 0.36f;
            _outerLr.startColor = new Color(0.68f, 0.25f, 1.0f, 0.75f);
            _outerLr.endColor = new Color(1.00f, 0.56f, 0.08f, 0.65f);
            _outerLr.sortingOrder = 26;

            GameObject coreGo = new GameObject("Core");
            coreGo.transform.SetParent(transform, false);
            _coreLr = coreGo.AddComponent<LineRenderer>();
            _coreLr.useWorldSpace = true;
            _coreLr.material = mat;
            _coreLr.positionCount = 2;
            _coreLr.SetPosition(0, from);
            _coreLr.SetPosition(1, to);
            _coreLr.startWidth = 0.20f;
            _coreLr.endWidth = 0.14f;
            _coreLr.startColor = new Color(1.0f, 0.94f, 0.38f, 0.95f);
            _coreLr.endColor = new Color(1.0f, 0.70f, 0.18f, 0.90f);
            _coreLr.sortingOrder = 27;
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
            if (_outerLr != null)
            {
                _outerLr.startWidth = 0.44f * t;
                _outerLr.endWidth = 0.36f * t;
                _outerLr.startColor = new Color(0.68f, 0.25f, 1.0f, 0.75f * t);
                _outerLr.endColor = new Color(1.00f, 0.56f, 0.08f, 0.65f * t);
            }
            if (_coreLr != null)
            {
                _coreLr.startWidth = 0.20f * t;
                _coreLr.endWidth = 0.14f * t;
                _coreLr.startColor = new Color(1.0f, 0.94f, 0.38f, 0.95f * t);
                _coreLr.endColor = new Color(1.0f, 0.70f, 0.18f, 0.90f * t);
            }
        }
    }

    public class GravityVortexZone : MonoBehaviour
    {
        private CharacterEntity _owner;
        private float _radius;
        private float _lifeLeft;
        private float _duration;
        private float _pulseTimer;
        private SpriteRenderer _ringSr;
        private SpriteRenderer _coreSr;

        public void Initialize(CharacterEntity owner, float radius, float duration)
        {
            _owner = owner;
            _radius = Mathf.Max(2f, radius);
            _duration = Mathf.Max(0.3f, duration);
            _lifeLeft = _duration;
            _pulseTimer = 0.28f;

            GameObject ring = new GameObject("VortexRing");
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = new Vector3(_radius * 1.4f, _radius * 1.4f, 1f);
            _ringSr = ring.AddComponent<SpriteRenderer>();
            _ringSr.sprite = ProceduralAssetFactory.RelicAuraSprite;
            _ringSr.color = new Color(0.75f, 0.32f, 1f, 0.72f);
            _ringSr.sortingOrder = 19;

            GameObject core = new GameObject("VortexCore");
            core.transform.SetParent(transform, false);
            core.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            _coreSr = core.AddComponent<SpriteRenderer>();
            _coreSr.sprite = ProceduralAssetFactory.CircleSprite;
            _coreSr.color = new Color(0.05f, 0.02f, 0.08f, 0.92f);
            _coreSr.sortingOrder = 20;
        }

        private void Update()
        {
            _lifeLeft -= Time.deltaTime;
            if (_lifeLeft <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float alpha = Mathf.Clamp01(_lifeLeft / Mathf.Min(0.45f, _duration));
            if (_ringSr != null)
            {
                _ringSr.transform.Rotate(0f, 0f, -260f * Time.deltaTime);
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 16f);
                _ringSr.transform.localScale = new Vector3(_radius * 1.35f * pulse, _radius * 1.35f * pulse, 1f);
                _ringSr.color = new Color(0.78f, 0.34f, 1.0f, 0.74f * alpha);
            }
            if (_coreSr != null)
                _coreSr.color = new Color(0.05f, 0.02f, 0.09f, 0.92f * alpha);

            if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                return;

            _pulseTimer -= Time.deltaTime;
            bool doCrushPulse = false;
            if (_pulseTimer <= 0f)
            {
                _pulseTimer = 0.45f;
                doCrushPulse = true;
            }

            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, _radius);
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null) continue;
                var ce = col.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && ce != _owner && (_owner == null || !_owner.IsSameTeam(ce)))
                {
                    Vector2 delta = (Vector2)transform.position - (Vector2)ce.transform.position;
                    float dist = delta.magnitude;
                    if (dist > 0.25f)
                    {
                        float strength = Mathf.Lerp(10.8f, 4.8f, Mathf.Clamp01(dist / _radius));
                        ce.transform.position += (Vector3)(delta.normalized * (strength * Time.deltaTime));
                    }
                    if (doCrushPulse && dist <= _radius * 0.72f)
                    {
                        ce.TakeDamage(8f, _owner, Vector2.zero, isStormDamage: false);
                        Projectile.SpawnImpactSparks(ce.transform.position, delta.normalized, new Color(0.78f, 0.34f, 1.0f), 3);
                    }
                    continue;
                }

                if (doCrushPulse)
                {
                    var dp = col.GetComponent<DestructibleProp>();
                    if (dp != null && dp.currentHealth > 0f)
                    {
                        dp.TakeDamage(160f, fromNetwork: false, isExplosive: true, attacker: _owner);
                        Projectile.SpawnImpactSparks(col.ClosestPoint(transform.position), Vector2.up, new Color(0.78f, 0.34f, 1.0f), 3);
                        continue;
                    }
                    var sh = col.GetComponent<DeployableShield>();
                    if (sh != null)
                    {
                        sh.TakeDamage(160f);
                        Projectile.SpawnImpactSparks(col.ClosestPoint(transform.position), Vector2.up, new Color(0.78f, 0.34f, 1.0f), 3);
                    }
                }
            }
        }
    }

    public class FireHazardZone : MonoBehaviour
    {
        public static readonly List<FireHazardZone> ActiveZones = new List<FireHazardZone>(16);
        public float Radius => _radius;
        public CharacterEntity Owner => _owner;

        public bool ContainsPoint(Vector2 worldPos) =>
            ((Vector2)transform.position - worldPos).sqrMagnitude <= _radius * _radius;

        private CharacterEntity _owner;
        private float _radius;
        private float _dps;
        private float _lifeLeft;
        private float _totalDuration = 4.5f;
        private float _tickTimer;
        private float _emberAccum;
        private float _emberBedPhase;
        private SpriteRenderer _scorchSr;
        private SpriteRenderer _emberBedSr;

        private struct FlameLick
        {
            public Transform root;
            public SpriteRenderer outerSr;
            public SpriteRenderer coreSr;
            public Vector2 baseScale;
            public float speed;
            public float phase;
            public float swayAmp;
        }
        private readonly List<FlameLick> _flames = new List<FlameLick>(9);

        private void OnEnable()
        {
            if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        public void Initialize(CharacterEntity owner, float radius, float dps, float duration)
        {
            _owner = owner;
            _radius = Mathf.Max(0.8f, radius);
            _dps = dps;
            _totalDuration = Mathf.Max(0.4f, duration);
            _lifeLeft = _totalDuration;
            _emberBedPhase = Random.Range(0f, Mathf.PI * 2f);
            BuildVisuals();
        }

        private void BuildVisuals()
        {
            if (_scorchSr == null)
            {
                GameObject scorch = new GameObject("FireScorch");
                scorch.transform.SetParent(transform, false);
                scorch.transform.localScale = new Vector3(_radius * 2.15f, _radius * 2.15f, 1f);
                _scorchSr = scorch.AddComponent<SpriteRenderer>();
                _scorchSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                _scorchSr.color = new Color(0.08f, 0.04f, 0.02f, 0.72f);
                _scorchSr.sortingOrder = 3;
            }

            if (_emberBedSr == null)
            {
                GameObject bed = new GameObject("FireEmberBed");
                bed.transform.SetParent(transform, false);
                bed.transform.localScale = new Vector3(_radius * 1.95f, _radius * 1.95f, 1f);
                _emberBedSr = bed.AddComponent<SpriteRenderer>();
                _emberBedSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                _emberBedSr.color = new Color(1.0f, 0.30f, 0.03f, 0.62f);
                _emberBedSr.sortingOrder = 5;
            }

            _flames.Clear();
            int count = Mathf.Clamp(Mathf.RoundToInt(_radius * 3.0f), 6, 10);
            for (int i = 0; i < count; i++)
            {
                bool centerLick = i == 0;
                float ang = centerLick ? 0f : ((i - 1) / (float)(count - 1)) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float dist = centerLick ? 0f : Random.Range(0.28f, 0.68f) * _radius;
                Vector2 localPos = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;

                GameObject fGo = new GameObject($"Flame_{i}");
                fGo.transform.SetParent(transform, false);
                fGo.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
                float sz = centerLick ? _radius * 0.68f : Random.Range(_radius * 0.42f, _radius * 0.62f);
                Vector2 baseScale = new Vector2(sz * 0.92f, sz * 1.48f);
                fGo.transform.localScale = new Vector3(baseScale.x, baseScale.y, 1f);

                var outerSr = fGo.AddComponent<SpriteRenderer>();
                outerSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                outerSr.color = new Color(1.0f, 0.36f, 0.04f, 0.88f);
                outerSr.sortingOrder = 11;

                GameObject cGo = new GameObject($"FlameCore_{i}");
                cGo.transform.SetParent(fGo.transform, false);
                cGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                cGo.transform.localScale = new Vector3(0.56f, 0.64f, 1f);
                var coreSr = cGo.AddComponent<SpriteRenderer>();
                coreSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                coreSr.color = new Color(1.0f, 0.92f, 0.32f, 0.96f);
                coreSr.sortingOrder = 12;

                _flames.Add(new FlameLick
                {
                    root = fGo.transform,
                    outerSr = outerSr,
                    coreSr = coreSr,
                    baseScale = baseScale,
                    speed = Random.Range(9.5f, 15.5f),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    swayAmp = Random.Range(5f, 12f)
                });
            }
        }

        private void Update()
        {
            _lifeLeft -= Time.deltaTime;
            if (_lifeLeft <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float fade = Mathf.Clamp01(_lifeLeft / Mathf.Min(1.35f, _totalDuration * 0.45f));
            float tNow = Time.time;

            if (_scorchSr != null)
                _scorchSr.color = new Color(0.08f, 0.04f, 0.02f, 0.68f * Mathf.Clamp01(_lifeLeft / 0.85f));

            if (_emberBedSr != null)
            {
                float bedPulse = 0.95f + 0.07f * Mathf.Sin(tNow * 11f + _emberBedPhase);
                _emberBedSr.transform.localScale = new Vector3(_radius * 1.95f * bedPulse, _radius * 1.95f * bedPulse, 1f);
                _emberBedSr.color = new Color(1.0f, 0.32f + 0.08f * Mathf.Sin(tNow * 16f), 0.03f, (0.56f + 0.14f * Mathf.Sin(tNow * 14f)) * fade);
            }

            for (int i = 0; i < _flames.Count; i++)
            {
                var fl = _flames[i];
                if (fl.root == null) continue;
                float w1 = Mathf.Sin(tNow * fl.speed + fl.phase);
                float w2 = Mathf.Sin(tNow * (fl.speed * 1.73f) + fl.phase * 1.7f);
                float sx = fl.baseScale.x * (0.88f + 0.18f * w2) * Mathf.Lerp(0.65f, 1f, fade);
                float sy = fl.baseScale.y * (0.86f + 0.28f * (0.5f + 0.5f * w1)) * Mathf.Lerp(0.45f, 1f, fade);
                fl.root.localScale = new Vector3(sx, sy, 1f);
                fl.root.localRotation = Quaternion.Euler(0f, 0f, w2 * fl.swayAmp);
                if (fl.outerSr != null)
                    fl.outerSr.color = Color.Lerp(new Color(1.0f, 0.26f, 0.02f, 0.86f * fade), new Color(1.0f, 0.54f, 0.08f, 0.92f * fade), 0.5f + 0.5f * w1);
                if (fl.coreSr != null)
                    fl.coreSr.color = Color.Lerp(new Color(1.0f, 0.80f, 0.18f, 0.92f * fade), new Color(1.0f, 0.98f, 0.58f, 0.98f * fade), 0.5f + 0.5f * w2);
            }

            _emberAccum += Time.deltaTime;
            if (_emberAccum >= 0.09f)
            {
                _emberAccum = 0f;
                var viewer = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
                if (viewer == null || ((Vector2)viewer.transform.position - (Vector2)transform.position).sqrMagnitude <= 900f)
                {
                    Vector2 spPos = (Vector2)transform.position + Random.insideUnitCircle * (_radius * 0.72f);
                    bool isSmoke = Random.value < 0.24f;
                    if (isSmoke)
                    {
                        var sm = QuickParticle.Rent(spPos, Quaternion.identity, new Vector3(0.55f, 0.55f, 1f),
                            ProceduralAssetFactory.SoftGlowSprite, new Color(0.14f, 0.12f, 0.11f, 0.36f * fade), 13);
                        sm.velocity = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(1.4f, 2.6f));
                        sm.lifetime = Random.Range(0.35f, 0.60f);
                        sm.scaleRate = 0.65f;
                        sm.drag = 2.2f;
                    }
                    else
                    {
                        Color ec = Random.value < 0.5f ? new Color(1f, 0.88f, 0.26f, 0.95f * fade) : new Color(1f, 0.44f, 0.08f, 0.90f * fade);
                        var em = QuickParticle.Rent(spPos, Quaternion.identity, new Vector3(0.18f, 0.18f, 1f),
                            ProceduralAssetFactory.SoftGlowSprite, ec, 18);
                        em.velocity = new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(2.2f, 4.4f));
                        em.lifetime = Random.Range(0.24f, 0.46f);
                        em.drag = 3f;
                    }
                }
            }

            _tickTimer -= Time.deltaTime;
            if (_tickTimer > 0f) return;
            _tickTimer = 0.35f;

            if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                return;

            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, _radius);
            for (int i = 0; i < cols.Length; i++)
            {
                var ce = cols[i].GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive && (_owner == null || ce == _owner || !_owner.IsSameTeam(ce)))
                    ce.ApplyBurn(_dps, 2.0f, _owner);

                var prop = cols[i].GetComponent<DestructibleProp>();
                if (prop != null)
                    prop.TakeDamage(_dps * 0.4f, fromNetwork: false, isExplosive: false, attacker: _owner);
            }
        }
    }

    /// <summary>
    /// Lightweight self-destroying 2D particle for sparks and ejected shell casings.
    /// </summary>
    public class QuickParticle : MonoBehaviour
    {
        public Vector2 velocity;
        public float angularVelocity;
        public float drag = 6f;
        public float lifetime = 0.25f;
        public float scaleRate = 0f;

        private static readonly Queue<QuickParticle> _pool = new Queue<QuickParticle>(160);
        private float _age;
        private SpriteRenderer _sr;
        private Color _startColor;
        private bool _isPooled;

        public static QuickParticle Rent(Vector2 pos, Quaternion rot, Vector3 scale, Sprite sprite, Color color, int sortingOrder)
        {
            QuickParticle fx = null;
            while (_pool.Count > 0 && fx == null)
                fx = _pool.Dequeue();

            if (fx == null)
            {
                GameObject sp = new GameObject("ImpactSpark");
                DontDestroyOnLoad(sp);
                fx = sp.AddComponent<QuickParticle>();
                fx._sr = sp.AddComponent<SpriteRenderer>();
                fx._isPooled = true;
            }

            fx.transform.SetPositionAndRotation(pos, rot);
            fx.transform.localScale = scale;
            fx._sr.sprite = sprite;
            fx._sr.color = color;
            fx._sr.sortingOrder = sortingOrder;
            fx._startColor = color;
            fx._age = 0f;
            fx.angularVelocity = 0f;
            fx.scaleRate = 0f;
            fx.gameObject.SetActive(true);
            return fx;
        }

        private void Awake()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _startColor = _sr.color;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                if (_isPooled && _pool.Count < 160)
                {
                    gameObject.SetActive(false);
                    _pool.Enqueue(this);
                }
                else
                {
                    Destroy(gameObject);
                }
                return;
            }

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity = Vector2.Lerp(velocity, Vector2.zero, Time.deltaTime * drag);
            if (Mathf.Abs(angularVelocity) > 0.01f)
                transform.Rotate(0f, 0f, angularVelocity * Time.deltaTime);
            if (Mathf.Abs(scaleRate) > 0.001f)
            {
                Vector3 s = transform.localScale + Vector3.one * (scaleRate * Time.deltaTime);
                if (s.x > 0.02f && s.y > 0.02f)
                    transform.localScale = s;
            }

            if (_sr != null)
            {
                Color c = _startColor;
                c.a = _startColor.a * (1f - _age / lifetime);
                _sr.color = c;
            }
        }
    }

    public class ExplosionScorchFade : MonoBehaviour
    {
        private float _life;
        private float _age;
        private SpriteRenderer _sr;
        private float _startAlpha;

        public void Init(float life)
        {
            _life = Mathf.Max(0.5f, life);
            _sr = GetComponent<SpriteRenderer>();
            _startAlpha = _sr != null ? _sr.color.a : 0.5f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _life)
            {
                Destroy(gameObject);
                return;
            }
            if (_sr != null && _age > _life * 0.5f)
            {
                float t = (_age - _life * 0.5f) / (_life * 0.5f);
                Color c = _sr.color;
                c.a = Mathf.Lerp(_startAlpha, 0f, t);
                _sr.color = c;
            }
        }
    }

    public class ExplosionVfxRunner : MonoBehaviour
    {
        private float _radius;
        private Color _color;
        private float _age;
        private const float TotalDuration = 0.85f;

        private SpriteRenderer _coreSr;
        private SpriteRenderer _fireSr;
        private SpriteRenderer _ringSr;
        private SpriteRenderer[] _smokeSrs;
        private Vector2[] _smokeDirs;

        public void Init(float radius, Color color)
        {
            _radius = Mathf.Max(0.8f, radius);
            _color = color;

            _coreSr = CreateLayer("CoreFlash", ProceduralAssetFactory.CircleSprite, Color.white, 28, 0.4f);
            _fireSr = CreateLayer("Fireball", ProceduralAssetFactory.SoftGlowSprite, _color, 26, 0.8f);
            _ringSr = CreateLayer("ShockwaveRing", ProceduralAssetFactory.CircleOutlineSprite, Color.Lerp(_color, Color.white, 0.55f), 27, 0.3f);

            _smokeSrs = new SpriteRenderer[4];
            _smokeDirs = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                float ang = (i * 90f + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
                _smokeDirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                _smokeSrs[i] = CreateLayer($"Smoke_{i}", ProceduralAssetFactory.SoftGlowSprite, new Color(0.16f, 0.15f, 0.15f, 0.65f), 24, _radius * 0.7f);
            }
        }

        private SpriteRenderer CreateLayer(string n, Sprite sprite, Color col, int order, float initScale)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(initScale, initScale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = col;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= TotalDuration)
            {
                Destroy(gameObject);
                return;
            }

            // 1. Core Flash (0 .. 0.12s)
            if (_coreSr != null)
            {
                float tCore = Mathf.Clamp01(_age / 0.12f);
                float sc = Mathf.Lerp(_radius * 0.6f, _radius * 1.4f, tCore);
                _coreSr.transform.localScale = new Vector3(sc, sc, 1f);
                _coreSr.color = new Color(1f, 0.98f, 0.88f, (1f - tCore) * 0.95f);
            }

            // 2. Fireball (0 .. 0.32s)
            if (_fireSr != null)
            {
                float tFire = Mathf.Clamp01(_age / 0.32f);
                float ease = 1f - (1f - tFire) * (1f - tFire);
                float sc = Mathf.Lerp(_radius * 0.5f, _radius * 2.5f, ease);
                _fireSr.transform.localScale = new Vector3(sc, sc, 1f);
                Color c = Color.Lerp(_color, new Color(0.25f, 0.12f, 0.08f), tFire * 0.7f);
                c.a = (1f - tFire) * 0.92f;
                _fireSr.color = c;
            }

            // 3. Shockwave Ring (0 .. 0.28s)
            if (_ringSr != null)
            {
                float tRing = Mathf.Clamp01(_age / 0.28f);
                float ease = 1f - (1f - tRing) * (1f - tRing);
                float sc = Mathf.Lerp(_radius * 0.4f, _radius * 2.9f, ease);
                _ringSr.transform.localScale = new Vector3(sc, sc, 1f);
                Color c = Color.Lerp(_color, Color.white, 0.5f);
                c.a = (1f - tRing) * 0.85f;
                _ringSr.color = c;
            }

            // 4. Smoke Plumes (0 .. 0.85s)
            if (_smokeSrs != null)
            {
                float tSmoke = Mathf.Clamp01(_age / TotalDuration);
                for (int i = 0; i < _smokeSrs.Length; i++)
                {
                    if (_smokeSrs[i] == null) continue;
                    Vector3 offset = (Vector3)(_smokeDirs[i] * (_radius * 0.65f * tSmoke));
                    _smokeSrs[i].transform.localPosition = offset;
                    float sc = Mathf.Lerp(_radius * 0.8f, _radius * 2.1f, tSmoke);
                    _smokeSrs[i].transform.localScale = new Vector3(sc, sc, 1f);
                    Color c = _smokeSrs[i].color;
                    c.a = (1f - tSmoke) * 0.58f;
                    _smokeSrs[i].color = c;
                }
            }
        }
    }
}
