using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Geometria da bandeira, toda em coordenadas normalizadas do retângulo 3:2 (u da esquerda para a
    /// direita, v de baixo para cima). Diz a que campo cada ponto pertence, se o ponto está dentro do
    /// recorte e onde ficam os símbolos de cada padrão.
    /// </summary>
    public static class FlagPatterns
    {
        /// <summary>Largura sobre altura de toda bandeira.</summary>
        public const float Aspect = 1.5f;

        public static readonly string[] ShapeNames = { "Retângulo", "Andorinha", "Ponta", "Flâmula", "Serrilhada" };

        public static readonly string[] PatternNames =
        {
            "Lisa", "Dividida", "Dividida", "Diagonal", "Três faixas", "Três faixas", "Faixa", "Cruz", "Cantão"
        };

        private static readonly string[][] FieldNames =
        {
            new[] { "Fundo" },
            new[] { "Esquerda", "Direita" },
            new[] { "Cima", "Baixo" },
            new[] { "Cima", "Baixo" },
            new[] { "Cima", "Meio", "Baixo" },
            new[] { "Esquerda", "Meio", "Direita" },
            new[] { "Fundo", "Faixa" },
            new[] { "Fundo", "Cruz" },
            new[] { "Fundo", "Cantão" }
        };

        // Centro (u, v) e tamanho do símbolo em fração da altura.
        private static readonly Vector3[][] SlotTable =
        {
            new[] { new Vector3(0.5f, 0.5f, 0.56f) },
            new[] { new Vector3(0.25f, 0.5f, 0.4f), new Vector3(0.75f, 0.5f, 0.4f) },
            new[] { new Vector3(0.5f, 0.75f, 0.36f), new Vector3(0.5f, 0.25f, 0.36f) },
            new[] { new Vector3(0.28f, 0.7f, 0.36f), new Vector3(0.72f, 0.3f, 0.36f) },
            new[] { new Vector3(0.5f, 0.5f, 0.28f) },
            new[] { new Vector3(0.5f, 0.5f, 0.42f) },
            new[] { new Vector3(0.5f, 0.5f, 0.3f) },
            new[] { new Vector3(0.5f, 0.5f, 0.32f) },
            new[] { new Vector3(0.225f, 0.75f, 0.34f), new Vector3(0.7f, 0.36f, 0.4f) }
        };

        private const float CrossArm = 0.1f;
        private const float CenterBand = 0.17f;
        private const float CantonWidth = 0.45f;

        public static int FieldCount(FlagPattern pattern) => FieldNames[(int)pattern].Length;

        public static string FieldName(FlagPattern pattern, int field) => FieldNames[(int)pattern][field];

        public static int SlotCount(FlagPattern pattern) => SlotTable[(int)pattern].Length;

        /// <summary>Campo de cor do ponto (u, v).</summary>
        public static int FieldAt(FlagPattern pattern, float u, float v)
        {
            switch (pattern)
            {
                case FlagPattern.DivididaVertical:
                    return u < 0.5f ? 0 : 1;
                case FlagPattern.DivididaHorizontal:
                    return v >= 0.5f ? 0 : 1;
                case FlagPattern.Diagonal:
                    return v > u ? 0 : 1;
                case FlagPattern.TresFaixasHorizontais:
                    return v > 2f / 3f ? 0 : v > 1f / 3f ? 1 : 2;
                case FlagPattern.TresFaixasVerticais:
                    return u < 1f / 3f ? 0 : u < 2f / 3f ? 1 : 2;
                case FlagPattern.FaixaCentral:
                    return Mathf.Abs(v - 0.5f) < CenterBand ? 1 : 0;
                case FlagPattern.Cruz:
                    return Mathf.Abs(v - 0.5f) < CrossArm || Mathf.Abs(u - 0.5f) * Aspect < CrossArm ? 1 : 0;
                case FlagPattern.Cantao:
                    return u < CantonWidth && v > 0.5f ? 1 : 0;
                default:
                    return 0;
            }
        }

        /// <summary>O ponto (u, v) está dentro do recorte do tecido?</summary>
        public static bool Inside(FlagShape shape, float u, float v)
        {
            float fromCenter = Mathf.Abs(v - 0.5f) * 2f;
            switch (shape)
            {
                case FlagShape.Andorinha:
                    return u <= 1f - 0.25f * (1f - fromCenter);
                case FlagShape.Ponta:
                    return u <= 0.8f + 0.2f * (1f - fromCenter);
                case FlagShape.Flamula:
                    return fromCenter <= 1f - u;
                case FlagShape.Serrilhada:
                    float tooth = 1f - Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f) * 2f;
                    return u <= 0.88f + 0.12f * tooth;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Caixa do símbolo em coordenadas normalizadas (anchorMin, anchorMax), já ajustada ao recorte:
        /// na flâmula os símbolos vão para a parte larga e diminuem.
        /// </summary>
        public static Rect SlotRect(FlagShape shape, FlagPattern pattern, int slot)
        {
            Vector3 entry = SlotTable[(int)pattern][slot];
            float widthScale = 1f, sizeScale = 1f, heightScale = 1f;
            switch (shape)
            {
                case FlagShape.Andorinha:
                case FlagShape.Ponta:
                    widthScale = 0.9f;
                    break;
                case FlagShape.Serrilhada:
                    widthScale = 0.94f;
                    break;
                case FlagShape.Flamula:
                    widthScale = 0.6f;
                    sizeScale = 0.72f;
                    heightScale = 0.7f;
                    break;
            }

            float u = entry.x * widthScale;
            float v = 0.5f + (entry.y - 0.5f) * heightScale;
            float height = entry.z * sizeScale;
            float width = height / Aspect;
            return new Rect(u - width / 2f, v - height / 2f, width, height);
        }
    }
}
