using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Reclaim.Settlement;
using Reclaim.Settlement.AI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Monta os moradores feitos no Blender (Art/Blender/NPCs_Moradores.blend): configura os FBX como
    /// Humanoid, cria os materiais URP a partir do npc_materials.json, separa as animações, gera o
    /// Animator Controller com os parâmetros do CitizenAISettings, salva um prefab por personagem e
    /// liga tudo no SettlementSettings. Menu Reclaim > NPCs > Montar moradores do Blender.
    /// Pode rodar de novo depois de reexportar do Blender: refaz tudo por cima.
    /// </summary>
    public static class NpcCharacterSetup
    {
        private const string Root = "Assets/Art/Characters/NPCs";
        private const string MaterialsFolder = Root + "/Materials";
        private const string PrefabsFolder = Root + "/Prefabs";
        private const string TexturesFolder = Root + "/Textures";
        private const string ControllerPath = Root + "/NPC_Morador.controller";
        private const string ChildControllerPath = Root + "/NPC_Crianca.controller";
        private const string DogControllerPath = Root + "/NPC_Cachorro.controller";
        private const string ManifestPath = Root + "/npc_materials.json";
        private const string ClipSourceModel = "NPC_Homem_Jaqueta";
        private const string DogModel = "NPC_Cachorro";

        /// <summary>Velocidade (m/s) em que o ciclo de caminhada do Blender não escorrega.</summary>
        private const float WalkClipSpeed = 2.2f;

        /// <summary>
        /// As crianças usam as mesmas animações (o Humanoid adapta), mas com pernas de dois terços do
        /// tamanho o mesmo ciclo cobre menos chão; por isso o passo delas acelera antes.
        /// </summary>
        private const float ChildWalkClipSpeed = WalkClipSpeed * 0.67f;

        /// <summary>Velocidade (m/s) em que o trote do cachorro não escorrega.</summary>
        private const float DogTrotClipSpeed = 1.5f;

        private static readonly string[] Men = { "NPC_Homem_Jaqueta", "NPC_Homem_Colete" };
        private static readonly string[] Women = { "NPC_Mulher_Verde", "NPC_Mulher_Bege" };
        private static readonly string[] Children = { "NPC_Crianca_Menino", "NPC_Crianca_Menina" };
        private static readonly HashSet<string> LoopingClips = new HashSet<string>
        {
            "Idle", "IdleCarry", "Walk", "WalkCarry", "Dog_Idle", "Dog_Trot", "Dog_Lie"
        };

        [Serializable]
        private class MaterialEntry
        {
            public string name;
            public string texture;
            public bool alphaClip;
            public float[] color;
            public float metallic;
            public float smoothness;
        }

        [Serializable]
        private class MaterialManifest
        {
            public MaterialEntry[] items;
        }

        [MenuItem("Reclaim/NPCs/Montar moradores do Blender")]
        public static void Build()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);

            Dictionary<string, Material> materials = CreateMaterials();
            List<string> problems = new List<string>();
            foreach (string model in Men.Concat(Women).Concat(Children))
            {
                ConfigureModel(ModelPath(model), materials, problems, ModelImporterAnimationType.Human);
            }

            ConfigureModel(ModelPath(DogModel), materials, problems, ModelImporterAnimationType.Generic);

            AnimatorController controller = BuildController(ControllerPath, WalkClipSpeed, problems);
            AnimatorController childController = BuildController(ChildControllerPath, ChildWalkClipSpeed, problems);
            AnimatorController dogController = BuildDogController(problems);

            List<GameObject> men = Men.Select(m => BuildPrefab(m, controller, true, problems)).Where(p => p != null).ToList();
            List<GameObject> women = Women.Select(m => BuildPrefab(m, controller, true, problems)).Where(p => p != null).ToList();
            List<GameObject> children = Children.Select(m => BuildPrefab(m, childController, false, problems)).Where(p => p != null).ToList();
            GameObject dog = BuildPrefab(DogModel, dogController, false, problems);
            AssignSettings(men, women, children, dog);

            AssetDatabase.SaveAssets();
            if (problems.Count > 0)
            {
                Debug.LogWarning("[NPCs] Montagem terminou com avisos:\n- " + string.Join("\n- ", problems));
            }
            else
            {
                int total = men.Count + women.Count + children.Count + (dog != null ? 1 : 0);
                Debug.Log($"[NPCs] {total} personagens prontos em {PrefabsFolder} e ligados no SettlementSettings.");
            }
        }

        /// <summary>Refaz só os materiais (os modelos já apontam para eles), sem mexer em rig nem prefabs.</summary>
        [MenuItem("Reclaim/NPCs/Atualizar materiais dos moradores")]
        public static void RefreshMaterials()
        {
            Dictionary<string, Material> materials = CreateMaterials();
            AssetDatabase.SaveAssets();
            Debug.Log($"[NPCs] {materials.Count} materiais atualizados.");
        }

        private static string ModelPath(string model) => $"{Root}/{model}.fbx";

        private const string DetailAlbedoPath = TexturesFolder + "/T_NPC_Detalhe_Tecido_A.png";
        private const string DetailNormalPath = TexturesFolder + "/T_NPC_Detalhe_Tecido_N.png";

        /// <summary>
        /// Relevo e desgaste: normal map da roupa do MakeHuman (T_N_&lt;roupa&gt;.png, quando existe) e,
        /// nas roupas e sapatos, uma textura de detalhe com trama de tecido e manchas de sujeira.
        /// </summary>
        private static void ApplySurfaceDetail(Material material, string materialName)
        {
            string part = materialName.Contains(".") ? materialName.Substring(materialName.LastIndexOf('.') + 1) : materialName;
            part = part.Replace("_Calca", "");

            Texture2D normal = LoadNormalMap($"{TexturesFolder}/T_N_{part}.png", 1024);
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

            bool cloth = part.Contains("suit") || part.StartsWith("shoes", StringComparison.Ordinal) ||
                         part.StartsWith("M_Jaqueta", StringComparison.Ordinal) || part == "M_Colete" || part == "M_Mochila";
            Texture2D detailAlbedo = cloth ? AssetDatabase.LoadAssetAtPath<Texture2D>(DetailAlbedoPath) : null;
            Texture2D detailNormal = cloth ? LoadNormalMap(DetailNormalPath, 512) : null;
            material.SetTexture("_DetailAlbedoMap", detailAlbedo);
            material.SetTexture("_DetailNormalMap", detailNormal);
            material.SetFloat("_DetailAlbedoMapScale", 1f);
            material.SetFloat("_DetailNormalMapScale", 0.6f);
            material.SetTextureScale("_DetailAlbedoMap", new Vector2(6f, 6f));
            if (detailAlbedo != null)
            {
                material.EnableKeyword("_DETAIL_MULX2");
            }
            else
            {
                material.DisableKeyword("_DETAIL_MULX2");
            }
        }

        private static Texture2D LoadNormalMap(string path, int maxSize)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            if (importer.textureType != TextureImporterType.NormalMap || importer.maxTextureSize != maxSize)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.maxTextureSize = maxSize;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            Dictionary<string, Material> result = new Dictionary<string, Material>();
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (json == null)
            {
                Debug.LogError($"[NPCs] Não achei {ManifestPath}. Exporte de novo pelo Blender.");
                return result;
            }

            MaterialManifest manifest = JsonUtility.FromJson<MaterialManifest>(json.text);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (MaterialEntry entry in manifest.items)
            {
                string path = $"{MaterialsFolder}/{Sanitize(entry.name)}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(lit);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = lit;
                Texture2D texture = string.IsNullOrEmpty(entry.texture)
                    ? null
                    : AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{entry.texture}.png");
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", texture != null ? Color.white : LinearToGamma(entry.color));
                material.SetFloat("_Metallic", entry.metallic);
                material.SetFloat("_Smoothness", entry.metallic > 0.5f ? entry.smoothness : Mathf.Min(entry.smoothness, 0.35f));
                ApplySurfaceDetail(material, entry.name);

                bool clip = entry.alphaClip;
                material.SetFloat("_AlphaClip", clip ? 1f : 0f);
                material.SetFloat("_Cutoff", 0.35f);
                material.SetFloat("_Cull", clip ? (float)CullMode.Off : (float)CullMode.Back);
                if (clip)
                {
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                }
                else
                {
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.renderQueue = -1;
                }

                EditorUtility.SetDirty(material);
                result[entry.name] = material;
            }

            return result;
        }

        private static void ConfigureModel(string path, Dictionary<string, Material> materials, List<string> problems,
            ModelImporterAnimationType animationType)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                problems.Add($"Modelo não encontrado: {path}");
                return;
            }

            importer.animationType = animationType;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (KeyValuePair<string, Material> pair in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                string take = clip.takeName;
                int bar = take.LastIndexOf('|');
                clip.name = bar >= 0 ? take.Substring(bar + 1) : take;
                bool loop = LoopingClips.Contains(clip.name);
                clip.loopTime = loop;
                clip.loopPose = loop;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            if (animationType != ModelImporterAnimationType.Human)
            {
                return;
            }

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                problems.Add($"Avatar Humanoid inválido em {path}: abra o FBX > Rig > Configure e confira o mapeamento.");
            }
        }

        private static Dictionary<string, AnimationClip> LoadClips(string model)
        {
            return AssetDatabase.LoadAllAssetsAtPath(ModelPath(model))
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                .GroupBy(c => c.name)
                .ToDictionary(g => g.Key, g => g.First());
        }

        /// <summary>
        /// Cachorro: parado, trote acelerado pela velocidade medida e deitado à noite. Os parâmetros
        /// vêm do <see cref="DogWanderer"/>.
        /// </summary>
        private static AnimatorController BuildDogController(List<string> problems)
        {
            Dictionary<string, AnimationClip> clips = LoadClips(DogModel);
            AssetDatabase.DeleteAsset(DogControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(DogControllerPath);
            controller.AddParameter(DogWanderer.SpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(DogWanderer.RestingParameter, AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = AddState(machine, "Idle", Clip(clips, "Dog_Idle", DogModel, problems), new Vector3(300, 0));
            AnimatorState trot = AddState(machine, "Trot", Clip(clips, "Dog_Trot", DogModel, problems), new Vector3(560, 0));
            AnimatorState lie = AddState(machine, "Lie", Clip(clips, "Dog_Lie", DogModel, problems), new Vector3(300, 140));
            machine.defaultState = idle;

            trot.speed = 1f / DogTrotClipSpeed;
            trot.speedParameter = DogWanderer.SpeedParameter;
            trot.speedParameterActive = true;

            AnimatorStateTransition toTrot = idle.AddTransition(trot);
            toTrot.hasExitTime = false;
            toTrot.duration = 0.12f;
            toTrot.AddCondition(AnimatorConditionMode.Greater, 0.3f, DogWanderer.SpeedParameter);

            AnimatorStateTransition toIdle = trot.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.2f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, DogWanderer.SpeedParameter);

            AnimatorStateTransition lieDown = idle.AddTransition(lie);
            lieDown.hasExitTime = false;
            lieDown.duration = 0.6f;
            lieDown.AddCondition(AnimatorConditionMode.If, 0f, DogWanderer.RestingParameter);

            AnimatorStateTransition getUp = lie.AddTransition(idle);
            getUp.hasExitTime = false;
            getUp.duration = 0.5f;
            getUp.AddCondition(AnimatorConditionMode.IfNot, 0f, DogWanderer.RestingParameter);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorController BuildController(string controllerPath, float walkClipSpeed, List<string> problems)
        {
            Dictionary<string, AnimationClip> clips = LoadClips(ClipSourceModel);

            CitizenAISettings ai = Resources.Load<CitizenAISettings>("CitizenAISettings");
            string speed = Param(ai != null ? ai.SpeedParameter : null, "Velocity");
            string moving = Param(ai != null ? ai.MovingParameter : null, "Moving");
            string chop = Param(ai != null ? ai.ChopTrigger : null, "ChopHorizontalTrigger");
            string build = Param(ai != null ? ai.BuildTrigger : null, "ChopVerticalTrigger");
            string collect = Param(ai != null ? ai.CollectTrigger : null, "ItemPickupTrigger");
            string plant = Param(ai != null ? ai.PlantTrigger : null, "ItemPlantTrigger");
            const string carrying = "Carrying";

            AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter(speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(moving, AnimatorControllerParameterType.Bool);
            controller.AddParameter(carrying, AnimatorControllerParameterType.Bool);
            foreach (string trigger in new[] { chop, build, collect, plant })
            {
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            }

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = AddState(machine, "Idle", Clip(clips, "Idle", problems), new Vector3(300, 0));
            AnimatorState walk = AddState(machine, "Walk", Clip(clips, "Walk", problems), new Vector3(560, 0));
            AnimatorState idleCarry = AddState(machine, "IdleCarry", Clip(clips, "IdleCarry", problems), new Vector3(300, 120));
            AnimatorState walkCarry = AddState(machine, "WalkCarry", Clip(clips, "WalkCarry", problems), new Vector3(560, 120));
            machine.defaultState = idle;

            foreach (AnimatorState state in new[] { walk, walkCarry })
            {
                state.speed = 1f / walkClipSpeed;
                state.speedParameter = speed;
                state.speedParameterActive = true;
            }

            Link(idle, walk, (moving, true), (carrying, false));
            Link(walk, idle, (moving, false));
            Link(walk, walkCarry, (carrying, true));
            Link(idle, idleCarry, (carrying, true));
            Link(idleCarry, idle, (carrying, false));
            Link(idleCarry, walkCarry, (moving, true));
            Link(walkCarry, idleCarry, (moving, false));
            Link(walkCarry, walk, (carrying, false));

            AddAction(machine, idle, chop, "Chop", Clip(clips, "Chop", problems), CitizenTool.Axe, new Vector3(40, -160));
            AddAction(machine, idle, build, "Hammer", Clip(clips, "Hammer", problems), CitizenTool.Hammer, new Vector3(300, -160));
            AddAction(machine, idle, collect, "Pickup", Clip(clips, "Pickup", problems), CitizenTool.None, new Vector3(560, -160));
            AddAction(machine, idle, plant, "Plant", Clip(clips, "Plant", problems), CitizenTool.None, new Vector3(820, -160));

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static string Param(string configured, string fallback) => string.IsNullOrEmpty(configured) ? fallback : configured;

        private static AnimationClip Clip(Dictionary<string, AnimationClip> clips, string name, List<string> problems)
            => Clip(clips, name, ClipSourceModel, problems);

        private static AnimationClip Clip(Dictionary<string, AnimationClip> clips, string name, string model, List<string> problems)
        {
            if (clips.TryGetValue(name, out AnimationClip clip))
            {
                return clip;
            }

            problems.Add($"Animação '{name}' não encontrada em {model}.fbx");
            return null;
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion, Vector3 position)
        {
            AnimatorState state = machine.AddState(name, position);
            state.motion = motion;
            state.writeDefaultValues = true;
            return state;
        }

        private static void Link(AnimatorState from, AnimatorState to, params (string parameter, bool value)[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.15f;
            foreach ((string parameter, bool value) in conditions)
            {
                transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
            }
        }

        private static void AddAction(AnimatorStateMachine machine, AnimatorState back, string trigger, string name,
            Motion motion, CitizenTool tool, Vector3 position)
        {
            AnimatorState state = AddState(machine, name, motion, position);
            if (tool != CitizenTool.None)
            {
                state.AddStateMachineBehaviour<CitizenToolState>().Tool = tool;
            }

            AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.hasExitTime = false;
            enter.duration = 0.1f;
            enter.canTransitionToSelf = true;

            AnimatorStateTransition leave = state.AddTransition(back);
            leave.hasExitTime = true;
            leave.exitTime = 0.95f;
            leave.duration = 0.15f;
        }

        private static GameObject BuildPrefab(string model, AnimatorController controller, bool withTools, List<string> problems)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(model));
            if (source == null)
            {
                problems.Add($"Modelo não encontrado: {ModelPath(model)}");
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = instance.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Crianças e cachorro não trabalham, então não levam ferramentas.
                if (withTools)
                {
                    Transform[] all = instance.GetComponentsInChildren<Transform>(true);
                    GameObject axe = all.FirstOrDefault(t => t.name.EndsWith("Ferramenta_Machado", StringComparison.Ordinal))?.gameObject;
                    GameObject hammer = all.FirstOrDefault(t => t.name.EndsWith("Ferramenta_Martelo", StringComparison.Ordinal))?.gameObject;
                    if (axe == null || hammer == null)
                    {
                        problems.Add($"{model}: machado ou martelo não encontrado na mão direita.");
                    }

                    CitizenTools tools = instance.GetComponent<CitizenTools>();
                    if (tools == null)
                    {
                        tools = instance.AddComponent<CitizenTools>();
                    }

                    tools.Configure(axe, hammer);
                }

                string path = $"{PrefabsFolder}/{model}.prefab";
                return PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void AssignSettings(List<GameObject> men, List<GameObject> women, List<GameObject> children, GameObject dog)
        {
            SettlementSettings settings = Resources.Load<SettlementSettings>(SettlementSettings.ResourcePath);
            if (settings != null)
            {
                SerializedObject so = new SerializedObject(settings);
                SetArray(so.FindProperty("manVariants"), men);
                SetArray(so.FindProperty("womanVariants"), women);
                SetArray(so.FindProperty("childVariants"), children);
                if (children.Count > 0)
                {
                    so.FindProperty("childPrefab").objectReferenceValue = children[0];
                }

                if (dog != null)
                {
                    so.FindProperty("dogPrefab").objectReferenceValue = dog;
                }

                if (men.Count > 0)
                {
                    so.FindProperty("manPrefab").objectReferenceValue = men[0];
                }

                if (women.Count > 0)
                {
                    so.FindProperty("womanPrefab").objectReferenceValue = women[0];
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }

            CitizenAISettings ai = Resources.Load<CitizenAISettings>("CitizenAISettings");
            if (ai != null)
            {
                SerializedObject so = new SerializedObject(ai);
                SerializedProperty carrying = so.FindProperty("carryingParameter");
                if (carrying != null && string.IsNullOrEmpty(carrying.stringValue))
                {
                    carrying.stringValue = "Carrying";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(ai);
                }
            }
        }

        private static void SetArray(SerializedProperty property, List<GameObject> values)
        {
            if (property == null)
            {
                return;
            }

            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static Color LinearToGamma(float[] rgb)
        {
            if (rgb == null || rgb.Length < 3)
            {
                return Color.white;
            }

            return new Color(Mathf.LinearToGammaSpace(rgb[0]), Mathf.LinearToGammaSpace(rgb[1]), Mathf.LinearToGammaSpace(rgb[2]));
        }

        private static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }

            return name.Replace('.', '_');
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
