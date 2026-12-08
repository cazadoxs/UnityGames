using System;
using System.Collections.Generic;
using UnityEngine;

namespace DraftShowdown.Game
{
    public enum Snd
    {
        Click, Hover, Select, Cancel, Error, Step, Hit, BigHit, Death, Heal, Shield, Fire, Ice,
        Whoosh, Ban, Pick, Turn, Victory, Defeat, Buff, Stomp,
        Boom, Sparkle, Slam, Swoosh, Charge, Coin
    }

    /// <summary>Todos los sonidos y la música se sintetizan al arrancar: no hay archivos de audio.</summary>
    public sealed class Sfx
    {
        const int Rate = 22050;
        readonly AudioSource _fx, _music;
        readonly Dictionary<Snd, AudioClip> _clips = new Dictionary<Snd, AudioClip>();
        readonly Dictionary<string, AudioClip> _songs = new Dictionary<string, AudioClip>();
        readonly System.Random _rnd = new System.Random(7);
        float _lastHover;
        public bool Muted;

        public Sfx(GameObject host)
        {
            _fx = host.AddComponent<AudioSource>();
            _fx.playOnAwake = false;
            _music = host.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.volume = 0.32f;
            Build();
        }

        public void Play(Snd s, float vol = 1f)
        {
            if (Muted) return;
            if (s == Snd.Hover)
            {
                if (Time.unscaledTime - _lastHover < 0.05f) return;
                _lastHover = Time.unscaledTime;
            }
            if (_clips.TryGetValue(s, out var c)) _fx.PlayOneShot(c, vol * 0.55f);
        }

        public void Music(string song)
        {
            if (!_songs.TryGetValue(song, out var c)) return;
            if (_music.clip == c && _music.isPlaying) return;
            _music.clip = c;
            _music.mute = Muted;
            _music.Play();
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            _music.mute = Muted;
        }

        // ------------------------------------------------------------ síntesis
        enum Wave { Square, Pulse25, Triangle, Sine, Noise, Saw }

        float Osc(Wave w, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (w)
            {
                case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                case Wave.Pulse25: return p < 0.25f ? 0.6f : -0.6f;
                case Wave.Triangle: return 1f - 4f * Mathf.Abs(p - 0.5f);
                case Wave.Sine: return Mathf.Sin(p * Mathf.PI * 2f);
                case Wave.Saw: return 2f * p - 1f;
                default: return (float)_rnd.NextDouble() * 2f - 1f;
            }
        }

        /// <summary>Una nota con barrido de frecuencia y envolvente sencilla.</summary>
        void Tone(float[] buf, float start, float dur, float f0, float f1, Wave w, float vol, float attack = 0.005f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float phase = 0;
            float noiseHold = 0;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += f / Rate;
                float env = Mathf.Min(1f, i / (attack * Rate + 1)) * (1f - t) * (1f - t);
                float v;
                if (w == Wave.Noise)
                {
                    // ruido con "sample and hold" para que el tono cambie el color del ruido
                    if (phase >= 1f) { phase -= 1f; noiseHold = (float)_rnd.NextDouble() * 2f - 1f; }
                    v = noiseHold;
                }
                else v = Osc(w, phase);
                buf[s0 + i] += v * env * vol;
            }
        }

        AudioClip Clip(string name, float dur, Action<float[]> fill)
        {
            var buf = new float[(int)(dur * Rate)];
            fill(buf);
            for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i], -1f, 1f);
            var c = AudioClip.Create(name, buf.Length, 1, Rate, false);
            c.SetData(buf, 0);
            return c;
        }

        static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

        void Build()
        {
            _clips[Snd.Click] = Clip("click", 0.08f, b => Tone(b, 0, 0.07f, 880, 1200, Wave.Square, 0.5f));
            _clips[Snd.Hover] = Clip("hover", 0.04f, b => Tone(b, 0, 0.03f, 1400, 1400, Wave.Pulse25, 0.15f));
            _clips[Snd.Select] = Clip("select", 0.12f, b => { Tone(b, 0, 0.05f, 660, 660, Wave.Square, 0.4f); Tone(b, 0.05f, 0.07f, 990, 990, Wave.Square, 0.4f); });
            _clips[Snd.Cancel] = Clip("cancel", 0.14f, b => { Tone(b, 0, 0.06f, 700, 700, Wave.Square, 0.35f); Tone(b, 0.06f, 0.08f, 440, 440, Wave.Square, 0.35f); });
            _clips[Snd.Error] = Clip("error", 0.2f, b => Tone(b, 0, 0.2f, 140, 120, Wave.Square, 0.4f));
            _clips[Snd.Step] = Clip("step", 0.05f, b => Tone(b, 0, 0.05f, 3000, 1500, Wave.Noise, 0.25f));
            _clips[Snd.Hit] = Clip("hit", 0.18f, b => { Tone(b, 0, 0.16f, 2500, 300, Wave.Noise, 0.7f); Tone(b, 0, 0.1f, 220, 80, Wave.Square, 0.4f); });
            _clips[Snd.BigHit] = Clip("bighit", 0.35f, b => { Tone(b, 0, 0.32f, 1800, 100, Wave.Noise, 0.9f); Tone(b, 0, 0.25f, 160, 40, Wave.Square, 0.6f); });
            _clips[Snd.Death] = Clip("death", 0.6f, b => { Tone(b, 0, 0.55f, 600, 60, Wave.Square, 0.45f); Tone(b, 0.05f, 0.5f, 900, 100, Wave.Noise, 0.3f); });
            _clips[Snd.Heal] = Clip("heal", 0.4f, b =>
            {
                int[] arp = { 72, 76, 79, 84 };
                for (int i = 0; i < arp.Length; i++) Tone(b, i * 0.07f, 0.18f, Midi(arp[i]), Midi(arp[i]), Wave.Triangle, 0.5f);
            });
            _clips[Snd.Shield] = Clip("shield", 0.35f, b => { Tone(b, 0, 0.3f, 1320, 1280, Wave.Triangle, 0.5f); Tone(b, 0, 0.3f, 1980, 1900, Wave.Sine, 0.25f); });
            _clips[Snd.Fire] = Clip("fire", 0.45f, b => { Tone(b, 0, 0.45f, 800, 200, Wave.Noise, 0.7f); Tone(b, 0, 0.3f, 110, 55, Wave.Saw, 0.3f); });
            _clips[Snd.Ice] = Clip("ice", 0.4f, b =>
            {
                for (int i = 0; i < 5; i++) Tone(b, i * 0.05f, 0.15f, Midi(96 - i * 2), Midi(96 - i * 2), Wave.Sine, 0.35f);
                Tone(b, 0, 0.3f, 6000, 4000, Wave.Noise, 0.15f);
            });
            _clips[Snd.Whoosh] = Clip("whoosh", 0.22f, b => Tone(b, 0, 0.22f, 400, 3000, Wave.Noise, 0.45f, 0.08f));
            _clips[Snd.Ban] = Clip("ban", 0.35f, b => { Tone(b, 0, 0.3f, 180, 150, Wave.Saw, 0.45f); Tone(b, 0, 0.3f, 186, 155, Wave.Saw, 0.3f); });
            _clips[Snd.Pick] = Clip("pick", 0.3f, b => { Tone(b, 0, 0.1f, Midi(67), Midi(67), Wave.Square, 0.35f); Tone(b, 0.08f, 0.2f, Midi(74), Midi(74), Wave.Square, 0.35f); });
            _clips[Snd.Turn] = Clip("turn", 0.4f, b =>
            {
                Tone(b, 0, 0.1f, Midi(67), Midi(67), Wave.Pulse25, 0.35f);
                Tone(b, 0.1f, 0.1f, Midi(72), Midi(72), Wave.Pulse25, 0.35f);
                Tone(b, 0.2f, 0.2f, Midi(76), Midi(76), Wave.Pulse25, 0.35f);
            });
            _clips[Snd.Victory] = Clip("victory", 1.4f, b =>
            {
                int[] m = { 72, 72, 72, 76, 79, 79, 84 };
                float[] d = { 0.12f, 0.12f, 0.12f, 0.24f, 0.12f, 0.12f, 0.5f };
                float t = 0;
                for (int i = 0; i < m.Length; i++) { Tone(b, t, d[i] + 0.05f, Midi(m[i]), Midi(m[i]), Wave.Square, 0.35f); Tone(b, t, d[i] + 0.05f, Midi(m[i] - 12), Midi(m[i] - 12), Wave.Triangle, 0.4f); t += d[i]; }
            });
            _clips[Snd.Defeat] = Clip("defeat", 1.4f, b =>
            {
                int[] m = { 67, 66, 65, 64 };
                for (int i = 0; i < m.Length; i++) Tone(b, i * 0.3f, i == 3 ? 0.6f : 0.3f, Midi(m[i]), Midi(m[i] - (i == 3 ? 1 : 0)), Wave.Square, 0.35f);
            });
            _clips[Snd.Buff] = Clip("buff", 0.4f, b =>
            {
                int[] arp = { 60, 64, 67, 72, 76 };
                for (int i = 0; i < arp.Length; i++) Tone(b, i * 0.05f, 0.15f, Midi(arp[i]), Midi(arp[i]), Wave.Pulse25, 0.35f);
            });
            _clips[Snd.Stomp] = Clip("stomp", 0.5f, b => { Tone(b, 0, 0.45f, 120, 30, Wave.Sine, 0.9f); Tone(b, 0, 0.3f, 600, 80, Wave.Noise, 0.5f); });

            _clips[Snd.Boom] = Clip("boom", 0.8f, b => { Tone(b, 0, 0.75f, 90, 25, Wave.Sine, 1f); Tone(b, 0, 0.6f, 1200, 60, Wave.Noise, 0.8f); });
            _clips[Snd.Sparkle] = Clip("sparkle", 0.5f, b =>
            {
                for (int i = 0; i < 6; i++) Tone(b, i * 0.06f, 0.12f, Midi(88 + (i % 3) * 4), Midi(88 + (i % 3) * 4), Wave.Sine, 0.3f);
            });
            _clips[Snd.Slam] = Clip("slam", 0.6f, b => { Tone(b, 0, 0.5f, 70, 30, Wave.Square, 0.7f); Tone(b, 0, 0.35f, 3000, 200, Wave.Noise, 0.7f); });
            _clips[Snd.Swoosh] = Clip("swoosh", 0.3f, b => Tone(b, 0, 0.3f, 2500, 300, Wave.Noise, 0.35f, 0.1f));
            _clips[Snd.Charge] = Clip("charge", 0.45f, b => { Tone(b, 0, 0.4f, 200, 900, Wave.Saw, 0.3f, 0.05f); Tone(b, 0, 0.4f, 800, 4000, Wave.Noise, 0.3f, 0.1f); });
            _clips[Snd.Coin] = Clip("coin", 0.25f, b => { Tone(b, 0, 0.06f, Midi(83), Midi(83), Wave.Square, 0.3f); Tone(b, 0.06f, 0.18f, Midi(88), Midi(88), Wave.Square, 0.3f); });

            _songs["menu"] = Song("menu", 96, new[] { 57, 53, 48, 55 }, false);
            _songs["battle"] = Song("battle", 132, new[] { 57, 53, 55, 52 }, true);
        }

        /// <summary>Bucle de 8 compases: bajo, arpegio y batería, sobre una progresión de 4 acordes.</summary>
        AudioClip Song(string name, int bpm, int[] roots, bool drums)
        {
            float step = 60f / bpm / 4f; // semicorchea
            int steps = 8 * 16;
            float dur = steps * step;
            return Clip(name, dur + 0.05f, b =>
            {
                for (int s = 0; s < steps; s++)
                {
                    int bar = s / 16, beat = s % 16;
                    int root = roots[bar % 4];
                    bool minor = root == 57 || root == 52 && !drums;
                    int third = minor ? 3 : 4;
                    float t = s * step;
                    // bajo: corcheas en la raíz con salto de octava
                    if (beat % 2 == 0)
                    {
                        int n = root - 24 + (beat % 8 == 6 ? 12 : 0);
                        Tone(b, t, step * 1.8f, Midi(n), Midi(n), Wave.Pulse25, drums ? 0.32f : 0.24f);
                    }
                    // arpegio
                    int[] chord = { root, root + third, root + 7, root + 12 };
                    int pick = drums ? chord[(s * 3 + bar) % 4] : chord[(s / 2) % 4];
                    if (drums || beat % 2 == 0)
                        Tone(b, t, step * (drums ? 0.9f : 1.8f), Midi(pick + 12), Midi(pick + 12), drums ? Wave.Square : Wave.Triangle, drums ? 0.09f : 0.16f);
                    // melodía sencilla en la segunda mitad
                    if (bar >= 4 && beat % 4 == 0 && (beat / 4 + bar) % 3 != 0)
                    {
                        int mel = chord[(beat / 4 + bar) % 3] + 24;
                        Tone(b, t, step * 3.5f, Midi(mel), Midi(mel), Wave.Square, drums ? 0.07f : 0.08f, 0.02f);
                    }
                    if (drums)
                    {
                        if (beat % 8 == 0) Tone(b, t, 0.12f, 150, 40, Wave.Sine, 0.7f);
                        if (beat % 8 == 4) Tone(b, t, 0.1f, 4000, 1500, Wave.Noise, 0.25f);
                        if (beat % 2 == 1) Tone(b, t, 0.03f, 9000, 9000, Wave.Noise, 0.08f);
                    }
                }
            });
        }
    }
}
