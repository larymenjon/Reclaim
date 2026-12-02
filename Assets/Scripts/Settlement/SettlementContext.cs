using Reclaim.Calendar;
using Reclaim.Climate;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Grid;
using Reclaim.Population;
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
        public Vector3 CampCenter;

        private float _shelterUntil = -1f;

        public float Hour => Clock != null ? Clock.CurrentDate.DayProgress01 * 24f : 12f;
        public int DayIndex => Clock != null ? Clock.CurrentDate.DayIndex : 0;

        public bool IsWorkTime => Hour >= Settings.WorkStartHour && Hour < Settings.WorkEndHour;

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

        /// <summary>Tinha casa e ela deixou de existir (desfeita com Z). A referência ainda aponta para o objeto destruído.</summary>
        public bool LostHouse => !ReferenceEquals(House, null) && House == null;
    }
}
