using System;
using Reclaim.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>Passo 3 (02c · Mapa): um cartão por mapa do catálogo.</summary>
    public class MapStepView : NewGameStepView
    {
        [Serializable]
        public class MapCard
        {
            public ChoiceCardView choice;
            public Image art;
            public GameObject badge;
            public TMP_Text badgeText;
            public TMP_Text title;
            public TMP_Text description;
            public TMP_Text wood;
            public TMP_Text scrap;
            public TMP_Text entrances;
            public TMP_Text contamination;

            public void Show(NewGameMap map)
            {
                art.sprite = map.Art;
                art.enabled = map.Art != null;
                badge.SetActive(!string.IsNullOrEmpty(map.Badge));
                badgeText.text = map.Badge;
                title.text = map.DisplayName;
                description.text = map.Description;
                wood.text = NewGameFormat.Multiplier(map.WoodMultiplier);
                scrap.text = NewGameFormat.Multiplier(map.ScrapMultiplier);
                entrances.text = map.HordeEntrances.ToString();
                contamination.text = NewGameFormat.Percent(map.Contamination);
            }
        }

        [SerializeField] private MapCard[] cards;

        protected override void OnBind()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                NewGameMap map = i < Draft.Catalog.MapCount ? Draft.Catalog.Map(i) : null;
                cards[i].choice.gameObject.SetActive(map != null);
                if (map == null)
                {
                    continue;
                }

                cards[i].Show(map);
                cards[i].choice.Button.onClick.AddListener(() => Draft.SetMap(index));
            }
        }

        public override void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].choice.SetSelected(i == Draft.Map);
            }
        }
    }
}
