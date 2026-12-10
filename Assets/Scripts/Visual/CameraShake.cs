using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// Trauma-based screen shake using Perlin noise.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        public float maxOffset = 0.6f;
        public float maxAngle = 4f;
        public float recovery = 1.6f;

        float trauma;
        Vector3 basePos;
        float seed;

        void Awake()
        {
            basePos = transform.position;
            seed = Random.value * 100f;
        }

        public void AddTrauma(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            trauma = Mathf.Max(0f, trauma - recovery * dt);
            float shake = trauma * trauma;
            float t = Time.unscaledTime * 25f;

            float ox = (Mathf.PerlinNoise(seed, t) * 2f - 1f) * maxOffset * shake;
            float oy = (Mathf.PerlinNoise(seed + 1f, t) * 2f - 1f) * maxOffset * shake;
            float rz = (Mathf.PerlinNoise(seed + 2f, t) * 2f - 1f) * maxAngle * shake;

            transform.position = basePos + new Vector3(ox, oy, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, rz);
        }
    }
}
