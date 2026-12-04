using System.IO;
using UnityEditor;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Gera Logs/Mapa_*.png com o relevo (sombreado) e a camada de textura dominante de cada terreno
    /// de mapa, para conferir o resultado do gerador sem entrar em Play. Atende Temp/MapPreview.request.
    /// </summary>
    public static class MapTerrainPreview
    {
        private const string RequestFile = "Temp/MapPreview.request";
        private const int Size = 512;

        private static readonly Color[] LayerColors =
        {
            new Color(0.45f, 0.6f, 0.3f), new Color(0.3f, 0.5f, 0.2f), new Color(0.7f, 0.6f, 0.4f),
            new Color(0.5f, 0.5f, 0.5f), new Color(0.55f, 0.35f, 0.2f), new Color(0.2f, 0.2f, 0.2f),
            new Color(0.8f, 0.3f, 0.2f), new Color(0.9f, 0.85f, 0.6f), new Color(0.3f, 0.3f, 0.6f),
        };

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (File.Exists(RequestFile) && !EditorApplication.isCompiling)
            {
                File.Delete(RequestFile);
                Export();
            }
        }

        [MenuItem("Reclaim/Mapas/Exportar prévias dos terrenos")]
        public static void Export()
        {
            foreach (string id in new[] { "ValeDasRuinas", "LagoRubro", "TerrasFendidas" })
            {
                TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>($"Assets/Art/Terrain/Mapas/Terreno_{id}.asset");
                if (data != null)
                {
                    Write(data, $"Logs/Mapa_{id}.png");
                }
            }

            Debug.Log("[MapTerrainPreview] Prévias em Logs/Mapa_*.png");
        }

        private static void Write(TerrainData data, string path)
        {
            var tex = new Texture2D(Size * 2, Size, TextureFormat.RGB24, false);
            float[,,] alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            int layers = alpha.GetLength(2);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size;
                    float v = (y + 0.5f) / Size;
                    float h = data.GetInterpolatedHeight(u, v) / data.size.y;
                    Vector3 n = data.GetInterpolatedNormal(u, v);
                    float shade = Mathf.Clamp01(Vector3.Dot(n, new Vector3(-0.5f, 0.7f, 0.5f).normalized));
                    tex.SetPixel(x, y, new Color(h, h, h) * (0.4f + 0.6f * shade));

                    int ax = Mathf.Min(data.alphamapWidth - 1, (int)(u * data.alphamapWidth));
                    int ay = Mathf.Min(data.alphamapHeight - 1, (int)(v * data.alphamapHeight));
                    int best = 0;
                    for (int l = 1; l < layers; l++)
                    {
                        if (alpha[ay, ax, l] > alpha[ay, ax, best]) best = l;
                    }

                    tex.SetPixel(Size + x, y, LayerColors[best % LayerColors.Length] * (0.5f + 0.5f * shade));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
