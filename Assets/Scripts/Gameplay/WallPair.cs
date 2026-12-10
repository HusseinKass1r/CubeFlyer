using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// A column of green cubes with a gap. Touching any part ends the game.
    /// </summary>
    public class WallPair : MonoBehaviour
    {
        public static readonly Color Green = new Color(0.22f, 0.95f, 0.38f);
        static readonly Color DarkGreen = new Color(0.1f, 0.6f, 0.25f);

        public bool Scored { get; set; }
        public float GapCenter { get; private set; }

        Rect topLocal, bottomLocal;

        public static WallPair Create(Transform parent, float x, float gapCenter, float gap, float width, float halfHeight)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, 0f, 0f);
            var w = go.AddComponent<WallPair>();
            w.Build(gapCenter, gap, width, halfHeight);
            return w;
        }

        void Build(float gapCenter, float gap, float width, float halfHeight)
        {
            GapCenter = gapCenter;
            float edge = halfHeight + 2f;
            float gapTop = gapCenter + gap * 0.5f;
            float gapBottom = gapCenter - gap * 0.5f;

            int i = 0;
            for (float y = gapTop + width * 0.5f; y - width * 0.5f < edge; y += width) Block(y, width, i++);
            i = 0;
            for (float y = gapBottom - width * 0.5f; y + width * 0.5f > -edge; y -= width) Block(y, width, i++);

            // very tall boxes so the column can never be flown over or under
            topLocal = new Rect(-width * 0.5f, gapTop, width, 100f);
            bottomLocal = new Rect(-width * 0.5f, gapBottom - 100f, width, 100f);

            // glowing lips and lights at the opening
            Lip(gapTop, width);
            Lip(gapBottom, width);
            Fx.PointLight(transform, new Vector3(0f, gapTop + 0.3f, 0f), Green, 3f, 0.9f);
            Fx.PointLight(transform, new Vector3(0f, gapBottom - 0.3f, 0f), Green, 3f, 0.9f);
        }

        void Block(float y, float width, int index)
        {
            Color c = Color.Lerp(Green, DarkGreen, Mathf.Clamp01(index * 0.12f) + Random.Range(0f, 0.12f));
            var sr = Factory.MakeSprite("Cube", transform, Factory.Cube, c, 5);
            sr.transform.localPosition = new Vector3(0f, y, 0f);
            sr.transform.localScale = Vector3.one * (width * 0.97f);
        }

        void Lip(float y, float width)
        {
            var sr = Factory.MakeSprite("Lip", transform, Factory.Square, new Color(0.7f, 1f, 0.75f), 6, true);
            sr.transform.localPosition = new Vector3(0f, y, 0f);
            sr.transform.localScale = new Vector3(width * 1.08f, 0.08f, 1f);

            var glow = Factory.MakeSprite("LipGlow", transform, Factory.SoftCircle, new Color(0.3f, 1f, 0.45f, 0.35f), 4, true);
            glow.transform.localPosition = new Vector3(0f, y, 0f);
            glow.transform.localScale = new Vector3(width * 2.2f, 0.9f, 1f);
        }

        public bool Overlaps(Rect r)
        {
            Vector2 p = transform.position;
            Rect t = topLocal, b = bottomLocal;
            t.position += p;
            b.position += p;
            return t.Overlaps(r) || b.Overlaps(r);
        }
    }
}
