using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public class DestructibleProp : MonoBehaviour
    {
        private enum PropMaterial
        {
            Masonry,
            Wood,
            Metal,
            Glass,
            Barrel,
            Stone,
            Tree,
            Mushroom,
            Crystal,
            Lamp
        }

        public float maxHealth = 120f;
        public float currentHealth = 120f;
        public bool blocksLineOfSight = true;
        public bool isGlassWindow;
        public bool isBreachableStructure;
        public bool isExplosiveBarrel;

        private SpriteRenderer _sr;
        private SpriteRenderer _crackSr;
        private Color _baseColor;
        private Color _damagedColor;
        private PropMaterial _material;
        private GameObject _linkedCleanupObj;
        private Transform _visualShakeTarget;
        private SpriteRenderer _shakeSr;
        private Color _shakeBaseColor;
        private Vector3 _shakeBaseLocalPos;
        private bool _hasAccentColor;
        private Color _accentVfxColor;
        private int _crackStage;
        private float _flashTimer;
        private float _shakeTimer;
        private float _nextHitParticleTime;
        private float _nextBarrelSmokeTime;
        private bool _exploded;
        private bool _destroyedHandled;

        public void Init(
            float hp,
            SpriteRenderer sr,
            bool blocksLos = true,
            bool isGlass = false,
            bool breachable = false,
            bool explosiveBarrel = false,
            GameObject linkedCleanupObj = null,
            Transform visualShakeTarget = null,
            Color? accentVfxColor = null)
        {
            maxHealth = Mathf.Max(1f, hp);
            currentHealth = maxHealth;
            _sr = sr;
            if (_sr != null)
            {
                _baseColor = _sr.color;
                _damagedColor = _baseColor;
            }
            blocksLineOfSight = blocksLos;
            isGlassWindow = isGlass;
            isBreachableStructure = breachable;
            isExplosiveBarrel = explosiveBarrel;
            _linkedCleanupObj = linkedCleanupObj;
            _visualShakeTarget = visualShakeTarget;
            if (_visualShakeTarget != null)
            {
                _shakeBaseLocalPos = _visualShakeTarget.localPosition;
                _shakeSr = _visualShakeTarget.GetComponent<SpriteRenderer>();
                if (_shakeSr != null) _shakeBaseColor = _shakeSr.color;
            }
            if (accentVfxColor.HasValue)
            {
                _hasAccentColor = true;
                _accentVfxColor = accentVfxColor.Value;
            }
            _material = ResolveMaterial();
        }

        private PropMaterial ResolveMaterial()
        {
            if (isGlassWindow) return PropMaterial.Glass;
            if (isExplosiveBarrel) return PropMaterial.Barrel;
            string n = gameObject.name;
            if (n.IndexOf("Rock", System.StringComparison.OrdinalIgnoreCase) >= 0) return PropMaterial.Stone;
            if (n.IndexOf("Tree", System.StringComparison.OrdinalIgnoreCase) >= 0) return PropMaterial.Tree;
            if (n.IndexOf("Mushroom", System.StringComparison.OrdinalIgnoreCase) >= 0) return PropMaterial.Mushroom;
            if (n.IndexOf("Crystal", System.StringComparison.OrdinalIgnoreCase) >= 0) return PropMaterial.Crystal;
            if (n.IndexOf("Lamp", System.StringComparison.OrdinalIgnoreCase) >= 0) return PropMaterial.Lamp;

            if (_sr != null)
            {
                Sprite sp = _sr.sprite;
                if (sp == ProceduralAssetFactory.RockSprite) return PropMaterial.Stone;
                if (sp == ProceduralAssetFactory.BunkerWallTileSprite ||
                    sp == ProceduralAssetFactory.BunkerWallTileVertSprite ||
                    sp == ProceduralAssetFactory.BunkerDoorPanelSprite ||
                    sp == ProceduralAssetFactory.BunkerDoorPanelVertSprite)
                    return PropMaterial.Metal;

                if (sp == ProceduralAssetFactory.WoodDoorPanelSprite ||
                    sp == ProceduralAssetFactory.WoodDoorPanelVertSprite ||
                    sp == ProceduralAssetFactory.FurnitureCrateTileSprite)
                    return PropMaterial.Wood;
            }
            if (n.IndexOf("Furniture", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Crate", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return PropMaterial.Wood;

            return PropMaterial.Masonry;
        }

        private void EnsureCrackOverlay()
        {
            if (_crackSr != null || _sr == null) return;

            GameObject crackObj = new GameObject("DamageCrackOverlay");
            crackObj.transform.SetParent(_sr.transform, false);
            crackObj.transform.localPosition = Vector3.zero;
            crackObj.transform.localRotation = Quaternion.identity;
            crackObj.transform.localScale = Vector3.one;

            _crackSr = crackObj.AddComponent<SpriteRenderer>();
            _crackSr.sortingLayerID = _sr.sortingLayerID;
            _crackSr.sortingOrder = _sr.sortingOrder + 1;

            _crackSr.color = (_material == PropMaterial.Glass || _material == PropMaterial.Crystal)
                ? new Color(0.92f, 0.99f, 1f, 0.96f)
                : (_material == PropMaterial.Barrel ? new Color(1f, 0.92f, 0.85f, 0.92f) : Color.white);
        }

        private void ApplyCrackSpriteForStage(int stage)
        {
            if (_crackSr == null || _sr == null) return;
            bool isTiledRect = _sr.drawMode == SpriteDrawMode.Tiled || _sr.drawMode == SpriteDrawMode.Sliced;

            // IMPORTANT: Assign .sprite BEFORE setting .drawMode / .size, because changing .sprite
            // resets SpriteRenderer.size to the newly assigned sprite's default bounds.size.
            _crackSr.sprite = isTiledRect
                ? ProceduralAssetFactory.GetDamageCrackSprite(stage)
                : ProceduralAssetFactory.GetMaskedDamageCrackSprite(stage, _sr.sprite);

            if (isTiledRect)
            {
                _crackSr.drawMode = SpriteDrawMode.Tiled;
                _crackSr.tileMode = SpriteTileMode.Continuous;
                _crackSr.size = _sr.size;
            }
            else
            {
                _crackSr.drawMode = SpriteDrawMode.Simple;
            }
        }

        private void Update()
        {
            if (_sr == null || _destroyedHandled) return;

            float ratio = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                float ft = Mathf.Clamp01(_flashTimer / 0.075f);
                _sr.color = Color.Lerp(_damagedColor, Color.white, ft * 0.65f);
            }
            else if (_material == PropMaterial.Barrel && ratio < 0.55f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (10f + (1f - ratio) * 14f));
                _sr.color = Color.Lerp(_damagedColor, new Color(1f, 0.72f, 0.18f, _damagedColor.a), pulse * 0.45f);

                if (Time.time >= _nextBarrelSmokeTime && IsNearViewer(34f))
                {
                    _nextBarrelSmokeTime = Time.time + Mathf.Lerp(0.16f, 0.34f, ratio / 0.55f);
                    Vector2 p = (Vector2)transform.position + Random.insideUnitCircle * 0.28f;
                    var puff = QuickParticle.Rent(p, Quaternion.identity, new Vector3(0.45f, 0.45f, 1f),
                        ProceduralAssetFactory.SoftGlowSprite, new Color(0.22f, 0.20f, 0.19f, 0.55f), _sr.sortingOrder + 5);
                    puff.velocity = new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.9f, 1.8f));
                    puff.drag = 2.5f;
                    puff.scaleRate = 1.4f;
                    puff.lifetime = 0.42f;
                }
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float sNorm = Mathf.Clamp01(_shakeTimer / 0.12f);
                Vector3 jit = (Vector3)(Random.insideUnitCircle * (0.045f * sNorm));
                if (_crackSr != null)
                    _crackSr.transform.localPosition = jit;
                if (_visualShakeTarget != null)
                    _visualShakeTarget.localPosition = _shakeBaseLocalPos + jit * 2.1f;
            }
            else
            {
                if (_crackSr != null && _crackSr.transform.localPosition.sqrMagnitude > 0.00001f)
                    _crackSr.transform.localPosition = Vector3.zero;
                if (_visualShakeTarget != null && (_visualShakeTarget.localPosition - _shakeBaseLocalPos).sqrMagnitude > 0.00001f)
                    _visualShakeTarget.localPosition = _shakeBaseLocalPos;
            }
        }

        private CharacterEntity _lastAttacker;

        public void TakeDamage(float dmg, bool fromNetwork = false, bool isExplosive = false, CharacterEntity attacker = null)
        {
            if (currentHealth <= 0f || _destroyedHandled) return;
            if (attacker != null) _lastAttacker = attacker;
            if (isExplosive && isBreachableStructure)
                dmg *= 2.5f;

            currentHealth -= dmg;
            float ratio = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));

            if (_sr != null)
            {
                _damagedColor = ComputeDamagedColor(ratio);
                _flashTimer = 0.075f;
                _sr.color = Color.Lerp(_damagedColor, Color.white, 0.65f);

                if (_shakeSr != null && _material == PropMaterial.Tree)
                {
                    Color driedFoliage = Color.Lerp(_shakeBaseColor, new Color(0.45f, 0.34f, 0.16f, _shakeBaseColor.a), 0.58f);
                    Color targetC = Color.Lerp(driedFoliage, _shakeBaseColor, 0.25f + 0.75f * ratio);
                    targetC.a = Mathf.Lerp(0.56f, _shakeBaseColor.a, ratio);
                    _shakeSr.color = targetC;
                }

                int newStage = ratio <= 0.26f ? 3 : (ratio <= 0.54f ? 2 : (ratio <= 0.80f ? 1 : 0));
                bool stageIncreased = newStage > _crackStage;
                if (newStage > 0)
                {
                    EnsureCrackOverlay();
                    if (_crackSr != null && stageIncreased)
                    {
                        _crackStage = newStage;
                        ApplyCrackSpriteForStage(_crackStage);
                        _shakeTimer = 0.12f;
                    }
                }
                if (_visualShakeTarget != null)
                    _shakeTimer = Mathf.Max(_shakeTimer, 0.10f);

                if (currentHealth > 0f && IsNearViewer(36f) && (stageIncreased || Time.time >= _nextHitParticleTime))
                {
                    _nextHitParticleTime = Time.time + 0.06f;
                    SpawnDamageChips(stageIncreased ? 5 : 2, stageIncreased);
                }
            }
#if UNITY_RELAY_ENABLED
            if (!fromNetwork && RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                RelayMatchSync.Instance.ReportPropDamage(transform.position, dmg);
            }
#endif
            if (currentHealth <= 0f)
            {
                _destroyedHandled = true;
                var creditedAttacker = attacker != null ? attacker : _lastAttacker;
                if (!fromNetwork && creditedAttacker != null && creditedAttacker.IsHumanPlayer)
                    ProgressionQuestSystem.RecordStructureDestroyed();
                if (isExplosiveBarrel && !_exploded)
                {
                    _exploded = true;
                    ExplodeBarrel(fromNetwork);
                }
                else
                {
                    SpawnDestructionParticles();
                }
                if (_linkedCleanupObj != null)
                    Destroy(_linkedCleanupObj);
                Destroy(gameObject);
            }
        }

        private Color ComputeDamagedColor(float ratio)
        {
            if (_material == PropMaterial.Glass || _material == PropMaterial.Crystal)
            {
                Color crackedIce = Color.Lerp(_baseColor, new Color(0.88f, 0.97f, 1f, _baseColor.a), 0.72f);
                return Color.Lerp(crackedIce, _baseColor, 0.20f + 0.80f * ratio);
            }
            if (_material == PropMaterial.Barrel)
            {
                Color hotRed = new Color(1f, 0.34f, 0.08f, _baseColor.a);
                return Color.Lerp(hotRed, _baseColor, ratio);
            }

            Color charredTone = Color.Lerp(_baseColor, new Color(0.14f, 0.11f, 0.10f, _baseColor.a), 0.78f);
            Color baseLerp = Color.Lerp(charredTone, _baseColor, 0.14f + 0.86f * ratio);
            if (ratio < 0.32f)
            {
                float crit = 1f - ratio / 0.32f;
                baseLerp = Color.Lerp(baseLerp, new Color(0.28f, 0.12f, 0.10f, _baseColor.a), crit * 0.35f);
            }
            return baseLerp;
        }

        private bool IsNearViewer(float maxDist)
        {
            Vector2 viewer = Vector2.zero;
            var gm = GameManager.Instance;
            if (gm != null && gm.LocalPlayer != null && gm.LocalPlayer.IsAlive)
                viewer = gm.LocalPlayer.transform.position;
            else if (gm != null && gm.SpectateTarget != null && gm.SpectateTarget.IsAlive)
                viewer = gm.SpectateTarget.transform.position;
            else if (Camera.main != null)
                viewer = Camera.main.transform.position;
            return ((Vector2)transform.position - viewer).sqrMagnitude <= maxDist * maxDist;
        }

        private Vector2 GetPropHalfExtents()
        {
            if (_sr == null) return new Vector2(0.45f, 0.45f);
            Vector2 ext = _sr.bounds.extents;
            if (_material == PropMaterial.Tree && _shakeSr != null)
                ext = Vector2.Max(ext, new Vector2(0.75f, 0.75f));
            return new Vector2(Mathf.Clamp(ext.x, 0.18f, 3.2f), Mathf.Clamp(ext.y, 0.18f, 3.2f));
        }

        private Color GetChunkColor(int index)
        {
            return _material switch
            {
                PropMaterial.Glass => index % 2 == 0
                    ? new Color(0.76f, 0.96f, 1.0f, 0.92f)
                    : new Color(0.95f, 0.99f, 1.0f, 0.95f),
                PropMaterial.Crystal => index % 2 == 0
                    ? _baseColor
                    : Color.Lerp(_baseColor, Color.white, 0.55f),
                PropMaterial.Tree => (index % 3 == 0 || !_hasAccentColor)
                    ? Color.Lerp(_baseColor, new Color(0.56f, 0.36f, 0.18f), 0.45f)
                    : Color.Lerp(_accentVfxColor, new Color(0.24f, 0.62f, 0.24f), 0.35f),
                PropMaterial.Mushroom => index % 2 == 0
                    ? _baseColor
                    : Color.Lerp(_baseColor, new Color(0.95f, 0.92f, 0.86f), 0.45f),
                PropMaterial.Lamp => index % 2 == 0
                    ? (_hasAccentColor ? _accentVfxColor : new Color(1f, 0.86f, 0.42f))
                    : new Color(0.28f, 0.30f, 0.36f),
                PropMaterial.Stone => index % 3 == 0
                    ? Color.Lerp(_baseColor, Color.white, 0.22f)
                    : Color.Lerp(_baseColor, new Color(0.22f, 0.22f, 0.25f), 0.45f),
                PropMaterial.Wood => index % 2 == 0
                    ? Color.Lerp(_baseColor, new Color(0.56f, 0.36f, 0.18f), 0.55f)
                    : Color.Lerp(_baseColor, new Color(0.82f, 0.64f, 0.40f), 0.45f),
                PropMaterial.Metal => index % 3 == 0
                    ? new Color(0.68f, 0.74f, 0.82f)
                    : Color.Lerp(_baseColor, new Color(0.28f, 0.32f, 0.38f), 0.55f),
                PropMaterial.Barrel => index % 2 == 0
                    ? new Color(0.84f, 0.20f, 0.12f)
                    : new Color(0.22f, 0.20f, 0.20f),
                _ => index % 3 == 0
                    ? Color.Lerp(_baseColor, new Color(0.55f, 0.52f, 0.48f), 0.55f)
                    : Color.Lerp(_baseColor, new Color(0.26f, 0.22f, 0.20f), 0.35f)
            };
        }

        private Color GetDustColor()
        {
            return _material switch
            {
                PropMaterial.Glass => new Color(0.84f, 0.96f, 1.0f, 0.45f),
                PropMaterial.Crystal => new Color(_baseColor.r, _baseColor.g, _baseColor.b, 0.52f),
                PropMaterial.Tree => _hasAccentColor
                    ? new Color(_accentVfxColor.r * 0.65f, Mathf.Max(0.45f, _accentVfxColor.g * 0.85f), _accentVfxColor.b * 0.65f, 0.52f)
                    : new Color(0.32f, 0.58f, 0.26f, 0.52f),
                PropMaterial.Mushroom => new Color(_baseColor.r, _baseColor.g, _baseColor.b, 0.56f),
                PropMaterial.Lamp => new Color(1f, 0.90f, 0.45f, 0.50f),
                PropMaterial.Stone => Color.Lerp(_baseColor, new Color(0.56f, 0.56f, 0.58f), 0.50f) * new Color(1f, 1f, 1f, 0.56f),
                PropMaterial.Wood => new Color(0.78f, 0.66f, 0.48f, 0.50f),
                PropMaterial.Metal => new Color(0.45f, 0.48f, 0.54f, 0.52f),
                PropMaterial.Barrel => new Color(0.24f, 0.20f, 0.18f, 0.62f),
                _ => new Color(0.62f, 0.58f, 0.52f, 0.54f)
            };
        }

        private void SpawnDamageChips(int count, bool withDust)
        {
            Vector2 center = transform.position;
            Vector2 ext = GetPropHalfExtents();
            int order = _sr != null ? Mathf.Max(_sr.sortingOrder + 8, _material == PropMaterial.Tree ? 32 : 16) : 16;

            for (int i = 0; i < count; i++)
            {
                Vector2 spawnPos = center + new Vector2(Random.Range(-ext.x * 0.75f, ext.x * 0.75f), Random.Range(-ext.y * 0.75f, ext.y * 0.75f));
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                float scale = Random.Range(0.11f, 0.20f);
                Vector3 sc = (_material == PropMaterial.Wood || _material == PropMaterial.Tree)
                    ? new Vector3(scale * 1.45f, scale * 0.65f, 1f)
                    : new Vector3(scale, scale, 1f);

                var fx = QuickParticle.Rent(spawnPos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), sc,
                    ProceduralAssetFactory.DebrisChunkSprite, GetChunkColor(i), order);
                fx.velocity = dir * Random.Range(2.4f, 5.4f);
                fx.angularVelocity = Random.Range(-480f, 480f);
                fx.drag = 7.5f;
                fx.lifetime = Random.Range(0.18f, 0.30f);
            }

            if (withDust)
            {
                Vector2 dustPos = center + new Vector2(Random.Range(-ext.x * 0.4f, ext.x * 0.4f), Random.Range(-ext.y * 0.4f, ext.y * 0.4f));
                var dust = QuickParticle.Rent(dustPos, Quaternion.identity, new Vector3(0.75f, 0.75f, 1f),
                    ProceduralAssetFactory.SoftGlowSprite, GetDustColor(), order - 1);
                dust.velocity = Random.insideUnitCircle * 0.8f;
                dust.drag = 3.5f;
                dust.scaleRate = 2.0f;
                dust.lifetime = 0.32f;
            }
        }

        private void SpawnDestructionParticles()
        {
            if (!IsNearViewer(44f)) return;

            Vector2 center = transform.position;
            Vector2 ext = GetPropHalfExtents();
            float span = Mathf.Max(ext.x, ext.y) * 2f;
            int order = _sr != null ? Mathf.Max(_sr.sortingOrder + 10, _material == PropMaterial.Tree ? 33 : 18) : 18;

            if (_material == PropMaterial.Glass || _material == PropMaterial.Crystal || _material == PropMaterial.Lamp)
                SoundLibrary.PlaySpatial("glass_break", center, 28f, 0.56f, 0.08f);
            else if (_material != PropMaterial.Barrel)
                SoundLibrary.PlaySpatial("wall_break", center, 30f, 0.58f, 0.08f);

            int dustCount = Mathf.Clamp(Mathf.RoundToInt(2.5f + span * 0.85f), 3, 7);
            Color dustCol = GetDustColor();
            for (int i = 0; i < dustCount; i++)
            {
                float t = dustCount > 1 ? (i / (float)(dustCount - 1)) - 0.5f : 0f;
                Vector2 offset = new Vector2(
                    ext.x > ext.y ? t * ext.x * 1.6f : Random.Range(-ext.x * 0.5f, ext.x * 0.5f),
                    ext.y > ext.x ? t * ext.y * 1.6f : Random.Range(-ext.y * 0.5f, ext.y * 0.5f));
                float sz = Random.Range(0.85f, 1.45f);
                var dust = QuickParticle.Rent(center + offset, Quaternion.identity, new Vector3(sz, sz, 1f),
                    ProceduralAssetFactory.SoftGlowSprite, dustCol, order - 1);
                dust.velocity = Random.insideUnitCircle * Random.Range(0.6f, 2.0f);
                dust.drag = 3.2f;
                dust.scaleRate = Random.Range(2.1f, 3.1f);
                dust.lifetime = Random.Range(0.38f, 0.56f);
            }

            int chunkCount = Mathf.Clamp(Mathf.RoundToInt(8f + span * 1.6f), 9, 18);
            for (int i = 0; i < chunkCount; i++)
            {
                Vector2 spawnPos = center + new Vector2(Random.Range(-ext.x * 0.85f, ext.x * 0.85f), Random.Range(-ext.y * 0.85f, ext.y * 0.85f));
                Vector2 outward = (spawnPos - center);
                if (outward.sqrMagnitude < 0.02f) outward = Random.insideUnitCircle;
                Vector2 dir = (outward.normalized * 0.55f + Random.insideUnitCircle * 0.75f).normalized;

                float baseSz = Random.Range(0.16f, 0.32f);
                Vector3 sc = _material switch
                {
                    PropMaterial.Wood or PropMaterial.Tree => new Vector3(baseSz * 1.65f, baseSz * 0.62f, 1f),
                    PropMaterial.Glass or PropMaterial.Crystal => new Vector3(baseSz * 1.15f, baseSz * 0.72f, 1f),
                    _ => new Vector3(baseSz, baseSz * Random.Range(0.75f, 1.15f), 1f)
                };

                var chunk = QuickParticle.Rent(spawnPos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), sc,
                    ProceduralAssetFactory.DebrisChunkSprite, GetChunkColor(i), order);
                chunk.velocity = dir * Random.Range(3.2f, 7.8f);
                chunk.angularVelocity = Random.Range(-560f, 560f);
                chunk.drag = Random.Range(4.8f, 6.8f);
                chunk.lifetime = Random.Range(0.36f, 0.64f);
            }

            if (_material == PropMaterial.Metal || _material == PropMaterial.Lamp)
                Projectile.SpawnImpactSparks(center, Vector2.up, new Color(1f, 0.82f, 0.30f), 9);
            else if (_material == PropMaterial.Glass || _material == PropMaterial.Crystal)
                Projectile.SpawnImpactSparks(center, Vector2.up, _material == PropMaterial.Crystal ? _baseColor : new Color(0.80f, 0.97f, 1f), 8);
            else
                Projectile.SpawnImpactSparks(center, Vector2.up, GetChunkColor(0), 5);
        }

        private void ExplodeBarrel(bool fromNetwork)
        {
            Vector2 pos = transform.position;
            const float radius = 3.8f;
            Projectile.SpawnImpactSparks(pos, Vector2.up, new Color(1f, 0.52f, 0.14f), 16);
            SpawnDestructionParticles();
            SoundLibrary.PlaySpatial("explosion", pos, 32f, 0.78f, 0.1f);

            // Visual blast ring
            GameObject ring = new GameObject("BarrelBlastRing");
            ring.transform.position = pos;
            ring.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            rsr.color = new Color(1f, 0.42f, 0.10f, 0.65f);
            rsr.sortingOrder = 18;
            Destroy(ring, 0.22f);

            var hits = Physics2D.OverlapCircleAll(pos, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null || h.gameObject == gameObject) continue;
                float dist = Vector2.Distance(pos, h.transform.position);
                float falloff = Mathf.Clamp01(1f - dist / radius);

                var dp = h.GetComponent<DestructibleProp>();
                if (dp != null && dp.currentHealth > 0f)
                {
                    dp.TakeDamage(170f * Mathf.Max(0.45f, falloff), fromNetwork, isExplosive: true, _lastAttacker);
                    continue;
                }

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive)
                {
                    float barrelDmg = 90f * Mathf.Max(0.35f, falloff);
                    bool isAuthority = NetworkSessionManager.Instance == null ||
                        NetworkSessionManager.Instance.Role != NetSessionRole.Client ||
                        GameManager.Instance == null || GameManager.Instance.IsLobbyDemo;
                    if (isAuthority)
                    {
                        bool blocked = ce.TryBlockIncomingAttack(pos, barrelDmg, isExplosion: true, null, isVisualOnly: false, out float bleedDmg);
                        if (!blocked || bleedDmg > 0.5f)
                            ce.TakeDamage(blocked ? bleedDmg : barrelDmg, null, Vector2.zero, isStormDamage: false);
                    }
                    else
                    {
                        ce.TryBlockIncomingAttack(pos, barrelDmg, isExplosion: true, null, isVisualOnly: true, out _);
                    }
                }
            }
        }
    }

    public class StealthBush : MonoBehaviour
    {
        public static readonly List<StealthBush> ActiveBushes = new List<StealthBush>(64);
        private SpriteRenderer _sr;

        private void OnEnable()
        {
            if (!ActiveBushes.Contains(this)) ActiveBushes.Add(this);
        }

        private void OnDisable()
        {
            ActiveBushes.Remove(this);
        }

        public void Init(SpriteRenderer sr)
        {
            _sr = sr;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var ce = other.GetComponent<CharacterEntity>();
            if (ce != null)
            {
                ce.SetInBushCount(1);
                if (ce.IsHumanPlayer && _sr != null)
                {
                    Color c = _sr.color;
                    c.a = 0.48f;
                    _sr.color = c;
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var ce = other.GetComponent<CharacterEntity>();
            if (ce != null)
            {
                ce.SetInBushCount(-1);
                if (ce.IsHumanPlayer && _sr != null)
                {
                    Color c = _sr.color;
                    c.a = 0.92f;
                    _sr.color = c;
                }
            }
        }
    }

    public class HouseDoor : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        private Transform _hinge;
        private Collider2D _solidCol;
        private GameObject _promptBadge;
        private TextMesh _promptTextMesh;
        private bool _lastPromptController;
        private Coroutine _swingRoutine;

        public void Init(Transform hinge, Collider2D solidCol, GameObject promptBadge = null)
        {
            _hinge = hinge;
            _solidCol = solidCol;
            _promptBadge = promptBadge;
            _promptTextMesh = promptBadge != null ? promptBadge.GetComponent<TextMesh>() : null;
            _lastPromptController = InputAdapter.IsUsingController;
            if (_promptTextMesh != null)
                _promptTextMesh.text = InputAdapter.GetPromptTag(BindableAction.Interact);
        }

        private void Update()
        {
            if (IsOpen || _promptTextMesh == null) return;
            _lastPromptController = InputAdapter.IsUsingController;
            string tag = InputAdapter.GetPromptTag(BindableAction.Interact);
            if (_promptTextMesh.text != tag)
                _promptTextMesh.text = tag;
        }

        public string GetPromptLabel() => IsOpen ? "[E] Tür schließen" : "[E] Tür öffnen";

        public void Toggle(bool playSound = true, bool fromNetwork = false)
        {
            IsOpen = !IsOpen;
            if (_solidCol != null) _solidCol.enabled = !IsOpen;
            if (_promptBadge != null) _promptBadge.SetActive(!IsOpen);
            if (playSound) SoundLibrary.PlaySpatial("door_open", transform.position, 14f, 0.45f, 0.08f);
            if (_swingRoutine != null) StopCoroutine(_swingRoutine);
            _swingRoutine = StartCoroutine(SwingRoutine(IsOpen ? 90f : 0f));
#if UNITY_RELAY_ENABLED
            if (!fromNetwork && RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                RelayMatchSync.Instance.ReportDoorToggle(transform.position, IsOpen);
            }
#endif
        }

        public void SetOpenFromNetwork(bool wantOpen)
        {
            if (IsOpen != wantOpen)
                Toggle(playSound: true, fromNetwork: true);
        }

        private System.Collections.IEnumerator SwingRoutine(float targetZ)
        {
            if (_hinge == null) yield break;
            Quaternion start = _hinge.localRotation;
            Quaternion end = Quaternion.Euler(0f, 0f, targetZ);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 8f;
                _hinge.localRotation = Quaternion.Slerp(start, end, Mathf.Clamp01(t));
                yield return null;
            }
            _hinge.localRotation = end;
            _swingRoutine = null;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsOpen) return;
            if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
                return;
            var ce = other.GetComponent<CharacterEntity>();
            if (ce != null && !ce.IsHumanPlayer)
            {
                Toggle(playSound: false);
            }
        }
    }

    public class TreeCanopyFade : MonoBehaviour
    {
        private SpriteRenderer _canopyRenderer;
        private Color _normalColor;
        private Transform _localPlayer;

        public void Init(SpriteRenderer canopy)
        {
            _canopyRenderer = canopy;
            _normalColor = canopy.color;
        }

        private void Update()
        {
            if (_canopyRenderer == null) return;
            if (_localPlayer == null && GameManager.Instance != null && GameManager.Instance.LocalPlayer != null)
                _localPlayer = GameManager.Instance.LocalPlayer.transform;

            if (_localPlayer != null)
            {
                float d = Vector2.Distance(_localPlayer.position, transform.position);
                float targetAlpha = d < 2.6f ? 0.32f : 1.0f;
                Color c = _canopyRenderer.color;
                c.a = Mathf.MoveTowards(c.a, targetAlpha, Time.deltaTime * 5f);
                _canopyRenderer.color = c;
            }
        }
    }
}
