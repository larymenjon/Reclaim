using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Reclaim.Flow;
using Reclaim.Settlement;
using UnityEditor;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Gera um terreno por mapa do Novo Jogo, com o tamanho do terreno da cena (grade e câmera continuam
    /// valendo) e chão pintado com fotos do Poly Haven (Art/Terrain/Textures):
    ///   - Vale das Ruínas: morros suaves, mata e um rio serpenteando a leste do acampamento;
    ///   - Lago Rubro: baixada encharcada, um lago grande e poças, margens de laterita vermelha e névoa;
    ///   - Terras Fendidas: platô de rocha em degraus, cortado por fendas fundas com brilho no fundo.
    /// O centro (acampamento) fica plano e seco. Pode rodar de novo: refaz os TerrainData e liga nos mapas.
    /// </summary>
    public static class MapTerrainGenerator
    {
        private const string TexturesFolder = "Assets/Art/Terrain/Textures";
        private const string LayersFolder = "Assets/Art/Terrain/Layers";
        private const string TerrainsFolder = "Assets/Art/Terrain/Mapas";
        private const string BaseTerrainPath = "Assets/New Terrain 1.asset";
        private const string CatalogPath = "Assets/Data/NovoJogo/CatalogoNovoJogo.asset";
        private const string LinkPath = "Assets/Resources/MapCatalogLink.asset";
        private const string RequestFile = "Temp/MapTerrains.request";
        private const string ReportFile = "Logs/MapTerrains.log";
        private const int HeightRes = 1025;
        private const int AlphaRes = 1024;
        private const float VerticalSize = 160f;
        private const float CampRadius = 90f;

        // textura -> metros cobertos por uma repetição
        private static readonly Dictionary<string, float> TileSize = new Dictionary<string, float>
        {
            { "sparse_grass", 3f }, { "leafy_grass", 3f }, { "withered_grass", 3f }, { "forest_ground_04", 3.5f },
            { "dry_ground_01", 4f }, { "rocky_terrain_02", 5f }, { "brown_mud_leaves_01", 3.5f },
            { "burned_ground_01", 4f }, { "red_laterite_soil_stones", 3.5f }, { "mud_cracked_dry_03", 4f },
            { "rock_face_03", 7f }, { "coast_sand_01", 4f }, { "aerial_grass_rock", 6f }, { "muddy_tracks", 4f },
        };

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            if (File.Exists(RequestFile))
            {
                EditorApplication.delayCall += () =>
                {
                    if (File.Exists(RequestFile))
                    {
                        File.Delete(RequestFile);
                        Generate();
                    }
                };
            }
        }

        [MenuItem("Reclaim/Mapas/Gerar terrenos dos mapas")]
        public static void Generate()
        {
            var report = new StringBuilder();
            try
            {
                TerrainData baseData = AssetDatabase.LoadAssetAtPath<TerrainData>(BaseTerrainPath);
                Vector3 size = baseData != null ? baseData.size : new Vector3(1500f, VerticalSize, 1500f);
                size.y = VerticalSize;
                report.AppendLine($"Tamanho: {size}");
                EnsureFolder(LayersFolder);
                EnsureFolder(TerrainsFolder);
                ConfigureTextures();

                var vale = new ValeDasRuinas(size);
                var lago = new LagoRubro(size);
                var fendas = new TerrasFendidas(size);
                var maps = new (string asset, MapShape shape)[]
                {
                    ("Assets/Data/NovoJogo/Mapa_ValeDasRuinas.asset", vale),
                    ("Assets/Data/NovoJogo/Mapa_LagoRubro.asset", lago),
                    ("Assets/Data/NovoJogo/Mapa_TerrasFendidas.asset", fendas),
                };

                foreach ((string assetPath, MapShape shape) in maps)
                {
                    TerrainData data = Build(shape, size, report);
                    NewGameMap map = AssetDatabase.LoadAssetAtPath<NewGameMap>(assetPath);
                    if (map == null)
                    {
                        report.AppendLine($"Mapa não encontrado: {assetPath}");
                        continue;
                    }

                    map.ConfigureTerrain(data, shape.WaterLevel, shape.WaterColor, shape.GlowLevel, shape.GlowColor,
                        shape.Fog, shape.FogColor, shape.FogDensity);
                    EditorUtility.SetDirty(map);
                }

                LinkCatalog(report);
                AssetDatabase.SaveAssets();
                report.AppendLine("OK");
                Debug.Log("[MapTerrainGenerator] " + report);
            }
            catch (Exception exception)
            {
                report.AppendLine("ERRO: " + exception);
                Debug.LogException(exception);
            }
            finally
            {
                File.WriteAllText(ReportFile, report.ToString());
            }
        }

        private static void LinkCatalog(StringBuilder report)
        {
            NewGameCatalog catalog = AssetDatabase.LoadAssetAtPath<NewGameCatalog>(CatalogPath);
            EnsureFolder("Assets/Resources");
            MapCatalogLink link = AssetDatabase.LoadAssetAtPath<MapCatalogLink>(LinkPath);
            if (link == null)
            {
                link = ScriptableObject.CreateInstance<MapCatalogLink>();
                AssetDatabase.CreateAsset(link, LinkPath);
            }

            link.Configure(catalog);
            EditorUtility.SetDirty(link);
            report.AppendLine(catalog != null ? $"Catálogo ligado ({catalog.MapCount} mapas)." : "Catálogo do Novo Jogo não encontrado.");
        }

        // ------------------------------------------------------------ montagem do TerrainData

        private static TerrainData Build(MapShape shape, Vector3 size, StringBuilder report)
        {
            string path = $"{TerrainsFolder}/Terreno_{shape.Id}.asset";
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, path);
            }

            data.heightmapResolution = HeightRes;
            data.size = size;
            data.alphamapResolution = AlphaRes;
            data.baseMapResolution = 1024;

            // relevo
            float[,] heights = new float[HeightRes, HeightRes];
            float min = float.MaxValue, max = float.MinValue;
            for (int iz = 0; iz < HeightRes; iz++)
            {
                for (int ix = 0; ix < HeightRes; ix++)
                {
                    float x = ix / (float)(HeightRes - 1) * size.x;
                    float z = iz / (float)(HeightRes - 1) * size.z;
                    float h = shape.Height(x, z);
                    h = Mathf.Clamp(h, 0.5f, size.y - 1f);
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                    heights[iz, ix] = h / size.y;
                }
            }

            data.SetHeights(0, 0, heights);

            // camadas e pintura
            TerrainLayer[] layers = new TerrainLayer[shape.Layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i] = LoadLayer(shape.Layers[i]);
            }

            data.terrainLayers = layers;
            float[,,] alpha = new float[AlphaRes, AlphaRes, layers.Length];
            float[] w = new float[layers.Length];
            float cell = size.x / (HeightRes - 1);
            for (int az = 0; az < AlphaRes; az++)
            {
                for (int ax = 0; ax < AlphaRes; ax++)
                {
                    float u = (ax + 0.5f) / AlphaRes;
                    float v = (az + 0.5f) / AlphaRes;
                    float x = u * size.x;
                    float z = v * size.z;
                    float h = Sample(heights, u, v) * size.y;
                    float hx = (Sample(heights, u + 1f / (HeightRes - 1), v) - Sample(heights, u - 1f / (HeightRes - 1), v)) * size.y / (2f * cell);
                    float hz = (Sample(heights, u, v + 1f / (HeightRes - 1)) - Sample(heights, u, v - 1f / (HeightRes - 1))) * size.y / (2f * cell);
                    float slope = Mathf.Atan(Mathf.Sqrt(hx * hx + hz * hz)) * Mathf.Rad2Deg;
                    Array.Clear(w, 0, w.Length);
                    shape.Paint(x, z, h, slope, w);
                    float sum = 0f;
                    for (int i = 0; i < w.Length; i++)
                    {
                        w[i] = Mathf.Max(0f, w[i]);
                        sum += w[i];
                    }

                    for (int i = 0; i < w.Length; i++)
                    {
                        alpha[az, ax, i] = sum > 1e-5f ? w[i] / sum : (i == 0 ? 1f : 0f);
                    }
                }
            }

            data.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(data);
            float campHeight = shape.Height(size.x / 2f, size.z / 2f);
            report.AppendLine($"{shape.Id}: altura {min:0.0}..{max:0.0} m, acampamento {campHeight:0.0} m, água {shape.WaterLevel:0.0}, fendas {shape.GlowLevel:0.0}.");
            return data;
        }

        private static float Sample(float[,] heights, float u, float v)
        {
            int n = heights.GetLength(0) - 1;
            float fx = Mathf.Clamp01(u) * n;
            float fz = Mathf.Clamp01(v) * n;
            int x0 = Mathf.Min((int)fx, n - 1);
            int z0 = Mathf.Min((int)fz, n - 1);
            float tx = fx - x0, tz = fz - z0;
            float a = Mathf.Lerp(heights[z0, x0], heights[z0, x0 + 1], tx);
            float b = Mathf.Lerp(heights[z0 + 1, x0], heights[z0 + 1, x0 + 1], tx);
            return Mathf.Lerp(a, b, tz);
        }

        private static TerrainLayer LoadLayer(string texture)
        {
            string path = $"{LayersFolder}/TL_{texture}.terrainlayer";
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }

            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{texture}_diff_2k.jpg");
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{texture}_nor_gl_2k.jpg");
            float tile = TileSize.TryGetValue(texture, out float t) ? t : 4f;
            layer.tileSize = new Vector2(tile, tile);
            layer.normalScale = 1f;
            layer.metallic = 0f;
            // JPG não tem alfa (vale 1): lendo a suavidade do alfa da difusa o chão vira um espelho
            // e reflete o céu, deixando tudo cor de areia lavada.
            layer.smoothnessSource = (TerrainLayerSmoothnessSource)0; // constante, não o alfa da difusa
            layer.smoothness = 0.05f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    continue;
                }

                bool normal = path.Contains("_nor_gl_");
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType == type && importer.maxTextureSize == 2048 && importer.sRGBTexture == !normal)
                {
                    continue;
                }

                importer.textureType = type;
                importer.sRGBTexture = !normal;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------ formas dos mapas

        private abstract class MapShape
        {
            protected readonly Vector3 Size;
            protected readonly Vector2 Center;
            private readonly float _seed;

            protected MapShape(Vector3 size, float seed)
            {
                Size = size;
                Center = new Vector2(size.x / 2f, size.z / 2f);
                _seed = seed;
            }

            public abstract string Id { get; }
            public abstract string[] Layers { get; }
            public virtual float WaterLevel => -1f;
            public virtual Color WaterColor => new Color(0.08f, 0.13f, 0.13f, 0.86f);
            public virtual float GlowLevel => -1f;
            public virtual Color GlowColor => new Color(1f, 0.32f, 0.06f);
            public virtual bool Fog => false;
            public virtual Color FogColor => Color.gray;
            public virtual float FogDensity => 0f;
            protected abstract float CampHeight { get; }

            public abstract float Relief(float x, float z);

            public abstract void Paint(float x, float z, float h, float slope, float[] w);

            /// <summary>Relevo do mapa + serra na borda + acampamento plano no centro.</summary>
            public float Height(float x, float z)
            {
                float h = Relief(x, z);
                float edge = Mathf.Min(Mathf.Min(x, Size.x - x), Mathf.Min(z, Size.z - z));
                float rim = Smooth(115f, 5f, edge);
                h += rim * rim * (55f + 30f * Fbm(x, z, 0.006f, 3, 40f));
                float d = Vector2.Distance(new Vector2(x, z), Center);
                float flat = Smooth(CampRadius, CampRadius + 75f, d);
                return Mathf.Lerp(CampHeight, h, flat);
            }

            protected float Fbm(float x, float z, float freq, int octaves, float offset = 0f)
            {
                float sum = 0f, amp = 1f, norm = 0f;
                for (int i = 0; i < octaves; i++)
                {
                    sum += amp * Mathf.PerlinNoise((x + _seed * 131f + offset) * freq, (z + _seed * 71f - offset) * freq);
                    norm += amp;
                    amp *= 0.5f;
                    freq *= 2.03f;
                }

                return sum / norm;  // 0..1
            }

            protected float Ridged(float x, float z, float freq, int octaves)
            {
                float sum = 0f, amp = 1f, norm = 0f;
                for (int i = 0; i < octaves; i++)
                {
                    float n = 1f - Mathf.Abs(Mathf.PerlinNoise((x + _seed * 97f) * freq, (z - _seed * 53f) * freq) * 2f - 1f);
                    sum += amp * n * n;
                    norm += amp;
                    amp *= 0.5f;
                    freq *= 2.1f;
                }

                return sum / norm;
            }

            protected static float Smooth(float a, float b, float x)
            {
                float t = Mathf.Clamp01((x - a) / (b - a));
                return t * t * (3f - 2f * t);
            }

            protected float DistanceToCamp(float x, float z) => Vector2.Distance(new Vector2(x, z), Center);
        }

        /// <summary>Morros suaves com mata e um rio que serpenteia de norte a sul, a leste do acampamento.</summary>
        private class ValeDasRuinas : MapShape
        {
            private const float Water = 24f;

            public ValeDasRuinas(Vector3 size) : base(size, 1.3f)
            {
            }

            public override string Id => "ValeDasRuinas";

            // 0 capim ralo, 1 grama, 2 chão de mata, 3 barro com folhas, 4 terreno pedregoso, 5 capim seco, 6 areia de rio
            public override string[] Layers => new[]
            {
                "sparse_grass", "leafy_grass", "forest_ground_04", "brown_mud_leaves_01", "rocky_terrain_02",
                "withered_grass", "coast_sand_01",
            };

            public override float WaterLevel => Water;
            public override Color WaterColor => new Color(0.07f, 0.12f, 0.12f, 0.86f);
            protected override float CampHeight => 34f;

            private float RiverX(float z) => Center.x + 255f + 70f * Mathf.Sin(z * 0.007f + 0.7f) + 22f * Mathf.Sin(z * 0.021f);

            private float RiverDistance(float x, float z) => Mathf.Abs(x - RiverX(z)) * 0.92f;

            public override float Relief(float x, float z)
            {
                float h = 35f + (Fbm(x, z, 0.0045f, 4) - 0.5f) * 18f + (Fbm(x, z, 0.02f, 3, 300f) - 0.5f) * 3f;
                float dr = RiverDistance(x, z);
                float width = 13f + 6f * Fbm(x, z, 0.01f, 2, 50f);
                float bed = Water - 2.8f;
                // várzea baixa e barranco até o leito
                h = Mathf.Lerp(Mathf.Min(h, Water + 3f), h, Smooth(width + 25f, width + 110f, dr));
                return Mathf.Lerp(bed, h, Smooth(width * 0.55f, width + 14f, dr));
            }

            public override void Paint(float x, float z, float h, float slope, float[] w)
            {
                float forest = Smooth(0.5f, 0.68f, Fbm(x, z, 0.0045f, 3, 900f));
                float dry = Smooth(0.55f, 0.7f, Fbm(x, z, 0.008f, 2, 400f));
                float patch = Fbm(x, z, 0.03f, 2, 77f);
                float dr = RiverDistance(x, z);
                float bank = Smooth(60f, 15f, dr);
                w[0] = 0.6f + patch * 0.6f;
                w[1] = 0.5f + (1f - patch) * 0.8f;
                w[2] = forest * 2.2f;
                w[5] = dry * 1.6f;
                w[3] = bank * 2.5f;
                w[6] = Smooth(Water + 1.2f, Water - 0.5f, h) * 6f;
                float rock = Smooth(22f, 34f, slope);
                w[4] = rock * 8f;
                for (int i = 0; i < w.Length; i++)
                {
                    if (i != 4)
                    {
                        w[i] *= 1f - rock * 0.9f;
                    }
                }
            }
        }

        /// <summary>Baixada de brejo: lago grande a nordeste, poças espalhadas, margens vermelhas e névoa.</summary>
        private class LagoRubro : MapShape
        {
            private const float Water = 20f;
            private readonly Vector2 _lake;
            private readonly Vector2[] _ponds;
            private readonly float[] _pondRadius;

            public LagoRubro(Vector3 size) : base(size, 2.7f)
            {
                _lake = Center + new Vector2(225f, 150f);
                var rng = new System.Random(27);
                var ponds = new List<Vector2>();
                var radius = new List<float>();
                int guard = 0;
                while (ponds.Count < 6 && guard++ < 500)
                {
                    Vector2 p = new Vector2((float)rng.NextDouble() * size.x * 0.66f + size.x * 0.17f,
                        (float)rng.NextDouble() * size.z * 0.66f + size.z * 0.17f);
                    if (Vector2.Distance(p, Center) < 210f || Vector2.Distance(p, _lake) < 190f)
                    {
                        continue;
                    }

                    ponds.Add(p);
                    radius.Add(22f + (float)rng.NextDouble() * 35f);
                }

                _ponds = ponds.ToArray();
                _pondRadius = radius.ToArray();
            }

            public override string Id => "LagoRubro";

            // 0 capim seco, 1 barro com folhas, 2 lama, 3 laterita vermelha, 4 chão de mata, 5 grama, 6 rocha
            public override string[] Layers => new[]
            {
                "withered_grass", "brown_mud_leaves_01", "muddy_tracks", "red_laterite_soil_stones", "forest_ground_04",
                "leafy_grass", "rock_face_03",
            };

            public override float WaterLevel => Water;
            public override Color WaterColor => new Color(0.32f, 0.05f, 0.035f, 0.9f);
            public override bool Fog => true;
            public override Color FogColor => new Color(0.56f, 0.46f, 0.44f);
            public override float FogDensity => 0.0065f;
            protected override float CampHeight => 23.5f;

            private float LakeEdge(float x, float z, out float d)
            {
                Vector2 p = new Vector2(x, z) - _lake;
                d = p.magnitude;
                float a = Mathf.Atan2(p.y, p.x);
                return 115f * (1f + 0.25f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.6f + 5f, Mathf.Sin(a) * 1.6f + 5f) - 0.5f) * 2f);
            }

            private float PondDepth(float x, float z)
            {
                float k = 0f;
                for (int i = 0; i < _ponds.Length; i++)
                {
                    float d = Vector2.Distance(new Vector2(x, z), _ponds[i]);
                    k = Mathf.Max(k, Smooth(_pondRadius[i] + 18f, _pondRadius[i] * 0.4f, d));
                }

                return k;
            }

            public override float Relief(float x, float z)
            {
                float h = 23.5f + (Fbm(x, z, 0.004f, 4) - 0.5f) * 9f + (Fbm(x, z, 0.025f, 2, 90f) - 0.5f) * 1.5f;
                float r = LakeEdge(x, z, out float d);
                h = Mathf.Lerp(Water - 7f, h, Smooth(r - 50f, r + 45f, d));
                h = Mathf.Lerp(h, Water - 2f, PondDepth(x, z));
                return h;
            }

            public override void Paint(float x, float z, float h, float slope, float[] w)
            {
                float r = LakeEdge(x, z, out float d);
                float shore = Mathf.Max(Smooth(r + 90f, r + 10f, d), PondDepth(x, z) * 0.9f);
                float wet = Smooth(Water + 2.5f, Water + 0.2f, h);
                float patch = Fbm(x, z, 0.02f, 2, 31f);
                float forest = Smooth(0.52f, 0.68f, Fbm(x, z, 0.005f, 3, 600f));
                w[0] = 0.8f + patch * 0.6f;
                w[5] = (1f - patch) * 0.6f * (1f - wet);
                w[1] = 0.4f + wet * 1.8f;
                w[2] = wet * Smooth(0.45f, 0.65f, patch) * 2f;
                w[3] = shore * 2.6f;
                w[4] = forest * 1.8f;
                w[6] = Smooth(22f, 32f, slope) * 8f;
            }
        }

        /// <summary>Platô de rocha em degraus, pouca vegetação e fendas fundas que soltam calor.</summary>
        private class TerrasFendidas : MapShape
        {
            private const float Glow = 7f;
            private readonly Vector2[][] _cracks;

            public TerrasFendidas(Vector3 size) : base(size, 4.1f)
            {
                var rng = new System.Random(41);
                var cracks = new List<Vector2[]>();
                float[] angles = { 0.4f, 1.9f, 3.3f, 4.6f, 5.6f };
                foreach (float baseAngle in angles)
                {
                    // fenda que nasce a ~230 m do centro e corre para fora, com zigue-zague
                    var pts = new List<Vector2>();
                    float a = baseAngle + (float)rng.NextDouble() * 0.3f;
                    float dist = 190f + (float)rng.NextDouble() * 50f;
                    Vector2 p = Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist;
                    float heading = a + ((float)rng.NextDouble() - 0.5f) * 1.2f;
                    for (int i = 0; i < 18; i++)
                    {
                        pts.Add(p);
                        heading += ((float)rng.NextDouble() - 0.5f) * 0.8f;
                        p += new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)) * 22f;
                        if (Vector2.Distance(p, Center) < 170f)
                        {
                            heading += Mathf.PI * 0.5f;
                        }
                    }

                    cracks.Add(pts.ToArray());
                }

                _cracks = cracks.ToArray();
            }

            public override string Id => "TerrasFendidas";

            // 0 chão seco, 1 barro rachado, 2 terreno pedregoso, 3 paredão, 4 chão queimado, 5 grama rala na rocha
            public override string[] Layers => new[]
            {
                "dry_ground_01", "mud_cracked_dry_03", "rocky_terrain_02", "rock_face_03", "burned_ground_01",
                "aerial_grass_rock",
            };

            public override float GlowLevel => Glow;
            protected override float CampHeight => 34f;

            private float CrackDistance(float x, float z, out float width)
            {
                Vector2 p = new Vector2(x, z);
                float best = float.MaxValue;
                foreach (Vector2[] pts in _cracks)
                {
                    for (int i = 0; i < pts.Length - 1; i++)
                    {
                        Vector2 a = pts[i], b = pts[i + 1];
                        Vector2 ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                        best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
                    }
                }

                width = 4.5f + 4f * Fbm(x, z, 0.012f, 2, 70f);
                return best;
            }

            public override float Relief(float x, float z)
            {
                float n = Fbm(x, z, 0.0035f, 4) * 0.7f + Ridged(x, z, 0.004f, 3) * 0.3f;
                float h = 26f + n * 26f;
                // degraus de platô: suaviza dentro de cada degrau de 5 m
                float step = 5f;
                float k = h / step;
                float f = k - Mathf.Floor(k);
                f = Mathf.Pow(f, 4f);
                h = (Mathf.Floor(k) + f) * step + (Fbm(x, z, 0.03f, 2, 210f) - 0.5f) * 1.2f;
                float dc = CrackDistance(x, z, out float width);
                return Mathf.Lerp(Glow - 1f, h, Smooth(width * 0.45f, width + 5f, dc));
            }

            public override void Paint(float x, float z, float h, float slope, float[] w)
            {
                float dc = CrackDistance(x, z, out float width);
                float near = Smooth(width + 45f, width + 2f, dc);
                float patch = Fbm(x, z, 0.015f, 2, 55f);
                w[0] = 0.8f + patch * 0.5f;
                w[1] = Smooth(0.45f, 0.65f, Fbm(x, z, 0.007f, 2, 380f)) * 2f;
                w[2] = 0.3f + (1f - patch) * 0.8f;
                w[4] = near * 3f;
                w[5] = Smooth(0.6f, 0.75f, Fbm(x, z, 0.006f, 2, 820f)) * 1.4f * (1f - near);
                float rock = Smooth(18f, 30f, slope);
                w[3] = rock * 10f;
            }
        }
    }
}
