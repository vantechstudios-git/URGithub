using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    public enum PoiType
    {
        City,
        Village,
        Campsite,
        ForestGrove,
        MilitaryBase,
        IndustrialYard,
        AncientRuins,
        TrainStation,
        ResearchLab,
        BunkerComplex,
        Outpost,
        CrystalMine,
        UndergroundMarket,
        PowerPlant,
        SubwayHub,
        BotanicalVault,
        ScrapFortress,
        Metropolis
    }

    public enum BiomeType
    {
        MossCavern,
        CrystalGrotto,
        AshBasalt,
        MushroomHollow,
        SandstoneRuin,
        FrostTundra,
        ToxicMire,
        ObsidianRift,
        AmberSteppe,
        BioluminescentReef
    }

    public class PoiZone
    {
        public string name;
        public PoiType type;
        public Vector2 center;
        public float radius;
    }

    public struct RoadSegment
    {
        public Vector2 a;
        public Vector2 b;
        public float width;
    }

    public class ProceduralMapGenerator : MonoBehaviour
    {
        [Header("Map Dimensions")]
        public float mapSize = 345f;
        public int rockCount = 95;
        public int treeCount = 255;
        public int extraWildChests = 48;
        public int looseLootCount = 260;
        public bool disableChests;
        public bool disableWeaponLoot;
        public bool denseFfaLayout;
        public int tdmTeamCount;

        public float HalfSize => mapSize * 0.5f;

        public struct TdmSpawnZone
        {
            public int defaultTeamId;
            public string label;
            public Vector2 center;
            public Vector2[] pads;
        }

        public List<PoiZone> Pois { get; } = new List<PoiZone>();
        public List<Rect> PlazaRects { get; } = new List<Rect>();
        public List<Rect> HouseBounds { get; } = new List<Rect>();
        public List<Rect> BuildingFloorRects { get; } = new List<Rect>();
        public List<Rect> CaveWallRects { get; } = new List<Rect>();

        public bool IsOnBuildingFloor(Vector2 pos)
        {
            for (int i = 0; i < BuildingFloorRects.Count; i++)
            {
                if (BuildingFloorRects[i].Contains(pos))
                    return true;
            }
            return false;
        }
        public List<RoadSegment> RoadSegments { get; } = new List<RoadSegment>();
        public List<Vector2> TreePositions { get; } = new List<Vector2>();
        public List<Vector2> Waypoints { get; } = new List<Vector2>();
        public bool tdmDominationMode;
        public List<TdmSpawnZone> TdmSpawnZones { get; } = new List<TdmSpawnZone>();
        public List<Vector2> TdmHomeSpawns { get; } = new List<Vector2>();
        public List<Vector2> TdmRouteNodes { get; } = new List<Vector2>();
        public List<List<Vector2>> TdmLanes { get; } = new List<List<Vector2>>();
        public Vector2[] DominationZonePositions { get; private set; } = System.Array.Empty<Vector2>();
        public Vector2 TdmCenter { get; private set; }
        public int MapGenerationVersion { get; private set; }

        private float _tdmHalfW = 74f;
        private float _tdmHalfH = 52f;

        private struct TreeCanopyEntry
        {
            public Vector2 pos;
            public SpriteRenderer sr;
            public float alpha;
        }

        private struct BiomeSite
        {
            public Vector2 center;
            public BiomeType type;
        }

        private enum WallStyle
        {
            Brick,
            Interior,
            Bunker
        }

        private enum HouseShape
        {
            Rect,
            LShape,
            TShape,
            Cross,
            Octagon
        }

        private Transform _mapRoot;
        private readonly List<TreeCanopyEntry> _treeCanopies = new List<TreeCanopyEntry>();
        private readonly List<BiomeSite> _biomes = new List<BiomeSite>();
        private float _biomeNoiseOffset;
        private float _cavePhaseA;
        private float _cavePhaseB;
        private Texture2D _biomeGroundTex;
        private Sprite _biomeGroundSprite;
        private int _houseSequence;
        private int _shapeSeedOffset;

        public void ClearMap()
        {
            if (_mapRoot != null) Destroy(_mapRoot.gameObject);
            if (_biomeGroundSprite != null) { Destroy(_biomeGroundSprite); _biomeGroundSprite = null; }
            if (_biomeGroundTex != null) { Destroy(_biomeGroundTex); _biomeGroundTex = null; }
            Pois.Clear();
            PlazaRects.Clear();
            HouseBounds.Clear();
            BuildingFloorRects.Clear();
            CaveWallRects.Clear();
            RoadSegments.Clear();
            TreePositions.Clear();
            Waypoints.Clear();
            TdmSpawnZones.Clear();
            TdmHomeSpawns.Clear();
            TdmRouteNodes.Clear();
            TdmLanes.Clear();
            DominationZonePositions = System.Array.Empty<Vector2>();
            TdmCenter = Vector2.zero;
            _treeCanopies.Clear();
            _biomes.Clear();
            _houseSequence = 0;
            _shapeSeedOffset = 0;
        }

        public void GenerateMap(int seed = -1)
        {
            Physics2D.autoSyncTransforms = true;

            if (seed >= 0) Random.InitState(seed);
            ClearMap();
            _shapeSeedOffset = Random.Range(0, 5);
            MapGenerationVersion++;
            _mapRoot = new GameObject("GeneratedMap").transform;
            _mapRoot.SetParent(transform);

            if (tdmTeamCount == 2 || tdmTeamCount == 4)
            {
                _tdmHalfW = tdmTeamCount == 2 ? 48f : 56f;
                _tdmHalfH = tdmTeamCount == 2 ? 30f : 56f;
                GenerateBiomes();
                CreateTdmGroundAndBorders();
                BuildTdmArenaLayout();
                Physics2D.SyncTransforms();
                Physics2D.autoSyncTransforms = false;
                return;
            }

            GenerateBiomes();
            CreateGroundAndBorders();
            GeneratePois();
            BuildAllPois();
            CreateInteriorCaveWalls();
            ConnectPoisWithRoads();
            CreateWildernessHouses();
            CreateIntermediateLandmarks();
            CreateRocks();
            CreateTrees();
            CreateFillerDetails();
            CreateExtraChestsAndLooseLoot();
            BuildNavigationWaypoints();

            Physics2D.SyncTransforms();
            Physics2D.autoSyncTransforms = false;
        }

        private Vector2 _lastCanopyCheckPos = new Vector2(99999f, 99999f);
        private bool _anyCanopyAnimating;

        private void Update()
        {
            if (_treeCanopies.Count == 0) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.LocalPlayer == null) return;

            Vector2 playerPos = gm.LocalPlayer.transform.position;
            if (!_anyCanopyAnimating && (playerPos - _lastCanopyCheckPos).sqrMagnitude < 0.04f)
                return;

            _lastCanopyCheckPos = playerPos;
            _anyCanopyAnimating = false;
            const float fadeDistSq = 2.6f * 2.6f;
            float step = Time.deltaTime * 5f;

            for (int i = 0; i < _treeCanopies.Count; i++)
            {
                var entry = _treeCanopies[i];
                if (entry.sr == null) continue;

                float dSq = (playerPos - entry.pos).sqrMagnitude;
                float targetAlpha = dSq < fadeDistSq ? 0.32f : 1.0f;
                if (Mathf.Abs(entry.alpha - targetAlpha) > 0.005f)
                {
                    _anyCanopyAnimating = true;
                    entry.alpha = Mathf.MoveTowards(entry.alpha, targetAlpha, step);
                    Color c = entry.sr.color;
                    c.a = entry.alpha;
                    entry.sr.color = c;
                    _treeCanopies[i] = entry;
                }
            }
        }

        private void GenerateBiomes()
        {
            _biomes.Clear();
            _biomeNoiseOffset = Random.Range(10f, 500f);
            _cavePhaseA = Random.Range(0f, Mathf.PI * 2f);
            _cavePhaseB = Random.Range(0f, Mathf.PI * 2f);

            // Pick a rotating subset of 4-5 biomes from the full 10-biome pool so each match feels fresh
            // while keeping the in-match biome count balanced (8 Voronoi centers total)
            BiomeType[] allBiomes = (BiomeType[])System.Enum.GetValues(typeof(BiomeType));
            for (int i = allBiomes.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (allBiomes[i], allBiomes[j]) = (allBiomes[j], allBiomes[i]);
            }

            int activeBiomeTypes = Mathf.Min(allBiomes.Length, Random.Range(4, 6));
            var chosenTypes = new List<BiomeType>(activeBiomeTypes);
            for (int i = 0; i < activeBiomeTypes; i++)
                chosenTypes.Add(allBiomes[i]);

            const int siteCount = 8;
            var pool = new BiomeType[siteCount];
            for (int i = 0; i < siteCount; i++)
            {
                BiomeType picked = chosenTypes[i % chosenTypes.Count];
                // Keep CrystalGrotto rare (at most 1 site if present in this match's rotation)
                if (i >= chosenTypes.Count && picked == BiomeType.CrystalGrotto && chosenTypes.Count > 1)
                {
                    int fallbackIdx = (i + 1) % chosenTypes.Count;
                    picked = chosenTypes[fallbackIdx];
                }
                pool[i] = picked;
            }

            for (int i = pool.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            float spread = HalfSize * 0.72f;
            for (int i = 0; i < pool.Length; i++)
            {
                Vector2 candidate = Vector2.zero;
                for (int tries = 0; tries < 25; tries++)
                {
                    candidate = new Vector2(Random.Range(-spread, spread), Random.Range(-spread, spread));
                    bool ok = true;
                    for (int k = 0; k < _biomes.Count; k++)
                    {
                        if (Vector2.Distance(_biomes[k].center, candidate) < HalfSize * 0.42f)
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (ok) break;
                }
                _biomes.Add(new BiomeSite { center = candidate, type = pool[i] });
            }
        }

        public BiomeType GetBiomeAt(Vector2 pos)
        {
            if (_biomes.Count == 0) return BiomeType.MossCavern;
            float nx = (Mathf.PerlinNoise(pos.x * 0.024f + _biomeNoiseOffset, pos.y * 0.024f + _biomeNoiseOffset) - 0.5f) * 26f;
            float ny = (Mathf.PerlinNoise(pos.x * 0.024f + _biomeNoiseOffset + 71f, pos.y * 0.024f + _biomeNoiseOffset + 37f) - 0.5f) * 26f;
            Vector2 warped = pos + new Vector2(nx, ny);

            int best = 0;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _biomes.Count; i++)
            {
                float dSq = (warped - _biomes[i].center).sqrMagnitude;
                if (_biomes[i].type == BiomeType.CrystalGrotto)
                    dSq *= 1.45f;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = i;
                }
            }
            return _biomes[best].type;
        }

        public Color GetBiomeGroundColor(BiomeType b)
        {
            return b switch
            {
                BiomeType.MossCavern => new Color(0.20f, 0.34f, 0.19f),
                BiomeType.CrystalGrotto => new Color(0.16f, 0.19f, 0.30f),
                BiomeType.AshBasalt => new Color(0.21f, 0.18f, 0.17f),
                BiomeType.MushroomHollow => new Color(0.14f, 0.29f, 0.27f),
                BiomeType.SandstoneRuin => new Color(0.45f, 0.37f, 0.24f),
                BiomeType.FrostTundra => new Color(0.22f, 0.33f, 0.43f),
                BiomeType.ToxicMire => new Color(0.19f, 0.31f, 0.14f),
                BiomeType.ObsidianRift => new Color(0.13f, 0.11f, 0.19f),
                BiomeType.AmberSteppe => new Color(0.38f, 0.27f, 0.15f),
                BiomeType.BioluminescentReef => new Color(0.10f, 0.24f, 0.31f),
                _ => new Color(0.20f, 0.34f, 0.19f)
            };
        }

        public Color32 GetBiomeMinimapColor(Vector2 worldPos)
        {
            Color c = GetBiomeGroundColor(GetBiomeAt(worldPos));
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                255);
        }

        private float GetCaveRadiusAtAngle(float theta, float baseRadius)
        {
            float cos = Mathf.Abs(Mathf.Cos(theta));
            float sin = Mathf.Abs(Mathf.Sin(theta));
            float squircleScale = Mathf.Pow(Mathf.Pow(cos, 2.5f) + Mathf.Pow(sin, 2.5f), -1f / 2.5f);
            float caveWobble = 0.89f
                + 0.085f * Mathf.Sin(theta * 5f + _cavePhaseA)
                + 0.055f * Mathf.Cos(theta * 9f + _cavePhaseB)
                + 0.030f * Mathf.Sin(theta * 14f - _cavePhaseA);
            return baseRadius * squircleScale * caveWobble;
        }

        public bool IsInsidePlayableMap(Vector2 pos, float margin = 0f)
        {
            if (tdmTeamCount == 2 || tdmTeamCount == 4)
            {
                float hw = Mathf.Max(12f, _tdmHalfW - margin);
                float hh = Mathf.Max(12f, _tdmHalfH - margin);
                return Mathf.Abs(pos.x) <= hw && Mathf.Abs(pos.y) <= hh &&
                       (Mathf.Abs(pos.x) + Mathf.Abs(pos.y)) <= (_tdmHalfW + _tdmHalfH - 12f - margin);
            }
            float r = Mathf.Max(20f, HalfSize - margin);
            if (pos.sqrMagnitude < 1f) return true;
            float theta = Mathf.Atan2(pos.y, pos.x);
            return pos.magnitude <= GetCaveRadiusAtAngle(theta, r);
        }

        private Vector2 GetCavePerimeterPoint(float theta, float radius)
        {
            float r = GetCaveRadiusAtAngle(theta, radius);
            return new Vector2(Mathf.Cos(theta) * r, Mathf.Sin(theta) * r);
        }

        private void CreateGroundAndBorders()
        {
            // Seamless 512x512 bilinear biome terrain texture (1 draw call, crisp biome transitions & multi-octave detail)
            const int texRes = 512;
            _biomeGroundTex = new Texture2D(texRes, texRes, TextureFormat.RGBA32, false);
            _biomeGroundTex.filterMode = FilterMode.Bilinear;
            _biomeGroundTex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[texRes * texRes];
            float totalSpan = mapSize + 50f;
            float halfSpan = totalSpan * 0.5f;

            for (int y = 0; y < texRes; y++)
            {
                float wy = Mathf.Lerp(-halfSpan, halfSpan, y / (float)(texRes - 1));
                for (int x = 0; x < texRes; x++)
                {
                    float wx = Mathf.Lerp(-halfSpan, halfSpan, x / (float)(texRes - 1));
                    Vector2 wPos = new Vector2(wx, wy);
                    if (!IsInsidePlayableMap(wPos, -2f))
                    {
                        pixels[y * texRes + x] = new Color(0.06f, 0.06f, 0.08f, 1f);
                        continue;
                    }
                    BiomeType biome = GetBiomeAt(wPos);
                    Color baseCol = GetBiomeGroundColor(biome);
                    float macro = (Mathf.PerlinNoise(wx * 0.07f + 12f, wy * 0.07f + 19f) - 0.5f) * 0.08f;
                    float fine = (Mathf.PerlinNoise(wx * 0.24f + 53f, wy * 0.24f + 91f) - 0.5f) * 0.055f;
                    float grain = macro + fine;
                    Color finalCol = new Color(
                        Mathf.Clamp01(baseCol.r + grain),
                        Mathf.Clamp01(baseCol.g + grain),
                        Mathf.Clamp01(baseCol.b + grain),
                        1f);
                    pixels[y * texRes + x] = finalCol;
                }
            }
            _biomeGroundTex.SetPixels32(pixels);
            _biomeGroundTex.Apply();
            _biomeGroundSprite = Sprite.Create(_biomeGroundTex, new Rect(0, 0, texRes, texRes), new Vector2(0.5f, 0.5f), texRes / totalSpan);

            GameObject biomeGround = new GameObject("BiomeGround");
            biomeGround.transform.SetParent(_mapRoot);
            var bsr = biomeGround.AddComponent<SpriteRenderer>();
            bsr.sprite = _biomeGroundSprite;
            bsr.sortingOrder = -51;

            // Subtle grass/stone micro-detail overlay
            GameObject ground = new GameObject("GroundDetail");
            ground.transform.SetParent(_mapRoot);
            var sr = ground.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.GrassTileSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(mapSize + 50f, mapSize + 50f);
            sr.color = new Color(1f, 1f, 1f, 0.26f);
            sr.sortingOrder = -50;

            // Biome-tinted atmosphere patches (crystal pools, ember vents, moss patches)
            for (int i = 0; i < 65; i++)
            {
                GameObject patch = new GameObject("BiomePatch");
                patch.transform.SetParent(_mapRoot);
                float x = Random.Range(-HalfSize + 12f, HalfSize - 12f);
                float y = Random.Range(-HalfSize + 12f, HalfSize - 12f);
                float w = Random.Range(14f, 36f);
                float h = Random.Range(14f, 36f);
                patch.transform.position = new Vector3(x, y, 0f);
                patch.transform.localScale = new Vector3(w, h, 1f);
                patch.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 180f));
                var psr = patch.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                BiomeType b = GetBiomeAt(new Vector2(x, y));
                psr.color = b switch
                {
                    BiomeType.CrystalGrotto => i % 2 == 0 ? new Color(0.24f, 0.58f, 0.92f, 0.24f) : new Color(0.68f, 0.28f, 0.86f, 0.20f),
                    BiomeType.AshBasalt => i % 2 == 0 ? new Color(0.88f, 0.34f, 0.12f, 0.20f) : new Color(0.10f, 0.09f, 0.10f, 0.36f),
                    BiomeType.MushroomHollow => i % 2 == 0 ? new Color(0.18f, 0.78f, 0.66f, 0.22f) : new Color(0.45f, 0.30f, 0.78f, 0.18f),
                    BiomeType.SandstoneRuin => i % 2 == 0 ? new Color(0.62f, 0.50f, 0.30f, 0.30f) : new Color(0.36f, 0.29f, 0.18f, 0.26f),
                    BiomeType.FrostTundra => i % 2 == 0 ? new Color(0.58f, 0.84f, 0.98f, 0.24f) : new Color(0.36f, 0.56f, 0.78f, 0.22f),
                    BiomeType.ToxicMire => i % 2 == 0 ? new Color(0.46f, 0.86f, 0.20f, 0.24f) : new Color(0.22f, 0.42f, 0.14f, 0.28f),
                    BiomeType.ObsidianRift => i % 2 == 0 ? new Color(0.56f, 0.20f, 0.88f, 0.22f) : new Color(0.08f, 0.06f, 0.14f, 0.38f),
                    BiomeType.AmberSteppe => i % 2 == 0 ? new Color(0.82f, 0.54f, 0.18f, 0.26f) : new Color(0.48f, 0.32f, 0.14f, 0.26f),
                    BiomeType.BioluminescentReef => i % 2 == 0 ? new Color(0.14f, 0.84f, 0.90f, 0.24f) : new Color(0.92f, 0.36f, 0.64f, 0.18f),
                    _ => i % 2 == 0 ? new Color(0.22f, 0.46f, 0.20f, 0.32f) : new Color(0.34f, 0.55f, 0.25f, 0.26f)
                };
                psr.sortingOrder = -49;
            }

            // Organic Jagged Cavern Perimeter Walls (72 overlapping rock segments + inner cliff outcrops)
            const int segCount = 72;
            Color caveColA = new Color(0.15f, 0.15f, 0.19f);
            Color caveColB = new Color(0.20f, 0.19f, 0.24f);
            for (int i = 0; i < segCount; i++)
            {
                float t0 = (i / (float)segCount) * Mathf.PI * 2f;
                float t1 = ((i + 1) / (float)segCount) * Mathf.PI * 2f;
                Vector2 p0 = GetCavePerimeterPoint(t0, HalfSize + 4.5f);
                Vector2 p1 = GetCavePerimeterPoint(t1, HalfSize + 4.5f);
                Vector2 mid = (p0 + p1) * 0.5f;
                Vector2 delta = p1 - p0;
                float segLen = delta.magnitude + 7.5f;
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

                GameObject wall = CreateTiledBox($"CaveBorder_{i}", mid, new Vector2(segLen, 14f), ProceduralAssetFactory.CaveWallTileSprite, i % 2 == 0 ? caveColA : caveColB, 5, true);
                wall.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                wall.tag = "Wall";

                // Rugged multi-scale rock protrusions + high-res cliff fracture decals along the inner cavern edge
                Vector2 inward = -mid.normalized;
                Vector2 rockPos = mid + inward * Random.Range(5.0f, 7.6f);
                GameObject outcrop = new GameObject($"CaveOutcrop_{i}");
                outcrop.transform.SetParent(_mapRoot);
                outcrop.transform.position = rockPos;
                float rScale = Random.Range(2.4f, 4.2f);
                outcrop.transform.localScale = new Vector3(rScale, rScale, 1f);
                outcrop.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                outcrop.tag = "Wall";
                var rsr = outcrop.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralAssetFactory.RockSprite;
                rsr.color = i % 2 == 0 ? new Color(0.22f, 0.22f, 0.27f) : new Color(0.17f, 0.18f, 0.22f);
                rsr.sortingOrder = 6;
                outcrop.AddComponent<CircleCollider2D>().radius = 0.85f;

                // High-resolution border cliff & crack decal right on the transition into the arena
                GameObject decal = new GameObject($"BorderCliffDecal_{i}");
                decal.transform.SetParent(_mapRoot);
                decal.transform.position = mid + inward * Random.Range(7.4f, 10.6f);
                float dScale = Random.Range(1.35f, 2.25f);
                decal.transform.localScale = new Vector3(dScale, dScale * Random.Range(0.75f, 1.15f), 1f);
                decal.transform.rotation = Quaternion.Euler(0f, 0f, angle + Random.Range(-25f, 25f));
                var dsr = decal.AddComponent<SpriteRenderer>();
                dsr.sprite = ProceduralAssetFactory.BorderCliffDecalSprite;
                dsr.color = new Color(0.24f, 0.25f, 0.30f, 0.72f);
                dsr.sortingOrder = -44;
            }

            // Outer safety bounds
            float wallThickness = 6f;
            float offset = HalfSize + 14f;
            CreateStaticBox("BorderTop", new Vector2(0, offset), new Vector2(mapSize + 36f, wallThickness), caveColA, -10, true);
            CreateStaticBox("BorderBottom", new Vector2(0, -offset), new Vector2(mapSize + 36f, wallThickness), caveColA, -10, true);
            CreateStaticBox("BorderLeft", new Vector2(-offset, 0), new Vector2(wallThickness, mapSize + 28f), caveColA, -10, true);
            CreateStaticBox("BorderRight", new Vector2(offset, 0), new Vector2(wallThickness, mapSize + 28f), caveColA, -10, true);
        }

        private void CreateTdmGroundAndBorders()
        {
            const int texRes = 512;
            _biomeGroundTex = new Texture2D(texRes, texRes, TextureFormat.RGBA32, false);
            _biomeGroundTex.filterMode = FilterMode.Bilinear;
            _biomeGroundTex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[texRes * texRes];
            float totalSpan = mapSize + 50f;
            float halfSpan = totalSpan * 0.5f;

            for (int y = 0; y < texRes; y++)
            {
                float wy = Mathf.Lerp(-halfSpan, halfSpan, y / (float)(texRes - 1));
                for (int x = 0; x < texRes; x++)
                {
                    float wx = Mathf.Lerp(-halfSpan, halfSpan, x / (float)(texRes - 1));
                    Vector2 wPos = new Vector2(wx, wy);
                    if (!IsInsidePlayableMap(wPos, -2f))
                    {
                        pixels[y * texRes + x] = new Color(0.06f, 0.06f, 0.08f, 1f);
                        continue;
                    }
                    BiomeType biome = GetBiomeAt(wPos);
                    Color baseCol = Color.Lerp(GetBiomeGroundColor(biome), new Color(0.20f, 0.22f, 0.26f), 0.55f);
                    float fine = (Mathf.PerlinNoise(wx * 0.20f + 53f, wy * 0.20f + 91f) - 0.5f) * 0.045f;
                    pixels[y * texRes + x] = new Color(
                        Mathf.Clamp01(baseCol.r + fine),
                        Mathf.Clamp01(baseCol.g + fine),
                        Mathf.Clamp01(baseCol.b + fine),
                        1f);
                }
            }
            _biomeGroundTex.SetPixels32(pixels);
            _biomeGroundTex.Apply();
            _biomeGroundSprite = Sprite.Create(_biomeGroundTex, new Rect(0, 0, texRes, texRes), new Vector2(0.5f, 0.5f), texRes / totalSpan);

            GameObject biomeGround = new GameObject("BiomeGround");
            biomeGround.transform.SetParent(_mapRoot);
            var bsr = biomeGround.AddComponent<SpriteRenderer>();
            bsr.sprite = _biomeGroundSprite;
            bsr.sortingOrder = -51;

            GameObject arenaPad = CreateTiledBox("TdmArenaFloor", Vector2.zero, new Vector2(_tdmHalfW * 2f, _tdmHalfH * 2f), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.24f, 0.26f, 0.30f, 0.48f), -50, false);
            arenaPad.name = "TdmArenaFloor";

            // Armored Perimeter Cavern Walls matching _tdmHalfW x _tdmHalfH + 45-degree corner bevels
            Color caveColA = new Color(0.16f, 0.16f, 0.20f);
            Color caveColB = new Color(0.21f, 0.20f, 0.25f);
            float wallThick = 10f;
            GameObject topW = CreateTiledBox("TdmBorderTop", new Vector2(0f, _tdmHalfH + wallThick * 0.5f), new Vector2(_tdmHalfW * 2f + 20f, wallThick), ProceduralAssetFactory.CaveWallTileSprite, caveColA, 5, true);
            GameObject botW = CreateTiledBox("TdmBorderBot", new Vector2(0f, -_tdmHalfH - wallThick * 0.5f), new Vector2(_tdmHalfW * 2f + 20f, wallThick), ProceduralAssetFactory.CaveWallTileSprite, caveColA, 5, true);
            GameObject leftW = CreateTiledBox("TdmBorderLeft", new Vector2(-_tdmHalfW - wallThick * 0.5f, 0f), new Vector2(wallThick, _tdmHalfH * 2f + 20f), ProceduralAssetFactory.CaveWallTileSprite, caveColB, 5, true);
            GameObject rightW = CreateTiledBox("TdmBorderRight", new Vector2(_tdmHalfW + wallThick * 0.5f, 0f), new Vector2(wallThick, _tdmHalfH * 2f + 20f), ProceduralAssetFactory.CaveWallTileSprite, caveColB, 5, true);
            topW.tag = "Wall";
            botW.tag = "Wall";
            leftW.tag = "Wall";
            rightW.tag = "Wall";

            // 45-degree chamfered corners so corners never become dead traps
            float bevelLen = tdmTeamCount == 2 ? 17f : 20f;
            Vector2[] cornerCenters =
            {
                new Vector2(-_tdmHalfW + 3f, _tdmHalfH - 3f),
                new Vector2(_tdmHalfW - 3f, _tdmHalfH - 3f),
                new Vector2(-_tdmHalfW + 3f, -_tdmHalfH + 3f),
                new Vector2(_tdmHalfW - 3f, -_tdmHalfH + 3f)
            };
            float[] cornerAngles = { 45f, -45f, -45f, 45f };
            for (int i = 0; i < 4; i++)
            {
                GameObject bevel = CreateTiledBox($"TdmBevel_{i}", cornerCenters[i], new Vector2(bevelLen, 7f), ProceduralAssetFactory.CaveWallTileSprite, caveColB, 5, true);
                bevel.transform.rotation = Quaternion.Euler(0f, 0f, cornerAngles[i]);
                bevel.tag = "Wall";
            }

            // Crisp high-res cliff & rubble decals framing the TDM/FFA perimeter walls
            for (int i = 0; i < 16; i++)
            {
                float t = i / 16f;
                Vector2 edgePos = (i < 4) ? new Vector2(Mathf.Lerp(-_tdmHalfW + 10f, _tdmHalfW - 10f, (i % 4) / 3f), _tdmHalfH - 2.2f)
                    : (i < 8) ? new Vector2(Mathf.Lerp(-_tdmHalfW + 10f, _tdmHalfW - 10f, (i % 4) / 3f), -_tdmHalfH + 2.2f)
                    : (i < 12) ? new Vector2(-_tdmHalfW + 2.2f, Mathf.Lerp(-_tdmHalfH + 10f, _tdmHalfH - 10f, (i % 4) / 3f))
                    : new Vector2(_tdmHalfW - 2.2f, Mathf.Lerp(-_tdmHalfH + 10f, _tdmHalfH - 10f, (i % 4) / 3f));
                GameObject decal = new GameObject($"TdmBorderDecal_{i}");
                decal.transform.SetParent(_mapRoot);
                decal.transform.position = edgePos;
                float ds = Random.Range(1.1f, 1.75f);
                decal.transform.localScale = new Vector3(ds, ds, 1f);
                decal.transform.rotation = Quaternion.Euler(0f, 0f, t * 360f);
                var dsr = decal.AddComponent<SpriteRenderer>();
                dsr.sprite = ProceduralAssetFactory.BorderCliffDecalSprite;
                dsr.color = new Color(0.24f, 0.25f, 0.30f, 0.64f);
                dsr.sortingOrder = -44;
            }

            // Outer safety bounds
            CreateStaticBox("BorderTop", new Vector2(0f, _tdmHalfH + 14f), new Vector2(_tdmHalfW * 2f + 36f, 6f), caveColA, -10, true);
            CreateStaticBox("BorderBottom", new Vector2(0f, -_tdmHalfH - 14f), new Vector2(_tdmHalfW * 2f + 36f, 6f), caveColA, -10, true);
            CreateStaticBox("BorderLeft", new Vector2(-_tdmHalfW - 14f, 0f), new Vector2(6f, _tdmHalfH * 2f + 28f), caveColA, -10, true);
            CreateStaticBox("BorderRight", new Vector2(_tdmHalfW + 14f, 0f), new Vector2(6f, _tdmHalfH * 2f + 28f), caveColA, -10, true);
        }

        private void BuildTdmArenaLayout()
        {
            TdmCenter = Vector2.zero;
            BuildTdmCenterArena(tdmTeamCount == 4);

            if (tdmTeamCount == 2)
                BuildTdm2TeamArena();
            else
                BuildTdm4TeamArena();

            // Populate global navigation waypoints from structured TDM route nodes + spawn zones
            for (int i = 0; i < TdmRouteNodes.Count; i++)
                Waypoints.Add(TdmRouteNodes[i]);
            for (int i = 0; i < TdmSpawnZones.Count; i++)
                Waypoints.Add(TdmSpawnZones[i].center);
        }

        private void BuildTdmCenterArena(bool fourTeam)
        {
            Vector2 c = Vector2.zero;
            float w = fourTeam ? 20f : 18f;
            float h = fourTeam ? 20f : 15f;
            PlazaRects.Add(new Rect(-w * 0.5f, -h * 0.5f, w, h));
            Pois.Add(new PoiZone { name = tdmDominationMode ? "ZONE B" : "MITTE", type = PoiType.City, center = c, radius = 11f });

            CreateTiledBox("TdmCenterPlaza", c, new Vector2(w, h), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.28f, 0.30f, 0.35f), -44, false);
            CreateTiledBox("TdmCenterInner", c, new Vector2(9.5f, 9.5f), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.23f, 0.26f, 0.32f), -43, false);
            GroundDecor("TdmCenterRingOuter", c, new Vector2(8.0f, 8.0f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.96f, 0.78f, 0.24f, 0.42f), -42);
            GroundDecor("TdmCenterRingInner", c, new Vector2(3.8f, 3.8f), ProceduralAssetFactory.CircleOutlineSprite, new Color(0.32f, 0.86f, 1f, 0.45f), -42);
            GroundGlow(c, 9.5f, new Color(0.98f, 0.74f, 0.20f, 0.16f));

            // Four symmetrical L-shaped bunker cover bastions around Mitte (leaves center N/S & E/W cross-cuts clear)
            Color wallCol = new Color(0.32f, 0.35f, 0.40f);
            float bx = fourTeam ? 6.0f : 5.4f;
            float by = fourTeam ? 6.0f : 4.8f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector2 corner = new Vector2(sx * bx, sy * by);
                    CreateWallSegment(_mapRoot, corner + new Vector2(-sx * 1.3f, 0f), new Vector2(2.8f, 0.62f), wallCol, 760f, WallStyle.Bunker);
                    CreateWallSegment(_mapRoot, corner + new Vector2(0f, -sy * 1.15f), new Vector2(0.62f, 2.5f), wallCol, 760f, WallStyle.Bunker);
                    SpawnFurniture(_mapRoot, corner + new Vector2(-sx * 1.1f, -sy * 1.1f), new Vector2(1.1f, 1.1f), new Color(0.52f, 0.44f, 0.30f), 140f);
                }
            }

            // Mid sandbag peek cover + risk/reward explosive barrels
            if (fourTeam)
            {
                SpawnFurniture(_mapRoot, new Vector2(0f, 3.5f), new Vector2(2.5f, 0.75f), new Color(0.54f, 0.48f, 0.35f), 170f);
                SpawnFurniture(_mapRoot, new Vector2(0f, -3.5f), new Vector2(2.5f, 0.75f), new Color(0.54f, 0.48f, 0.35f), 170f);
                SpawnFurniture(_mapRoot, new Vector2(3.5f, 0f), new Vector2(0.75f, 2.5f), new Color(0.54f, 0.48f, 0.35f), 170f);
                SpawnFurniture(_mapRoot, new Vector2(-3.5f, 0f), new Vector2(0.75f, 2.5f), new Color(0.54f, 0.48f, 0.35f), 170f);
            }
            else
            {
                SpawnFurniture(_mapRoot, new Vector2(0f, 3.1f), new Vector2(2.6f, 0.75f), new Color(0.54f, 0.48f, 0.35f), 170f);
                SpawnFurniture(_mapRoot, new Vector2(0f, -3.1f), new Vector2(2.6f, 0.75f), new Color(0.54f, 0.48f, 0.35f), 170f);
            }

            float barrelR = fourTeam ? 8.2f : 7.4f;
            SpawnExplosiveBarrel(_mapRoot, new Vector2(barrelR, 0f));
            SpawnExplosiveBarrel(_mapRoot, new Vector2(-barrelR, 0f));
            SpawnExplosiveBarrel(_mapRoot, new Vector2(0f, fourTeam ? barrelR : 6.4f));
            SpawnExplosiveBarrel(_mapRoot, new Vector2(0f, fourTeam ? -barrelR : -6.4f));

            float lampX = fourTeam ? 8.5f : 7.8f;
            float lampY = fourTeam ? 8.5f : 6.5f;
            SpawnLampPost(new Vector2(-lampX, lampY), 5.0f);
            SpawnLampPost(new Vector2(lampX, lampY), 5.0f);
            SpawnLampPost(new Vector2(-lampX, -lampY), 5.0f);
            SpawnLampPost(new Vector2(lampX, -lampY), 5.0f);

            // Power loot in the center to reward controlling Mitte
            SpawnTdmPowerLootCluster(c);
            TdmRouteNodes.Add(c);
            float nodeDist = fourTeam ? 9.5f : 7.5f;
            TdmRouteNodes.Add(new Vector2(0f, nodeDist));
            TdmRouteNodes.Add(new Vector2(0f, -nodeDist));
            TdmRouteNodes.Add(new Vector2(9.5f, 0f));
            TdmRouteNodes.Add(new Vector2(-9.5f, 0f));
        }

        private void BuildTdm2TeamArena()
        {
            // Compact CoD-style 3-Lane Map (West vs East) with narrow side cross-cuts ("kleine Zusatzgänge")
            Vector2 westCenter = new Vector2(-40f, 0f);
            Vector2 eastCenter = new Vector2(40f, 0f);
            BuildTdm2TeamBase(0, "TEAM BLAU", westCenter, 1f, new Color(0.24f, 0.62f, 0.96f));
            BuildTdm2TeamBase(1, "TEAM ROT", eastCenter, -1f, new Color(0.92f, 0.26f, 0.24f));

            // 3 Primary CoD Corridors (Nord-Gang, Mitte-Gang, Süd-Gang)
            AddRoadSegment(new Vector2(-38f, 22f), new Vector2(38f, 22f), 4.6f);   // Nord-Gang
            AddRoadSegment(new Vector2(-40f, 0f), new Vector2(40f, 0f), 4.8f);     // Mitte-Gang
            AddRoadSegment(new Vector2(-38f, -22f), new Vector2(38f, -22f), 4.6f); // Süd-Gang

            // Base feeder corridors to Nord & Süd lanes
            AddRoadSegment(westCenter, new Vector2(-38.5f, 20f), 4.0f);
            AddRoadSegment(westCenter, new Vector2(-38.5f, -20f), 4.0f);
            AddRoadSegment(eastCenter, new Vector2(38.5f, 20f), 4.0f);
            AddRoadSegment(eastCenter, new Vector2(38.5f, -20f), 4.0f);

            // Small Cross-Cut Side Alleys ("kleine Zusatzgänge") connecting the 3 lanes cleanly
            AddRoadSegment(new Vector2(0f, -22f), new Vector2(0f, 22f), 3.6f);         // Center cross-cut (x = 0)
            AddRoadSegment(new Vector2(-20.25f, -22f), new Vector2(-20.25f, 22f), 3.6f); // West flank cross-cut
            AddRoadSegment(new Vector2(20.25f, -22f), new Vector2(20.25f, 22f), 3.6f);   // East flank cross-cut

            // Nord-Gang Central Depot + Süd-Gang Central Bunker
            Pois.Add(new PoiZone { name = "NORD-GANG", type = PoiType.MilitaryBase, center = new Vector2(0f, 22f), radius = 10f });
            Pois.Add(new PoiZone { name = "SÜD-GANG", type = PoiType.BunkerComplex, center = new Vector2(0f, -22f), radius = 10f });
            BuildTdmOpenPavilion("TdmNordDepot", new Vector2(0f, 22f), 10.5f, 6.5f, openN: false, openS: true, openW: true, openE: true, bunkerStyle: true, highTierLoot: true);
            BuildTdmOpenPavilion("TdmSuedBunker", new Vector2(0f, -22f), 10.5f, 6.5f, openN: true, openS: false, openW: true, openE: true, bunkerStyle: false, highTierLoot: true);

            // Solid Lane Rock Dividers shaping 3 tight lanes + narrow cross-cut alleys at x = 0 (5.4u) and x = ±20.25 (5.1u)
            BuildTdmRockDivider("TdmDividerNW_In", new Vector2(-10.2f, 11.5f), new Vector2(15.0f, 6.5f));
            BuildTdmRockDivider("TdmDividerNE_In", new Vector2(10.2f, 11.5f), new Vector2(15.0f, 6.5f));
            BuildTdmRockDivider("TdmDividerSW_In", new Vector2(-10.2f, -11.5f), new Vector2(15.0f, 6.5f));
            BuildTdmRockDivider("TdmDividerSE_In", new Vector2(10.2f, -11.5f), new Vector2(15.0f, 6.5f));

            BuildTdmRockDivider("TdmDividerNW_Out", new Vector2(-26.9f, 11.5f), new Vector2(8.2f, 6.5f));
            BuildTdmRockDivider("TdmDividerNE_Out", new Vector2(26.9f, 11.5f), new Vector2(8.2f, 6.5f));
            BuildTdmRockDivider("TdmDividerSW_Out", new Vector2(-26.9f, -11.5f), new Vector2(8.2f, 6.5f));
            BuildTdmRockDivider("TdmDividerSE_Out", new Vector2(26.9f, -11.5f), new Vector2(8.2f, 6.5f));

            // 4 Symmetric Compact Flank Outpost Rooms aligned over the side cross-cuts (narrow CQB sightlines)
            BuildTdmOpenPavilion("TdmOutpostNW", new Vector2(-19.5f, 22f), 7.2f, 5.2f, openN: true, openS: true, openW: true, openE: true, bunkerStyle: false, highTierLoot: false);
            BuildTdmOpenPavilion("TdmOutpostNE", new Vector2(19.5f, 22f), 7.2f, 5.2f, openN: true, openS: true, openW: true, openE: true, bunkerStyle: false, highTierLoot: false);
            BuildTdmOpenPavilion("TdmOutpostSW", new Vector2(-19.5f, -22f), 7.2f, 5.2f, openN: true, openS: true, openW: true, openE: true, bunkerStyle: false, highTierLoot: false);
            BuildTdmOpenPavilion("TdmOutpostSE", new Vector2(19.5f, -22f), 7.2f, 5.2f, openN: true, openS: true, openW: true, openE: true, bunkerStyle: false, highTierLoot: false);

            // Mid-lane & outer-lane tactical cover bunkers + route checkpoints (symmetrical)
            for (int sx = -1; sx <= 1; sx += 2)
            {
                // Mid-lane tactical peek cover at x = ±19 & ±28.5
                SpawnFurniture(_mapRoot, new Vector2(sx * 19f, 2.8f), new Vector2(0.95f, 2.6f), new Color(0.54f, 0.49f, 0.36f), 175f);
                SpawnFurniture(_mapRoot, new Vector2(sx * 19f, -2.8f), new Vector2(0.95f, 2.6f), new Color(0.54f, 0.49f, 0.36f), 175f);
                SpawnTdmBalancedPickups(new Vector2(sx * 20.25f, 0f), highTier: false);

                // Nord & Süd lane choke crates + side-cut junction nodes
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    SpawnFurniture(_mapRoot, new Vector2(sx * 10.5f, sy * 22f), new Vector2(2.4f, 0.95f), new Color(0.42f, 0.46f, 0.52f), 180f);
                    SpawnStealthBush(new Vector2(sx * 28.5f, sy * 23.5f), BiomeType.MossCavern);

                    TdmRouteNodes.Add(new Vector2(sx * 20.25f, sy * 11.5f)); // Side cross-cut alley
                    TdmRouteNodes.Add(new Vector2(sx * 20.25f, sy * 22f));   // Outpost junction
                    TdmRouteNodes.Add(new Vector2(sx * 28.5f, sy * 22f));    // Outer Nord/Sued lane waypoint
                    TdmRouteNodes.Add(new Vector2(sx * 32.6f, sy * 11.5f));  // Base feeder cut
                    TdmRouteNodes.Add(new Vector2(sx * 38.5f, sy * 20f));    // Corner flank base
                }

                TdmRouteNodes.Add(new Vector2(sx * 20.25f, 0f));
                TdmRouteNodes.Add(new Vector2(sx * 28.5f, 0f));
                TdmRouteNodes.Add(new Vector2(sx * 34.0f, 0f));
            }
            TdmRouteNodes.Add(new Vector2(0f, 11.5f));
            TdmRouteNodes.Add(new Vector2(0f, -11.5f));
            TdmRouteNodes.Add(new Vector2(0f, 22f));
            TdmRouteNodes.Add(new Vector2(0f, -22f));

            // 4 Corner Flank/Flip Spawn Zones
            BuildTdmCornerFlipZone(-1, "NW-FLANKBASIS", new Vector2(-38.5f, 20f));
            BuildTdmCornerFlipZone(-1, "SO-FLANKBASIS", new Vector2(38.5f, -20f));
            BuildTdmCornerFlipZone(-1, "SW-FLANKBASIS", new Vector2(-38.5f, -20f));
            BuildTdmCornerFlipZone(-1, "NO-FLANKBASIS", new Vector2(38.5f, 20f));

            // Structured 3-Lane + Cross-Cut Patrol Paths so bots fight across ALL corridors
            TdmLanes.Add(new List<Vector2>
            {
                new Vector2(-38.5f, 20f), new Vector2(-28.5f, 22f), new Vector2(-19.5f, 22f),
                new Vector2(0f, 22f), new Vector2(19.5f, 22f), new Vector2(28.5f, 22f), new Vector2(38.5f, 20f)
            }); // Nord-Gang
            TdmLanes.Add(new List<Vector2>
            {
                new Vector2(-32f, 0f), new Vector2(-20.25f, 0f), new Vector2(0f, 0f),
                new Vector2(20.25f, 0f), new Vector2(32f, 0f)
            }); // Mitte-Gang
            TdmLanes.Add(new List<Vector2>
            {
                new Vector2(-38.5f, -20f), new Vector2(-28.5f, -22f), new Vector2(-19.5f, -22f),
                new Vector2(0f, -22f), new Vector2(19.5f, -22f), new Vector2(28.5f, -22f), new Vector2(38.5f, -20f)
            }); // Süd-Gang
            TdmLanes.Add(new List<Vector2>
            {
                new Vector2(-32f, 0f), new Vector2(-20.25f, 0f), new Vector2(-20.25f, 22f),
                new Vector2(0f, 22f), new Vector2(0f, 0f), new Vector2(0f, -22f), new Vector2(-20.25f, -22f)
            }); // West-Zusatzgänge Rotation
            TdmLanes.Add(new List<Vector2>
            {
                new Vector2(32f, 0f), new Vector2(20.25f, 0f), new Vector2(20.25f, -22f),
                new Vector2(0f, -22f), new Vector2(0f, 0f), new Vector2(0f, 22f), new Vector2(20.25f, 22f)
            }); // Ost-Zusatzgänge Rotation

            // A (NW Outpost on Nord-Gang), B (Mitte), C (SE Outpost on Süd-Gang)
            DominationZonePositions = new[]
            {
                new Vector2(-19.5f, 22f),
                new Vector2(0f, 0f),
                new Vector2(19.5f, -22f)
            };
            if (tdmDominationMode)
            {
                Pois.Add(new PoiZone { name = "ZONE A", type = PoiType.Outpost, center = DominationZonePositions[0], radius = 8f });
                Pois.Add(new PoiZone { name = "ZONE C", type = PoiType.Outpost, center = DominationZonePositions[2], radius = 8f });
            }
        }

        private void BuildTdm4TeamArena()
        {
            Color[] teamCols =
            {
                new Color(0.24f, 0.62f, 0.96f),
                new Color(0.92f, 0.26f, 0.24f),
                new Color(0.24f, 0.84f, 0.44f),
                new Color(0.96f, 0.74f, 0.20f)
            };
            string[] teamLabels = { "TEAM BLAU", "TEAM ROT", "TEAM GRÜN", "TEAM GOLD" };
            Vector2[] cornerCenters =
            {
                new Vector2(-41f, 41f),  // Team 0: NW
                new Vector2(41f, -41f),  // Team 1: SE
                new Vector2(41f, 41f),   // Team 2: NE
                new Vector2(-41f, -41f)  // Team 3: SW
            };

            for (int t = 0; t < 4; t++)
            {
                BuildTdm4TeamCornerBase(t, teamLabels[t], cornerCenters[t], teamCols[t]);
                AddRoadSegment(cornerCenters[t], Vector2.zero, 4.6f); // Diagonal push corridors straight to Mitte
            }

            // 4 Cardinal Flank Bastions + Cardinal Cross-Corridors + Inner & Outer Ring Routes ("mehr Gänge")
            Vector2[] cardCenters =
            {
                new Vector2(0f, 43f),   // Nord
                new Vector2(0f, -43f),  // Süd
                new Vector2(43f, 0f),   // Ost
                new Vector2(-43f, 0f)   // West
            };
            string[] cardLabels = { "NORD-BASTION", "SÜD-BASTION", "OST-DEPOT", "WEST-WACHE" };

            // Cardinal cross-corridors straight through Mitte
            AddRoadSegment(cardCenters[0], cardCenters[1], 4.4f);
            AddRoadSegment(cardCenters[2], cardCenters[3], 4.4f);

            // Inner ring connector corridor around Mitte
            AddRoadSegment(new Vector2(-18f, 18f), new Vector2(18f, 18f), 3.8f);
            AddRoadSegment(new Vector2(18f, 18f), new Vector2(18f, -18f), 3.8f);
            AddRoadSegment(new Vector2(18f, -18f), new Vector2(-18f, -18f), 3.8f);
            AddRoadSegment(new Vector2(-18f, -18f), new Vector2(-18f, 18f), 3.8f);

            // Outer ring road connecting corners via cardinal bastions
            AddRoadSegment(cornerCenters[0], cardCenters[0], 4.4f);
            AddRoadSegment(cardCenters[0], cornerCenters[2], 4.4f);
            AddRoadSegment(cornerCenters[2], cardCenters[2], 4.4f);
            AddRoadSegment(cardCenters[2], cornerCenters[1], 4.4f);
            AddRoadSegment(cornerCenters[1], cardCenters[1], 4.4f);
            AddRoadSegment(cardCenters[1], cornerCenters[3], 4.4f);
            AddRoadSegment(cornerCenters[3], cardCenters[3], 4.4f);
            AddRoadSegment(cardCenters[3], cornerCenters[0], 4.4f);

            for (int c = 0; c < 4; c++)
            {
                Vector2 card = cardCenters[c];
                Pois.Add(new PoiZone { name = cardLabels[c], type = PoiType.Outpost, center = card, radius = 11f });
                BuildTdmOpenPavilion($"TdmCard_{c}", card, 10.2f, 8.2f, openN: true, openS: true, openW: true, openE: true, bunkerStyle: true, highTierLoot: true);
                BuildTdmCornerFlipZone(-1, cardLabels[c], card);
                TdmRouteNodes.Add(card);
            }

            // 8 Inner Quadrant Rock Dividers creating cardinal corridors, diagonal lanes, and inner ring cross-cuts
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    BuildTdmRockDivider($"TdmDivA_{sx}_{sy}", new Vector2(sx * 11.5f, sy * 28.5f), new Vector2(8.5f, 5.5f));
                    BuildTdmRockDivider($"TdmDivB_{sx}_{sy}", new Vector2(sx * 28.5f, sy * 11.5f), new Vector2(5.5f, 8.5f));
                }
            }

            // 4 Outer Flank Divider Blocks splitting perimeter flank paths into dual alleys
            BuildTdmRockDivider("TdmOutDiv_NW", new Vector2(-22f, 43f), new Vector2(7.5f, 4.5f));
            BuildTdmRockDivider("TdmOutDiv_NE", new Vector2(22f, 43f), new Vector2(7.5f, 4.5f));
            BuildTdmRockDivider("TdmOutDiv_SW", new Vector2(-22f, -43f), new Vector2(7.5f, 4.5f));
            BuildTdmRockDivider("TdmOutDiv_SE", new Vector2(22f, -43f), new Vector2(7.5f, 4.5f));
            BuildTdmRockDivider("TdmOutDiv_WN", new Vector2(-43f, 22f), new Vector2(4.5f, 7.5f));
            BuildTdmRockDivider("TdmOutDiv_WS", new Vector2(-43f, -22f), new Vector2(4.5f, 7.5f));
            BuildTdmRockDivider("TdmOutDiv_EN", new Vector2(43f, 22f), new Vector2(4.5f, 7.5f));
            BuildTdmRockDivider("TdmOutDiv_ES", new Vector2(43f, -22f), new Vector2(4.5f, 7.5f));

            // Cardinal mid-lane cover crates + route nodes
            TdmRouteNodes.Add(new Vector2(0f, 19f));
            TdmRouteNodes.Add(new Vector2(0f, -19f));
            TdmRouteNodes.Add(new Vector2(19f, 0f));
            TdmRouteNodes.Add(new Vector2(-19f, 0f));
            SpawnFurniture(_mapRoot, new Vector2(0f, 21f), new Vector2(2.6f, 0.9f), new Color(0.45f, 0.48f, 0.54f), 175f);
            SpawnFurniture(_mapRoot, new Vector2(0f, -21f), new Vector2(2.6f, 0.9f), new Color(0.45f, 0.48f, 0.54f), 175f);
            SpawnFurniture(_mapRoot, new Vector2(21f, 0f), new Vector2(0.9f, 2.6f), new Color(0.45f, 0.48f, 0.54f), 175f);
            SpawnFurniture(_mapRoot, new Vector2(-21f, 0f), new Vector2(0.9f, 2.6f), new Color(0.45f, 0.48f, 0.54f), 175f);

            // Mid-diagonal cover clusters at (±22, ±22) + inner ring nodes
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector2 midDiag = new Vector2(sx * 22f, sy * 22f);
                    SpawnFurniture(_mapRoot, midDiag + new Vector2(-sx * 2.4f, sy * 2.4f), new Vector2(2.2f, 0.9f), new Color(0.54f, 0.49f, 0.36f), 170f);
                    SpawnFurniture(_mapRoot, midDiag + new Vector2(sx * 2.4f, -sy * 2.4f), new Vector2(0.9f, 2.2f), new Color(0.54f, 0.49f, 0.36f), 170f);
                    SpawnStealthBush(midDiag + new Vector2(-sx * 4.5f, -sy * 1.5f), BiomeType.MossCavern);
                    SpawnTdmBalancedPickups(midDiag, highTier: false);
                    TdmRouteNodes.Add(midDiag);
                    TdmRouteNodes.Add(new Vector2(sx * 18f, sy * 18f));
                }
            }

            // Structured 4-Team Corridors (Outer Flanks, Cardinal Lanes, Diagonals)
            TdmLanes.Add(new List<Vector2> { new Vector2(-41f, 41f), new Vector2(-22f, 47.5f), new Vector2(0f, 43f), new Vector2(22f, 47.5f), new Vector2(41f, 41f) });
            TdmLanes.Add(new List<Vector2> { new Vector2(-41f, -41f), new Vector2(-22f, -47.5f), new Vector2(0f, -43f), new Vector2(22f, -47.5f), new Vector2(41f, -41f) });
            TdmLanes.Add(new List<Vector2> { new Vector2(-43f, 0f), new Vector2(-19f, 0f), new Vector2(0f, 0f), new Vector2(19f, 0f), new Vector2(43f, 0f) });
            TdmLanes.Add(new List<Vector2> { new Vector2(0f, 43f), new Vector2(0f, 19f), new Vector2(0f, 0f), new Vector2(0f, -19f), new Vector2(0f, -43f) });
            TdmLanes.Add(new List<Vector2> { new Vector2(-41f, 41f), new Vector2(-22f, 22f), new Vector2(0f, 0f), new Vector2(22f, -22f), new Vector2(41f, -41f) });
            TdmLanes.Add(new List<Vector2> { new Vector2(-41f, -41f), new Vector2(-22f, -22f), new Vector2(0f, 0f), new Vector2(22f, 22f), new Vector2(41f, 41f) });
        }

        private void BuildTdm2TeamBase(int teamId, string label, Vector2 center, float forwardDirX, Color teamCol)
        {
            PlazaRects.Add(new Rect(center.x - 6.5f, center.y - 12f, 13f, 24f));
            Pois.Add(new PoiZone { name = label, type = PoiType.Outpost, center = center, radius = 12f });

            CreateTiledBox($"BasePad_{teamId}", center, new Vector2(13f, 24f), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.25f, 0.27f, 0.32f), -44, false);
            GroundDecor($"BaseEmblem_{teamId}", center, new Vector2(8.5f, 8.5f), ProceduralAssetFactory.CircleOutlineSprite, new Color(teamCol.r, teamCol.g, teamCol.b, 0.48f), -42);
            GroundGlow(center, 11f, new Color(teamCol.r, teamCol.g, teamCol.b, 0.22f));

            // Forward protective cover walls facing arena (3 clean exits into Nord, Mitte, Süd)
            Color wallCol = Color.Lerp(new Color(0.30f, 0.32f, 0.36f), teamCol, 0.22f);
            float frontX = center.x + forwardDirX * 5.8f;
            CreateWallSegment(_mapRoot, new Vector2(frontX, 5.5f), new Vector2(0.70f, 4.4f), wallCol, 850f, WallStyle.Bunker);
            CreateWallSegment(_mapRoot, new Vector2(frontX, -5.5f), new Vector2(0.70f, 4.4f), wallCol, 850f, WallStyle.Bunker);
            SpawnFurniture(_mapRoot, center + new Vector2(forwardDirX * 3.2f, 0f), new Vector2(0.9f, 2.8f), new Color(0.54f, 0.49f, 0.36f), 190f);
            SpawnLampPost(center + new Vector2(-forwardDirX * 3.8f, 9.5f), 5.5f);
            SpawnLampPost(center + new Vector2(-forwardDirX * 3.8f, -9.5f), 5.5f);

            var pads = new Vector2[12];
            for (int i = 0; i < 12; i++)
            {
                int col = i / 6;
                int row = i % 6;
                float px = center.x - forwardDirX * (2.4f + col * 3.0f);
                float py = Mathf.Lerp(-9.2f, 9.2f, row / 5f);
                pads[i] = new Vector2(px, py);
            }

            TdmHomeSpawns.Add(center);
            TdmSpawnZones.Add(new TdmSpawnZone { defaultTeamId = teamId, label = label, center = center, pads = pads });
            SpawnTdmBalancedPickups(center + new Vector2(forwardDirX * 4.5f, 3.6f), highTier: false);
            SpawnTdmBalancedPickups(center + new Vector2(forwardDirX * 4.5f, -3.6f), highTier: false);
            SpawnUpgradeStation(center + new Vector2(forwardDirX * 2.2f, 6.2f));
        }

        private void BuildTdm4TeamCornerBase(int teamId, string label, Vector2 center, Color teamCol)
        {
            PlazaRects.Add(new Rect(center.x - 8f, center.y - 8f, 16f, 16f));
            Pois.Add(new PoiZone { name = label, type = PoiType.Outpost, center = center, radius = 11f });

            CreateTiledBox($"BasePad_{teamId}", center, new Vector2(15f, 15f), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.25f, 0.27f, 0.32f), -44, false);
            GroundDecor($"BaseEmblem_{teamId}", center, new Vector2(8.5f, 8.5f), ProceduralAssetFactory.CircleOutlineSprite, new Color(teamCol.r, teamCol.g, teamCol.b, 0.50f), -42);
            GroundGlow(center, 11f, new Color(teamCol.r, teamCol.g, teamCol.b, 0.24f));

            Vector2 toCenter = (-center).normalized;
            float sx = -Mathf.Sign(center.x); // points toward x=0
            float sy = -Mathf.Sign(center.y); // points toward y=0
            Color wallCol = Color.Lerp(new Color(0.30f, 0.32f, 0.36f), teamCol, 0.22f);

            // Protective angled forward cover leaving clean exits toward diagonal lane and both outer flanks
            CreateWallSegment(_mapRoot, center + new Vector2(sx * 6.4f, sy * 1.4f), new Vector2(0.70f, 4.4f), wallCol, 850f, WallStyle.Bunker);
            CreateWallSegment(_mapRoot, center + new Vector2(sx * 1.4f, sy * 6.4f), new Vector2(4.4f, 0.70f), wallCol, 850f, WallStyle.Bunker);
            SpawnFurniture(_mapRoot, center + toCenter * 3.8f, new Vector2(2.0f, 1.0f), new Color(0.54f, 0.49f, 0.36f), 190f);
            SpawnLampPost(center - toCenter * 4.8f, 5.5f);

            var pads = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4;
                int row = i / 4;
                pads[i] = center + new Vector2(-sx * (1.0f + row * 2.8f), (col - 1.5f) * 3.2f);
            }

            TdmHomeSpawns.Add(center);
            TdmSpawnZones.Add(new TdmSpawnZone { defaultTeamId = teamId, label = label, center = center, pads = pads });
            SpawnTdmBalancedPickups(center + toCenter * 5.8f, highTier: false);
            SpawnUpgradeStation(center + new Vector2(sx * 4.2f, -sy * 3.8f));
        }

        private void BuildTdmCornerFlipZone(int defaultTeamId, string label, Vector2 center)
        {
            CreateTiledBox($"FlipPad_{label}", center, new Vector2(8.5f, 6.5f), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.28f, 0.30f, 0.34f, 0.90f), -44, false);
            SpawnFurniture(_mapRoot, center + new Vector2(0f, 2.4f), new Vector2(2.2f, 0.75f), new Color(0.50f, 0.44f, 0.32f), 160f);
            SpawnFurniture(_mapRoot, center + new Vector2(0f, -2.4f), new Vector2(2.2f, 0.75f), new Color(0.50f, 0.44f, 0.32f), 160f);

            var pads = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                pads[i] = center + new Vector2((col - 1) * 2.4f, row == 0 ? -1.0f : 1.0f);
            }
            TdmSpawnZones.Add(new TdmSpawnZone { defaultTeamId = defaultTeamId, label = label, center = center, pads = pads });
        }

        private void BuildTdmOpenPavilion(string name, Vector2 center, float w, float h, bool openN, bool openS, bool openW, bool openE, bool bunkerStyle, bool highTierLoot)
        {
            Rect r = new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
            HouseBounds.Add(r);
            BuildingFloorRects.Add(r);

            GameObject pav = new GameObject(name);
            pav.transform.SetParent(_mapRoot);
            Sprite floorSp = bunkerStyle ? ProceduralAssetFactory.MetalGrateFloorSprite : ProceduralAssetFactory.WoodPlankFloorTileSprite;
            Color floorCol = bunkerStyle ? new Color(0.26f, 0.28f, 0.32f) : new Color(0.54f, 0.43f, 0.30f);
            CreateTiledBox("PavFloor", center, new Vector2(w, h), floorSp, floorCol, -40, false, pav.transform);

            float wallThick = bunkerStyle ? 0.65f : 0.52f;
            float doorWidth = Mathf.Min(2.8f, Mathf.Min(w, h) * 0.48f);
            float winWidth = Mathf.Min(2.4f, Mathf.Min(w, h) * 0.42f);
            Color wallCol = bunkerStyle ? new Color(0.28f, 0.30f, 0.34f) : new Color(0.40f, 0.35f, 0.31f);
            WallStyle style = bunkerStyle ? WallStyle.Bunker : WallStyle.Brick;
            float hp = bunkerStyle ? 820f : 520f;

            if (openN) CreateWallWithDoor(pav.transform, new Vector2(center.x, r.yMax), w, wallThick, true, doorWidth, wallCol, hp, addDoor: false, wallStyle: style);
            else CreateWallWithWindow(pav.transform, new Vector2(center.x, r.yMax), w, wallThick, true, winWidth, wallCol, hp, style);

            if (openS) CreateWallWithDoor(pav.transform, new Vector2(center.x, r.yMin), w, wallThick, true, doorWidth, wallCol, hp, addDoor: false, wallStyle: style);
            else CreateWallWithWindow(pav.transform, new Vector2(center.x, r.yMin), w, wallThick, true, winWidth, wallCol, hp, style);

            if (openW) CreateWallWithDoor(pav.transform, new Vector2(r.xMin, center.y), h, wallThick, false, doorWidth, wallCol, hp, addDoor: false, wallStyle: style);
            else CreateWallSegment(pav.transform, new Vector2(r.xMin, center.y), new Vector2(wallThick, h), wallCol, hp, style);

            if (openE) CreateWallWithDoor(pav.transform, new Vector2(r.xMax, center.y), h, wallThick, false, doorWidth, wallCol, hp, addDoor: false, wallStyle: style);
            else CreateWallSegment(pav.transform, new Vector2(r.xMax, center.y), new Vector2(wallThick, h), wallCol, hp, style);

            // Interior peek cover crate (keep Zone A/C dead-centers unobstructed in Domination mode)
            bool isDomFlagPav = tdmDominationMode && (name == "TdmOutpostNW" || name == "TdmOutpostSE");
            if (isDomFlagPav)
            {
                SpawnFurniture(pav.transform, center + new Vector2(-2.15f, -1.35f), new Vector2(0.95f, 0.90f), new Color(0.50f, 0.38f, 0.22f), 140f);
                SpawnFurniture(pav.transform, center + new Vector2(2.15f, 1.35f), new Vector2(0.95f, 0.90f), new Color(0.50f, 0.38f, 0.22f), 140f);
            }
            else
            {
                SpawnFurniture(pav.transform, center, new Vector2(1.4f, 1.1f), new Color(0.50f, 0.38f, 0.22f), 140f);
            }
            SpawnTdmBalancedPickups(center + new Vector2(-w * 0.24f, 0f), highTier: highTierLoot);

            Waypoints.Add(center + new Vector2(w * 0.5f + 1.6f, 0f));
            Waypoints.Add(center + new Vector2(-w * 0.5f - 1.6f, 0f));
            TdmRouteNodes.Add(center);
        }

        private void BuildTdmRockDivider(string name, Vector2 center, Vector2 size)
        {
            GameObject ridge = CreateTiledBox(name, center, size, ProceduralAssetFactory.CaveWallTileSprite, new Color(0.19f, 0.20f, 0.25f), 5, true);
            ridge.tag = "Wall";
            Rect rect = new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
            HouseBounds.Add(rect);
            CaveWallRects.Add(rect);

            for (int c = -1; c <= 1; c += 2)
            {
                GameObject cap = new GameObject($"{name}_Cap");
                cap.transform.SetParent(_mapRoot);
                cap.transform.position = center + (size.x >= size.y ? new Vector2(c * size.x * 0.28f, 0f) : new Vector2(0f, c * size.y * 0.28f));
                float sc = Mathf.Min(size.x, size.y) * 0.72f;
                cap.transform.localScale = new Vector3(sc, sc, 1f);
                cap.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                var sr = cap.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralAssetFactory.RockSprite;
                sr.color = c < 0 ? new Color(0.24f, 0.24f, 0.30f) : new Color(0.18f, 0.19f, 0.24f);
                sr.sortingOrder = 6;
            }
        }

        private void SpawnTdmPowerLootCluster(Vector2 center)
        {
            for (int i = 0; i < 2; i++)
            {
                if (WeaponDatabase.Instance.RollLootWeaponAndRarity(isChest: true, isSupplyDrop: true, allowHighTier: true, allowMelee: false, out var w, out var rar) && w != null)
                {
                    int amt = w.maxStackCount > 1 ? w.maxStackCount : w.magazineSize;
                    PickupItem.SpawnWeapon(center + new Vector2(i == 0 ? -1.8f : 1.8f, 0f), w, rar, amt);
                }
            }
            SpawnRandomLooseHeal(center + new Vector2(0f, 1.9f));
            SpawnRandomLooseHeal(center + new Vector2(0f, -1.9f));
            SpawnRandomLooseAmmo(center + new Vector2(-3.1f, 1.2f));
            SpawnRandomLooseAmmo(center + new Vector2(3.1f, -1.2f));
        }

        private void SpawnTdmBalancedPickups(Vector2 pos, bool highTier)
        {
            var w = WeaponDatabase.Instance.GetRandomWeapon(allowHighTier: highTier, allowMelee: true);
            if (w != null && w.id != "melee_knife")
            {
                ItemRarity rar = w.isRelic
                    ? ItemRarity.Relic
                    : (highTier
                        ? WeaponDatabase.RollPreferredRarity(ItemRarity.Mythic, 0.55f, ItemRarity.Epic, true)
                        : WeaponDatabase.RollPreferredRarity(ItemRarity.Rare, 0.50f, ItemRarity.Uncommon, false));
                int amt = w.maxStackCount > 1 ? Random.Range(1, w.maxStackCount + 1) : w.magazineSize;
                PickupItem.SpawnWeapon(pos + new Vector2(-0.8f, 0f), w, rar, amt);
            }
            SpawnRandomLooseHeal(pos + new Vector2(0.9f, 0.3f));
            if (Random.value < 0.65f)
                SpawnRandomLooseAmmo(pos + new Vector2(0.2f, -0.9f));
        }

        public void SpawnArenaRefreshLoot(bool isTdm, bool isDomination)
        {
            if (isTdm)
            {
                SpawnTdmPowerLootCluster(TdmCenter);

                for (int i = 0; i < TdmSpawnZones.Count; i++)
                {
                    var zone = TdmSpawnZones[i];
                    if (zone.defaultTeamId < 0) continue;
                    Vector2 dirToCenter = (-zone.center).sqrMagnitude > 0.1f ? (-zone.center).normalized : Vector2.right;
                    if (tdmTeamCount == 2)
                    {
                        SpawnTdmBalancedPickups(zone.center + new Vector2(dirToCenter.x * 4.5f, 3.6f), highTier: false);
                        SpawnTdmBalancedPickups(zone.center + new Vector2(dirToCenter.x * 4.5f, -3.6f), highTier: false);
                    }
                    else
                    {
                        SpawnTdmBalancedPickups(zone.center + dirToCenter * 5.8f, highTier: false);
                    }
                }

                if (TdmRouteNodes.Count > 0)
                {
                    var pool = new List<Vector2>();
                    for (int i = 0; i < TdmRouteNodes.Count; i++)
                    {
                        if (TdmRouteNodes[i].sqrMagnitude > 2.0f)
                            pool.Add(TdmRouteNodes[i]);
                    }
                    for (int i = pool.Count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        (pool[i], pool[j]) = (pool[j], pool[i]);
                    }
                    int nodeDrops = Mathf.Min(pool.Count, tdmTeamCount == 4 ? 10 : 8);
                    for (int i = 0; i < nodeDrops; i++)
                        SpawnTdmBalancedPickups(pool[i] + Random.insideUnitCircle * 1.4f, highTier: i < 3 || isDomination);
                }

                for (int i = 0; i < 14; i++)
                {
                    Vector2 pos = FindClearPoint(1.0f);
                    float roll = Random.value;
                    if (roll < 0.56f) SpawnRandomLooseLoot(pos, true);
                    else if (roll < 0.82f) SpawnRandomLooseHeal(pos);
                    else SpawnRandomLooseAmmo(pos);
                }
                return;
            }

            // FFA Arena: fresh full-map loot rotation (shuffled pool of weapons + rare Relic chance + heals + ammo)
            var allWeapons = WeaponDatabase.Instance.weapons;
            var shuffled = new List<WeaponDefinition>(allWeapons.Count);
            for (int i = 0; i < allWeapons.Count; i++)
            {
                var w = allWeapons[i];
                if (w != null && w.id != "melee_knife" && ItemCustomizationSystem.IsWeaponEnabled(w.id))
                    shuffled.Add(w);
            }
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            int guaranteed = Mathf.Min(shuffled.Count, 28);
            int refreshRelicsSpawned = 0;
            for (int i = 0; i < guaranteed; i++)
            {
                var w = shuffled[i];
                ItemRarity rar;
                if (w.isRelic)
                {
                    if (refreshRelicsSpawned >= 1 ||
                        !ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Relic) ||
                        WeaponDatabase.Instance.IsRelicWeaponInMatch(w.id) ||
                        Random.value > 0.08f)
                        continue;
                    rar = ItemRarity.Relic;
                    refreshRelicsSpawned++;
                }
                else
                {
                    rar = WeaponDatabase.RollRarity(Random.value < 0.45f, allowRelic: false);
                }
                Vector2 pos = FindClearPoint(1.05f);
                int amt = w.maxStackCount > 1 ? Random.Range(1, w.maxStackCount + 1) : w.magazineSize;
                PickupItem.SpawnWeapon(pos, w, rar, amt);
            }

            for (int i = 0; i < 52; i++)
            {
                Vector2 pos = FindClearPoint(1.1f);
                float roll = Random.value;
                if (roll < 0.62f) SpawnRandomLooseLoot(pos, true);
                else if (roll < 0.85f) SpawnRandomLooseHeal(pos);
                else SpawnRandomLooseAmmo(pos);
            }
        }

        private void CreateInteriorCaveWalls()
        {
            // Scatter organic cavern rock massifs that create corridors & chokepoints
            int targetWalls = denseFfaLayout ? Random.Range(3, 5) : Random.Range(6, 11);
            int created = 0;
            int tries = 0;
            float wallMargin = denseFfaLayout ? Mathf.Min(16f, HalfSize * 0.22f) : 28f;
            float chokeMargin = denseFfaLayout ? Mathf.Min(18f, HalfSize * 0.25f) : 36f;
            Color baseCol = new Color(0.20f, 0.20f, 0.25f);
            Color capColA = new Color(0.24f, 0.24f, 0.30f);
            Color capColB = new Color(0.19f, 0.20f, 0.25f);

            while (created < targetWalls && tries < 420)
            {
                tries++;
                Vector2 center = new Vector2(Random.Range(-HalfSize + wallMargin, HalfSize - wallMargin), Random.Range(-HalfSize + wallMargin, HalfSize - wallMargin));
                if (!IsInsidePlayableMap(center, denseFfaLayout ? 10f : 18f) || IsInsideSettlementPlaza(center)) continue;

                Rect coreCheck = new Rect(center.x - 10f, center.y - 10f, 20f, 20f);
                if (OverlapsAnyHouse(coreCheck, denseFfaLayout ? 4.5f : 7.0f) || OverlapsAnyPlaza(coreCheck, denseFfaLayout ? 3.5f : 5.5f)) continue;

                int branches = Random.Range(2, 4);
                var pendingRects = new List<Rect>();

                for (int b = 0; b < branches; b++)
                {
                    float branchAngle = (b / (float)branches) * Mathf.PI * 2f + Random.Range(-0.45f, 0.45f);
                    int segs = Random.Range(3, 6);
                    Vector2 cursor = center;

                    for (int s = 0; s < segs; s++)
                    {
                        if (!IsInsidePlayableMap(cursor, 12f) || IsInsideSettlementPlaza(cursor))
                            break;

                        float segW = Random.Range(9.5f, 15.0f);
                        float segH = Random.Range(7.0f, 10.5f);
                        Rect segRect = new Rect(cursor.x - segW * 0.50f, cursor.y - segW * 0.50f, segW, segW);

                        // Check against POIs/houses/OTHER massifs, but NOT against segments of this same massif!
                        if (OverlapsAnyHouse(segRect, 4.5f) || OverlapsAnyPlaza(segRect, 4.5f))
                            break;

                        GameObject ridge = CreateTiledBox($"InteriorCaveWall_{created}_{b}_{s}", cursor, new Vector2(segW, segH), ProceduralAssetFactory.CaveWallTileSprite, baseCol, 5, true);
                        ridge.transform.rotation = Quaternion.Euler(0f, 0f, branchAngle * Mathf.Rad2Deg);
                        ridge.tag = "Wall";

                        for (int c = 0; c < 2; c++)
                        {
                            Vector2 capOff = new Vector2(Mathf.Cos(branchAngle), Mathf.Sin(branchAngle)) * ((c == 0 ? -0.22f : 0.22f) * segW);
                            GameObject cap = new GameObject("CaveCap");
                            cap.transform.SetParent(_mapRoot);
                            cap.transform.position = cursor + capOff;
                            cap.transform.localScale = new Vector3(segH * 0.82f, segH * 0.82f, 1f);
                            cap.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                            var csr = cap.AddComponent<SpriteRenderer>();
                            csr.sprite = ProceduralAssetFactory.RockSprite;
                            csr.color = c == 0 ? capColA : capColB;
                            csr.sortingOrder = 6;
                        }

                        pendingRects.Add(segRect);
                        branchAngle += Random.Range(-0.48f, 0.48f);
                        cursor += new Vector2(Mathf.Cos(branchAngle), Mathf.Sin(branchAngle)) * (segW * 0.68f);
                    }
                }

                if (pendingRects.Count > 0)
                {
                    HouseBounds.AddRange(pendingRects);
                    CaveWallRects.AddRange(pendingRects);
                    created++;
                }
            }

            // Add intentional Cavern Chokepoints (opposing rock wings with a 7.5m pass between them)
            int chokes = 0;
            int chokeTries = 0;
            int targetChokes = denseFfaLayout ? Random.Range(2, 3) : Random.Range(3, 5);
            while (chokes < targetChokes && chokeTries < 160)
            {
                chokeTries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + chokeMargin, HalfSize - chokeMargin), Random.Range(-HalfSize + chokeMargin, HalfSize - chokeMargin));
                if (!IsInsidePlayableMap(pos, denseFfaLayout ? 14f : 26f) || IsInsideSettlementPlaza(pos)) continue;
                Rect chkRect = new Rect(pos.x - 16f, pos.y - 16f, 32f, 32f);
                if (OverlapsAnyHouse(chkRect, denseFfaLayout ? 3.5f : 5f) || OverlapsAnyPlaza(chkRect, denseFfaLayout ? 3.5f : 5f)) continue;

                float ang = Random.Range(0f, Mathf.PI);
                Vector2 perp = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float gapHalf = Random.Range(3.6f, 4.4f); // 7.2m - 8.8m natural pass

                for (int side = -1; side <= 1; side += 2)
                {
                    for (int seg = 0; seg < 2; seg++)
                    {
                        float w = 11f;
                        float h = 7.5f;
                        Vector2 segPos = pos + perp * (side * (gapHalf + w * 0.5f + seg * 7.5f));
                        if (!IsInsidePlayableMap(segPos, 10f)) continue;
                        Rect r = new Rect(segPos.x - w * 0.5f, segPos.y - w * 0.5f, w, w);
                        if (OverlapsAnyHouse(r, 3.5f) || OverlapsAnyPlaza(r, 3.5f)) continue;

                        GameObject wing = CreateTiledBox($"CaveChoke_{chokes}_{side}_{seg}", segPos, new Vector2(w, h), ProceduralAssetFactory.CaveWallTileSprite, baseCol, 5, true);
                        wing.transform.rotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                        wing.tag = "Wall";

                        GameObject cap = new GameObject("CaveCap");
                        cap.transform.SetParent(_mapRoot);
                        cap.transform.position = segPos;
                        cap.transform.localScale = new Vector3(h * 0.85f, h * 0.85f, 1f);
                        cap.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                        var csr = cap.AddComponent<SpriteRenderer>();
                        csr.sprite = ProceduralAssetFactory.RockSprite;
                        csr.color = capColA;
                        csr.sortingOrder = 6;

                        HouseBounds.Add(r);
                        CaveWallRects.Add(r);
                    }
                }
                Waypoints.Add(pos);
                chokes++;
            }
        }

        private void GeneratePois()
        {
            string[] cityNames = { "Neo Kreisstadt", "Stahlburg", "Zentral-Plaza", "Metropolia", "Tiefenstadt", "Schieferheim", "Kristall-Metro", "Basalt-Viertel", "Dunkelmark", "Kesselstadt" };
            string[] villageNames = { "Mühlenbach", "Eichenbrück", "Sonnental", "Kiesberg", "Altdorf", "Bachheim" };
            string[] campNames = { "Silbersee-Camp", "Lagerfeuer-Bucht", "Waldrast" };
            string[] groveNames = { "Flüsterwald", "Mooslichtung", "Jäger-Dickicht", "Hirschgrund" };
            string[] militaryNames = { "Eisenwall-Basis", "Sektor-7 Bunker", "Taktik-Depot" };
            string[] industrialNames = { "Rostwerk", "Kraftwerk Süd", "Stahlhof" };
            string[] ruinsNames = { "Sonnen-Ruine", "Stein-Zitadelle", "Altes Heiligtum" };
            string[] trainNames = { "Güterbahnhof", "Nord-Bahnhof", "Gleiswerk" };
            string[] labNames = { "Bio-Labor", "Alpha-Forschung", "Cryo-Sektor" };
            string[] bunkerNames = { "Bunker Alpha", "Tiefe Festung", "Stahl-Bunker" };
            string[] outpostNames = { "Nord-Stützpunkt", "Wachposten Ost", "Feld-Kommando", "Späher-Bastion" };
            string[] mineNames = { "Saphir-Schacht", "Tiefe Ader", "Quarz-Grube" };
            string[] marketNames = { "Schatten-Basar", "Schwarzmarkt", "Händler-Halle" };
            string[] powerNames = { "Magma-Turbine", "Reaktor Nord", "Geothermie-Werk" };
            string[] subwayNames = { "Metro-Knoten", "Alte U-Bahn", "Schacht-Station" };
            string[] vaultNames = { "Sporen-Kuppel", "Grün-Gewölbe", "Flora-Sektor" };
            string[] scrapNames = { "Rost-Zitadelle", "Schrott-Bastion", "Eisen-Ring" };
            string[] metropolisNames = { "Großstadt-Zentrum", "Mega-Metro", "Kapitol-Sektor", "Titan-City", "Neopolis" };

            if (denseFfaLayout)
            {
                PlacePoiGroup(1, PoiType.City, 27f, cityNames, 26f, 5f);
                PlacePoiGroup(1, PoiType.MilitaryBase, 19f, militaryNames, 16f, 4f);
                PlacePoiGroup(1, PoiType.BunkerComplex, 18f, bunkerNames, 16f, 4f);
                PlacePoiGroup(1, PoiType.Village, 18f, villageNames, 16f, 4f);
                PlacePoiGroup(1, PoiType.Outpost, 15f, outpostNames, 14f, 4f);

                var ffaPool = new List<(PoiType type, float rad, string[] names)>
                {
                    (PoiType.CrystalMine, 18f, mineNames),
                    (PoiType.UndergroundMarket, 18f, marketNames),
                    (PoiType.ScrapFortress, 17f, scrapNames),
                    (PoiType.Campsite, 15f, campNames),
                    (PoiType.ForestGrove, 16f, groveNames),
                    (PoiType.AncientRuins, 15f, ruinsNames),
                    (PoiType.ResearchLab, 18f, labNames)
                };
                for (int i = ffaPool.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (ffaPool[i], ffaPool[j]) = (ffaPool[j], ffaPool[i]);
                }
                for (int i = 0; i < 4 && i < ffaPool.Count; i++)
                    PlacePoiGroup(1, ffaPool[i].type, ffaPool[i].rad, ffaPool[i].names, 14f, 4f);
                return;
            }

            // Optional mega Metropolis ("Großstadt") POI: spawns sometimes (~48%) in Royale matches
            bool hasMetropolis = Random.value < 0.48f;
            if (hasMetropolis)
                PlacePoiGroup(1, PoiType.Metropolis, 48f, metropolisNames, 54f, 28f);

            // Core cities & settlements always present, plus a randomized selection of specialized POIs so every match feels unique!
            PlacePoiGroup(hasMetropolis ? Random.Range(1, 3) : Random.Range(2, 4), PoiType.City, 34f, cityNames, 34f, 22f);
            PlacePoiGroup(Random.Range(1, 3), PoiType.MilitaryBase, 25f, militaryNames, 28f, 18f);
            PlacePoiGroup(Random.Range(1, 3), PoiType.BunkerComplex, 23f, bunkerNames, 26f, 17f);
            PlacePoiGroup(Random.Range(2, 4), PoiType.Outpost, 20f, outpostNames, 24f, 16f);
            PlacePoiGroup(Random.Range(2, 4), PoiType.Village, 23f, villageNames, 26f, 16f);

            // Shuffle specialized POIs and pick 7-10 of them per match
            var specPool = new List<(PoiType type, float rad, string[] names, float edge, float spacing)>
            {
                (PoiType.CrystalMine, 24f, mineNames, 26f, 16f),
                (PoiType.UndergroundMarket, 24f, marketNames, 26f, 16f),
                (PoiType.PowerPlant, 25f, powerNames, 28f, 17f),
                (PoiType.SubwayHub, 25f, subwayNames, 28f, 17f),
                (PoiType.BotanicalVault, 22f, vaultNames, 24f, 15f),
                (PoiType.ScrapFortress, 23f, scrapNames, 26f, 16f),
                (PoiType.IndustrialYard, 26f, industrialNames, 28f, 18f),
                (PoiType.TrainStation, 25f, trainNames, 28f, 18f),
                (PoiType.ResearchLab, 24f, labNames, 26f, 17f),
                (PoiType.Campsite, 19f, campNames, 24f, 15f),
                (PoiType.ForestGrove, 22f, groveNames, 24f, 15f),
                (PoiType.AncientRuins, 20f, ruinsNames, 24f, 15f)
            };
            for (int i = specPool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (specPool[i], specPool[j]) = (specPool[j], specPool[i]);
            }
            int pickCount = Random.Range(8, 12);
            for (int i = 0; i < pickCount && i < specPool.Count; i++)
            {
                var s = specPool[i];
                int cnt = Random.Range(1, 3);
                PlacePoiGroup(cnt, s.type, s.rad, s.names, s.edge, s.spacing);
            }
        }

        private void PlacePoiGroup(int count, PoiType type, float radius, string[] namePool, float edgeMargin, float extraSpacing)
        {
            int idxOffset = Random.Range(0, namePool.Length);
            for (int n = 0; n < count; n++)
            {
                bool placed = false;
                for (int tries = 0; tries < 80; tries++)
                {
                    Vector2 candidate = new Vector2(
                        Random.Range(-HalfSize + edgeMargin, HalfSize - edgeMargin),
                        Random.Range(-HalfSize + edgeMargin, HalfSize - edgeMargin)
                    );
                    if (!IsInsidePlayableMap(candidate, radius + (denseFfaLayout ? 4f : 14f))) continue;

                    bool overlap = false;
                    foreach (var p in Pois)
                    {
                        float minDist = p.radius + radius + extraSpacing;
                        if (Vector2.Distance(p.center, candidate) < minDist)
                        {
                            overlap = true;
                            break;
                        }
                    }
                    if (!overlap)
                    {
                        Pois.Add(new PoiZone
                        {
                            name = namePool[(idxOffset + n) % namePool.Length],
                            type = type,
                            center = candidate,
                            radius = radius
                        });
                        placed = true;
                        break;
                    }
                }
                if (!placed && Pois.Count == 0)
                {
                    Pois.Add(new PoiZone { name = namePool[0], type = type, center = Vector2.zero, radius = radius });
                }
            }
        }

        private void ConnectPoisWithRoads()
        {
            List<PoiZone> settlements = new List<PoiZone>();
            foreach (var p in Pois)
            {
                if (p.type == PoiType.City || p.type == PoiType.Village || p.type == PoiType.Campsite ||
                    p.type == PoiType.MilitaryBase || p.type == PoiType.IndustrialYard ||
                    p.type == PoiType.TrainStation || p.type == PoiType.ResearchLab ||
                    p.type == PoiType.BunkerComplex || p.type == PoiType.Outpost ||
                    p.type == PoiType.CrystalMine || p.type == PoiType.UndergroundMarket ||
                    p.type == PoiType.PowerPlant || p.type == PoiType.SubwayHub ||
                    p.type == PoiType.ScrapFortress || p.type == PoiType.Metropolis)
                    settlements.Add(p);
            }
            int n = settlements.Count;
            if (n < 2) return;

            // Prim's Minimum Spanning Tree for a clean, natural, non-cluttered road network
            bool[] inTree = new bool[n];
            inTree[0] = true;
            for (int edges = 0; edges < n - 1; edges++)
            {
                int bestA = -1, bestB = -1;
                float bestDistSq = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (!inTree[i]) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (inTree[j]) continue;
                        float dSq = (settlements[i].center - settlements[j].center).sqrMagnitude;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestA = i;
                            bestB = j;
                        }
                    }
                }
                if (bestA >= 0 && bestB >= 0)
                {
                    inTree[bestB] = true;
                    RouteRoadAroundCaves(settlements[bestA].center, settlements[bestB].center, 3.3f);
                }
            }
        }

        private void RouteRoadAroundCaves(Vector2 a, Vector2 b, float width)
        {
            if (IsRoadSegmentClear(a, b))
            {
                AddRoadSegment(a, b, width);
                return;
            }

            Vector2 mid = (a + b) * 0.5f;
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float[] offsets = { 16f, -16f, 28f, -28f, 42f, -42f };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 wp = mid + perp * offsets[i];
                if (!IsInsidePlayableMap(wp, 10f) || IsPointBlockedByCaveWall(wp, 3.5f)) continue;
                if (IsRoadSegmentClear(a, wp) && IsRoadSegmentClear(wp, b))
                {
                    AddRoadSegment(a, wp, width);
                    AddRoadSegment(wp, b, width);
                    Waypoints.Add(wp);
                    return;
                }
            }

            // Fallback: pick whichever half-way offset is clearest
            Vector2 bestWp = mid;
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 wp = mid + perp * offsets[i];
                if (IsInsidePlayableMap(wp, 10f) && !IsPointBlockedByCaveWall(wp, 3.5f))
                {
                    bestWp = wp;
                    break;
                }
            }
            AddRoadSegment(a, bestWp, width);
            AddRoadSegment(bestWp, b, width);
        }

        private bool IsRoadSegmentClear(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(a, b) / 4.5f));
            for (int s = 1; s < steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                if (!IsInsidePlayableMap(p, 7f) || IsPointBlockedByCaveWall(p, 3.2f))
                    return false;
            }
            return true;
        }

        private bool IsPointBlockedByCaveWall(Vector2 pos, float pad)
        {
            for (int i = 0; i < CaveWallRects.Count; i++)
            {
                var r = CaveWallRects[i];
                if (pos.x >= r.xMin - pad && pos.x <= r.xMax + pad && pos.y >= r.yMin - pad && pos.y <= r.yMax + pad)
                    return true;
            }
            return false;
        }

        private bool OverlapsAnyPlaza(Rect candidate, float padding)
        {
            Rect padded = new Rect(candidate.x - padding, candidate.y - padding, candidate.width + padding * 2f, candidate.height + padding * 2f);
            for (int i = 0; i < PlazaRects.Count; i++)
            {
                if (PlazaRects[i].Overlaps(padded)) return true;
            }
            return false;
        }

        private void AddRoadSegment(Vector2 a, Vector2 b, float width)
        {
            RoadSegments.Add(new RoadSegment { a = a, b = b, width = width });

            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 1f) return;

            Quaternion roadRot = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            GameObject roadShoulder = CreateTiledBox("RoadShoulder", (a + b) * 0.5f, new Vector2(len, width + 0.65f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.32f, 0.28f, 0.22f, 0.68f), -47, false);
            roadShoulder.transform.rotation = roadRot;

            GameObject road = CreateTiledBox("Road", (a + b) * 0.5f, new Vector2(len, width), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.51f, 0.45f, 0.36f, 0.92f), -46, false);
            road.transform.rotation = roadRot;
        }

        private void BuildAllPois()
        {
            foreach (var poi in Pois)
            {
                switch (poi.type)
                {
                    case PoiType.City:
                        BuildCityPoi(poi);
                        break;
                    case PoiType.Village:
                        BuildVillagePoi(poi);
                        break;
                    case PoiType.Campsite:
                        BuildCampsitePoi(poi);
                        break;
                    case PoiType.ForestGrove:
                        BuildForestGrovePoi(poi);
                        break;
                    case PoiType.MilitaryBase:
                        BuildMilitaryBasePoi(poi);
                        break;
                    case PoiType.IndustrialYard:
                        BuildIndustrialYardPoi(poi);
                        break;
                    case PoiType.AncientRuins:
                        BuildAncientRuinsPoi(poi);
                        break;
                    case PoiType.TrainStation:
                        BuildTrainStationPoi(poi);
                        break;
                    case PoiType.ResearchLab:
                        BuildResearchLabPoi(poi);
                        break;
                    case PoiType.BunkerComplex:
                        BuildBunkerPoi(poi);
                        break;
                    case PoiType.Outpost:
                        BuildOutpostPoi(poi);
                        break;
                    case PoiType.CrystalMine:
                        BuildCrystalMinePoi(poi);
                        break;
                    case PoiType.UndergroundMarket:
                        BuildUndergroundMarketPoi(poi);
                        break;
                    case PoiType.PowerPlant:
                        BuildPowerPlantPoi(poi);
                        break;
                    case PoiType.SubwayHub:
                        BuildSubwayHubPoi(poi);
                        break;
                    case PoiType.BotanicalVault:
                        BuildBotanicalVaultPoi(poi);
                        break;
                    case PoiType.ScrapFortress:
                        BuildScrapFortressPoi(poi);
                        break;
                    case PoiType.Metropolis:
                        BuildMetropolisPoi(poi);
                        break;
                }
                Waypoints.Add(poi.center);
            }
        }

        private void BuildCityPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float plazaSize = 56f;
            PlazaRects.Add(new Rect(c.x - plazaSize * 0.5f, c.y - plazaSize * 0.5f, plazaSize, plazaSize));

            int layout = Random.Range(0, 5);
            CreateTiledBox($"CityGround_{poi.name}", c, new Vector2(plazaSize, plazaSize), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.33f, 0.35f, 0.39f), -44, false);

            Vector2[] offsets;
            if (layout == 0)
            {
                // Archetype 0: Kreuz-Metropole
                CreateTiledBox("StreetH", c, new Vector2(plazaSize + 4f, 6.2f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.27f, 0.28f, 0.31f), -43, false);
                CreateTiledBox("StreetV", c, new Vector2(6.2f, plazaSize + 4f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.27f, 0.28f, 0.31f), -43, false);
                offsets = new[]
                {
                    new Vector2(-17f, 16f), new Vector2(17f, 16f),
                    new Vector2(-17f, -16f), new Vector2(17f, -16f),
                    new Vector2(-18f, 31f), new Vector2(18f, -31f)
                };
            }
            else if (layout == 1)
            {
                // Archetype 1: Ring-Boulevard mit zentralem Rondell
                CreateTiledBox("BoulevardRing", c, new Vector2(36f, 36f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.27f, 0.28f, 0.32f), -43, false);
                CreateTiledBox("CentralPark", c, new Vector2(16f, 16f), ProceduralAssetFactory.GrassTileSprite, new Color(0.76f, 0.94f, 0.72f), -42, false);
                offsets = new[]
                {
                    new Vector2(-21f, 0f), new Vector2(21f, 0f),
                    new Vector2(0f, 21f), new Vector2(0f, -21f),
                    new Vector2(-19f, 19f), new Vector2(19f, -19f)
                };
            }
            else if (layout == 2)
            {
                // Archetype 2: Zwillings-Avenue (2 parallele Hauptstraßen)
                CreateTiledBox("AveTop", c + new Vector2(0f, 10f), new Vector2(plazaSize + 4f, 5.5f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.27f, 0.28f, 0.31f), -43, false);
                CreateTiledBox("AveBot", c + new Vector2(0f, -10f), new Vector2(plazaSize + 4f, 5.5f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.27f, 0.28f, 0.31f), -43, false);
                offsets = new[]
                {
                    new Vector2(-16f, 22f), new Vector2(12f, 22f),
                    new Vector2(-12f, 0f), new Vector2(12f, 0f),
                    new Vector2(-14f, -22f), new Vector2(16f, -22f)
                };
            }
            else if (layout == 3)
            {
                // Archetype 3: Zitadellen-Viertel (großer Mittelplatz + 5 Häuser im Kreis)
                CreateTiledBox("CitadelCourt", c, new Vector2(22f, 22f), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.26f, 0.28f, 0.33f), -43, false);
                SpawnChest(c);
                offsets = new[]
                {
                    new Vector2(-19f, 18f), new Vector2(19f, 18f),
                    new Vector2(-19f, -18f), new Vector2(19f, -18f),
                    new Vector2(0f, 24f)
                };
            }
            else
            {
                // Archetype 4: Nord-Süd-Basarviertel (asymmetrischer Markt + Seitengassen)
                CreateTiledBox("MarketLane", c, new Vector2(8f, plazaSize + 2f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.31f, 0.30f, 0.27f), -43, false);
                SpawnChest(c + new Vector2(0f, 3f));
                offsets = new[]
                {
                    new Vector2(-15f, 18f), new Vector2(15f, 12f),
                    new Vector2(-15f, 0f), new Vector2(15f, -6f),
                    new Vector2(-15f, -19f), new Vector2(15f, -22f)
                };
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                float w = Random.Range(13.0f, 16.5f);
                float h = Random.Range(11.0f, 14.5f);
                Vector2 hc = c + offsets[i];
                Rect r = new Rect(hc.x - w * 0.5f, hc.y - h * 0.5f, w, h);
                if (!OverlapsAnyHouse(r, 2.5f))
                {
                    int hIdx = ++_houseSequence;
                    if (i == 0)
                    {
                        HouseBounds.Add(r);
                        BuildBunkerBuilding(r, hIdx, highTierLoot: true);
                    }
                    else
                    {
                        BuildHouse(r, hIdx, highTierLoot: true, addBounds: true);
                    }
                }
            }

            DecorateCityStreets(c, plazaSize);

            // Central City Plaza Kisten & Barriers
            SpawnChest(c + new Vector2(3.5f, 3.5f));
            SpawnChest(c + new Vector2(-4.2f, -3.5f));
            SpawnUpgradeStation(c + new Vector2(5.5f, -5.5f));
            SpawnFurniture(_mapRoot, c + new Vector2(0f, 5.5f), new Vector2(3.2f, 0.9f), new Color(0.46f, 0.48f, 0.52f), 140f);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, -5.5f), new Vector2(3.2f, 0.9f), new Color(0.46f, 0.48f, 0.52f), 140f);

            for (int i = 0; i < 5; i++)
                SpawnRandomLooseLoot(c + Random.insideUnitCircle * 18f, true);
        }

        private void BuildMetropolisPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float plazaSize = 84f;
            PlazaRects.Add(new Rect(c.x - plazaSize * 0.5f, c.y - plazaSize * 0.5f, plazaSize, plazaSize));

            CreateTiledBox($"MetropolisGround_{poi.name}", c, new Vector2(plazaSize, plazaSize), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.28f, 0.30f, 0.35f), -44, false);

            // 3x3 urban avenue grid
            float aveOffset = 14f;
            CreateTiledBox("MetroAveH1", c + new Vector2(0f, aveOffset), new Vector2(plazaSize + 6f, 6.2f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.22f, 0.23f, 0.27f), -43, false);
            CreateTiledBox("MetroAveH2", c + new Vector2(0f, -aveOffset), new Vector2(plazaSize + 6f, 6.2f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.22f, 0.23f, 0.27f), -43, false);
            CreateTiledBox("MetroAveV1", c + new Vector2(-aveOffset, 0f), new Vector2(6.2f, plazaSize + 6f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.22f, 0.23f, 0.27f), -43, false);
            CreateTiledBox("MetroAveV2", c + new Vector2(aveOffset, 0f), new Vector2(6.2f, plazaSize + 6f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.22f, 0.23f, 0.27f), -43, false);

            // Road lane dashes along main boulevards
            for (int d = -36; d <= 36; d += 8)
            {
                GroundDecor("MetroDashH1", c + new Vector2(d, aveOffset), new Vector2(3.2f, 0.26f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.76f, 0.32f, 0.65f), -42);
                GroundDecor("MetroDashH2", c + new Vector2(d, -aveOffset), new Vector2(3.2f, 0.26f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.76f, 0.32f, 0.65f), -42);
                GroundDecor("MetroDashV1", c + new Vector2(-aveOffset, d), new Vector2(0.26f, 3.2f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.76f, 0.32f, 0.65f), -42);
                GroundDecor("MetroDashV2", c + new Vector2(aveOffset, d), new Vector2(0.26f, 3.2f), ProceduralAssetFactory.SquareSprite, new Color(0.88f, 0.76f, 0.32f, 0.65f), -42);
            }

            // Central Capitol Square & Monument
            CreateTiledBox("MetroCapitolSquare", c, new Vector2(20f, 20f), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.36f, 0.39f, 0.45f), -42, false);
            CreateTiledBox("MetroCapitolPark", c, new Vector2(10.5f, 10.5f), ProceduralAssetFactory.GrassTileSprite, new Color(0.58f, 0.86f, 0.62f), -41, false);
            SpawnFurniture(_mapRoot, c, new Vector2(2.6f, 2.6f), new Color(0.68f, 0.66f, 0.60f), 260f);

            // 8 outer district blocks + 2 peripheral corner blocks with varied buildings
            Vector2[] districtSlots =
            {
                new Vector2(-28.5f, 28.5f), new Vector2(0f, 28.5f), new Vector2(28.5f, 28.5f),
                new Vector2(-28.5f, 0f),                              new Vector2(28.5f, 0f),
                new Vector2(-28.5f, -28.5f), new Vector2(0f, -28.5f), new Vector2(28.5f, -28.5f),
                new Vector2(-46f, 14f), new Vector2(46f, -14f)
            };

            for (int i = 0; i < districtSlots.Length; i++)
            {
                float w = (i == 1 || i == 6) ? Random.Range(15.5f, 18.5f) : Random.Range(13.5f, 17.0f);
                float h = (i == 3 || i == 4) ? Random.Range(15.5f, 18.5f) : Random.Range(12.0f, 15.5f);
                Vector2 hc = c + districtSlots[i];
                Rect r = new Rect(hc.x - w * 0.5f, hc.y - h * 0.5f, w, h);
                if (!OverlapsAnyHouse(r, 2.2f))
                {
                    int hIdx = ++_houseSequence;
                    if (i == 0 || i == 7)
                    {
                        HouseBounds.Add(r);
                        BuildBunkerBuilding(r, hIdx, highTierLoot: true);
                    }
                    else
                    {
                        BuildHouse(r, hIdx, highTierLoot: true, addBounds: true);
                    }
                }
            }

            // Inner intersection streetlights
            Vector2[] innerLamps =
            {
                new Vector2(-10.5f, 10.5f), new Vector2(10.5f, 10.5f),
                new Vector2(-10.5f, -10.5f), new Vector2(10.5f, -10.5f)
            };
            for (int i = 0; i < innerLamps.Length; i++)
            {
                Vector2 lp = c + innerLamps[i];
                if (!IsInsideAnyHouse(lp, 1.5f) && Physics2D.OverlapCircle(lp, 0.8f) == null)
                    SpawnLampPost(lp, 6.5f);
            }

            DecorateCityStreets(c, plazaSize);

            // High-value Metropolis Plaza Chests & 2 Upgrade Stations
            SpawnChest(c + new Vector2(4.2f, 4.2f));
            SpawnChest(c + new Vector2(-4.2f, -4.2f));
            SpawnChest(c + new Vector2(0f, 20f));
            SpawnUpgradeStation(c + new Vector2(7.2f, -7.2f));
            SpawnUpgradeStation(c + new Vector2(-7.2f, 7.2f));

            for (int i = 0; i < 9; i++)
                SpawnRandomLooseLoot(c + Random.insideUnitCircle * 34f, true);
        }

        // Street furniture: lamps along the plaza edge, jersey-barrier chokes, kiosks, planters and bench pairs
        private void DecorateCityStreets(Vector2 c, float plazaSize)
        {
            float e = plazaSize * 0.5f - 2.5f;
            Vector2[] lampSpots =
            {
                new Vector2(-e, -e), new Vector2(e, -e), new Vector2(-e, e), new Vector2(e, e),
                new Vector2(0f, -e), new Vector2(0f, e), new Vector2(-e, 0f), new Vector2(e, 0f)
            };
            for (int i = 0; i < lampSpots.Length; i++)
            {
                Vector2 lp = c + lampSpots[i];
                if (!IsInsideAnyHouse(lp, 1.8f) && Physics2D.OverlapCircle(lp, 0.9f) == null)
                    SpawnLampPost(lp, 6f);
            }

            int props = Random.Range(7, 11);
            for (int i = 0; i < props; i++)
            {
                Vector2 pos = c + new Vector2(Random.Range(-e + 3f, e - 3f), Random.Range(-e + 3f, e - 3f));
                if (IsInsideAnyHouse(pos, 2.2f) || Physics2D.OverlapCircle(pos, 2.0f) != null) continue;

                int type = Random.Range(0, 4);
                if (type == 0)
                {
                    // Jersey barrier pair forming a choke
                    bool horiz = Random.value < 0.5f;
                    Vector2 sz = horiz ? new Vector2(2.8f, 0.85f) : new Vector2(0.85f, 2.8f);
                    Vector2 off = horiz ? new Vector2(3.6f, 0f) : new Vector2(0f, 3.6f);
                    SpawnFurniture(_mapRoot, pos - off * 0.5f, sz, new Color(0.56f, 0.57f, 0.60f), 170f);
                    SpawnFurniture(_mapRoot, pos + off * 0.5f, sz, new Color(0.56f, 0.57f, 0.60f), 170f);
                }
                else if (type == 1)
                {
                    // Kiosk: three walls and a roof tint
                    Color kc = new Color(0.42f, 0.46f, 0.52f);
                    BuildingFloorRects.Add(new Rect(pos.x - 1.9f, pos.y - 1.6f, 3.8f, 3.2f));
                    CreateTiledBox("KioskFloor", pos, new Vector2(3.8f, 3.2f), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.36f, 0.38f, 0.42f), -41, false);
                    CreateWallSegment(_mapRoot, pos + new Vector2(0f, 1.6f), new Vector2(3.8f, 0.4f), kc, 200f);
                    CreateWallSegment(_mapRoot, pos + new Vector2(-1.9f, 0f), new Vector2(0.4f, 3.2f), kc, 200f);
                    CreateWallSegment(_mapRoot, pos + new Vector2(1.9f, 0f), new Vector2(0.4f, 3.2f), kc, 200f);
                    if (Random.value < 0.5f) SpawnChest(pos);
                }
                else if (type == 2)
                {
                    // Planter box with greenery
                    SpawnFurniture(_mapRoot, pos, new Vector2(2.6f, 1.3f), new Color(0.26f, 0.42f, 0.24f), 110f);
                    GroundDecor("PlanterLeaf", pos, new Vector2(1.8f, 0.7f), ProceduralAssetFactory.CircleSprite, new Color(0.34f, 0.62f, 0.30f), -4);
                }
                else
                {
                    // Bench pair
                    SpawnFurniture(_mapRoot, pos + new Vector2(-1.1f, 0f), new Vector2(1.8f, 0.6f), new Color(0.44f, 0.30f, 0.18f), 70f);
                    SpawnFurniture(_mapRoot, pos + new Vector2(1.1f, 0f), new Vector2(1.8f, 0.6f), new Color(0.44f, 0.30f, 0.18f), 70f);
                }
            }
        }

        private void BuildVillagePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 34f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            int layout = Random.Range(0, 3);
            CreateTiledBox($"VillageGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.54f, 0.48f, 0.39f, 0.88f), -44, false);

            Vector2[] slots;
            if (layout == 0)
            {
                // Archetype 0: Klassischer Dorfplatz
                slots = new[]
                {
                    new Vector2(-11f, 10f), new Vector2(11f, 10f),
                    new Vector2(-11f, -10f), new Vector2(11f, -10f)
                };
            }
            else if (layout == 1)
            {
                // Archetype 1: Straßendorf
                CreateTiledBox("VillageMainSt", c, new Vector2(size + 6f, 4.6f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.47f, 0.42f, 0.33f), -43, false);
                slots = new[]
                {
                    new Vector2(-11f, 9.5f), new Vector2(4f, 9.5f),
                    new Vector2(-4f, -9.5f), new Vector2(11f, -9.5f)
                };
            }
            else
            {
                // Archetype 2: Runddorf (kreisförmig um den Dorfanger)
                CreateTiledBox("VillageGreen", c, new Vector2(12f, 12f), ProceduralAssetFactory.GrassTileSprite, new Color(0.84f, 0.98f, 0.78f), -43, false);
                slots = new[]
                {
                    new Vector2(0f, 13.5f), new Vector2(13.5f, 0f),
                    new Vector2(0f, -13.5f), new Vector2(-13.5f, 0f)
                };
            }

            int count = Random.Range(3, 5);
            for (int i = 0; i < count; i++)
            {
                float w = Random.Range(11.2f, 14.0f);
                float h = Random.Range(10.2f, 12.8f);
                Vector2 hc = c + slots[i] + Random.insideUnitCircle * 1.1f;
                Rect r = new Rect(hc.x - w * 0.5f, hc.y - h * 0.5f, w, h);
                if (!OverlapsAnyHouse(r, 2.2f))
                {
                    BuildHouse(r, ++_houseSequence, highTierLoot: false, addBounds: true);
                }
            }

            // Village Well / Monument + Plaza Chest
            GameObject well = new GameObject("VillageWell");
            well.transform.SetParent(_mapRoot);
            well.transform.position = c;
            well.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            well.tag = "Wall";
            var wsr = well.AddComponent<SpriteRenderer>();
            wsr.sprite = ProceduralAssetFactory.RockSprite;
            wsr.color = new Color(0.55f, 0.57f, 0.60f);
            wsr.sortingOrder = 2;
            well.AddComponent<CircleCollider2D>().radius = 0.9f;

            SpawnChest(c + new Vector2(2.2f, 0f));
            SpawnUpgradeStation(c + new Vector2(-3.2f, -3.2f));
            SpawnRandomLooseHeal(c + new Vector2(-2.4f, 1.5f));
            SpawnRandomLooseAmmo(c + new Vector2(0f, -2.5f));
        }

        private void BuildCampsitePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 26f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Warm sandy/dirt campsite clearing
            CreateTiledBox($"CampGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.58f, 0.49f, 0.34f, 0.92f), -44, false);

            // Central Campfire + Glow
            GameObject fire = new GameObject("Campfire");
            fire.transform.SetParent(_mapRoot);
            fire.transform.position = c;
            fire.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var fsr = fire.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralAssetFactory.CampfireSprite;
            fsr.sortingOrder = 1;

            GameObject fglow = new GameObject("FireGlow");
            fglow.transform.SetParent(fire.transform);
            fglow.transform.localPosition = Vector3.zero;
            fglow.transform.localScale = new Vector3(3.4f, 3.4f, 1f);
            var gsr = fglow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            gsr.color = new Color(1f, 0.55f, 0.15f, 0.32f);
            gsr.sortingOrder = -2;

            // 4 Colorful Tents arranged around campfire
            Color[] tentColors =
            {
                new Color(0.76f, 0.28f, 0.22f),
                new Color(0.24f, 0.52f, 0.78f),
                new Color(0.84f, 0.62f, 0.20f),
                new Color(0.28f, 0.58f, 0.34f)
            };
            Vector2[] tentDirs = { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };

            for (int i = 0; i < 4; i++)
            {
                Vector2 tCenter = c + tentDirs[i].normalized * 7.8f;
                Rect tentRect = new Rect(tCenter.x - 2.3f, tCenter.y - 2.0f, 4.6f, 4.0f);
                HouseBounds.Add(tentRect);

                // Tent floor tarp
                CreateTiledBox("TentFloor", tCenter, new Vector2(4.4f, 3.8f), ProceduralAssetFactory.CarpetTileSprite, Color.Lerp(tentColors[i], Color.black, 0.28f), -40, false);
                // 3 destructible tent sides (open side faces campfire!)
                SpawnFurniture(_mapRoot, tCenter + new Vector2(0, tentDirs[i].y > 0 ? 1.9f : -1.9f), new Vector2(4.4f, 0.38f), tentColors[i], 65f);
                SpawnFurniture(_mapRoot, tCenter + new Vector2(tentDirs[i].x > 0 ? 2.1f : -2.1f, 0), new Vector2(0.38f, 3.8f), tentColors[i], 65f);

                if (i % 2 == 0)
                    SpawnChest(tCenter);
                else
                {
                    SpawnRandomLooseLoot(tCenter, true);
                    SpawnRandomLooseHeal(tCenter + new Vector2(0.7f, -0.5f));
                }
            }

            // Picnic benches & extra ammo/crates around fire
            SpawnChest(c + new Vector2(0, 3.0f));
            SpawnFurniture(_mapRoot, c + new Vector2(-3.2f, 0f), new Vector2(0.9f, 2.2f), new Color(0.46f, 0.29f, 0.14f), 70f);
            SpawnRandomLooseAmmo(c + new Vector2(2.6f, -1.8f));

            // Ring of pine trees around campsite
            for (int i = 0; i < 12; i++)
            {
                float ang = i * (Mathf.PI * 2f / 12f) + Random.Range(-0.15f, 0.15f);
                Vector2 tPos = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(14.5f, 18.5f);
                SpawnTree(tPos, variant: 1); // Pine trees!
            }
        }

        private void BuildForestGrovePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 24f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Mossy forest glade patch
            CreateTiledBox($"GroveMoss_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.GrassTileSprite, new Color(0.72f, 0.88f, 0.68f, 0.88f), -44, false);

            // Central Hunter Cabin / Ruin
            float w = 11.2f, h = 10.0f;
            Rect cabin = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            if (!OverlapsAnyHouse(cabin, 2f))
            {
                BuildHouse(cabin, ++_houseSequence, highTierLoot: true, addBounds: true);
            }

            // Extra outdoor chest & loose loot among rocks
            SpawnChest(c + new Vector2(7.2f, -4.5f));
            SpawnRandomLooseHeal(c + new Vector2(-7.0f, 4.5f));

            // Dense varied forest ring around glade
            for (int i = 0; i < 16; i++)
            {
                float ang = i * (Mathf.PI * 2f / 16f) + Random.Range(-0.12f, 0.12f);
                Vector2 tPos = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(11.5f, 19.5f);
                if (!IsInsideAnyHouse(tPos, 2.0f))
                    SpawnTree(tPos, variant: Random.Range(0, 4));
            }
        }

        private void CreateWildernessHouses()
        {
            // Scatter lone cabins, field bunkers, and mini-camps outside POIs for extra map richness
            int targetCount = denseFfaLayout ? 8 : 10;
            int placedCount = 0;
            int tries = 0;
            while (placedCount < targetCount && tries < 220)
            {
                tries++;
                float w = Random.Range(10.8f, 14.2f);
                float h = Random.Range(9.8f, 13.0f);
                float x = Random.Range(-HalfSize + w, HalfSize - w);
                float y = Random.Range(-HalfSize + h, HalfSize - h);
                Rect candidate = new Rect(x - w * 0.5f, y - h * 0.5f, w, h);
                float pad = denseFfaLayout ? 3.8f : 6f;
                if (!IsInsidePlayableMap(candidate.center, denseFfaLayout ? 10f : 16f) || OverlapsAnyHouse(candidate, pad) || IsNearAnyRoad(candidate.center, pad)) continue;

                float roll = Random.value;
                if (roll < 0.35f)
                {
                    HouseBounds.Add(candidate);
                    BuildBunkerBuilding(candidate, ++_houseSequence, highTierLoot: true);
                    placedCount++;
                }
                else if (roll < 0.60f)
                {
                    BuildWildernessCamp(candidate);
                    placedCount++;
                }
                else
                {
                    BuildHouse(candidate, ++_houseSequence, highTierLoot: false, addBounds: true);
                    placedCount++;
                }
            }
        }

        private void BuildWildernessCamp(Rect area)
        {
            Vector2 c = area.center;
            HouseBounds.Add(area);
            CreateTiledBox("WildCampGround", c, new Vector2(area.width, area.height), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.52f, 0.44f, 0.31f, 0.88f), -44, false);

            GameObject fire = new GameObject("WildCampfire");
            fire.transform.SetParent(_mapRoot);
            fire.transform.position = c;
            fire.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            var fsr = fire.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralAssetFactory.CampfireSprite;
            fsr.sortingOrder = 1;

            GameObject fglow = new GameObject("WildFireGlow");
            fglow.transform.SetParent(fire.transform);
            fglow.transform.localPosition = Vector3.zero;
            fglow.transform.localScale = new Vector3(2.6f, 2.6f, 1f);
            var gsr = fglow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            gsr.color = new Color(1f, 0.55f, 0.15f, 0.28f);
            gsr.sortingOrder = -2;

            Color[] tentCols = { new Color(0.32f, 0.46f, 0.28f), new Color(0.68f, 0.44f, 0.22f) };
            Vector2[] tentPos = { c + new Vector2(-3.1f, 2.4f), c + new Vector2(3.1f, -2.4f) };
            for (int i = 0; i < 2; i++)
            {
                Vector2 tc = tentPos[i];
                CreateTiledBox("WildTentFloor", tc, new Vector2(3.4f, 3.0f), ProceduralAssetFactory.CarpetTileSprite, Color.Lerp(tentCols[i], Color.black, 0.28f), -40, false);
                SpawnFurniture(_mapRoot, tc + new Vector2(0f, i == 0 ? 1.4f : -1.4f), new Vector2(3.4f, 0.35f), tentCols[i], 65f);
                SpawnFurniture(_mapRoot, tc + new Vector2(i == 0 ? -1.6f : 1.6f, 0f), new Vector2(0.35f, 3.0f), tentCols[i], 65f);
            }

            SpawnChest(c + new Vector2(2.4f, 2.0f));
            SpawnRandomLooseHeal(c + new Vector2(-2.2f, -2.0f));
            SpawnRandomLooseAmmo(c + new Vector2(0f, -2.4f));
            Waypoints.Add(c);
        }

        private void BuildMilitaryBasePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 40f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Olive-grey military concrete pad
            CreateTiledBox($"MilitaryGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.34f, 0.37f, 0.32f), -44, false);

            // Perimeter walls with wide gates on all 4 sides
            float half = size * 0.5f;
            Color fenceCol = new Color(0.30f, 0.34f, 0.28f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, half), size, 0.6f, true, 7.5f, fenceCol, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, -half), size, 0.6f, true, 7.5f, fenceCol, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(-half, 0f), size, 0.6f, false, 7.5f, fenceCol, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(half, 0f), size, 0.6f, false, 7.5f, fenceCol, wallStyle: WallStyle.Bunker);

            // 2 Military Barracks / Bunkers (high-tier loot)
            Vector2[] bunkerOffsets = { new Vector2(-10.5f, 9.5f), new Vector2(10.5f, -9.5f) };
            for (int i = 0; i < bunkerOffsets.Length; i++)
            {
                Vector2 hc = c + bunkerOffsets[i];
                Rect r = new Rect(hc.x - 6.5f, hc.y - 5.5f, 13f, 11f);
                if (!OverlapsAnyHouse(r, 2f))
                {
                    HouseBounds.Add(r);
                    BuildBunkerBuilding(r, HouseBounds.Count, highTierLoot: true);
                }
            }

            // Central Helipad / Tactical Zone + 'H' Marking + Sandbag Cover + High-Tier Chests
            CreateTiledBox("Helipad", c, new Vector2(10f, 10f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.26f, 0.28f, 0.30f), -42, false);
            CreateStaticBox("HeliH_L", c + new Vector2(-1.6f, 0f), new Vector2(0.55f, 4.2f), new Color(0.90f, 0.82f, 0.26f, 0.85f), -41, false);
            CreateStaticBox("HeliH_R", c + new Vector2(1.6f, 0f), new Vector2(0.55f, 4.2f), new Color(0.90f, 0.82f, 0.26f, 0.85f), -41, false);
            CreateStaticBox("HeliH_M", c, new Vector2(3.2f, 0.55f), new Color(0.90f, 0.82f, 0.26f, 0.85f), -41, false);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, 6.2f), new Vector2(4.2f, 0.85f), new Color(0.55f, 0.50f, 0.36f), 160f);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, -6.2f), new Vector2(4.2f, 0.85f), new Color(0.55f, 0.50f, 0.36f), 160f);
            SpawnFurniture(_mapRoot, c + new Vector2(-9f, -9f), new Vector2(2.4f, 2.4f), new Color(0.32f, 0.40f, 0.26f), 140f);
            SpawnChest(c + new Vector2(2.2f, 2.2f));
            SpawnChest(c + new Vector2(-2.5f, -2.2f));
            SpawnUpgradeStation(c + new Vector2(4.2f, 4.2f));
            SpawnRandomLooseAmmo(c + new Vector2(4.5f, -3.5f));
            SpawnRandomLooseLoot(c + new Vector2(-4.5f, 3.5f), true);
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(7.5f, 6.5f));
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(-7.5f, -6.5f));
        }

        private void BuildBunkerPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 36f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Reinforced concrete compound pad
            CreateTiledBox($"BunkerCompound_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.27f, 0.28f, 0.31f), -44, false);
            CreateTiledBox("BunkerHazardStrip", c, new Vector2(size - 2f, size - 2f), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.22f, 0.24f, 0.27f), -43, false);

            // Outer blast perimeter with 4 narrow armored entries
            float half = size * 0.5f;
            Color wallCol = new Color(0.34f, 0.36f, 0.39f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, half), size, 0.75f, true, 5.5f, wallCol, 650f, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, -half), size, 0.75f, true, 5.5f, wallCol, 650f, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(-half, 0f), size, 0.75f, false, 5.5f, wallCol, 650f, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(half, 0f), size, 0.75f, false, 5.5f, wallCol, 650f, wallStyle: WallStyle.Bunker);

            // Central Command Bunker + 2 flanking guard bunkers
            Rect mainBunker = new Rect(c.x - 7.5f, c.y - 6.0f, 15f, 12f);
            if (!OverlapsAnyHouse(mainBunker, 1.5f))
            {
                HouseBounds.Add(mainBunker);
                BuildBunkerBuilding(mainBunker, HouseBounds.Count, highTierLoot: true);
            }

            Vector2[] guardCenters = { c + new Vector2(-11.5f, 10.5f), c + new Vector2(11.5f, -10.5f) };
            for (int i = 0; i < guardCenters.Length; i++)
            {
                Rect guard = new Rect(guardCenters[i].x - 4.8f, guardCenters[i].y - 4.2f, 9.6f, 8.4f);
                if (!OverlapsAnyHouse(guard, 1.5f))
                {
                    HouseBounds.Add(guard);
                    BuildBunkerBuilding(guard, HouseBounds.Count, highTierLoot: true);
                }
            }

            // Sandbag defensive arcs & courtyard crates
            SpawnFurniture(_mapRoot, c + new Vector2(11f, 10f), new Vector2(3.6f, 0.9f), new Color(0.50f, 0.46f, 0.33f), 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(-11f, -10f), new Vector2(3.6f, 0.9f), new Color(0.50f, 0.46f, 0.33f), 190f);
            SpawnChest(c + new Vector2(11f, 12f));
            SpawnUpgradeStation(c + new Vector2(-6.5f, -8.5f));
            SpawnRandomLooseLoot(c + new Vector2(-11f, -12f), true);
            SpawnRandomLooseAmmo(c + new Vector2(0f, 11f));
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(12.5f, 6.5f));
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(-12.5f, -6.5f));
        }

        private void BuildOutpostPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 32f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Packed dirt & gravel tactical outpost pad
            CreateTiledBox($"OutpostGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.42f, 0.39f, 0.31f), -44, false);

            // Fortified timber/steel outpost walls with gates
            float half = size * 0.5f;
            Color wallCol = new Color(0.37f, 0.34f, 0.28f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, half), size, 0.55f, true, 6.0f, wallCol, 380f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, -half), size, 0.55f, true, 6.0f, wallCol, 380f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(-half, 0f), size, 0.55f, false, 6.0f, wallCol, 380f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(half, 0f), size, 0.55f, false, 6.0f, wallCol, 380f);

            // Main Outpost Bunker
            Rect bunker = new Rect(c.x - 6.0f, c.y + 1.5f, 12f, 9.5f);
            if (!OverlapsAnyHouse(bunker, 1.5f))
            {
                HouseBounds.Add(bunker);
                BuildBunkerBuilding(bunker, HouseBounds.Count, highTierLoot: true);
            }

            // Campfire + supply crates in lower yard
            GameObject fire = new GameObject("OutpostFire");
            fire.transform.SetParent(_mapRoot);
            fire.transform.position = c + new Vector2(-5.5f, -6.5f);
            fire.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
            var fsr = fire.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralAssetFactory.CampfireSprite;
            fsr.sortingOrder = 1;

            SpawnFurniture(_mapRoot, c + new Vector2(6.5f, -6.5f), new Vector2(2.6f, 1.4f), new Color(0.36f, 0.42f, 0.32f), 140f);
            SpawnFurniture(_mapRoot, c + new Vector2(-9.5f, -2.5f), new Vector2(1.6f, 1.6f), new Color(0.52f, 0.40f, 0.22f), 95f);
            SpawnChest(c + new Vector2(6.5f, -9.2f));
            SpawnUpgradeStation(c + new Vector2(0f, -9.2f));
            SpawnRandomLooseLoot(c + new Vector2(-5.5f, -9.2f), true);
            SpawnRandomLooseHeal(c + new Vector2(0f, -6.5f));
            SpawnRandomLooseAmmo(c + new Vector2(9.2f, -3.5f));
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(-9.5f, 4.5f));
        }

        private void BuildIndustrialYardPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 42f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            CreateTiledBox($"IndustrialGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.30f, 0.30f, 0.33f), -44, false);

            // 2 Factory Warehouses
            Vector2[] hallOffsets = { new Vector2(-11f, -10f), new Vector2(11f, 10f) };
            for (int i = 0; i < hallOffsets.Length; i++)
            {
                Vector2 hc = c + hallOffsets[i];
                Rect r = new Rect(hc.x - 7f, hc.y - 5.5f, 14f, 11f);
                if (!OverlapsAnyHouse(r, 2f))
                {
                    HouseBounds.Add(r);
                    BuildBunkerBuilding(r, HouseBounds.Count, highTierLoot: true);
                }
            }

            // Shipping Containers (destructible steel cover)
            Color[] containerCols =
            {
                new Color(0.72f, 0.28f, 0.22f),
                new Color(0.22f, 0.48f, 0.68f),
                new Color(0.78f, 0.56f, 0.18f),
                new Color(0.26f, 0.54f, 0.38f)
            };
            SpawnFurniture(_mapRoot, c + new Vector2(-10f, 9f), new Vector2(5.2f, 2.2f), containerCols[0], 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(-10f, 12.2f), new Vector2(5.2f, 2.2f), containerCols[1], 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(10f, -9f), new Vector2(2.2f, 5.2f), containerCols[2], 190f);
            SpawnFurniture(_mapRoot, c + new Vector2(13.2f, -9f), new Vector2(2.2f, 5.2f), containerCols[3], 190f);

            SpawnChest(c);
            SpawnChest(c + new Vector2(-6.5f, 10.6f));
            SpawnUpgradeStation(c + new Vector2(5.0f, 0f));
            for (int i = 0; i < 3; i++)
                SpawnRandomLooseLoot(c + Random.insideUnitCircle * 12f, true);
        }

        private void BuildAncientRuinsPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 30f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            CreateTiledBox($"RuinsGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.RuinsStoneTileSprite, new Color(0.43f, 0.47f, 0.41f, 0.92f), -44, false);
            CreateTiledBox("RuinsAltar", c, new Vector2(7.5f, 7.5f), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.55f, 0.57f, 0.54f), -42, false);

            // Broken stone ruin walls & pillars for tactical peek fights
            Color stoneCol = new Color(0.52f, 0.54f, 0.50f);
            CreateWallSegment(_mapRoot, c + new Vector2(-8f, 8f), new Vector2(6.5f, 0.7f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(-11f, 5f), new Vector2(0.7f, 5.5f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(8f, -8f), new Vector2(6.5f, 0.7f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(11f, -5f), new Vector2(0.7f, 5.5f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(8f, 8f), new Vector2(1.8f, 1.8f), stoneCol);
            CreateWallSegment(_mapRoot, c + new Vector2(-8f, -8f), new Vector2(1.8f, 1.8f), stoneCol);

            SpawnChest(c + new Vector2(1.8f, 0f));
            SpawnChest(c + new Vector2(-1.8f, 0f));
            SpawnUpgradeStation(c + new Vector2(-4.5f, 0f));
            SpawnRandomLooseHeal(c + new Vector2(0f, 3.2f));
            SpawnRandomLooseLoot(c + new Vector2(0f, -3.2f), true);
        }

        private void BuildTrainStationPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 40f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            CreateTiledBox($"TrainGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.ConcretePlazaTileSprite, new Color(0.35f, 0.33f, 0.31f), -44, false);
            // Gravel track bed, wooden sleepers & twin steel rails
            CreateTiledBox("TrackBed", c, new Vector2(size + 14f, 7.5f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.27f, 0.25f, 0.23f), -43, false);
            for (float tx = -(size + 12f) * 0.5f; tx <= (size + 12f) * 0.5f; tx += 2.6f)
                CreateStaticBox("Tie", c + new Vector2(tx, 0f), new Vector2(0.45f, 4.2f), new Color(0.32f, 0.23f, 0.15f), -42, false);
            CreateStaticBox("RailTop", c + new Vector2(0f, 1.6f), new Vector2(size + 14f, 0.35f), new Color(0.58f, 0.60f, 0.64f), -41, false);
            CreateStaticBox("RailBot", c + new Vector2(0f, -1.6f), new Vector2(size + 14f, 0.35f), new Color(0.58f, 0.60f, 0.64f), -41, false);

            // Station ticket hall on north side
            Rect station = new Rect(c.x - 8f, c.y + 7.5f, 16f, 10.5f);
            if (!OverlapsAnyHouse(station, 2f))
            {
                BuildHouse(station, ++_houseSequence, highTierLoot: true, addBounds: true);
            }

            // Freight train cars (destructible steel cover)
            SpawnFurniture(_mapRoot, c + new Vector2(-10f, 0f), new Vector2(8.5f, 2.8f), new Color(0.68f, 0.26f, 0.20f), 200f);
            SpawnFurniture(_mapRoot, c + new Vector2(2f, 0f), new Vector2(8.5f, 2.8f), new Color(0.22f, 0.44f, 0.64f), 200f);
            SpawnFurniture(_mapRoot, c + new Vector2(13f, 0f), new Vector2(6.5f, 2.8f), new Color(0.62f, 0.52f, 0.22f), 180f);

            SpawnChest(c + new Vector2(-4.5f, -5.5f));
            SpawnChest(c + new Vector2(7.5f, -5.5f));
            SpawnUpgradeStation(c + new Vector2(2.2f, -5.5f));
            SpawnRandomLooseLoot(c + new Vector2(0f, -6.0f), true);
            SpawnRandomLooseAmmo(c + new Vector2(-12f, -5.5f));
        }

        private void BuildResearchLabPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 38f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));

            // Clean futuristic lab tiled concrete
            CreateTiledBox($"LabGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.38f, 0.43f, 0.49f), -44, false);
            CreateTiledBox("LabReactorPad", c, new Vector2(11f, 11f), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.22f, 0.52f, 0.68f, 0.90f), -42, false);
            var coreGlow = new GameObject("LabCoreGlow");
            coreGlow.transform.SetParent(_mapRoot);
            coreGlow.transform.position = c;
            coreGlow.transform.localScale = new Vector3(7f, 7f, 1f);
            var cgSr = coreGlow.AddComponent<SpriteRenderer>();
            cgSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            cgSr.color = new Color(0.35f, 0.90f, 1.0f, 0.45f);
            cgSr.sortingOrder = -41;

            // Two symmetrical Lab Wings
            Rect leftWing = new Rect(c.x - 16f, c.y - 6f, 11f, 12f);
            Rect rightWing = new Rect(c.x + 5f, c.y - 6f, 11f, 12f);
            if (!OverlapsAnyHouse(leftWing, 1.5f))
            {
                BuildHouse(leftWing, ++_houseSequence, highTierLoot: true, addBounds: true);
            }
            if (!OverlapsAnyHouse(rightWing, 1.5f))
            {
                BuildHouse(rightWing, ++_houseSequence, highTierLoot: true, addBounds: true);
            }

            SpawnFurniture(_mapRoot, c + new Vector2(0f, 8.5f), new Vector2(3.6f, 1.0f), new Color(0.45f, 0.72f, 0.85f), 150f);
            SpawnFurniture(_mapRoot, c + new Vector2(0f, -8.5f), new Vector2(3.6f, 1.0f), new Color(0.45f, 0.72f, 0.85f), 150f);
            SpawnChest(c + new Vector2(0f, 2.2f));
            SpawnChest(c + new Vector2(0f, -2.2f));
            SpawnUpgradeStation(c + new Vector2(0f, 5.2f));
            SpawnRandomLooseHeal(c + new Vector2(2.6f, 0f));
            SpawnRandomLooseLoot(c + new Vector2(-2.6f, 0f), true);
        }

        private void BuildCrystalMinePoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 36f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));
            CreateTiledBox($"MineGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.23f, 0.25f, 0.32f), -44, false);
            CreateTiledBox("MineRail", c, new Vector2(size + 8f, 3.2f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.36f, 0.34f, 0.31f), -43, false);

            // Glowing crystal formations + miners' bunker
            for (int i = 0; i < 4; i++)
            {
                Vector2 cp = c + new Vector2(i < 2 ? -11f : 11f, i % 2 == 0 ? 10f : -10f);
                Color crysCol = i % 2 == 0 ? new Color(0.26f, 0.86f, 1f) : new Color(0.76f, 0.36f, 0.98f);
                var crys = CreateStaticBox($"CrystalCluster_{i}", cp, new Vector2(2.4f, 2.4f), crysCol, 4, true);
                var cdp = crys.AddComponent<DestructibleProp>();
                cdp.Init(180f, crys.GetComponent<SpriteRenderer>(), blocksLos: true, breachable: true, accentVfxColor: crysCol);
            }
            Rect mineBunker = new Rect(c.x - 5.5f, c.y + 4.5f, 11f, 9.5f);
            if (!OverlapsAnyHouse(mineBunker, 1.5f)) { HouseBounds.Add(mineBunker); BuildBunkerBuilding(mineBunker, HouseBounds.Count, true); }
            SpawnChest(c + new Vector2(-3f, -5f));
            SpawnChest(c + new Vector2(4f, -5f));
            SpawnUpgradeStation(c + new Vector2(0f, -8.0f));
            SpawnRandomLooseLoot(c, true);
        }

        private void BuildUndergroundMarketPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 36f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));
            CreateTiledBox($"MarketGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.38f, 0.32f, 0.26f), -44, false);

            Color[] stallCols = { new Color(0.82f, 0.32f, 0.26f), new Color(0.26f, 0.58f, 0.82f), new Color(0.88f, 0.68f, 0.22f), new Color(0.36f, 0.68f, 0.38f) };
            Vector2[] stallPos = { new Vector2(-10f, 9f), new Vector2(10f, 9f), new Vector2(-10f, -9f), new Vector2(10f, -9f) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = c + stallPos[i];
                BuildingFloorRects.Add(new Rect(sp.x - 3.25f, sp.y - 2.25f, 6.5f, 4.5f));
                CreateTiledBox($"StallFloor_{i}", sp, new Vector2(6.5f, 4.5f), ProceduralAssetFactory.WoodPlankFloorTileSprite, new Color(0.32f, 0.26f, 0.20f), -41, false);
                SpawnFurniture(_mapRoot, sp + new Vector2(0f, 1.8f), new Vector2(6.2f, 0.9f), stallCols[i], 90f);
                if (i % 2 == 0) SpawnChest(sp);
                else SpawnRandomLooseLoot(sp, true);
            }
            SpawnChest(c);
            SpawnUpgradeStation(c + new Vector2(-3.2f, 0f));
            SpawnRandomLooseHeal(c + new Vector2(2.5f, 0f));
        }

        private void BuildPowerPlantPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 38f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));
            CreateTiledBox($"PowerGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.29f, 0.28f, 0.30f), -44, false);
            CreateTiledBox("TurbineCore", c, new Vector2(8f, 8f), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.92f, 0.44f, 0.16f, 0.88f), -42, false);

            Rect ctrlRoom = new Rect(c.x - 15f, c.y - 5.5f, 10f, 11f);
            if (!OverlapsAnyHouse(ctrlRoom, 1.5f)) { HouseBounds.Add(ctrlRoom); BuildBunkerBuilding(ctrlRoom, HouseBounds.Count, true); }
            SpawnFurniture(_mapRoot, c + new Vector2(9f, 7f), new Vector2(5.5f, 2.2f), new Color(0.56f, 0.32f, 0.18f), 180f);
            SpawnFurniture(_mapRoot, c + new Vector2(9f, -7f), new Vector2(5.5f, 2.2f), new Color(0.56f, 0.32f, 0.18f), 180f);
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(4.5f, 4.5f));
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(-4.5f, -4.5f));
            SpawnChest(c + new Vector2(8f, 0f));
            SpawnChest(c + new Vector2(-4f, 8f));
            SpawnUpgradeStation(c + new Vector2(4.2f, -8.0f));
        }

        private void BuildSubwayHubPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 38f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));
            CreateTiledBox($"SubwayGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.28f, 0.30f, 0.34f), -44, false);
            CreateTiledBox("SubwayTrackN", c + new Vector2(0f, 8f), new Vector2(size + 8f, 4.2f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.18f, 0.19f, 0.22f), -43, false);
            CreateTiledBox("SubwayTrackS", c + new Vector2(0f, -8f), new Vector2(size + 8f, 4.2f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.18f, 0.19f, 0.22f), -43, false);

            Rect ticketHall = new Rect(c.x - 6f, c.y - 4.5f, 12f, 9f);
            if (!OverlapsAnyHouse(ticketHall, 1.5f)) BuildHouse(ticketHall, ++_houseSequence, true, addBounds: true);
            SpawnChest(c + new Vector2(-12f, 0f));
            SpawnChest(c + new Vector2(12f, 0f));
            SpawnUpgradeStation(c + new Vector2(-8.0f, 0f));
            SpawnRandomLooseAmmo(c + new Vector2(0f, 12f));
        }

        private void BuildBotanicalVaultPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 32f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));
            CreateTiledBox($"VaultGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.RuinsStoneTileSprite, new Color(0.21f, 0.40f, 0.29f), -44, false);
            CreateTiledBox("VaultFountain", c, new Vector2(6f, 6f), ProceduralAssetFactory.StoneTileFloorSprite, new Color(0.28f, 0.72f, 0.78f), -42, false);

            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.PI * 2f / 6f);
                Vector2 bp = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10.5f;
                SpawnStealthBush(bp, BiomeType.MushroomHollow);
            }
            SpawnChest(c + new Vector2(3.5f, 3.5f));
            SpawnUpgradeStation(c + new Vector2(-3.8f, 3.8f));
            SpawnRandomLooseHeal(c + new Vector2(-3.5f, -3.5f));
            SpawnRandomLooseLoot(c + new Vector2(3.5f, -3.5f), true);
        }

        private void BuildScrapFortressPoi(PoiZone poi)
        {
            Vector2 c = poi.center;
            float size = 34f;
            PlazaRects.Add(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size));
            CreateTiledBox($"ScrapGround_{poi.name}", c, new Vector2(size, size), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.34f, 0.30f, 0.26f), -44, false);

            float half = size * 0.5f;
            Color scrapCol = new Color(0.48f, 0.36f, 0.27f);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, half), size, 0.7f, true, 6.5f, scrapCol, 340f, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(0f, -half), size, 0.7f, true, 6.5f, scrapCol, 340f, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(-half, 0f), size, 0.7f, false, 6.5f, scrapCol, 340f, wallStyle: WallStyle.Bunker);
            CreateWallWithDoor(_mapRoot, c + new Vector2(half, 0f), size, 0.7f, false, 6.5f, scrapCol, 340f, wallStyle: WallStyle.Bunker);

            Rect keep = new Rect(c.x - 5.5f, c.y - 5.0f, 11f, 10f);
            if (!OverlapsAnyHouse(keep, 1.5f)) { HouseBounds.Add(keep); BuildBunkerBuilding(keep, HouseBounds.Count, true); }
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(10f, 10f));
            SpawnExplosiveBarrel(_mapRoot, c + new Vector2(-10f, -10f));
            SpawnChest(c + new Vector2(-10f, 10f));
            SpawnChest(c + new Vector2(10f, -10f));
            SpawnUpgradeStation(c + new Vector2(0f, -9.5f));
        }

        private void CreateIntermediateLandmarks()
        {
            // 1. Roadside Checkpoints (oriented along their road, with boom gate, guard booth & sandbags)
            foreach (var seg in RoadSegments)
            {
                float len = Vector2.Distance(seg.a, seg.b);
                if (len < 40f) continue;

                Vector2 mid = (seg.a + seg.b) * 0.5f;
                if (IsInsideSettlementPlaza(mid) || IsInsideAnyPlazaRect(mid, 6f) || IsInsideAnyHouse(mid, 5f)) continue;

                BuildRoadCheckpoint(mid, (seg.b - seg.a).normalized);
                HouseBounds.Add(new Rect(mid.x - 6f, mid.y - 6f, 12f, 12f));
                Waypoints.Add(mid);
            }

            // 2. Seven distinct wilderness mini-POI archetypes, shuffled so every match mixes them differently
            int[] order = { 0, 1, 2, 3, 4, 5, 6 };
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            int target = Random.Range(14, 19);
            for (int i = 0; i < target; i++)
            {
                int kind = order[i % order.Length];
                Vector2 pos = FindClearLandmarkPoint(kind == 3 || kind == 4 ? 8.5f : 7.5f);
                if (pos == Vector2.zero) continue;

                switch (kind)
                {
                    case 0: BuildWatchtowerMini(pos); break;
                    case 1: BuildConvoyMini(pos); break;
                    case 2: BuildMinerCampMini(pos); break;
                    case 3: BuildShrineMini(pos); break;
                    case 4: BuildMushroomRingMini(pos); break;
                    case 5: BuildSentryNestMini(pos); break;
                    default: BuildDrillRigMini(pos); break;
                }
                HouseBounds.Add(new Rect(pos.x - 5.5f, pos.y - 5.5f, 11f, 11f));
                Waypoints.Add(pos);
            }
        }

        // ============================ MINI-POI BUILDERS ============================

        private void BuildRoadCheckpoint(Vector2 mid, Vector2 dir)
        {
            bool horiz = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            // Maps (along road, across road) into world axes; works for positions and sizes alike
            Vector2 P(float along, float across) => horiz ? new Vector2(along, across) : new Vector2(across, along);

            Color bag = new Color(0.54f, 0.49f, 0.36f);
            Color steel = new Color(0.22f, 0.24f, 0.28f);

            CreateTiledBox("CheckpointPad", mid, P(11f, 10f), ProceduralAssetFactory.AsphaltRoadTileSprite, new Color(0.39f, 0.38f, 0.36f, 0.90f), -44, false);
            CreateTiledBox("CheckpointLine", mid, P(0.45f, 9f), ProceduralAssetFactory.HazardStripeTileSprite, new Color(0.92f, 0.82f, 0.24f, 0.85f), -43, false);

            // Boom gate: two posts with a striped raised bar (road stays passable)
            CreateWallSegment(_mapRoot, mid + P(0f, 2.5f), new Vector2(0.7f, 0.7f), steel, 220f, WallStyle.Bunker);
            CreateWallSegment(_mapRoot, mid + P(0f, -2.5f), new Vector2(0.7f, 0.7f), steel, 220f, WallStyle.Bunker);
            for (int s = 0; s < 6; s++)
            {
                Color stripe = s % 2 == 0 ? new Color(0.92f, 0.22f, 0.20f) : new Color(0.96f, 0.96f, 0.96f);
                GroundDecor("BoomStripe", mid + P(0f, -2.1f + s * 0.84f), P(0.28f, 0.84f), ProceduralAssetFactory.SquareSprite, stripe, 7);
            }

            // Guard booth (3 walls, door faces road)
            Vector2 booth = mid + P(-2.4f, 5.2f);
            Vector2 boothSz = P(3.6f, 3.2f);
            BuildingFloorRects.Add(new Rect(booth.x - boothSz.x * 0.5f, booth.y - boothSz.y * 0.5f, boothSz.x, boothSz.y));
            CreateTiledBox("BoothFloor", booth, boothSz, ProceduralAssetFactory.WoodPlankFloorTileSprite, new Color(0.47f, 0.41f, 0.33f), -41, false);
            Color boothWall = new Color(0.36f, 0.36f, 0.40f);
            CreateWallSegment(_mapRoot, booth + P(0f, 1.6f), P(3.6f, 0.4f), boothWall, 210f);
            CreateWallSegment(_mapRoot, booth + P(-1.8f, 0f), P(0.4f, 3.2f), boothWall, 210f);
            CreateWallSegment(_mapRoot, booth + P(1.8f, 0f), P(0.4f, 3.2f), boothWall, 210f);
            SpawnChest(booth);

            // Sandbag nests flanking the gate + lamp
            SpawnFurniture(_mapRoot, mid + P(3.6f, -3.8f), P(2.8f, 0.95f), bag, 130f);
            SpawnFurniture(_mapRoot, mid + P(-3.6f, -3.8f), P(2.8f, 0.95f), bag, 130f);
            SpawnLampPost(mid + P(4.2f, 3.0f), 5.5f);
            SpawnRandomLooseAmmo(mid + P(2.4f, -2.8f));
        }

        private void BuildWatchtowerMini(Vector2 p)
        {
            Color wood = new Color(0.38f, 0.27f, 0.17f);
            CreateStaticBox("TowerShadow", p + new Vector2(0.5f, -0.5f), new Vector2(8f, 8f), new Color(0f, 0f, 0f, 0.28f), -42, false);
            BuildingFloorRects.Add(new Rect(p.x - 3.2f, p.y - 3.2f, 6.4f, 6.4f));
            CreateTiledBox("TowerFloor", p, new Vector2(6.4f, 6.4f), ProceduralAssetFactory.WoodPlankFloorTileSprite, new Color(0.58f, 0.43f, 0.26f), -41, false);

            const float s = 3.0f;
            CreateWallSegment(_mapRoot, p + new Vector2(-s, s), new Vector2(0.9f, 0.9f), wood, 180f);
            CreateWallSegment(_mapRoot, p + new Vector2(s, s), new Vector2(0.9f, 0.9f), wood, 180f);
            CreateWallSegment(_mapRoot, p + new Vector2(-s, -s), new Vector2(0.9f, 0.9f), wood, 180f);
            CreateWallSegment(_mapRoot, p + new Vector2(s, -s), new Vector2(0.9f, 0.9f), wood, 180f);
            CreateWallSegment(_mapRoot, p + new Vector2(0f, s), new Vector2(5.2f, 0.3f), wood, 90f);
            CreateWallSegment(_mapRoot, p + new Vector2(-s, 0f), new Vector2(0.3f, 5.2f), wood, 90f);
            CreateWallSegment(_mapRoot, p + new Vector2(s, 0f), new Vector2(0.3f, 5.2f), wood, 90f);

            // Stairs on the open south side
            for (int k = 0; k < 3; k++)
                CreateTiledBox("Step", p + new Vector2(0f, -s - 0.7f - k * 0.55f), new Vector2(2.4f - k * 0.3f, 0.45f), ProceduralAssetFactory.WoodPlankFloorTileSprite, new Color(0.49f, 0.35f, 0.21f), -40, false);

            Color bag = new Color(0.54f, 0.49f, 0.36f);
            SpawnFurniture(_mapRoot, p + new Vector2(-4.7f, -2.4f), new Vector2(2.4f, 0.9f), bag, 130f);
            SpawnFurniture(_mapRoot, p + new Vector2(4.7f, -2.4f), new Vector2(2.4f, 0.9f), bag, 130f);
            SpawnLampPost(p + new Vector2(4.6f, 3.6f), 5.5f);
            SpawnChest(p + new Vector2(0.6f, 0.9f));
            SpawnRandomLooseLoot(p + new Vector2(-1.2f, -0.6f), true);
        }

        private void BuildConvoyMini(Vector2 p)
        {
            CreateTiledBox("SupplyStopPad", p, new Vector2(10.5f, 9f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.49f, 0.43f, 0.33f, 0.85f), -44, false);
            CreateStaticBox("TyreMarks", p + new Vector2(-0.5f, -3.6f), new Vector2(9f, 0.35f), new Color(0.14f, 0.12f, 0.10f, 0.6f), -43, false);

            // Wrecked truck: cargo bed, cab, tarp and wheels
            SpawnFurniture(_mapRoot, p + new Vector2(-2.2f, 0.8f), new Vector2(5.6f, 2.7f), new Color(0.34f, 0.40f, 0.33f), 170f);
            SpawnFurniture(_mapRoot, p + new Vector2(1.7f, 0.8f), new Vector2(2.3f, 2.7f), new Color(0.58f, 0.28f, 0.20f), 150f);
            GroundDecor("Tarp", p + new Vector2(-2.2f, 0.8f), new Vector2(4.6f, 1.9f), ProceduralAssetFactory.SquareSprite, new Color(0.46f, 0.52f, 0.40f, 0.9f), -4);
            float[] wheelX = { -3.8f, -0.8f, 1.2f, 2.3f };
            for (int i = 0; i < wheelX.Length; i++)
            {
                GroundDecor("Wheel", p + new Vector2(wheelX[i], -0.75f), new Vector2(0.9f, 0.5f), ProceduralAssetFactory.SquareSprite, new Color(0.08f, 0.08f, 0.09f), -6);
                GroundDecor("Wheel", p + new Vector2(wheelX[i], 2.35f), new Vector2(0.9f, 0.5f), ProceduralAssetFactory.SquareSprite, new Color(0.08f, 0.08f, 0.09f), -6);
            }

            SpawnFurniture(_mapRoot, p + new Vector2(4.0f, -2.7f), new Vector2(1.6f, 1.6f), new Color(0.56f, 0.39f, 0.19f), 75f);
            SpawnFurniture(_mapRoot, p + new Vector2(-4.4f, -2.8f), new Vector2(1.3f, 1.3f), new Color(0.50f, 0.34f, 0.17f), 70f);
            if (Random.value < 0.4f) SpawnExplosiveBarrel(_mapRoot, p + new Vector2(4.4f, 2.8f));
            else SpawnCampfireVisual(p + new Vector2(4.4f, 2.8f), 0.9f);
            SpawnChest(p + new Vector2(0.2f, -2.2f));
            SpawnRandomLooseHeal(p + new Vector2(-1.5f, -3.0f));
        }

        private void BuildMinerCampMini(Vector2 p)
        {
            CreateTiledBox("CampDirt", p, new Vector2(10.5f, 9.5f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.39f, 0.31f, 0.21f, 0.88f), -44, false);

            // Rail line with sleepers + loaded ore cart
            for (int i = -4; i <= 4; i++)
                CreateStaticBox("Sleeper", p + new Vector2(i * 1.1f, -2.6f), new Vector2(0.32f, 1.5f), new Color(0.30f, 0.21f, 0.12f), -42, false);
            CreateStaticBox("RailA", p + new Vector2(0f, -2.25f), new Vector2(9.6f, 0.13f), new Color(0.58f, 0.60f, 0.64f), -41, false);
            CreateStaticBox("RailB", p + new Vector2(0f, -2.95f), new Vector2(9.6f, 0.13f), new Color(0.58f, 0.60f, 0.64f), -41, false);
            SpawnFurniture(_mapRoot, p + new Vector2(1.8f, -2.6f), new Vector2(2.4f, 1.5f), new Color(0.46f, 0.30f, 0.20f), 110f);
            Color ore = BiomeCrystalColor(GetBiomeAt(p));
            for (int i = 0; i < 3; i++)
                GroundDecor("Ore", p + new Vector2(1.2f + i * 0.6f, -2.6f + Random.Range(-0.3f, 0.3f)), new Vector2(0.5f, 0.5f), ProceduralAssetFactory.CircleSprite, ore, -3);

            // Canvas tent
            Color canvas = new Color(0.72f, 0.62f, 0.42f);
            CreateTiledBox("TentFloor", p + new Vector2(-3.2f, 2.2f), new Vector2(4.2f, 3.4f), ProceduralAssetFactory.CarpetTileSprite, new Color(0.46f, 0.39f, 0.28f), -41, false);
            SpawnFurniture(_mapRoot, p + new Vector2(-3.2f, 3.9f), new Vector2(4.2f, 0.35f), canvas, 70f);
            SpawnFurniture(_mapRoot, p + new Vector2(-5.3f, 2.2f), new Vector2(0.35f, 3.4f), canvas, 70f);
            SpawnChest(p + new Vector2(-3.4f, 2.0f));

            SpawnCampfireVisual(p + new Vector2(1.2f, 2.4f), 1.0f);
            SpawnLampPost(p + new Vector2(4.4f, 3.4f), 5f);
            SpawnFurniture(_mapRoot, p + new Vector2(4.2f, -0.2f), new Vector2(1.5f, 1.5f), new Color(0.52f, 0.36f, 0.19f), 75f);
            SpawnFurniture(_mapRoot, p + new Vector2(4.3f, 1.3f), new Vector2(1.2f, 1.2f), new Color(0.46f, 0.32f, 0.17f), 65f);
            SpawnRandomLooseLoot(p + new Vector2(-0.8f, 0.4f), true);
        }

        private void BuildShrineMini(Vector2 p)
        {
            Color glow = BiomeCrystalColor(GetBiomeAt(p));
            GroundDecor("ShrineFloor", p, new Vector2(10f, 10f), ProceduralAssetFactory.CircleSprite, new Color(0.16f, 0.17f, 0.21f, 0.92f), -44);
            GroundDecor("ShrineRuneOuter", p, new Vector2(9.2f, 9.2f), ProceduralAssetFactory.CircleOutlineSprite, new Color(glow.r, glow.g, glow.b, 0.55f), -43);
            GroundDecor("ShrineRuneInner", p, new Vector2(5.6f, 5.6f), ProceduralAssetFactory.CircleOutlineSprite, new Color(glow.r, glow.g, glow.b, 0.45f), -43);
            GroundGlow(p, 13f, new Color(glow.r, glow.g, glow.b, 0.30f));

            // Glowing crystal heart
            for (int i = 0; i < 3; i++)
                GroundDecor("ShrineCrystal", p + new Vector2((i - 1) * 0.35f, 0f), new Vector2(0.38f, 1.0f + i % 2 * 0.4f), ProceduralAssetFactory.SquareSprite, glow, 4, (i - 1) * 24f);

            // Ring of 6 standing stones with gaps
            Color stoneCol = BiomeRockColor(GetBiomeAt(p));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.3f;
                SpawnCaveRock(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.9f, Random.Range(0.75f, 0.95f), stoneCol);
            }
            SpawnChest(p + new Vector2(1.7f, -0.5f));
            SpawnRandomLooseHeal(p + new Vector2(-1.7f, -0.6f));
        }

        private void BuildMushroomRingMini(Vector2 p)
        {
            GroundGlow(p, 12f, new Color(0.30f, 0.90f, 0.74f, 0.20f));
            Color[] caps =
            {
                new Color(0.32f, 0.86f, 0.74f), new Color(0.62f, 0.42f, 0.92f), new Color(0.88f, 0.46f, 0.72f)
            };
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                Vector2 mp = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.4f;
                if (i % 3 == 0) SpawnStealthBush(mp, BiomeType.MushroomHollow);
                else SpawnGiantMushroom(mp, Random.Range(1.5f, 2.3f), caps[i % caps.Length]);
            }
            SpawnChest(p + new Vector2(0.6f, 0.2f));
            SpawnRandomLooseHeal(p + new Vector2(-1.4f, -0.8f));
            SpawnRandomLooseAmmo(p + new Vector2(1.4f, -1.4f));
        }

        private void BuildSentryNestMini(Vector2 p)
        {
            Color bag = new Color(0.54f, 0.49f, 0.36f);
            CreateTiledBox("NestGravel", p, new Vector2(9f, 8f), ProceduralAssetFactory.CobbleDirtGroundTileSprite, new Color(0.35f, 0.34f, 0.32f, 0.88f), -44, false);
            SpawnFurniture(_mapRoot, p + new Vector2(0f, 2.6f), new Vector2(5.6f, 0.95f), bag, 150f);
            SpawnFurniture(_mapRoot, p + new Vector2(-2.8f, 0.8f), new Vector2(0.95f, 3.4f), bag, 150f);
            SpawnFurniture(_mapRoot, p + new Vector2(2.8f, 0.8f), new Vector2(0.95f, 3.4f), bag, 150f);
            CreateTiledBox("AmmoMat", p + new Vector2(0f, 0.9f), new Vector2(2.6f, 2.2f), ProceduralAssetFactory.CarpetTileSprite, new Color(0.26f, 0.36f, 0.24f, 0.85f), -42, false);
            SpawnChest(p + new Vector2(0f, 1.1f));
            SpawnRandomLooseAmmo(p + new Vector2(1.2f, -0.2f));
            SpawnExplosiveBarrel(_mapRoot, p + new Vector2(4.4f, -0.8f));
            SpawnExplosiveBarrel(_mapRoot, p + new Vector2(-4.4f, -0.2f));
        }

        private void BuildDrillRigMini(Vector2 p)
        {
            CreateTiledBox("RigPad", p, new Vector2(11.5f, 10f), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.26f, 0.27f, 0.31f, 0.94f), -44, false);
            CreateTiledBox("RigHazard", p + new Vector2(0f, -4.4f), new Vector2(11f, 0.55f), ProceduralAssetFactory.HazardStripeTileSprite, new Color(0.92f, 0.72f, 0.16f, 0.86f), -43, false);

            SpawnFurniture(_mapRoot, p + new Vector2(0f, 0.6f), new Vector2(4.6f, 3.0f), new Color(0.78f, 0.62f, 0.18f), 260f);
            GroundDecor("DrillHead", p + new Vector2(0f, -1.6f), new Vector2(1.5f, 1.2f), ProceduralAssetFactory.SquareSprite, new Color(0.34f, 0.35f, 0.38f), -3);
            GroundDecor("DrillBit", p + new Vector2(0f, -2.6f), new Vector2(0.7f, 1.0f), ProceduralAssetFactory.SquareSprite, new Color(0.22f, 0.23f, 0.26f), -3);
            GroundDecor("PipeA", p + new Vector2(0f, -3.4f), new Vector2(8.5f, 0.25f), ProceduralAssetFactory.SquareSprite, new Color(0.36f, 0.30f, 0.26f), -41);
            SpawnFurniture(_mapRoot, p + new Vector2(-3.9f, 1.9f), new Vector2(1.6f, 1.6f), new Color(0.40f, 0.42f, 0.46f), 130f);
            SpawnExplosiveBarrel(_mapRoot, p + new Vector2(4.1f, 2.5f));
            SpawnExplosiveBarrel(_mapRoot, p + new Vector2(4.7f, 1.2f));
            SpawnLampPost(p + new Vector2(-4.6f, -2.8f), 5.5f);
            SpawnChest(p + new Vector2(3.6f, -2.0f));
            SpawnRandomLooseLoot(p + new Vector2(-3.0f, -1.6f), true);
        }

        // ============================ DECOR / PROP HELPERS ============================

        private bool IsInsideAnyPlazaRect(Vector2 pos, float pad)
        {
            for (int i = 0; i < PlazaRects.Count; i++)
            {
                var r = PlazaRects[i];
                if (pos.x >= r.xMin - pad && pos.x <= r.xMax + pad && pos.y >= r.yMin - pad && pos.y <= r.yMax + pad)
                    return true;
            }
            return false;
        }

        private GameObject GroundDecor(string name, Vector2 pos, Vector2 scale, Sprite sprite, Color col, int order, float rotZ = 0f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_mapRoot);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = col;
            sr.sortingOrder = order;
            return go;
        }

        private void GroundGlow(Vector2 pos, float size, Color col)
        {
            GroundDecor("GroundGlow", pos, new Vector2(size, size), ProceduralAssetFactory.SoftGlowSprite, col, -35);
        }

        private void SpawnLampPost(Vector2 pos, float glowSize = 5.5f)
        {
            GameObject lamp = new GameObject("LampPost");
            lamp.transform.SetParent(_mapRoot);
            lamp.transform.position = pos;
            lamp.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            lamp.tag = "Wall";
            lamp.layer = GameLayers.RockLayer;
            var sr = lamp.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleSprite;
            sr.color = new Color(0.14f, 0.14f, 0.17f);
            sr.sortingOrder = 4;
            lamp.AddComponent<CircleCollider2D>().radius = 0.45f;

            GameObject bulb = new GameObject("Bulb");
            bulb.transform.SetParent(lamp.transform, false);
            bulb.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var bsr = bulb.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralAssetFactory.CircleSprite;
            bsr.color = new Color(1f, 0.86f, 0.42f);
            bsr.sortingOrder = 5;

            GameObject glow = new GameObject("LampGlow");
            glow.transform.SetParent(lamp.transform, false);
            glow.transform.localScale = new Vector3(glowSize / 0.55f, glowSize / 0.55f, 1f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            gsr.color = new Color(1f, 0.72f, 0.28f, 0.28f);
            gsr.sortingOrder = -34;

            var ldp = lamp.AddComponent<DestructibleProp>();
            ldp.Init(55f, sr, blocksLos: false, accentVfxColor: new Color(1f, 0.86f, 0.42f));
        }

        private void SpawnCampfireVisual(Vector2 pos, float scale)
        {
            GameObject fire = new GameObject("Campfire");
            fire.transform.SetParent(_mapRoot);
            fire.transform.position = pos;
            fire.transform.localScale = new Vector3(scale, scale, 1f);
            var fsr = fire.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralAssetFactory.CampfireSprite;
            fsr.sortingOrder = 1;

            GameObject glow = new GameObject("FireGlow");
            glow.transform.SetParent(fire.transform, false);
            glow.transform.localScale = new Vector3(3.4f, 3.4f, 1f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            gsr.color = new Color(1f, 0.55f, 0.15f, 0.32f);
            gsr.sortingOrder = -2;
        }

        private GameObject SpawnCaveRock(Vector2 pos, float scale, Color col)
        {
            GameObject rock = new GameObject("CaveRock");
            rock.transform.SetParent(_mapRoot);
            rock.transform.position = pos;
            rock.transform.localScale = new Vector3(scale, scale, 1f);
            rock.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            rock.tag = "Wall";
            rock.layer = GameLayers.RockLayer;
            var sr = rock.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.RockSprite;
            sr.color = col;
            sr.sortingOrder = 2;
            rock.AddComponent<CircleCollider2D>().radius = 0.9f;
            var rdp = rock.AddComponent<DestructibleProp>();
            rdp.Init(Mathf.Round(210f * scale), sr, blocksLos: false, breachable: true, accentVfxColor: col);
            return rock;
        }

        private void SpawnGiantMushroom(Vector2 pos, float scale, Color cap)
        {
            GameObject m = new GameObject("GiantMushroom");
            m.transform.SetParent(_mapRoot);
            m.transform.position = pos;
            m.tag = "Wall";
            m.layer = GameLayers.RockLayer;
            m.AddComponent<CircleCollider2D>().radius = scale * 0.30f;

            var mGlow = GroundDecor("MushroomGlow", pos, new Vector2(scale * 2.6f, scale * 2.6f), ProceduralAssetFactory.SoftGlowSprite, new Color(cap.r, cap.g, cap.b, 0.30f), -35);
            var capGo = GroundDecor("MushroomCap", pos, new Vector2(scale, scale), ProceduralAssetFactory.CircleSprite, cap, 4);
            capGo.transform.SetParent(m.transform, true);
            for (int i = 0; i < 3; i++)
            {
                var spot = GroundDecor("MushroomSpot", pos + Random.insideUnitCircle * scale * 0.25f, new Vector2(scale * 0.2f, scale * 0.2f), ProceduralAssetFactory.CircleSprite, new Color(1f, 1f, 1f, 0.7f), 5);
                spot.transform.SetParent(m.transform, true);
            }
            var mdp = m.AddComponent<DestructibleProp>();
            mdp.Init(Mathf.Round(65f * scale), capGo.GetComponent<SpriteRenderer>(), blocksLos: false, linkedCleanupObj: mGlow, accentVfxColor: cap);
        }

        private static Color BiomeCrystalColor(BiomeType b)
        {
            switch (b)
            {
                case BiomeType.CrystalGrotto: return Random.value < 0.5f ? new Color(0.30f, 0.78f, 1f) : new Color(0.74f, 0.38f, 0.98f);
                case BiomeType.AshBasalt: return Random.value < 0.5f ? new Color(1f, 0.48f, 0.16f) : new Color(0.96f, 0.30f, 0.20f);
                case BiomeType.MushroomHollow: return new Color(0.28f, 0.92f, 0.76f);
                case BiomeType.SandstoneRuin: return new Color(0.98f, 0.78f, 0.34f);
                case BiomeType.FrostTundra: return new Color(0.62f, 0.92f, 1.0f);
                case BiomeType.ToxicMire: return new Color(0.58f, 0.98f, 0.24f);
                case BiomeType.ObsidianRift: return new Color(0.84f, 0.32f, 1.0f);
                case BiomeType.AmberSteppe: return new Color(1.0f, 0.68f, 0.20f);
                case BiomeType.BioluminescentReef: return Random.value < 0.5f ? new Color(0.22f, 0.96f, 0.92f) : new Color(1.0f, 0.44f, 0.74f);
                default: return new Color(0.42f, 0.92f, 0.58f);
            }
        }

        private static Color BiomeRockColor(BiomeType b)
        {
            switch (b)
            {
                case BiomeType.CrystalGrotto: return new Color(0.22f, 0.25f, 0.36f);
                case BiomeType.AshBasalt: return new Color(0.21f, 0.18f, 0.19f);
                case BiomeType.MushroomHollow: return new Color(0.22f, 0.30f, 0.32f);
                case BiomeType.SandstoneRuin: return new Color(0.50f, 0.42f, 0.30f);
                case BiomeType.FrostTundra: return new Color(0.40f, 0.54f, 0.66f);
                case BiomeType.ToxicMire: return new Color(0.24f, 0.32f, 0.20f);
                case BiomeType.ObsidianRift: return new Color(0.18f, 0.14f, 0.26f);
                case BiomeType.AmberSteppe: return new Color(0.46f, 0.34f, 0.20f);
                case BiomeType.BioluminescentReef: return new Color(0.18f, 0.32f, 0.40f);
                default: return new Color(0.28f, 0.31f, 0.28f);
            }
        }

        // ============================ FREE-SPACE FILLER ELEMENTS ============================

        private void CreateFillerDetails()
        {
            // Weights per filler kind: 0 stalagmites, 1 crystals, 2 mushrooms, 3 rubble/bones, 4 crates, 5 mine cart,
            // 6 lantern, 7 ruined wall, 8 glowing puddle, 9 barrels
            float[] moss = { 3f, 1.5f, 2.5f, 1.5f, 1f, 0.8f, 1f, 1f, 1.5f, 0.8f };
            float[] crystal = { 3f, 4f, 1f, 1f, 0.6f, 0.6f, 0.8f, 0.8f, 1.5f, 0.5f };
            float[] ash = { 4f, 1.5f, 0.3f, 2.5f, 1.2f, 1.2f, 1.2f, 1.5f, 1f, 1.5f };
            float[] mush = { 2f, 1f, 4.5f, 1f, 0.6f, 0.5f, 1f, 0.6f, 2.5f, 0.5f };
            float[] sand = { 2.5f, 1f, 0.3f, 3f, 1.2f, 1f, 0.8f, 3f, 0.5f, 1f };
            float[] frost = { 3.5f, 3.2f, 0.4f, 1.2f, 0.8f, 0.7f, 1.0f, 1.4f, 1.8f, 0.6f };
            float[] mire = { 1.8f, 1.2f, 4.2f, 1.4f, 0.8f, 0.5f, 0.9f, 0.8f, 3.2f, 1.0f };
            float[] obsidian = { 3.5f, 3.6f, 0.4f, 1.6f, 0.8f, 0.9f, 1.1f, 1.2f, 1.4f, 0.9f };
            float[] amber = { 2.5f, 2.2f, 0.6f, 2.4f, 1.4f, 1.2f, 1.0f, 2.2f, 0.6f, 1.2f };
            float[] reef = { 2.0f, 3.4f, 2.8f, 0.8f, 0.6f, 0.4f, 1.2f, 0.8f, 3.0f, 0.5f };

            const float cell = 12.5f;
            int placed = 0;
            for (float gx = -HalfSize + 10f; gx < HalfSize - 10f; gx += cell)
            {
                for (float gy = -HalfSize + 10f; gy < HalfSize - 10f; gy += cell)
                {
                    if (Random.value > 0.52f) continue;
                    Vector2 p = new Vector2(gx + Random.Range(0f, cell), gy + Random.Range(0f, cell));
                    if (!IsInsidePlayableMap(p, 11f)) continue;
                    if (IsInsideAnyHouse(p, 2.8f) || IsInsideSettlementPlaza(p) || IsInsideAnyPlazaRect(p, 1.5f) || IsNearAnyRoad(p, 2.4f)) continue;
                    if (Physics2D.OverlapCircle(p, 1.5f) != null) continue;

                    BiomeType biome = GetBiomeAt(p);
                    float[] w = biome switch
                    {
                        BiomeType.CrystalGrotto => crystal,
                        BiomeType.AshBasalt => ash,
                        BiomeType.MushroomHollow => mush,
                        BiomeType.SandstoneRuin => sand,
                        BiomeType.FrostTundra => frost,
                        BiomeType.ToxicMire => mire,
                        BiomeType.ObsidianRift => obsidian,
                        BiomeType.AmberSteppe => amber,
                        BiomeType.BioluminescentReef => reef,
                        _ => moss
                    };

                    float total = 0f;
                    for (int i = 0; i < w.Length; i++) total += w[i];
                    float roll = Random.value * total;
                    int kind = 0;
                    for (int i = 0; i < w.Length; i++)
                    {
                        roll -= w[i];
                        if (roll <= 0f) { kind = i; break; }
                    }

                    SpawnFillerCluster(kind, p, biome);
                    placed++;
                }
            }
        }

        private void SpawnFillerCluster(int kind, Vector2 p, BiomeType biome)
        {
            Color rockCol = BiomeRockColor(biome);
            switch (kind)
            {
                case 0: // Stalagmite cluster
                {
                    int n = Random.Range(1, 4);
                    for (int i = 0; i < n; i++)
                    {
                        Color c = Color.Lerp(rockCol, Color.black, Random.Range(0f, 0.25f));
                        SpawnCaveRock(p + Random.insideUnitCircle * 1.3f, Random.Range(0.55f, 1.0f), c);
                    }
                    break;
                }
                case 1: // Crystal shards
                {
                    Color cc = BiomeCrystalColor(biome);
                    GroundGlow(p, 5.2f, new Color(cc.r, cc.g, cc.b, 0.26f));
                    int n = Random.Range(2, 5);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 sp = p + Random.insideUnitCircle * 0.8f;
                        GroundDecor("CrystalShard", sp, new Vector2(Random.Range(0.18f, 0.3f), Random.Range(0.55f, 1.0f)), ProceduralAssetFactory.SquareSprite, Color.Lerp(cc, Color.white, Random.Range(0f, 0.25f)), 3, Random.Range(0f, 360f));
                    }
                    if (n >= 3)
                    {
                        var blocker = new GameObject("CrystalBlocker");
                        blocker.transform.SetParent(_mapRoot);
                        blocker.transform.position = p;
                        blocker.tag = "Wall";
                        blocker.layer = GameLayers.RockLayer;
                        blocker.AddComponent<CircleCollider2D>().radius = 0.55f;
                    }
                    break;
                }
                case 2: // Mushroom clump
                {
                    Color[] caps = { new Color(0.32f, 0.86f, 0.74f), new Color(0.62f, 0.42f, 0.92f), new Color(0.88f, 0.46f, 0.72f), new Color(0.86f, 0.62f, 0.30f) };
                    int n = Random.Range(2, 5);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 mp = p + Random.insideUnitCircle * 1.5f;
                        float sc = Random.Range(0.55f, 1.2f);
                        GroundDecor("Mushroom", mp, new Vector2(sc, sc), ProceduralAssetFactory.CircleSprite, caps[Random.Range(0, caps.Length)], 3);
                        GroundDecor("MushroomGlow", mp, new Vector2(sc * 2.4f, sc * 2.4f), ProceduralAssetFactory.SoftGlowSprite, new Color(0.40f, 0.90f, 0.78f, 0.22f), -35);
                    }
                    if (Random.value < 0.3f) SpawnGiantMushroom(p + Random.insideUnitCircle * 1.2f, Random.Range(1.4f, 1.9f), caps[Random.Range(0, caps.Length)]);
                    break;
                }
                case 3: // Rubble & bones
                {
                    bool bones = biome == BiomeType.SandstoneRuin || biome == BiomeType.AmberSteppe || Random.value < 0.25f;
                    int n = Random.Range(4, 8);
                    for (int i = 0; i < n; i++)
                    {
                        Color c = bones ? new Color(0.88f, 0.84f, 0.74f) : Color.Lerp(rockCol, Color.gray, 0.3f);
                        Vector2 sz = bones ? new Vector2(Random.Range(0.45f, 0.9f), 0.14f) : new Vector2(Random.Range(0.25f, 0.6f), Random.Range(0.25f, 0.5f));
                        GroundDecor(bones ? "Bone" : "Rubble", p + Random.insideUnitCircle * 1.3f, sz, ProceduralAssetFactory.SquareSprite, c, -8, Random.Range(0f, 360f));
                    }
                    break;
                }
                case 4: // Crate stack
                {
                    int n = Random.Range(1, 4);
                    for (int i = 0; i < n; i++)
                    {
                        float s = Random.Range(1.1f, 1.7f);
                        Color c = Color.Lerp(new Color(0.52f, 0.37f, 0.20f), new Color(0.40f, 0.28f, 0.15f), Random.value);
                        SpawnFurniture(_mapRoot, p + new Vector2(i * 1.55f - (n - 1) * 0.78f, Random.Range(-0.4f, 0.4f)), new Vector2(s, s), c, 70f);
                    }
                    break;
                }
                case 5: // Abandoned mine cart on short rail piece
                {
                    bool rot = Random.value < 0.5f;
                    Vector2 railSize = rot ? new Vector2(0.14f, 4.6f) : new Vector2(4.6f, 0.14f);
                    Vector2 offA = rot ? new Vector2(-0.45f, 0f) : new Vector2(0f, -0.45f);
                    GroundDecor("Rail", p + offA, railSize, ProceduralAssetFactory.SquareSprite, new Color(0.56f, 0.58f, 0.62f), -41);
                    GroundDecor("Rail", p - offA, railSize, ProceduralAssetFactory.SquareSprite, new Color(0.56f, 0.58f, 0.62f), -41);
                    SpawnFurniture(_mapRoot, p + (rot ? new Vector2(0f, Random.Range(-1f, 1f)) : new Vector2(Random.Range(-1f, 1f), 0f)), rot ? new Vector2(1.2f, 1.9f) : new Vector2(1.9f, 1.2f), new Color(0.46f, 0.30f, 0.20f), 90f);
                    break;
                }
                case 6: // Lone lantern post
                    SpawnLampPost(p, Random.Range(4.5f, 6f));
                    break;
                case 7: // Ruined wall corner
                {
                    Color wc = (biome == BiomeType.SandstoneRuin || biome == BiomeType.AmberSteppe)
                        ? new Color(0.58f, 0.48f, 0.34f)
                        : (biome == BiomeType.FrostTundra ? new Color(0.46f, 0.56f, 0.66f) : new Color(0.34f, 0.34f, 0.38f));
                    bool flip = Random.value < 0.5f;
                    CreateWallSegment(_mapRoot, p + new Vector2(0f, 0f), new Vector2(Random.Range(2.6f, 3.8f), 0.6f), wc, 170f);
                    CreateWallSegment(_mapRoot, p + new Vector2(flip ? 1.6f : -1.6f, -1.1f), new Vector2(0.6f, Random.Range(1.6f, 2.4f)), wc, 170f);
                    for (int i = 0; i < 3; i++)
                        GroundDecor("Rubble", p + Random.insideUnitCircle * 1.9f, new Vector2(Random.Range(0.25f, 0.5f), Random.Range(0.25f, 0.45f)), ProceduralAssetFactory.SquareSprite, Color.Lerp(wc, Color.black, 0.2f), -8, Random.Range(0f, 360f));
                    break;
                }
                case 8: // Glowing puddle / moss pool
                {
                    Color pc = biome switch
                    {
                        BiomeType.AshBasalt => new Color(1f, 0.44f, 0.14f, 0.30f),
                        BiomeType.CrystalGrotto => new Color(0.30f, 0.62f, 1f, 0.30f),
                        BiomeType.SandstoneRuin or BiomeType.AmberSteppe => new Color(0.66f, 0.52f, 0.28f, 0.30f),
                        BiomeType.FrostTundra => new Color(0.56f, 0.86f, 1f, 0.32f),
                        BiomeType.ToxicMire => new Color(0.44f, 0.88f, 0.22f, 0.32f),
                        BiomeType.ObsidianRift => new Color(0.76f, 0.28f, 0.96f, 0.30f),
                        BiomeType.BioluminescentReef => new Color(0.20f, 0.90f, 0.92f, 0.32f),
                        _ => new Color(0.28f, 0.80f, 0.66f, 0.28f)
                    };
                    GroundDecor("Puddle", p, new Vector2(Random.Range(3.2f, 5.2f), Random.Range(2.4f, 4.0f)), ProceduralAssetFactory.SoftGlowSprite, pc, -48, Random.Range(0f, 180f));
                    break;
                }
                default: // Barrel cluster
                {
                    int n = Random.Range(2, 4);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 bp = p + Random.insideUnitCircle * 1.1f;
                        if (Random.value < 0.14f) SpawnExplosiveBarrel(_mapRoot, bp);
                        else SpawnFurniture(_mapRoot, bp, new Vector2(0.95f, 0.95f), new Color(0.40f, 0.34f, 0.26f), 60f);
                    }
                    break;
                }
            }
        }

        private Vector2 FindClearLandmarkPoint(float clearance)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                Vector2 p = new Vector2(Random.Range(-HalfSize + 18f, HalfSize - 18f), Random.Range(-HalfSize + 18f, HalfSize - 18f));
                if (!IsInsidePlayableMap(p, 18f) || IsInsideAnyHouse(p, clearance) || IsInsideSettlementPlaza(p) || IsInsideAnyPlazaRect(p, clearance) || IsNearAnyRoad(p, clearance)) continue;
                if (Physics2D.OverlapCircle(p, clearance * 0.65f) == null) return p;
            }
            return Vector2.zero;
        }

        private bool OverlapsAnyHouse(Rect candidate, float padding)
        {
            Rect padded = new Rect(candidate.x - padding, candidate.y - padding, candidate.width + padding * 2f, candidate.height + padding * 2f);
            foreach (var existing in HouseBounds)
            {
                if (existing.Overlaps(padded)) return true;
            }
            return false;
        }

        private HouseShape PickHouseShape(Rect rect, int index)
        {
            if (rect.width < 10.2f || rect.height < 9.0f)
                return HouseShape.Rect;

            int pick = (index + _shapeSeedOffset) % 5;
            switch (pick)
            {
                case 0: return HouseShape.LShape;
                case 1: return HouseShape.TShape;
                case 2: return HouseShape.Octagon;
                case 3: return (rect.width >= 10.6f && rect.height >= 9.6f) ? HouseShape.Cross : HouseShape.LShape;
                default: return HouseShape.Rect;
            }
        }

        private void RegisterHouseSubRect(Rect sub, bool addBounds)
        {
            BuildingFloorRects.Add(sub);
            if (addBounds) HouseBounds.Add(sub);
        }

        private void SpawnCornerCap(Transform parent, Vector2 pos, float wallThick, Color cornerCol)
        {
            CreateTiledBox("HouseCorner", pos, new Vector2(wallThick * 1.14f, wallThick * 1.14f), ProceduralAssetFactory.BrickWallTileSprite, cornerCol, 6, false, parent);
        }

        private void CreateWallOrWindow(Transform parent, Vector2 center, float length, float thickness, bool horizontal, float winWidth, Color color, float wallHp, WallStyle wallStyle = WallStyle.Brick)
        {
            if (length >= winWidth + 1.1f)
                CreateWallWithWindow(parent, center, length, thickness, horizontal, winWidth, color, wallHp, wallStyle);
            else if (length > 0.35f)
                CreateWallSegment(parent, center, horizontal ? new Vector2(length, thickness) : new Vector2(thickness, length), color, wallHp, wallStyle);
        }

        private void BuildHouse(Rect rect, int index, bool highTierLoot, bool addBounds = false)
        {
            HouseShape shape = PickHouseShape(rect, index);
            if (shape == HouseShape.LShape) { BuildLShapeHouse(rect, index, highTierLoot, addBounds); return; }
            if (shape == HouseShape.TShape) { BuildTShapeHouse(rect, index, highTierLoot, addBounds); return; }
            if (shape == HouseShape.Cross) { BuildCrossHouse(rect, index, highTierLoot, addBounds); return; }
            if (shape == HouseShape.Octagon) { BuildOctagonHouse(rect, index, highTierLoot, addBounds); return; }

            GameObject house = new GameObject($"House_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 center = rect.center;
            float w = rect.width;
            float h = rect.height;

            bool woodFloor = index % 2 == 0;
            Sprite floorSprite = woodFloor ? ProceduralAssetFactory.WoodPlankFloorTileSprite : ProceduralAssetFactory.StoneTileFloorSprite;
            Color floorCol = woodFloor ? new Color(0.63f, 0.48f, 0.32f) : new Color(0.65f, 0.65f, 0.61f);
            RegisterHouseSubRect(rect, addBounds);
            CreateStaticBox("HouseShadow", center + new Vector2(0.35f, -0.35f), new Vector2(w + 1.2f, h + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            CreateTiledBox("Floor", center, new Vector2(w, h), floorSprite, floorCol, -40, false, house.transform);

            Color carpetBorderCol = woodFloor ? new Color(0.34f, 0.14f, 0.12f, 0.85f) : new Color(0.15f, 0.24f, 0.34f, 0.85f);
            Color carpetCol = woodFloor ? new Color(0.62f, 0.26f, 0.23f, 0.86f) : new Color(0.28f, 0.42f, 0.56f, 0.86f);
            CreateStaticBox("CarpetBorder", center, new Vector2(w * 0.42f + 0.26f, h * 0.42f + 0.26f), carpetBorderCol, -39, false, house.transform);
            CreateTiledBox("Carpet", center, new Vector2(w * 0.42f, h * 0.42f), ProceduralAssetFactory.CarpetTileSprite, carpetCol, -38, false, house.transform);

            float wallThick = 0.55f;
            Color wallColor = woodFloor ? new Color(0.41f, 0.35f, 0.31f) : new Color(0.35f, 0.37f, 0.40f);
            float doorWidth = 2.4f;
            const float extWallHp = 440f;
            const float intWallHp = 300f;

            CreateWallWithDoor(house.transform, new Vector2(center.x, rect.yMax), w, wallThick, true, doorWidth, wallColor, extWallHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallWithWindow(house.transform, new Vector2(center.x, rect.yMin), w, wallThick, true, doorWidth, wallColor, extWallHp, WallStyle.Brick);
            CreateWallWithDoor(house.transform, new Vector2(rect.xMin, center.y), h, wallThick, false, doorWidth, wallColor, extWallHp, addDoor: true, wallStyle: WallStyle.Brick);
            if (index % 3 != 0)
                CreateWallWithWindow(house.transform, new Vector2(rect.xMax, center.y), h, wallThick, false, doorWidth, wallColor, extWallHp, WallStyle.Brick);
            else
                CreateWallSegment(house.transform, new Vector2(rect.xMax, center.y), new Vector2(wallThick, h), wallColor, extWallHp, WallStyle.Brick);

            // Architectural corner pillar caps so masonry wall intersections look cleanly mitered
            Color cornerCol = Color.Lerp(wallColor, Color.black, 0.14f);
            SpawnCornerCap(house.transform, new Vector2(rect.xMin, rect.yMax), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(rect.xMax, rect.yMax), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(rect.xMin, rect.yMin), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(rect.xMax, rect.yMin), wallThick, cornerCol);

            // Varied interior room layout (2 rooms / 3-room zigzag / T-split / serpentine stubs)
            BuildHouseInterior(house.transform, rect, wallThick, intWallHp);

            // Entrance porches + occasional exterior crate for a lived-in look
            Color porchCol = woodFloor ? new Color(0.47f, 0.35f, 0.23f, 0.94f) : new Color(0.43f, 0.43f, 0.42f, 0.94f);
            Vector2 porchTopPos = new Vector2(center.x, rect.yMax + 1.1f);
            Vector2 porchTopSz = new Vector2(doorWidth + 1.8f, 2.0f);
            BuildingFloorRects.Add(new Rect(porchTopPos.x - porchTopSz.x * 0.5f, porchTopPos.y - porchTopSz.y * 0.5f, porchTopSz.x, porchTopSz.y));
            CreateTiledBox("PorchTop", porchTopPos, porchTopSz, floorSprite, porchCol, -41, false, house.transform);
            Vector2 porchLeftPos = new Vector2(rect.xMin - 1.1f, center.y);
            Vector2 porchLeftSz = new Vector2(2.0f, doorWidth + 1.8f);
            BuildingFloorRects.Add(new Rect(porchLeftPos.x - porchLeftSz.x * 0.5f, porchLeftPos.y - porchLeftSz.y * 0.5f, porchLeftSz.x, porchLeftSz.y));
            CreateTiledBox("PorchLeft", porchLeftPos, porchLeftSz, floorSprite, porchCol, -41, false, house.transform);
            if (Random.value < 0.5f)
                SpawnFurniture(house.transform, new Vector2(rect.xMax + 0.95f, rect.yMax - 1.6f), new Vector2(1.1f, 1.1f), new Color(0.46f, 0.33f, 0.18f), 65f);
            if (Random.value < 0.35f)
                SpawnLampPost(new Vector2(rect.xMin - 1.0f, rect.yMax + 0.6f), 4.5f);

            // Interior Furniture (destructible cover)
            SpawnFurniture(house.transform, new Vector2(rect.xMin + 2.1f, rect.yMax - 2.1f), new Vector2(2.1f, 1.2f), new Color(0.48f, 0.31f, 0.16f), 90f);
            SpawnFurniture(house.transform, new Vector2(rect.xMax - 2.1f, rect.yMin + 2.0f), new Vector2(2.3f, 1.3f), new Color(0.72f, 0.28f, 0.27f), 110f);
            if (Random.value < 0.72f)
                SpawnFurniture(house.transform, new Vector2(rect.xMax - 2.0f, rect.yMax - 2.0f), new Vector2(1.3f, 1.3f), new Color(0.56f, 0.41f, 0.22f), 80f);

            // Interior Chest(s)
            SpawnChest(new Vector2(rect.xMin + 2.2f, rect.yMin + 2.2f));
            if ((highTierLoot || w * h > 155f) && Random.value < 0.65f)
                SpawnChest(new Vector2(rect.xMax - 2.4f, rect.yMax - 3.4f));

            // Interior Loose Loot
            SpawnRandomLooseLoot(center + new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(-2.2f, 2.2f)), true);
            SpawnRandomLooseAmmo(center + new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(-2.2f, 2.2f)));
            if (Random.value < 0.80f)
                SpawnRandomLooseHeal(center + new Vector2(Random.Range(-2.0f, 2.0f), Random.Range(-2.0f, 2.0f)));

            Waypoints.Add(center + new Vector2(-w * 0.28f, 0));
            Waypoints.Add(center + new Vector2(w * 0.28f, 0));
            Waypoints.Add(new Vector2(center.x, rect.yMax + 2.2f));
            Waypoints.Add(new Vector2(center.x, rect.yMin - 2.2f));
        }

        private void BuildLShapeHouse(Rect rect, int index, bool highTierLoot, bool addBounds)
        {
            GameObject house = new GameObject($"HouseL_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 c = rect.center;
            float w = rect.width;
            float h = rect.height;
            float hw = w * 0.5f;
            float hh = h * 0.5f;

            float armW = Mathf.Max(5.2f, w * 0.56f);
            float armH = Mathf.Max(5.2f, h * 0.56f);
            float notchW = w - armW;
            float notchH = h - armH;

            int quad = index % 4;
            float mx = (quad == 1 || quad == 2) ? -1f : 1f;
            float my = (quad == 2 || quad == 3) ? -1f : 1f;

            Vector2 P(float lx, float ly) => c + new Vector2(lx * mx, ly * my);
            Rect R(float lx, float ly, float sx, float sy)
            {
                Vector2 p = P(lx, ly);
                return new Rect(p.x - sx * 0.5f, p.y - sy * 0.5f, sx, sy);
            }

            bool woodFloor = index % 2 == 0;
            Sprite floorSprite = woodFloor ? ProceduralAssetFactory.WoodPlankFloorTileSprite : ProceduralAssetFactory.StoneTileFloorSprite;
            Color floorCol = woodFloor ? new Color(0.63f, 0.48f, 0.32f) : new Color(0.65f, 0.65f, 0.61f);
            Color carpetBorderCol = woodFloor ? new Color(0.34f, 0.14f, 0.12f, 0.85f) : new Color(0.15f, 0.24f, 0.34f, 0.85f);
            Color carpetCol = woodFloor ? new Color(0.62f, 0.26f, 0.23f, 0.86f) : new Color(0.28f, 0.42f, 0.56f, 0.86f);

            Rect vertWing = R(-hw + armW * 0.5f, 0f, armW, h);
            Rect horizWing = R(hw - notchW * 0.5f, -hh + armH * 0.5f, notchW, armH);
            RegisterHouseSubRect(vertWing, addBounds);
            RegisterHouseSubRect(horizWing, addBounds);

            CreateStaticBox("LShadowA", vertWing.center + new Vector2(0.35f, -0.35f), new Vector2(vertWing.width + 1.2f, vertWing.height + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            CreateStaticBox("LShadowB", horizWing.center + new Vector2(0.35f, -0.35f), new Vector2(horizWing.width + 1.2f, horizWing.height + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            CreateTiledBox("LFloorA", vertWing.center, vertWing.size, floorSprite, floorCol, -40, false, house.transform);
            CreateTiledBox("LFloorB", horizWing.center, horizWing.size, floorSprite, floorCol, -40, false, house.transform);

            Vector2 cornerHub = P(-hw + armW * 0.5f, -hh + armH * 0.5f);
            CreateStaticBox("CarpetBorder", cornerHub, new Vector2(armW * 0.56f + 0.26f, armH * 0.56f + 0.26f), carpetBorderCol, -39, false, house.transform);
            CreateTiledBox("Carpet", cornerHub, new Vector2(armW * 0.56f, armH * 0.56f), ProceduralAssetFactory.CarpetTileSprite, carpetCol, -38, false, house.transform);

            float wallThick = 0.55f;
            Color wallColor = woodFloor ? new Color(0.41f, 0.35f, 0.31f) : new Color(0.35f, 0.37f, 0.40f);
            Color cornerCol = Color.Lerp(wallColor, Color.black, 0.14f);
            const float doorW = 2.4f;
            const float winW = 2.1f;
            const float extHp = 440f;
            const float intHp = 300f;

            // 6 Perimeter walls
            CreateWallWithDoor(house.transform, P(-hw, 0f), h, wallThick, false, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallWithDoor(house.transform, P(-hw + armW * 0.5f, hh), armW, wallThick, true, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallOrWindow(house.transform, P(-hw + armW, -hh + armH + notchH * 0.5f), notchH, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);
            CreateWallOrWindow(house.transform, P(-hw + armW + notchW * 0.5f, -hh + armH), notchW, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
            CreateWallOrWindow(house.transform, P(hw, -hh + armH * 0.5f), armH, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);
            CreateWallWithWindow(house.transform, P(0f, -hh), w, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);

            // 6 Corner caps
            SpawnCornerCap(house.transform, P(-hw, hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, P(-hw + armW, hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, P(-hw + armW, -hh + armH), wallThick, cornerCol);
            SpawnCornerCap(house.transform, P(hw, -hh + armH), wallThick, cornerCol);
            SpawnCornerCap(house.transform, P(hw, -hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, P(-hw, -hh), wallThick, cornerCol);

            // Interior wing divider with doorway + optional perpendicular stub
            Color intCol = new Color(0.47f, 0.44f, 0.41f);
            CreateWallWithGap(house.transform, P(-hw + armW, -hh + armH * 0.5f), armH - wallThick, 0.42f, false, 0f, 2.2f, intCol, intHp, WallStyle.Interior);
            if (index % 2 == 0)
                CreateWallWithGap(house.transform, P(-hw + armW * 0.5f, -hh + armH), armW - wallThick, 0.42f, true, 0f, 2.2f, intCol, intHp, WallStyle.Interior);

            // Exterior courtyard terrace detail inside notch
            Vector2 courtyard = P(hw - notchW * 0.5f, hh - notchH * 0.5f);
            if (notchW >= 2.8f && notchH >= 2.8f)
            {
                SpawnFurniture(house.transform, courtyard + new Vector2(-0.5f * mx, -0.5f * my), new Vector2(1.4f, 1.0f), new Color(0.46f, 0.33f, 0.18f), 75f);
                if (Random.value < 0.55f)
                    SpawnLampPost(courtyard + new Vector2(0.7f * mx, 0.7f * my), 4.5f);
            }

            // Interior furniture, chests & loose loot
            SpawnFurniture(house.transform, P(-hw + 1.85f, hh - 1.95f), new Vector2(1.9f, 1.15f), new Color(0.48f, 0.31f, 0.16f), 90f);
            SpawnFurniture(house.transform, P(hw - 1.85f, -hh + 1.75f), new Vector2(1.9f, 1.15f), new Color(0.72f, 0.28f, 0.27f), 105f);
            SpawnChest(P(-hw + armW * 0.5f, hh - 1.85f));
            if (highTierLoot || w * h > 140f)
                SpawnChest(P(hw - 1.95f, -hh + armH * 0.55f));
            SpawnRandomLooseLoot(cornerHub, true);
            SpawnRandomLooseAmmo(P(hw - notchW * 0.5f, -hh + armH * 0.5f));
            if (Random.value < 0.80f) SpawnRandomLooseHeal(P(-hw + armW * 0.5f, 0f));

            Waypoints.Add(cornerHub);
            Waypoints.Add(P(-hw + armW * 0.5f, hh - 2.0f));
            Waypoints.Add(P(hw - 2.0f, -hh + armH * 0.5f));
            Waypoints.Add(P(-hw - 2.2f, 0f));
        }

        private void BuildTShapeHouse(Rect rect, int index, bool highTierLoot, bool addBounds)
        {
            GameObject house = new GameObject($"HouseT_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 c = rect.center;
            float w = rect.width;
            float h = rect.height;
            int rot = index % 4; // 0: Top crossbar, 1: Right crossbar, 2: Bottom crossbar, 3: Left crossbar
            bool horizBar = (rot == 0 || rot == 2);
            float sgn = (rot == 0 || rot == 1) ? 1f : -1f;

            bool woodFloor = index % 2 == 0;
            Sprite floorSprite = woodFloor ? ProceduralAssetFactory.WoodPlankFloorTileSprite : ProceduralAssetFactory.StoneTileFloorSprite;
            Color floorCol = woodFloor ? new Color(0.63f, 0.48f, 0.32f) : new Color(0.65f, 0.65f, 0.61f);
            Color carpetBorderCol = woodFloor ? new Color(0.34f, 0.14f, 0.12f, 0.85f) : new Color(0.15f, 0.24f, 0.34f, 0.85f);
            Color carpetCol = woodFloor ? new Color(0.62f, 0.26f, 0.23f, 0.86f) : new Color(0.28f, 0.42f, 0.56f, 0.86f);
            float wallThick = 0.55f;
            Color wallColor = woodFloor ? new Color(0.41f, 0.35f, 0.31f) : new Color(0.35f, 0.37f, 0.40f);
            Color cornerCol = Color.Lerp(wallColor, Color.black, 0.14f);
            Color intCol = new Color(0.47f, 0.44f, 0.41f);
            const float doorW = 2.4f;
            const float winW = 2.1f;
            const float extHp = 440f;
            const float intHp = 300f;

            float hw = w * 0.5f;
            float hh = h * 0.5f;

            if (horizBar)
            {
                float barD = Mathf.Max(5.0f, h * 0.50f);
                float stemD = h - barD;
                float stemW = Mathf.Max(5.4f, w * 0.56f);
                float wingStep = (w - stemW) * 0.5f;
                float yOut = c.y + sgn * hh;
                float ySeam = c.y + sgn * (hh - barD);
                float yTip = c.y - sgn * hh;

                Rect barRect = new Rect(c.x - hw, Mathf.Min(yOut, ySeam), w, barD);
                Rect stemRect = new Rect(c.x - stemW * 0.5f, Mathf.Min(ySeam, yTip), stemW, stemD);
                RegisterHouseSubRect(barRect, addBounds);
                RegisterHouseSubRect(stemRect, addBounds);

                CreateStaticBox("TShadowA", barRect.center + new Vector2(0.35f, -0.35f), barRect.size + new Vector2(1.2f, 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
                CreateStaticBox("TShadowB", stemRect.center + new Vector2(0.35f, -0.35f), stemRect.size + new Vector2(1.2f, 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
                CreateTiledBox("TFloorA", barRect.center, barRect.size, floorSprite, floorCol, -40, false, house.transform);
                CreateTiledBox("TFloorB", stemRect.center, stemRect.size, floorSprite, floorCol, -40, false, house.transform);

                CreateStaticBox("CarpetBorder", barRect.center, new Vector2(w * 0.40f + 0.26f, barD * 0.56f + 0.26f), carpetBorderCol, -39, false, house.transform);
                CreateTiledBox("Carpet", barRect.center, new Vector2(w * 0.40f, barD * 0.56f), ProceduralAssetFactory.CarpetTileSprite, carpetCol, -38, false, house.transform);

                CreateWallWithDoor(house.transform, new Vector2(c.x, yOut), w, wallThick, true, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
                CreateWallWithDoor(house.transform, new Vector2(c.x, yTip), stemW, wallThick, true, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(c.x - hw, barRect.center.y), barD, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(c.x + hw, barRect.center.y), barD, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(c.x - stemW * 0.5f, stemRect.center.y), stemD, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(c.x + stemW * 0.5f, stemRect.center.y), stemD, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallSegment(house.transform, new Vector2(c.x - hw + wingStep * 0.5f, ySeam), new Vector2(wingStep, wallThick), wallColor, extHp, WallStyle.Brick);
                CreateWallSegment(house.transform, new Vector2(c.x + hw - wingStep * 0.5f, ySeam), new Vector2(wingStep, wallThick), wallColor, extHp, WallStyle.Brick);

                SpawnCornerCap(house.transform, new Vector2(c.x - hw, yOut), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x + hw, yOut), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x - hw, ySeam), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x + hw, ySeam), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x - stemW * 0.5f, ySeam), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x + stemW * 0.5f, ySeam), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x - stemW * 0.5f, yTip), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(c.x + stemW * 0.5f, yTip), wallThick, cornerCol);

                CreateWallWithGap(house.transform, new Vector2(c.x, ySeam), stemW - wallThick, 0.42f, true, 0f, 2.2f, intCol, intHp, WallStyle.Interior);

                SpawnFurniture(house.transform, new Vector2(c.x - hw + 1.85f, barRect.center.y), new Vector2(1.7f, 1.4f), new Color(0.48f, 0.31f, 0.16f), 90f);
                SpawnFurniture(house.transform, new Vector2(c.x + hw - 1.85f, barRect.center.y), new Vector2(1.7f, 1.4f), new Color(0.72f, 0.28f, 0.27f), 105f);
                SpawnChest(new Vector2(c.x - hw + 2.0f, barRect.center.y + sgn * (barD * 0.25f)));
                if (highTierLoot || w * h > 140f)
                    SpawnChest(new Vector2(c.x + hw - 2.0f, barRect.center.y + sgn * (barD * 0.25f)));
                SpawnRandomLooseLoot(barRect.center, true);
                SpawnRandomLooseAmmo(stemRect.center);
                if (Random.value < 0.80f) SpawnRandomLooseHeal(stemRect.center + new Vector2(0.8f, 0f));

                Waypoints.Add(barRect.center);
                Waypoints.Add(stemRect.center);
                Waypoints.Add(new Vector2(c.x, yOut + sgn * 2.2f));
                Waypoints.Add(new Vector2(c.x, yTip - sgn * 2.2f));
            }
            else
            {
                float barD = Mathf.Max(5.0f, w * 0.50f);
                float stemD = w - barD;
                float stemW = Mathf.Max(5.4f, h * 0.56f);
                float wingStep = (h - stemW) * 0.5f;
                float xOut = c.x + sgn * hw;
                float xSeam = c.x + sgn * (hw - barD);
                float xTip = c.x - sgn * hw;

                Rect barRect = new Rect(Mathf.Min(xOut, xSeam), c.y - hh, barD, h);
                Rect stemRect = new Rect(Mathf.Min(xSeam, xTip), c.y - stemW * 0.5f, stemD, stemW);
                RegisterHouseSubRect(barRect, addBounds);
                RegisterHouseSubRect(stemRect, addBounds);

                CreateStaticBox("TShadowA", barRect.center + new Vector2(0.35f, -0.35f), barRect.size + new Vector2(1.2f, 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
                CreateStaticBox("TShadowB", stemRect.center + new Vector2(0.35f, -0.35f), stemRect.size + new Vector2(1.2f, 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
                CreateTiledBox("TFloorA", barRect.center, barRect.size, floorSprite, floorCol, -40, false, house.transform);
                CreateTiledBox("TFloorB", stemRect.center, stemRect.size, floorSprite, floorCol, -40, false, house.transform);

                CreateStaticBox("CarpetBorder", barRect.center, new Vector2(barD * 0.56f + 0.26f, h * 0.40f + 0.26f), carpetBorderCol, -39, false, house.transform);
                CreateTiledBox("Carpet", barRect.center, new Vector2(barD * 0.56f, h * 0.40f), ProceduralAssetFactory.CarpetTileSprite, carpetCol, -38, false, house.transform);

                CreateWallWithDoor(house.transform, new Vector2(xOut, c.y), h, wallThick, false, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
                CreateWallWithDoor(house.transform, new Vector2(xTip, c.y), stemW, wallThick, false, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(barRect.center.x, c.y - hh), barD, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(barRect.center.x, c.y + hh), barD, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(stemRect.center.x, c.y - stemW * 0.5f), stemD, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallOrWindow(house.transform, new Vector2(stemRect.center.x, c.y + stemW * 0.5f), stemD, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
                CreateWallSegment(house.transform, new Vector2(xSeam, c.y - hh + wingStep * 0.5f), new Vector2(wallThick, wingStep), wallColor, extHp, WallStyle.Brick);
                CreateWallSegment(house.transform, new Vector2(xSeam, c.y + hh - wingStep * 0.5f), new Vector2(wallThick, wingStep), wallColor, extHp, WallStyle.Brick);

                SpawnCornerCap(house.transform, new Vector2(xOut, c.y - hh), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xOut, c.y + hh), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xSeam, c.y - hh), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xSeam, c.y + hh), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xSeam, c.y - stemW * 0.5f), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xSeam, c.y + stemW * 0.5f), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xTip, c.y - stemW * 0.5f), wallThick, cornerCol);
                SpawnCornerCap(house.transform, new Vector2(xTip, c.y + stemW * 0.5f), wallThick, cornerCol);

                CreateWallWithGap(house.transform, new Vector2(xSeam, c.y), stemW - wallThick, 0.42f, false, 0f, 2.2f, intCol, intHp, WallStyle.Interior);

                SpawnFurniture(house.transform, new Vector2(barRect.center.x, c.y - hh + 1.85f), new Vector2(1.4f, 1.7f), new Color(0.48f, 0.31f, 0.16f), 90f);
                SpawnFurniture(house.transform, new Vector2(barRect.center.x, c.y + hh - 1.85f), new Vector2(1.4f, 1.7f), new Color(0.72f, 0.28f, 0.27f), 105f);
                SpawnChest(new Vector2(barRect.center.x + sgn * (barD * 0.25f), c.y - hh + 2.0f));
                if (highTierLoot || w * h > 140f)
                    SpawnChest(new Vector2(barRect.center.x + sgn * (barD * 0.25f), c.y + hh - 2.0f));
                SpawnRandomLooseLoot(barRect.center, true);
                SpawnRandomLooseAmmo(stemRect.center);
                if (Random.value < 0.80f) SpawnRandomLooseHeal(stemRect.center + new Vector2(0f, 0.8f));

                Waypoints.Add(barRect.center);
                Waypoints.Add(stemRect.center);
                Waypoints.Add(new Vector2(xOut + sgn * 2.2f, c.y));
                Waypoints.Add(new Vector2(xTip - sgn * 2.2f, c.y));
            }
        }

        private void BuildCrossHouse(Rect rect, int index, bool highTierLoot, bool addBounds)
        {
            GameObject house = new GameObject($"HouseCross_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 c = rect.center;
            float w = rect.width;
            float h = rect.height;
            float hw = w * 0.5f;
            float hh = h * 0.5f;

            float barH = Mathf.Max(5.0f, h * 0.54f);
            float barW = Mathf.Max(5.2f, w * 0.54f);
            float hbh = barH * 0.5f;
            float hbw = barW * 0.5f;
            float armX = hw - hbw;
            float armY = hh - hbh;

            bool woodFloor = index % 2 == 0;
            Sprite floorSprite = woodFloor ? ProceduralAssetFactory.WoodPlankFloorTileSprite : ProceduralAssetFactory.StoneTileFloorSprite;
            Color floorCol = woodFloor ? new Color(0.63f, 0.48f, 0.32f) : new Color(0.65f, 0.65f, 0.61f);
            Color carpetBorderCol = woodFloor ? new Color(0.34f, 0.14f, 0.12f, 0.85f) : new Color(0.15f, 0.24f, 0.34f, 0.85f);
            Color carpetCol = woodFloor ? new Color(0.62f, 0.26f, 0.23f, 0.86f) : new Color(0.28f, 0.42f, 0.56f, 0.86f);

            Rect hBar = new Rect(c.x - hw, c.y - hbh, w, barH);
            Rect topCap = new Rect(c.x - hbw, c.y + hbh, barW, armY);
            Rect botCap = new Rect(c.x - hbw, c.y - hh, barW, armY);
            RegisterHouseSubRect(hBar, addBounds);
            RegisterHouseSubRect(topCap, addBounds);
            RegisterHouseSubRect(botCap, addBounds);

            CreateStaticBox("CrossShadowH", c + new Vector2(0.35f, -0.35f), new Vector2(w + 1.2f, barH + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            CreateStaticBox("CrossShadowV", c + new Vector2(0.35f, -0.35f), new Vector2(barW + 1.2f, h + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            CreateTiledBox("CrossFloorH", hBar.center, hBar.size, floorSprite, floorCol, -40, false, house.transform);
            CreateTiledBox("CrossFloorTop", topCap.center, topCap.size, floorSprite, floorCol, -40, false, house.transform);
            CreateTiledBox("CrossFloorBot", botCap.center, botCap.size, floorSprite, floorCol, -40, false, house.transform);

            CreateStaticBox("CarpetBorder", c, new Vector2(barW * 0.64f + 0.26f, barH * 0.64f + 0.26f), carpetBorderCol, -39, false, house.transform);
            CreateTiledBox("Carpet", c, new Vector2(barW * 0.64f, barH * 0.64f), ProceduralAssetFactory.CarpetTileSprite, carpetCol, -38, false, house.transform);

            float wallThick = 0.55f;
            Color wallColor = woodFloor ? new Color(0.41f, 0.35f, 0.31f) : new Color(0.35f, 0.37f, 0.40f);
            Color cornerCol = Color.Lerp(wallColor, Color.black, 0.14f);
            const float doorW = 2.4f;
            const float winW = 2.0f;
            const float extHp = 440f;

            // 4 Arm tips
            CreateWallWithDoor(house.transform, new Vector2(c.x, c.y + hh), barW, wallThick, true, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallOrWindow(house.transform, new Vector2(c.x, c.y - hh), barW, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
            CreateWallWithDoor(house.transform, new Vector2(c.x - hw, c.y), barH, wallThick, false, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallOrWindow(house.transform, new Vector2(c.x + hw, c.y), barH, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);

            // 8 Recessed corner walls
            CreateWallSegment(house.transform, new Vector2(c.x - hw + armX * 0.5f, c.y + hbh), new Vector2(armX, wallThick), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x + hw - armX * 0.5f, c.y + hbh), new Vector2(armX, wallThick), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x - hw + armX * 0.5f, c.y - hbh), new Vector2(armX, wallThick), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x + hw - armX * 0.5f, c.y - hbh), new Vector2(armX, wallThick), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x - hbw, c.y + hh - armY * 0.5f), new Vector2(wallThick, armY), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x + hbw, c.y + hh - armY * 0.5f), new Vector2(wallThick, armY), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x - hbw, c.y - hh + armY * 0.5f), new Vector2(wallThick, armY), wallColor, extHp, WallStyle.Brick);
            CreateWallSegment(house.transform, new Vector2(c.x + hbw, c.y - hh + armY * 0.5f), new Vector2(wallThick, armY), wallColor, extHp, WallStyle.Brick);

            // 12 Corner caps
            SpawnCornerCap(house.transform, new Vector2(c.x - hbw, c.y + hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hbw, c.y + hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hbw, c.y - hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hbw, c.y - hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hw, c.y + hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hw, c.y + hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hw, c.y - hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hw, c.y - hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hbw, c.y + hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hbw, c.y + hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hbw, c.y - hbh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hbw, c.y - hbh), wallThick, cornerCol);

            // Interior central tactical pillar + wing furniture & chests
            Color intCol = new Color(0.47f, 0.44f, 0.41f);
            CreateWallSegment(house.transform, c, new Vector2(1.15f, 1.15f), intCol, 300f, WallStyle.Brick);

            SpawnFurniture(house.transform, new Vector2(c.x - hw + 1.85f, c.y + 1.25f), new Vector2(1.6f, 1.0f), new Color(0.48f, 0.31f, 0.16f), 90f);
            SpawnFurniture(house.transform, new Vector2(c.x + hw - 1.85f, c.y - 1.25f), new Vector2(1.6f, 1.0f), new Color(0.72f, 0.28f, 0.27f), 105f);
            SpawnChest(new Vector2(c.x + hw - 1.9f, c.y));
            if (highTierLoot || w * h > 140f)
                SpawnChest(new Vector2(c.x, c.y - hh + 1.8f));

            SpawnRandomLooseLoot(c + new Vector2(-2.1f, 0f), true);
            SpawnRandomLooseAmmo(c + new Vector2(2.1f, 0f));
            if (Random.value < 0.80f) SpawnRandomLooseHeal(c + new Vector2(0f, 1.8f));

            Waypoints.Add(c + new Vector2(-hw * 0.5f, 0f));
            Waypoints.Add(c + new Vector2(hw * 0.5f, 0f));
            Waypoints.Add(new Vector2(c.x, c.y + hh + 2.2f));
            Waypoints.Add(new Vector2(c.x - hw - 2.2f, c.y));
        }

        private void BuildOctagonHouse(Rect rect, int index, bool highTierLoot, bool addBounds)
        {
            GameObject house = new GameObject($"HouseOct_{index}");
            house.transform.SetParent(_mapRoot);
            Vector2 c = rect.center;
            float w = rect.width;
            float h = rect.height;
            float hw = w * 0.5f;
            float hh = h * 0.5f;

            float cham = Mathf.Clamp(Mathf.Min(w, h) * 0.27f, 2.2f, 3.6f);
            float cardW = w - 2f * cham;
            float cardH = h - 2f * cham;
            float diagFloorSide = cham * 1.41421356f;

            bool woodFloor = index % 2 == 0;
            Sprite floorSprite = woodFloor ? ProceduralAssetFactory.WoodPlankFloorTileSprite : ProceduralAssetFactory.StoneTileFloorSprite;
            Color floorCol = woodFloor ? new Color(0.63f, 0.48f, 0.32f) : new Color(0.65f, 0.65f, 0.61f);
            Color carpetBorderCol = woodFloor ? new Color(0.34f, 0.14f, 0.12f, 0.85f) : new Color(0.15f, 0.24f, 0.34f, 0.85f);
            Color carpetCol = woodFloor ? new Color(0.62f, 0.26f, 0.23f, 0.86f) : new Color(0.28f, 0.42f, 0.56f, 0.86f);

            RegisterHouseSubRect(new Rect(c.x - cardW * 0.5f, c.y - hh, cardW, h), addBounds);
            RegisterHouseSubRect(new Rect(c.x - hw, c.y - cardH * 0.5f, w, cardH), addBounds);
            RegisterHouseSubRect(new Rect(c.x - (hw - cham * 0.55f), c.y - (hh - cham * 0.55f), w - cham * 1.1f, h - cham * 1.1f), addBounds);

            // Octagonal Shadow
            CreateStaticBox("OctShadowV", c + new Vector2(0.35f, -0.35f), new Vector2(cardW + 1.2f, h + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            CreateStaticBox("OctShadowH", c + new Vector2(0.35f, -0.35f), new Vector2(w + 1.2f, cardH + 1.2f), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
            float shSide = (cham + 0.6f) * 1.41421356f;
            for (int q = 0; q < 4; q++)
            {
                float sx = (q == 0 || q == 3) ? 1f : -1f;
                float sy = (q == 0 || q == 1) ? 1f : -1f;
                Vector2 qPos = c + new Vector2(sx * (hw - cham), sy * (hh - cham));
                var sqSh = CreateStaticBox($"OctShadowD_{q}", qPos + new Vector2(0.35f, -0.35f), new Vector2(shSide, shSide), new Color(0f, 0f, 0f, 0.28f), -42, false, house.transform);
                sqSh.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            }

            // Octagonal Floor (exact union with zero overhang outside 45° walls)
            CreateTiledBox("OctFloorV", c, new Vector2(cardW, h), floorSprite, floorCol, -40, false, house.transform);
            CreateTiledBox("OctFloorH", c, new Vector2(w, cardH), floorSprite, floorCol, -40, false, house.transform);
            for (int q = 0; q < 4; q++)
            {
                float sx = (q == 0 || q == 3) ? 1f : -1f;
                float sy = (q == 0 || q == 1) ? 1f : -1f;
                Vector2 qPos = c + new Vector2(sx * (hw - cham), sy * (hh - cham));
                var sqFl = CreateTiledBox($"OctFloorD_{q}", qPos, new Vector2(diagFloorSide, diagFloorSide), floorSprite, floorCol, -40, false, house.transform);
                sqFl.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            }

            float capW = Mathf.Max(2.6f, cardW * 0.72f);
            float capH = Mathf.Max(2.6f, cardH * 0.72f);
            CreateStaticBox("CarpetBorder", c, new Vector2(capW + 0.26f, capH + 0.26f), carpetBorderCol, -39, false, house.transform);
            CreateTiledBox("Carpet", c, new Vector2(capW, capH), ProceduralAssetFactory.CarpetTileSprite, carpetCol, -38, false, house.transform);

            float wallThick = 0.55f;
            Color wallColor = woodFloor ? new Color(0.41f, 0.35f, 0.31f) : new Color(0.35f, 0.37f, 0.40f);
            Color cornerCol = Color.Lerp(wallColor, Color.black, 0.14f);
            const float doorW = 2.4f;
            const float winW = 2.0f;
            const float extHp = 440f;

            // 4 Cardinal walls
            CreateWallWithDoor(house.transform, new Vector2(c.x, c.y + hh), cardW, wallThick, true, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallOrWindow(house.transform, new Vector2(c.x, c.y - hh), cardW, wallThick, true, winW, wallColor, extHp, WallStyle.Brick);
            CreateWallWithDoor(house.transform, new Vector2(c.x - hw, c.y), cardH, wallThick, false, doorW, wallColor, extHp, addDoor: true, wallStyle: WallStyle.Brick);
            CreateWallOrWindow(house.transform, new Vector2(c.x + hw, c.y), cardH, wallThick, false, winW, wallColor, extHp, WallStyle.Brick);

            // 4 Diagonal 45-degree walls
            float diagWallLen = diagFloorSide + wallThick * 0.36f;
            var neWall = CreateWallSegment(house.transform, new Vector2(c.x + hw - cham * 0.5f, c.y + hh - cham * 0.5f), new Vector2(diagWallLen, wallThick), wallColor, extHp, WallStyle.Brick);
            neWall.transform.rotation = Quaternion.Euler(0f, 0f, -45f);
            var nwWall = CreateWallSegment(house.transform, new Vector2(c.x - hw + cham * 0.5f, c.y + hh - cham * 0.5f), new Vector2(diagWallLen, wallThick), wallColor, extHp, WallStyle.Brick);
            nwWall.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            var swWall = CreateWallSegment(house.transform, new Vector2(c.x - hw + cham * 0.5f, c.y - hh + cham * 0.5f), new Vector2(diagWallLen, wallThick), wallColor, extHp, WallStyle.Brick);
            swWall.transform.rotation = Quaternion.Euler(0f, 0f, -45f);
            var seWall = CreateWallSegment(house.transform, new Vector2(c.x + hw - cham * 0.5f, c.y - hh + cham * 0.5f), new Vector2(diagWallLen, wallThick), wallColor, extHp, WallStyle.Brick);
            seWall.transform.rotation = Quaternion.Euler(0f, 0f, 45f);

            // 8 Vertex corner caps
            SpawnCornerCap(house.transform, new Vector2(c.x - hw + cham, c.y + hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hw - cham, c.y + hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hw, c.y + hh - cham), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hw, c.y - hh + cham), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x + hw - cham, c.y - hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hw + cham, c.y - hh), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hw, c.y - hh + cham), wallThick, cornerCol);
            SpawnCornerCap(house.transform, new Vector2(c.x - hw, c.y + hh - cham), wallThick, cornerCol);

            // Interior off-center partition / cover pillar
            Color intCol = new Color(0.47f, 0.44f, 0.41f);
            float partX = (index % 2 == 0 ? 1f : -1f) * 1.4f;
            CreateWallSegment(house.transform, c + new Vector2(partX, 0f), new Vector2(0.42f, Mathf.Max(2.2f, cardH * 0.65f)), intCol, 300f, WallStyle.Interior);

            // Interior furniture & chests
            float safeX = hw - cham * 0.9f - 0.8f;
            float safeY = hh - cham * 0.9f - 0.8f;
            SpawnFurniture(house.transform, c + new Vector2(-safeX, safeY), new Vector2(1.5f, 1.1f), new Color(0.48f, 0.31f, 0.16f), 90f);
            SpawnFurniture(house.transform, c + new Vector2(safeX, -safeY), new Vector2(1.5f, 1.1f), new Color(0.72f, 0.28f, 0.27f), 105f);
            SpawnChest(c + new Vector2(-safeX, -safeY));
            if (highTierLoot || w * h > 145f)
                SpawnChest(c + new Vector2(safeX, safeY));

            SpawnRandomLooseLoot(c + new Vector2(0f, -1.6f), true);
            SpawnRandomLooseAmmo(c + new Vector2(1.8f, 1.2f));
            if (Random.value < 0.80f) SpawnRandomLooseHeal(c + new Vector2(-1.6f, 1.2f));

            Waypoints.Add(c + new Vector2(-cardW * 0.35f, 0f));
            Waypoints.Add(c + new Vector2(cardW * 0.35f, 0f));
            Waypoints.Add(new Vector2(c.x, c.y + hh + 2.2f));
            Waypoints.Add(new Vector2(c.x - hw - 2.2f, c.y));
        }

        private void BuildBunkerBuilding(Rect rect, int index, bool highTierLoot)
        {
            GameObject bunker = new GameObject($"Bunker_{index}");
            bunker.transform.SetParent(_mapRoot);
            Vector2 center = rect.center;
            float w = rect.width;
            float h = rect.height;

            // Riveted steel floor deck + industrial hazard stripe
            BuildingFloorRects.Add(rect);
            CreateStaticBox("BunkerShadow", center + new Vector2(0.45f, -0.45f), new Vector2(w + 1.4f, h + 1.4f), new Color(0f, 0f, 0f, 0.38f), -42, false, bunker.transform);
            CreateTiledBox("BunkerFloor", center, new Vector2(w, h), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.28f, 0.30f, 0.33f), -40, false, bunker.transform);
            CreateTiledBox("BunkerPlate", center, new Vector2(w * 0.56f, h * 0.56f), ProceduralAssetFactory.MetalGrateFloorSprite, new Color(0.21f, 0.23f, 0.26f), -39, false, bunker.transform);
            CreateTiledBox("BunkerStripe", center + new Vector2(0f, h * 0.25f), new Vector2(w * 0.50f, 0.38f), ProceduralAssetFactory.HazardStripeTileSprite, new Color(0.95f, 0.76f, 0.16f, 0.86f), -38, false, bunker.transform);

            float wallThick = 0.85f;
            Color wallColor = new Color(0.26f, 0.28f, 0.31f);
            float doorWidth = 2.4f;
            const float extWallHp = 780f;
            const float intWallHp = 480f;

            // Thick reinforced bunker walls with armored blast doors (no fragile windows)
            CreateWallWithDoor(bunker.transform, new Vector2(center.x, rect.yMax), w, wallThick, true, doorWidth, wallColor, extWallHp, addDoor: true, wallStyle: WallStyle.Bunker, isBunkerDoor: true);
            CreateWallWithDoor(bunker.transform, new Vector2(center.x, rect.yMin), w, wallThick, true, doorWidth, wallColor, extWallHp, addDoor: true, wallStyle: WallStyle.Bunker, isBunkerDoor: true);
            CreateWallSegment(bunker.transform, new Vector2(rect.xMin, center.y), new Vector2(wallThick, h), wallColor, extWallHp, WallStyle.Bunker);
            CreateWallSegment(bunker.transform, new Vector2(rect.xMax, center.y), new Vector2(wallThick, h), wallColor, extWallHp, WallStyle.Bunker);

            // Reinforced armored corner caps
            Color cornerCol = new Color(0.21f, 0.23f, 0.26f);
            Vector2 cornerSz = new Vector2(wallThick * 1.12f, wallThick * 1.12f);
            CreateTiledBox("BunkerCornerNW", new Vector2(rect.xMin, rect.yMax), cornerSz, ProceduralAssetFactory.BunkerWallTileSprite, cornerCol, 6, false, bunker.transform);
            CreateTiledBox("BunkerCornerNE", new Vector2(rect.xMax, rect.yMax), cornerSz, ProceduralAssetFactory.BunkerWallTileSprite, cornerCol, 6, false, bunker.transform);
            CreateTiledBox("BunkerCornerSW", new Vector2(rect.xMin, rect.yMin), cornerSz, ProceduralAssetFactory.BunkerWallTileSprite, cornerCol, 6, false, bunker.transform);
            CreateTiledBox("BunkerCornerSE", new Vector2(rect.xMax, rect.yMin), cornerSz, ProceduralAssetFactory.BunkerWallTileSprite, cornerCol, 6, false, bunker.transform);

            // Clean interior bulkhead layouts that ALWAYS keep North & South blast door entryways unobstructed
            Color intCol = new Color(0.33f, 0.36f, 0.39f);
            float innerW = w - wallThick;
            float innerH = h - wallThick;
            int layout = index % 3;
            if (layout == 0)
            {
                // Staggered S-Baffle: two opposite side-anchored horizontal bulkheads keeping N/S entrances wide open
                float baffleLen = Mathf.Max(2.2f, innerW * 0.39f);
                float offY = Mathf.Max(1.35f, innerH * 0.17f);
                CreateWallSegment(bunker.transform, new Vector2(rect.xMin + wallThick * 0.5f + baffleLen * 0.5f, center.y + offY), new Vector2(baffleLen, 0.52f), intCol, intWallHp, WallStyle.Bunker);
                CreateWallSegment(bunker.transform, new Vector2(rect.xMax - wallThick * 0.5f - baffleLen * 0.5f, center.y - offY), new Vector2(baffleLen, 0.52f), intCol, intWallHp, WallStyle.Bunker);
            }
            else if (layout == 1)
            {
                // Dual Side Bays: two vertical partial dividers flanking a wide central N-S corridor
                float bayWallLen = Mathf.Max(2.4f, innerH * 0.44f);
                float offsetX = Mathf.Max(2.15f, innerW * 0.24f);
                CreateWallSegment(bunker.transform, new Vector2(center.x - offsetX, center.y), new Vector2(0.52f, bayWallLen), intCol, intWallHp, WallStyle.Bunker);
                CreateWallSegment(bunker.transform, new Vector2(center.x + offsetX, center.y), new Vector2(0.52f, bayWallLen), intCol, intWallHp, WallStyle.Bunker);
            }
            else
            {
                // Winged Command Hall: horizontal bulkhead wings with a generous 3.4u central passage aligned with doors
                CreateWallWithDoor(bunker.transform, new Vector2(center.x, center.y), innerW, 0.52f, true, 3.4f, intCol, intWallHp, addDoor: false, wallStyle: WallStyle.Bunker);
            }

            // Military steel crates & console racks tucked cleanly into bunker corners
            SpawnFurniture(bunker.transform, new Vector2(rect.xMin + 1.85f, rect.yMax - 1.85f), new Vector2(1.9f, 1.15f), new Color(0.31f, 0.38f, 0.31f), 165f);
            SpawnFurniture(bunker.transform, new Vector2(rect.xMax - 1.85f, rect.yMin + 1.85f), new Vector2(1.9f, 1.15f), new Color(0.35f, 0.39f, 0.45f), 165f);

            // Guaranteed Bunker Chest + optional second high-tier chest in clear corner bays
            SpawnChest(new Vector2(rect.xMin + 2.0f, rect.yMin + 2.0f));
            if (highTierLoot || w * h > 115f)
                SpawnChest(new Vector2(rect.xMax - 2.0f, rect.yMax - 2.0f));

            SpawnRandomLooseLoot(center + new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(-1.2f, 1.2f)), true);
            SpawnRandomLooseAmmo(center + new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(-1.2f, 1.2f)));
            SpawnRandomLooseHeal(center + new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(-1.2f, 1.2f)));

            Waypoints.Add(center + new Vector2(-w * 0.28f, 0));
            Waypoints.Add(center + new Vector2(w * 0.28f, 0));
            Waypoints.Add(new Vector2(center.x, rect.yMax + 2.2f));
            Waypoints.Add(new Vector2(center.x, rect.yMin - 2.2f));
        }

        private void CreateWallWithDoor(Transform parent, Vector2 center, float length, float thickness, bool horizontal, float doorWidth, Color color, float wallHp = 0f, bool addDoor = false, WallStyle wallStyle = WallStyle.Brick, bool isBunkerDoor = false)
        {
            float segLen = (length - doorWidth) * 0.5f;
            if (segLen <= 0.3f) return;

            if (horizontal)
            {
                float offset = (segLen + doorWidth) * 0.5f;
                CreateWallSegment(parent, center + new Vector2(-offset, 0), new Vector2(segLen, thickness), color, wallHp, wallStyle);
                CreateWallSegment(parent, center + new Vector2(offset, 0), new Vector2(segLen, thickness), color, wallHp, wallStyle);
            }
            else
            {
                float offset = (segLen + doorWidth) * 0.5f;
                CreateWallSegment(parent, center + new Vector2(0, -offset), new Vector2(thickness, segLen), color, wallHp, wallStyle);
                CreateWallSegment(parent, center + new Vector2(0, offset), new Vector2(thickness, segLen), color, wallHp, wallStyle);
            }

            if (addDoor)
                SpawnDoor(parent, center, doorWidth, horizontal, isBunkerDoor);
        }

        // Wall with a doorway gap placed at an arbitrary offset along the wall (not necessarily centered)
        private void CreateWallWithGap(Transform parent, Vector2 center, float length, float thickness, bool horizontal, float gapOffset, float gapWidth, Color color, float hp, WallStyle wallStyle = WallStyle.Interior)
        {
            float half = length * 0.5f;
            float maxOff = Mathf.Max(0f, half - gapWidth * 0.5f - 0.6f);
            gapOffset = Mathf.Clamp(gapOffset, -maxOff, maxOff);
            float gA = gapOffset - gapWidth * 0.5f;
            float gB = gapOffset + gapWidth * 0.5f;

            float len1 = gA + half;
            float len2 = half - gB;
            if (len1 > 0.3f)
            {
                float mid = (-half + gA) * 0.5f;
                CreateWallSegment(parent, center + (horizontal ? new Vector2(mid, 0f) : new Vector2(0f, mid)), horizontal ? new Vector2(len1, thickness) : new Vector2(thickness, len1), color, hp, wallStyle);
            }
            if (len2 > 0.3f)
            {
                float mid = (gB + half) * 0.5f;
                CreateWallSegment(parent, center + (horizontal ? new Vector2(mid, 0f) : new Vector2(0f, mid)), horizontal ? new Vector2(len2, thickness) : new Vector2(thickness, len2), color, hp, wallStyle);
            }
        }

        private void BuildHouseInterior(Transform parent, Rect rect, float wallThick, float hp)
        {
            Vector2 c = rect.center;
            float w = rect.width;
            float h = rect.height;
            Color col = new Color(0.47f, 0.44f, 0.41f);
            const float th = 0.42f;
            const float gap = 2.2f;
            bool alongX = w >= h;
            float sgn = Random.value < 0.5f ? -1f : 1f;
            int layout = Random.Range(0, 4);

            // Partition placed at fraction t of the long axis, with its doorway offset by gapFrac of the short axis
            void Part(float t, float gapFrac)
            {
                if (alongX)
                    CreateWallWithGap(parent, new Vector2(c.x + t * w, c.y), h - wallThick, th, false, gapFrac * h, gap, col, hp, WallStyle.Interior);
                else
                    CreateWallWithGap(parent, new Vector2(c.x, c.y + t * h), w - wallThick, th, true, gapFrac * w, gap, col, hp, WallStyle.Interior);
            }

            switch (layout)
            {
                case 0: // Two rooms, off-center doorway
                    Part(0.20f * sgn, Random.Range(-0.2f, 0.2f));
                    break;

                case 1: // Three rooms with zigzag doorways
                    Part(-0.21f, 0.20f * sgn);
                    Part(0.21f, -0.20f * sgn);
                    break;

                case 2: // T-split: one partition plus a perpendicular wall inside the larger room
                {
                    float t = 0.21f * sgn;
                    Part(t, Random.Range(-0.18f, 0.18f));
                    float s2 = Random.value < 0.5f ? -1f : 1f;
                    if (alongX)
                    {
                        float x0 = c.x + t * w;
                        float far = t < 0f ? rect.xMax - wallThick * 0.5f : rect.xMin + wallThick * 0.5f;
                        float len = Mathf.Abs(far - x0) - th;
                        if (len > 3f)
                            CreateWallWithGap(parent, new Vector2((x0 + far) * 0.5f, c.y + s2 * 0.24f * h), len, th, true, Random.Range(-0.15f, 0.15f) * len, gap, col, hp, WallStyle.Interior);
                    }
                    else
                    {
                        float y0 = c.y + t * h;
                        float far = t < 0f ? rect.yMax - wallThick * 0.5f : rect.yMin + wallThick * 0.5f;
                        float len = Mathf.Abs(far - y0) - th;
                        if (len > 3f)
                            CreateWallWithGap(parent, new Vector2(c.x + s2 * 0.24f * w, (y0 + far) * 0.5f), len, th, false, Random.Range(-0.15f, 0.15f) * len, gap, col, hp, WallStyle.Interior);
                    }
                    break;
                }

                default: // Open plan with serpentine stub walls and a central pillar
                {
                    if (alongX)
                    {
                        float len = h * 0.38f;
                        CreateWallSegment(parent, new Vector2(c.x - 0.22f * w, rect.yMax - wallThick * 0.5f - len * 0.5f), new Vector2(th, len), col, hp, WallStyle.Interior);
                        CreateWallSegment(parent, new Vector2(c.x + 0.22f * w, rect.yMin + wallThick * 0.5f + len * 0.5f), new Vector2(th, len), col, hp, WallStyle.Interior);
                    }
                    else
                    {
                        float len = w * 0.38f;
                        CreateWallSegment(parent, new Vector2(rect.xMin + wallThick * 0.5f + len * 0.5f, c.y - 0.22f * h), new Vector2(len, th), col, hp, WallStyle.Interior);
                        CreateWallSegment(parent, new Vector2(rect.xMax - wallThick * 0.5f - len * 0.5f, c.y + 0.22f * h), new Vector2(len, th), col, hp, WallStyle.Interior);
                    }
                    CreateWallSegment(parent, c + new Vector2(sgn * 0.6f, 0f), new Vector2(1.1f, 1.1f), col, hp, WallStyle.Brick);
                    break;
                }
            }
        }

        private void CreateWallWithWindow(Transform parent, Vector2 center, float length, float thickness, bool horizontal, float winWidth, Color color, float wallHp, WallStyle wallStyle = WallStyle.Brick)
        {
            float segLen = (length - winWidth) * 0.5f;
            if (segLen <= 0.3f)
            {
                CreateWallSegment(parent, center, horizontal ? new Vector2(length, thickness) : new Vector2(thickness, length), color, wallHp, wallStyle);
                return;
            }

            if (horizontal)
            {
                float offset = (segLen + winWidth) * 0.5f;
                CreateWallSegment(parent, center + new Vector2(-offset, 0), new Vector2(segLen, thickness), color, wallHp, wallStyle);
                CreateWallSegment(parent, center + new Vector2(offset, 0), new Vector2(segLen, thickness), color, wallHp, wallStyle);
                SpawnGlassWindow(parent, center, new Vector2(winWidth, thickness * 0.54f));
            }
            else
            {
                float offset = (segLen + winWidth) * 0.5f;
                CreateWallSegment(parent, center + new Vector2(0, -offset), new Vector2(thickness, segLen), color, wallHp, wallStyle);
                CreateWallSegment(parent, center + new Vector2(0, offset), new Vector2(thickness, segLen), color, wallHp, wallStyle);
                SpawnGlassWindow(parent, center, new Vector2(thickness * 0.54f, winWidth));
            }
        }

        private void SpawnGlassWindow(Transform parent, Vector2 pos, Vector2 size)
        {
            bool horiz = size.x >= size.y;
            GameObject win = new GameObject("WindowGlass");
            win.transform.SetParent(parent != null ? parent : _mapRoot);
            win.transform.position = pos;
            win.transform.localScale = Vector3.one;
            win.tag = "Obstacle";
            win.layer = GameLayers.RockLayer; // Fog of War sees straight through intact glass windows!

            var sr = win.AddComponent<SpriteRenderer>();
            sr.sprite = horiz ? ProceduralAssetFactory.WindowGlassSprite : ProceduralAssetFactory.WindowGlassVertSprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = new Color(0.64f, 0.90f, 1.0f, 0.88f);
            sr.sortingOrder = 4;

            var col = win.AddComponent<BoxCollider2D>();
            col.size = size;

            var dp = win.AddComponent<DestructibleProp>();
            dp.Init(35f, sr, blocksLos: false, isGlass: true);

            // Crisp dark window frame mullion across the glass
            CreateStaticBox("WinFrame", pos, horiz ? new Vector2(0.14f, size.y * 1.28f) : new Vector2(size.x * 1.28f, 0.14f), new Color(0.18f, 0.19f, 0.22f), 5, false, parent);
        }

        private void SpawnDoor(Transform parent, Vector2 center, float width, bool horizontal, bool isBunkerDoor = false)
        {
            GameObject doorRoot = new GameObject("Door");
            doorRoot.transform.SetParent(parent);
            doorRoot.transform.position = center;

            var trig = doorRoot.AddComponent<CircleCollider2D>();
            trig.isTrigger = true;
            trig.radius = 1.45f;

            // Doorframe posts so doorways pop visually
            Color frameCol = isBunkerDoor ? new Color(0.16f, 0.18f, 0.22f) : new Color(0.22f, 0.16f, 0.11f);
            Vector2 postOffset = horizontal ? new Vector2(width * 0.5f, 0f) : new Vector2(0f, width * 0.5f);
            Vector2 postSize = horizontal ? new Vector2(0.20f, 0.68f) : new Vector2(0.68f, 0.20f);
            CreateStaticBox("DoorPostA", center - postOffset, postSize, frameCol, 6, false, doorRoot.transform);
            CreateStaticBox("DoorPostB", center + postOffset, postSize, frameCol, 6, false, doorRoot.transform);

            GameObject hinge = new GameObject("DoorHinge");
            hinge.transform.SetParent(doorRoot.transform);
            hinge.transform.localPosition = horizontal ? new Vector3(-width * 0.48f, 0f, 0f) : new Vector3(0f, -width * 0.48f, 0f);

            Vector2 panelSize = horizontal ? new Vector2(width * 0.94f, 0.26f) : new Vector2(0.26f, width * 0.94f);
            GameObject panel = new GameObject("DoorPanel");
            panel.transform.SetParent(hinge.transform);
            panel.transform.localPosition = horizontal ? new Vector3(width * 0.48f, 0f, 0f) : new Vector3(0f, width * 0.48f, 0f);
            panel.transform.localScale = Vector3.one;
            panel.tag = "Obstacle";

            var sr = panel.AddComponent<SpriteRenderer>();
            sr.sprite = isBunkerDoor
                ? (horizontal ? ProceduralAssetFactory.BunkerDoorPanelSprite : ProceduralAssetFactory.BunkerDoorPanelVertSprite)
                : (horizontal ? ProceduralAssetFactory.WoodDoorPanelSprite : ProceduralAssetFactory.WoodDoorPanelVertSprite);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = panelSize;
            sr.color = isBunkerDoor ? new Color(0.46f, 0.51f, 0.58f) : new Color(0.66f, 0.43f, 0.23f);
            sr.sortingOrder = 6;

            // Brass / steel door handle
            GameObject handle = new GameObject("DoorHandle");
            handle.transform.SetParent(panel.transform);
            handle.transform.localPosition = horizontal
                ? new Vector3(panelSize.x * 0.34f, 0.09f, 0f)
                : new Vector3(0.09f, panelSize.y * 0.34f, 0f);
            handle.transform.localScale = horizontal ? new Vector3(0.28f, 0.11f, 1f) : new Vector3(0.11f, 0.28f, 1f);
            var hSr = handle.AddComponent<SpriteRenderer>();
            hSr.sprite = ProceduralAssetFactory.SquareSprite;
            hSr.color = isBunkerDoor ? new Color(0.84f, 0.90f, 0.96f) : new Color(0.95f, 0.80f, 0.32f);
            hSr.sortingOrder = 7;

            // Floating [E] badge on closed doors
            GameObject badge = new GameObject("DoorEBadge");
            badge.transform.SetParent(doorRoot.transform);
            badge.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var tm = badge.AddComponent<TextMesh>();
            tm.text = "[E]";
            tm.characterSize = 0.085f;
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.90f, 0.38f, 0.92f);
            var mr = badge.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 14;

            var solidCol = panel.AddComponent<BoxCollider2D>();
            solidCol.size = panelSize;
            var dp = panel.AddComponent<DestructibleProp>();
            dp.Init(isBunkerDoor ? 190f : 130f, sr, true, breachable: true);

            var hd = doorRoot.AddComponent<HouseDoor>();
            hd.Init(hinge.transform, solidCol, badge);
        }

        private GameObject CreateWallSegment(Transform parent, Vector2 pos, Vector2 size, Color color, float destructibleHp = 0f, WallStyle wallStyle = WallStyle.Brick)
        {
            bool vertical = size.y > size.x * 1.1f;
            Sprite wallSprite = wallStyle switch
            {
                WallStyle.Interior => vertical ? ProceduralAssetFactory.InteriorWallTileVertSprite : ProceduralAssetFactory.InteriorWallTileSprite,
                WallStyle.Bunker => vertical ? ProceduralAssetFactory.BunkerWallTileVertSprite : ProceduralAssetFactory.BunkerWallTileSprite,
                _ => vertical ? ProceduralAssetFactory.BrickWallTileVertSprite : ProceduralAssetFactory.BrickWallTileSprite
            };

            GameObject wall = CreateTiledBox("Wall", pos, size, wallSprite, color, 5, true, parent);
            wall.tag = "Wall";
            if (destructibleHp > 0f)
            {
                var dp = wall.AddComponent<DestructibleProp>();
                dp.Init(destructibleHp, wall.GetComponent<SpriteRenderer>(), true, breachable: true);
            }
            return wall;
        }

        private void SpawnFurniture(Transform parent, Vector2 pos, Vector2 size, Color color, float hp)
        {
            GameObject prop = CreateTiledBox("Furniture", pos, size, ProceduralAssetFactory.FurnitureCrateTileSprite, color, -5, true, parent);
            prop.tag = "Obstacle";
            var dp = prop.AddComponent<DestructibleProp>();
            dp.Init(hp, prop.GetComponent<SpriteRenderer>(), true);
        }

        private void SpawnExplosiveBarrel(Transform parent, Vector2 pos)
        {
            GameObject barrel = new GameObject("ExplosiveBarrel");
            barrel.transform.SetParent(parent);
            barrel.transform.position = pos;
            barrel.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            barrel.tag = "Obstacle";

            var sr = barrel.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleSprite;
            sr.color = new Color(0.86f, 0.22f, 0.16f);
            sr.sortingOrder = 4;

            GameObject ring = new GameObject("BarrelStripe");
            ring.transform.SetParent(barrel.transform, false);
            ring.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            rsr.color = new Color(0.98f, 0.80f, 0.20f);
            rsr.sortingOrder = 5;

            var col = barrel.AddComponent<CircleCollider2D>();
            col.radius = 0.52f;

            var dp = barrel.AddComponent<DestructibleProp>();
            dp.Init(55f, sr, blocksLos: false, isGlass: false, breachable: false, explosiveBarrel: true);
        }

        private void SpawnStealthBush(Vector2 pos, BiomeType biome)
        {
            GameObject bush = new GameObject("StealthBush");
            bush.transform.SetParent(_mapRoot);
            bush.transform.position = pos;
            float scale = Random.Range(2.2f, 3.0f);
            bush.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = bush.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleSprite;
            sr.color = (biome == BiomeType.MushroomHollow || biome == BiomeType.BioluminescentReef)
                ? new Color(0.18f, 0.42f, 0.44f, 0.90f)
                : (biome == BiomeType.ToxicMire
                    ? new Color(0.24f, 0.46f, 0.16f, 0.90f)
                    : new Color(0.16f, 0.40f, 0.20f, 0.90f));
            sr.sortingOrder = 14;

            GameObject inner = new GameObject("BushHighlight");
            inner.transform.SetParent(bush.transform, false);
            inner.transform.localScale = new Vector3(0.66f, 0.66f, 1f);
            var isr = inner.AddComponent<SpriteRenderer>();
            isr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            isr.color = (biome == BiomeType.MushroomHollow || biome == BiomeType.BioluminescentReef)
                ? new Color(0.32f, 0.68f, 0.66f, 0.55f)
                : (biome == BiomeType.ToxicMire
                    ? new Color(0.46f, 0.82f, 0.24f, 0.55f)
                    : new Color(0.30f, 0.64f, 0.30f, 0.55f));
            isr.sortingOrder = 15;

            var col = bush.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;

            bush.AddComponent<StealthBush>().Init(sr);
        }

        private void CreateRocks()
        {
            int created = 0;
            int tries = 0;
            while (created < rockCount && tries < rockCount * 12)
            {
                tries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 6f, HalfSize - 6f), Random.Range(-HalfSize + 6f, HalfSize - 6f));
                if (!IsInsidePlayableMap(pos, 10f) || IsInsideAnyHouse(pos, 2.6f) || IsNearAnyRoad(pos, 3.6f)) continue;

                GameObject rock = new GameObject("Rock");
                rock.transform.SetParent(_mapRoot);
                rock.transform.position = pos;
                float scale = Random.Range(0.95f, 1.75f);
                rock.transform.localScale = new Vector3(scale, scale, 1f);
                rock.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                rock.tag = "Wall";
                rock.layer = GameLayers.RockLayer;

                BiomeType biome = GetBiomeAt(pos);
                var sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralAssetFactory.RockSprite;
                sr.color = biome switch
                {
                    BiomeType.CrystalGrotto => Random.value < 0.45f ? new Color(0.42f, 0.80f, 1.0f) : new Color(0.74f, 0.52f, 0.96f),
                    BiomeType.AshBasalt => new Color(0.42f, 0.38f, 0.40f),
                    BiomeType.MushroomHollow => new Color(0.56f, 0.84f, 0.78f),
                    BiomeType.SandstoneRuin => new Color(0.92f, 0.80f, 0.56f),
                    BiomeType.FrostTundra => new Color(0.70f, 0.88f, 0.98f),
                    BiomeType.ToxicMire => new Color(0.58f, 0.76f, 0.42f),
                    BiomeType.ObsidianRift => new Color(0.48f, 0.36f, 0.66f),
                    BiomeType.AmberSteppe => new Color(0.90f, 0.68f, 0.38f),
                    BiomeType.BioluminescentReef => new Color(0.44f, 0.84f, 0.88f),
                    _ => new Color(0.86f, 0.92f, 0.84f)
                };
                sr.sortingOrder = 2;

                GameObject rockShadow = new GameObject("RockShadow");
                rockShadow.transform.SetParent(_mapRoot);
                rockShadow.transform.position = pos + new Vector2(0.18f, -0.18f) * scale;
                rockShadow.transform.localScale = new Vector3(2.3f * scale, 2.3f * scale, 1f);
                var rsh = rockShadow.AddComponent<SpriteRenderer>();
                rsh.sprite = ProceduralAssetFactory.SoftGlowSprite;
                rsh.color = new Color(0f, 0f, 0f, 0.34f);
                rsh.sortingOrder = 0;

                var col = rock.AddComponent<CircleCollider2D>();
                col.radius = 0.95f;
                var rdp = rock.AddComponent<DestructibleProp>();
                rdp.Init(Mathf.Round(250f * scale), sr, blocksLos: false, breachable: true, linkedCleanupObj: rockShadow, accentVfxColor: sr.color);
                created++;
            }
        }

        private void CreateTrees()
        {
            int tries = 0;
            while (TreePositions.Count < treeCount && tries < treeCount * 12)
            {
                tries++;
                Vector2 pos = new Vector2(Random.Range(-HalfSize + 5f, HalfSize - 5f), Random.Range(-HalfSize + 5f, HalfSize - 5f));
                if (!IsInsidePlayableMap(pos, 10f) || IsInsideAnyHouse(pos, 3.2f) || IsInsideSettlementPlaza(pos) || IsNearAnyRoad(pos, 3.8f)) continue;

                BiomeType biome = GetBiomeAt(pos);
                // Natural density variation per biome (barren & crystalline biomes have fewer trees)
                if ((biome == BiomeType.AshBasalt || biome == BiomeType.CrystalGrotto || biome == BiomeType.ObsidianRift || biome == BiomeType.FrostTundra) && Random.value < 0.45f)
                    continue;

                int variant = biome switch
                {
                    BiomeType.MossCavern => Random.value < 0.35f ? 1 : (Random.value < 0.35f ? 3 : 0),
                    BiomeType.MushroomHollow => Random.value < 0.55f ? 2 : 0,
                    BiomeType.SandstoneRuin or BiomeType.AmberSteppe => 3,
                    BiomeType.FrostTundra => 1,
                    BiomeType.ToxicMire => Random.value < 0.50f ? 2 : 0,
                    _ => Random.value < 0.5f ? 1 : 0
                };
                SpawnTree(pos, variant, biome);
            }

            // Scatter Stealth Bushes in vegetated biomes
            int bushCount = 0;
            int bushTries = 0;
            while (bushCount < 42 && bushTries < 320)
            {
                bushTries++;
                Vector2 bpos = new Vector2(Random.Range(-HalfSize + 8f, HalfSize - 8f), Random.Range(-HalfSize + 8f, HalfSize - 8f));
                if (!IsInsidePlayableMap(bpos, 10f) || IsInsideAnyHouse(bpos, 2.8f) || IsInsideSettlementPlaza(bpos) || IsNearAnyRoad(bpos, 3.0f)) continue;
                BiomeType bBiome = GetBiomeAt(bpos);
                bool lushBiome = bBiome == BiomeType.MossCavern || bBiome == BiomeType.MushroomHollow || bBiome == BiomeType.ToxicMire || bBiome == BiomeType.BioluminescentReef;
                if (!lushBiome && Random.value < 0.75f) continue;
                SpawnStealthBush(bpos, bBiome);
                bushCount++;
            }
        }

        private void SpawnTree(Vector2 pos, int variant, BiomeType biome = BiomeType.MossCavern)
        {
            TreePositions.Add(pos);

            GameObject tree = new GameObject($"Tree_v{variant}");
            tree.transform.SetParent(_mapRoot);
            tree.transform.position = pos;
            tree.tag = "Wall";

            float trunkScale = variant == 1 ? Random.Range(0.75f, 1.0f) : Random.Range(0.80f, 1.15f);
            var trunkSr = tree.AddComponent<SpriteRenderer>();
            trunkSr.sprite = ProceduralAssetFactory.TreeTrunkSprite;
            trunkSr.color = variant == 3
                ? new Color(0.82f, 0.80f, 0.76f) // Birch pale bark
                : (variant == 1 ? new Color(0.28f, 0.18f, 0.11f) : new Color(0.38f, 0.25f, 0.14f));
            trunkSr.sortingOrder = 1;
            tree.transform.localScale = new Vector3(trunkScale, trunkScale, 1f);

            var col = tree.AddComponent<CircleCollider2D>();
            col.radius = 0.46f;

            // Overhead Canopy (non-colliding, fades when player is under it)
            GameObject canopy = new GameObject("Canopy");
            canopy.transform.SetParent(tree.transform);
            canopy.transform.localPosition = Vector3.zero;
            float cScale = Random.Range(0.95f, 1.55f);
            canopy.transform.localScale = new Vector3(cScale, cScale, 1f);
            canopy.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            var cSr = canopy.AddComponent<SpriteRenderer>();
            cSr.sprite = ProceduralAssetFactory.GetTreeCanopySprite(variant);
            float tintVar = Random.Range(0.88f, 1.12f);
            Color biomeCanopyTint = biome switch
            {
                BiomeType.CrystalGrotto => new Color(0.58f, 0.78f, 1.0f),
                BiomeType.AshBasalt => new Color(0.56f, 0.48f, 0.46f),
                BiomeType.MushroomHollow => new Color(0.46f, 0.96f, 0.86f),
                BiomeType.SandstoneRuin => new Color(0.95f, 0.84f, 0.52f),
                BiomeType.FrostTundra => new Color(0.74f, 0.92f, 1.0f),
                BiomeType.ToxicMire => new Color(0.64f, 0.96f, 0.42f),
                BiomeType.ObsidianRift => new Color(0.68f, 0.46f, 0.94f),
                BiomeType.AmberSteppe => new Color(1.0f, 0.76f, 0.40f),
                BiomeType.BioluminescentReef => new Color(0.40f, 0.94f, 0.96f),
                _ => Color.white
            };
            cSr.color = new Color(biomeCanopyTint.r * tintVar, biomeCanopyTint.g * tintVar, biomeCanopyTint.b * tintVar, 1f);
            cSr.sortingOrder = 30;

            GameObject treeShadow = new GameObject("TreeShadow");
            treeShadow.transform.SetParent(_mapRoot);
            treeShadow.transform.position = pos + new Vector2(0.32f, -0.32f);
            treeShadow.transform.localScale = new Vector3(3.6f * cScale, 3.6f * cScale, 1f);
            var tsh = treeShadow.AddComponent<SpriteRenderer>();
            tsh.sprite = ProceduralAssetFactory.SoftGlowSprite;
            tsh.color = new Color(0f, 0f, 0f, 0.28f);
            tsh.sortingOrder = -1;

            var tdp = tree.AddComponent<DestructibleProp>();
            tdp.Init(Mathf.Round(105f * trunkScale), trunkSr, blocksLos: false, breachable: true, linkedCleanupObj: treeShadow, visualShakeTarget: canopy.transform, accentVfxColor: cSr.color);

            _treeCanopies.Add(new TreeCanopyEntry
            {
                pos = pos,
                sr = cSr,
                alpha = 1f
            });
        }

        private void CreateExtraChestsAndLooseLoot()
        {
            if (!disableChests)
            {
                for (int i = 0; i < extraWildChests; i++)
                {
                    Vector2 pos = FindClearPoint(2.0f);
                    SpawnChest(pos);
                }
            }
            else if (!disableWeaponLoot)
            {
                // Guarantee every standard weapon is represented at least once on the FFA map floor, plus rare Relic chance
                var allWeapons = WeaponDatabase.Instance.weapons;
                int ffaStartRelicsSpawned = 0;
                for (int i = 0; i < allWeapons.Count; i++)
                {
                    var w = allWeapons[i];
                    if (w == null || w.id == "melee_knife" || !ItemCustomizationSystem.IsWeaponEnabled(w.id)) continue;
                    ItemRarity rar;
                    if (w.isRelic)
                    {
                        if (ffaStartRelicsSpawned >= 1 ||
                            !ItemCustomizationSystem.IsRarityEnabled(ItemRarity.Relic) ||
                            WeaponDatabase.Instance.IsRelicWeaponInMatch(w.id) ||
                            Random.value > 0.06f)
                            continue;
                        rar = ItemRarity.Relic;
                        ffaStartRelicsSpawned++;
                    }
                    else
                    {
                        rar = WeaponDatabase.RollRarity(Random.value < 0.45f, allowRelic: false);
                    }
                    Vector2 pos = FindClearPoint(1.0f);
                    int amt = w.maxStackCount > 1 ? Random.Range(1, w.maxStackCount + 1) : w.magazineSize;
                    PickupItem.SpawnWeapon(pos, w, rar, amt);
                }
            }

            for (int i = 0; i < looseLootCount; i++)
            {
                Vector2 pos = FindClearPoint(1.2f);
                float roll = Random.value;
                float weaponChance = disableChests ? 0.68f : 0.44f;
                float healEnd = disableChests ? 0.90f : 0.84f;
                if (roll < weaponChance)
                    SpawnRandomLooseLoot(pos, disableChests);
                else if (roll < healEnd)
                    SpawnRandomLooseHeal(pos);
                else
                    SpawnRandomLooseAmmo(pos);
            }
        }

        private void SpawnRandomAmmo(Vector2 pos)
        {
            AmmoType[] types = { AmmoType.Light, AmmoType.Medium, AmmoType.Heavy, AmmoType.Shells, AmmoType.Explosive };
            AmmoType chosen = types[Random.Range(0, types.Length)];
            int amount = chosen switch
            {
                AmmoType.Light => 24,
                AmmoType.Medium => 20,
                AmmoType.Heavy => 8,
                AmmoType.Shells => 8,
                AmmoType.Explosive => 2,
                _ => 15
            };
            PickupItem.SpawnAmmo(pos, chosen, amount);
        }

        private void SpawnRandomLooseAmmo(Vector2 pos) => SpawnRandomAmmo(pos);

        public WeaponUpgradeStation SpawnUpgradeStation(Vector2 pos, Transform parent = null)
        {
            if (disableWeaponLoot) return null;
            GameObject go = new GameObject("WeaponUpgradeStation");
            go.transform.SetParent(parent != null ? parent : _mapRoot);
            go.transform.position = pos;
            var st = go.AddComponent<WeaponUpgradeStation>();
            st.Initialize();
            return st;
        }

        private void BuildNavigationWaypoints()
        {
            for (int i = 0; i < 85; i++)
            {
                Waypoints.Add(FindClearPoint(1.5f));
            }
        }

        public Vector2 FindClearPoint(float checkRadius)
        {
            float halfW = (tdmTeamCount == 2 || tdmTeamCount == 4) ? _tdmHalfW : HalfSize;
            float halfH = (tdmTeamCount == 2 || tdmTeamCount == 4) ? _tdmHalfH : HalfSize;
            float marginW = Mathf.Min(10f, halfW * 0.14f);
            float marginH = Mathf.Min(10f, halfH * 0.14f);
            for (int i = 0; i < 100; i++)
            {
                Vector2 pos = new Vector2(Random.Range(-halfW + marginW, halfW - marginW), Random.Range(-halfH + marginH, halfH - marginH));
                if (!IsInsidePlayableMap(pos, 2.5f)) continue;
                if (Physics2D.OverlapCircle(pos, checkRadius) == null)
                    return pos;
            }
            return Vector2.zero;
        }

        public List<Vector2> GenerateBalancedSpawnPoints(int count)
        {
            List<Vector2> spawns = new List<Vector2>(count);
            float margin = denseFfaLayout ? 9f : 14f;
            float usable = Mathf.Max(40f, (HalfSize - margin) * 2f);

            // Stratified jittered grid guarantees even map-wide spread instead of random clustering
            int cols = Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(1, count)));
            int rows = Mathf.CeilToInt(count / (float)cols);
            float cellW = usable / cols;
            float cellH = usable / rows;

            List<Vector2> cells = new List<Vector2>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float cx = -HalfSize + margin + (c + 0.5f) * cellW;
                    float cy = -HalfSize + margin + (r + 0.5f) * cellH;
                    cells.Add(new Vector2(cx, cy));
                }
            }
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            float minSpacing = denseFfaLayout
                ? Mathf.Clamp(Mathf.Sqrt((usable * usable) / Mathf.Max(1, count)) * 0.65f, 12f, 36f)
                : Mathf.Clamp(Mathf.Sqrt((usable * usable) / Mathf.Max(1, count)) * 0.72f, 24f, 65f);

            // Pass 1: pick one clear point per shuffled grid cell respecting minSpacing
            for (int i = 0; i < cells.Count && spawns.Count < count; i++)
            {
                Vector2 cellCenter = cells[i];
                for (int t = 0; t < 12; t++)
                {
                    Vector2 candidate = cellCenter + new Vector2(
                        Random.Range(-cellW * 0.36f, cellW * 0.36f),
                        Random.Range(-cellH * 0.36f, cellH * 0.36f));
                    candidate.x = Mathf.Clamp(candidate.x, -HalfSize + margin, HalfSize - margin);
                    candidate.y = Mathf.Clamp(candidate.y, -HalfSize + margin, HalfSize - margin);

                    if (!IsInsidePlayableMap(candidate, 10f)) continue;
                    if (Physics2D.OverlapCircle(candidate, 1.35f) != null) continue;
                    if (!IsTooCloseToSpawns(spawns, candidate, minSpacing))
                    {
                        spawns.Add(candidate);
                        break;
                    }
                }
            }

            // Pass 2: fallback with relaxed spacing if any cells were blocked by buildings/rocks
            int attempts = 0;
            while (spawns.Count < count && attempts < count * 85)
            {
                attempts++;
                Vector2 candidate = new Vector2(
                    Random.Range(-HalfSize + margin, HalfSize - margin),
                    Random.Range(-HalfSize + margin, HalfSize - margin));
                if (!IsInsidePlayableMap(candidate, 10f)) continue;
                if (Physics2D.OverlapCircle(candidate, 1.35f) != null) continue;
                float curMin = attempts > count * 45 ? minSpacing * 0.55f : minSpacing * 0.8f;
                if (!IsTooCloseToSpawns(spawns, candidate, curMin))
                    spawns.Add(candidate);
            }

            while (spawns.Count < count)
                spawns.Add(FindClearPoint(1.1f));

            return spawns;
        }

        private static bool IsTooCloseToSpawns(List<Vector2> spawns, Vector2 candidate, float minDist)
        {
            float minSq = minDist * minDist;
            for (int i = 0; i < spawns.Count; i++)
            {
                if ((spawns[i] - candidate).sqrMagnitude < minSq) return true;
            }
            return false;
        }

        private bool IsInsideAnyHouse(Vector2 pos, float padding)
        {
            foreach (var r in HouseBounds)
            {
                Rect expanded = new Rect(r.x - padding, r.y - padding, r.width + padding * 2f, r.height + padding * 2f);
                if (expanded.Contains(pos)) return true;
            }
            return false;
        }

        private bool IsInsideSettlementPlaza(Vector2 pos)
        {
            foreach (var p in Pois)
            {
                if ((p.type == PoiType.City || p.type == PoiType.Metropolis || p.type == PoiType.Village || p.type == PoiType.Campsite) &&
                    Vector2.Distance(pos, p.center) < p.radius * 0.85f)
                    return true;
            }
            return false;
        }

        private bool IsNearAnyRoad(Vector2 pos, float clearance)
        {
            foreach (var seg in RoadSegments)
            {
                float d = DistanceToSegment(pos, seg.a, seg.b);
                if (d < seg.width * 0.5f + clearance) return true;
            }
            return false;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }

        private void SpawnChest(Vector2 pos)
        {
            if (disableChests)
            {
                if (Physics2D.OverlapCircle(pos, 0.55f) != null) return;
                SpawnRandomLooseLoot(pos, true);
                if (Random.value < 0.55f)
                    SpawnRandomLooseHeal(pos + new Vector2(0.5f, -0.35f));
                return;
            }
            if (Physics2D.OverlapCircle(pos, 0.7f) != null) return;
            GameObject go = new GameObject("LootChest");
            go.transform.SetParent(_mapRoot);
            go.transform.position = pos;
            var chest = go.AddComponent<LootChest>();
            chest.Initialize();
        }

        private void SpawnRandomLooseLoot(Vector2 pos, bool indoor)
        {
            if (disableWeaponLoot)
            {
                if (Random.value < 0.55f) SpawnRandomLooseHeal(pos);
                else SpawnRandomLooseAmmo(pos);
                return;
            }
            if (!WeaponDatabase.Instance.RollLootWeaponAndRarity(
                isChest: (disableChests || indoor) && Random.value < 0.42f,
                isSupplyDrop: false,
                allowHighTier: disableChests || indoor || Random.value < 0.45f,
                allowMelee: true,
                out var weapon, out var rarity) || weapon == null)
            {
                SpawnRandomLooseHeal(pos);
                return;
            }
            PickupItem.SpawnWeapon(pos, weapon, rarity, weapon.maxStackCount > 1 ? Random.Range(1, weapon.maxStackCount + 1) : weapon.magazineSize);
        }

        private void SpawnRandomLooseHeal(Vector2 pos)
        {
            var heal = WeaponDatabase.Instance.GetRandomHeal();
            int count = heal.healType switch
            {
                HealType.Bandage => 3,
                HealType.MiniShield => 2,
                HealType.ChugSplash => 2,
                HealType.MedMist => 2,
                _ => 1
            };
            PickupItem.SpawnHeal(pos, heal, count);
        }

        private GameObject CreateTiledBox(string name, Vector2 pos, Vector2 size, Sprite sprite, Color color, int sortingOrder, bool addCollider, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _mapRoot);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : ProceduralAssetFactory.SquareSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = size;
            }
            return go;
        }

        private GameObject CreateStaticBox(string name, Vector2 pos, Vector2 size, Color color, int sortingOrder, bool addCollider, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _mapRoot);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                go.AddComponent<BoxCollider2D>();
            }
            return go;
        }
    }
}
