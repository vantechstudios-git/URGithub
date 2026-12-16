using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CircleRoyale
{
    public class MinimapRenderer : MonoBehaviour
    {
        private struct GunfirePing
        {
            public Vector2 worldPos;
            public float expireTime;
        }

        private readonly List<GunfirePing> _pings = new List<GunfirePing>();
        private readonly List<GameObject> _poiLabels = new List<GameObject>();
        private RawImage _targetImage;
        private RawImage _globalMapImage;
        private RawImage _orbitalMapImage;
        private Font _font;
        private Texture2D _baseMapTex;
        private Texture2D _liveTex;
        private Color32[] _basePixels;
        private Color32[] _stormCachedPixels;
        private Color32[] _workPixels;
        private const int Res = 180;
        private float _mapSize = 310f;
        private float _refreshTimer;
        private float[] _worldAxisCoords;
        private bool _stormCacheValid;
        private bool _cachedZoneRevealed;
        private Vector2 _cachedCurC;
        private float _cachedCurR;
        private Vector2 _cachedNextC;
        private float _cachedNextR;

        public Texture2D LiveTexture => _liveTex;
        public float WorldMapSize => _mapSize;

        public void SetGlobalMapImage(RawImage globalImg)
        {
            _globalMapImage = globalImg;
            if (_globalMapImage != null && _liveTex != null)
            {
                _globalMapImage.texture = _liveTex;
                _globalMapImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        public void SetOrbitalMapImage(RawImage orbitalImg)
        {
            _orbitalMapImage = orbitalImg;
            if (_orbitalMapImage != null && _liveTex != null)
            {
                _orbitalMapImage.texture = _liveTex;
                _orbitalMapImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        public void Initialize(RawImage targetImage, Font font = null)
        {
            _targetImage = targetImage;
            _font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _baseMapTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            _liveTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            _liveTex.filterMode = FilterMode.Bilinear;
            _basePixels = new Color32[Res * Res];
            _stormCachedPixels = new Color32[Res * Res];
            _workPixels = new Color32[Res * Res];
            _worldAxisCoords = new float[Res];
            _targetImage.texture = _liveTex;
        }

        public void BakeStaticMap(ProceduralMapGenerator map)
        {
            if (map == null || _basePixels == null) return;
            _stormCacheValid = false;
            _pings.Clear();
            _mapSize = map.mapSize;
            float half = _mapSize * 0.5f;
            for (int i = 0; i < Res; i++)
                _worldAxisCoords[i] = Mathf.Lerp(-half, half, i / (float)(Res - 1));

            Color32 road = new Color32(118, 104, 82, 255);
            Color32 plaza = new Color32(84, 88, 95, 255);
            Color32 house = new Color32(165, 152, 136, 255);
            Color32 caveWall = new Color32(34, 34, 42, 255);
            Color32 caveVoid = new Color32(16, 16, 22, 255);
            Color32 tree = new Color32(34, 72, 32, 255);

            for (int py = 0; py < Res; py++)
            {
                float wy = _worldAxisCoords[py];
                for (int px = 0; px < Res; px++)
                {
                    Vector2 wPos = new Vector2(_worldAxisCoords[px], wy);
                    _basePixels[py * Res + px] = map.IsInsidePlayableMap(wPos, 0f)
                        ? map.GetBiomeMinimapColor(wPos)
                        : caveVoid;
                }
            }

            // POI plazas
            foreach (var r in map.PlazaRects)
            {
                int x0 = WorldToPix(r.xMin);
                int x1 = WorldToPix(r.xMax);
                int y0 = WorldToPix(r.yMin);
                int y1 = WorldToPix(r.yMax);
                for (int py = Mathf.Max(0, y0); py <= Mathf.Min(Res - 1, y1); py++)
                    for (int px = Mathf.Max(0, x0); px <= Mathf.Min(Res - 1, x1); px++)
                        _basePixels[py * Res + px] = plaza;
            }

            // Connected procedural roads
            foreach (var seg in map.RoadSegments)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(seg.a, seg.b) / 1.5f);
                for (int s = 0; s <= steps; s++)
                {
                    Vector2 p = Vector2.Lerp(seg.a, seg.b, s / Mathf.Max(1f, (float)steps));
                    int px = WorldToPix(p.x);
                    int py = WorldToPix(p.y);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (px + dx >= 0 && px + dx < Res && py + dy >= 0 && py + dy < Res)
                                _basePixels[(py + dy) * Res + (px + dx)] = road;
                }
            }

            // Houses / Tents
            foreach (var r in map.HouseBounds)
            {
                int x0 = WorldToPix(r.xMin);
                int x1 = WorldToPix(r.xMax);
                int y0 = WorldToPix(r.yMin);
                int y1 = WorldToPix(r.yMax);
                for (int py = Mathf.Max(0, y0); py <= Mathf.Min(Res - 1, y1); py++)
                    for (int px = Mathf.Max(0, x0); px <= Mathf.Min(Res - 1, x1); px++)
                        _basePixels[py * Res + px] = house;
            }

            // Interior Cave Wall Formations
            foreach (var r in map.CaveWallRects)
            {
                int x0 = WorldToPix(r.xMin);
                int x1 = WorldToPix(r.xMax);
                int y0 = WorldToPix(r.yMin);
                int y1 = WorldToPix(r.yMax);
                for (int py = Mathf.Max(0, y0); py <= Mathf.Min(Res - 1, y1); py++)
                    for (int px = Mathf.Max(0, x0); px <= Mathf.Min(Res - 1, x1); px++)
                        _basePixels[py * Res + px] = caveWall;
            }

            // Trees
            foreach (var t in map.TreePositions)
            {
                int px = WorldToPix(t.x);
                int py = WorldToPix(t.y);
                if (px >= 1 && px < Res - 1 && py >= 1 && py < Res - 1)
                {
                    _basePixels[py * Res + px] = tree;
                    _basePixels[py * Res + px + 1] = tree;
                }
            }

            // TDM Base Team Markers + Mitte Indicator
            if (map.tdmTeamCount > 0)
            {
                for (int t = 0; t < map.TdmHomeSpawns.Count; t++)
                {
                    Color tc = GameManager.GetTdmTeamColor(t);
                    int cx = WorldToPix(map.TdmHomeSpawns[t].x);
                    int cy = WorldToPix(map.TdmHomeSpawns[t].y);
                    for (int dy = -5; dy <= 5; dy++)
                    {
                        for (int dx = -5; dx <= 5; dx++)
                        {
                            int px = cx + dx;
                            int py = cy + dy;
                            if (px < 0 || px >= Res || py < 0 || py >= Res) continue;
                            bool border = Mathf.Abs(dx) == 5 || Mathf.Abs(dy) == 5;
                            Color blended = Color.Lerp(_basePixels[py * Res + px], tc, border ? 0.85f : 0.35f);
                            _basePixels[py * Res + px] = blended;
                        }
                    }
                }
                int mx = WorldToPix(map.TdmCenter.x);
                int my = WorldToPix(map.TdmCenter.y);
                Color32 mitteGold = new Color32(236, 188, 56, 255);
                for (int dy = -3; dy <= 3; dy++)
                {
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        if (Mathf.Abs(dx) + Mathf.Abs(dy) != 3) continue;
                        int px = mx + dx;
                        int py = my + dy;
                        if (px >= 0 && px < Res && py >= 0 && py < Res)
                            _basePixels[py * Res + px] = mitteGold;
                    }
                }
            }

            _baseMapTex.SetPixels32(_basePixels);
            _baseMapTex.Apply();

            RebuildPoiLabels(map);
            RedrawLiveMinimap();
        }

        private void RebuildPoiLabels(ProceduralMapGenerator map)
        {
            for (int i = 0; i < _poiLabels.Count; i++)
                if (_poiLabels[i] != null) Destroy(_poiLabels[i]);
            _poiLabels.Clear();

            if (_targetImage == null || _font == null) return;
            RectTransform mapRt = _globalMapImage != null ? _globalMapImage.rectTransform : _targetImage.rectTransform;
            Vector2 mapPixelSize = mapRt.sizeDelta;

            foreach (var poi in map.Pois)
            {
                GameObject lblObj = new GameObject($"POI_{poi.name}");
                lblObj.transform.SetParent(mapRt, false);
                var rt = lblObj.AddComponent<RectTransform>();
                float nx = Mathf.Clamp((poi.center.x + _mapSize * 0.5f) / _mapSize, 0.12f, 0.88f) - 0.5f;
                float ny = Mathf.Clamp((poi.center.y + _mapSize * 0.5f) / _mapSize, 0.10f, 0.90f) - 0.5f;
                rt.anchoredPosition = new Vector2(nx * mapPixelSize.x, ny * mapPixelSize.y);
                rt.sizeDelta = poi.type == PoiType.Metropolis ? new Vector2(118, 18) : new Vector2(96, 16);

                var txt = lblObj.AddComponent<Text>();
                txt.font = _font;
                txt.text = poi.name;
                txt.fontSize = poi.type == PoiType.Metropolis ? 11 : (poi.type == PoiType.City ? 10 : 8);
                txt.fontStyle = (poi.type == PoiType.City || poi.type == PoiType.Metropolis) ? FontStyle.Bold : FontStyle.Normal;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;
                txt.color = poi.type switch
                {
                    PoiType.Metropolis => new Color(1f, 0.82f, 0.24f, 0.98f),
                    PoiType.City => new Color(1f, 0.92f, 0.52f, 0.95f),
                    PoiType.Campsite => new Color(1f, 0.68f, 0.36f, 0.92f),
                    PoiType.ForestGrove => new Color(0.68f, 0.98f, 0.65f, 0.90f),
                    PoiType.MilitaryBase => new Color(0.62f, 0.90f, 0.45f, 0.95f),
                    PoiType.IndustrialYard => new Color(0.96f, 0.66f, 0.30f, 0.95f),
                    PoiType.AncientRuins => new Color(0.60f, 0.90f, 0.98f, 0.92f),
                    PoiType.TrainStation => new Color(0.95f, 0.55f, 0.45f, 0.95f),
                    PoiType.ResearchLab => new Color(0.45f, 0.95f, 1.0f, 0.96f),
                    PoiType.CrystalMine => new Color(0.42f, 0.88f, 1.0f, 0.96f),
                    PoiType.UndergroundMarket => new Color(0.98f, 0.74f, 0.34f, 0.95f),
                    PoiType.PowerPlant => new Color(1.0f, 0.52f, 0.24f, 0.95f),
                    PoiType.SubwayHub => new Color(0.76f, 0.82f, 0.96f, 0.95f),
                    PoiType.BotanicalVault => new Color(0.38f, 0.94f, 0.68f, 0.95f),
                    PoiType.ScrapFortress => new Color(0.86f, 0.58f, 0.36f, 0.95f),
                    _ => new Color(0.94f, 0.95f, 0.98f, 0.90f)
                };

                _poiLabels.Add(lblObj);
            }
        }

        public void AddGunfirePing(Vector2 worldPos, float duration = 1.4f)
        {
            _pings.Add(new GunfirePing { worldPos = worldPos, expireTime = Time.time + duration });
            if (_pings.Count > 24) _pings.RemoveAt(0);
        }

        private void Update()
        {
            if (_targetImage == null || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.125f;

            RedrawLiveMinimap();
        }

        private void RedrawLiveMinimap()
        {
            var zone = GameManager.Instance != null ? GameManager.Instance.StormZone : null;
            bool revealed = zone != null && zone.IsZoneRevealed;

            if (!revealed)
            {
                System.Array.Copy(_basePixels, _workPixels, _basePixels.Length);
                _stormCacheValid = false;
            }
            else
            {
                Vector2 curC = zone.CurrentCenter;
                float curR = zone.CurrentRadius;
                Vector2 nextC = zone.TargetCenter;
                float nextR = zone.TargetRadius;

                bool sameStorm = _stormCacheValid &&
                                 _cachedZoneRevealed == revealed &&
                                 Mathf.Abs(curR - _cachedCurR) < 0.08f &&
                                 Mathf.Abs(nextR - _cachedNextR) < 0.08f &&
                                 (curC - _cachedCurC).sqrMagnitude < 0.01f &&
                                 (nextC - _cachedNextC).sqrMagnitude < 0.01f;

                if (!sameStorm)
                {
                    System.Array.Copy(_basePixels, _stormCachedPixels, _basePixels.Length);
                    float curRSq = curR * curR;
                    float pixelWorldWidth = _mapSize / Res;
                    float curRingBand = pixelWorldWidth * 1.15f;
                    float curInnerSq = Mathf.Max(0f, curR - curRingBand); curInnerSq *= curInnerSq;
                    float curOuterSq = (curR + curRingBand) * (curR + curRingBand);

                    float nextRingBand = pixelWorldWidth * 0.95f;
                    float nextInnerSq = Mathf.Max(0f, nextR - nextRingBand); nextInnerSq *= nextInnerSq;
                    float nextOuterSq = (nextR + nextRingBand) * (nextR + nextRingBand);
                    bool drawNext = nextR > 0.5f;

                    Color32 curRingCol = new Color32(205, 80, 255, 255);
                    Color32 nextRingCol = new Color32(255, 255, 255, 255);

                    for (int y = 0; y < Res; y++)
                    {
                        float wy = _worldAxisCoords[y];
                        float dyCur = wy - curC.y;
                        float dyCurSq = dyCur * dyCur;
                        float dyNext = wy - nextC.y;
                        float dyNextSq = dyNext * dyNext;
                        int row = y * Res;

                        for (int x = 0; x < Res; x++)
                        {
                            float wx = _worldAxisCoords[x];
                            float dxCur = wx - curC.x;
                            float dCurSq = dxCur * dxCur + dyCurSq;

                            if (dCurSq > curRSq)
                            {
                                Color32 c = _stormCachedPixels[row + x];
                                _stormCachedPixels[row + x] = new Color32(
                                    (byte)((c.r + 125) >> 1),
                                    (byte)((c.g + 35) >> 1),
                                    (byte)((c.b + 175) >> 1),
                                    255);
                            }
                            if (dCurSq >= curInnerSq && dCurSq <= curOuterSq)
                            {
                                _stormCachedPixels[row + x] = curRingCol;
                            }

                            if (drawNext)
                            {
                                float dxNext = wx - nextC.x;
                                float dNextSq = dxNext * dxNext + dyNextSq;
                                if (dNextSq >= nextInnerSq && dNextSq <= nextOuterSq)
                                {
                                    _stormCachedPixels[row + x] = nextRingCol;
                                }
                            }
                        }
                    }

                    _stormCacheValid = true;
                    _cachedZoneRevealed = revealed;
                    _cachedCurC = curC;
                    _cachedCurR = curR;
                    _cachedNextC = nextC;
                    _cachedNextR = nextR;
                }

                System.Array.Copy(_stormCachedPixels, _workPixels, _workPixels.Length);
            }

            // Active gunfire pings
            for (int i = _pings.Count - 1; i >= 0; i--)
            {
                if (Time.time >= _pings[i].expireTime)
                {
                    _pings.RemoveAt(i);
                    continue;
                }
                int gx = WorldToPix(_pings[i].worldPos.x);
                int gy = WorldToPix(_pings[i].worldPos.y);
                DrawDot(gx, gy, 2, new Color32(255, 162, 24, 255));
            }

            // Weapon Upgrade Stations (gold-bordered cyan workbench marker)
            var stations = WeaponUpgradeStation.ActiveStations;
            for (int i = 0; i < stations.Count; i++)
            {
                var st = stations[i];
                if (st == null) continue;
                int sx = WorldToPix(st.transform.position.x);
                int sy = WorldToPix(st.transform.position.y);
                DrawDot(sx, sy, 3, new Color32(246, 200, 62, 255));
                DrawDot(sx, sy, 1, new Color32(60, 232, 250, 255));
            }

            // Supply Drop markers (bright cyan)
            if (GameManager.Instance != null)
            {
                var drops = GameManager.Instance.ActiveSupplyDrops;
                for (int i = 0; i < drops.Count; i++)
                {
                    var d = drops[i];
                    if (d != null && !d.IsOpened)
                        DrawDot(WorldToPix(d.transform.position.x), WorldToPix(d.transform.position.y), 3, new Color32(80, 240, 255, 255));
                }

                // Tactical Squad Pings
                var squadPings = GameManager.Instance.ActiveSquadPings;
                for (int i = 0; i < squadPings.Count; i++)
                {
                    var sp = squadPings[i];
                    if (GameManager.Instance.LocalPlayer != null && sp.teamId != GameManager.Instance.LocalPlayer.TeamId) continue;
                    Color32 col32 = new Color32(
                        (byte)Mathf.RoundToInt(sp.color.r * 255f),
                        (byte)Mathf.RoundToInt(sp.color.g * 255f),
                        (byte)Mathf.RoundToInt(sp.color.b * 255f),
                        255);
                    DrawDot(WorldToPix(sp.position.x), WorldToPix(sp.position.y), 3, col32);
                }

                // Zonenkontrolle (A / B / C) live capture rings
                if (GameManager.Instance.IsDominationMode)
                {
                    var domZones = GameManager.Instance.DominationZones;
                    float contestPulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                    for (int z = 0; z < domZones.Length; z++)
                    {
                        var dz = domZones[z];
                        int zx = WorldToPix(dz.position.x);
                        int zy = WorldToPix(dz.position.y);
                        Color baseCol = dz.ownerTeam >= 0
                            ? GameManager.GetTdmTeamColor(dz.ownerTeam)
                            : new Color(0.72f, 0.78f, 0.86f);
                        if (dz.contested)
                            baseCol = Color.Lerp(baseCol, new Color(1f, 0.78f, 0.20f), contestPulse);
                        Color32 ringCol = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.r * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.g * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.b * 255f), 0, 255),
                            255);
                        DrawRing(zx, zy, 5, ringCol);
                        DrawRing(zx, zy, 4, ringCol);

                        if (dz.capturingTeam >= 0 && dz.progress > 0.04f && dz.ownerTeam != dz.capturingTeam)
                        {
                            Color capC = GameManager.GetTdmTeamColor(dz.capturingTeam);
                            DrawDot(zx, zy, 2, new Color32(
                                (byte)Mathf.Clamp(Mathf.RoundToInt(capC.r * 255f), 0, 255),
                                (byte)Mathf.Clamp(Mathf.RoundToInt(capC.g * 255f), 0, 255),
                                (byte)Mathf.Clamp(Mathf.RoundToInt(capC.b * 255f), 0, 255),
                                255));
                        }
                        else if (dz.ownerTeam >= 0)
                        {
                            DrawDot(zx, zy, 2, ringCol);
                        }
                    }
                }
            }

            // Local Player & Teammate markers (+ Recon UAV Enemy Radar in TDM)
            var player = GameManager.Instance != null ? GameManager.Instance.LocalPlayer : null;
            if (player != null)
            {
                bool uavActive = GameManager.Instance.IsTdmTeamUavActive(player.TeamId);
                bool uavPulse = Mathf.Sin(Time.time * 7f) > 0f;
                Color32 uavCol = uavPulse ? new Color32(255, 56, 56, 255) : new Color32(255, 138, 48, 255);

                var all = GameManager.Instance.AllCombatants;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    if (c == null || !c.IsAlive || c == player) continue;
                    if (player.IsSameTeam(c))
                    {
                        DrawDot(WorldToPix(c.transform.position.x), WorldToPix(c.transform.position.y), 2, new Color32(70, 215, 255, 255));
                    }
                    else if (uavActive && !c.IsDropping)
                    {
                        DrawDot(WorldToPix(c.transform.position.x), WorldToPix(c.transform.position.y), uavPulse ? 3 : 2, uavCol);
                    }
                }
            }
            if (player != null && player.IsAlive)
            {
                int px = WorldToPix(player.transform.position.x);
                int py = WorldToPix(player.transform.position.y);
                DrawDot(px, py, 3, new Color32(255, 230, 60, 255));
                Vector2 tip = (Vector2)player.transform.position + player.AimDirection.normalized * 7.5f;
                DrawDot(WorldToPix(tip.x), WorldToPix(tip.y), 1, new Color32(255, 255, 255, 255));
            }

            _liveTex.SetPixels32(_workPixels);
            _liveTex.Apply();

            // Zoom small HUD minimap around LocalPlayer (~2.4x zoom) since Global Map (M) shows full map
            if (_targetImage != null && player != null && _mapSize > 1f)
            {
                const float zoomSpan = 0.42f;
                float nx = Mathf.Clamp01((player.transform.position.x + _mapSize * 0.5f) / _mapSize);
                float ny = Mathf.Clamp01((player.transform.position.y + _mapSize * 0.5f) / _mapSize);
                float u = Mathf.Clamp(nx - zoomSpan * 0.5f, 0f, 1f - zoomSpan);
                float v = Mathf.Clamp(ny - zoomSpan * 0.5f, 0f, 1f - zoomSpan);
                _targetImage.uvRect = new Rect(u, v, zoomSpan, zoomSpan);
            }
        }

        private void DrawDot(int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int x = cx + dx;
                    int y = cy + dy;
                    if (x >= 0 && x < Res && y >= 0 && y < Res)
                        _workPixels[y * Res + x] = col;
                }
            }
        }

        private void DrawRing(int cx, int cy, int r, Color32 col)
        {
            int rInSq = Mathf.Max(0, (r - 1) * (r - 1));
            int rOutSq = r * r + r;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int dSq = dx * dx + dy * dy;
                    if (dSq < rInSq || dSq > rOutSq) continue;
                    int x = cx + dx;
                    int y = cy + dy;
                    if (x >= 0 && x < Res && y >= 0 && y < Res)
                        _workPixels[y * Res + x] = col;
                }
            }
        }

        private int WorldToPix(float worldCoord)
        {
            float t = (worldCoord + _mapSize * 0.5f) / _mapSize;
            return Mathf.Clamp(Mathf.RoundToInt(t * (Res - 1)), 0, Res - 1);
        }
    }
}
