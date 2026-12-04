using System;
using System.IO;
using System.Text;
using Reclaim.Road;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Monta os materiais da estrada a partir das texturas de Art/Blender/scripts/texturas_estrada.py:
    /// M_Estrada_Terra (rastro de terra, o nível inicial) e M_Estrada_Asfalto (depois da pesquisa Asfalto),
    /// e liga os dois no RoadSettings. Pode rodar de novo depois de gerar as texturas outra vez.
    /// </summary>
    public static class RoadArtSetup
    {
        private const string Root = "Assets/Art/Roads";
        private const string TexturesFolder = Root + "/Textures";
        private const string MaterialsFolder = Root + "/Materials";
        private const string SettingsPath = "Assets/Prefabs/RoadSettings.asset";
        private const string RequestFile = "Temp/RoadArtSetup.request";
        private const string ReportFile = "Logs/RoadArtSetup.log";

        // Um ladrilho da textura cobre ~3 larguras de estrada ao longo dela.
        private const float TilingAlong = 0.34f;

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
                        Build();
                    }
                };
            }
        }

        /// <summary>Teste em Play: conclui o efeito da pesquisa Asfalto sem precisar pesquisar.</summary>
        [MenuItem("Reclaim/Estrada/Asfaltar agora (teste em Play)")]
        public static void PaveNow()
        {
            RoadResearch.Pave();
        }

        [MenuItem("Reclaim/Estrada/Asfaltar agora (teste em Play)", true)]
        private static bool CanPaveNow()
        {
            return Application.isPlaying && !RoadResearch.IsPaved;
        }

        [MenuItem("Reclaim/Estrada/Montar materiais da estrada")]
        public static void Build()
        {
            StringBuilder report = new StringBuilder();
            try
            {
                if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                {
                    AssetDatabase.CreateFolder(Root, "Materials");
                }

                Material dirt = CreateMaterial("Terra", 0.08f, report);
                Material asphalt = CreateMaterial("Asfalto", 0.22f, report);

                RoadSettings settings = AssetDatabase.LoadAssetAtPath<RoadSettings>(SettingsPath);
                if (settings == null)
                {
                    report.AppendLine("RoadSettings não encontrado em " + SettingsPath);
                }
                else
                {
                    SerializedObject serialized = new SerializedObject(settings);
                    serialized.FindProperty("roadMaterial").objectReferenceValue = dirt;
                    serialized.FindProperty("asphaltMaterial").objectReferenceValue = asphalt;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(settings);
                    report.AppendLine("RoadSettings: terra + asfalto ligados.");
                }

                AssetDatabase.SaveAssets();
                report.AppendLine("OK");
                Debug.Log("[RoadArtSetup] " + report);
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

        private static Material CreateMaterial(string tier, float smoothness, StringBuilder report)
        {
            string albedoPath = $"{TexturesFolder}/T_Estrada_{tier}_A.png";
            string normalPath = $"{TexturesFolder}/T_Estrada_{tier}_N.png";
            ConfigureAlbedo(albedoPath);
            ConfigureNormal(normalPath);
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            string path = $"{MaterialsFolder}/M_Estrada_{tier}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = lit;
            Vector2 scale = new Vector2(1f, TilingAlong);
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", scale);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", normal);
            material.SetTextureScale("_BumpMap", scale);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);

            // Bordas irregulares: recorte de alpha, sem transparência (sem problema de ordenação).
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.45f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetFloat("_Cull", (float)CullMode.Back);
            EditorUtility.SetDirty(material);

            report.AppendLine($"{path}: albedo={(albedo != null)} normal={(normal != null)}");
            return material;
        }

        private static void ConfigureAlbedo(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapModeU = TextureWrapMode.Clamp;
            importer.wrapModeV = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.45f;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }

        private static void ConfigureNormal(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return;
            }

            importer.textureType = TextureImporterType.NormalMap;
            importer.wrapModeU = TextureWrapMode.Clamp;
            importer.wrapModeV = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
    }
}
