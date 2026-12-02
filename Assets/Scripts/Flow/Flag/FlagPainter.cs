using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Pinta o tecido da bandeira (recorte e campos de cor) numa textura, com 3×3 amostras por pixel
    /// para as bordas diagonais saírem lisas. Os símbolos ficam fora: são sprites por cima.
    /// </summary>
    public static class FlagPainter
    {
        private const int Samples = 3;

        public static Texture2D CreateTexture(int width)
        {
            int height = Mathf.Max(1, Mathf.RoundToInt(width / FlagPatterns.Aspect));
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Bandeira",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
        }

        public static void Paint(Texture2D texture, FlagShape shape, FlagPattern pattern, Color[] fieldColors)
        {
            int width = texture.width;
            int height = texture.height;
            var pixels = new Color32[width * height];
            float step = 1f / Samples;
            float sampleWeight = 1f / (Samples * Samples);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float r = 0f, g = 0f, b = 0f, coverage = 0f;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        float v = (y + (sy + 0.5f) * step) / height;
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            float u = (x + (sx + 0.5f) * step) / width;
                            if (!FlagPatterns.Inside(shape, u, v))
                            {
                                continue;
                            }

                            Color color = fieldColors[FlagPatterns.FieldAt(pattern, u, v)];
                            r += color.r;
                            g += color.g;
                            b += color.b;
                            coverage += sampleWeight;
                        }
                    }

                    if (coverage <= 0f)
                    {
                        // Fora do tecido: alfa zero, mas com a cor do campo vizinho, para o filtro
                        // bilinear não escurecer a borda.
                        Color outside = fieldColors[FlagPatterns.FieldAt(pattern, (x + 0.5f) / width, (y + 0.5f) / height)];
                        outside.a = 0f;
                        pixels[y * width + x] = outside;
                        continue;
                    }

                    // Cor média só das amostras dentro do tecido; a cobertura vira o alfa da borda.
                    float inside = coverage / sampleWeight;
                    pixels[y * width + x] = new Color(r / inside, g / inside, b / inside, coverage);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        /// <summary>Cores dos campos do desenho, tiradas da paleta do catálogo.</summary>
        public static Color[] FieldColors(FlagDesign design, NewGameCatalog catalog)
        {
            var colors = new Color[FlagDesign.MaxFields];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = catalog.FlagColor(design.FieldColors[i]);
            }

            return colors;
        }
    }
}
