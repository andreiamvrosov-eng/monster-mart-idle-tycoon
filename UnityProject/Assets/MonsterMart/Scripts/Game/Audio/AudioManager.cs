using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Звуки, музыка и фон улицы с независимой громкостью.</summary>
    public sealed class AudioManager
    {
        private const int Voices = 14;
        private static AudioManager _instance;

        private readonly GameSettings _settings;
        private readonly AudioSource[] _sources = new AudioSource[Voices];
        private readonly AudioSource _music, _street;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        private int _next;
        private float _musicFade = 1f, _musicTarget = 1f, _musicPitch = 1f, _pitchTarget = 1f;

        public AudioManager(Transform parent, GameSettings settings)
        {
            _instance = this;
            _settings = settings;
            var root = new GameObject("Audio").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < Voices; i++) _sources[i] = Source(root, "Voice" + i);
            _music = Source(root, "Music");
            _street = Source(root, "Street");
            _music.loop = _street.loop = true;
            settings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        private static AudioSource Source(Transform root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        public void StartMusic()
        {
            _musicFade = 0f;
            _music.clip = Resources.Load<AudioClip>("Audio/music_shop");
            _street.clip = Resources.Load<AudioClip>("Audio/street");
            if (_music.clip != null) _music.Play();
            if (_street.clip != null) _street.Play();
            ApplyVolumes();
        }

        /// <summary>Во время TURBO музыка чуть быстрее.</summary>
        public void SetTempo(float pitch) { _pitchTarget = pitch; }

        /// <summary>Приглушить музыку (0..1), например на праздничном окне.</summary>
        public void Duck(float level) { _musicTarget = level; }

        public void Tick(float dt)
        {
            bool change = !Mathf.Approximately(_musicFade, _musicTarget) || !Mathf.Approximately(_musicPitch, _pitchTarget);
            if (!change) return;
            _musicFade = Mathf.MoveTowards(_musicFade, _musicTarget, dt * 0.7f);
            _musicPitch = Mathf.MoveTowards(_musicPitch, _pitchTarget, dt * 0.25f);
            _music.pitch = _musicPitch;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            _music.volume = _settings.Master * _settings.Music * 0.55f * _musicFade;
            _street.volume = _settings.Master * _settings.Sound * 0.20f;
        }

        public static void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (_instance != null) _instance.PlayClip(name, volume, pitch, 0.035f);
        }

        /// <summary>Звук со случайной высотой, чтобы повторы не утомляли.</summary>
        public static void PlayVaried(string name, float volume = 1f, float spread = 0.06f)
        {
            if (_instance != null) _instance.PlayClip(name, volume, 1f + Random.Range(-spread, spread), 0.035f);
        }

        /// <summary>Не чаще одного раза в указанный промежуток: шаги, голоса, стук товаров.</summary>
        public static void PlayRare(string name, float gap, float volume = 1f)
        {
            if (_instance != null) _instance.PlayClip(name, volume, 1f + Random.Range(-0.07f, 0.07f), gap);
        }

        private void PlayClip(string name, float volume, float pitch, float gap)
        {
            float loud = volume * _settings.Master * _settings.Sound;
            if (loud <= 0.001f) return;
            float now = Time.unscaledTime, last;
            if (_lastPlayed.TryGetValue(name, out last) && now - last < gap) return;
            _lastPlayed[name] = now;
            AudioClip clip;
            if (!_clips.TryGetValue(name, out clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                if (clip == null) Debug.LogError("Не найден звук " + name);
                _clips[name] = clip;
            }
            if (clip == null) return;
            AudioSource s = _sources[_next];
            for (int i = 0; i < Voices; i++)
            {
                AudioSource candidate = _sources[(_next + i) % Voices];
                if (candidate.isPlaying) continue;
                s = candidate;
                _next = (_next + i) % Voices;
                break;
            }
            _next = (_next + 1) % Voices;
            s.clip = clip;
            s.volume = loud;
            s.pitch = pitch;
            s.Play();
        }
    }
}
