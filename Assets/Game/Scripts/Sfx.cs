using System.Collections.Generic;
using UnityEngine;

namespace P67
{
    /// <summary>Все звуки игры. Клипы лежат в Resources/Sounds.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I { get; private set; }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource ui, outdoor, rain, indoor, heart, chase, siren;
        float indoorMix, chaseMix, heartMix;
        float indoorTarget;

        public float ChaseTarget { get; set; }
        public float HeartTarget { get; set; }

        void Awake()
        {
            I = this;
            ui = Make("ui", null, 1f);
            outdoor = Make("outdoor", "amb_outdoor", 0f);
            rain = Make("rain", "rain", 0f);
            indoor = Make("indoor", "amb_indoor", 0f);
            heart = Make("heart", "heartbeat", 0f);
            chase = Make("chase", "chase", 0f);
            siren = Make("siren", "siren", 0f);
        }

        void OnDestroy() { if (I == this) I = null; }

        AudioSource Make(string n, string clip, float volume)
        {
            var go = new GameObject("Audio_" + n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = volume;
            if (clip != null)
            {
                s.clip = Clip(clip);
                s.loop = true;
                if (s.clip != null) s.Play();
            }
            return s;
        }

        public AudioClip Clip(string n)
        {
            if (!clips.TryGetValue(n, out var c))
            {
                c = Resources.Load<AudioClip>("Sounds/" + n);
                if (c == null) Debug.LogWarning("Нет звука: " + n);
                clips[n] = c;
            }
            return c;
        }

        public void SetIndoor(bool value) => indoorTarget = value ? 1f : 0f;
        public void SetSiren(bool on) => siren.volume = on ? 0.16f : 0f;

        AudioSource voice, music;

        /// <summary>Реплика кат-сцены. Возвращает длину в секундах.</summary>
        public float Say(string n)
        {
            if (voice == null) voice = Make("voice", null, 1f);
            voice.Stop();
            if (n == null) return 0f;
            voice.clip = Clip(n);
            if (voice.clip == null) return 3f;
            voice.Play();
            return voice.clip.length;
        }

        public void Music(string n, float volume)
        {
            if (music == null) music = Make("music", null, 0f);
            if (n == null) { music.Stop(); return; }
            music.clip = Clip(n);
            music.loop = true;
            music.volume = volume;
            music.Play();
        }

        public void Play(string n, float volume = 1f, float pitch = 1f)
        {
            var c = Clip(n);
            if (c == null) return;
            ui.pitch = pitch;
            ui.PlayOneShot(c, volume);
        }

        public void PlayAt(string n, Vector3 pos, float volume = 1f, float maxDistance = 25f, float pitchJitter = 0.06f)
        {
            var c = Clip(n);
            if (c == null) return;
            var go = new GameObject("Sfx_" + n);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            Setup3D(s, maxDistance);
            s.clip = c;
            s.volume = volume;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.Play();
            Destroy(go, c.length / Mathf.Max(0.1f, s.pitch) + 0.1f);
        }

        public AudioSource Loop(string n, Transform parent, float volume, float maxDistance)
        {
            var go = new GameObject("Loop_" + n);
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>();
            Setup3D(s, maxDistance);
            s.clip = Clip(n);
            s.loop = true;
            s.volume = volume;
            if (s.clip != null) s.Play();
            return s;
        }

        static void Setup3D(AudioSource s, float maxDistance)
        {
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = maxDistance;
            s.dopplerLevel = 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            indoorMix = Mathf.MoveTowards(indoorMix, indoorTarget, dt * 0.8f);
            chaseMix = Mathf.MoveTowards(chaseMix, ChaseTarget, dt * (ChaseTarget > chaseMix ? 1.5f : 0.35f));
            heartMix = Mathf.MoveTowards(heartMix, HeartTarget, dt * 0.7f);
            outdoor.volume = Mathf.Lerp(0.55f, 0.12f, indoorMix);
            rain.volume = Mathf.Lerp(0.38f, 0.10f, indoorMix);
            indoor.volume = 0.5f * indoorMix;
            chase.volume = 0.55f * chaseMix;
            heart.volume = 0.8f * heartMix;
            heart.pitch = 1f + 0.35f * heartMix;
        }
    }
}
