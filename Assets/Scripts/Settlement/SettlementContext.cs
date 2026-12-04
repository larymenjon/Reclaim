using Reclaim.Calendar;
using Reclaim.Climate;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Grid;
using Reclaim.Population;
using Reclaim.Research;
using Reclaim.Settlement.AI;
using Reclaim.Work;
using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>Serviços compartilhados pelos moradores: relógio, clima, estoque, grid, caminhos, lugares e regras de horário.</summary>
    public class SettlementContext
    {
        private const float DefaultSecondsPerGameHour = 2f;

        public SettlementSettings Settings;
        public CitizenAISettings AI;
        public SimulationClock Clock;
        public ClimateSystem Climate;
        public ResourceStock Stock;
        public FamilyManager Families;
        public TreeForestrySystem Forestry;
        public GridManager Grid;
        public GridPathfinder Pathfinder;
        public WorkSystem Work;
        public CitizenRoster Roster;
        public SettlementPlaces Places;
        public HousingRegistry Housing;
        public ResearchSystem Research;
        public ResearchCatalog ResearchCatalog;
        public Vector3 CampCenter;

        private float _shelterUntil = -1f;

        public float Hour => Clock != null ? Clock.CurrentDate.DayProgress01 * 24f : 12f;
        public int DayIndex => Clock != null ? Clock.CurrentDate.DayIndex : 0;

        public bool IsWorkTime => Hour >= Settings.WorkStartHour && Hour < Settings.WorkEndHour;

        /// <summary>Janela das obras voluntárias: do início do expediente até uma hora antes de dormir.</summary>
        public bool IsBuildDaylight => Hour >= Settings.WorkStartHour && Hour < Settings.SleepStartHour - 1f;

        /// <summary>Noite: da hora de dormir até uma hora antes do trabalho começar.</summary>
        public bool IsSleepTime => Hour >= Settings.SleepStartHour || Hour < Settings.WorkStartHour - 1f;

        public bool IsChildSleepTime => Hour >= AI.ChildSleepHour || Hour < Settings.WorkStartHour - 1f;

        /// <summary>Fim do expediente até a hora de dormir: hora de conversar na fogueira.</summary>
        public bool IsEvening => Hour >= Settings.WorkEndHour && Hour < Settings.SleepStartHour;

        public float TemperatureCelsius => Climate != null ? Climate.CurrentTemperatureCelsius : 10f;

        /// <summary>Frio extremo ou alerta pedido por evento: todos se recolhem.</summary>
        public bool IsShelterAlert => UnityEngine.Time.time < _shelterUntil || TemperatureCelsius <= AI.ShelterBelowCelsius;

        public float SecondsPerGameHour => Clock != null ? Clock.SecondsPerGameHour : DefaultSecondsPerGameHour;

        public float GameHoursToSeconds(float hours) => hours * SecondsPerGameHour;

        /// <summary>Teto do bônus somado de todas as construções (painéis solares).</summary>
        public const float MaxWorkEfficiencyBonus = 0.25f;

        private readonly System.Collections.Generic.List<Building> _bonusBuildings = new System.Collections.Generic.List<Building>();

        /// <summary>Construção pronta com Work Efficiency Bonus. Desfeita (Z), sai sozinha da conta.</summary>
        public void RegisterEfficiencyBuilding(Building building)
        {
            if (building != null && building.Data.WorkEfficiencyBonus > 0f && !_bonusBuildings.Contains(building))
            {
                _bonusBuildings.Add(building);
            }
        }

        /// <summary>Fração extra de eficiência de trabalho para todos (0 a MaxWorkEfficiencyBonus).</summary>
        public float WorkEfficiencyBonus
        {
            get
            {
                _bonusBuildings.RemoveAll(b => b == null);
                float total = 0f;
                for (int i = 0; i < _bonusBuildings.Count; i++)
                {
                    total += _bonusBuildings[i].Data.WorkEfficiencyBonus;
                }

                return Mathf.Min(total, MaxWorkEfficiencyBonus);
            }
        }

        /// <summary>Manda todos se abrigarem por algumas horas de jogo (nevasca, tempestade). Usado por eventos.</summary>
        public void RequestShelter(float gameHours)
        {
            _shelterUntil = Mathf.Max(_shelterUntil, UnityEngine.Time.time + GameHoursToSeconds(gameHours));
        }

        /// <summary>Ponto dentro de uma construção (pedestres contornam). Estradas e terreno livre passam.</summary>
        public bool IsBlocked(Vector3 worldPoint)
        {
            if (Grid == null || !Grid.TryWorldToGrid(worldPoint, out GridCoordinate cell) || !Grid.TryGetCell(cell, out GridCellData data))
            {
                return false;
            }

            return data.OccupancyType == OccupancyType.Building;
        }

        public bool IsRoad(Vector3 worldPoint)
        {
            return Grid != null && Grid.TryWorldToGrid(worldPoint, out GridCoordinate cell) && Grid.IsRoadCell(cell);
        }
    }

    /// <summary>Onde uma família mora: a barraca do começo ou a casa quando fica pronta.</summary>
    public class FamilyHome
    {
        public Vector3 Position;
        public GameObject Tent;
        public Building House;

        public bool IsHouse => House != null;
    }
}
