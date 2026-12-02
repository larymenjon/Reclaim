using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Cachorro figurativo, sem função no jogo. Adota um dono entre os adultos e o segue parte do
    /// dia, circula pelo acampamento no resto do tempo e à noite deita perto da fogueira.
    /// </summary>
    public class DogWanderer : MonoBehaviour
    {
        private const float RoamRadius = 22f;
        private const float FollowDistance = 2.2f;
        private const float RestRadius = 3.5f;
        private const float FollowChance = 0.55f;

        private SettlementContext _context;
        private Citizen _owner;
        private float _speed;

        public void Initialize(SettlementContext context)
        {
            _context = context;
            _speed = context.Settings.DogSpeed * Random.Range(0.85f, 1.15f);
            StartCoroutine(Life());
        }

        private IEnumerator Life()
        {
            yield return new WaitForSeconds(Random.Range(0f, 3f));

            while (true)
            {
                if (_context.IsSleepTime || _context.IsShelterAlert)
                {
                    yield return Rest();
                }
                else if (Random.value < FollowChance && ResolveOwner() != null)
                {
                    yield return FollowOwner(Random.Range(20f, 40f));
                }
                else
                {
                    yield return Roam();
                }
            }
        }

        private IEnumerator Rest()
        {
            Vector3 center = _context.Places != null && _context.Places.Campfire != null ? _context.Places.Campfire.Center : _context.CampCenter;
            Vector2 offset = Random.insideUnitCircle.normalized * RestRadius;
            yield return Walk(center + new Vector3(offset.x, 0f, offset.y), 0.5f);

            while (_context.IsSleepTime || _context.IsShelterAlert)
            {
                yield return new WaitForSeconds(2f);
            }
        }

        private IEnumerator FollowOwner(float duration)
        {
            float until = UnityEngine.Time.time + duration;
            while (UnityEngine.Time.time < until && _owner != null && !_owner.IsInside && !_context.IsSleepTime)
            {
                Vector3 toDog = transform.position - _owner.transform.position;
                toDog.y = 0f;
                Vector3 side = toDog.sqrMagnitude > 0.01f ? toDog.normalized : Random.insideUnitSphere;
                side.y = 0f;
                Vector3 target = _owner.transform.position + side.normalized * FollowDistance;
                if (Vector3.Distance(transform.position, target) > 1f)
                {
                    yield return Walk(target, 0.8f);
                }
                else
                {
                    yield return new WaitForSeconds(Random.Range(0.5f, 1.5f));
                }
            }

            // Garante ao menos um quadro de espera quando o dono já estava dentro de casa.
            yield return null;
        }

        private IEnumerator Roam()
        {
            Vector2 offset = Random.insideUnitCircle * RoamRadius;
            Vector3 target = _context.CampCenter + new Vector3(offset.x, 0f, offset.y);
            if (!_context.IsBlocked(target))
            {
                yield return Walk(target, 0.5f);
            }

            yield return new WaitForSeconds(Random.Range(3f, 10f));
        }

        private Citizen ResolveOwner()
        {
            if (_owner != null || _context.Roster == null)
            {
                return _owner;
            }

            IReadOnlyList<Citizen> all = _context.Roster.All;
            if (all.Count == 0)
            {
                return null;
            }

            Citizen candidate = all[Random.Range(0, all.Count)];
            _owner = candidate != null && candidate.IsAdult ? candidate : null;
            return _owner;
        }

        private IEnumerator Walk(Vector3 target, float stopDistance)
        {
            float timeout = Mathf.Max(8f, Vector3.Distance(transform.position, target) / _speed * 3f);
            float elapsed = 0f;

            while (elapsed < timeout)
            {
                Vector3 toTarget = target - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                if (distance < stopDistance)
                {
                    yield break;
                }

                Vector3 direction = toTarget / distance;
                Vector3 next = transform.position + direction * Mathf.Min(distance, _speed * UnityEngine.Time.deltaTime);
                if (_context.IsBlocked(next))
                {
                    yield break;
                }

                next.y = WorldGround.HeightAt(next.x, next.z, next.y);
                transform.position = next;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 8f * UnityEngine.Time.deltaTime);

                elapsed += UnityEngine.Time.deltaTime;
                yield return null;
            }
        }
    }
}
