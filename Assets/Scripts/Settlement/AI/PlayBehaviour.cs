using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Crianças brincam durante o dia: correm atrás de outra criança ou brincam perto da fogueira.
    /// Não trabalham e vão dormir mais cedo.
    /// </summary>
    public class PlayBehaviour : CitizenBehaviour
    {
        private const float BuddySearchRadius = 40f;
        private const int ChaseSteps = 5;
        private const float ChaseOffset = 1.5f;
        private const float StopDistance = 0.8f;

        public override string Name => "Brincar";

        public override float Score(Citizen citizen)
        {
            return !citizen.IsAdult && !citizen.Context.IsChildSleepTime ? citizen.AI.PlayPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Playing;
            Citizen buddy = Random.value < citizen.AI.FollowBuddyChance ? FindBuddy(citizen) : null;
            if (buddy != null)
            {
                for (int i = 0; i < ChaseSteps && buddy != null; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * ChaseOffset;
                    yield return citizen.MoveTo(buddy.transform.position + new Vector3(offset.x, 0f, offset.y), StopDistance);
                    yield return Random.Range(0.3f, 1f);
                }

                yield break;
            }

            Vector3 center = citizen.Context.Places?.Campfire != null ? citizen.Context.Places.Campfire.Center : citizen.Context.CampCenter;
            Vector2 spot = Random.insideUnitCircle * citizen.AI.PlayRadius;
            Vector3 target = center + new Vector3(spot.x, 0f, spot.y);
            if (!citizen.Context.IsBlocked(target))
            {
                yield return citizen.MoveTo(target, StopDistance);
            }

            yield return Random.Range(1f, 3f);
        }

        private static Citizen FindBuddy(Citizen citizen)
        {
            if (citizen.Context.Roster == null)
            {
                return null;
            }

            IReadOnlyList<Citizen> all = citizen.Context.Roster.All;
            int start = Random.Range(0, Mathf.Max(1, all.Count));
            for (int i = 0; i < all.Count; i++)
            {
                Citizen other = all[(start + i) % all.Count];
                if (other == null || other == citizen || other.IsAdult || other.IsInside)
                {
                    continue;
                }

                if ((other.transform.position - citizen.transform.position).sqrMagnitude <= BuddySearchRadius * BuddySearchRadius)
                {
                    return other;
                }
            }

            return null;
        }
    }
}
