using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubeFlyer
{
    /// <summary>
    /// Builds and drives every menu: main menu, HUD, get-ready prompt, pause menu and game over screen.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        public const string GameTitle = "CUBE FLYER";

        static readonly Color Yellow = new Color(1f, 0.86f, 0.12f);
        static readonly Color Red = new Color(1f, 0.3f, 0.32f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color ButtonColor = new Color(0.14f, 0.11f, 0.27f, 1f);

        Font font;
        RectTransform canvasRoot;
        PanelFader menu, hud, ready, pause, gameOver;
        Text scoreText, menuBest, goScore, goBest, goNewBest, titleText;
        readonly List<Text> soundLabels = new List<Text>();
        Coroutine scorePop;

        public bool GameOverReady { get; private set; }

        GameManager GM => GameManager.Instance;

        public void Build()
        {
            font = LoadFont();
            EnsureEventSystem();

            var cgo = new GameObject("UI", typeof(RectTransform));
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            canvasRoot = (RectTransform)cgo.transform;

            BuildHud();
            BuildReady();
            BuildMenu();
            BuildPause();
            BuildGameOver();
            RefreshSoundLabels();
        }

        // ------------------------------------------------------------ panels

        void BuildHud()
        {
            hud = Panel("HUD", 0f);
            scoreText = Label(hud.transform, "0", 130, Yellow, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(600, 170));
            Button(hud.transform, "II", () => GM.Pause(), new Vector2(1f, 1f), new Vector2(-90, -80), new Vector2(110, 110), 50);
            Label(hud.transform, "ESC  pause", 26, Dim, new Vector2(1f, 1f), new Vector2(-110, -160), new Vector2(260, 40));
        }

        void BuildReady()
        {
            ready = Panel("Ready", 0f);
            Label(ready.transform, "GET READY", 96, Yellow, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1200, 130));
            var hint = Label(ready.transform, "Press SPACE to fly", 46, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(1200, 80));
            hint.gameObject.AddComponent<Blink>();
        }

        void BuildMenu()
        {
            menu = Panel("Main Menu", 0.35f);
            titleText = Label(menu.transform, GameTitle, 170, Yellow, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1600, 220));
            titleText.gameObject.AddComponent<Float>();
            Label(menu.transform, "Fly. Fall. Don't touch the red or the green.", 38, Dim, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1400, 60));

            Button(menu.transform, "PLAY", () => GM.StartGame(), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(440, 95), 50);
            var snd = Button(menu.transform, "SOUND: ON", ToggleSound, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(440, 95), 42);
            soundLabels.Add(snd);
            Button(menu.transform, "QUIT", () => GM.QuitGame(), new Vector2(0.5f, 0.5f), new Vector2(0, -340), new Vector2(440, 95), 50);

            menuBest = Label(menu.transform, "BEST 0", 40, Yellow, new Vector2(0.5f, 0.5f), new Vector2(0, -425), new Vector2(800, 60));
            Label(menu.transform, "SPACE  fly        ESC  pause", 30, Dim, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1200, 50));
        }

        void BuildPause()
        {
            pause = Panel("Pause Menu", 0.65f);
            Label(pause.transform, "PAUSED", 110, Yellow, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1200, 160));
            float y = 110f;
            Button(pause.transform, "RESUME", () => GM.Resume(), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(480, 100), 48);
            Button(pause.transform, "RESTART", () => GM.StartGame(), new Vector2(0.5f, 0.5f), new Vector2(0, y - 112), new Vector2(480, 100), 48);
            var snd = Button(pause.transform, "SOUND: ON", ToggleSound, new Vector2(0.5f, 0.5f), new Vector2(0, y - 224), new Vector2(480, 100), 42);
            soundLabels.Add(snd);
            Button(pause.transform, "MAIN MENU", () => GM.GoToMenu(), new Vector2(0.5f, 0.5f), new Vector2(0, y - 336), new Vector2(480, 100), 48);
            Button(pause.transform, "QUIT", () => GM.QuitGame(), new Vector2(0.5f, 0.5f), new Vector2(0, y - 448), new Vector2(480, 100), 48);
        }

        void BuildGameOver()
        {
            gameOver = Panel("Game Over", 0.6f, new Color(0.25f, 0f, 0.05f));
            Label(gameOver.transform, "GAME OVER", 140, Red, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1400, 180));
            goScore = Label(gameOver.transform, "SCORE 0", 64, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1000, 90));
            goBest = Label(gameOver.transform, "BEST 0", 44, Yellow, new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(1000, 70));
            goNewBest = Label(gameOver.transform, "NEW BEST!", 46, Yellow, new Vector2(0.5f, 0.5f), new Vector2(380, 230), new Vector2(400, 70));
            goNewBest.transform.localRotation = Quaternion.Euler(0, 0, -12f);
            goNewBest.gameObject.AddComponent<Blink>();

            Button(gameOver.transform, "RETRY", () => GM.StartGame(), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(480, 100), 50);
            Button(gameOver.transform, "MAIN MENU", () => GM.GoToMenu(), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(480, 100), 48);
            Button(gameOver.transform, "QUIT", () => GM.QuitGame(), new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(480, 100), 50);
            Label(gameOver.transform, "or press SPACE to retry", 30, Dim, new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(900, 50));
        }

        // ------------------------------------------------------- public api

        public void ShowMenu(int best)
        {
            menuBest.text = "BEST " + best;
            Set(menu, true); Set(hud, false); Set(ready, false); Set(pause, false); Set(gameOver, false);
            GameOverReady = false;
        }

        public void ShowGameHud()
        {
            SetScore(0, false);
            Set(menu, false); Set(hud, true); Set(ready, true); Set(pause, false); Set(gameOver, false);
            GameOverReady = false;
        }

        public void HideReady() => Set(ready, false);

        public void ShowPause(bool on) => Set(pause, on);

        public void ShowGameOver(int score, int best, bool isNewBest)
        {
            goScore.text = "SCORE " + score;
            goBest.text = "BEST " + best;
            goNewBest.gameObject.SetActive(isNewBest);
            Set(hud, false);
            Set(gameOver, true);
            StartCoroutine(EnableRetry());
        }

        IEnumerator EnableRetry()
        {
            yield return new WaitForSecondsRealtime(0.4f);
            GameOverReady = true;
        }

        public void SetScore(int score, bool pop = true)
        {
            scoreText.text = score.ToString();
            if (!pop) return;
            if (scorePop != null) StopCoroutine(scorePop);
            scorePop = StartCoroutine(Pop(scoreText.transform));
        }

        IEnumerator Pop(Transform t)
        {
            float time = 0f;
            while (time < 1f)
            {
                time += Time.unscaledDeltaTime / 0.25f;
                float s = 1f + 0.45f * Mathf.Sin(Mathf.Clamp01(time) * Mathf.PI) * (1f - time * 0.5f);
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        void ToggleSound()
        {
            GM.Audio.ToggleMute();
            RefreshSoundLabels();
        }

        void RefreshSoundLabels()
        {
            bool muted = GM != null && GM.Audio != null && GM.Audio.Muted;
            foreach (var l in soundLabels) l.text = muted ? "SOUND: OFF" : "SOUND: ON";
        }

        // --------------------------------------------------------- builders

        static void Set(PanelFader p, bool on) => p.Show(on);

        PanelFader Panel(string name, float dim, Color? tint = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvasRoot, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            if (dim > 0f)
            {
                var img = go.AddComponent<Image>();
                Color c = tint ?? new Color(0.03f, 0.01f, 0.08f);
                c.a = dim;
                img.color = c;
            }

            go.AddComponent<CanvasGroup>();
            return go.AddComponent<PanelFader>();
        }

        Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Place(rt, anchor, pos, box);

            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(4f, -5f);
            return t;
        }

        /// <summary>Creates a button and returns its label.</summary>
        Text Button(Transform parent, string label, UnityAction onClick, Vector2 anchor, Vector2 pos, Vector2 box, int fontSize)
        {
            var go = new GameObject("Button " + label, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Place(rt, anchor, pos, box);

            var img = go.AddComponent<Image>();
            img.sprite = Factory.RoundedRect;
            img.type = Image.Type.Sliced;
            img.color = ButtonColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(Yellow.r, Yellow.g, Yellow.b, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.6f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                GM.Audio.Play(GM.Audio.click, 0.7f);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });

            go.AddComponent<ButtonFx>();

            var text = Label(go.transform, label, fontSize, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, box);
            return text;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Font LoadFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            return f;
        }

        static void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                go.AddComponent<StandaloneInputModule>();
#endif
            }
            // keyboard navigation off so SPACE never "clicks" a selected button
            es.sendNavigationEvents = false;
        }
    }
}
