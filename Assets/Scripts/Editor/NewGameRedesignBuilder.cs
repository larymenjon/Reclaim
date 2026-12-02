using Reclaim.Leaders;
using Reclaim.UI.NewGame;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Menu Reclaim > Criar Novo jogo do redesign. Com a cena NewGameSetup aberta, monta o Canvas
    /// das telas "02 · Novo jogo" do Figma (Líder, Colônia, Mapa, Dificuldade e Resumo da partida),
    /// liga tudo ao NewGameWizard e desliga o Canvas e os scripts antigos sem apagá-los.
    /// Rodar de novo recria a tela do zero.
    /// </summary>
    public static class NewGameRedesignBuilder
    {
        private const string RootName = "Novo Jogo Redesign";
        private const string ArtFolder = "Assets/UI/NewGame_UI/";
        private const string MapArt = ArtFolder + "gpt-image-1.5_concept_design_sheet_1.4_concept_art_post-apocalyptic_game_map_interface_dark_ru-0";
        private const float Left = 72f;
        private const float HeaderHeight = 110f;
        private const float ContentWidth = 1440f;
        private const float SummaryWidth = 480f;
        private const float CardWidth = 400f;
        private const float CardGap = 24f;
        private const float CardsTop = 159f;

        private static readonly string[] LeaderAssetPaths =
        {
            "Assets/Data/1.asset", "Assets/Data/2.asset", "Assets/Data/3.asset", "Assets/Data/4.asset",
            "Assets/Data/5.asset", "Assets/Data/6.asset", "Assets/Data/7.asset"
        };

        // Ordem do enum LeaderSpecialization: Construção, Defesa, Comida, Saúde, Exploração, Recursos, Moral.
        private static readonly string[] SpecializationIconFiles = { "eng", "MLI", "BOT", "MED", "NOM", "SUC", "COM" };

        // Símbolos da bandeira no Figma: sucata, água, torre, martelo, broto.
        private static readonly string[] FlagSymbolIcons = { "recurso_sucata", "recurso_agua", "construcao_torre", "acao_martelo", "tempo_primavera" };

        [MenuItem("Reclaim/Criar Novo jogo do redesign")]
        public static void Build()
        {
            NewGameSetupManager manager = Object.FindAnyObjectByType<NewGameSetupManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                EditorUtility.DisplayDialog("Reclaim", "Esta cena não tem NewGameSetupManager. Abra a cena NewGameSetup antes.", "OK");
                return;
            }

            GameObject previous = GameObject.Find(RootName);
            if (previous != null)
            {
                if (!EditorUtility.DisplayDialog("Reclaim", "Já existe um Novo jogo do redesign nesta cena. Recriar do zero?", "Recriar", "Cancelar"))
                {
                    return;
                }

                Undo.DestroyObjectImmediate(previous);
            }

            HudKit.EnsureSpriteImportSettings();
            HudKit kit = HudKit.Load();
            if (kit == null)
            {
                return;
            }

            RectTransform root = HudKit.ScreenCanvas(RootName, 10);
            HudKit.Stretch(kit.Fill(root, "Fundo", kit.Theme.PanelSunken).rectTransform);

            NewGameWizard wizard = root.gameObject.AddComponent<NewGameWizard>();
            HudKit.Set(wizard, "manager", manager);
            HudKit.Set(wizard, "theme", kit.Theme);
            AssignData(kit, wizard, manager);

            BuildHeader(kit, root, wizard);
            BuildFooter(kit, root, wizard);
            BuildSummary(kit, root, wizard);

            RectTransform leader = StepPanel(root, "02a · Líder");
            RectTransform colony = StepPanel(root, "02b · Colônia");
            RectTransform map = StepPanel(root, "02c · Mapa");
            RectTransform difficulty = StepPanel(root, "02d · Dificuldade");
            HudKit.SetArray(wizard, "stepPanels", new Object[] { leader.gameObject, colony.gameObject, map.gameObject, difficulty.gameObject });

            BuildLeaderStep(kit, leader, wizard);
            BuildColonyStep(kit, colony, wizard);
            BuildMapStep(kit, map, wizard);
            BuildDifficultyStep(kit, difficulty, wizard);

            DisableLegacy(root.gameObject, manager);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Criar Novo jogo do redesign");
            Selection.activeGameObject = root.gameObject;
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            Debug.Log("[Reclaim] Novo jogo do redesign criado. Salve a cena para manter.", root);
        }

        // ---------- Dados ----------

        private static void AssignData(HudKit kit, NewGameWizard wizard, NewGameSetupManager manager)
        {
            // Usa a mesma ordem de líderes da tela antiga, para os índices salvos continuarem valendo.
            LeaderData[] leaders = LegacyLeaders(manager);
            HudKit.SetArray(wizard, "leaders", leaders);

            var icons = new Object[SpecializationIconFiles.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = HudKit.LoadAnySprite($"{ArtFolder}{SpecializationIconFiles[i]}.png");
            }

            HudKit.SetArray(wizard, "specializationIcons", icons);

            var symbols = new Object[FlagSymbolIcons.Length];
            for (int i = 0; i < symbols.Length; i++)
            {
                symbols[i] = kit.Icon(FlagSymbolIcons[i]);
            }

            HudKit.SetArray(wizard, "flagSymbols", symbols);

            Color ink = kit.Theme.TextInverse;
            Color bone = kit.Theme.TextPrimary;
            Color steel = new Color32(0x6F, 0xA0, 0xB6, 0xFF);
            SetColors(wizard, "flagColors", new[] { kit.Theme.Accent, kit.Theme.Moss, bone, steel, kit.Theme.PanelRaised });
            SetColors(wizard, "flagSymbolColors", new[] { bone, bone, ink, ink, bone });

            var serialized = new SerializedObject(wizard);
            FillMaps(serialized.FindProperty("maps"));
            FillDifficulties(serialized.FindProperty("difficulties"));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static LeaderData[] LegacyLeaders(NewGameSetupManager manager)
        {
            CharacterSelectionUI legacy = manager.GetComponentInChildren<CharacterSelectionUI>(true);
            if (legacy != null)
            {
                SerializedProperty list = new SerializedObject(legacy).FindProperty("allLeaders");
                if (list != null && list.arraySize > 0)
                {
                    var fromScene = new LeaderData[list.arraySize];
                    for (int i = 0; i < fromScene.Length; i++)
                    {
                        fromScene[i] = list.GetArrayElementAtIndex(i).objectReferenceValue as LeaderData;
                    }

                    return fromScene;
                }
            }

            var fromAssets = new LeaderData[LeaderAssetPaths.Length];
            for (int i = 0; i < fromAssets.Length; i++)
            {
                fromAssets[i] = AssetDatabase.LoadAssetAtPath<LeaderData>(LeaderAssetPaths[i]);
            }

            return fromAssets;
        }

        private static void SetColors(Object target, string path, Color[] colors)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            property.arraySize = colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                property.GetArrayElementAtIndex(i).colorValue = colors[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Valores dos cartões de mapa do Figma. O risco de cada mapa é um ponto de partida para balancear.</summary>
        private static void FillMaps(SerializedProperty maps)
        {
            maps.arraySize = 3;
            Map(maps.GetArrayElementAtIndex(0), "Vale das Ruínas", "Cidade tomada pela mata, com um rio no meio. Tem um pouco de tudo.",
                MapArt + ".jpg", "Primeira partida", 1.1f, 1.1f, 3, 10, 0);
            Map(maps.GetArrayElementAtIndex(1), "Lago Rubro", "Pântano em volta de um lago vermelho. A névoa nunca levanta e esconde quem se aproxima.",
                MapArt + " (1).jpg", string.Empty, 0.8f, 0.9f, 4, 35, 1);
            Map(maps.GetArrayElementAtIndex(2), "Terras Fendidas", "Rocha rachada com fendas que ainda soltam calor. Pouca árvore, muita sucata, poucos acessos.",
                MapArt + " (2).jpg", string.Empty, 0.5f, 1.4f, 2, 15, 2);
        }

        private static void Map(SerializedProperty map, string name, string description, string artPath, string badge,
            float wood, float scrap, int entrances, int contamination, int risk)
        {
            map.FindPropertyRelative("displayName").stringValue = name;
            map.FindPropertyRelative("description").stringValue = description;
            map.FindPropertyRelative("art").objectReferenceValue = HudKit.LoadAnySprite(artPath);
            map.FindPropertyRelative("badge").stringValue = badge;
            map.FindPropertyRelative("woodMultiplier").floatValue = wood;
            map.FindPropertyRelative("scrapMultiplier").floatValue = scrap;
            map.FindPropertyRelative("hordeEntrances").intValue = entrances;
            map.FindPropertyRelative("contaminationPercent").intValue = contamination;
            map.FindPropertyRelative("risk").intValue = risk;
        }

        /// <summary>Valores dos cartões de dificuldade do Figma.</summary>
        private static void FillDifficulties(SerializedProperty difficulties)
        {
            difficulties.arraySize = 3;
            Difficulty(difficulties.GetArrayElementAtIndex(0), "Sobrevivente", "Para conhecer os sistemas. Erros custam, mas dá tempo de corrigir.",
                new[] { "Primeira horda na noite 7", "Consumo ×0,8", "Save livre" }, 1, 7, 0.8f, 0);
            Difficulty(difficulties.GetArrayElementAtIndex(1), "Recuperador", "O jogo como foi pensado. Escassez real, crises a cada poucos dias.",
                new[] { "Primeira horda na noite 5", "Consumo ×1,0", "Save livre" }, 2, 5, 1f, 1);
            Difficulty(difficulties.GetArrayElementAtIndex(2), "Último Suspiro", "Para quem já venceu. Pouco de tudo, hordas cedo e um único save.",
                new[] { "Primeira horda na noite 3", "Consumo ×1,25", "Ironman: 1 save, sem recarregar" }, 3, 3, 1.25f, 2);
        }

        private static void Difficulty(SerializedProperty difficulty, string name, string description, string[] rules,
            int skulls, int firstHorde, float consumption, int risk)
        {
            difficulty.FindPropertyRelative("displayName").stringValue = name;
            difficulty.FindPropertyRelative("description").stringValue = description;
            SerializedProperty list = difficulty.FindPropertyRelative("rules");
            list.arraySize = rules.Length;
            for (int i = 0; i < rules.Length; i++)
            {
                list.GetArrayElementAtIndex(i).stringValue = rules[i];
            }

            difficulty.FindPropertyRelative("skulls").intValue = skulls;
            difficulty.FindPropertyRelative("firstHordeNight").intValue = firstHorde;
            difficulty.FindPropertyRelative("consumptionMultiplier").floatValue = consumption;
            difficulty.FindPropertyRelative("risk").intValue = risk;
        }

        // ---------- Topo, rodapé e passos ----------

        private static void BuildHeader(HudKit kit, RectTransform root, NewGameWizard wizard)
        {
            RectTransform header = HudKit.Rect("Topo", root);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -HeaderHeight);
            header.offsetMax = Vector2.zero;
            Line(kit, header, "Linha", bottom: true);

            TMP_Text logo = kit.Text(header, "Reclaim", "Reclaim", kit.Black, 44f, kit.Theme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(0.88f, 44f), upperCase: true);
            HudKit.Place(logo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Left, 0f), new Vector2(300f, 46f));

            RectTransform stepsRow = HudKit.Place(HudKit.Rect("Passos", header), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-Left, 0f), new Vector2(480f, 45f));
            HudKit.Row(stepsRow.gameObject, 8f, TextAnchor.MiddleRight, controlWidth: true, controlHeight: true);
            HudKit.Fit(stepsRow.gameObject, true, false);

            string[] labels = { "Líder", "Colônia", "Mapa", "Dificuldade" };
            var serialized = new SerializedObject(wizard);
            SerializedProperty steps = serialized.FindProperty("steps");
            steps.arraySize = labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                Step(kit, stepsRow, i + 1, labels[i], steps.GetArrayElementAtIndex(i));
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Step(HudKit kit, RectTransform parent, int number, string label, SerializedProperty view)
        {
            Image hit = kit.Fill(parent, $"Passo {number}", new Color(0f, 0f, 0f, 0f), raycast: true);
            HudKit.Row(hit.gameObject, 10f, TextAnchor.MiddleLeft, new RectOffset(16, 16, 10, 14), controlWidth: true, controlHeight: true);

            Image underline = kit.Fill(hit.transform, "Sublinhado", kit.Theme.BorderSubtle);
            HudKit.IgnoreLayout(underline.gameObject);
            RectTransform line = underline.rectTransform;
            line.anchorMin = Vector2.zero;
            line.anchorMax = new Vector2(1f, 0f);
            line.pivot = new Vector2(0.5f, 0f);
            line.offsetMin = Vector2.zero;
            line.offsetMax = new Vector2(0f, 4f);

            RectTransform box = HudKit.Rect("Número", hit.transform);
            HudKit.Row(box.gameObject, 0f, TextAnchor.MiddleCenter, new RectOffset(7, 7, 1, 1), controlWidth: true, controlHeight: true);
            Image border = kit.Border(box, kit.Theme.Border);
            TMP_Text numberText = kit.Text(box, "Valor", number.ToString(), kit.Bold, 14f, kit.Theme.TextTertiary,
                TextAlignmentOptions.Center, HudKit.Track(1.4f, 14f));
            TMP_Text labelText = kit.Text(hit.transform, "Rótulo", label, kit.Bold, 14f, kit.Theme.TextTertiary,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(1.4f, 14f), upperCase: true);

            Button button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            view.FindPropertyRelative("button").objectReferenceValue = button;
            view.FindPropertyRelative("underline").objectReferenceValue = underline;
            view.FindPropertyRelative("numberBorder").objectReferenceValue = border;
            view.FindPropertyRelative("number").objectReferenceValue = numberText;
            view.FindPropertyRelative("label").objectReferenceValue = labelText;
        }

        private static void BuildFooter(HudKit kit, RectTransform root, NewGameWizard wizard)
        {
            RectTransform footer = HudKit.Place(HudKit.Rect("Rodapé", root), HudKit.AnchorBottomLeft, HudKit.AnchorBottomLeft,
                Vector2.zero, new Vector2(ContentWidth, 110f));
            Line(kit, footer, "Linha", bottom: false);

            Button back = kit.BeveledButton(footer, "Voltar", "Menu", false, out TMP_Text backLabel);
            HudKit.Place((RectTransform)back.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Left, 0f), new Vector2(110f, 48f));
            Button next = kit.BeveledButton(footer, "Próximo", "Próximo", true, out TMP_Text nextLabel);
            HudKit.Place((RectTransform)next.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-Left, 0f), new Vector2(120f, 48f));

            HudKit.Set(wizard, "backButton", back);
            HudKit.Set(wizard, "backLabel", backLabel);
            HudKit.Set(wizard, "nextButton", next);
            HudKit.Set(wizard, "nextLabel", nextLabel);
        }

        private static RectTransform StepPanel(RectTransform root, string name)
        {
            return HudKit.PlaceTopLeft(HudKit.Rect(name, root), 0f, HeaderHeight, ContentWidth, 860f);
        }

        private static void Title(HudKit kit, RectTransform panel, string title, string subtitle)
        {
            TMP_Text heading = kit.Text(panel, "Título", title, kit.Black, 44f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.88f, 44f), upperCase: true);
            HudKit.PlaceTopLeft(heading.rectTransform, Left, 48f, 1100f, 46f);
            TMP_Text sub = kit.Text(panel, "Subtítulo", subtitle, kit.Body, 18f, kit.Theme.TextSecondary, TextAlignmentOptions.TopLeft);
            HudKit.PlaceTopLeft(sub.rectTransform, Left, 102f, 1100f, 25f);
        }

        // ---------- 02a · Líder ----------

        private static void BuildLeaderStep(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            // Retrato grande com borda de 3 px e a frase embaixo.
            RectTransform frame = HudKit.PlaceTopLeft(HudKit.Rect("Retrato", panel), Left, 48f, 320f, 405.33f);
            HudKit.Stretch(kit.Fill(frame, "Fundo", kit.Theme.PanelRaised).rectTransform);
            Image portrait = kit.CoverImage(frame, "Imagem", null);
            Image portraitBorder = kit.Image(frame, "Borda", kit.Shape("Borda3px_9s"), kit.Theme.TextSecondary);
            HudKit.Stretch(portraitBorder.rectTransform);
            HudKit.Set(wizard, "portrait", portrait);

            TMP_Text quote = kit.Text(panel, "Frase", string.Empty, kit.Medium, 20f, kit.Theme.TextSecondary,
                TextAlignmentOptions.Top, wrap: true);
            HudKit.PlaceTopLeft(quote.rectTransform, Left, 48f + 421.33f, 320f, 50f);
            HudKit.Set(wizard, "catchphrase", quote);

            BuildLeaderInfo(kit, panel, wizard);
            BuildThumbnails(kit, panel, wizard);
        }

        private static void BuildLeaderInfo(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            RectTransform info = HudKit.PlaceTopLeft(HudKit.Rect("Informações", panel), Left + 368f, 48f, 900f, 492f);
            HudKit.Column(info.gameObject, 24f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: true);

            RectTransform nameGroup = HudKit.Rect("Nome", info);
            HudKit.Column(nameGroup.gameObject, 8f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: true);
            HudKit.Set(wizard, "leaderName", kit.Text(nameGroup, "Nome", string.Empty, kit.SemiBold, 56f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.56f, 56f)));
            HudKit.Set(wizard, "leaderDescription", kit.Text(nameGroup, "Descrição", string.Empty, kit.Body, 18f, kit.Theme.TextSecondary,
                TextAlignmentOptions.TopLeft, wrap: true));

            RectTransform spec = HudKit.Rect("Especialização", info);
            HudKit.Row(spec.gameObject, 12f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true);
            Image specIcon = kit.Image(spec, "Ícone", null, Color.white);
            HudKit.FixedSize(specIcon.gameObject, 44.8f, 44.8f);
            kit.Text(spec, "Rótulo", "Especialização", kit.Bold, 14f, kit.Theme.TextTertiary, TextAlignmentOptions.MidlineLeft,
                HudKit.Track(1.4f, 14f), upperCase: true);
            TMP_Text specText = kit.Text(spec, "Valor", string.Empty, kit.Bold, 22f, kit.Theme.TextPrimary, TextAlignmentOptions.MidlineLeft,
                HudKit.Track(0.88f, 22f), upperCase: true);
            HudKit.Set(wizard, "specializationIcon", specIcon);
            HudKit.Set(wizard, "specializationText", specText);

            RectTransform abilities = HudKit.Rect("Habilidades", info);
            HudKit.Row(abilities.gameObject, 16f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            Ability(kit, abilities, "Passiva", kit.Theme.Border, wizard, "passive", flexible: true);
            Ability(kit, abilities, "Ativa", kit.Theme.Accent, wizard, "active", flexible: true);
            Ability(kit, info, "Dilema", kit.Theme.Warning, wizard, "dilemma", flexible: false);

            RectTransform effects = HudKit.Rect("Buffs e debuffs", info);
            HudKit.Row(effects.gameObject, 80f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true);
            EffectColumn(kit, effects, "Buffs", kit.Theme.Good, out GameObject buffs, out TMP_Text buffsText);
            EffectColumn(kit, effects, "Debuffs", kit.Theme.Critical, out GameObject debuffs, out TMP_Text debuffsText);
            HudKit.Set(wizard, "buffsColumn", buffs);
            HudKit.Set(wizard, "buffsText", buffsText);
            HudKit.Set(wizard, "debuffsColumn", debuffs);
            HudKit.Set(wizard, "debuffsText", debuffsText);
        }

        private static void Ability(HudKit kit, RectTransform parent, string name, Color accent, NewGameWizard wizard, string field, bool flexible)
        {
            Image card = kit.Fill(parent, name, kit.Theme.PanelRaised);
            HudKit.Column(card.gameObject, 4f, TextAnchor.UpperLeft, new RectOffset(20, 16, 12, 12), controlWidth: true, controlHeight: true, expandWidth: true);
            if (flexible)
            {
                LayoutElement element = card.gameObject.AddComponent<LayoutElement>();
                element.flexibleWidth = 1f;
            }

            Image bar = kit.Fill(card.transform, "Barra", accent);
            HudKit.IgnoreLayout(bar.gameObject);
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = new Vector2(4f, 0f);

            TMP_Text label = kit.Text(card.transform, "Rótulo", name, kit.SemiBold, 12f, kit.Theme.TextTertiary,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.96f, 12f), upperCase: true);
            TMP_Text title = kit.Text(card.transform, "Nome", string.Empty, kit.Bold, 22f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.88f, 22f), upperCase: true);
            TMP_Text description = kit.Text(card.transform, "Descrição", string.Empty, kit.Body, 14f, kit.Theme.TextSecondary,
                TextAlignmentOptions.TopLeft, wrap: true);

            HudKit.Set(wizard, $"{field}.label", label);
            HudKit.Set(wizard, $"{field}.title", title);
            HudKit.Set(wizard, $"{field}.description", description);
        }

        private static void EffectColumn(HudKit kit, RectTransform parent, string header, Color color, out GameObject column, out TMP_Text lines)
        {
            RectTransform rect = HudKit.Rect(header, parent);
            HudKit.Column(rect.gameObject, 6f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: false);
            kit.Text(rect, "Título", header, kit.Bold, 14f, kit.Theme.TextTertiary, TextAlignmentOptions.TopLeft, HudKit.Track(1.4f, 14f), upperCase: true);
            lines = kit.Text(rect, "Linhas", string.Empty, kit.Bold, 22f, color, TextAlignmentOptions.TopLeft, HudKit.Track(0.88f, 22f), upperCase: true);
            lines.lineSpacing = 8f;
            column = rect.gameObject;
        }

        private static void BuildThumbnails(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            RectTransform row = HudKit.PlaceTopLeft(HudKit.Rect("Miniaturas", panel), Left, 571.8f, 7f * 84f + 6f * 12f, 106f);
            HudKit.Row(row.gameObject, 12f, TextAnchor.UpperLeft, controlWidth: false, controlHeight: false);

            var serialized = new SerializedObject(wizard);
            SerializedProperty frames = serialized.FindProperty("leaderThumbnails");
            SerializedProperty portraits = serialized.FindProperty("leaderThumbnailPortraits");
            frames.arraySize = 7;
            portraits.arraySize = 7;
            for (int i = 0; i < 7; i++)
            {
                Image bg = kit.Fill(row, $"Líder {i + 1}", kit.Theme.PanelRaised, raycast: true);
                HudKit.FixedSize(bg.gameObject, 84f, 106f);
                Image photo = kit.CoverImage(bg.transform, "Retrato", null);
                Image border = kit.Border(bg.transform, kit.Theme.BorderSubtle);

                Button button = bg.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.transition = Selectable.Transition.None;

                Frame(kit, frames.GetArrayElementAtIndex(i), button, border, photo, kit.Shape("Borda3px_9s"));
                portraits.GetArrayElementAtIndex(i).objectReferenceValue = photo;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- 02b · Colônia ----------

        private static void BuildColonyStep(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            Title(kit, panel, "Nomeie a colônia", "O nome vai para a placa no topo da HUD, para o save e para os eventos.");

            RectTransform flagRect = HudKit.PlaceTopLeft(HudKit.Rect("Prévia da bandeira", panel), Left, CardsTop, 326.4f, 217.6f);
            Flag(kit, flagRect, wizard, "flagPreview", 122.4f);

            const float fieldsX = Left + 390.4f;
            BuildNameField(kit, panel, wizard, fieldsX, CardsTop);

            var serialized = new SerializedObject(wizard);
            SerializedProperty colors = serialized.FindProperty("colorSwatches");
            SerializedProperty symbols = serialized.FindProperty("symbolSwatches");
            SerializedProperty symbolIcons = serialized.FindProperty("symbolSwatchIcons");
            colors.arraySize = 5;
            symbols.arraySize = 5;
            symbolIcons.arraySize = 5;

            RectTransform colorRow = SwatchGroup(kit, panel, "Cor", fieldsX, CardsTop + 113f);
            RectTransform symbolRow = SwatchGroup(kit, panel, "Símbolo", fieldsX, CardsTop + 228f);
            for (int i = 0; i < 5; i++)
            {
                Image colorFill = kit.Fill(colorRow, $"Cor {i + 1}", kit.Theme.PanelRaised, raycast: true);
                HudKit.FixedSize(colorFill.gameObject, 56f, 56f);
                Image colorBorder = kit.Border(colorFill.transform, kit.Theme.Border);
                Frame(kit, colors.GetArrayElementAtIndex(i), AddButton(colorFill), colorBorder, null, kit.Shape("Borda2px_9s"));

                Image symbolFill = kit.Fill(symbolRow, $"Símbolo {i + 1}", kit.Theme.PanelRaised, raycast: true);
                HudKit.FixedSize(symbolFill.gameObject, 56f, 56f);
                Image icon = kit.Image(symbolFill.transform, "Ícone", null, kit.Theme.TextPrimary);
                HudKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(31.2f, 31.2f));
                Image symbolBorder = kit.Border(symbolFill.transform, kit.Theme.Border);
                Frame(kit, symbols.GetArrayElementAtIndex(i), AddButton(symbolFill), symbolBorder, null, kit.Shape("Borda2px_9s"));
                symbolIcons.GetArrayElementAtIndex(i).objectReferenceValue = icon;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildNameField(HudKit kit, RectTransform panel, NewGameWizard wizard, float x, float y)
        {
            TMP_Text label = kit.Text(panel, "Rótulo do nome", "Nome da colônia", kit.Bold, 14f, kit.Theme.TextTertiary,
                TextAlignmentOptions.TopLeft, HudKit.Track(1.4f, 14f), upperCase: true);
            HudKit.PlaceTopLeft(label.rectTransform, x, y, 520f, 17f);

            Image box = kit.Fill(panel, "Nome da colônia", kit.Theme.Panel, raycast: true);
            HudKit.PlaceTopLeft(box.rectTransform, x, y + 25f, 520f, 56f);
            kit.Border(box.transform, kit.Theme.Border);

            RectTransform area = HudKit.Rect("Área de texto", box.transform);
            HudKit.Stretch(area);
            area.offsetMin = new Vector2(16f, 6f);
            area.offsetMax = new Vector2(-16f, -6f);
            area.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholder = kit.Text(area, "Placeholder", "Nova Cidade", kit.ExtraBold, 34f, kit.Theme.TextTertiary,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(2.04f, 34f), upperCase: true);
            HudKit.Stretch(placeholder.rectTransform);
            TextMeshProUGUI text = kit.Text(area, "Texto", string.Empty, kit.ExtraBold, 34f, kit.Theme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(2.04f, 34f), upperCase: true);
            HudKit.Stretch(text.rectTransform);

            TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = kit.ExtraBold;
            input.pointSize = 34f;
            input.characterLimit = 24;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.caretColor = kit.Theme.TextPrimary;
            input.customCaretColor = true;
            input.selectionColor = WithAlpha(kit.Theme.Accent, 0.45f);
            input.targetGraphic = box;
            HudKit.Set(wizard, "colonyNameInput", input);
        }

        private static RectTransform SwatchGroup(HudKit kit, RectTransform panel, string label, float x, float y)
        {
            TMP_Text title = kit.Text(panel, $"Rótulo {label}", label, kit.Bold, 14f, kit.Theme.TextTertiary,
                TextAlignmentOptions.TopLeft, HudKit.Track(1.4f, 14f), upperCase: true);
            HudKit.PlaceTopLeft(title.rectTransform, x, y, 328f, 17f);

            RectTransform row = HudKit.PlaceTopLeft(HudKit.Rect($"Opções de {label.ToLowerInvariant()}", panel), x, y + 27f, 328f, 56f);
            HudKit.Row(row.gameObject, 12f, TextAnchor.UpperLeft, controlWidth: false, controlHeight: false);
            return row;
        }

        // ---------- 02c · Mapa ----------

        private static void BuildMapStep(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            Title(kit, panel, "Escolha onde recomeçar", "Cada mapa força uma estratégia. Os pontos da arte são os destinos de expedição desse mapa.");

            var serialized = new SerializedObject(wizard);
            SerializedProperty cards = serialized.FindProperty("mapCards");
            cards.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                MapCard(kit, panel, Left + i * (CardWidth + CardGap), cards.GetArrayElementAtIndex(i), i);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MapCard(HudKit kit, RectTransform panel, float x, SerializedProperty view, int index)
        {
            Image card = Card(kit, panel, $"Mapa {index + 1}", x, new RectOffset(0, 0, 0, 0), 0f);

            RectTransform artFrame = HudKit.Rect("Arte", card.transform);
            HudKit.FixedSize(artFrame.gameObject, CardWidth, 266.67f);
            Image art = kit.CoverImage(artFrame, "Imagem", null);

            RectTransform info = HudKit.Rect("Info", card.transform);
            HudKit.Column(info.gameObject, 8f, TextAnchor.UpperLeft, new RectOffset(18, 18, 16, 18), controlWidth: true, controlHeight: true, expandWidth: true);

            // O selo não estica na largura do cartão: fica numa linha própria alinhada à esquerda.
            RectTransform badgeHolder = HudKit.Rect("Selo", info);
            HudKit.Row(badgeHolder.gameObject, 0f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true, expandWidth: false);
            Image badge = kit.Fill(badgeHolder, "Fundo", kit.Theme.Moss);
            HudKit.Row(badge.gameObject, 0f, TextAnchor.MiddleLeft, new RectOffset(6, 6, 2, 2), controlWidth: true, controlHeight: true);
            TMP_Text badgeText = kit.Text(badge.transform, "Texto", string.Empty, kit.SemiBold, 12f, kit.Theme.TextInverse,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(0.96f, 12f), upperCase: true);

            TMP_Text title = kit.Text(info, "Nome", string.Empty, kit.ExtraBold, 28f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.56f, 28f), upperCase: true);
            TMP_Text description = kit.Text(info, "Descrição", string.Empty, kit.Body, 14f, kit.Theme.TextSecondary,
                TextAlignmentOptions.TopLeft, wrap: true);

            view.FindPropertyRelative("art").objectReferenceValue = art;
            view.FindPropertyRelative("badge").objectReferenceValue = badgeHolder.gameObject;
            view.FindPropertyRelative("badgeText").objectReferenceValue = badgeText;
            view.FindPropertyRelative("title").objectReferenceValue = title;
            view.FindPropertyRelative("description").objectReferenceValue = description;
            view.FindPropertyRelative("wood").objectReferenceValue = StatRow(kit, info, "Madeira");
            view.FindPropertyRelative("scrap").objectReferenceValue = StatRow(kit, info, "Sucata");
            view.FindPropertyRelative("entrances").objectReferenceValue = StatRow(kit, info, "Entradas de horda");
            view.FindPropertyRelative("contamination").objectReferenceValue = StatRow(kit, info, "Contaminação");

            Image border = kit.Border(card.transform, kit.Theme.Border);
            Frame(kit, view.FindPropertyRelative("frame"), AddButton(card), border, null, kit.Shape("Borda2px_9s"));
        }

        private static TMP_Text StatRow(HudKit kit, RectTransform parent, string label)
        {
            RectTransform row = HudKit.Rect(label, parent);
            HudKit.FixedSize(row.gameObject, -1f, 17f);
            TMP_Text name = kit.Text(row, "Rótulo", label, kit.SemiBold, 12f, kit.Theme.TextTertiary, TextAlignmentOptions.MidlineLeft,
                HudKit.Track(0.96f, 12f), upperCase: true);
            HudKit.Stretch(name.rectTransform);
            TMP_Text value = kit.Text(row, "Valor", string.Empty, kit.Bold, 14f, kit.Theme.TextPrimary, TextAlignmentOptions.MidlineRight,
                HudKit.Track(1.4f, 14f), upperCase: true);
            HudKit.Stretch(value.rectTransform);
            return value;
        }

        // ---------- 02d · Dificuldade ----------

        private static void BuildDifficultyStep(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            Title(kit, panel, "Defina o peso da sobrevivência", "A velocidade do tempo muda a qualquer momento. A dificuldade fica fixa.");

            var serialized = new SerializedObject(wizard);
            SerializedProperty cards = serialized.FindProperty("difficultyCards");
            cards.arraySize = 3;
            Sprite skull = kit.Icon("ameaca_morte");
            for (int i = 0; i < 3; i++)
            {
                DifficultyCard(kit, panel, Left + i * (CardWidth + CardGap), cards.GetArrayElementAtIndex(i), i, skull);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            BuildSandbox(kit, panel, wizard);
        }

        private static void DifficultyCard(HudKit kit, RectTransform panel, float x, SerializedProperty view, int index, Sprite skull)
        {
            Image card = Card(kit, panel, $"Dificuldade {index + 1}", x, new RectOffset(20, 20, 20, 20), 10f);

            RectTransform skulls = HudKit.Rect("Caveiras", card.transform);
            HudKit.Row(skulls.gameObject, 4f, TextAnchor.MiddleLeft, controlWidth: false, controlHeight: false);
            HudKit.FixedSize(skulls.gameObject, -1f, 24f);
            SerializedProperty skullList = view.FindPropertyRelative("skulls");
            skullList.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                Image icon = kit.Image(skulls, $"Caveira {i + 1}", skull, kit.Theme.TextTertiary);
                HudKit.FixedSize(icon.gameObject, 24f, 24f);
                skullList.GetArrayElementAtIndex(i).objectReferenceValue = icon;
            }

            view.FindPropertyRelative("title").objectReferenceValue = kit.Text(card.transform, "Nome", string.Empty, kit.Black, 44f,
                kit.Theme.TextPrimary, TextAlignmentOptions.TopLeft, HudKit.Track(0.88f, 44f), upperCase: true);
            view.FindPropertyRelative("description").objectReferenceValue = kit.Text(card.transform, "Descrição", string.Empty, kit.Body, 14f,
                kit.Theme.TextSecondary, TextAlignmentOptions.TopLeft, wrap: true);
            view.FindPropertyRelative("rules").objectReferenceValue = kit.Text(card.transform, "Regras", string.Empty, kit.Body, 14f,
                kit.Theme.TextSecondary, TextAlignmentOptions.TopLeft, wrap: true);

            Image border = kit.Border(card.transform, kit.Theme.Border);
            Frame(kit, view.FindPropertyRelative("frame"), AddButton(card), border, null, kit.Shape("Borda2px_9s"));
        }

        private static void BuildSandbox(HudKit kit, RectTransform panel, NewGameWizard wizard)
        {
            Image box = kit.Fill(panel, "Sandbox", new Color(0f, 0f, 0f, 0f), raycast: true);
            HudKit.PlaceTopLeft(box.rectTransform, Left, 411f, 1296f, 59f);
            Image dashed = kit.Image(box.transform, "Borda", kit.Shape("BordaTracejada_9s"), kit.Theme.Border);
            HudKit.Stretch(dashed.rectTransform);

            RectTransform check = HudKit.Place(HudKit.Rect("Caixa", box.transform), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(22f, 22f));
            Image checkBorder = kit.Image(check, "Borda", kit.Shape("Borda2px_9s"), kit.Theme.TextSecondary);
            HudKit.Stretch(checkBorder.rectTransform);
            Image mark = kit.Fill(check, "Marca", kit.Theme.Accent);
            HudKit.Place(mark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));

            TMP_Text text = kit.Text(box.transform, "Texto", "Modo Sandbox: sem condição de vitória, com chaves para desligar hordas, doenças e geada.",
                kit.Body, 18f, kit.Theme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            HudKit.Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(1200f, 25f));

            Toggle toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = mark;
            toggle.transition = Selectable.Transition.None;
            toggle.isOn = false;
            HudKit.Set(wizard, "sandboxToggle", toggle);
        }

        // ---------- Resumo da partida ----------

        private static void BuildSummary(HudKit kit, RectTransform root, NewGameWizard wizard)
        {
            Image panel = kit.Fill(root, "Resumo da partida", kit.Theme.Panel, raycast: true);
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(-SummaryWidth, 0f);
            rect.offsetMax = new Vector2(0f, -HeaderHeight);
            HudKit.Column(panel.gameObject, 28f, TextAnchor.UpperLeft, new RectOffset(40, 40, 40, 40), controlWidth: true, controlHeight: true, expandWidth: true);

            Image leftLine = kit.Fill(panel.transform, "Linha", kit.Theme.BorderSubtle);
            HudKit.IgnoreLayout(leftLine.gameObject);
            RectTransform lineRect = leftLine.rectTransform;
            lineRect.anchorMin = Vector2.zero;
            lineRect.anchorMax = new Vector2(0f, 1f);
            lineRect.pivot = new Vector2(0f, 0.5f);
            lineRect.offsetMin = Vector2.zero;
            lineRect.offsetMax = new Vector2(1f, 0f);

            SectionLabel(kit, panel.transform, "Resumo da partida");

            RectTransform colony = HudKit.Rect("Colônia", panel.transform);
            HudKit.Row(colony.gameObject, 16f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true);
            RectTransform flag = HudKit.Rect("Bandeira", colony);
            HudKit.FixedSize(flag.gameObject, 96f, 64f);
            Flag(kit, flag, wizard, "summary.flag", 36f);
            RectTransform names = HudKit.Rect("Nome", colony);
            HudKit.Column(names.gameObject, 2f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true, expandWidth: true);
            HudKit.Set(wizard, "summary.colonyName", kit.Text(names, "Colônia", string.Empty, kit.ExtraBold, 34f, kit.Theme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(2.04f, 34f), upperCase: true));
            HudKit.Set(wizard, "summary.leaderAndMap", kit.Text(names, "Líder e mapa", string.Empty, kit.Body, 14f, kit.Theme.TextSecondary,
                TextAlignmentOptions.MidlineLeft));

            RectTransform stats = HudKit.Rect("Valores iniciais", panel.transform);
            HudKit.Column(stats.gameObject, 14f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: true);
            StatPair(kit, stats, wizard, "families", "recurso_populacao", "Famílias", "hope", "status_esperanca", "Esperança");
            StatPair(kit, stats, wizard, "wood", "recurso_madeira", "Madeira", "scrap", "recurso_sucata", "Sucata");
            StatPair(kit, stats, wizard, "foodDays", "recurso_comida", "Dias comida", "waterDays", "recurso_agua", "Dias água");
            StatPair(kit, stats, wizard, "firstHorde", "ameaca_horda", "1ª horda", "entrances", "construcao_portal", "Entradas");

            RectTransform risk = HudKit.Rect("Risco", panel.transform);
            HudKit.Column(risk.gameObject, 8f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: true);
            SectionLabel(kit, risk, "Risco");
            RectTransform marks = HudKit.Rect("Marcas", risk);
            HudKit.Row(marks.gameObject, 6f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            HudKit.FixedSize(marks.gameObject, -1f, 10f);
            var segments = new Object[5];
            for (int i = 0; i < segments.Length; i++)
            {
                Image segment = kit.Fill(marks, $"Marca {i + 1}", kit.Theme.BorderSubtle);
                LayoutElement element = segment.gameObject.AddComponent<LayoutElement>();
                element.flexibleWidth = 1f;
                segments[i] = segment;
            }

            HudKit.SetArray(wizard, "summary.riskSegments", segments);
            HudKit.Set(wizard, "summary.riskLabel", kit.Text(risk, "Nível", string.Empty, kit.Bold, 22f, kit.Theme.Good,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.88f, 22f), upperCase: true));

            RectTransform effects = HudKit.Rect("Efeitos do líder", panel.transform);
            HudKit.Column(effects.gameObject, 10f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true, expandWidth: true);
            SectionLabel(kit, effects, "Efeitos do líder");
            HudKit.Set(wizard, "summary.buffRow", TagRow(effects, "Bônus"));
            HudKit.Set(wizard, "summary.debuffRow", TagRow(effects, "Penalidades"));
            HudKit.Set(wizard, "summary.tagTemplate", TagTemplate(kit, effects));
        }

        private static void StatPair(HudKit kit, RectTransform parent, NewGameWizard wizard,
            string leftField, string leftIcon, string leftLabel, string rightField, string rightIcon, string rightLabel)
        {
            RectTransform row = HudKit.Rect("Linha", parent);
            HudKit.Row(row.gameObject, 16f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true, expandWidth: true);
            HudKit.Set(wizard, $"summary.{leftField}", Stat(kit, row, leftIcon, leftLabel));
            HudKit.Set(wizard, $"summary.{rightField}", Stat(kit, row, rightIcon, rightLabel));
        }

        private static TMP_Text Stat(HudKit kit, RectTransform parent, string icon, string label)
        {
            RectTransform cell = HudKit.Rect(label, parent);
            HudKit.Row(cell.gameObject, 8f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true);
            LayoutElement element = cell.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minWidth = 0f;

            Image image = kit.Image(cell, "Ícone", kit.Icon(icon), kit.Theme.TextPrimary);
            HudKit.FixedSize(image.gameObject, 24f, 24f);
            TMP_Text value = kit.Text(cell, "Valor", "0", kit.Bold, 24f, kit.Theme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            kit.Text(cell, "Rótulo", label, kit.SemiBold, 12f, kit.Theme.TextTertiary, TextAlignmentOptions.MidlineLeft,
                HudKit.Track(0.96f, 12f), upperCase: true);
            return value;
        }

        private static RectTransform TagRow(RectTransform parent, string name)
        {
            RectTransform row = HudKit.Rect(name, parent);
            HudKit.Row(row.gameObject, 8f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true);
            return row;
        }

        private static Image TagTemplate(HudKit kit, RectTransform parent)
        {
            Image tag = kit.Image(parent, "Etiqueta (modelo)", kit.Shape("Borda1px_9s"), kit.Theme.Good);
            HudKit.Row(tag.gameObject, 0f, TextAnchor.MiddleLeft, new RectOffset(8, 8, 3, 3), controlWidth: true, controlHeight: true);
            kit.Text(tag.transform, "Texto", "Etiqueta", kit.Bold, 14f, kit.Theme.Good, TextAlignmentOptions.MidlineLeft,
                HudKit.Track(1.4f, 14f), upperCase: true);
            HudKit.IgnoreLayout(tag.gameObject);
            tag.gameObject.SetActive(false);
            return tag;
        }

        private static void SectionLabel(HudKit kit, Transform parent, string text)
        {
            kit.Text(parent, text, text, kit.Bold, 14f, kit.Theme.TextTertiary, TextAlignmentOptions.TopLeft,
                HudKit.Track(1.4f, 14f), upperCase: true);
        }

        // ---------- Peças comuns ----------

        /// <summary>Bandeira do Figma: tecido com entalhe à direita e o símbolo centrado na parte reta.</summary>
        private static void Flag(HudKit kit, RectTransform parent, NewGameWizard wizard, string field, float symbolSize)
        {
            Image fabric = kit.Image(parent, "Tecido", kit.Shape("Bandeira"), kit.Theme.Accent);
            fabric.preserveAspect = false;
            HudKit.Stretch(fabric.rectTransform);

            Image symbol = kit.Image(parent, "Símbolo", null, kit.Theme.TextPrimary);
            RectTransform symbolRect = symbol.rectTransform;
            symbolRect.anchorMin = new Vector2(0.46f, 0.5f);
            symbolRect.anchorMax = new Vector2(0.46f, 0.5f);
            symbolRect.pivot = new Vector2(0.5f, 0.5f);
            symbolRect.anchoredPosition = Vector2.zero;
            symbolRect.sizeDelta = new Vector2(symbolSize, symbolSize);

            HudKit.Set(wizard, $"{field}.fabric", fabric);
            HudKit.Set(wizard, $"{field}.symbol", symbol);
        }

        /// <summary>Cartão com fundo elevado, altura pelo conteúdo, ancorado no topo em x.</summary>
        private static Image Card(HudKit kit, RectTransform panel, string name, float x, RectOffset padding, float spacing)
        {
            Image card = kit.Fill(panel, name, kit.Theme.PanelRaised, raycast: true);
            HudKit.PlaceTopLeft(card.rectTransform, x, CardsTop, CardWidth, 200f);
            HudKit.Column(card.gameObject, spacing, TextAnchor.UpperLeft, padding, controlWidth: true, controlHeight: true, expandWidth: true);
            HudKit.Fit(card.gameObject, false, true);
            return card;
        }

        private static Button AddButton(Image target)
        {
            Button button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.None;
            return button;
        }

        private static void Frame(HudKit kit, SerializedProperty frame, Button button, Image border, Image dimmed, Sprite selectedBorder)
        {
            frame.FindPropertyRelative("button").objectReferenceValue = button;
            frame.FindPropertyRelative("border").objectReferenceValue = border;
            frame.FindPropertyRelative("dimmed").objectReferenceValue = dimmed;
            frame.FindPropertyRelative("normalBorder").objectReferenceValue = kit.Shape("Borda1px_9s");
            frame.FindPropertyRelative("selectedBorder").objectReferenceValue = selectedBorder;
        }

        private static void Line(HudKit kit, RectTransform parent, string name, bool bottom)
        {
            Image line = kit.Fill(parent, name, kit.Theme.BorderSubtle);
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0f, bottom ? 0f : 1f);
            rect.anchorMax = new Vector2(1f, bottom ? 0f : 1f);
            rect.pivot = new Vector2(0.5f, bottom ? 0f : 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 1f);
        }

        /// <summary>Desliga o Canvas antigo e os scripts da tela antiga, que ainda trocariam o líder pelas setas.</summary>
        private static void DisableLegacy(GameObject keep, NewGameSetupManager manager)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.transform.parent != null || canvas.gameObject == keep)
                {
                    continue;
                }

                Undo.RecordObject(canvas.gameObject, "Desligar Novo jogo antigo");
                canvas.gameObject.SetActive(false);
                Debug.Log($"[Reclaim] Canvas antigo desligado: {canvas.name}", canvas);
            }

            foreach (MonoBehaviour legacy in new MonoBehaviour[]
                     {
                         manager.GetComponent<CharacterSelectionUI>(),
                         manager.GetComponent<NewGameSetupSelectionUI>()
                     })
            {
                if (legacy == null) continue;

                Undo.RecordObject(legacy, "Desligar Novo jogo antigo");
                legacy.enabled = false;
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
