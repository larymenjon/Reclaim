using System;
using System.Collections.Generic;
using Reclaim.Gameplay;
using Reclaim.Grid;
using Reclaim.Input;
using Reclaim.Work;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Painel do morador. Com nenhuma ferramenta ativa, clicar num morador mostra nome, família,
    /// o que está fazendo, ofício, moradia, calor, energia e as necessidades da família.
    /// A escolha do morador é feita na tela (o mais perto do cursor), então funciona em qualquer zoom.
    /// </summary>
    public class CitizenInspectorPanel : MonoBehaviour
    {
        private const float PickRadiusPixels = 36f;
        private const float BodyCenterHeight = 0.9f;
        private const float RefreshInterval = 0.25f;
        private const float PanelWidth = 380f;
        private const float BarRowHeight = 30f;

        private static readonly Color PanelColor = new Color32(0x19, 0x1A, 0x17, 0xF0);
        private static readonly Color BorderColor = new Color32(0x44, 0x45, 0x3E, 0xFF);
        private static readonly Color TextPrimary = new Color32(0xEC, 0xE7, 0xDA, 0xFF);
        private static readonly Color TextSecondary = new Color32(0xB3, 0xAE, 0x9F, 0xFF);
        private static readonly Color GoodColor = new Color32(0x67, 0xA8, 0x52, 0xFF);
        private static readonly Color WarningColor = new Color32(0xE0, 0xA8, 0x3A, 0xFF);
        private static readonly Color CriticalColor = new Color32(0xCF, 0x4A, 0x3C, 0xFF);

        private sealed class Bar
        {
            public RectTransform Fill;
            public Image FillImage;
            public TMP_Text Value;
        }

        private readonly List<Bar> _bars = new List<Bar>();
        private SettlementContext _context;
        private CitizenDirector _director;
        private InputHandler _input;
        private ToolModeController _tools;
        private TMP_FontAsset _font;
        private Citizen _selected;
        private RectTransform _panel;
        private TMP_Text _name;
        private TMP_Text _subtitle;
        private TMP_Text _details;
        private TMP_Text _flags;
        private float _nextRefresh;

        public void Initialize(SettlementContext context, CitizenDirector director, InputHandler input, ToolModeController tools)
        {
            _context = context;
            _director = director;
            _input = input;
            _tools = tools;
            _font = ResolveHudFont();

            BuildCanvas();
            Select(null);

            if (_input != null)
            {
                _input.OnPrimaryPressed += HandlePrimaryPressed;
            }
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.OnPrimaryPressed -= HandlePrimaryPressed;
            }
        }

        private void Update()
        {
            if (_selected == null)
            {
                if (_panel != null && _panel.gameObject.activeSelf)
                {
                    Select(null);
                }

                return;
            }

            if (PointerInput.KeyPressedThisFrame(Key.Escape) || _tools != null && _tools.CurrentMode != GameMode.None)
            {
                Select(null);
                return;
            }

            if (UnityEngine.Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = UnityEngine.Time.unscaledTime + RefreshInterval;
                Refresh();
            }
        }

        // ---------- Seleção ----------

        private void HandlePrimaryPressed(GridCoordinate cell, Vector3 worldPoint)
        {
            if (_tools != null && _tools.CurrentMode != GameMode.None)
            {
                return;
            }

            Select(PickUnderPointer(_context.Roster));
        }

        /// <summary>Morador visível mais perto do cursor na tela, ou nulo. Usado também pelo painel da construção.</summary>
        public static Citizen PickUnderPointer(CitizenRoster roster)
        {
            Camera camera = Camera.main;
            if (camera == null || roster == null)
            {
                return null;
            }

            Vector2 pointer = PointerInput.Position;
            Citizen best = null;
            float bestSqr = PickRadiusPixels * PickRadiusPixels;
            IReadOnlyList<Citizen> all = roster.All;
            for (int i = 0; i < all.Count; i++)
            {
                Citizen citizen = all[i];
                if (citizen == null || citizen.IsInside)
                {
                    continue;
                }

                Vector3 screen = camera.WorldToScreenPoint(citizen.transform.position + Vector3.up * BodyCenterHeight);
                if (screen.z <= 0f)
                {
                    continue;
                }

                float sqr = ((Vector2)screen - pointer).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = citizen;
                }
            }

            return best;
        }

        private void Select(Citizen citizen)
        {
            if (_selected != null)
            {
                _selected.SetSelected(false);
            }

            _selected = citizen;
            if (_panel == null)
            {
                return;
            }

            _panel.gameObject.SetActive(citizen != null);
            if (citizen == null)
            {
                return;
            }

            citizen.SetSelected(true);
            Refresh();
        }

        // ---------- Conteúdo ----------

        private void Refresh()
        {
            Citizen citizen = _selected;
            _name.text = citizen.FullName;
            _subtitle.text = $"{KindLabel(citizen.Kind)}  |  {_director.FamilyLabel(citizen.Family)}";
            _details.text = $"Fazendo: {CitizenActivityNames.Display(citizen.Activity)}\n"
                            + $"Ofício: {(citizen.IsAdult ? JobTypeNames.Display(citizen.Job) : "Criança, não trabalha")}\n"
                            + $"Moradia: {HomeLabel(citizen)}\n"
                            + $"Formação: {(citizen.IsEducated ? "Formado" : $"Conhecimento {citizen.Knowledge:0}%")}";

            SetBar(0, citizen.Warmth, false);
            SetBar(1, citizen.Energy, false);
            SetBar(2, citizen.Family.Hunger, true);
            SetBar(3, citizen.Family.Health, false);
            SetBar(4, citizen.Family.Morale, false);

            _flags.text = FlagsLabel(citizen);
        }

        private void SetBar(int index, float value, bool higherIsWorse)
        {
            Bar bar = _bars[index];
            float value01 = Mathf.Clamp01(value / 100f);
            bar.Fill.anchorMax = new Vector2(value01, 1f);
            float goodness = higherIsWorse ? 1f - value01 : value01;
            bar.FillImage.color = goodness < 0.3f ? CriticalColor : goodness < 0.55f ? WarningColor : GoodColor;
            bar.Value.text = Mathf.RoundToInt(value).ToString();
        }

        private static string KindLabel(CitizenKind kind)
        {
            switch (kind)
            {
                case CitizenKind.Man: return "Homem";
                case CitizenKind.Woman: return "Mulher";
                default: return "Criança";
            }
        }

        private static string HomeLabel(Citizen citizen)
        {
            if (citizen.Home == null)
            {
                return "Sem moradia";
            }

            if (citizen.Home.IsHouse)
            {
                return citizen.Home.House.Data != null ? citizen.Home.House.Data.DisplayName : "Casa";
            }

            return "Barraca (desabrigado)";
        }

        private static string FlagsLabel(Citizen citizen)
        {
            List<string> flags = new List<string>();
            if (citizen.Family.IsSick)
            {
                flags.Add(citizen.IsBedridden ? "Doente, de cama" : "Família doente");
            }

            if (citizen.IsOnStrike)
            {
                flags.Add("Em greve");
            }

            if (citizen.IsMourning)
            {
                flags.Add("De luto");
            }

            if (citizen.IsCold)
            {
                flags.Add("Com frio");
            }

            if (citizen.IsExhausted)
            {
                flags.Add("Exausto");
            }

            return flags.Count == 0 ? "" : string.Join("  |  ", flags);
        }

        // ---------- Construção da interface ----------

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("CitizenInspectorCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            string[] barLabels = { "Calor", "Energia", "Fome", "Saúde", "Moral" };
            float height = 234f + barLabels.Length * BarRowHeight;

            _panel = NewRect("Panel", canvasObject.transform);
            _panel.anchorMin = _panel.anchorMax = new Vector2(1f, 1f);
            _panel.pivot = new Vector2(1f, 1f);
            _panel.anchoredPosition = new Vector2(-32f, -150f);
            _panel.sizeDelta = new Vector2(PanelWidth, height);
            Image border = _panel.gameObject.AddComponent<Image>();
            border.color = BorderColor;

            RectTransform body = NewRect("Body", _panel);
            Stretch(body, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            body.gameObject.AddComponent<Image>().color = PanelColor;

            _name = NewText("Name", body, 30f, FontStyles.Bold, TextPrimary);
            Place(_name.rectTransform, 16f, 12f, 50f, 36f);
            _subtitle = NewText("Subtitle", body, 18f, FontStyles.Normal, TextSecondary);
            Place(_subtitle.rectTransform, 16f, 48f, 16f, 24f);
            _details = NewText("Details", body, 19f, FontStyles.Normal, TextPrimary);
            Place(_details.rectTransform, 16f, 80f, 16f, 100f);

            for (int i = 0; i < barLabels.Length; i++)
            {
                _bars.Add(BuildBar(body, barLabels[i], 188f + i * BarRowHeight));
            }

            _flags = NewText("Flags", body, 17f, FontStyles.Italic, WarningColor);
            Place(_flags.rectTransform, 16f, 194f + barLabels.Length * BarRowHeight, 16f, 26f);

            BuildCloseButton(body);
        }

        private Bar BuildBar(RectTransform parent, string label, float top)
        {
            TMP_Text name = NewText("Label_" + label, parent, 17f, FontStyles.Normal, TextSecondary);
            Place(name.rectTransform, 16f, top, PanelWidth - 110f, 22f);

            RectTransform track = NewRect("Track_" + label, parent);
            track.anchorMin = track.anchorMax = new Vector2(0f, 1f);
            track.pivot = new Vector2(0f, 1f);
            track.anchoredPosition = new Vector2(100f, -top - 6f);
            track.sizeDelta = new Vector2(PanelWidth - 170f, 10f);
            track.gameObject.AddComponent<Image>().color = BorderColor;

            RectTransform fill = NewRect("Fill", track);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.5f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.gameObject.AddComponent<Image>();

            TMP_Text value = NewText("Value_" + label, parent, 17f, FontStyles.Bold, TextPrimary);
            value.alignment = TextAlignmentOptions.Right;
            Place(value.rectTransform, PanelWidth - 66f, top, 16f, 22f);

            return new Bar { Fill = fill, FillImage = fillImage, Value = value };
        }

        private void BuildCloseButton(RectTransform parent)
        {
            RectTransform rect = NewRect("Close", parent);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-10f, -10f);
            rect.sizeDelta = new Vector2(34f, 34f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = BorderColor;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => Select(null));

            TMP_Text label = NewText("X", rect, 20f, FontStyles.Bold, TextPrimary);
            label.text = "X";
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
        }

        private TMP_Text NewText(string name, Transform parent, float size, FontStyles style, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null)
            {
                text.font = _font;
            }

            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            text.text = name.StartsWith("Label_") ? name.Substring(6) : "";
            return text;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        /// <summary>Ancora no topo, esticado na largura, com margens à esquerda e direita e altura fixa.</summary>
        private static void Place(RectTransform rect, float left, float top, float right, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>
        /// Usa a fonte Barlow da HUD do redesign quando ela está carregada: as fontes SDF antigas
        /// só têm ASCII e não desenham acentos.
        /// </summary>
        private static TMP_FontAsset ResolveHudFont()
        {
            TMP_FontAsset fallback = null;
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font == null || font.name.IndexOf("Barlow", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (font.name.IndexOf("SemiBold", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return font;
                }

                fallback ??= font;
            }

            return fallback;
        }
    }
}
