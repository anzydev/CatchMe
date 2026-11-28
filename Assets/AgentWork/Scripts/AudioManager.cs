using System;
using UnityEngine;

namespace CatchMe
{
    /// <summary>
    /// Procedurally synthesised sound effects and a looping music bed.
    /// Every clip is generated at runtime, so the project ships with no assets.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int SampleRate = 44100;

        GameManager _gm;
        AudioClip[] _clips;
        AudioSource[] _pool;
        AudioSource _music;
        int _poolIndex;

        public void Init(GameManager gm)
        {
            _gm = gm;

            _clips = new AudioClip[20];
            _clips[(int)Sfx.Coin] = Make("coin", 0.12f, t => Sine(t, Mathf.Lerp(988f, 1319f, Mathf.Clamp01(t / 0.12f))) * Env(t, 0.004f, 0.11f));
            _clips[(int)Sfx.Gem] = Make("gem", 0.35f, t =>
            {
                float f = t < 0.12f ? 784f : t < 0.24f ? 988f : 1319f;
                return (Sine(t, f) + 0.35f * Sine(t, f * 2f)) * Env(t, 0.005f, 0.34f);
            });
            _clips[(int)Sfx.Power] = Make("power", 0.25f, t => Sine(t, Mathf.Lerp(400f, 1400f, Mathf.Clamp01(t / 0.25f))) * Env(t, 0.01f, 0.24f));
            _clips[(int)Sfx.Bomb] = Make("bomb", 0.35f, t =>
                Noise() * 0.8f * Env(t, 0.005f, 0.34f) +
                Sine(t, Mathf.Lerp(80f, 40f, Mathf.Clamp01(t / 0.35f))) * 0.5f * Env(t, 0.005f, 0.3f));
            _clips[(int)Sfx.Cursed] = Make("cursed", 0.3f, t =>
                (Sine(t, Mathf.Lerp(400f, 150f, Mathf.Clamp01(t / 0.3f))) + 0.3f * Sine(t, Mathf.Lerp(800f, 300f, Mathf.Clamp01(t / 0.3f)))) * Env(t, 0.005f, 0.29f));
            _clips[(int)Sfx.Miss] = Make("miss", 0.2f, t => Sine(t, 220f) * Env(t, 0.005f, 0.19f));
            _clips[(int)Sfx.Dash] = Make("dash", 0.18f, t => Sine(t, Mathf.Lerp(300f, 900f, Mathf.Clamp01(t / 0.18f))) * Env(t, 0.005f, 0.17f));
            _clips[(int)Sfx.Beep] = Make("beep", 0.09f, t => (Sine(t, 660f) + 0.3f * Sine(t, 1980f)) * Env(t, 0.004f, 0.085f));
            _clips[(int)Sfx.Go] = Make("go", 0.35f, t =>
            {
                float f = t < 0.12f ? 880f : 1320f;
                return Sine(t, f) * Env(t, 0.005f, 0.34f);
            });
            _clips[(int)Sfx.Combo] = Make("combo", 0.2f, t =>
            {
                float f = t < 0.08f ? 1046f : 1318f;
                return Sine(t, f) * Env(t, 0.004f, 0.19f);
            });
            _clips[(int)Sfx.Button] = Make("button", 0.06f, t => Sine(t, 800f) * Env(t, 0.003f, 0.055f));
            _clips[(int)Sfx.Event] = Make("event", 0.4f, t => Sine(t, Mathf.Lerp(440f, 880f, Mathf.Clamp01(t / 0.4f))) * Env(t, 0.01f, 0.39f));
            _clips[(int)Sfx.Win] = Make("win", 0.6f, t =>
            {
                float f = t < 0.15f ? 523f : t < 0.3f ? 659f : t < 0.45f ? 784f : 1046f;
                return Sine(t, f) * Env(t, 0.005f, 0.59f);
            });
            _clips[(int)Sfx.Lose] = Make("lose", 0.6f, t =>
            {
                float f = t < 0.2f ? 392f : t < 0.4f ? 330f : 262f;
                return Sine(t, f) * Env(t, 0.005f, 0.59f);
            });
            _clips[(int)Sfx.Golden] = Make("golden", 0.5f, t =>
            {
                float f = t < 0.12f ? 1046f : t < 0.24f ? 1318f : t < 0.36f ? 1568f : 2093f;
                return (Sine(t, f) + 0.25f * Sine(t, f * 2f)) * Env(t, 0.004f, 0.49f);
            });
            _clips[(int)Sfx.Steal] = Make("steal", 0.25f, t => Sine(t, Mathf.Lerp(1200f, 800f, Mathf.Clamp01(t / 0.25f))) * Env(t, 0.005f, 0.24f));
            _clips[(int)Sfx.Shield] = Make("shield", 0.3f, t => (Sine(t, 300f) + Sine(t, 600f)) * 0.5f * Env(t, 0.01f, 0.29f));
            _clips[(int)Sfx.Freeze] = Make("freeze", 0.3f, t =>
            {
                float f = t < 0.15f ? 2000f : 2600f;
                return Sine(t, f) * Env(t, 0.004f, 0.29f);
            });
            _clips[(int)Sfx.LevelUp] = Make("levelup", 0.35f, t => Sine(t, Mathf.Lerp(660f, 1320f, Mathf.Clamp01(t / 0.35f))) * Env(t, 0.005f, 0.34f));
            _clips[(int)Sfx.Tick] = Make("tick", 0.05f, t => Noise() * 0.6f * Env(t, 0.002f, 0.045f));

            _pool = new AudioSource[8];
            for (int i = 0; i < _pool.Length; i++)
            {
                GameObject go = new GameObject("Sfx" + i);
                go.transform.SetParent(transform, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _pool[i] = src;
            }

            GameObject musicGo = new GameObject("Music");
            musicGo.transform.SetParent(transform, false);
            _music = musicGo.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            _music.volume = 0.22f;
            _music.clip = MakeMusic();
        }

        public void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (_clips == null || _pool == null) return;
            int idx = (int)sfx;
            if (idx < 0 || idx >= _clips.Length) return;
            AudioClip clip = _clips[idx];
            if (clip == null) return;

            AudioSource src = _pool[_poolIndex];
            _poolIndex = (_poolIndex + 1) % _pool.Length;
            src.pitch = pitch * UnityEngine.Random.Range(0.95f, 1.05f);
            src.volume = Mathf.Clamp01(volume) * 0.8f;
            src.clip = clip;
            src.Play();
        }

        public void PlayMusic()
        {
            if (_music == null || _music.clip == null) return;
            if (!_music.isPlaying) _music.Play();
        }

        public void StopMusic()
        {
            if (_music != null) _music.Stop();
        }

        static float Sine(float t, float f)
        {
            return Mathf.Sin(2f * Mathf.PI * f * t);
        }

        static float Noise()
        {
            return UnityEngine.Random.Range(-1f, 1f);
        }

        static float Env(float t, float attack, float decay)
        {
            if (t < attack) return attack > 0f ? t / attack : 1f;
            float k = 1f - (t - attack) / Mathf.Max(0.0001f, decay);
            return k > 0f ? k : 0f;
        }

        AudioClip Make(string name, float dur, Func<float, float> gen)
        {
            int n = Mathf.Max(16, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float edge = Mathf.Clamp01(Mathf.Min(t, dur - t) / 0.01f);
                data[i] = Mathf.Clamp(gen(t) * edge, -1f, 1f) * 0.9f;
            }
            AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip MakeMusic()
        {
            const float dur = 8f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            float[] bass = { 110f, 87.31f, 130.81f, 98f };
            float[] chord = { 220f, 174.61f, 261.63f, 196f };
            float[] mult = { 1f, 1.5f, 2f, 1.25f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int bar = Mathf.Min(3, (int)(t / 2f));
                float bt = t - bar * 2f;

                float beat = bt % 0.5f;
                float v = Sine(beat, bass[bar]) * 0.5f * Env(beat, 0.005f, 0.45f);

                int step = (int)(bt / 0.25f) % 4;
                float at = bt % 0.25f;
                v += Sine(at, chord[bar] * mult[step]) * 0.18f * Env(at, 0.004f, 0.22f);

                v += (Sine(t, chord[bar] * 0.5f) + Sine(t, chord[bar] * 0.75f)) * 0.06f;

                data[i] = Mathf.Clamp(v, -1f, 1f) * 0.9f;
            }

            int fade = Mathf.RoundToInt(0.01f * SampleRate);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] *= k;
                data[n - 1 - i] *= k;
            }

            AudioClip clip = AudioClip.Create("music", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
