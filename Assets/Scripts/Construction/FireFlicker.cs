using UnityEngine;

namespace Reclaim.Construction
{
    /// <summary>
    /// Luz de fogo que tremula. O alcance acompanha a escala do modelo, porque a construção é
    /// redimensionada para caber nas células do grid.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FireFlicker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float baseIntensity = 2.2f;
        [SerializeField, Range(0f, 1f)] private float flicker = 0.35f;
        [SerializeField, Min(0.1f)] private float speed = 7f;
        [Tooltip("Alcance em metros do modelo original, antes do ajuste ao grid.")]
        [SerializeField, Min(0.1f)] private float baseRange = 6f;

        private Light _light;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * speed + _seed;
            float noise = Mathf.PerlinNoise(t, _seed) * 0.7f + Mathf.PerlinNoise(t * 2.7f, _seed + 13f) * 0.3f;
            _light.intensity = baseIntensity * (1f - flicker + flicker * 2f * noise);
            _light.range = baseRange * transform.lossyScale.x;
        }
    }
}
