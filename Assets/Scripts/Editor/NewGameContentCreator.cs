using Reclaim.Flow;
using Reclaim.Leaders;
using UnityEditor;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Cria o catálogo do Novo Jogo com os mapas, dificuldades e opções de bandeira do Figma
    /// (página 02 · Novo jogo). Assets que já existem não são sobrescritos, para não perder ajustes.
    /// </summary>
    internal static class NewGameContentCreator
    {
        private const string Folder = "Assets/Data/NovoJogo";
        private const string CatalogPath = Folder + "/CatalogoNovoJogo.asset";
        private const string ArtFolder = "Assets/UI/NewGame_UI";
        private const string MapArt = ArtFolder + "/gpt-image-1.5_concept_design_sheet_1.4_concept_art_post-apocalyptic_game_map_interface_dark_ru-0";

        // Ordem das miniaturas no Figma: Helena, Kaelen, Maya, Silas, Nara, Jax, Aris.
        private static readonly string[] LeaderAssets = { "1", "7", "2", "3", "4", "5", "6" };
        private const int ArisIndex = 6;

        public static NewGameCatalog EnsureCatalog(HudKit kit)
        {
            NewGameCatalog existing = AssetDatabase.LoadAssetAtPath<NewGameCatalog>(CatalogPath);
            if (existing != null)
            {
                // A bandeira é refeita sempre: paleta e símbolos vêm do Figma, não de ajuste manual.
                ConfigureFlag(kit, existing);
                return existing;
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/Data", "NovoJogo");
            }

            LeaderData[] leaders = LoadLeaders();
            AddArisEffects(leaders[ArisIndex]);

            var catalog = ScriptableObject.CreateInstance<NewGameCatalog>();
            catalog.Configure(leaders, CreateMaps(), CreateDifficulties(), SpecializationIcons(), ArisIndex, 0, 1);
            ConfigureFlag(kit, catalog);
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static LeaderData[] LoadLeaders()
        {
            var leaders = new LeaderData[LeaderAssets.Length];
            for (int i = 0; i < LeaderAssets.Length; i++)
            {
                leaders[i] = AssetDatabase.LoadAssetAtPath<LeaderData>($"Assets/Data/{LeaderAssets[i]}.asset");
                if (leaders[i] == null)
                {
                    Debug.LogWarning($"[Reclaim] Líder não encontrado: Assets/Data/{LeaderAssets[i]}.asset");
                }
            }

            return leaders;
        }

        /// <summary>O Figma só detalha a Aris; os outros líderes ganham efeitos quando o design existir.</summary>
        private static void AddArisEffects(LeaderData aris)
        {
            if (aris == null || aris.Effects.Length > 0)
            {
                return;
            }

            var serialized = new SerializedObject(aris);
            SerializedProperty effects = serialized.FindProperty("effects");
            (string label, string value, bool penalty)[] values =
            {
                ("Felicidade", "+30%", false),
                ("Chance de revolta", "−20%", false),
                ("Consumo", "+10%", true),
                ("Produtividade", "−10%", true)
            };

            effects.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                effect.FindPropertyRelative("label").stringValue = values[i].label;
                effect.FindPropertyRelative("value").stringValue = values[i].value;
                effect.FindPropertyRelative("isPenalty").boolValue = values[i].penalty;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static NewGameMap[] CreateMaps()
        {
            return new[]
            {
                CreateMap("Mapa_ValeDasRuinas", "Vale das Ruínas", "Cidade tomada pela mata, com um rio no meio. Tem um pouco de tudo.",
                    MapArt + ".jpg", "Primeira partida", 1.1f, 1.1f, 3, 0.10f, 0),
                CreateMap("Mapa_LagoRubro", "Lago Rubro", "Pântano em volta de um lago vermelho. A névoa nunca levanta e esconde quem se aproxima.",
                    MapArt + " (1).jpg", string.Empty, 0.8f, 0.9f, 4, 0.35f, 1),
                CreateMap("Mapa_TerrasFendidas", "Terras Fendidas", "Rocha rachada com fendas que ainda soltam calor. Pouca árvore, muita sucata, poucos acessos.",
                    MapArt + " (2).jpg", string.Empty, 0.5f, 1.4f, 2, 0.15f, 1)
            };
        }

        private static NewGameMap CreateMap(string file, string name, string text, string artPath, string badge,
            float wood, float scrap, int entrances, float contamination, int risk)
        {
            var map = ScriptableObject.CreateInstance<NewGameMap>();
            map.Configure(name, text, AssetDatabase.LoadAssetAtPath<Sprite>(artPath), badge, wood, scrap, entrances, contamination, risk);
            AssetDatabase.CreateAsset(map, $"{Folder}/{file}.asset");
            return map;
        }

        private static DifficultyDefinition[] CreateDifficulties()
        {
            DifficultyDefinition survivor = CreateDifficulty("Dificuldade_Sobrevivente", "Sobrevivente",
                "Para conhecer os sistemas. Erros custam, mas dá tempo de corrigir.",
                "Primeira horda na noite 7\nConsumo ×0,8\nSave livre", 1, 0);
            survivor.ConfigureStart(6, 70, 160, 160, 14, 14, 7, 0.8f);

            DifficultyDefinition reclaimer = CreateDifficulty("Dificuldade_Recuperador", "Recuperador",
                "O jogo como foi pensado. Escassez real, crises a cada poucos dias.",
                "Primeira horda na noite 5\nConsumo ×1,0\nSave livre", 2, 1);
            reclaimer.ConfigureStart(5, 60, 120, 120, 10, 10, 5, 1f);

            DifficultyDefinition lastBreath = CreateDifficulty("Dificuldade_UltimoSuspiro", "Último Suspiro",
                "Para quem já venceu. Pouco de tudo, hordas cedo e um único save.",
                "Primeira horda na noite 3\nConsumo ×1,25\nIronman: 1 save, sem recarregar", 3, 2);
            lastBreath.ConfigureStart(4, 45, 80, 80, 6, 6, 3, 1.25f);

            DifficultyDefinition[] all = { survivor, reclaimer, lastBreath };
            foreach (DifficultyDefinition difficulty in all)
            {
                EditorUtility.SetDirty(difficulty);
            }

            return all;
        }

        private static DifficultyDefinition CreateDifficulty(string file, string name, string text, string rules, int level, int risk)
        {
            var difficulty = ScriptableObject.CreateInstance<DifficultyDefinition>();
            difficulty.Configure(name, text, rules, level, risk);
            AssetDatabase.CreateAsset(difficulty, $"{Folder}/{file}.asset");
            return difficulty;
        }

        private const string FlagSymbolFolder = HudKit.FlagSymbolFolder;
        private const int WhiteIndex = 5;

        private static void ConfigureFlag(HudKit kit, NewGameCatalog catalog)
        {
            var flag = new FlagDesign
            {
                Shape = FlagShape.Retangulo,
                Pattern = FlagPattern.Lisa,
                FieldColors = new[] { 0, 2, 4 },
                Symbols = new[] { 0, FlagDesign.NoSymbol },
                SymbolColors = new[] { WhiteIndex, WhiteIndex }
            };

            catalog.ConfigureFlag(FlagColors(kit), FlagSymbols(), flag);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        // As cinco do Figma (Ferrugem, Musgo, Osso, Aço, Carvão), Branco (cor inicial dos símbolos) e
        // tons gastos que combinam com elas: Preto, Sangue, Ocre, Oliva, Marinho, Ameixa.
        private static Color[] FlagColors(HudKit kit) => new[]
        {
            kit.Theme.Accent, kit.Theme.Moss, kit.Theme.TextPrimary, kit.Theme.Info, kit.Theme.PanelRaised,
            Hex("F2EFE8"), Hex("141414"), Hex("8E2A23"), Hex("C9962E"), Hex("5C6B2E"), Hex("233A5C"), Hex("5B3550")
        };

        /// <summary>Os 48 ícones da página "Icones pars Bndeiras", na ordem do nome do arquivo.</summary>
        private static Sprite[] FlagSymbols()
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { FlagSymbolFolder });
            var paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++)
            {
                paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
            }

            System.Array.Sort(paths, System.StringComparer.Ordinal);
            var symbols = new Sprite[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                symbols[i] = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
            }

            if (symbols.Length == 0)
            {
                Debug.LogWarning($"[Reclaim] Nenhum símbolo de bandeira em {FlagSymbolFolder}.");
            }

            return symbols;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;

        // Mesma ordem do enum LeaderSpecialization.
        private static Sprite[] SpecializationIcons()
        {
            string[] files = { "eng", "MLI", "BOT", "MED", "NOM", "SUC", "COM" };
            var icons = new Sprite[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                icons[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{files[i]}.png");
            }

            return icons;
        }
    }
}
