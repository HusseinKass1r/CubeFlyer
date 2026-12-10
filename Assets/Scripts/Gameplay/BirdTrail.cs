using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// Ribbon trail behind the bird. The bird never moves sideways, so the trail
    /// is pushed left at the world scroll speed to show motion.
    /// </summary>
    public class BirdTrail : MonoBehaviour
    {
        const int Points = 24;
        const float Step = 0.02f;

        readonly float[] history = new float[Points];
        LineRenderer line;
        float timer;

        void Awake()
        {
            var go = new GameObject("Trail");
            go.transform.SetParent(transform, false);
            line = go.AddComponent<LineRenderer>();
            line.positionCount = Points;
            line.useWorldSpace = true;
            line.sharedMaterial = Factory.Unlit;
            line.sortingOrder = 15;
            line.numCapVertices = 4;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 0f));

            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            line.colorGradient = g;
            ResetHistory();
        }

        public void Show(bool on)
        {
            line.enabled = on;
            ResetHistory();
        }

        void ResetHistory()
        {
            for (int i = 0; i < Points; i++) history[i] = transform.position.y;
            timer = 0f;
        }

        void LateUpdate()
        {
            if (!line.enabled || GameManager.Instance == null) return;

            float speed = GameManager.Instance.CurrentSpeed;
            float y = transform.position.y;

            timer += Time.deltaTime;
            while (timer >= Step)
            {
                timer -= Step;
                for (int i = Points - 1; i > 0; i--) history[i] = history[i - 1];
            }
            history[0] = y;

            float x0 = transform.position.x;
            line.SetPosition(0, new Vector3(x0, y, 0f));
            for (int i = 1; i < Points; i++)
            {
                float age = (i - 1) * Step + timer;
                line.SetPosition(i, new Vector3(x0 - age * speed, history[i], 0f));
            }
        }
    }
}
