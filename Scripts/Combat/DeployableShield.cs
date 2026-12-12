using UnityEngine;

namespace CircleRoyale
{
    public class DeployableShield : MonoBehaviour
    {
        public float maxHealth = 260f;
        public float currentHealth = 260f;
        private SpriteRenderer _sr;
        private Color _baseColor;
        private CharacterEntity _owner;
        private bool _isTesla;
        private float _teslaTimer;

        public void Initialize(float hp, float width, Color tint, CharacterEntity owner = null, bool isTesla = false)
        {
            maxHealth = hp;
            currentHealth = hp;
            _owner = owner;
            _isTesla = isTesla;
            gameObject.tag = "Obstacle";

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ProceduralAssetFactory.ShieldPlaceableSprite;
            _sr.color = tint;
            _baseColor = tint;
            _sr.sortingOrder = 4;

            transform.localScale = new Vector3(width, 1.8f, 1f);
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.25f);
        }

        private void Update()
        {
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
            if (currentHealth <= 0f) return;
            currentHealth -= dmg;
            if (_sr != null)
            {
                float ratio = Mathf.Clamp01(currentHealth / maxHealth);
                _sr.color = Color.Lerp(new Color(0.8f, 0.2f, 0.2f), _baseColor, ratio);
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
                Destroy(gameObject);
            }
        }
    }
}
