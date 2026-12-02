using Reclaim.Settlement.AI;
using UnityEditor;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Garante o asset Assets/Resources/CitizenAISettings, com as prioridades e números da IA dos
    /// moradores. Criado sozinho na primeira vez e também pelo menu
    /// Reclaim > Criar configuração da IA dos moradores (que apenas seleciona o asset se ele já existe).
    /// </summary>
    [InitializeOnLoad]
    public static class CitizenAISettingsCreator
    {
        private const string FolderPath = "Assets/Resources";
        private const string AssetPath = "Assets/Resources/CitizenAISettings.asset";

        static CitizenAISettingsCreator()
        {
            EditorApplication.delayCall += () => EnsureAsset(false);
        }

        [MenuItem("Reclaim/Criar configuração da IA dos moradores")]
        public static void CreateFromMenu()
        {
            EnsureAsset(true);
        }

        private static void EnsureAsset(bool select)
        {
            CitizenAISettings settings = AssetDatabase.LoadAssetAtPath<CitizenAISettings>(AssetPath);
            if (settings == null)
            {
                if (!AssetDatabase.IsValidFolder(FolderPath))
                {
                    AssetDatabase.CreateFolder("Assets", "Resources");
                }

                settings = ScriptableObject.CreateInstance<CitizenAISettings>();
                AssetDatabase.CreateAsset(settings, AssetPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Reclaim] Criado " + AssetPath + ". Ajuste nele as prioridades e números da IA dos moradores.");
            }

            if (select)
            {
                Selection.activeObject = settings;
                EditorGUIUtility.PingObject(settings);
            }
        }
    }
}
