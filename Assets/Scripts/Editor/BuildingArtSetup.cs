using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Reclaim.Construction;
using Reclaim.Work;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Monta as construções feitas no Blender (Art/Blender/scripts/gerar_*.py): cria os materiais URP
    /// a partir do buildings_materials.json (textura em cinza da família multiplicada pela cor, mais
    /// normal map), configura os FBX, salva um prefab por etapa (a fogueira pronta ganha chamas,
    /// fumaça e luz) e liga lote, fundação, meio e pronto nas definições de construção.
    /// Cria a Madeireira e a Sucataria se ainda não existirem. Menu Reclaim > Construções > Montar
    /// construções do Blender. Pode rodar de novo depois de reexportar: refaz tudo por cima.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildingArtSetup
    {
        private const string Root = "Assets/Art/Buildings";
        private const string MaterialsFolder = Root + "/Materials";
        private const string PrefabsFolder = Root + "/Prefabs";
        private const string TexturesFolder = Root + "/Textures";
        private const string ManifestPath = Root + "/buildings_materials.json";
        private const string FireTexturePath = Root + "/Fogueira/T_Fogo.png";
        private const string CatalogPath = "Assets/Resources/BuildingCatalog.asset";
        private const string ConstructionDataFolder = "Assets/Data/Construcoes";
        private const string RequestFile = "Temp/BuildingArtSetup.request";
        private const string ReportFile = "Logs/BuildingArtSetup.log";

        private static readonly string[] Stages = { "E0_Lote", "E1_Fundacao", "E2_Estrutura", "E3_Completa", "E4_Melhorada" };

        /// <summary>Modelo do Blender, pasta dos FBX e definição de construção que recebe as etapas.</summary>
        private static readonly (string model, string folder, string dataPath)[] Links =
        {
            ("Casa_Simples", "Casas", "Assets/Data/Casa_Basica.asset"),
            ("Casa_Familias", "Casas", "Assets/Data/Casa_Grande.asset"),
            ("Armazem", "Armazem", "Assets/Data/Storage.asset"),
            ("Madeireira", "Madeireira", ConstructionDataFolder + "/madeireira.asset"),
            ("Sucataria", "Sucataria", ConstructionDataFolder + "/sucataria.asset"),
            ("Fogueira", "Fogueira", ConstructionDataFolder + "/fogueira.asset"),
        };

        /// <summary>
        /// Pegada (células de 3 m) e quanto dela o modelo ocupa, escolhidas para o prédio ficar perto
        /// da escala real (1 unidade = 1 m), na mesma proporção dos moradores.
        /// </summary>
        private static readonly Dictionary<string, (Vector2Int size, float fill)> Footprints =
            new Dictionary<string, (Vector2Int, float)>
            {
                { "Casa_Simples", (new Vector2Int(4, 4), 1f) },   // ~1,00
                { "Casa_Familias", (new Vector2Int(5, 5), 1f) },  // ~1,05
                { "Armazem", (new Vector2Int(6, 5), 1f) },        // ~1,00
                { "Madeireira", (new Vector2Int(5, 5), 1f) },     // ~0,91
                { "Sucataria", (new Vector2Int(5, 5), 1f) },      // ~0,95
                { "Fogueira", (new Vector2Int(2, 2), 0.72f) },    // ~1,00
            };

        [Serializable]
        private class MaterialEntry
        {
            public string name;
            public string family;
            public float[] color;
            public float textureMean;
            public float metallic;
            public float smoothness;
            public float[] emission;
            public bool transparent;
        }

        [Serializable]
        private class MaterialManifest
        {
            public MaterialEntry[] items;
        }

        static BuildingArtSetup()
        {
            // Pedido feito de fora do editor (arquivo em Temp): roda uma vez depois da compilação.
            if (File.Exists(RequestFile))
            {
                EditorApplication.delayCall += () =>
                {
                    if (!File.Exists(RequestFile))
                    {
                        return;
                    }

                    File.Delete(RequestFile);
                    Build();
                    NpcCharacterSetup.RefreshMaterials();
                };
            }
        }

        [MenuItem("Reclaim/Construções/Montar construções do Blender")]
        public static void Build()
        {
            StringBuilder report = new StringBuilder();
            try
            {
                EnsureFolder(MaterialsFolder);
                EnsureFolder(PrefabsFolder);
                ConfigureTextures();
                Dictionary<string, Material> materials = CreateMaterials(report);
                Material flameMaterial = CreateParticleMaterial("M_Fogo_Chama", true);
                Material smokeMaterial = CreateParticleMaterial("M_Fogo_Fumaca", false);

                foreach ((string model, string folder, string dataPath) in Links)
                {
                    var prefabs = new Dictionary<string, GameObject>();
                    foreach (string stage in Stages)
                    {
                        string name = $"{model}_{stage}";
                        string fbx = $"{Root}/{folder}/{name}.fbx";
                        if (!File.Exists(fbx))
                        {
                            continue;
                        }

                        ConfigureModel(fbx, materials);
                        bool burning = model == "Fogueira" && stage == "E3_Completa";
                        prefabs[stage] = SavePrefab(fbx, name, burning ? flameMaterial : null, smokeMaterial);
                    }

                    BuildingData data = EnsureBuildingData(model, dataPath);
                    if (data == null)
                    {
                        report.AppendLine($"Sem definição de construção para {model} ({dataPath}).");
                        continue;
                    }

                    LinkStages(data, prefabs, model);
                    report.AppendLine($"{model}: {prefabs.Count} etapas ligadas em {dataPath}.");
                }

                AddToCatalog(ConstructionDataFolder + "/madeireira.asset", report);
                AddToCatalog(ConstructionDataFolder + "/sucataria.asset", report);
                LinkStartingCampfire(report);
                AssetDatabase.SaveAssets();
                report.AppendLine("OK");
                Debug.Log("[BuildingArtSetup] " + report);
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
            PhotoTiling.Reload();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool normal = path.EndsWith("_N.png", StringComparison.Ordinal);
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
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
                string path = $"{MaterialsFolder}/M_Constr_{entry.name}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(lit);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = lit;
                Texture2D albedo = Load<Texture2D>($"{TexturesFolder}/T_Constr_{entry.family}_A.png");
                Texture2D normal = Load<Texture2D>($"{TexturesFolder}/T_Constr_{entry.family}_N.png");
                Color linear = new Color(entry.color[0], entry.color[1], entry.color[2]);
                if (albedo != null)
                {
                    // A textura escurece pela média dela; a cor compensa para o resultado bater com o Blender.
                    float mean = Mathf.Max(entry.textureMean, 0.05f);
                    linear = new Color(Mathf.Min(linear.r / mean, 1f), Mathf.Min(linear.g / mean, 1f), Mathf.Min(linear.b / mean, 1f));
                }

                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", PhotoTiling.For(entry.family));
                material.SetColor("_BaseColor", linear.gamma);
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 1f);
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

                Color emission = entry.emission != null && entry.emission.Length == 3
                    ? new Color(entry.emission[0], entry.emission[1], entry.emission[2])
                    : Color.black;
                if (emission.maxColorComponent > 0.001f)
                {
                    material.SetColor("_EmissionColor", emission);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    material.SetColor("_EmissionColor", Color.black);
                    material.DisableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(material);
                result[entry.name] = material;
            }

            report.AppendLine($"{result.Count} materiais.");
            return result;
        }

        private static void ConfigureModel(string path, Dictionary<string, Material> materials)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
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

        private static GameObject SavePrefab(string modelPath, string name, Material flame, Material smoke)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                }

                if (flame != null)
                {
                    AddFire(instance.transform, flame, smoke);
                }

                return PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabsFolder}/{name}.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void AddFire(Transform parent, Material flame, Material smoke)
        {
            GameObject fire = new GameObject("Fogo");
            fire.transform.SetParent(parent, false);
            fire.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            ParticleSystem flames = CreateParticles(fire.transform, "Chamas", flame);
            ParticleSystem.MainModule main = flames.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 80;
            ParticleSystem.EmissionModule emission = flames.emission;
            emission.rateOverTime = 45f;
            ParticleSystem.ShapeModule shape = flames.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.2f;
            ParticleSystem.ColorOverLifetimeModule color = flames.colorOverLifetime;
            color.enabled = true;
            color.color = Gradient(
                new[] { (new Color(1f, 0.85f, 0.45f), 0f), (new Color(1f, 0.45f, 0.08f), 0.45f), (new Color(0.6f, 0.12f, 0.03f), 1f) },
                new[] { (0f, 0f), (0.9f, 0.12f), (0.6f, 0.6f), (0f, 1f) });
            ParticleSystem.SizeOverLifetimeModule size = flames.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f)));

            ParticleSystem sparks = CreateParticles(fire.transform, "Fagulhas", flame);
            main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            main.startColor = new Color(1f, 0.6f, 0.2f);
            main.gravityModifier = -0.1f;
            main.maxParticles = 30;
            emission = sparks.emission;
            emission.rateOverTime = 6f;
            shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = 0.15f;
            ParticleSystem.NoiseModule noise = sparks.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 1.5f;

            ParticleSystem smokes = CreateParticles(fire.transform, "Fumaca", smoke);
            smokes.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            main = smokes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.35f, 0.33f, 0.31f);
            main.maxParticles = 40;
            emission = smokes.emission;
            emission.rateOverTime = 5f;
            shape = smokes.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.15f;
            color = smokes.colorOverLifetime;
            color.enabled = true;
            color.color = Gradient(
                new[] { (new Color(0.4f, 0.38f, 0.36f), 0f), (new Color(0.55f, 0.55f, 0.55f), 1f) },
                new[] { (0f, 0f), (0.35f, 0.15f), (0f, 1f) });
            size = smokes.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.6f)));
            ParticleSystem.VelocityOverLifetimeModule drift = smokes.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            drift.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            drift.z = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);

            GameObject lightObject = new GameObject("Luz");
            lightObject.transform.SetParent(fire.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.56f, 0.22f);
            light.intensity = 2.2f;
            light.range = 6f;
            light.shadows = LightShadows.None;
            lightObject.AddComponent<FireFlicker>();
        }

        private static ParticleSystem CreateParticles(Transform parent, string name, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static Gradient Gradient((Color color, float time)[] colors, (float alpha, float time)[] alphas)
        {
            var gradient = new Gradient();
            var colorKeys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                colorKeys[i] = new GradientColorKey(colors[i].color, colors[i].time);
            }

            var alphaKeys = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++)
            {
                alphaKeys[i] = new GradientAlphaKey(alphas[i].alpha, alphas[i].time);
            }

            gradient.SetKeys(colorKeys, alphaKeys);
            return gradient;
        }

        private static Material CreateParticleMaterial(string name, bool additive)
        {
            Texture2D soft = EnsureSoftTexture();
            string path = $"{MaterialsFolder}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", soft);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Círculo de borda suave para as partículas.</summary>
        private static Texture2D EnsureSoftTexture()
        {
            if (!File.Exists(FireTexturePath))
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }

                File.WriteAllBytes(FireTexturePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(FireTexturePath);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(FireTexturePath);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return Load<Texture2D>(FireTexturePath);
        }

        private static BuildingData EnsureBuildingData(string model, string path)
        {
            BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(path);
            if (data != null || (model != "Madeireira" && model != "Sucataria"))
            {
                return data;
            }

            // Ícone provisório: o da oficina, até ter um desenhado.
            BuildingData workshop = AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/Data/Industry.asset");
            data = ScriptableObject.CreateInstance<BuildingData>();
            AssetDatabase.CreateAsset(data, path);
            SerializedObject so = new SerializedObject(data);
            bool sawmill = model == "Madeireira";
            so.FindProperty("id").stringValue = sawmill ? "madeireira" : "sucataria";
            so.FindProperty("displayName").stringValue = sawmill ? "Madeireira" : "Sucataria";
            so.FindProperty("description").stringValue = sawmill
                ? "Base dos lenhadores. Corta e empilha a madeira das árvores por perto."
                : "Pátio dos catadores. Junta, separa e prensa a sucata recolhida pelo mapa.";
            so.FindProperty("icon").objectReferenceValue = workshop != null ? workshop.Icon : null;
            so.FindProperty("category").intValue = (int)BuildingCategory.Production;
            so.FindProperty("size").vector2IntValue = sawmill ? new Vector2Int(3, 2) : new Vector2Int(3, 3);
            so.FindProperty("woodCost").intValue = sawmill ? 15 : 20;
            so.FindProperty("scrapCost").intValue = sawmill ? 5 : 5;
            so.FindProperty("constructionDurationSeconds").floatValue = sawmill ? 16f : 20f;
            SerializedProperty jobs = so.FindProperty("jobSlots");
            jobs.arraySize = 1;
            SerializedProperty slot = jobs.GetArrayElementAtIndex(0);
            slot.FindPropertyRelative("job").intValue = (int)(sawmill ? JobType.Lumberjack : JobType.Scavenger);
            slot.FindPropertyRelative("capacity").intValue = 3;
            so.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        private static void LinkStages(BuildingData data, Dictionary<string, GameObject> prefabs, string model)
        {
            SerializedObject so = new SerializedObject(data);
            prefabs.TryGetValue("E0_Lote", out GameObject lot);
            prefabs.TryGetValue("E1_Fundacao", out GameObject foundation);
            prefabs.TryGetValue("E2_Estrutura", out GameObject mid);
            prefabs.TryGetValue("E3_Completa", out GameObject completed);
            so.FindProperty("lotStagePrefab").objectReferenceValue = lot;
            so.FindProperty("foundationStagePrefab").objectReferenceValue = foundation;
            so.FindProperty("midStagePrefab").objectReferenceValue = mid;
            so.FindProperty("completedStagePrefab").objectReferenceValue = completed;
            so.FindProperty("prefab").objectReferenceValue = completed;
            // O modelo já traz o chão em volta; a pegada vem da tabela Footprints.
            so.FindProperty("fitToFootprint").boolValue = true;
            (Vector2Int size, float fill) = Footprints.TryGetValue(model, out var footprint)
                ? footprint
                : (data.Size, 1f);
            so.FindProperty("size").vector2IntValue = size;
            so.FindProperty("footprintFill").floatValue = fill;
            so.FindProperty("visualScale").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        /// <summary>A fogueira do acampamento inicial usa o mesmo modelo da fogueira construída, em escala real.</summary>
        private static void LinkStartingCampfire(StringBuilder report)
        {
            const string settingsPath = "Assets/Resources/SettlementSettings.asset";
            ScriptableObject settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(settingsPath);
            GameObject fire = Load<GameObject>($"{PrefabsFolder}/Fogueira_E3_Completa.prefab");
            if (settings == null || fire == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(settings);
            so.FindProperty("campfirePrefab").objectReferenceValue = fire;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            report.AppendLine("Fogueira do acampamento inicial ligada no SettlementSettings.");
        }

        private static void AddToCatalog(string dataPath, StringBuilder report)
        {
            BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(dataPath);
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            if (data == null || catalog == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("buildings");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == data)
                {
                    return;
                }
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            report.AppendLine($"{data.DisplayName} entrou no catálogo.");
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path);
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
