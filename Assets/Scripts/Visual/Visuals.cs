using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CubeFlyer
{
    /// <summary>
    /// Background, parallax layers, ambient particles, 2D lighting and post-processing.
    /// </summary>
    public class Visuals : MonoBehaviour
    {
        class Deco
        {
            public Transform t;
            public float factor;
            public float spin;
        }

        Camera cam;
        Transform root;
        SpriteRenderer background, dangerGlow, flash;
        ParticleSystem dust;
        readonly List<Deco> decos = new List<Deco>();

        Bloom bloom;
        Vignette vignette;
        ChromaticAberration chroma;
        float baseBloom = 1.3f;
        float chromaKick, bloomKick;

        GameManager GM => GameManager.Instance;
        float HalfH => cam.orthographicSize;
        float HalfW => cam.orthographicSize * cam.aspect;

        public void Build(Camera camera)
        {
            cam = camera;
            root = new GameObject("Environment").transform;

            BuildBackground();
            BuildParallax();
            BuildDust();
            BuildDanger();
            BuildLighting();
            BuildPostProcessing();
        }

        // -------------------------------------------------------- background

        void BuildBackground()
        {
            var sprite = Factory.Gradient(new Color(0.16f, 0.07f, 0.3f), new Color(0.03f, 0.1f, 0.2f));
            background = Factory.MakeSprite("Sky", root, sprite, Color.white, -100, true);

            flash = Factory.MakeSprite("Flash", root, Factory.Square, new Color(1f, 1f, 1f, 0f), 100, true);
        }

        void BuildParallax()
        {
            // far layer: small faint cubes; near layer: larger, a bit brighter
            AddLayer(18, 0.12f, new Vector2(0.2f, 0.5f), new Color(0.55f, 0.45f, 1f, 0.12f), -90);
            AddLayer(10, 0.3f, new Vector2(0.6f, 1.4f), new Color(0.45f, 0.35f, 0.9f, 0.16f), -80);
        }

        void AddLayer(int count, float factor, Vector2 size, Color color, int order)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = Factory.MakeSprite("Deco", root, Factory.Cube, color, order, true);
                float s = Random.Range(size.x, size.y);
                sr.transform.localScale = Vector3.one * s;
                sr.transform.position = new Vector3(Random.Range(-HalfW - 2f, HalfW + 2f), Random.Range(-HalfH, HalfH), 0f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                decos.Add(new Deco { t = sr.transform, factor = factor * Random.Range(0.85f, 1.15f), spin = Random.Range(-20f, 20f) });
            }
        }

        void BuildDust()
        {
            dust = Fx.NewSystem("Dust", root, true, -70);
            var main = dust.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.25f), new Color(0.7f, 0.8f, 1f, 0.7f));
            var em = dust.emission;
            em.rateOverTime = 30f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 11f, 0f);
            var vel = dust.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.5f, -0.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = dust.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            dust.Play();
        }

        void BuildDanger()
        {
            // red glow along the bottom edge: falling below it ends the run
            dangerGlow = Factory.MakeSprite("DangerGlow", root, Factory.VerticalFade, new Color(1f, 0.15f, 0.25f, 0.45f), -60, true);
        }

        void BuildLighting()
        {
            var go = new GameObject("Global Light 2D");
            go.transform.SetParent(root, false);
            var global = go.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = new Color(0.75f, 0.75f, 1f);
            global.intensity = 0.55f;
        }

        void BuildPostProcessing()
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;

            var go = new GameObject("Post Processing");
            go.transform.SetParent(root, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.75f;
            bloom.intensity.value = baseBloom;
            bloom.scatter.value = 0.7f;

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.38f;
            vignette.smoothness.value = 0.45f;
            vignette.color.value = new Color(0.05f, 0f, 0.1f);

            chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.value = 0f;

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.value = 15f;
            color.contrast.value = 10f;

            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.value = 0.15f;

            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------- update

        void LateUpdate()
        {
            if (GM == null) return;
            float dt = Time.deltaTime;
            float speed = GM.CurrentSpeed;

            // keep backgrounds sized to whatever aspect the window has
            background.transform.localScale = new Vector3(HalfW * 2f + 2f, HalfH * 2f + 2f, 1f);
            flash.transform.localScale = background.transform.localScale;

            foreach (var d in decos)
            {
                d.t.position += Vector3.left * (speed * d.factor * dt);
                d.t.Rotate(0f, 0f, d.spin * dt);
                if (d.t.position.x < -HalfW - 2f)
                    d.t.position = new Vector3(HalfW + 2f, Random.Range(-HalfH, HalfH), 0f);
            }

            // danger glow gets stronger as the bird nears the bottom
            float birdY = GM.Bird != null ? GM.Bird.transform.position.y : 0f;
            float near = Mathf.InverseLerp(-HalfH + 3f, -HalfH, birdY);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (3f + near * 6f));
            dangerGlow.transform.position = new Vector3(0f, -HalfH, 0f);
            dangerGlow.transform.localScale = new Vector3(HalfW * 2f + 2f, 1.2f + near * 1.3f, 1f);
            var c = dangerGlow.color;
            c.a = 0.3f + 0.15f * pulse + near * 0.4f;
            dangerGlow.color = c;

            // decay post-processing kicks
            float udt = Time.unscaledDeltaTime;
            chromaKick = Mathf.MoveTowards(chromaKick, 0f, udt * 1.5f);
            bloomKick = Mathf.MoveTowards(bloomKick, 0f, udt * 3f);
            chroma.intensity.value = chromaKick;
            bloom.intensity.value = baseBloom + bloomKick;
            vignette.intensity.value = 0.38f + near * 0.12f;
        }

        public void ScorePulse()
        {
            bloomKick = 1.2f;
        }

        public void DeathFlash()
        {
            chromaKick = 1f;
            bloomKick = 3f;
            StopAllCoroutines();
            StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.35f;
                flash.color = new Color(1f, 0.95f, 0.85f, 0.55f * (1f - t));
                yield return null;
            }
            flash.color = new Color(1f, 1f, 1f, 0f);
        }
    }
}
