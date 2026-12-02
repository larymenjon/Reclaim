using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Gera as formas brancas do Menu e do Novo Jogo (botão chanfrado, bandeira, degradês, brilho e
    /// tracejado) a partir da geometria do Figma. Só cria o que faltar em Assets/UI/Redesign/Formas;
    /// a cor vem da Image que usa a forma.
    /// </summary>
    internal static class RedesignShapes
    {
        private const int Samples = 4;

        // Botão do Figma: canto superior esquerdo e inferior direito cortados (5 × 8 px).
        private const float ChamferX = 5f;
        private const float ChamferY = 8f;

        public static void EnsureAll()
        {
            bool created = false;
            created |= Ensure("Chanfro_9s", 32, 32, (x, y) => Coverage(x, y, ChamferPolygon(32f, 32f), 0f));
            created |= Ensure("ChanfroBorda_9s", 32, 32, (x, y) => Coverage(x, y, ChamferPolygon(32f, 32f), 1f));
            created |= Ensure("Bandeira", 384, 256, (x, y) => Coverage(x, y, FlagPolygon(384f, 256f), 0f));
            created |= Ensure("Borda3px_9s", 16, 16, (x, y) => x < 3 || y < 3 || x >= 13 || y >= 13 ? 1f : 0f);
            created |= Ensure("Gradiente", 256, 4, (x, y) => 1f - x / 255f);
            created |= Ensure("SombraLateral", 256, 4, (x, y) => SideShadow(x / 255f));
            created |= Ensure("Brilho_9s", 64, 64, Glow);
            created |= Ensure("Tracejado", 8, 2, (x, y) => x < 4 ? 1f : 0f);
            created |= Ensure("TracejadoV", 2, 8, (x, y) => y < 4 ? 1f : 0f);

            if (created)
            {
                AssetDatabase.Refresh();
            }
        }

        private static bool Ensure(string name, int width, int height, Func<int, int, float> alpha)
        {
            string path = $"{HudKit.ShapeFolder}/{name}.png";
            if (File.Exists(path))
            {
                return false;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Texture2D começa embaixo; as fórmulas usam y de cima para baixo, como o Figma.
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, height - 1 - y)) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            return true;
        }

        private static Vector2[] ChamferPolygon(float w, float h) => new[]
        {
            new Vector2(ChamferX, 0f), new Vector2(w, 0f), new Vector2(w, h - ChamferY),
            new Vector2(w - ChamferX, h), new Vector2(0f, h), new Vector2(0f, ChamferY)
        };

        // Bandeira do Figma (96 × 64): ponta recortada no meio da borda direita.
        private static Vector2[] FlagPolygon(float w, float h) => new[]
        {
            new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(w * 88f / 96f, h * 0.5f), new Vector2(w, h), new Vector2(0f, h)
        };

        /// <summary>Fração do pixel coberta pelo polígono; com stroke > 0, só a faixa interna dessa largura.</summary>
        private static float Coverage(int px, int py, Vector2[] polygon, float stroke)
        {
            int hits = 0;
            for (int sy = 0; sy < Samples; sy++)
            {
                for (int sx = 0; sx < Samples; sx++)
                {
                    var p = new Vector2(px + (sx + 0.5f) / Samples, py + (sy + 0.5f) / Samples);
                    if (Inside(p, polygon) && (stroke <= 0f || DistanceToEdge(p, polygon) <= stroke))
                    {
                        hits++;
                    }
                }
            }

            return hits / (float)(Samples * Samples);
        }

        private static bool Inside(Vector2 p, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private static float DistanceToEdge(Vector2 p, Vector2[] polygon)
        {
            float best = float.MaxValue;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[j];
                Vector2 ab = polygon[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }

            return best;
        }

        // "Sombra lateral" do menu: 97% de opacidade na borda, 88% a 60% da largura, some no fim.
        private static float SideShadow(float t)
        {
            return t < 0.6f ? Mathf.Lerp(0.97f, 0.88f, t / 0.6f) : Mathf.Lerp(0.88f, 0f, (t - 0.6f) / 0.4f);
        }

        // Halo oco: transparente no miolo (o cartão fica por cima) e esmaecendo para fora.
        private static float Glow(int x, int y)
        {
            const float inner = 24f;
            const float size = 64f;
            float dx = Mathf.Max(inner - (x + 0.5f), (x + 0.5f) - (size - inner), 0f);
            float dy = Mathf.Max(inner - (y + 0.5f), (y + 0.5f) - (size - inner), 0f);
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            if (distance <= 0f)
            {
                return 0f;
            }

            return Mathf.Exp(-(distance * distance) / (2f * 6f * 6f));
        }
    }
}
