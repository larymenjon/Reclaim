using System;
using System.Collections.Generic;
using Reclaim.Input;
using Reclaim.Leaders;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Passo 1 (02a · Líder): retrato, nome, especialização, habilidades, buffs e debuffs do líder
    /// escolhido nas miniaturas. Setas esquerda e direita trocam o líder.
    /// </summary>
    public class LeaderStepView : NewGameStepView
    {
        [Serializable]
        public class AbilityBlock
        {
            public TMP_Text tag;
            public TMP_Text title;
            public TMP_Text description;

            public void Show(string tagText, string titleText, string descriptionText)
            {
                tag.text = tagText;
                title.text = titleText;
                description.text = descriptionText;
            }
        }

        [Header("Retrato e identidade")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text quote;
        [SerializeField] private TMP_Text leaderName;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Image specializationIcon;
        [SerializeField] private TMP_Text specialization;

        [Header("Habilidades")]
        [SerializeField] private AbilityBlock passive;
        [SerializeField] private AbilityBlock active;
        [SerializeField] private AbilityBlock dilemma;

        [Header("Buffs e debuffs")]
        [SerializeField] private GameObject buffsColumn;
        [SerializeField] private TMP_Text buffs;
        [SerializeField] private GameObject debuffsColumn;
        [SerializeField] private TMP_Text debuffs;

        [Header("Miniaturas, na ordem do catálogo")]
        [SerializeField] private ChoiceCardView[] thumbnails;
        [SerializeField] private Image[] thumbnailPortraits;

        private static readonly string[] SpecializationNames =
        {
            "Construção", "Defesa", "Comida", "Saúde", "Exploração", "Recursos", "Moral"
        };

        public override void HandleKeyboard()
        {
            int count = Draft.Catalog.LeaderCount;
            if (count == 0)
            {
                return;
            }

            if (PointerInput.KeyPressedThisFrame(Key.RightArrow))
            {
                Draft.SetLeader((Draft.Leader + 1) % count);
            }
            else if (PointerInput.KeyPressedThisFrame(Key.LeftArrow))
            {
                Draft.SetLeader((Draft.Leader - 1 + count) % count);
            }
        }

        protected override void OnBind()
        {
            for (int i = 0; i < thumbnails.Length; i++)
            {
                int index = i;
                LeaderData leader = Draft.Catalog.Leader(i);
                bool exists = i < Draft.Catalog.LeaderCount && leader != null;
                thumbnails[i].gameObject.SetActive(exists);
                if (!exists)
                {
                    continue;
                }

                thumbnailPortraits[i].sprite = leader.Portrait;
                thumbnails[i].Button.onClick.AddListener(() => Draft.SetLeader(index));
            }
        }

        public override void Refresh()
        {
            LeaderData leader = Draft.LeaderData;
            if (leader == null)
            {
                return;
            }

            portrait.sprite = leader.Portrait;
            quote.text = $"\"{leader.Catchphrase}\"";
            leaderName.text = leader.LeaderName;
            description.text = leader.Description;

            int specializationIndex = (int)leader.Specialization;
            specializationIcon.sprite = Draft.Catalog.SpecializationIcon(leader.Specialization);
            specializationIcon.enabled = specializationIcon.sprite != null;
            string area = specializationIndex < SpecializationNames.Length ? SpecializationNames[specializationIndex] : string.Empty;
            specialization.text = string.IsNullOrEmpty(leader.SubDescription) ? area : $"{area} · {leader.SubDescription}";

            passive.Show("Passiva", leader.PassiveName, leader.PassiveDescription);
            active.Show($"Ativa · recarga {leader.ActiveCooldownDays:0} dias", leader.ActiveName, leader.ActiveDescription);
            dilemma.Show("Dilema exclusivo", leader.DilemmaName, leader.DilemmaDescription);

            ShowEffects(leader.Effects);

            for (int i = 0; i < thumbnails.Length; i++)
            {
                thumbnails[i].SetSelected(i == Draft.Leader);
            }
        }

        private void ShowEffects(LeaderEffect[] effects)
        {
            var positive = new List<string>();
            var negative = new List<string>();
            foreach (LeaderEffect effect in effects)
            {
                (effect.IsPenalty ? negative : positive).Add(effect.AsListLine);
            }

            buffs.text = string.Join("\n", positive);
            debuffs.text = string.Join("\n", negative);
            buffsColumn.SetActive(positive.Count > 0);
            debuffsColumn.SetActive(negative.Count > 0);
        }
    }
}
