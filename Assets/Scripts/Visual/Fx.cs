using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CubeFlyer
{
    /// <summary>
    /// Helpers for lights, particle systems and one-shot effects.
    /// </summary>
    public static class Fx
    {
        public static Light2D PointLight(Transform parent, Vector3 localPos, Color color, float radius, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.falloffIntensity = 0.6f;
            return l;
        }

        /// <summary>Creates a stopped particle system ready to be configured.</summary>
        public static ParticleSystem NewSystem(string name, Transform parent, bool soft, int order)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.1f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = soft ? Factory.UnlitSoft : Factory.Unlit;
            r.sortingOrder = order;
            return ps;
        }

        /// <summary>Burst emitter: call Emit(n) on the result.</summary>
        public static ParticleSystem Burst(string name, Transform parent, Color a, Color b, Vector2 speed,
                                           Vector2 size, Vector2 life, float gravity, bool soft, int order)
        {
            var ps = NewSystem(name, parent, soft, order);
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            return ps;
        }

        /// <summary>Big one-shot explosion of cube debris, glow and a shockwave ring.</summary>
        public static void Explosion(Vector3 pos, Color color)
        {
            var root = new GameObject("Explosion");
            root.transform.position = pos;

            var debris = Burst("Debris", root.transform, color, Color.Lerp(color, Color.white, 0.6f),
                new Vector2(3f, 11f), new Vector2(0.12f, 0.35f), new Vector2(0.5f, 1.2f), 1.5f, false, 30);
            debris.Emit(45);

            var sparks = Burst("Sparks", root.transform, Color.white, new Color(1f, 0.6f, 0.2f),
                new Vector2(6f, 16f), new Vector2(0.15f, 0.4f), new Vector2(0.2f, 0.5f), 0f, true, 31);
            sparks.Emit(30);

            var flash = Factory.MakeSprite("Flash", root.transform, Factory.SoftCircle, new Color(1f, 0.95f, 0.6f, 1f), 32, true);
            var flashAnim = flash.gameObject.AddComponent<ExpandFade>();
            flashAnim.Init(0.5f, 5f, 0.35f);

            var wave = Factory.MakeSprite("Shockwave", root.transform, Factory.Ring, new Color(1f, 0.9f, 0.4f, 1f), 32, true);
            var waveAnim = wave.gameObject.AddComponent<ExpandFade>();
            waveAnim.Init(0.3f, 7f, 0.5f);

            Object.Destroy(root, 3f);
        }
    }

    /// <summary>Scales a sprite up while fading it out, then removes it.</summary>
    public class ExpandFade : MonoBehaviour
    {
        float from, to, duration, t;
        SpriteRenderer sr;
        Color baseColor;

        public void Init(float startScale, float endScale, float time)
        {
            from = startScale; to = endScale; duration = time;
            sr = GetComponent<SpriteRenderer>();
            baseColor = sr.color;
            transform.localScale = Vector3.one * from;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime / duration;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            transform.localScale = Vector3.one * Mathf.Lerp(from, to, e);
            var c = baseColor;
            c.a *= 1f - Mathf.Clamp01(t);
            sr.color = c;
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
