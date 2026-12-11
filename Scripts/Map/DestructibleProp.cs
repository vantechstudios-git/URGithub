using UnityEngine;

namespace CircleRoyale
{
    public class DestructibleProp : MonoBehaviour
    {
        public float maxHealth = 120f;
        public float currentHealth = 120f;
        public bool blocksLineOfSight = true;
        public bool isGlassWindow;
        public bool isBreachableStructure;
        public bool isExplosiveBarrel;

        private SpriteRenderer _sr;
        private Color _baseColor;
        private bool _exploded;

        public void Init(float hp, SpriteRenderer sr, bool blocksLos = true, bool isGlass = false, bool breachable = false, bool explosiveBarrel = false)
        {
            maxHealth = hp;
            currentHealth = hp;
            _sr = sr;
            if (_sr != null) _baseColor = _sr.color;
            blocksLineOfSight = blocksLos;
            isGlassWindow = isGlass;
            isBreachableStructure = breachable;
            isExplosiveBarrel = explosiveBarrel;
        }

        public void TakeDamage(float dmg, bool fromNetwork = false, bool isExplosive = false)
        {
            if (currentHealth <= 0f) return;
            if (isExplosive && isBreachableStructure)
                dmg *= 2.5f;

            currentHealth -= dmg;
            if (_sr != null)
            {
                float ratio = Mathf.Clamp01(currentHealth / maxHealth);
                Color damagedTint = isGlassWindow ? new Color(0.85f, 0.96f, 1f, 0.85f)
                    : (isExplosiveBarrel ? new Color(1f, 0.45f, 0.12f) : new Color(0.35f, 0.2f, 0.2f));
                _sr.color = Color.Lerp(damagedTint, _baseColor, 0.35f + 0.65f * ratio);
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
                if (isExplosiveBarrel && !_exploded)
                {
                    _exploded = true;
                    ExplodeBarrel(fromNetwork);
                }
                else if (isGlassWindow)
                    Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(0.70f, 0.94f, 1.0f), 9);
                else
                    Projectile.SpawnImpactSparks(transform.position, Vector2.up, _baseColor, 6);
                Destroy(gameObject);
            }
        }

        private void ExplodeBarrel(bool fromNetwork)
        {
            Vector2 pos = transform.position;
            const float radius = 3.8f;
            Projectile.SpawnImpactSparks(pos, Vector2.up, new Color(1f, 0.52f, 0.14f), 16);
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
                    dp.TakeDamage(170f * Mathf.Max(0.45f, falloff), fromNetwork, isExplosive: true);
                    continue;
                }

                bool isAuthority = NetworkSessionManager.Instance == null ||
                    NetworkSessionManager.Instance.Role != NetSessionRole.Client ||
                    GameManager.Instance == null || GameManager.Instance.IsLobbyDemo;
                if (isAuthority)
                {
                    var ce = h.GetComponent<CharacterEntity>();
                    if (ce != null && ce.IsAlive)
                    {
                        ce.TakeDamage(90f * Mathf.Max(0.35f, falloff), null, Vector2.zero, isStormDamage: false);
                    }
                }
            }
        }
    }

    public class StealthBush : MonoBehaviour
    {
        private SpriteRenderer _sr;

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
        private Coroutine _swingRoutine;

        public void Init(Transform hinge, Collider2D solidCol, GameObject promptBadge = null)
        {
            _hinge = hinge;
            _solidCol = solidCol;
            _promptBadge = promptBadge;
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
