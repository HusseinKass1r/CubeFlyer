using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// Generates the sprites, textures and materials the game uses, so no art files are required.
    /// </summary>
    public static class Factory
    {
        static Sprite cube, square, softCircle, ring, rounded, vGradient;
        static Material unlit, unlitSoft;

        // ------------------------------------------------------------ sprites

        /// <summary>White square with a bevelled edge so tinted blocks read as cubes.</summary>
        public static Sprite Cube
        {
            get
            {
                if (cube != null) return cube;
                const int s = 32;
                var tex = NewTex(s, s, FilterMode.Point);
                var px = new Color[s * s];
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float v = 0.9f;
                    bool border = x < 2 || y < 2 || x >= s - 2 || y >= s - 2;
                    if (border) v = 0.55f;
                    else if (y >= s - 6 || x < 6) v = 1f;          // lit top / left bevel
                    else if (y < 6 || x >= s - 6) v = 0.72f;       // shaded bottom / right bevel
                    px[y * s + x] = new Color(v, v, v, 1f);
                }
                tex.SetPixels(px);
                tex.Apply();
                cube = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                return cube;
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square != null) return square;
                var tex = NewTex(4, 4, FilterMode.Point);
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                tex.SetPixels(px);
                tex.Apply();
                square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                return square;
            }
        }

        public static Sprite SoftCircle
        {
            get
            {
                if (softCircle != null) return softCircle;
                const int s = 64;
                var tex = NewTex(s, s, FilterMode.Bilinear);
                var px = new Color[s * s];
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * s + x] = new Color(1, 1, 1, a * a);
                }
                tex.SetPixels(px);
                tex.Apply();
                softCircle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                return softCircle;
            }
        }

        public static Sprite Ring
        {
            get
            {
                if (ring != null) return ring;
                const int s = 128;
                var tex = NewTex(s, s, FilterMode.Bilinear);
                var px = new Color[s * s];
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.12f);
                    px[y * s + x] = new Color(1, 1, 1, a);
                }
                tex.SetPixels(px);
                tex.Apply();
                ring = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
                return ring;
            }
        }

        /// <summary>Rounded rectangle, 9-sliced, used for UI buttons and panels.</summary>
        public static Sprite RoundedRect
        {
            get
            {
                if (rounded != null) return rounded;
                const int s = 64;
                const float r = 18f;
                var tex = NewTex(s, s, FilterMode.Bilinear);
                var px = new Color[s * s];
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, s - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, s - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    px[y * s + x] = new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f));
                }
                tex.SetPixels(px);
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                return rounded;
            }
        }

        /// <summary>Vertical fade: opaque at the bottom, transparent at the top.</summary>
        public static Sprite VerticalFade
        {
            get
            {
                if (vGradient != null) return vGradient;
                const int h = 64;
                var tex = NewTex(h, h, FilterMode.Bilinear);
                var px = new Color[h * h];
                for (int y = 0; y < h; y++)
                {
                    float a = 1f - y / (float)(h - 1);
                    for (int x = 0; x < h; x++) px[y * h + x] = new Color(1, 1, 1, a * a);
                }
                tex.SetPixels(px);
                tex.Apply();
                vGradient = Sprite.Create(tex, new Rect(0, 0, h, h), new Vector2(0.5f, 0f), h);
                return vGradient;
            }
        }

        public static Sprite Gradient(Color top, Color bottom)
        {
            const int h = 128;
            var tex = NewTex(h, h, FilterMode.Bilinear);
            var px = new Color[h * h];
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < h; x++) px[y * h + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, h, h), new Vector2(0.5f, 0.5f), h);
        }

        static Texture2D NewTex(int w, int h, FilterMode filter)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        // ---------------------------------------------------------- materials

        /// <summary>Unlit sprite material: ignores 2D lights, good for glow, particles and backgrounds.</summary>
        public static Material Unlit
        {
            get
            {
                if (unlit != null) return unlit;
                var baseMat = Resources.Load<Material>("FX_Unlit");
                if (baseMat != null) unlit = new Material(baseMat);
                else
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    unlit = new Material(sh);
                }
                return unlit;
            }
        }

        /// <summary>Unlit material with a soft round texture, used for glowing particles.</summary>
        public static Material UnlitSoft
        {
            get
            {
                if (unlitSoft != null) return unlitSoft;
                unlitSoft = new Material(Unlit) { mainTexture = SoftCircle.texture };
                return unlitSoft;
            }
        }

        // ------------------------------------------------------------ helpers

        public static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color, int order, bool unlitMat = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (unlitMat) sr.sharedMaterial = Unlit;
            return sr;
        }
    }
}
