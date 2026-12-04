using System.Collections.Generic;
using Reclaim.Economy;
using Reclaim.Population;

namespace Reclaim.Events
{
    /// <summary>
    /// Eventos que a partida usa quando o EventManager da cena não tem nenhum EventData atribuído.
    /// Cobrem os dilemas básicos da colônia: gente chegando, saqueadores, exploração, doença, fome,
    /// esperança baixa e frio. Para trocar ou ampliar, crie assets em Reclaim/Eventos/Evento e
    /// arraste para o Event Database do EventManager: com a lista preenchida, estes deixam de valer.
    /// </summary>
    public static class DefaultEvents
    {
        private const int TicksPerDay = 96;

        public static List<EventData> Build(FamilyPresetData joinerPreset)
        {
            List<EventData> events = new List<EventData>
            {
                EventData.CreateRuntime("caravana", "Caravana na estrada",
                    "Uma família de sobreviventes pede abrigo no portão. Estão magros, mas ainda de pé.",
                    EventTriggerMode.RandomWeighted, 1f, TicksPerDay * 6, 3, new[]
                    {
                        EventChoice.Create("acolher", "Acolher", "A família se junta ao acampamento.",
                            new[] { Res(ResourceType.Food, -20f), Res(ResourceType.Water, -20f) },
                            hope: 5f, joiner: joinerPreset, joiners: 1),
                        EventChoice.Create("recusar", "Mandar seguir viagem", "Eles seguem em silêncio. Alguns aqui não gostaram.",
                            hope: -4f)
                    }),

                EventData.CreateRuntime("saqueadores", "Saqueadores",
                    "Um bando armado cerca o acampamento e exige suprimentos para ir embora.",
                    EventTriggerMode.RandomWeighted, 0.8f, TicksPerDay * 5, 4, new[]
                    {
                        EventChoice.Create("pagar", "Entregar suprimentos", "Eles levam a carga e somem na poeira.",
                            new[] { Res(ResourceType.Scrap, -20f), Res(ResourceType.Food, -15f) }, hope: -2f),
                        EventChoice.Create("resistir", "Resistir", "Os saqueadores fogem, mas houve feridos.",
                            impact: new EventFamilyImpact(2, health: -18f, morale: -6f), hope: 4f)
                    }),

                EventData.CreateRuntime("ruinas", "Ruínas promissoras",
                    "Batedores encontraram um galpão desabado cheio de metal e madeira aproveitável.",
                    EventTriggerMode.RandomWeighted, 1.2f, TicksPerDay * 4, 2, new[]
                    {
                        EventChoice.Create("explorar", "Mandar uma equipe", "A equipe volta carregada, com alguns arranhões.",
                            new[] { Res(ResourceType.Scrap, 35f), Res(ResourceType.Wood, 15f) },
                            new EventFamilyImpact(1, health: -10f)),
                        EventChoice.Create("ignorar", "Não arriscar", "O galpão fica para outro dia.")
                    }),

                EventData.CreateRuntime("doenca", "Febre no acampamento",
                    "Várias pessoas acordaram com febre alta. Pode se espalhar.",
                    EventTriggerMode.RandomWeighted, 0.7f, TicksPerDay * 6, 5, new[]
                    {
                        EventChoice.Create("remedios", "Usar os remédios", "A febre cede em poucos dias.",
                            new[] { Res(ResourceType.Medicine, -5f) }, new EventFamilyImpact(0, cure: 1f), hope: 3f),
                        EventChoice.Create("isolar", "Isolar os doentes", "O isolamento segura o contágio, mas pesa no ânimo.",
                            impact: new EventFamilyImpact(2, health: -10f, morale: -8f, sickness: 0.5f), hope: -3f)
                    }),

                EventData.CreateRuntime("fome", "A despensa está no fim",
                    "Sobra comida para poucos dias. É preciso decidir agora.",
                    EventTriggerMode.ConditionalCritical, 1f, TicksPerDay * 3, 1, new[]
                    {
                        EventChoice.Create("racionar", "Racionar", "Todos comem menos. Ninguém está feliz.",
                            impact: new EventFamilyImpact(0, hunger: 8f, morale: -8f), timedHopePerDay: -2f, timedHopeDays: 3f),
                        EventChoice.Create("cacar", "Caçar na mata", "Os caçadores trazem carne, e um deles volta ferido.",
                            new[] { Res(ResourceType.Food, 45f) }, new EventFamilyImpact(1, health: -15f))
                    }).WithLowFood(0.12f),

                EventData.CreateRuntime("desanimo", "Ninguém acredita mais",
                    "As conversas na fogueira viraram reclamação. A colônia precisa de um motivo para continuar.",
                    EventTriggerMode.ConditionalCritical, 1f, TicksPerDay * 4, 2, new[]
                    {
                        EventChoice.Create("festa", "Noite de festa na fogueira", "Música, comida e risadas por uma noite.",
                            new[] { Res(ResourceType.Food, -25f), Res(ResourceType.Wood, -10f) },
                            new EventFamilyImpact(0, morale: 12f), hope: 12f),
                        EventChoice.Create("discurso", "Fazer um discurso", "Algumas pessoas voltam a ter esperança.",
                            timedHopePerDay: 3f, timedHopeDays: 4f)
                    }).WithLowHope(30f),

                EventData.CreateRuntime("frio", "Noite gelada",
                    "A temperatura despencou. As barracas não seguram o frio.",
                    EventTriggerMode.RandomWeighted, 1.5f, TicksPerDay * 3, 1, new[]
                    {
                        EventChoice.Create("queimar", "Queimar madeira extra", "As fogueiras ficam acesas a noite toda.",
                            new[] { Res(ResourceType.Wood, -25f) }, new EventFamilyImpact(0, morale: 4f)),
                        EventChoice.Create("aguentar", "Aguentar até o amanhecer", "Muitos acordam doentes.",
                            impact: new EventFamilyImpact(0, health: -8f, sickness: 0.3f), hope: -3f)
                    }).WithCold(-5f)
            };

            return events;
        }

        private static ResourceAmount Res(ResourceType type, float amount) => new ResourceAmount(type, amount);
    }
}
