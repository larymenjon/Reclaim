using TMPro;
using UnityEngine;
using Reclaim.UI.Hud;
using UnityEngine.UI;

namespace Reclaim.Construction
{
    /// <summary>
    /// Barra de progresso sobre a obra com os segundos que faltam.
    /// Tem tamanho constante na tela, em qualquer zoom, e some quando a construção termina.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuildingConstructionProgressUI : MonoBehaviour
    {
        private static readonly Vector2 CanvasSize = new Vector2(240f, 58f);

        [SerializeField, Min(0f)] private float heightMargin = 0.8f;
        [SerializeField, Min(0f)] private float minimumHeight = 2f;
        [Tooltip("Largura aproximada da barra na tela, em pixels.")]
        [SerializeField, Min(20f)] private float widthOnScreen = 150f;

        private Building _building;
        private Canvas _canvas;
        private Image _fillImage;
        private RectTransform _fillRect;
        private TMP_Text _label;
        private Color _barColor;
        private Color _warningColor;
        private Color _textColor;
        private Camera _camera;

        private void Awake()
        {
            _building = GetComponent<Building>();
            if (_building == null)
            {
                enabled = false;
                return;
            }

            CreateUi();
            Refresh(_building.ConstructionProgress01);
        }

        private void OnEnable()
        {
            if (_building != null)
            {
                _building.OnConstructionProgressChanged += HandleProgressChanged;
            }
        }

        private void OnDisable()
        {
            if (_building != null)
            {
                _building.OnConstructionProgressChanged -= HandleProgressChanged;
            }
        }

        private void LateUpdate()
        {
            if (_canvas == null || !_canvas.gameObject.activeSelf)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    return;
                }
            }

            Transform canvasTransform = _canvas.transform;
            float height = Mathf.Max(minimumHeight, _building.VisualHeight + heightMargin);
            canvasTransform.position = transform.position + Vector3.up * height;
            canvasTransform.rotation = _camera.transform.rotation;
            canvasTransform.localScale = Vector3.one * ScaleForConstantScreenSize();
        }

        private void HandleProgressChanged(Building building, float progress01)
        {
            Refresh(progress01);
        }

        private void Refresh(float progress01)
        {
            if (_canvas == null)
            {
                return;
            }

            bool inProgress = progress01 < 1f && !_building.IsConstructionComplete;
            _canvas.gameObject.SetActive(inProgress);
            if (!inProgress)
            {
                return;
            }

            _fillRect.anchorMax = new Vector2(Mathf.Clamp01(progress01), 1f);
            bool stalled = _building.RequiresLabor && _building.ActiveBuilders == 0;
            _fillImage.color = stalled ? _warningColor : _barColor;
            _label.color = stalled ? _warningColor : _textColor;
            _label.text = LabelFor(_building);
        }

        private static string LabelFor(Building building)
        {
            if (!building.RequiresLabor)
            {
                return $"{Mathf.CeilToInt(building.ConstructionSecondsRemaining)} s";
            }

            if (building.ActiveBuilders == 0)
            {
                return "sem construtores";
            }

            return $"{Mathf.CeilToInt(building.ConstructionSecondsRemaining)} s · {building.ActiveBuilders}/{building.MaxBuilders} construtores";
        }

        /// <summary>Escala do canvas para a barra ocupar sempre ~widthOnScreen pixels, perto ou longe.</summary>
        private float ScaleForConstantScreenSize()
        {
            float worldPerPixel;
            if (_camera.orthographic)
            {
                worldPerPixel = 2f * _camera.orthographicSize / Screen.height;
            }
            else
            {
                float distance = Vector3.Dot(_canvas.transform.position - _camera.transform.position, _camera.transform.forward);
                worldPerPixel = 2f * Mathf.Max(0.1f, distance) * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
            }

            return worldPerPixel * widthOnScreen / CanvasSize.x;
        }

        private void CreateUi()
        {
            HudStyle style = HudStyle.Current;
            HudTheme theme = style != null ? style.Theme : null;
            _barColor = theme != null ? theme.Progress : new Color32(0xB9, 0xC4, 0x6A, 0xFF);
            _warningColor = theme != null ? theme.Warning : new Color32(0xE3, 0xA6, 0x34, 0xFF);
            _textColor = theme != null ? theme.TextPrimary : new Color32(0xEC, 0xE7, 0xDA, 0xFF);
            Color panel = theme != null ? theme.PanelRaised : new Color32(0x22, 0x23, 0x1F, 0xFF);
            Color sunken = theme != null ? theme.PanelSunken : new Color32(0x12, 0x13, 0x11, 0xFF);
            Color borderColor = theme != null ? theme.Border : new Color32(0x44, 0x45, 0x3E, 0xFF);

            GameObject canvasObject = new GameObject("ConstructionProgressCanvas", typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.GetComponent<RectTransform>().sizeDelta = CanvasSize;

            // Cartão da HUD: fundo elevado com borda de 1 px, texto em cima e barra fina embaixo.
            CreateImage("Fundo", canvasObject.transform, new Color(panel.r, panel.g, panel.b, 0.94f), null);
            if (style != null && style.Border != null)
            {
                Image border = CreateImage("Borda", canvasObject.transform, borderColor, style.Border);
                border.type = Image.Type.Sliced;
                border.pixelsPerUnitMultiplier = 0.5f;
            }

            RectTransform track = CreateImage("Barra", canvasObject.transform, sunken, null).rectTransform;
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.offsetMin = new Vector2(12f, 10f);
            track.offsetMax = new Vector2(-12f, 20f);

            _fillImage = CreateImage("Preenchimento", track, _barColor, null);
            _fillRect = _fillImage.rectTransform;

            _label = CreateLabel(canvasObject.transform, style, _textColor);
        }

        private static Image CreateImage(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateLabel(Transform parent, HudStyle style, Color color)
        {
            GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(12f, 26f);
            rect.offsetMax = new Vector2(-12f, -6f);

            TMP_Text label = go.GetComponent<TMP_Text>();
            if (style != null && style.SemiBold != null)
            {
                label.font = style.SemiBold;
            }

            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 22f;
            // Textos longos ("42 s · 2/3 construtores") encolhem para caber na placa.
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 22f;
            label.characterSpacing = 6f;
            label.fontStyle = FontStyles.UpperCase;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }
    }
}
