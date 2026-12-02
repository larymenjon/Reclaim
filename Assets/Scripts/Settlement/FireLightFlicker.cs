using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>Tremulação da luz de uma fogueira. Só visual.</summary>
    [RequireComponent(typeof(Light))]
    public class FireLightFlicker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float baseIntensity = 2f;
        [SerializeField, Min(0f)] private float flickerAmount = 0.6f;
        [SerializeField, Min(0.1f)] private float flickerSpeed = 7f;

        private Light _light;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(_seed, UnityEngine.Time.time * flickerSpeed);
            _light.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmount;
        }
    }
}
