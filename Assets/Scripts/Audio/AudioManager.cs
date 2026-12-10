using UnityEngine;

namespace CubeFlyer
{
    /// <summary>
    /// Plays music and sound effects. Music gets muffled (low-pass) while paused or after dying.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public AudioClip flap, score, death, click, hover, start;

        public float musicVolume = 0.4f;
        public bool Muted { get; private set; }

        AudioSource music;
        AudioLowPassFilter lowPass;
        AudioSource[] pool;
        int next;
        float targetCutoff = 22000f;

        const string MuteKey = "Muted";

        void Awake()
        {
            flap = Synth.Flap();
            score = Synth.Score();
            death = Synth.Death();
            click = Synth.Click();
            hover = Synth.Hover();
            start = Synth.StartJingle();

            var m = new GameObject("Music");
            m.transform.SetParent(transform, false);
            music = m.AddComponent<AudioSource>();
            music.clip = Synth.Music();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = musicVolume;
            lowPass = m.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = targetCutoff;
            music.Play();

            var sfx = new GameObject("Sfx");
            sfx.transform.SetParent(transform, false);
            pool = new AudioSource[8];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = sfx.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }

            Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            AudioListener.volume = Muted ? 0f : 1f;
        }

        void Update()
        {
            // move in log space so the sweep sounds smooth
            float cur = Mathf.Log(lowPass.cutoffFrequency);
            float target = Mathf.Log(targetCutoff);
            lowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(cur, target, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime)));
        }

        public void Play(AudioClip clip, float volume = 1f, float pitchVariation = 0.05f)
        {
            if (clip == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.clip = clip;
            s.volume = volume;
            s.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            s.Play();
        }

        public void SetMuffled(bool muffled)
        {
            targetCutoff = muffled ? 700f : 22000f;
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            AudioListener.volume = Muted ? 0f : 1f;
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
