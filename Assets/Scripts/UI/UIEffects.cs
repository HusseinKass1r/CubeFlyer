using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubeFlyer
{
    /// <summary>Fades a panel in/out and pops its scale. Uses unscaled time so it works while paused.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PanelFader : MonoBehaviour
    {
        CanvasGroup group;
        float target;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        public void Show(bool on)
        {
            if (group == null) Awake();
            target = on ? 1f : 0f;
            group.interactable = on;
            group.blocksRaycasts = on;
            if (on) transform.localScale = Vector3.one * 1.06f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            group.alpha = Mathf.MoveTowards(group.alpha, target, dt * 5f);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, 1f - Mathf.Exp(-14f * dt));
        }
    }

    /// <summary>Hover scale and sound for buttons.</summary>
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        float target = 1f;
        bool over;

        public void OnPointerEnter(PointerEventData e)
        {
            over = true;
            target = 1.08f;
            var gm = GameManager.Instance;
            if (gm != null) gm.Audio.Play(gm.Audio.hover, 0.4f, 0.1f);
        }

        public void OnPointerExit(PointerEventData e) { over = false; target = 1f; }
        public void OnPointerDown(PointerEventData e) { target = 0.95f; }
        public void OnPointerUp(PointerEventData e) { target = over ? 1.08f : 1f; }

        void OnDisable() { target = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target,
                1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }
    }

    /// <summary>Pulses a text's alpha.</summary>
    public class Blink : MonoBehaviour
    {
        Graphic g;
        void Awake() => g = GetComponent<Graphic>();

        void Update()
        {
            var c = g.color;
            c.a = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
            g.color = c;
        }
    }

    /// <summary>Slow floating motion for the title.</summary>
    public class Float : MonoBehaviour
    {
        Vector3 basePos;
        void Start() => basePos = transform.localPosition;

        void Update()
        {
            float t = Time.unscaledTime;
            transform.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 1.6f) * 12f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f) * 2f);
        }
    }
}
