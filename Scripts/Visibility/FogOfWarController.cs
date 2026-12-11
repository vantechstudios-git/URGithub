using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Bug-hardened 2D Raycast Line-of-Sight Fog of War.
    /// Finds exact closest Wall/Obstacle/Smoke hits (never trusts unsorted RaycastAll order),
    /// reuses mesh/buffers with zero per-frame GC allocation, and resets cleanly across matches.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class FogOfWarController : MonoBehaviour
    {
        public float visionRadius = 18.5f;
        private float _targetVisionRadius = 18.5f;
        public int rayCount = 180;
        public Color fogColor = new Color(0.04f, 0.05f, 0.08f, 0.78f);

        private Transform _viewer;
        private GameObject _fogMeshGo;
        private Mesh _fogMesh;
        private MeshRenderer _fogRenderer;

        private Vector3[] _verts;
        private int[] _tris;
        private Vector2[] _rayDirs;
        private readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[24];
        private ContactFilter2D _losFilter;
        private Vector2 _lastFogOrigin = new Vector2(99999f, 99999f);
        private float _lastFogRadius = -1f;
        private float _nextIdleMeshRefreshTime;
        private float _enemyVisTimer;

        public void SetTargetVisionRadius(float radius)
        {
            _targetVisionRadius = Mathf.Max(6f, radius);
        }

        public void SetFogActive(bool active)
        {
            if (_fogMeshGo != null)
                _fogMeshGo.SetActive(active);
        }

        public void SetViewer(Transform viewer)
        {
            if (_viewer == viewer)
            {
                if (_fogMeshGo != null && !_fogMeshGo.activeSelf) _fogMeshGo.SetActive(true);
                return;
            }
            _viewer = viewer;
            _lastFogOrigin = new Vector2(99999f, 99999f);
            _enemyVisTimer = 0f;
            if (_fogMeshGo != null && !_fogMeshGo.activeSelf) _fogMeshGo.SetActive(true);
        }

        public void Initialize(Transform viewer)
        {
            _viewer = viewer;
            visionRadius = 18.5f;
            _targetVisionRadius = 18.5f;

            _losFilter = new ContactFilter2D();
            _losFilter.SetLayerMask(~((1 << GameLayers.RockLayer) | (1 << GameLayers.PickupLayer)));
            _losFilter.useTriggers = true; // Needed so SmokeCloud trigger colliders block LOS
            _lastFogOrigin = new Vector2(99999f, 99999f);
            _lastFogRadius = -1f;
            _enemyVisTimer = 0f;

            if (_fogMeshGo == null)
            {
                _fogMeshGo = new GameObject("FogOfWarMesh");
                _fogMeshGo.transform.SetParent(transform);
                _fogMeshGo.transform.position = Vector3.zero;

                var mf = _fogMeshGo.AddComponent<MeshFilter>();
                _fogMesh = new Mesh();
                _fogMesh.MarkDynamic();
                mf.mesh = _fogMesh;

                _fogRenderer = _fogMeshGo.AddComponent<MeshRenderer>();
                Shader shader = Shader.Find("Sprites/Default")
                    ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                    ?? Shader.Find("UI/Default");
                Material mat = new Material(shader);
                mat.color = fogColor;
                _fogRenderer.material = mat;
                _fogRenderer.sortingOrder = 35;
            }
            else
            {
                _fogMesh.Clear();
            }

            if (_verts == null || _verts.Length != rayCount * 2)
            {
                _verts = new Vector3[rayCount * 2];
                _tris = new int[rayCount * 6];
                _rayDirs = new Vector2[rayCount];
                for (int i = 0; i < rayCount; i++)
                {
                    float angle = (i / (float)rayCount) * Mathf.PI * 2f;
                    _rayDirs[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                    int next = (i + 1) % rayCount;
                    int t = i * 6;
                    _tris[t] = i * 2;
                    _tris[t + 1] = i * 2 + 1;
                    _tris[t + 2] = next * 2 + 1;

                    _tris[t + 3] = i * 2;
                    _tris[t + 4] = next * 2 + 1;
                    _tris[t + 5] = next * 2;
                }
                _fogMesh.vertices = _verts;
                _fogMesh.triangles = _tris;
            }
            else if (_fogMesh.vertexCount != _verts.Length)
            {
                _fogMesh.vertices = _verts;
                _fogMesh.triangles = _tris;
            }

            _fogMeshGo.SetActive(true);
            UpdateEnemyVisibility();
        }

        private void LateUpdate()
        {
            if (_fogMesh == null || _fogMeshGo == null || !_fogMeshGo.activeSelf) return;
            if (_viewer == null || !_viewer.gameObject.activeInHierarchy) return;

            visionRadius = Mathf.Lerp(visionRadius, _targetVisionRadius, Time.deltaTime * 6f);

            Vector2 origin = _viewer.position;
            bool viewerMoved = (origin - _lastFogOrigin).sqrMagnitude > 0.000025f;
            bool radiusChanged = Mathf.Abs(visionRadius - _lastFogRadius) > 0.005f;
            if (viewerMoved || radiusChanged || Time.unscaledTime >= _nextIdleMeshRefreshTime)
            {
                _lastFogOrigin = origin;
                _lastFogRadius = visionRadius;
                _nextIdleMeshRefreshTime = Time.unscaledTime + 0.07f;
                UpdateFogMesh();
            }

            _enemyVisTimer -= Time.unscaledDeltaTime;
            if (_enemyVisTimer <= 0f)
            {
                _enemyVisTimer = 0.033f; // 30 Hz enemy visibility checks
                UpdateEnemyVisibility();
            }
        }

        private void UpdateFogMesh()
        {
            Vector2 origin = _viewer.position;
            float outerRadius = Mathf.Max(visionRadius * 2.8f, 65f);

            for (int i = 0; i < rayCount; i++)
            {
                Vector2 dir = _rayDirs[i];

                float closestDist = visionRadius;
                int hitCount = Physics2D.Raycast(origin, dir, _losFilter, _hitBuffer, visionRadius);
                for (int h = 0; h < hitCount; h++)
                {
                    var hit = _hitBuffer[h];
                    var col = hit.collider;
                    if (col == null) continue;
                    if (col.gameObject == _viewer.gameObject) continue;
                    if (col.gameObject.layer == GameLayers.RockLayer) continue;
                    if (col.CompareTag("Wall") || col.CompareTag("Obstacle"))
                    {
                        float d = hit.distance + 0.14f;
                        if (d < closestDist)
                            closestDist = d;
                    }
                }

                _verts[i * 2] = origin + dir * closestDist;
                _verts[i * 2 + 1] = origin + dir * outerRadius;
            }

            _fogMesh.vertices = _verts;
            _fogMesh.bounds = new Bounds(origin, new Vector3(outerRadius * 2.2f, outerRadius * 2.2f, 10f));
        }

        private void UpdateEnemyVisibility()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            Vector2 origin = _viewer.position;
            float maxRange = visionRadius + 0.35f;
            float maxRangeSq = maxRange * maxRange;
            CharacterEntity viewerEntity = _viewer.GetComponent<CharacterEntity>();

            List<CharacterEntity> all = gm.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || !c.IsAlive) continue;
                if (c == viewerEntity || (viewerEntity != null && viewerEntity.IsSameTeam(c)))
                {
                    c.SetVisibleInFog(true);
                    continue;
                }

                Vector2 toEnemy = (Vector2)c.transform.position - origin;
                float distSq = toEnemy.sqrMagnitude;
                bool visible = distSq <= maxRangeSq;

                if (visible && distSq > 0.1225f)
                {
                    float dist = Mathf.Sqrt(distSq);
                    Vector2 dir = toEnemy / dist;
                    float checkDist = Mathf.Max(0.05f, dist - 0.28f);
                    if (IsSegmentBlocked(origin, dir, checkDist, c.gameObject))
                    {
                        // Small perpendicular peek check so enemies half-peeking a doorway don't pop invisibly
                        Vector2 perp = new Vector2(-dir.y, dir.x) * 0.28f;
                        bool leftBlocked = IsSegmentBlocked(origin, ((Vector2)c.transform.position + perp - origin).normalized, checkDist, c.gameObject);
                        bool rightBlocked = IsSegmentBlocked(origin, ((Vector2)c.transform.position - perp - origin).normalized, checkDist, c.gameObject);
                        if (leftBlocked && rightBlocked)
                            visible = false;
                    }
                }

                if (visible && c.IsHiddenInBush(origin))
                    visible = false;

                c.SetVisibleInFog(visible);
            }
        }

        private bool IsSegmentBlocked(Vector2 origin, Vector2 dir, float dist, GameObject targetObj)
        {
            int hitCount = Physics2D.Raycast(origin, dir, _losFilter, _hitBuffer, dist);
            for (int h = 0; h < hitCount; h++)
            {
                var col = _hitBuffer[h].collider;
                if (col == null) continue;
                if (col.gameObject == _viewer.gameObject || col.gameObject == targetObj) continue;
                if (col.gameObject.layer == GameLayers.RockLayer) continue;
                if (col.CompareTag("Wall") || col.CompareTag("Obstacle"))
                    return true;
            }
            return false;
        }
    }
}
