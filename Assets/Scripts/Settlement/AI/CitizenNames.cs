using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>Sorteia nomes e sobrenomes dos moradores. Listas do CitizenAISettings substituem as padrão.</summary>
    public static class CitizenNames
    {
        private static readonly string[] DefaultMale =
        {
            "Abel", "Artur", "Bento", "Caio", "Davi", "Elias", "Enzo", "Felipe", "Gael", "Heitor",
            "Igor", "Joel", "Lauro", "Lucas", "Mateus", "Murilo", "Noé", "Otávio", "Rui", "Samuel",
            "Téo", "Tomás", "Vicente", "Yuri"
        };

        private static readonly string[] DefaultFemale =
        {
            "Alice", "Ana", "Bia", "Cecília", "Clara", "Dora", "Elisa", "Flora", "Helena", "Iara",
            "Joana", "Lara", "Lia", "Luna", "Maia", "Marta", "Nina", "Olga", "Rosa", "Sara",
            "Teresa", "Vera", "Yara", "Zoé"
        };

        private static readonly string[] DefaultSurnames =
        {
            "Almeida", "Barros", "Cardoso", "Duarte", "Esteves", "Falcão", "Garcia", "Lacerda", "Moraes", "Nogueira",
            "Pacheco", "Queiroz", "Ramos", "Siqueira", "Teixeira", "Vasconcelos", "Xavier", "Zanetti"
        };

        public static string PickFirstName(CitizenAISettings settings, CitizenKind kind)
        {
            bool male = kind == CitizenKind.Man || kind == CitizenKind.Child && Random.value < 0.5f;
            string[] custom = male ? settings.MaleNames : settings.FemaleNames;
            return Pick(custom, male ? DefaultMale : DefaultFemale);
        }

        public static string PickSurname(CitizenAISettings settings)
        {
            return Pick(settings.Surnames, DefaultSurnames);
        }

        private static string Pick(string[] custom, string[] fallback)
        {
            string[] source = custom != null && custom.Length > 0 ? custom : fallback;
            return source[Random.Range(0, source.Length)];
        }
    }
}
