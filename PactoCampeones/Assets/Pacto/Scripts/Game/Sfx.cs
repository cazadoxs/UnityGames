using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pacto.Game
{
    public enum Snd
    {
        Click, Hover, Deal, Pick, Upgrade, Replace, Error, Reroll, Whoosh, Hit, BigHit, Slash, Shoot, Magic,
        Fire, Ice, Heal, Shield, Death, Summon, Explosion, Stomp, Spell, Coin, Victory, Defeat, RoundWin, RoundLose,
        HeartLoss, Fury, Tick, Drop, Sparkle, Burn,
    }

    /// <summary>Todo el sonido se sintetiza al arrancar (sin archivos de audio): campanas FM, ruido filtrado y graves suaves.</summary>
    public sealed class Sfx
    {
        const int Rate = 22050;
        readonly AudioSource _fx, _music;
        readonly Dictionary<Snd, AudioClip> _clips = new Dictionary<Snd, AudioClip>();
        readonly Dictionary<string, AudioClip> _songs = new Dictionary<string, AudioClip>();
        readonly System.Random _rnd = new System.Random(11);
        readonly Dictionary<Snd, float> _last = new Dictionary<Snd, float>();
        public bool Muted;

        public Sfx(GameObject host)
        {
            Muted = PlayerPrefs.GetInt("pacto.mudo", 0) == 1;
            _fx = host.AddComponent<AudioSource>();
            _fx.playOnAwake = false;
            _music = host.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.volume = 0.35f;
            Build();
        }

        public void Play(Snd s, float vol = 1f, float minGap = 0.03f)
        {
            if (Muted) return;
            float now = Time.unscaledTime;
            if (_last.TryGetValue(s, out float t) && now - t < minGap) return;
            _last[s] = now;
            if (_clips.TryGetValue(s, out var c)) _fx.PlayOneShot(c, vol * 0.6f);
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
            PlayerPrefs.SetInt("pacto.mudo", Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ síntesis
        static float Midi(float n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

        float Noise() => (float)_rnd.NextDouble() * 2f - 1f;

        /// <summary>Campana/pluck FM: portadora con un modulador que se apaga.</summary>
        void Bell(float[] b, float start, float dur, float f, float vol, float ratio = 2f, float index = 2.5f, float decay = 6f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * decay) * Mathf.Min(1, i / 40f);
                float mod = Mathf.Sin(2 * Mathf.PI * f * ratio * t) * index * Mathf.Exp(-t * decay * 1.5f);
                b[s0 + i] += Mathf.Sin(2 * Mathf.PI * f * t + mod) * env * vol;
            }
        }

        /// <summary>Barrido de seno (golpes graves, zumbidos).</summary>
        void Sweep(float[] b, float start, float dur, float f0, float f1, float vol, float decay = 4f, float attack = 0.004f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float ph = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float k = i / (float)n;
                float t = i / (float)Rate;
                ph += Mathf.Lerp(f0, f1, k) / Rate;
                float env = Mathf.Min(1, t / attack) * Mathf.Exp(-t * decay) * (1 - k);
                b[s0 + i] += Mathf.Sin(2 * Mathf.PI * ph) * env * vol;
            }
        }

        /// <summary>Ruido filtrado con un paso bajo que se mueve de c0 a c1 (0..1).</summary>
        void Hiss(float[] b, float start, float dur, float c0, float c1, float vol, float attack = 0.005f, float decay = 3f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float y = 0, y2 = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float k = i / (float)n;
                float t = i / (float)Rate;
                float a = Mathf.Lerp(c0, c1, k);
                y += a * (Noise() - y);
                y2 += a * (y - y2);
                float env = Mathf.Min(1, t / attack) * Mathf.Exp(-t * decay) * (1 - k);
                b[s0 + i] += y2 * env * vol * 2.2f;
            }
        }

        AudioClip Clip(string name, float dur, Action<float[]> fill, float echo = 0)
        {
            var buf = new float[(int)(dur * Rate)];
            fill(buf);
            if (echo > 0)
            {
                int d = (int)(0.11f * Rate);
                for (int i = d; i < buf.Length; i++) buf[i] += buf[i - d] * echo;
            }
            float peak = 0;
            foreach (var v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
            float g = peak > 0.95f ? 0.95f / peak : 1f;
            for (int i = 0; i < buf.Length; i++) buf[i] = (float)Math.Tanh(buf[i] * g * 1.1f);
            var c = AudioClip.Create(name, buf.Length, 1, Rate, false);
            c.SetData(buf, 0);
            return c;
        }

        void Build()
        {
            _clips[Snd.Click] = Clip("click", 0.12f, b => { Bell(b, 0, 0.1f, 1200, 0.4f, 1.5f, 1, 30); Hiss(b, 0, 0.03f, 0.6f, 0.3f, 0.2f); });
            _clips[Snd.Hover] = Clip("hover", 0.08f, b => Bell(b, 0, 0.08f, 1800, 0.18f, 2, 0.6f, 40));
            _clips[Snd.Deal] = Clip("deal", 0.16f, b => { Hiss(b, 0, 0.14f, 0.15f, 0.6f, 0.5f, 0.02f, 8); Bell(b, 0.02f, 0.1f, 900, 0.1f, 1, 0.5f, 30); });
            _clips[Snd.Pick] = Clip("pick", 0.5f, b => { Bell(b, 0, 0.4f, Midi(76), 0.45f, 3, 1.5f, 7); Bell(b, 0.07f, 0.4f, Midi(83), 0.4f, 3, 1.5f, 7); }, 0.25f);
            _clips[Snd.Upgrade] = Clip("upgrade", 0.9f, b =>
            {
                float[] n = { 72, 76, 79, 84, 88 };
                for (int i = 0; i < n.Length; i++) Bell(b, i * 0.06f, 0.5f, Midi(n[i]), 0.35f, 2, 2, 6);
                Hiss(b, 0, 0.5f, 0.3f, 0.8f, 0.12f, 0.2f, 2);
            }, 0.3f);
            _clips[Snd.Replace] = Clip("replace", 0.5f, b => { Hiss(b, 0, 0.4f, 0.5f, 0.1f, 0.4f, 0.01f, 4); Sweep(b, 0, 0.3f, 300, 120, 0.3f); });
            _clips[Snd.Error] = Clip("error", 0.3f, b => { Sweep(b, 0, 0.12f, 220, 200, 0.4f, 2); Sweep(b, 0.13f, 0.15f, 180, 160, 0.4f, 2); });
            _clips[Snd.Reroll] = Clip("reroll", 0.5f, b => { for (int i = 0; i < 6; i++) Hiss(b, i * 0.05f, 0.08f, 0.2f, 0.5f, 0.3f, 0.01f, 10); Bell(b, 0.3f, 0.2f, Midi(81), 0.3f); });
            _clips[Snd.Whoosh] = Clip("whoosh", 0.35f, b => Hiss(b, 0, 0.35f, 0.05f, 0.5f, 0.5f, 0.12f, 1));
            _clips[Snd.Hit] = Clip("hit", 0.22f, b => { Sweep(b, 0, 0.15f, 220, 70, 0.6f, 12); Hiss(b, 0, 0.12f, 0.9f, 0.2f, 0.5f, 0.001f, 18); });
            _clips[Snd.BigHit] = Clip("bighit", 0.45f, b => { Sweep(b, 0, 0.35f, 160, 40, 0.9f, 7); Hiss(b, 0, 0.3f, 0.9f, 0.1f, 0.7f, 0.001f, 9); });
            _clips[Snd.Slash] = Clip("slash", 0.25f, b => { Hiss(b, 0, 0.2f, 0.2f, 0.9f, 0.45f, 0.03f, 6); Bell(b, 0.05f, 0.15f, 2400, 0.08f, 1.4f, 1, 20); });
            _clips[Snd.Shoot] = Clip("shoot", 0.25f, b => { Sweep(b, 0, 0.12f, 700, 300, 0.25f, 15); Hiss(b, 0, 0.2f, 0.4f, 0.1f, 0.3f, 0.005f, 10); });
            _clips[Snd.Magic] = Clip("magic", 0.6f, b => { for (int i = 0; i < 5; i++) Bell(b, i * 0.05f, 0.35f, Midi(84 + i * 3), 0.2f, 3.5f, 2, 8); }, 0.3f);
            _clips[Snd.Fire] = Clip("fire", 0.6f, b => { Hiss(b, 0, 0.55f, 0.08f, 0.3f, 0.7f, 0.02f, 3); Sweep(b, 0, 0.4f, 120, 60, 0.4f, 4); });
            _clips[Snd.Ice] = Clip("ice", 0.7f, b => { for (int i = 0; i < 6; i++) Bell(b, i * 0.04f, 0.4f, Midi(96 - i * 2), 0.2f, 4.1f, 1.5f, 8); Hiss(b, 0, 0.3f, 0.9f, 0.9f, 0.12f, 0.005f, 8); }, 0.25f);
            _clips[Snd.Heal] = Clip("heal", 0.8f, b => { float[] n = { 72, 76, 79, 84 }; for (int i = 0; i < 4; i++) Bell(b, i * 0.08f, 0.5f, Midi(n[i]), 0.3f, 1, 0.8f, 5); }, 0.3f);
            _clips[Snd.Shield] = Clip("shield", 0.6f, b => { Bell(b, 0, 0.6f, 520, 0.45f, 1.41f, 3, 4); Sweep(b, 0, 0.3f, 200, 400, 0.2f, 4); }, 0.2f);
            _clips[Snd.Death] = Clip("death", 0.8f, b => { Sweep(b, 0, 0.7f, 400, 80, 0.4f, 3); Hiss(b, 0, 0.6f, 0.4f, 0.05f, 0.35f, 0.01f, 3); });
            _clips[Snd.Summon] = Clip("summon", 0.8f, b => { Sweep(b, 0, 0.6f, 80, 200, 0.5f, 2, 0.1f); Bell(b, 0.2f, 0.5f, Midi(62), 0.3f, 1.5f, 4, 4); }, 0.3f);
            _clips[Snd.Explosion] = Clip("explosion", 1.0f, b => { Sweep(b, 0, 0.8f, 120, 30, 1f, 3); Hiss(b, 0, 0.9f, 0.7f, 0.05f, 0.9f, 0.002f, 3); });
            _clips[Snd.Stomp] = Clip("stomp", 0.6f, b => { Sweep(b, 0, 0.5f, 90, 30, 1f, 5); Hiss(b, 0, 0.3f, 0.3f, 0.05f, 0.5f, 0.002f, 6); });
            _clips[Snd.Spell] = Clip("spell", 1.0f, b => { Hiss(b, 0, 0.6f, 0.05f, 0.6f, 0.3f, 0.3f, 1); float[] n = { 69, 76, 81, 88 }; for (int i = 0; i < 4; i++) Bell(b, 0.3f + i * 0.05f, 0.5f, Midi(n[i]), 0.25f, 2, 2, 5); }, 0.35f);
            _clips[Snd.Coin] = Clip("coin", 0.4f, b => { Bell(b, 0, 0.1f, Midi(83), 0.35f, 2, 1.2f, 15); Bell(b, 0.07f, 0.3f, Midi(88), 0.35f, 2, 1.2f, 8); });
            _clips[Snd.Victory] = Clip("victory", 2.2f, b =>
            {
                float[] n = { 72, 76, 79, 84, 79, 84, 88 };
                float[] t = { 0, 0.12f, 0.24f, 0.36f, 0.6f, 0.72f, 0.84f };
                for (int i = 0; i < n.Length; i++) { Bell(b, t[i], 0.9f, Midi(n[i]), 0.35f, 2, 1.5f, 3); Bell(b, t[i], 0.9f, Midi(n[i] - 12), 0.25f, 1, 1, 3); }
                Sweep(b, 0.84f, 1.2f, Midi(48), Midi(48), 0.3f, 1.5f);
            }, 0.3f);
            _clips[Snd.Defeat] = Clip("defeat", 2.0f, b =>
            {
                float[] n = { 67, 65, 63, 60 };
                for (int i = 0; i < 4; i++) Bell(b, i * 0.32f, 0.9f, Midi(n[i]), 0.35f, 1, 1.2f, 2.5f);
                Sweep(b, 0.96f, 1f, Midi(36), Midi(35), 0.35f, 1.5f);
            }, 0.25f);
            _clips[Snd.RoundWin] = Clip("roundwin", 1.0f, b => { float[] n = { 76, 79, 84 }; for (int i = 0; i < 3; i++) Bell(b, i * 0.1f, 0.6f, Midi(n[i]), 0.35f, 2, 1.5f, 4); }, 0.3f);
            _clips[Snd.RoundLose] = Clip("roundlose", 1.0f, b => { float[] n = { 72, 68, 65 }; for (int i = 0; i < 3; i++) Bell(b, i * 0.14f, 0.6f, Midi(n[i]), 0.35f, 1, 1, 4); }, 0.25f);
            _clips[Snd.HeartLoss] = Clip("heartloss", 0.7f, b => { Sweep(b, 0, 0.5f, 600, 150, 0.4f, 3); Bell(b, 0, 0.4f, Midi(64), 0.25f, 1.5f, 3, 6); Hiss(b, 0.05f, 0.4f, 0.6f, 0.2f, 0.25f, 0.01f, 5); });
            _clips[Snd.Fury] = Clip("fury", 1.2f, b => { Sweep(b, 0, 1.1f, 55, 50, 0.6f, 1, 0.05f); Sweep(b, 0, 1.1f, 82, 75, 0.4f, 1, 0.05f); Hiss(b, 0, 1f, 0.05f, 0.4f, 0.3f, 0.4f, 1); });
            _clips[Snd.Tick] = Clip("tick", 0.08f, b => Bell(b, 0, 0.08f, 2200, 0.2f, 1, 0.5f, 50));
            _clips[Snd.Drop] = Clip("drop", 0.4f, b => { Sweep(b, 0, 0.3f, 140, 50, 0.7f, 8); Hiss(b, 0, 0.2f, 0.3f, 0.05f, 0.35f, 0.002f, 10); });
            _clips[Snd.Sparkle] = Clip("sparkle", 0.8f, b => { for (int i = 0; i < 8; i++) Bell(b, i * 0.05f, 0.3f, Midi(88 + (i * 5) % 12), 0.15f, 3, 1, 10); }, 0.3f);
            _clips[Snd.Burn] = Clip("burn", 0.3f, b => Hiss(b, 0, 0.3f, 0.1f, 0.3f, 0.3f, 0.01f, 6));

            _songs["menu"] = Song("menu", 84, new[] { 57, 53, 60, 55 }, 0);
            _songs["draft"] = Song("draft", 100, new[] { 50, 46, 53, 48 }, 1);
            _songs["battle"] = Song("battle", 128, new[] { 57, 53, 55, 52 }, 2);
        }

        /// <summary>Bucle de 8 compases: pad suave, bajo, arpegio de campanas y (en batalla) percusión.</summary>
        AudioClip Song(string name, int bpm, int[] roots, int energy)
        {
            float step = 60f / bpm / 4f;
            int steps = 8 * 16;
            float dur = steps * step;
            return Clip(name, dur, b =>
            {
                for (int bar = 0; bar < 8; bar++)
                {
                    int root = roots[bar % 4];
                    bool minor = bar % 4 == 0 || bar % 4 == 3;
                    int third = minor ? 3 : 4;
                    float t0 = bar * 16 * step;
                    // pad: tres notas sostenidas con ataque lento
                    foreach (int iv in new[] { 0, third, 7 })
                        Pad(b, t0, 16 * step, Midi(root + iv), energy == 2 ? 0.05f : 0.08f);
                    for (int s = 0; s < 16; s++)
                    {
                        float t = t0 + s * step;
                        if (energy >= 1 ? s % 4 == 0 : s % 8 == 0)
                            Sweep(b, t, step * (energy >= 1 ? 3.5f : 7f), Midi(root - 24), Midi(root - 24), energy == 2 ? 0.32f : 0.24f, 1.5f, 0.01f);
                        int[] chord = { root, root + third, root + 7, root + 12 };
                        bool arp = energy == 2 ? s % 2 == 0 : energy == 1 ? s % 2 == 0 : s % 4 == 0;
                        if (arp)
                        {
                            int note = chord[(s / (energy == 2 ? 2 : 4) + bar) % 4] + 12;
                            Bell(b, t, step * 4, Midi(note), energy == 2 ? 0.09f : 0.11f, 2, 1.2f, 5);
                        }
                        if (bar >= 4 && s % 4 == 2 && (s + bar) % 3 != 0)
                            Bell(b, t, step * 6, Midi(chord[(s / 4 + bar) % 3] + 24), 0.07f, 3, 1.5f, 3);
                        if (energy == 2)
                        {
                            if (s % 4 == 0) Sweep(b, t, 0.18f, 130, 45, 0.6f, 14);
                            if (s % 8 == 4) Hiss(b, t, 0.16f, 0.5f, 0.3f, 0.35f, 0.001f, 14);
                            if (s % 2 == 1) Hiss(b, t, 0.04f, 0.95f, 0.95f, 0.08f, 0.001f, 40);
                        }
                        else if (energy == 1 && s % 8 == 4) Hiss(b, t, 0.05f, 0.95f, 0.9f, 0.06f, 0.001f, 30);
                    }
                }
            }, 0.18f);
        }

        void Pad(float[] b, float start, float dur, float f, float vol)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float p1 = 0, p2 = 0, y = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                p1 += f * 1.003f / Rate;
                p2 += f * 0.997f / Rate;
                float saw = (p1 - Mathf.Floor(p1)) * 2 - 1 + (p2 - Mathf.Floor(p2)) * 2 - 1;
                y += 0.06f * (saw - y);
                float env = Mathf.Min(1, t / 0.4f) * Mathf.Min(1, (dur - t) / 0.4f);
                b[s0 + i] += y * env * vol;
            }
        }
    }
}
