using System;
using System.Text;
using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>Recorte do tecido da bandeira.</summary>
    public enum FlagShape
    {
        Retangulo,
        Andorinha,
        Ponta,
        Flamula,
        Serrilhada
    }

    /// <summary>Como o tecido é dividido em campos de cor. Define também onde ficam os símbolos.</summary>
    public enum FlagPattern
    {
        Lisa,
        DivididaVertical,
        DivididaHorizontal,
        Diagonal,
        TresFaixasHorizontais,
        TresFaixasVerticais,
        FaixaCentral,
        Cruz,
        Cantao
    }

    /// <summary>
    /// Bandeira montada pelo jogador: formato, padrão, uma cor da paleta por campo e um símbolo com
    /// cor própria por posição. Cores e símbolos são índices do NewGameCatalog. Campos e posições a
    /// mais que o padrão não usa guardam o valor, para voltar igual se o jogador trocar de padrão.
    /// </summary>
    [Serializable]
    public sealed class FlagDesign
    {
        public const int MaxFields = 3;
        public const int MaxSymbols = 2;
        public const int NoSymbol = -1;

        private const string Version = "1";

        public FlagShape Shape;
        public FlagPattern Pattern;
        public int[] FieldColors = new int[MaxFields];
        public int[] Symbols = new int[MaxSymbols];
        public int[] SymbolColors = new int[MaxSymbols];

        public int FieldCount => FlagPatterns.FieldCount(Pattern);
        public int SymbolCount => FlagPatterns.SlotCount(Pattern);

        public FlagDesign Clone()
        {
            return new FlagDesign
            {
                Shape = Shape,
                Pattern = Pattern,
                FieldColors = (int[])FieldColors.Clone(),
                Symbols = (int[])Symbols.Clone(),
                SymbolColors = (int[])SymbolColors.Clone()
            };
        }

        /// <summary>Prende os índices ao que o catálogo tem. Símbolo vazio continua vazio.</summary>
        public void Clamp(int colorCount, int symbolCount)
        {
            Shape = (FlagShape)Mathf.Clamp((int)Shape, 0, Enum.GetValues(typeof(FlagShape)).Length - 1);
            Pattern = (FlagPattern)Mathf.Clamp((int)Pattern, 0, Enum.GetValues(typeof(FlagPattern)).Length - 1);
            FieldColors = Resized(FieldColors, MaxFields);
            Symbols = Resized(Symbols, MaxSymbols);
            SymbolColors = Resized(SymbolColors, MaxSymbols);

            int lastColor = Mathf.Max(0, colorCount - 1);
            for (int i = 0; i < MaxFields; i++)
            {
                FieldColors[i] = Mathf.Clamp(FieldColors[i], 0, lastColor);
            }

            for (int i = 0; i < MaxSymbols; i++)
            {
                SymbolColors[i] = Mathf.Clamp(SymbolColors[i], 0, lastColor);
                Symbols[i] = Symbols[i] < 0 || symbolCount == 0 ? NoSymbol : Mathf.Min(Symbols[i], symbolCount - 1);
            }
        }

        /// <summary>Texto curto para PlayerPrefs: versão|formato|padrão|cores|símbolos|cores dos símbolos.</summary>
        public string Serialize()
        {
            var text = new StringBuilder();
            text.Append(Version).Append('|').Append((int)Shape).Append('|').Append((int)Pattern).Append('|');
            AppendList(text, FieldColors);
            text.Append('|');
            AppendList(text, Symbols);
            text.Append('|');
            AppendList(text, SymbolColors);
            return text.ToString();
        }

        /// <summary>Lê o texto de Serialize. Texto vazio ou de outra versão devolve null.</summary>
        public static FlagDesign Parse(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            string[] parts = text.Split('|');
            if (parts.Length != 6 || parts[0] != Version
                || !int.TryParse(parts[1], out int shape) || !int.TryParse(parts[2], out int pattern))
            {
                return null;
            }

            return new FlagDesign
            {
                Shape = (FlagShape)shape,
                Pattern = (FlagPattern)pattern,
                FieldColors = ParseList(parts[3], MaxFields, 0),
                Symbols = ParseList(parts[4], MaxSymbols, NoSymbol),
                SymbolColors = ParseList(parts[5], MaxSymbols, 0)
            };
        }

        private static void AppendList(StringBuilder text, int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    text.Append(',');
                }

                text.Append(values[i]);
            }
        }

        private static int[] ParseList(string text, int size, int fallback)
        {
            var values = new int[size];
            string[] items = text.Split(',');
            for (int i = 0; i < size; i++)
            {
                values[i] = i < items.Length && int.TryParse(items[i], out int value) ? value : fallback;
            }

            return values;
        }

        private static int[] Resized(int[] values, int size)
        {
            if (values != null && values.Length == size)
            {
                return values;
            }

            var resized = new int[size];
            for (int i = 0; i < size; i++)
            {
                resized[i] = values != null && i < values.Length ? values[i] : 0;
            }

            return resized;
        }
    }
}
