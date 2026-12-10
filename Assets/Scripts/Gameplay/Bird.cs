using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CubeFlyer
{
    /// <summary>
    /// The player: a yellow cube that stays in the horizontal center of the screen.
    /// It always falls; each press of SPACE pushes it up.
    /// </summary>
    public class Bird : MonoBehaviour
    {
        [Header("Movement")]
        public float gravity = 22f;
        public float flapVelocity = 7.5f;
        public float maxFallSpeed = 13f;
        public float size = 0.8f;

        public static readonly Color Yellow = new Color(1f, 0.86f, 0.12f);

        public bool Alive { get; private set; } = true;

        /// <summary>Collision box, slightly smaller than the visible cube to feel fair.</summary>
        public Rect HitRect
        {
            get
            {
                float h = size * 0.44f;
                Vector3 p = transform.position;
                return new Rect(p.x - h, p.y - h, h * 2f, h * 2f);
            }
        }

        float velocity;
        float bobTime;
        float squash;
        Transform visual;
        SpriteRenderer halo;
        Light2D glow;
        ParticleSystem flapFx, sparkleFx;
        BirdTrail trail;

        public static Bird Create()
        {
            var go = new GameObject("Bird");
            var b = go.AddComponent<Bird>();
            b.Build();
            return b;
        }

        void Build()
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);

            var body = Factory.MakeSprite("Body", visual, Factory.Cube, Yellow, 20);
            body.transform.localScale = Vector3.one * size;

            var eye = Factory.MakeSprite("Eye", visual, Factory.Square, Color.white, 21);
            eye.transform.localPosition = new Vector3(0.16f, 0.13f, 0f);
            eye.transform.localScale = Vector3.one * 0.24f;
            var pupil = Factory.MakeSprite("Pupil", eye.transform, Factory.Square, new Color(0.1f, 0.07f, 0.15f), 22);
            pupil.transform.localPosition = new Vector3(0.22f, -0.05f, 0f);
            pupil.transform.localScale = Vector3.one * 0.5f;

            halo = Factory.MakeSprite("Halo", transform, Factory.SoftCircle, new Color(1f, 0.85f, 0.2f, 0.35f), 19, true);
            halo.transform.localScale = Vector3.one * 2.6f;

            glow = Fx.PointLight(transform, Vector3.zero, new Color(1f, 0.85f, 0.35f), 4.5f, 1.4f);

            flapFx = Fx.Burst("FlapPuff", transform, Color.white, Yellow,
                new Vector2(1.5f, 4f), new Vector2(0.08f, 0.2f), new Vector2(0.25f, 0.5f), 0f, false, 18);
            flapFx.transform.localPosition = new Vector3(-0.15f, -0.3f, 0f);
            // push the puff down and back so it reads as a burst of air under the cube
            var vel = flapFx.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-4f);
            vel.y = new ParticleSystem.MinMaxCurve(-3f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);

            sparkleFx = Fx.Burst("ScoreSparkle", transform, new Color(0.5f, 1f, 0.6f), Color.white,
                new Vector2(2f, 6f), new Vector2(0.1f, 0.25f), new Vector2(0.3f, 0.7f), 0f, true, 25);

            trail = gameObject.AddComponent<BirdTrail>();
        }

        void Update()
        {
            // squash & stretch after each flap
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
            float s = squash * squash;
            visual.localScale = new Vector3(1f - 0.22f * s, 1f + 0.28f * s, 1f);

            float pulse = 2.5f + Mathf.Sin(Time.time * 6f) * 0.15f + squash * 0.8f;
            halo.transform.localScale = Vector3.one * pulse;
        }

        public void ResetBird()
        {
            Alive = true;
            velocity = 0f;
            bobTime = 0f;
            squash = 0f;
            transform.position = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.gameObject.SetActive(true);
            halo.enabled = true;
            glow.enabled = true;
            trail.Show(true);
        }

        /// <summary>Gentle hover used on the main menu and before the first flap.</summary>
        public void IdleBob(float dt)
        {
            bobTime += dt;
            transform.position = new Vector3(0f, Mathf.Sin(bobTime * 3f) * 0.35f, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bobTime * 3f + 1f) * 8f);
        }

        public void Flap()
        {
            if (!Alive) return;
            velocity = flapVelocity;
            squash = 1f;
            flapFx.Emit(10);
            var gm = GameManager.Instance;
            gm.Audio.Play(gm.Audio.flap, 0.55f, 0.08f);
        }

        /// <summary>Applies gravity and moves the cube vertically.</summary>
        public void Tick(float dt, float halfHeight)
        {
            if (!Alive) return;
            velocity = Mathf.Max(velocity - gravity * dt, -maxFallSpeed);
            Vector3 p = transform.position;
            p.y += velocity * dt;

            // the top edge is a ceiling, the bottom edge is deadly (checked by GameManager)
            float ceiling = halfHeight - size * 0.5f;
            if (p.y > ceiling) { p.y = ceiling; velocity = Mathf.Min(velocity, 0f); }
            transform.position = p;

            float targetAngle = Mathf.Clamp(velocity * 4f, -70f, 28f);
            visual.localRotation = Quaternion.Lerp(visual.localRotation,
                Quaternion.Euler(0f, 0f, targetAngle), 1f - Mathf.Exp(-12f * dt));
        }

        public void ScoreSparkle()
        {
            sparkleFx.Emit(16);
        }

        public void Explode()
        {
            Alive = false;
            visual.gameObject.SetActive(false);
            halo.enabled = false;
            glow.enabled = false;
            trail.Show(false);
            Fx.Explosion(transform.position, Yellow);
        }
    }
}
