using UnityEngine;

namespace CircleRoyale
{
    public class DeployableShield : MonoBehaviour
    {
        public float maxHealth = 260f;
        public float currentHealth = 260f;
        private SpriteRenderer _sr;
        private SpriteRenderer _crackSr;
        private Color _baseColor;
        private Color _damagedColor;
        private CharacterEntity _owner;
        private bool _isTesla;
        private float _teslaTimer;
        private int _crackStage;
        private float _flashTimer;
        private float _nextHitChipTime;
        private bool _destroyedHandled;

        public void Initialize(float hp, float width, Color tint, CharacterEntity owner = null, bool isTesla = false)
        {
            maxHealth = Mathf.Max(1f, hp);
            currentHealth = maxHealth;
            _owner = owner;
            _isTesla = isTesla;
            gameObject.tag = "Obstacle";

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ProceduralAssetFactory.ShieldPlaceableSprite;
            _sr.color = tint;
            _baseColor = tint;
            _damagedColor = tint;
            _sr.sortingOrder = 4;

            transform.localScale = new Vector3(width, 1.8f, 1f);
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.25f);
        }

        private void EnsureCrackOverlay()
        {
            if (_crackSr != null || _sr == null) return;
            GameObject crackObj = new GameObject("ShieldCrackOverlay");
            crackObj.transform.SetParent(transform, false);
            crackObj.transform.localPosition = Vector3.zero;
            crackObj.transform.localRotation = Quaternion.identity;

            float sx = Mathf.Max(0.2f, transform.localScale.x);
            float sy = Mathf.Max(0.2f, transform.localScale.y);
            crackObj.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);

            _crackSr = crackObj.AddComponent<SpriteRenderer>();
            _crackSr.sortingLayerID = _sr.sortingLayerID;
            _crackSr.sortingOrder = _sr.sortingOrder + 1;
            _crackSr.color = _isTesla ? new Color(0.84f, 0.98f, 1f, 0.95f) : Color.white;
        }

        private void ApplyCrackStage(int stage)
        {
            if (_crackSr == null || _sr == null) return;
            _crackSr.sprite = ProceduralAssetFactory.GetDamageCrackSprite(stage);
            _crackSr.drawMode = SpriteDrawMode.Tiled;
            _crackSr.tileMode = SpriteTileMode.Continuous;
            float sx = Mathf.Max(0.2f, transform.localScale.x);
            float sy = Mathf.Max(0.2f, transform.localScale.y);
            Vector2 localSz = _sr.sprite != null ? (Vector2)_sr.sprite.bounds.size : Vector2.one;
            _crackSr.size = new Vector2(Mathf.Max(0.25f, localSz.x * sx * 0.94f), Mathf.Max(0.18f, localSz.y * sy * 0.90f));
        }

        private void Update()
        {
            if (_sr != null && _flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                float ft = Mathf.Clamp01(_flashTimer / 0.07f);
                _sr.color = Color.Lerp(_damagedColor, Color.white, ft * 0.65f);
            }

            if (!_isTesla) return;
            _teslaTimer -= Time.deltaTime;
            if (_teslaTimer > 0f) return;
            _teslaTimer = 0.85f;

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 4.2f);
            bool isClient = NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;
            for (int i = 0; i < hits.Length; i++)
            {
                var ce = hits[i].GetComponent<CharacterEntity>();
                if (ce == null || !ce.IsAlive || ce == _owner || (_owner != null && _owner.IsSameTeam(ce))) continue;

                if (!isClient)
                {
                    ce.TakeDamage(10f, _owner, ((Vector2)ce.transform.position - (Vector2)transform.position).normalized * 1.4f, isStormDamage: false);
                    ce.ApplyFrostSlow(0.25f, 0.7f);
                }
                Projectile.SpawnLightningArc(transform.position, ce.transform.position, new Color(0.45f, 0.90f, 1f));
                SoundLibrary.PlaySpatial("shoot_tesla", transform.position, 20f, 0.35f, 0.08f);
                break;
            }
        }

        public void TakeDamage(float dmg, bool fromNetwork = false)
        {
            if (currentHealth <= 0f || _destroyedHandled) return;
            float absorbed = Mathf.Min(currentHealth, Mathf.Max(0f, dmg));
            bool isClient = NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo;
            if (_owner != null && _owner.IsHumanPlayer && (!fromNetwork || isClient) && absorbed > 0f)
                ProgressionQuestSystem.RecordShieldBlocked(absorbed);
            currentHealth -= dmg;
            float ratio = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));

            if (_sr != null)
            {
                Color critCol = _isTesla ? new Color(0.95f, 0.35f, 0.28f) : new Color(0.68f, 0.16f, 0.14f);
                _damagedColor = Color.Lerp(critCol, _baseColor, 0.15f + 0.85f * ratio);
                _flashTimer = 0.07f;
                _sr.color = Color.Lerp(_damagedColor, Color.white, 0.65f);

                int newStage = ratio <= 0.26f ? 3 : (ratio <= 0.54f ? 2 : (ratio <= 0.80f ? 1 : 0));
                if (newStage > 0)
                {
                    EnsureCrackOverlay();
                    if (_crackSr != null && newStage > _crackStage)
                    {
                        _crackStage = newStage;
                        ApplyCrackStage(_crackStage);
                    }
                }

                if (currentHealth > 0f && Time.time >= _nextHitChipTime)
                {
                    _nextHitChipTime = Time.time + 0.06f;
                    Color sparkCol = _isTesla ? new Color(0.45f, 0.92f, 1f) : Color.Lerp(_baseColor, Color.white, 0.35f);
                    Projectile.SpawnImpactSparks(transform.position, Vector2.up, sparkCol, 3);
                }
            }
#if UNITY_RELAY_ENABLED
            if (!fromNetwork && RelayMatchSync.Instance != null && NetworkSessionManager.Instance != null &&
                NetworkSessionManager.Instance.Role != NetSessionRole.Offline && GameManager.Instance != null && !GameManager.Instance.IsLobbyDemo)
            {
                RelayMatchSync.Instance.ReportShieldDamage(transform.position, dmg);
            }
#endif
            if (currentHealth <= 0f)
            {
                _destroyedHandled = true;
                SpawnDestructionFx();
                Destroy(gameObject);
            }
        }

        private void SpawnDestructionFx()
        {
            Vector2 pos = transform.position;
            Color sparkCol = _isTesla ? new Color(0.42f, 0.92f, 1f) : Color.Lerp(_baseColor, new Color(0.86f, 0.90f, 0.96f), 0.4f);
            SoundLibrary.PlaySpatial("shield_break", pos, 30f, 0.62f, 0.08f);
            Projectile.SpawnImpactSparks(pos, Vector2.up, sparkCol, 10);

            for (int i = 0; i < 3; i++)
            {
                Vector2 p = pos + Random.insideUnitCircle * 0.45f;
                var puff = QuickParticle.Rent(p, Quaternion.identity, new Vector3(0.95f, 0.95f, 1f),
                    ProceduralAssetFactory.SoftGlowSprite, new Color(sparkCol.r, sparkCol.g, sparkCol.b, 0.45f), 17);
                puff.velocity = Random.insideUnitCircle * 1.4f;
                puff.drag = 3.5f;
                puff.scaleRate = 2.4f;
                puff.lifetime = 0.40f;
            }

            for (int i = 0; i < 10; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                float sz = Random.Range(0.16f, 0.27f);
                Color chunkCol = i % 2 == 0 ? _baseColor : new Color(0.42f, 0.46f, 0.54f);
                var chunk = QuickParticle.Rent(pos + dir * Random.Range(0.05f, 0.35f),
                    Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), new Vector3(sz, sz * 0.85f, 1f),
                    ProceduralAssetFactory.DebrisChunkSprite, chunkCol, 18);
                chunk.velocity = dir * Random.Range(3.5f, 7.6f);
                chunk.angularVelocity = Random.Range(-540f, 540f);
                chunk.drag = 5.4f;
                chunk.lifetime = Random.Range(0.34f, 0.56f);
            }
        }
    }
}
