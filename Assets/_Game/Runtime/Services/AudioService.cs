using UnityEngine;

namespace SantaLost
{
    public enum AudioBus { Music, Sfx, UI, Voice }

    /// <summary>
    /// Four volume buses, a fixed pool of one-shot voices and music crossfades.
    /// A clip at Resources/Audio/Sfx/(name) replaces the synthesized placeholder with no code change.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        const int Voices = 16;

        readonly AudioSource[] pool = new AudioSource[Voices];
        readonly AudioSource[] music = new AudioSource[2];
        readonly float[] volume = { 1f, 1f, 1f, 1f };
        AudioClip[] clips;
        int next, activeMusic;

        void Awake()
        {
            clips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
            for (int i = 0; i < clips.Length; i++)
            {
                var real = Resources.Load<AudioClip>("Audio/Sfx/" + (Sfx)i);
                clips[i] = real != null ? real : SfxSynth.Render((Sfx)i);
            }
            for (int i = 0; i < Voices; i++) pool[i] = NewSource("Voice" + i);
            for (int i = 0; i < 2; i++)
            {
                music[i] = NewSource("Music" + i);
                music[i].loop = true;
                music[i].volume = 0f;
            }
        }

        AudioSource NewSource(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        public void ApplyVolumes(SettingsData s)
        {
            volume[(int)AudioBus.Music] = s.music;
            volume[(int)AudioBus.Sfx] = s.sfx;
            volume[(int)AudioBus.UI] = s.ui;
            volume[(int)AudioBus.Voice] = s.voice;
        }

        public void Play(Sfx id, float gain = 1f, float pitchJitter = 0.06f, AudioBus bus = AudioBus.Sfx)
            => Emit(id, Vector3.zero, 0f, gain, pitchJitter, bus);

        public void PlayAt(Sfx id, Vector3 position, float gain = 1f, float pitchJitter = 0.06f)
            => Emit(id, position, 1f, gain, pitchJitter, AudioBus.Sfx);

        void Emit(Sfx id, Vector3 position, float spatial, float gain, float jitter, AudioBus bus)
        {
            var s = pool[next];
            next = (next + 1) % Voices;
            s.Stop();
            s.transform.position = position;
            s.spatialBlend = spatial;
            s.minDistance = 4f;
            s.maxDistance = 60f;
            s.pitch = 1f + Random.Range(-jitter, jitter);
            s.volume = gain * volume[(int)bus];
            s.clip = clips[(int)id];
            s.Play();
        }

        public void PlayMusic(AudioClip clip)
        {
            if (music[activeMusic].clip == clip) return;
            activeMusic = 1 - activeMusic;
            music[activeMusic].clip = clip;
            if (clip != null) music[activeMusic].Play();
        }

        void Update()
        {
            for (int i = 0; i < 2; i++)
            {
                float target = i == activeMusic && music[i].clip != null ? volume[(int)AudioBus.Music] : 0f;
                music[i].volume = Mathf.MoveTowards(music[i].volume, target, Time.unscaledDeltaTime);
                if (i != activeMusic && music[i].isPlaying && music[i].volume <= 0f) music[i].Stop();
            }
        }
    }
}
