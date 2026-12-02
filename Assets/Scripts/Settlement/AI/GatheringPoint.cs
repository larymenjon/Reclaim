using System.Collections.Generic;
using Reclaim.Construction;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Lugar onde moradores se juntam em roda: fogueira, ponto de encontro, construção com calor.
    /// Cada um recebe um lugar no círculo (ângulo dourado), então ninguém fica em cima do outro.
    /// </summary>
    public class GatheringPoint
    {
        private const float GoldenAngleDegrees = 137.5f;
        private const int SeatsPerRing = 9;
        private const float RingSpacing = 1.1f;

        private readonly List<Citizen> _members = new List<Citizen>();
        private readonly Vector3 _fixedCenter;

        public string Name { get; }
        public bool ProvidesWarmth { get; }
        public bool IsSocial { get; }
        public bool IsMealPlace { get; }
        public float InnerRadius { get; }

        /// <summary>Construção dona do ponto. Nula para a fogueira do acampamento.</summary>
        public Building Owner { get; }

        public Vector3 Center => Owner != null ? Owner.transform.position : _fixedCenter;
        public int MemberCount => _members.Count;

        /// <summary>Ponto de construção só vale com a obra pronta; se a construção foi desfeita, some.</summary>
        public bool IsValid => Owner == null ? !_ownerWasSet : Owner.IsConstructionComplete;

        private readonly bool _ownerWasSet;

        public GatheringPoint(string name, Vector3 center, float innerRadius, bool warmth, bool social, bool meal, Building owner = null)
        {
            Name = name;
            _fixedCenter = center;
            InnerRadius = Mathf.Max(0.5f, innerRadius);
            ProvidesWarmth = warmth;
            IsSocial = social;
            IsMealPlace = meal;
            Owner = owner;
            _ownerWasSet = owner != null;
        }

        public void Join(Citizen citizen)
        {
            if (citizen != null && !_members.Contains(citizen))
            {
                _members.Add(citizen);
            }
        }

        public void Leave(Citizen citizen)
        {
            _members.Remove(citizen);
        }

        /// <summary>Lugar do morador na roda. Quem não entrou recebe o próximo lugar livre.</summary>
        public Vector3 SeatFor(Citizen citizen)
        {
            int index = _members.IndexOf(citizen);
            if (index < 0)
            {
                index = _members.Count;
            }

            float radius = InnerRadius + index / SeatsPerRing * RingSpacing;
            float angle = index * GoldenAngleDegrees * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            return WorldGround.Snap(Center + offset);
        }

        public bool IsWithinHeat(Vector3 position, float heatRadius)
        {
            if (!ProvidesWarmth)
            {
                return false;
            }

            Vector3 delta = position - Center;
            delta.y = 0f;
            float reach = heatRadius + _members.Count / SeatsPerRing * RingSpacing;
            return delta.sqrMagnitude <= reach * reach;
        }
    }
}
