using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// A red cube that drifts toward the player while bobbing up and down.
    /// Touching it ends the game.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly Color Red = new Color(1f, 0.2f, 0.25f);
        const float Size = 0.85f;

        float baseY, amplitude, frequency, phase, time;
        Transform visual;
        SpriteRenderer halo;

        public static Enemy Create(Transform parent, Vector3 pos, float amplitude, float frequency)
        {
            var go = new GameObject("Enemy");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var e = go.AddComponent<Enemy>();
            e.baseY = pos.y;
            e.amplitude = amplitude;
            e.frequency = frequency;
            e.phase = Random.Range(0f, Mathf.PI * 2f);
            e.Build();
            e.Tick(0f);
            return e;
        }

        void Build()
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);

            var body = Factory.MakeSprite("Body", visual, Factory.Cube, Red, 10);
            body.transform.localScale = Vector3.one * Size;

            // angry eyes
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.16f : 0.16f;
                var eye = Factory.MakeSprite("Eye", visual, Factory.Square, new Color(1f, 0.95f, 0.8f), 11, true);
                eye.transform.localPosition = new Vector3(x, 0.08f, 0f);
                eye.transform.localScale = new Vector3(0.16f, 0.1f, 1f);
                eye.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -20f : 20f);
            }

            halo = Factory.MakeSprite("Halo", transform, Factory.SoftCircle, new Color(1f, 0.2f, 0.2f, 0.4f), 9, true);
            halo.transform.localScale = Vector3.one * 2.4f;

            Fx.PointLight(transform, Vector3.zero, new Color(1f, 0.25f, 0.2f), 3.2f, 1.1f);

            // embers left behind as it moves
            var embers = Fx.NewSystem("Embers", transform, true, 8);
            var main = embers.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.4f, 0.2f, 0.8f), new Color(1f, 0.1f, 0.15f, 0.6f));
            var em = embers.emission;
            em.rateOverTime = 22f;
            var shape = embers.shape;
            shape.radius = 0.35f;
            var col = embers.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            embers.Play();
        }

        public void Tick(float dt)
        {
            time += dt;
            Vector3 p = transform.position;
            p.y = baseY + Mathf.Sin(time * frequency + phase) * amplitude;
            transform.position = p;

            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 5f + phase) * 10f);
            halo.transform.localScale = Vector3.one * (2.3f + Mathf.Sin(time * 8f) * 0.2f);
        }

        public bool Overlaps(Rect r)
        {
            float h = Size * 0.46f;
            Vector3 p = transform.position;
            return new Rect(p.x - h, p.y - h, h * 2f, h * 2f).Overlaps(r);
        }
    }
}
