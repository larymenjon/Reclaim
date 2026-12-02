using System;
using Reclaim.Flow;
using Reclaim.Leaders;
using UnityEngine;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Escolhas em andamento no assistente de Novo Jogo. Cada passo altera um campo e chama
    /// NotifyChanged; o resumo e os passos se redesenham pelo evento Changed.
    /// Só vai para NewGameSettings no Começar.
    /// </summary>
    public sealed class NewGameDraft
    {
        public const int MaxColonyNameLength = 16;

        public NewGameDraft(NewGameCatalog catalog)
        {
            Catalog = catalog;
            Leader = Clamp(NewGameSettings.GetLeaderIndex(catalog.DefaultLeader), catalog.LeaderCount);
            Map = Clamp(NewGameSettings.GetMapIndex(catalog.DefaultMap), catalog.MapCount);
            Difficulty = Clamp(NewGameSettings.GetDifficultyIndex(catalog.DefaultDifficulty), catalog.DifficultyCount);
            FlagColor = Clamp(NewGameSettings.FlagBackgroundIndex, catalog.FlagColorCount);
            FlagSymbol = Clamp(NewGameSettings.FlagSymbolIndex, catalog.FlagSymbolCount);
            ColonyName = NewGameSettings.CityName;
            Sandbox = NewGameSettings.Sandbox;
        }

        public event Action Changed;

        public NewGameCatalog Catalog { get; }
        public int Leader { get; private set; }
        public int Map { get; private set; }
        public int Difficulty { get; private set; }
        public int FlagColor { get; private set; }
        public int FlagSymbol { get; private set; }
        public string ColonyName { get; private set; }
        public bool Sandbox { get; private set; }

        public LeaderData LeaderData => Catalog.Leader(Leader);
        public NewGameMap MapData => Catalog.Map(Map);
        public DifficultyDefinition DifficultyData => Catalog.Difficulty(Difficulty);

        /// <summary>Risco de 1 a 5: 1 + risco da dificuldade + risco do mapa (regra do Figma).</summary>
        public int Risk => Mathf.Clamp(1 + (DifficultyData != null ? DifficultyData.Risk : 0) + (MapData != null ? MapData.Risk : 0), 1, 5);

        public void SetLeader(int index) => Apply(() => Leader = Clamp(index, Catalog.LeaderCount));
        public void SetMap(int index) => Apply(() => Map = Clamp(index, Catalog.MapCount));
        public void SetDifficulty(int index) => Apply(() => Difficulty = Clamp(index, Catalog.DifficultyCount));
        public void SetFlagColor(int index) => Apply(() => FlagColor = Clamp(index, Catalog.FlagColorCount));
        public void SetFlagSymbol(int index) => Apply(() => FlagSymbol = Clamp(index, Catalog.FlagSymbolCount));
        public void SetSandbox(bool value) => Apply(() => Sandbox = value);

        public void SetColonyName(string value)
        {
            string trimmed = string.IsNullOrWhiteSpace(value) ? NewGameSettings.DefaultCityName : value.Trim();
            Apply(() => ColonyName = trimmed.Length > MaxColonyNameLength ? trimmed.Substring(0, MaxColonyNameLength) : trimmed);
        }

        public void Save()
        {
            NewGameSettings.SetLeaderIndex(Leader);
            NewGameSettings.SetMapIndex(Map);
            NewGameSettings.SetDifficultyIndex(Difficulty);
            NewGameSettings.CityName = ColonyName;
            NewGameSettings.FlagBackgroundIndex = FlagColor;
            NewGameSettings.FlagSymbolColorIndex = FlagColor;
            NewGameSettings.FlagSymbolIndex = FlagSymbol;
            NewGameSettings.Sandbox = Sandbox;
            NewGameSettings.Save();
        }

        private void Apply(Action change)
        {
            change();
            Changed?.Invoke();
        }

        private static int Clamp(int value, int count) => Mathf.Clamp(value, 0, Mathf.Max(0, count - 1));
    }
}
