using System.Collections.Generic;
using System.Text;
using Reclaim.Calendar;
using Reclaim.Construction;
using Reclaim.Input;
using Reclaim.Population;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Coordena o que acontece com os moradores como grupo: greve sorteada a cada manhã, enterro e
    /// luto depois de uma morte, avisos de nascimento, chegada, mudança e partida, sobrenome de cada
    /// família e a depuração (tecla do CitizenAISettings, F3 por padrão).
    /// No Inspector, durante o Play, o menu de contexto (três pontinhos) tem atalhos para testar cada cenário.
    /// </summary>
    public class CitizenDirector : MonoBehaviour
    {
        private const float DebugLabelHeight = 2.3f;
        private const float DebugLabelWidth = 190f;

        [Header("Testes (opcional, usado pelos atalhos do menu de contexto)")]
        [Tooltip("Preset usado pelo atalho de chegada de migrantes. Vazio = não testa chegada.")]
        [SerializeField] private FamilyPresetData testMigrantPreset;
        [SerializeField, Min(1f)] private float testShelterHours = 6f;

        private readonly Dictionary<Family, string> _surnames = new Dictionary<Family, string>();
        private readonly Dictionary<CitizenActivity, int> _activityCounts = new Dictionary<CitizenActivity, int>();
        private SettlementContext _context;
        private GUIStyle _labelStyle;
        private bool _showDebug;

        public void Initialize(SettlementContext context)
        {
            _context = context;
            _showDebug = context.AI.ShowDebugOnStart;
            SettlementNotices.ReportsDeaths = true;

            if (_context.Clock != null)
            {
                _context.Clock.OnDayStarted += HandleDayStarted;
            }
        }

        private void OnDestroy()
        {
            SettlementNotices.ReportsDeaths = false;
            if (_context != null && _context.Clock != null)
            {
                _context.Clock.OnDayStarted -= HandleDayStarted;
            }
        }

        private void Update()
        {
            if (_context != null && PointerInput.KeyPressedThisFrame(_context.AI.DebugToggleKey))
            {
                _showDebug = !_showDebug;
            }
        }

        // ---------- Identidade ----------

        public string SurnameFor(Family family)
        {
            if (!_surnames.TryGetValue(family, out string surname))
            {
                surname = CitizenNames.PickSurname(_context.AI);
                _surnames[family] = surname;
            }

            return surname;
        }

        public string FamilyLabel(Family family) => "Família " + SurnameFor(family);

        // ---------- Acontecimentos ----------

        /// <summary>Um morador morreu: túmulo no cemitério e luto para quem ficou da família.</summary>
        public void HandleDeath(Citizen dead)
        {
            if (dead == null)
            {
                return;
            }

            Vector3 grave = BuryAndGetGrave(dead);
            IReadOnlyList<Citizen> family = _context.Roster.OfFamily(dead.Family);
            for (int i = 0; i < family.Count; i++)
            {
                if (family[i] != null && family[i] != dead)
                {
                    family[i].StartMourning(grave, MournSeconds);
                }
            }

            SettlementNotices.Post(SettlementNoticeKind.Critical, "Luto", $"{dead.FullName} morreu");
        }

        /// <summary>A família inteira morreu: um túmulo para cada um e alguns vizinhos vão ao enterro.</summary>
        public void HandleFamilyExtinct(Family family, List<Citizen> dead)
        {
            Vector3 lastGrave = Vector3.zero;
            for (int i = 0; i < dead.Count; i++)
            {
                if (dead[i] != null)
                {
                    lastGrave = BuryAndGetGrave(dead[i]);
                }
            }

            if (dead.Count > 0)
            {
                SendFuneralMourners(family, lastGrave);
            }

            SettlementNotices.Post(SettlementNoticeKind.Critical, "Luto", $"Não restou ninguém da {FamilyLabel(family)}");
        }

        public void HandleBirth(Citizen child)
        {
            SettlementNotices.Post(SettlementNoticeKind.Good, "Nascimento", $"{child.FirstName} nasceu na {FamilyLabel(child.Family)}");
        }

        /// <summary>Família nova chegando. Com casa, veio atraída pela vaga; sem casa, vai para uma barraca.</summary>
        public void HandleArrival(Family family, Building house)
        {
            string message = house != null
                ? $"A {FamilyLabel(family)} soube que havia casa livre e veio morar aqui"
                : $"A {FamilyLabel(family)} está chegando ao acampamento";
            SettlementNotices.Post(SettlementNoticeKind.Info, "Chegada", message);
        }

        public void HandleMoveIn(Family family, Building house)
        {
            string place = house != null && house.Data != null ? house.Data.DisplayName.ToLowerInvariant() : "casa nova";
            SettlementNotices.Post(SettlementNoticeKind.Good, "Moradia", $"A {FamilyLabel(family)} se mudou para a {place}");
        }

        public void HandleFamilyLeft(Family family)
        {
            SettlementNotices.Post(SettlementNoticeKind.Warning, "Partida", $"A {FamilyLabel(family)} deixou a colônia");
        }

        // ---------- Greve ----------

        private void HandleDayStarted(CalendarDate date)
        {
            int strikers = 0;
            IReadOnlyList<Citizen> all = _context.Roster.All;
            for (int i = 0; i < all.Count; i++)
            {
                Citizen citizen = all[i];
                if (citizen == null)
                {
                    continue;
                }

                bool unhappy = citizen.IsAdult && citizen.HasJob && citizen.Family.Morale < _context.AI.StrikeMoraleThreshold;
                citizen.IsOnStrike = unhappy && Random.value < _context.AI.StrikeChancePerDay;
                if (citizen.IsOnStrike)
                {
                    strikers++;
                }
            }

            if (strikers > 0)
            {
                string message = strikers == 1 ? "1 trabalhador se recusou a trabalhar hoje" : $"{strikers} trabalhadores se recusaram a trabalhar hoje";
                SettlementNotices.Post(SettlementNoticeKind.Warning, "Moral baixa", message);
            }
        }

        // ---------- Interno ----------

        private float MournSeconds => _context.GameHoursToSeconds(_context.AI.MournHours);

        private Vector3 BuryAndGetGrave(Citizen dead)
        {
            Cemetery cemetery = _context.Places != null ? _context.Places.Cemetery : null;
            return cemetery != null ? cemetery.AddGrave(dead.FullName) : dead.transform.position;
        }

        private void SendFuneralMourners(Family deadFamily, Vector3 grave)
        {
            int needed = _context.AI.FuneralMourners;
            IReadOnlyList<Citizen> all = _context.Roster.All;
            int start = Random.Range(0, Mathf.Max(1, all.Count));
            for (int i = 0; i < all.Count && needed > 0; i++)
            {
                Citizen candidate = all[(start + i) % all.Count];
                if (candidate == null || !candidate.IsAdult || candidate.Family == deadFamily)
                {
                    continue;
                }

                candidate.StartMourning(grave, _context.AI.GraveVisitSeconds * 2f);
                needed--;
            }
        }

        // ---------- Atalhos de teste (Inspector > menu de contexto, em Play) ----------

        [ContextMenu("Testar: nevasca (todos se abrigam)")]
        private void TestShelter()
        {
            _context?.RequestShelter(testShelterHours);
        }

        [ContextMenu("Testar: morte de um morador")]
        private void TestDeath()
        {
            Family family = RandomFamily();
            family?.LoseMembers(1);
        }

        [ContextMenu("Testar: doença numa família")]
        private void TestSickness()
        {
            RandomFamily()?.SetSick(true);
        }

        [ContextMenu("Testar: greve geral (moral baixa hoje)")]
        private void TestStrike()
        {
            if (_context == null)
            {
                return;
            }

            foreach (Citizen citizen in _context.Roster.All)
            {
                if (citizen != null && citizen.IsAdult && citizen.HasJob)
                {
                    citizen.IsOnStrike = true;
                    citizen.Rethink();
                }
            }
        }

        [ContextMenu("Testar: chegada de migrantes")]
        private void TestArrival()
        {
            if (_context == null || testMigrantPreset == null)
            {
                Debug.LogWarning("[CitizenDirector] Arraste um FamilyPreset em Test Migrant Preset para testar a chegada.", this);
                return;
            }

            _context.Families.AddFamily(testMigrantPreset);
        }

        private Family RandomFamily()
        {
            if (_context == null || _context.Families == null || _context.Families.FamilyCount == 0)
            {
                return null;
            }

            IReadOnlyList<Family> families = _context.Families.Families;
            return families[Random.Range(0, families.Count)];
        }

        // ---------- Depuração ----------

        private void OnGUI()
        {
            if (!_showDebug || _context == null)
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            EnsureStyle();
            _activityCounts.Clear();

            IReadOnlyList<Citizen> all = _context.Roster.All;
            for (int i = 0; i < all.Count; i++)
            {
                Citizen citizen = all[i];
                if (citizen == null)
                {
                    continue;
                }

                _activityCounts.TryGetValue(citizen.Activity, out int count);
                _activityCounts[citizen.Activity] = count + 1;
                DrawCitizenLabel(camera, citizen);
            }

            DrawSummary();
        }

        private void DrawCitizenLabel(Camera camera, Citizen citizen)
        {
            Vector3 screen = camera.WorldToScreenPoint(citizen.transform.position + Vector3.up * DebugLabelHeight);
            if (screen.z <= 0f)
            {
                return;
            }

            string flags = (citizen.IsOnStrike ? " greve" : "") + (citizen.IsBedridden ? " cama" : "") + (citizen.IsMourning ? " luto" : "");
            string text = $"{citizen.FirstName}: {CitizenActivityNames.Display(citizen.Activity)}\n"
                          + $"calor {citizen.Warmth:0}  energia {citizen.Energy:0}{flags}";
            Rect rect = new Rect(screen.x - DebugLabelWidth * 0.5f, Screen.height - screen.y - 30f, DebugLabelWidth, 34f);
            GUI.Label(rect, text, _labelStyle);
        }

        private void DrawSummary()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("IA DOS MORADORES (").Append(_context.AI.DebugToggleKey).Append(")\n");
            builder.Append($"{_context.Hour:00.0}h  {_context.TemperatureCelsius:0} °C");
            if (_context.IsShelterAlert)
            {
                builder.Append("  ABRIGO");
            }

            builder.Append('\n');
            foreach (KeyValuePair<CitizenActivity, int> pair in _activityCounts)
            {
                builder.Append(CitizenActivityNames.Display(pair.Key)).Append(": ").Append(pair.Value).Append('\n');
            }

            GUI.Box(new Rect(Screen.width - 270f, 90f, 250f, 40f + _activityCounts.Count * 18f), GUIContent.none);
            GUI.Label(new Rect(Screen.width - 262f, 94f, 240f, 40f + _activityCounts.Count * 18f), builder.ToString(), _labelStyle);
        }

        private void EnsureStyle()
        {
            if (_labelStyle != null)
            {
                return;
            }

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.UpperLeft,
                richText = false
            };
            _labelStyle.normal.textColor = Color.white;
        }
    }
}
