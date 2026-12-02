using System.Collections.Generic;
using Reclaim.Flow;
using Reclaim.UI.Layout;
using Reclaim.UI.NewGame;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Reclaim.EditorTools.RedesignScene;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Menu Reclaim > Criar Novo Jogo do redesign. Monta na cena NewGameSetup o assistente "02 · Novo jogo"
    /// do Figma (Líder, Colônia, Mapa, Dificuldade e o resumo da partida), cria o catálogo se faltar
    /// e desliga a UI antiga. Rodar de novo recria do zero.
    /// </summary>
    public static class NewGameRedesignBuilder
    {
        private const string RootName = "Novo Jogo Redesign";
        private const float ContentWidth = 1296f;
        private const float PortraitAspect = 280f / 370f;
        private const float MapArtAspect = 1.5f;
        private const int ThumbnailCount = 7;
        private const float FlagPreviewWidth = 400f;
        private const float FieldsWidth = 640f;
        private const float PaletteSwatch = 40f;
        private const float SymbolCell = 44f;
        private const int SymbolColumns = 12;
        private static readonly Vector2 ThumbSize = new Vector2(64f, 48f);

        [MenuItem("Reclaim/Criar Novo Jogo do redesign")]
        public static void Build()
        {
            HudKit kit = Prepare(RootName);
            if (kit == null)
            {
                return;
            }

            NewGameCatalog catalog = NewGameContentCreator.EnsureCatalog(kit);
            RectTransform root = CreateCanvas(RootName);
            HudKit.Stretch(Fill(kit, root, "Fundo", kit.Theme.PanelSunken).rectTransform);

            RectTransform content = At(HudKit.Rect("Conteúdo", root), 0f, 110f, 1440f, 860f);
            NewGameStepView[] steps =
            {
                BuildLeaderStep(kit, content),
                BuildColonyStep(kit, content, catalog),
                BuildMapStep(kit, content),
                BuildDifficultyStep(kit, content)
            };

            for (int i = 1; i < steps.Length; i++)
            {
                steps[i].gameObject.SetActive(false);
            }

            WizardStepView[] indicators = BuildTopBar(kit, root);
            NewGameSummaryView summary = BuildSummary(kit, root);
            NewGameWizard wizard = root.gameObject.AddComponent<NewGameWizard>();
            BuildFooter(kit, root, wizard);

            Wire(wizard, ("catalog", catalog), ("summary", summary));
            WireArray(wizard, "steps", steps);
            WireArray(wizard, "indicators", indicators);

            Finish(root, "Criar Novo Jogo do redesign", typeof(NewGameSetupManager), typeof(NewGameSetupSelectionUI),
                typeof(CharacterSelectionUI), typeof(FlagCreationUI), typeof(MapTooltipTrigger));
        }

        // ---------- Topo e rodapé ----------

        private static WizardStepView[] BuildTopBar(HudKit kit, RectTransform root)
        {
            RectTransform top = At(HudKit.Rect("Topo", root), 0f, 0f, 1920f, 110f);
            HorizontalLine(kit, top, 0f, kit.Theme.BorderSubtle);

            TextMeshProUGUI logo = kit.Text(top, "Logo", "Reclaim", kit.Black, 44f, kit.Theme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, 2f, upperCase: true);
            HudKit.Place(logo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(300f, 46f));
            // A linha da fonte é mais alta que a caixa; com reticências o TMP esconderia o texto.
            logo.overflowMode = TextOverflowModes.Overflow;

            RectTransform row = HudKit.Place(HudKit.Rect("Passos", top), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-72f, 0f), new Vector2(600f, 45f));
            HudKit.Row(row.gameObject, 8f, TextAnchor.MiddleRight, null, controlWidth: true, controlHeight: true);

            string[] labels = { "Líder", "Colônia", "Mapa", "Dificuldade" };
            var indicators = new WizardStepView[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                indicators[i] = StepIndicator(kit, row, i + 1, labels[i]);
            }

            return indicators;
        }

        private static WizardStepView StepIndicator(HudKit kit, RectTransform parent, int number, string text)
        {
            RectTransform step = HudKit.Rect($"Passo {number}", parent);
            HudKit.Row(step.gameObject, 10f, TextAnchor.MiddleCenter, new RectOffset(16, 16, 10, 14), controlWidth: true, controlHeight: true);
            Image hit = HitArea(step.gameObject);

            RectTransform box = HudKit.Rect("Número", step);
            HudKit.Row(box.gameObject, 0f, TextAnchor.MiddleCenter, new RectOffset(7, 7, 1, 1), controlWidth: true, controlHeight: true);
            Image boxBorder = Border(kit, box, "Borda1px_9s", kit.Theme.TextSecondary);
            TextMeshProUGUI numberText = Label(kit, box, "Valor", number.ToString(), kit.Theme.TextPrimary, TextAlignmentOptions.Center);
            TextMeshProUGUI label = Label(kit, step, "Rótulo", text, kit.Theme.TextPrimary);

            Image bar = Fill(kit, step, "Barra", kit.Theme.Accent);
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.sizeDelta = new Vector2(0f, 4f);
            HudKit.IgnoreLayout(bar.gameObject);

            Button button = step.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            WizardStepView view = step.gameObject.AddComponent<WizardStepView>();
            Wire(view, ("theme", kit.Theme), ("button", button), ("numberBorder", boxBorder), ("number", numberText),
                ("label", label), ("bar", bar));
            return view;
        }

        private static void BuildFooter(HudKit kit, RectTransform root, NewGameWizard wizard)
        {
            RectTransform footer = At(HudKit.Rect("Rodapé", root), 0f, 970f, 1440f, 110f);
            HorizontalLine(kit, footer, 1f, kit.Theme.BorderSubtle);

            Button back = ChamferButton(kit, footer, "Menu", false, out TextMeshProUGUI backLabel);
            HudKit.Place((RectTransform)back.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(110f, 48f));
            Button next = ChamferButton(kit, footer, "Próximo", true, out TextMeshProUGUI nextLabel);
            HudKit.Place((RectTransform)next.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(120f, 48f));

            Wire(wizard, ("backButton", back), ("backLabel", backLabel), ("nextButton", next), ("nextLabel", nextLabel));
        }

        /// <summary>Componente "Botão" do Figma: cantos chanfrados, Primário laranja ou Secundário escuro.</summary>
        private static Button ChamferButton(HudKit kit, RectTransform parent, string text, bool primary, out TextMeshProUGUI label)
        {
            RectTransform rect = HudKit.Rect($"Botão {text}", parent);
            Image fill = rect.gameObject.AddComponent<Image>();
            fill.sprite = kit.Shape("Chanfro_9s");
            fill.type = Image.Type.Sliced;
            fill.color = primary ? kit.Theme.Accent : kit.Theme.PanelRaised;
            Border(kit, rect, "ChanfroBorda_9s", primary ? kit.Theme.Selected : kit.Theme.Border).type = Image.Type.Sliced;

            HudKit.Row(rect.gameObject, 8f, TextAnchor.MiddleCenter, new RectOffset(24, 24, 0, 0), controlWidth: true, controlHeight: false);
            HudKit.Fit(rect.gameObject, horizontal: true, vertical: false);
            label = kit.Text(rect, "Rótulo", text, kit.ExtraBold, 18f, primary ? kit.Theme.TextInverse : kit.Theme.TextPrimary,
                TextAlignmentOptions.Center, 10f, upperCase: true);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            button.colors = colors;
            return button;
        }

        // ---------- Resumo da partida ----------

        private static NewGameSummaryView BuildSummary(HudKit kit, RectTransform root)
        {
            RectTransform panel = At(HudKit.Rect("Resumo da partida", root), 1440f, 110f, 480f, 970f);
            Background(kit, panel.gameObject, kit.Theme.Panel);
            LeftBar(kit, panel, 1f, kit.Theme.BorderSubtle);
            HudKit.Column(panel.gameObject, 28f, TextAnchor.UpperLeft, new RectOffset(40, 40, 40, 40));
            NewGameSummaryView view = panel.gameObject.AddComponent<NewGameSummaryView>();

            Label(kit, panel, "Título", "Resumo da partida", kit.Theme.TextTertiary);

            RectTransform colony = HudKit.Rect("Colônia", panel);
            HudKit.Row(colony.gameObject, 16f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true);
            FlagView flag = Flag(kit, colony, 96f, 64f, 144);
            RectTransform names = HudKit.Rect("Nome", colony);
            HudKit.Column(names.gameObject, 2f, TextAnchor.UpperLeft);
            TextMeshProUGUI colonyName = kit.Text(names, "Colônia", "Nova Cidade", kit.ExtraBold, 34f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, 6f, upperCase: true);
            TextMeshProUGUI leaderAndMap = Body(kit, names, "Líder e mapa", string.Empty, 14f, wrap: false);

            RectTransform grid = HudKit.Rect("Valores iniciais", panel);
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(192f, 24f);
            layout.spacing = new Vector2(16f, 14f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;

            Wire(view, ("theme", kit.Theme), ("flag", flag), ("colonyName", colonyName), ("leaderAndMap", leaderAndMap),
                ("families", Stat(kit, grid, "recurso_populacao", "famílias")),
                ("hope", Stat(kit, grid, "status_esperanca", "esperança")),
                ("wood", Stat(kit, grid, "recurso_madeira", "madeira")),
                ("scrap", Stat(kit, grid, "recurso_sucata", "sucata")),
                ("foodDays", Stat(kit, grid, "recurso_comida", "dias comida")),
                ("waterDays", Stat(kit, grid, "recurso_agua", "dias água")),
                ("firstHorde", Stat(kit, grid, "ameaca_horda", "1ª horda")),
                ("entrances", Stat(kit, grid, "construcao_portal", "entradas")));

            BuildRisk(kit, panel, view);
            BuildEffects(kit, panel, view);
            return view;
        }

        private static TextMeshProUGUI Stat(HudKit kit, RectTransform parent, string icon, string label)
        {
            RectTransform cell = HudKit.Rect(label, parent);
            HudKit.Row(cell.gameObject, 8f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: false);
            HudKit.FixedSize(kit.Image(cell, "Ícone", kit.Icon(icon), kit.Theme.TextSecondary).gameObject, 24f, 24f);
            TextMeshProUGUI value = kit.Text(cell, "Valor", "0", kit.Bold, 24f, kit.Theme.TextPrimary);
            SmallLabel(kit, cell, "Rótulo", label, kit.Theme.TextTertiary);
            return value;
        }

        private static void BuildRisk(HudKit kit, RectTransform panel, NewGameSummaryView view)
        {
            RectTransform group = HudKit.Rect("Risco", panel);
            HudKit.Column(group.gameObject, 8f, TextAnchor.UpperLeft);
            Label(kit, group, "Título", "Risco", kit.Theme.TextTertiary);

            RectTransform marks = HudKit.Rect("Marcas", group);
            HudKit.FixedSize(marks.gameObject, -1f, 10f);
            HudKit.Row(marks.gameObject, 6f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            KeepHeight(marks);
            var markImages = new Object[5];
            for (int i = 0; i < markImages.Length; i++)
            {
                markImages[i] = Fill(kit, marks, $"Marca {i + 1}", kit.Theme.BorderSubtle);
            }

            TextMeshProUGUI label = Heading3(kit, group, "Nível", "Exigente", kit.Theme.Good);
            Wire(view, ("riskLabel", label));
            WireArray(view, "riskMarks", markImages);
        }

        private static void BuildEffects(HudKit kit, RectTransform panel, NewGameSummaryView view)
        {
            RectTransform group = HudKit.Rect("Efeitos do líder", panel);
            HudKit.Column(group.gameObject, 10f, TextAnchor.UpperLeft);
            Label(kit, group, "Título", "Efeitos do líder", kit.Theme.TextTertiary);

            RectTransform tags = HudKit.Rect("Etiquetas", group);
            tags.gameObject.AddComponent<FlowLayoutGroup>();

            RectTransform template = HudKit.Rect("Etiqueta modelo", tags);
            HudKit.Row(template.gameObject, 0f, TextAnchor.MiddleLeft, new RectOffset(8, 8, 3, 3), controlWidth: true, controlHeight: true);
            Image border = Border(kit, template, "Borda1px_9s", kit.Theme.Good);
            TextMeshProUGUI text = Label(kit, template, "Texto", "Efeito", kit.Theme.Good);
            TagView tag = template.gameObject.AddComponent<TagView>();
            Wire(tag, ("border", border), ("text", text));
            template.gameObject.SetActive(false);

            Wire(view, ("tagTemplate", tag), ("tagContainer", tags));
        }

        /// <summary>Tecido pintado em textura pelo FlagView e uma imagem por posição de símbolo.</summary>
        private static FlagView Flag(HudKit kit, RectTransform parent, float width, float height, int textureWidth)
        {
            RectTransform rect = HudKit.Rect("Bandeira", parent);
            HudKit.FixedSize(rect.gameObject, width, height);
            RawImage cloth = Raw(HudKit.Stretch(HudKit.Rect("Tecido", rect)));

            var symbols = new Object[FlagDesign.MaxSymbols];
            for (int i = 0; i < symbols.Length; i++)
            {
                Image symbol = kit.Image(rect, $"Símbolo {i + 1}", null, Color.white);
                symbol.preserveAspect = true;
                symbols[i] = symbol;
            }

            FlagView view = rect.gameObject.AddComponent<FlagView>();
            Wire(view, ("cloth", cloth));
            SetInt(view, "textureWidth", textureWidth);
            WireArray(view, "symbols", symbols);
            return view;
        }

        private static RawImage Raw(RectTransform rect)
        {
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        private static void SetInt(Object target, string path, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(path).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Passos ----------

        private static RectTransform StepRoot(string name, RectTransform content)
        {
            RectTransform step = HudKit.Stretch(HudKit.Rect(name, content));
            HudKit.Column(step.gameObject, 32f, TextAnchor.UpperLeft, new RectOffset(72, 72, 48, 0),
                controlWidth: false, controlHeight: true, expandWidth: false);
            return step;
        }

        private static void TitleGroup(HudKit kit, RectTransform step, string title, string subtitle)
        {
            RectTransform group = HudKit.Rect("Título", step);
            group.sizeDelta = new Vector2(ContentWidth, 0f);
            HudKit.Column(group.gameObject, 8f, TextAnchor.UpperLeft);
            Heading1(kit, group, "Título", title);
            Body(kit, group, "Subtítulo", subtitle, 18f);
        }

        private static ChoiceCardView Choice(GameObject go, Image target, Image normal, Image selected, Image glow, Graphic dim = null)
        {
            Button button = go.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.None;

            ChoiceCardView view = go.AddComponent<ChoiceCardView>();
            Wire(view, ("button", button), ("normalBorder", normal), ("selectedBorder", selected), ("glow", glow), ("dimWhenIdle", dim));
            return view;
        }

        /// <summary>Halo laranja do cartão selecionado (drop-shadow 6 px do Figma), saindo 24 px para fora.</summary>
        private static Image Glow(HudKit kit, RectTransform card)
        {
            Image glow = kit.Image(card, "Brilho", kit.Shape("Brilho_9s"), Alpha(kit.Theme.Accent, 0.45f));
            glow.type = Image.Type.Sliced;
            HudKit.Stretch(glow.rectTransform);
            glow.rectTransform.offsetMin = new Vector2(-24f, -24f);
            glow.rectTransform.offsetMax = new Vector2(24f, 24f);
            HudKit.IgnoreLayout(glow.gameObject);
            return glow;
        }

        // 02a · Líder

        private static NewGameStepView BuildLeaderStep(HudKit kit, RectTransform content)
        {
            RectTransform step = StepRoot("02a · Líder", content);
            LeaderStepView view = step.gameObject.AddComponent<LeaderStepView>();

            RectTransform character = HudKit.Rect("Personagem", step);
            character.sizeDelta = new Vector2(1268f, 0f);
            HudKit.Row(character.gameObject, 48f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true);

            RectTransform portraitColumn = HudKit.Rect("Retrato", character);
            HudKit.FixedSize(portraitColumn.gameObject, 320f, -1f);
            HudKit.Column(portraitColumn.gameObject, 16f, TextAnchor.UpperCenter);
            RectTransform frame = HudKit.Rect("Moldura", portraitColumn);
            HudKit.FixedSize(frame.gameObject, 320f, 405.33f);
            Background(kit, frame.gameObject, kit.Theme.PanelRaised);
            frame.gameObject.AddComponent<RectMask2D>();
            Image portrait = Cover(kit, frame, "Imagem", null, PortraitAspect);
            Border(kit, frame, "Borda3px_9s", kit.Theme.TextSecondary);
            TextMeshProUGUI quote = kit.Text(portraitColumn, "Citação", string.Empty, kit.Medium, 20f, kit.Theme.TextSecondary,
                TextAlignmentOptions.Top, wrap: true);

            RectTransform info = HudKit.Rect("Informações", character);
            HudKit.FixedSize(info.gameObject, 900f, -1f);
            HudKit.Column(info.gameObject, 24f, TextAnchor.UpperLeft);

            RectTransform nameGroup = HudKit.Rect("Nome", info);
            HudKit.Column(nameGroup.gameObject, 8f, TextAnchor.UpperLeft);
            TextMeshProUGUI leaderName = kit.Text(nameGroup, "Nome", "Líder", kit.SemiBold, 56f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, 1f);
            TextMeshProUGUI description = Body(kit, nameGroup, "Descrição", string.Empty, 18f);

            RectTransform specialization = HudKit.Rect("Especialização", info);
            HudKit.Row(specialization.gameObject, 12f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true);
            Image specializationIcon = kit.Image(specialization, "Ícone", null, Color.white);
            specializationIcon.preserveAspect = true;
            HudKit.FixedSize(specializationIcon.gameObject, 44.8f, 44.8f);
            Label(kit, specialization, "Rótulo", "Especialização", kit.Theme.TextTertiary);
            TextMeshProUGUI specializationText = Heading3(kit, specialization, "Valor", string.Empty, kit.Theme.TextPrimary);

            RectTransform abilities = HudKit.Rect("Habilidades", info);
            HudKit.Row(abilities.gameObject, 16f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            KeepHeight(abilities);
            Ability(kit, abilities, "Passiva", kit.Theme.Border, view, "passive");
            Ability(kit, abilities, "Ativa", kit.Theme.Accent, view, "active");
            Ability(kit, info, "Dilema", kit.Theme.Warning, view, "dilemma");

            RectTransform effects = HudKit.Rect("Buffs e debuffs", info);
            HudKit.Row(effects.gameObject, 80f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true);
            TextMeshProUGUI buffs = EffectColumn(kit, effects, "Buffs", kit.Theme.Good, out GameObject buffsColumn);
            TextMeshProUGUI debuffs = EffectColumn(kit, effects, "Debuffs", kit.Theme.Critical, out GameObject debuffsColumn);

            RectTransform thumbnails = HudKit.Rect("Miniaturas", step);
            thumbnails.sizeDelta = new Vector2(660f, 106f);
            HudKit.Row(thumbnails.gameObject, 12f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true);
            var cards = new Object[ThumbnailCount];
            var portraits = new Object[ThumbnailCount];
            for (int i = 0; i < ThumbnailCount; i++)
            {
                cards[i] = Thumbnail(kit, thumbnails, i + 1, out Image thumbnailPortrait);
                portraits[i] = thumbnailPortrait;
            }

            Wire(view, ("portrait", portrait), ("quote", quote), ("leaderName", leaderName), ("description", description),
                ("specializationIcon", specializationIcon), ("specialization", specializationText),
                ("buffsColumn", buffsColumn), ("buffs", buffs), ("debuffsColumn", debuffsColumn), ("debuffs", debuffs));
            WireArray(view, "thumbnails", cards);
            WireArray(view, "thumbnailPortraits", portraits);
            return view;
        }

        /// <summary>
        /// Linha que estica os filhos na altura vira "flexível" para o layout de cima, que passa a dar a ela
        /// toda a sobra da coluna. Flexível zero mantém a altura preferida.
        /// </summary>
        private static void KeepHeight(RectTransform rect)
        {
            LayoutElement element = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
            element.flexibleHeight = 0f;
        }

        /// <summary>Componente "Habilidade": fundo elevado, barra colorida à esquerda, rótulo, nome e descrição.</summary>
        private static void Ability(HudKit kit, RectTransform parent, string name, Color barColor, LeaderStepView view, string field)
        {
            RectTransform block = HudKit.Rect(name, parent);
            Background(kit, block.gameObject, kit.Theme.PanelRaised);
            HudKit.Column(block.gameObject, 4f, TextAnchor.UpperLeft, new RectOffset(20, 16, 12, 12));
            HudKit.FixedSize(block.gameObject, -1f, -1f, flexibleWidth: 1f);
            LeftBar(kit, block, 4f, barColor);

            TextMeshProUGUI tag = SmallLabel(kit, block, "Rótulo", name, kit.Theme.TextTertiary);
            TextMeshProUGUI title = Heading3(kit, block, "Nome", name, kit.Theme.TextPrimary);
            TextMeshProUGUI description = Body(kit, block, "Descrição", string.Empty, 14f);

            Wire(view, ($"{field}.tag", tag), ($"{field}.title", title), ($"{field}.description", description));
        }

        private static TextMeshProUGUI EffectColumn(HudKit kit, RectTransform parent, string title, Color color, out GameObject column)
        {
            RectTransform rect = HudKit.Rect(title, parent);
            HudKit.Column(rect.gameObject, 6f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true, expandWidth: false);
            Label(kit, rect, "Título", title, kit.Theme.TextTertiary);
            TextMeshProUGUI lines = Heading3(kit, rect, "Linhas", string.Empty, color);
            lines.lineSpacing = 12f;
            column = rect.gameObject;
            return lines;
        }

        private static ChoiceCardView Thumbnail(HudKit kit, RectTransform parent, int number, out Image portrait)
        {
            RectTransform rect = HudKit.Rect($"Miniatura {number}", parent);
            HudKit.FixedSize(rect.gameObject, 84f, 106f);
            Image background = Background(kit, rect.gameObject, kit.Theme.PanelRaised);
            rect.gameObject.AddComponent<RectMask2D>();
            portrait = Cover(kit, rect, "Retrato", null, PortraitAspect);
            Image normal = Border(kit, rect, "Borda1px_9s", kit.Theme.BorderSubtle);
            Image selected = Border(kit, rect, "Borda3px_9s", kit.Theme.Selected);
            return Choice(rect.gameObject, background, normal, selected, null, portrait);
        }

        // 02b · Colônia

        private static NewGameStepView BuildColonyStep(HudKit kit, RectTransform content, NewGameCatalog catalog)
        {
            RectTransform step = StepRoot("02b · Colônia", content);
            ColonyStepView view = step.gameObject.AddComponent<ColonyStepView>();
            TitleGroup(kit, step, "Nomeie a colônia e erga a bandeira",
                "O nome vai para a placa no topo da HUD, para o save e para os eventos. A bandeira é toda sua.");

            RectTransform row = HudKit.Rect("Bandeira e campos", step);
            row.sizeDelta = new Vector2(ContentWidth, 0f);
            HudKit.Row(row.gameObject, 64f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true);

            // Coluna da esquerda: prévia, formato e padrão.
            RectTransform left = HudKit.Rect("Prévia", row);
            HudKit.FixedSize(left.gameObject, FlagPreviewWidth, -1f, flexibleWidth: 0f);
            HudKit.Column(left.gameObject, 24f, TextAnchor.UpperLeft);
            FlagView flag = Flag(kit, left, FlagPreviewWidth, FlagPreviewWidth / FlagPatterns.Aspect, 480);

            RectTransform shapes = Grid(Group(kit, left, "Formato"), "Opções", ThumbSize, 10f, 5);
            RectTransform patterns = Grid(Group(kit, left, "Padrão"), "Opções", ThumbSize, 10f, 5);
            ThumbOptions(kit, shapes, System.Enum.GetNames(typeof(FlagShape)).Length, FlagPatterns.ShapeNames,
                out Object[] shapeOptions, out Object[] shapeThumbs);
            ThumbOptions(kit, patterns, System.Enum.GetNames(typeof(FlagPattern)).Length, FlagPatterns.PatternNames,
                out Object[] patternOptions, out Object[] patternThumbs);

            // Coluna da direita: nome, cores dos campos e símbolos.
            RectTransform fields = HudKit.Rect("Campos", row);
            HudKit.FixedSize(fields.gameObject, FieldsWidth, -1f, flexibleWidth: 0f);
            HudKit.Column(fields.gameObject, 28f, TextAnchor.UpperLeft);

            RectTransform nameField = HudKit.Rect("Campo de texto", fields);
            HudKit.Column(nameField.gameObject, 8f, TextAnchor.UpperLeft);
            Label(kit, nameField, "Rótulo", "Nome da colônia", kit.Theme.TextTertiary);
            TMP_InputField input = InputField(kit, nameField);

            RectTransform colors = Group(kit, fields, "Cores");
            Tabs(kit, colors, FlagDesign.MaxFields, i => $"Campo {i + 1}", out Object[] fieldTabs, out Object[] fieldLabels);
            Palette(kit, colors, "Paleta", catalog.FlagColorCount, out Object[] fieldColors, out Object[] fieldFills);

            RectTransform symbolsGroup = Group(kit, fields, "Símbolos");
            Tabs(kit, symbolsGroup, FlagDesign.MaxSymbols, i => $"Símbolo {i + 1}", out Object[] slotTabs, out _);
            SmallLabel(kit, symbolsGroup, "Rótulo da cor", "Cor do símbolo", kit.Theme.TextTertiary);
            Palette(kit, symbolsGroup, "Cor do símbolo", catalog.FlagColorCount, out Object[] symbolColors, out Object[] symbolFills);
            SmallLabel(kit, symbolsGroup, "Rótulo do ícone", "Ícone", kit.Theme.TextTertiary);
            RectTransform icons = Grid(symbolsGroup, "Ícones", new Vector2(SymbolCell, SymbolCell), 8f, SymbolColumns);
            int symbolOptionCount = catalog.FlagSymbolCount + 1;
            var symbolOptions = new Object[symbolOptionCount];
            var symbolIcons = new Object[symbolOptionCount];
            symbolOptions[0] = NoSymbolOption(kit, icons);
            for (int i = 1; i < symbolOptionCount; i++)
            {
                symbolOptions[i] = Swatch(kit, icons, $"Símbolo {i}", SymbolCell, SymbolCell * 0.66f, out Image icon);
                symbolIcons[i] = icon;
            }

            Wire(view, ("nameInput", input), ("flagPreview", flag));
            WireArray(view, "shapeOptions", shapeOptions);
            WireArray(view, "shapeThumbnails", shapeThumbs);
            WireArray(view, "patternOptions", patternOptions);
            WireArray(view, "patternThumbnails", patternThumbs);
            WireArray(view, "fieldTabs", fieldTabs);
            WireArray(view, "fieldTabLabels", fieldLabels);
            WireArray(view, "fieldColorOptions", fieldColors);
            WireArray(view, "fieldColorFills", fieldFills);
            WireArray(view, "slotTabs", slotTabs);
            WireArray(view, "symbolColorOptions", symbolColors);
            WireArray(view, "symbolColorFills", symbolFills);
            WireArray(view, "symbolOptions", symbolOptions);
            WireArray(view, "symbolIcons", symbolIcons);
            return view;
        }

        private static TMP_InputField InputField(HudKit kit, RectTransform parent)
        {
            RectTransform box = HudKit.Rect("Caixa", parent);
            HudKit.FixedSize(box.gameObject, 520f, 56f);
            Image background = Background(kit, box.gameObject, kit.Theme.Panel);
            Border(kit, box, "Borda1px_9s", kit.Theme.Border);

            RectTransform area = HudKit.Stretch(HudKit.Rect("Área de texto", box));
            area.offsetMin = new Vector2(16f, 6f);
            area.offsetMax = new Vector2(-16f, -6f);
            area.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI text = kit.Text(area, "Texto", string.Empty, kit.ExtraBold, 34f, kit.Theme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, 6f, upperCase: true);
            text.overflowMode = TextOverflowModes.Overflow;
            HudKit.Stretch(text.rectTransform);
            TextMeshProUGUI placeholder = kit.Text(area, "Exemplo", "Nome da colônia", kit.ExtraBold, 34f,
                Alpha(kit.Theme.TextTertiary, 0.5f), TextAlignmentOptions.MidlineLeft, 6f, upperCase: true);
            HudKit.Stretch(placeholder.rectTransform);

            TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.targetGraphic = background;
            input.fontAsset = kit.ExtraBold;
            input.pointSize = 34f;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = kit.Theme.TextPrimary;
            input.caretWidth = 2;
            input.selectionColor = Alpha(kit.Theme.Accent, 0.4f);
            return input;
        }

        /// <summary>Grupo com rótulo em cima; os filhos entram abaixo dele.</summary>
        private static RectTransform Group(HudKit kit, RectTransform parent, string title)
        {
            RectTransform group = HudKit.Rect(title, parent);
            HudKit.Column(group.gameObject, 10f, TextAnchor.UpperLeft);
            Label(kit, group, "Rótulo", title, kit.Theme.TextTertiary);
            return group;
        }

        private static RectTransform Grid(RectTransform parent, string name, Vector2 cell, float spacing, int columns)
        {
            RectTransform grid = HudKit.Rect(name, parent);
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = cell;
            layout.spacing = new Vector2(spacing, spacing);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            return grid;
        }

        /// <summary>Opções de formato ou padrão: miniatura da bandeira pintada pelo ColonyStepView.</summary>
        private static void ThumbOptions(HudKit kit, RectTransform parent, int count, string[] names, out Object[] options, out Object[] thumbs)
        {
            options = new Object[count];
            thumbs = new Object[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform rect = HudKit.Rect($"{names[i]} {i + 1}", parent);
                Image background = Background(kit, rect.gameObject, kit.Theme.PanelRaised);
                RectTransform art = HudKit.Stretch(HudKit.Rect("Miniatura", rect));
                art.offsetMin = new Vector2(8f, 8f);
                art.offsetMax = new Vector2(-8f, -8f);
                thumbs[i] = Raw(art);
                Image normal = Border(kit, rect, "Borda1px_9s", kit.Theme.Border);
                Image selected = Border(kit, rect, "Borda2px_9s", kit.Theme.Selected);
                options[i] = Choice(rect.gameObject, background, normal, selected, null);
            }
        }

        /// <summary>Abas que dizem qual campo ou símbolo a paleta está pintando.</summary>
        private static void Tabs(HudKit kit, RectTransform parent, int count, System.Func<int, string> name,
            out Object[] tabs, out Object[] labels)
        {
            RectTransform row = HudKit.Rect("Abas", parent);
            HudKit.Row(row.gameObject, 8f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true);
            tabs = new Object[count];
            labels = new Object[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform tab = HudKit.Rect(name(i), row);
                HudKit.Row(tab.gameObject, 0f, TextAnchor.MiddleCenter, new RectOffset(16, 16, 8, 8), controlWidth: true, controlHeight: true);
                Image background = Background(kit, tab.gameObject, kit.Theme.PanelRaised);
                labels[i] = Label(kit, tab, "Texto", name(i), kit.Theme.TextPrimary, TextAlignmentOptions.Center);
                Image normal = Border(kit, tab, "Borda1px_9s", kit.Theme.Border);
                Image selected = Border(kit, tab, "Borda2px_9s", kit.Theme.Selected);
                tabs[i] = Choice(tab.gameObject, background, normal, selected, null);
            }
        }

        private static void Palette(HudKit kit, RectTransform parent, string name, int count, out Object[] options, out Object[] fills)
        {
            RectTransform row = HudKit.Rect(name, parent);
            HudKit.Row(row.gameObject, 8f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true);
            options = new Object[count];
            fills = new Object[count];
            for (int i = 0; i < count; i++)
            {
                options[i] = Swatch(kit, row, $"Cor {i + 1}", PaletteSwatch, 0f, out Image fill);
                fills[i] = fill;
            }
        }

        /// <summary>Quadrado de cor (iconSize 0: o fundo é a cor) ou de símbolo (ícone claro no meio).</summary>
        private static ChoiceCardView Swatch(HudKit kit, RectTransform parent, string name, float size, float iconSize, out Image content)
        {
            RectTransform rect = HudKit.Rect(name, parent);
            HudKit.FixedSize(rect.gameObject, size, size);
            bool withIcon = iconSize > 0f;
            Image background = Background(kit, rect.gameObject, withIcon ? kit.Theme.PanelRaised : Color.white);
            content = background;
            if (withIcon)
            {
                content = kit.Image(rect, "Ícone", null, kit.Theme.TextPrimary);
                content.preserveAspect = true;
                HudKit.Place(content.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(iconSize, iconSize));
            }

            Image normal = Border(kit, rect, "Borda1px_9s", kit.Theme.Border);
            Image selected = Border(kit, rect, "Borda2px_9s", kit.Theme.Selected);
            return Choice(rect.gameObject, background, normal, selected, null);
        }

        /// <summary>Primeira opção da grade de ícones: deixa a posição sem símbolo.</summary>
        private static ChoiceCardView NoSymbolOption(HudKit kit, RectTransform parent)
        {
            RectTransform rect = HudKit.Rect("Sem símbolo", parent);
            Image background = Background(kit, rect.gameObject, kit.Theme.PanelRaised);
            TextMeshProUGUI text = SmallLabel(kit, rect, "Texto", "Sem", kit.Theme.TextTertiary);
            text.alignment = TextAlignmentOptions.Center;
            HudKit.Stretch(text.rectTransform);
            Image normal = Border(kit, rect, "Borda1px_9s", kit.Theme.Border);
            Image selected = Border(kit, rect, "Borda2px_9s", kit.Theme.Selected);
            return Choice(rect.gameObject, background, normal, selected, null);
        }

        // 02c · Mapa

        private static NewGameStepView BuildMapStep(HudKit kit, RectTransform content)
        {
            RectTransform step = StepRoot("02c · Mapa", content);
            MapStepView view = step.gameObject.AddComponent<MapStepView>();
            TitleGroup(kit, step, "Escolha onde recomeçar",
                "Cada mapa força uma estratégia. Os pontos da arte são os destinos de expedição desse mapa.");

            RectTransform row = CardRow(step, "Mapas", expandHeight: false);
            const int count = 3;
            Resize(view, "cards", count);
            for (int i = 0; i < count; i++)
            {
                MapCard(kit, row, i, view);
            }

            return view;
        }

        private static RectTransform CardRow(RectTransform step, string name, bool expandHeight)
        {
            RectTransform row = HudKit.Rect(name, step);
            row.sizeDelta = new Vector2(ContentWidth, 0f);
            HudKit.Row(row.gameObject, 24f, TextAnchor.UpperLeft, null, controlWidth: true, controlHeight: true, expandHeight: expandHeight);
            KeepHeight(row);
            return row;
        }

        private static void MapCard(HudKit kit, RectTransform parent, int index, MapStepView view)
        {
            RectTransform card = HudKit.Rect($"Mapa {index + 1}", parent);
            HudKit.FixedSize(card.gameObject, 400f, -1f);
            Image background = Background(kit, card.gameObject, kit.Theme.PanelRaised);
            HudKit.Column(card.gameObject, 0f, TextAnchor.UpperLeft);
            Image glow = Glow(kit, card);

            RectTransform art = HudKit.Rect("Arte", card);
            HudKit.FixedSize(art.gameObject, 400f, 266.67f);
            art.gameObject.AddComponent<RectMask2D>();
            Image artImage = Cover(kit, art, "Imagem", null, MapArtAspect);

            RectTransform info = HudKit.Rect("Info", card);
            HudKit.Column(info.gameObject, 8f, TextAnchor.UpperLeft, new RectOffset(18, 18, 16, 18), controlWidth: true, controlHeight: true, expandWidth: false);

            RectTransform badge = HudKit.Rect("Selo", info);
            Background(kit, badge.gameObject, kit.Theme.Moss);
            HudKit.Row(badge.gameObject, 0f, TextAnchor.MiddleLeft, new RectOffset(6, 6, 2, 2), controlWidth: true, controlHeight: true);
            TextMeshProUGUI badgeText = SmallLabel(kit, badge, "Texto", "Selo", kit.Theme.TextInverse);

            TextMeshProUGUI title = Heading2(kit, info, "Nome", "Mapa");
            TextMeshProUGUI description = Body(kit, info, "Descrição", string.Empty, 14f);
            HudKit.FixedSize(description.gameObject, -1f, -1f, flexibleWidth: 1f);

            string prefix = $"cards.Array.data[{index}]";
            Wire(view,
                ($"{prefix}.art", artImage), ($"{prefix}.badge", badge.gameObject), ($"{prefix}.badgeText", badgeText),
                ($"{prefix}.title", title), ($"{prefix}.description", description),
                ($"{prefix}.wood", StatLine(kit, info, "Madeira")),
                ($"{prefix}.scrap", StatLine(kit, info, "Sucata")),
                ($"{prefix}.entrances", StatLine(kit, info, "Entradas de horda")),
                ($"{prefix}.contamination", StatLine(kit, info, "Contaminação")));

            Image normal = Border(kit, card, "Borda1px_9s", kit.Theme.Border);
            Image selected = Border(kit, card, "Borda2px_9s", kit.Theme.Selected);
            Wire(view, ($"{prefix}.choice", Choice(card.gameObject, background, normal, selected, glow)));
        }

        /// <summary>Linha "rótulo ... valor" do cartão de mapa.</summary>
        private static TextMeshProUGUI StatLine(HudKit kit, RectTransform parent, string label)
        {
            RectTransform row = HudKit.Rect(label, parent);
            HudKit.Row(row.gameObject, 8f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true);
            HudKit.FixedSize(row.gameObject, -1f, -1f, flexibleWidth: 1f);
            TextMeshProUGUI name = SmallLabel(kit, row, "Rótulo", label, kit.Theme.TextTertiary);
            HudKit.FixedSize(name.gameObject, -1f, -1f, flexibleWidth: 1f);
            return Label(kit, row, "Valor", "0", kit.Theme.TextPrimary, TextAlignmentOptions.MidlineRight);
        }

        // 02d · Dificuldade

        private static NewGameStepView BuildDifficultyStep(HudKit kit, RectTransform content)
        {
            RectTransform step = StepRoot("02d · Dificuldade", content);
            DifficultyStepView view = step.gameObject.AddComponent<DifficultyStepView>();
            TitleGroup(kit, step, "Defina o peso da sobrevivência",
                "A velocidade do tempo muda a qualquer momento. A dificuldade fica fixa.");

            RectTransform row = CardRow(step, "Dificuldades", expandHeight: true);
            const int count = 3;
            Resize(view, "cards", count);
            for (int i = 0; i < count; i++)
            {
                DifficultyCard(kit, row, i, view);
            }

            Button sandbox = SandboxBox(kit, step, out Image check);
            Wire(view, ("theme", kit.Theme), ("sandboxToggle", sandbox), ("sandboxCheck", check));
            return view;
        }

        private static void DifficultyCard(HudKit kit, RectTransform parent, int index, DifficultyStepView view)
        {
            RectTransform card = HudKit.Rect($"Dificuldade {index + 1}", parent);
            HudKit.FixedSize(card.gameObject, 400f, -1f);
            Image background = Background(kit, card.gameObject, kit.Theme.PanelRaised);
            HudKit.Column(card.gameObject, 10f, TextAnchor.UpperLeft, new RectOffset(20, 20, 20, 20));
            Image glow = Glow(kit, card);

            RectTransform skullRow = HudKit.Rect("Caveiras", card);
            HudKit.Row(skullRow.gameObject, 4f, TextAnchor.MiddleLeft, null, controlWidth: true, controlHeight: true);
            var skulls = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                Image skull = kit.Image(skullRow, $"Caveira {i + 1}", kit.Icon("ameaca_morte"), kit.Theme.TextTertiary);
                HudKit.FixedSize(skull.gameObject, 24f, 24f);
                skulls.Add(skull);
            }

            TextMeshProUGUI title = Heading1(kit, card, "Nome", "Dificuldade");
            TextMeshProUGUI description = Body(kit, card, "Descrição", string.Empty, 14f);
            TextMeshProUGUI rules = Body(kit, card, "Regras", string.Empty, 14f);

            Image normal = Border(kit, card, "Borda1px_9s", kit.Theme.Border);
            Image selected = Border(kit, card, "Borda2px_9s", kit.Theme.Selected);

            string prefix = $"cards.Array.data[{index}]";
            Wire(view, ($"{prefix}.choice", Choice(card.gameObject, background, normal, selected, glow)),
                ($"{prefix}.title", title), ($"{prefix}.description", description), ($"{prefix}.rules", rules));
            WireArray(view, $"{prefix}.skulls", skulls);
        }

        private static Button SandboxBox(HudKit kit, RectTransform step, out Image check)
        {
            RectTransform box = HudKit.Rect("Sandbox", step);
            box.sizeDelta = new Vector2(ContentWidth, 59f);
            Image hit = HitArea(box.gameObject);
            HudKit.Row(box.gameObject, 14f, TextAnchor.MiddleLeft, new RectOffset(20, 20, 16, 16), controlWidth: true, controlHeight: true);
            DashedBorder(kit, box, kit.Theme.Border);

            RectTransform checkbox = HudKit.Rect("Caixa", box);
            HudKit.FixedSize(checkbox.gameObject, 22f, 22f);
            Border(kit, checkbox, "Borda2px_9s", kit.Theme.TextSecondary);
            check = kit.Image(checkbox, "Marca", kit.Icon("acao_aceitar"), kit.Theme.TextPrimary);
            HudKit.Stretch(check.rectTransform);
            check.rectTransform.offsetMin = new Vector2(3f, 3f);
            check.rectTransform.offsetMax = new Vector2(-3f, -3f);

            Body(kit, box, "Texto", "Modo Sandbox: sem condição de vitória, com chaves para desligar hordas, doenças e geada.", 18f, wrap: false);

            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>Borda tracejada de 1 px: quatro faixas com o traço repetido.</summary>
        private static void DashedBorder(HudKit kit, RectTransform parent, Color color)
        {
            DashedEdge(kit, parent, "Tracejado", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            DashedEdge(kit, parent, "Tracejado", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 1f));
            DashedEdge(kit, parent, "TracejadoV", Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 0f));
            DashedEdge(kit, parent, "TracejadoV", new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0f));

            void DashedEdge(HudKit k, RectTransform p, string shape, Vector2 min, Vector2 max, Vector2 thickness)
            {
                Image edge = k.Image(p, "Traço", k.Shape(shape), color);
                edge.preserveAspect = false;
                edge.type = Image.Type.Tiled;
                RectTransform rect = edge.rectTransform;
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = thickness;
                HudKit.IgnoreLayout(edge.gameObject);
            }
        }
    }
}
