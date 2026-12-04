using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Reclaim.Settlement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Monta o cenário feito no Blender (Art/Blender/scripts/gerar_ambiente.py): cria os materiais URP
    /// a partir de environment_materials.json (texturas das construções multiplicadas pela cor; folhas,
    /// agulhas e capim com recorte de alpha), configura os FBX, salva um prefab por peça e preenche
    /// Resources/EnvironmentCatalog com as listas que o SettlementBootstrap espalha pelo mapa.
    /// Pode rodar de novo depois de reexportar.
    /// </summary>
    public static class EnvironmentArtSetup
    {
        private const string Root = "Assets/Art/Environment";
        private const string MaterialsFolder = Root + "/Materials";
        private const string PrefabsFolder = Root + "/Prefabs";
        private const string TexturesFolder = Root + "/Textures";
        private const string BuildingTexturesFolder = "Assets/Art/Buildings/Textures";
        private const string ManifestPath = Root + "/environment_materials.json";
        private const string ScannedTexturesFolder = Root + "/PolyHaven/Textures";
        private const string ScannedManifestPath = Root + "/PolyHaven/polyhaven_materials.json";
        private const string CatalogPath = "Assets/Resources/EnvironmentCatalog.asset";
        private const string RequestFile = "Temp/EnvironmentArtSetup.request";
        private const string ReportFile = "Logs/EnvironmentArtSetup.log";
        private static readonly string[] Groups = { "Arvores", "Sucata", "Props", "Ruinas" };

        [Serializable]
        private class MaterialEntry
        {
            public string name;
            public string family;
            public float[] color;
            public float textureMean;
            public float metallic;
            public float smoothness;
            public bool transparent;
            public bool cutout;
        }

        [Serializable]
        private class MaterialManifest
        {
            public MaterialEntry[] items;
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            // Pedido feito de fora do editor (arquivo em Temp): roda uma vez depois da compilação.
            if (File.Exists(RequestFile))
            {
                EditorApplication.delayCall += () =>
                {
                    if (File.Exists(RequestFile))
                    {
                        File.Delete(RequestFile);
                        Build();
                    }
                };
            }
        }

        [MenuItem("Reclaim/Cenário/Montar cenário do Blender")]
        public static void Build()
        {
            StringBuilder report = new StringBuilder();
            try
            {
                EnsureFolder(MaterialsFolder);
                EnsureFolder(PrefabsFolder);
                ConfigureTextures();
                ConfigureScannedTextures();
                Dictionary<string, Material> materials = CreateMaterials(report);
                foreach (KeyValuePair<string, Material> pair in CreateScannedMaterials(report))
                {
                    materials[pair.Key] = pair.Value;
                }

                var prefabs = new Dictionary<string, GameObject>();
                foreach (string group in Groups)
                {
                    string folder = $"{Root}/{group}";
                    if (!AssetDatabase.IsValidFolder(folder))
                    {
                        continue;
                    }

                    foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guid);
                        string name = Path.GetFileNameWithoutExtension(path);
                        ConfigureModel(path, materials);
                        prefabs[name] = SavePrefab(path, name, group);
                    }
                }

                report.AppendLine($"{prefabs.Count} prefabs.");
                FillCatalog(prefabs, report);
                AssetDatabase.SaveAssets();
                report.AppendLine("OK");
                Debug.Log("[EnvironmentArtSetup] " + report);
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

        private static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    continue;
                }

                if (path.EndsWith("_N.png", StringComparison.Ordinal))
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                    continue;
                }

                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                // Mantém a folhagem cheia de longe (sem o recorte sumir nos mipmaps pequenos).
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.45f;
                importer.anisoLevel = 2;
                importer.SaveAndReimport();
            }
        }

        private static Dictionary<string, Material> CreateMaterials(StringBuilder report)
        {
            var result = new Dictionary<string, Material>();
            MaterialManifest manifest = JsonUtility.FromJson<MaterialManifest>(File.ReadAllText(ManifestPath));
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (MaterialEntry entry in manifest.items)
            {
                string path = $"{MaterialsFolder}/M_Amb_{entry.name}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(lit);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = lit;
                Texture2D albedo;
                Texture2D normal = null;
                if (entry.cutout)
                {
                    albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/T_Amb_{entry.family}_A.png");
                    normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/T_Amb_{entry.family}_N.png");
                }
                else
                {
                    albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BuildingTexturesFolder}/T_Constr_{entry.family}_A.png");
                    normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BuildingTexturesFolder}/T_Constr_{entry.family}_N.png");
                }

                Color linear = new Color(entry.color[0], entry.color[1], entry.color[2]);
                if (albedo != null)
                {
                    float mean = Mathf.Max(entry.textureMean, 0.05f);
                    linear = new Color(Mathf.Min(linear.r / mean, 1f), Mathf.Min(linear.g / mean, 1f), Mathf.Min(linear.b / mean, 1f));
                }

                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", entry.cutout ? Vector2.one : PhotoTiling.For(entry.family));
                material.SetColor("_BaseColor", linear.gamma);
                material.SetTexture("_BumpMap", normal);
                if (normal != null)
                {
                    material.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    material.DisableKeyword("_NORMALMAP");
                }

                material.SetFloat("_Metallic", entry.metallic);
                material.SetFloat("_Smoothness", entry.transparent ? 0.85f : Mathf.Min(entry.smoothness, entry.metallic > 0.3f ? 0.55f : 0.3f));

                if (entry.cutout)
                {
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", 0.45f);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "TransparentCutout");
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                    // A geometria já vem com as duas faces; mantém o descarte de trás.
                    material.SetFloat("_Cull", (float)CullMode.Back);
                }
                else
                {
                    material.SetFloat("_AlphaClip", 0f);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "Opaque");
                    material.renderQueue = -1;
                }

                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                result[entry.name] = material;
            }

            report.AppendLine($"{result.Count} materiais.");
            return result;
        }

        [Serializable]
        private class ScannedEntry
        {
            public string name;
            public bool cutout;
            public bool normal;
            public bool metallic;
        }

        [Serializable]
        private class ScannedManifest
        {
            public ScannedEntry[] items;
        }

        /// <summary>Texturas das peças escaneadas (Poly Haven): _A cor, _N normal, _M metal + suavidade (linear).</summary>
        private static void ConfigureScannedTextures()
        {
            if (!AssetDatabase.IsValidFolder(ScannedTexturesFolder))
            {
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ScannedTexturesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    continue;
                }

                bool isNormal = path.EndsWith("_N.png", StringComparison.Ordinal);
                bool isMask = path.EndsWith("_M.png", StringComparison.Ordinal);
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !isNormal && !isMask;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = !isNormal && !isMask;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = !isNormal && !isMask;
                importer.alphaTestReferenceValue = 0.45f;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 2;
                importer.SaveAndReimport();
            }
        }

        private static Dictionary<string, Material> CreateScannedMaterials(StringBuilder report)
        {
            var result = new Dictionary<string, Material>();
            if (!File.Exists(ScannedManifestPath))
            {
                return result;
            }

            ScannedManifest manifest = JsonUtility.FromJson<ScannedManifest>(File.ReadAllText(ScannedManifestPath));
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (ScannedEntry entry in manifest.items)
            {
                string path = $"{MaterialsFolder}/M_{entry.name}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(lit);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = lit;
                Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScannedTexturesFolder}/{entry.name}_A.png");
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScannedTexturesFolder}/{entry.name}_N.png");
                Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScannedTexturesFolder}/{entry.name}_M.png");
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", Vector2.one);
                material.SetColor("_BaseColor", Color.white);
                material.SetTexture("_BumpMap", normal);
                if (normal != null)
                {
                    material.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    material.DisableKeyword("_NORMALMAP");
                }

                // R = metal, A = suavidade (já é 1 - aspereza do escaneamento).
                material.SetTexture("_MetallicGlossMap", mask);
                material.SetFloat("_SmoothnessTextureChannel", 0f);
                material.SetFloat("_Smoothness", 1f);
                material.SetFloat("_Metallic", 0f);
                if (mask != null)
                {
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                else
                {
                    material.DisableKeyword("_METALLICSPECGLOSSMAP");
                }

                if (entry.cutout)
                {
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", 0.45f);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "TransparentCutout");
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                    // Folhas e tela escaneadas são de uma face só.
                    material.SetFloat("_Cull", (float)CullMode.Off);
                }
                else
                {
                    material.SetFloat("_AlphaClip", 0f);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "Opaque");
                    material.renderQueue = -1;
                    material.SetFloat("_Cull", (float)CullMode.Back);
                }

                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                result[entry.name] = material;
            }

            report.AppendLine($"{result.Count} materiais escaneados.");
            return result;
        }

        private static void ConfigureModel(string path, Dictionary<string, Material> materials)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                return;
            }

            importer.globalScale = 1f;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Low;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (KeyValuePair<string, Material> pair in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();
        }

        private static GameObject SavePrefab(string modelPath, string name, string group)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                bool small = group == "Arvores" && (name.StartsWith("Capim") || name.StartsWith("Arbusto") || name.StartsWith("Muda"));
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    // Capim e arbusto não projetam sombra: são muitos e a sombra deles quase não aparece.
                    renderer.shadowCastingMode = small ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                }

                EnsureFolder($"{PrefabsFolder}/{group}");
                return PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabsFolder}/{group}/{name}.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void FillCatalog(Dictionary<string, GameObject> prefabs, StringBuilder report)
        {
            GameObject[] Select(params string[] prefixes) => prefabs
                .Where(pair => prefixes.Any(prefix => pair.Key.StartsWith(prefix, StringComparison.Ordinal)))
                .OrderBy(pair => pair.Key)
                .Select(pair => pair.Value)
                .ToArray();

            EnsureFolder("Assets/Resources");
            EnvironmentCatalog catalog = AssetDatabase.LoadAssetAtPath<EnvironmentCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<EnvironmentCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.Configure(
                Select("Arvore_Folhosa", "Arvore_Outono"),
                Select("Pinheiro"),
                Select("Arvore_Morta"),
                Select("Toco"),
                Select("Muda"),
                Select("Arbusto"),
                Select("Capim"),
                Select("Sucata_"),
                Select("Entulho_"),
                Select("Carro_"),
                Select("Poste_", "Placa_", "Barreira_", "Cacamba", "Pilha_", "Tambores", "Cerca_",
                       "Rocha_", "Barril_", "Caixote_", "Caixa_", "Galhos_"),
                Select("Ruina_"));
            EditorUtility.SetDirty(catalog);
            report.AppendLine($"Catálogo: {catalog.BroadleafTrees.Length} folhosas, {catalog.PineTrees.Length} pinheiros, " +
                              $"{catalog.DeadTrees.Length} mortas, {catalog.ScrapPiles.Length} sucatas, {catalog.RubblePiles.Length} entulhos, " +
                              $"{catalog.Vehicles.Length} carros, {catalog.Props.Length} objetos, {catalog.Ruins.Length} ruínas.");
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
    }
}
