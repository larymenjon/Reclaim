using Reclaim.Morale;
using Reclaim.Population;
using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Sobreviventes na estrada procuram uma cidade com casa disponível. De tempos em tempos, se a
    /// colônia tem vaga livre em alguma casa pronta e esperança mínima, uma família chega pela borda
    /// do mapa e ocupa a vaga. Sem casa livre, ninguém vem.
    /// </summary>
    public class ImmigrationSystem : MonoBehaviour
    {
        private SettlementContext _context;
        private MoraleSystem _morale;
        private FamilyPresetData _preset;
        private float _nextCheckAt;

        public void Initialize(SettlementContext context, MoraleSystem morale)
        {
            _context = context;
            _morale = morale;
            _preset = context.Settings.MigrantFamilyPreset != null ? context.Settings.MigrantFamilyPreset : context.Families.DefaultPreset;
            ScheduleNextCheck();
        }

        private void Update()
        {
            if (_context == null || UnityEngine.Time.time < _nextCheckAt)
            {
                return;
            }

            ScheduleNextCheck();
            TryAttractFamily();
        }

        private void ScheduleNextCheck()
        {
            _nextCheckAt = UnityEngine.Time.time + _context.GameHoursToSeconds(_context.Settings.ImmigrationCheckHours);
        }

        private void TryAttractFamily()
        {
            SettlementSettings settings = _context.Settings;
            if (!settings.ImmigrationEnabled || _preset == null || _context.Housing == null || _context.Housing.TotalFreeSlots <= 0)
            {
                return;
            }

            if (_morale != null && _morale.GlobalHope < settings.ImmigrationMinHope)
            {
                return;
            }

            if (Random.value < settings.ImmigrationChance)
            {
                _context.Families.AddFamily(_preset);
            }
        }
    }
}
