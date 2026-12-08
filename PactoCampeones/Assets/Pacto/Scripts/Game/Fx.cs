using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Estilo de una partícula. Ángulos en grados (90 = hacia arriba), velocidades en píxeles por segundo.</summary>
    public struct PS
    {
        public Sprite Sprite;
        public Color A, B;
        public float Speed0, Speed1, Angle0, Angle1, Gravity, Drag, Life0, Life1, Size0, Size1, Spin0, Spin1, Spread;
        public float EndSize;    // multiplicador del tamaño al final de la vida
        public int Order;
        public bool Add;

        public PS With(Color a, Color b) { var s = this; s.A = a; s.B = b; return s; }
        public PS Faster(float k) { var s = this; s.Speed0 *= k; s.Speed1 *= k; return s; }
        public PS Bigger(float k) { var s = this; s.Size0 *= k; s.Size1 *= k; return s; }
        public PS Angles(float a0, float a1) { var s = this; s.Angle0 = a0; s.Angle1 = a1; return s; }
        public PS At(int order) { var s = this; s.Order = order; return s; }
    }

    /// <summary>Sistema de partículas propio con pool de SpriteRenderers.</summary>
    public sealed class Particles
    {
        sealed class P
        {
            public SpriteRenderer Sr;
            public Vector2 Pos, Vel;
            public float Life, Max, Gravity, Drag, Size, EndSize, Spin, Rot;
            public Color A, B;
        }

        const int Max = 1600;
        readonly Transform _root;
        readonly List<P> _live = new List<P>();
        readonly Stack<P> _free = new Stack<P>();
        Material _default;

        public Particles(Transform parent) { _root = Gfx.Group(parent, "Particles"); }
        public int Count => _live.Count;

        public void Clear()
        {
            foreach (var p in _live) { p.Sr.enabled = false; _free.Push(p); }
            _live.Clear();
        }

        public void Emit(Vector2 pos, Vector2 vel, in PS s)
        {
            if (_live.Count >= Max) return;
            P p;
            if (_free.Count > 0) p = _free.Pop();
            else
            {
                var go = new GameObject("p");
                go.transform.SetParent(_root, false);
                p = new P { Sr = go.AddComponent<SpriteRenderer>() };
                _default ??= p.Sr.sharedMaterial;
            }
            p.Sr.enabled = true;
            p.Sr.sprite = s.Sprite != null ? s.Sprite : Art.Glow;
            p.Sr.sortingOrder = s.Order;
            p.Sr.sharedMaterial = s.Add ? Art.Additive : _default;
            p.Pos = pos;
            p.Vel = vel;
            p.Max = p.Life = Random.Range(s.Life0, Mathf.Max(s.Life0, s.Life1));
            p.Gravity = s.Gravity;
            p.Drag = s.Drag;
            p.Size = Random.Range(s.Size0, Mathf.Max(s.Size0, s.Size1));
            p.EndSize = s.EndSize <= 0 ? 1 : s.EndSize;
            p.Spin = Random.Range(s.Spin0, s.Spin1);
            p.Rot = Random.Range(0f, 360f);
            p.A = s.A;
            p.B = s.B;
            _live.Add(p);
            Apply(p, 0);
        }

        public void Burst(Vector2 pos, int n, in PS s)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Random.Range(s.Angle0, s.Angle1) * Mathf.Deg2Rad;
                float sp = Random.Range(s.Speed0, s.Speed1);
                var off = Random.insideUnitCircle * s.Spread;
                Emit(pos + off, new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * sp, s);
            }
        }

        public void Ring(Vector2 pos, int n, float radius, in PS s)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.55f);
                Emit(pos + dir * radius, dir * Random.Range(s.Speed0, s.Speed1), s);
            }
        }

        public void Update(float dt)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    p.Sr.enabled = false;
                    _free.Push(p);
                    _live[i] = _live[_live.Count - 1];
                    _live.RemoveAt(_live.Count - 1);
                    continue;
                }
                p.Vel.y += p.Gravity * dt;
                p.Vel *= Mathf.Max(0, 1 - p.Drag * dt);
                p.Pos += p.Vel * dt;
                p.Rot += p.Spin * dt;
                Apply(p, 1 - p.Life / p.Max);
            }
        }

        static void Apply(P p, float t)
        {
            p.Sr.transform.position = D.P(p.Pos);
            float size = p.Size * Mathf.Lerp(1, p.EndSize, t);
            float sw = p.Sr.sprite.rect.width / p.Sr.sprite.pixelsPerUnit * D.PPU;
            float k = size / sw;
            p.Sr.transform.localScale = new Vector3(k, k, 1);
            p.Sr.transform.rotation = Quaternion.Euler(0, 0, p.Rot);
            var c = Color.Lerp(p.A, p.B, t);
            // aparece rápido y se desvanece al final
            c.a *= Mathf.Clamp01(t * 8) * Mathf.Clamp01((1 - t) * 3);
            p.Sr.color = c;
        }
    }

    /// <summary>Estilos de partículas listos para usar.</summary>
    public static class Pfx
    {
        public static PS Sparks => new PS
        {
            Sprite = Art.Get("fx_chispa"), A = Color.white, B = D.C("ffb040", 0), Speed0 = 250, Speed1 = 700, Angle0 = 0, Angle1 = 360,
            Gravity = 900, Drag = 3, Life0 = 0.2f, Life1 = 0.5f, Size0 = 18, Size1 = 34, EndSize = 0.3f, Order = 900, Add = true,
        };
        public static PS Glow(Color c) => new PS
        {
            Sprite = Art.Glow, A = c, B = new Color(c.r, c.g, c.b, 0), Life0 = 0.25f, Life1 = 0.35f, Size0 = 160, Size1 = 200, EndSize = 1.6f, Order = 880, Add = true,
        };
        public static PS Smoke => new PS
        {
            Sprite = Art.Get("fx_humo0"), A = new Color(0.85f, 0.82f, 0.9f, 0.7f), B = new Color(0.6f, 0.58f, 0.7f, 0), Speed0 = 30, Speed1 = 120,
            Angle0 = 0, Angle1 = 360, Gravity = -60, Drag = 2, Life0 = 0.5f, Life1 = 1.0f, Size0 = 50, Size1 = 90, EndSize = 2f, Spin0 = -60, Spin1 = 60, Order = 860, Spread = 20,
        };
        public static PS Dust => new PS
        {
            Sprite = Art.Get("fx_humo1"), A = new Color(0.92f, 0.86f, 0.7f, 0.75f), B = new Color(0.8f, 0.74f, 0.6f, 0), Speed0 = 80, Speed1 = 220,
            Angle0 = 10, Angle1 = 170, Gravity = 120, Drag = 4, Life0 = 0.35f, Life1 = 0.6f, Size0 = 40, Size1 = 70, EndSize = 1.6f, Order = 150, Spread = 18,
        };
        public static PS Fire => new PS
        {
            Sprite = Art.Glow, A = D.C("fff0a0"), B = D.C("ff3a10", 0), Speed0 = 60, Speed1 = 260, Angle0 = 0, Angle1 = 360,
            Gravity = -300, Drag = 3, Life0 = 0.3f, Life1 = 0.7f, Size0 = 40, Size1 = 80, EndSize = 0.3f, Order = 890, Add = true, Spread = 16,
        };
        public static PS Embers => new PS
        {
            Sprite = Art.Glow, A = D.C("ffd060"), B = D.C("ff4020", 0), Speed0 = 30, Speed1 = 110, Angle0 = 60, Angle1 = 120,
            Gravity = -60, Drag = 0.5f, Life0 = 0.6f, Life1 = 1.4f, Size0 = 10, Size1 = 18, EndSize = 0.5f, Order = 890, Add = true, Spread = 20,
        };
        public static PS Ice => new PS
        {
            Sprite = Art.Get("fx_esquirla"), A = Color.white, B = D.C("80d0ff", 0), Speed0 = 200, Speed1 = 520, Angle0 = 0, Angle1 = 360,
            Gravity = 900, Drag = 1.5f, Life0 = 0.35f, Life1 = 0.7f, Size0 = 30, Size1 = 50, EndSize = 0.6f, Spin0 = -400, Spin1 = 400, Order = 895,
        };
        public static PS Snow => new PS
        {
            Sprite = Art.Get("fx_copo"), A = Color.white, B = D.C("a0e0ff", 0), Speed0 = 20, Speed1 = 80, Angle0 = 200, Angle1 = 340,
            Gravity = 60, Drag = 0.5f, Life0 = 1f, Life1 = 2f, Size0 = 12, Size1 = 26, Spin0 = -90, Spin1 = 90, Order = 895,
        };
        public static PS Magic(Color c) => new PS
        {
            Sprite = Art.Get("fx_chispa"), A = Color.white, B = new Color(c.r, c.g, c.b, 0), Speed0 = 40, Speed1 = 160, Angle0 = 0, Angle1 = 360,
            Gravity = -120, Drag = 1.5f, Life0 = 0.5f, Life1 = 1.0f, Size0 = 14, Size1 = 30, EndSize = 0.2f, Spin0 = -180, Spin1 = 180, Order = 895, Add = true, Spread = 30,
        };
        public static PS Leaves => new PS
        {
            Sprite = Art.Get("fx_hoja"), A = Color.white, B = new Color(1, 1, 1, 0), Speed0 = 60, Speed1 = 200, Angle0 = 20, Angle1 = 160,
            Gravity = 140, Drag = 1.2f, Life0 = 0.8f, Life1 = 1.4f, Size0 = 18, Size1 = 30, Spin0 = -300, Spin1 = 300, Order = 895, Spread = 30,
        };
        public static PS Heal => new PS
        {
            Sprite = Art.Get("fx_cruz"), A = Color.white, B = new Color(1, 1, 1, 0), Speed0 = 40, Speed1 = 100, Angle0 = 80, Angle1 = 100,
            Gravity = -80, Drag = 1, Life0 = 0.6f, Life1 = 1f, Size0 = 18, Size1 = 30, Order = 896, Spread = 30,
        };
        public static PS Shadow => new PS
        {
            Sprite = Art.Get("fx_humo2"), A = D.C("8a50e0", 0.8f), B = D.C("2a1050", 0), Speed0 = 40, Speed1 = 160, Angle0 = 0, Angle1 = 360,
            Gravity = -80, Drag = 2, Life0 = 0.5f, Life1 = 0.9f, Size0 = 40, Size1 = 80, EndSize = 1.8f, Spin0 = -90, Spin1 = 90, Order = 870, Spread = 20,
        };
        public static PS Confetti => new PS
        {
            Sprite = Art.Pixel, A = Color.white, B = Color.white, Speed0 = 300, Speed1 = 800, Angle0 = 60, Angle1 = 120,
            Gravity = 700, Drag = 1.2f, Life0 = 2.5f, Life1 = 4f, Size0 = 10, Size1 = 18, Spin0 = -500, Spin1 = 500, Order = 1500,
        };
        public static PS Firefly => new PS
        {
            Sprite = Art.Glow, A = D.C("fff6a0", 0.9f), B = D.C("b0ff80", 0), Speed0 = 8, Speed1 = 30, Angle0 = 0, Angle1 = 360,
            Gravity = -6, Life0 = 3f, Life1 = 6f, Size0 = 10, Size1 = 22, Order = 40, Add = true,
        };

        public static readonly Color[] ConfettiColors =
        {
            D.Gold, D.Red, D.Blue, D.Green, D.Purple, D.C("ff8ad0"), Color.white, D.Orange,
        };
    }

    /// <summary>Funciones de suavizado.</summary>
    public static class Ease
    {
        public static float OutCubic(float t) { t = Mathf.Clamp01(t); return 1 - Mathf.Pow(1 - t, 3); }
        public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t < 0.5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2; }
        public static float OutBack(float t, float s = 1.70158f) { t = Mathf.Clamp01(t) - 1; return 1 + (s + 1) * t * t * t + s * t * t; }
        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t == 0 || t == 1) return t;
            return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
        }
        public static float Bump(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
    }

    /// <summary>Transparencia de un grupo entero de sprites (recuerda el color original de cada uno).</summary>
    public sealed class Fader
    {
        readonly List<(SpriteRenderer sr, Color c)> _items = new List<(SpriteRenderer, Color)>();
        public Fader(Transform root) { Capture(root); }

        public void Capture(Transform root)
        {
            _items.Clear();
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) _items.Add((sr, sr.color));
        }

        public void Set(float a)
        {
            foreach (var (sr, c) in _items)
                if (sr != null) sr.color = new Color(c.r, c.g, c.b, c.a * a);
        }
    }

    /// <summary>Animaciones cortas reutilizables (corrutinas).</summary>
    public static class Tw
    {
        public static IEnumerator Move(Transform t, Vector2 from, Vector2 to, float time, System.Func<float, float> ease = null)
        {
            ease ??= Ease.OutCubic;
            float e = 0;
            while (e < time && t != null)
            {
                e += Time.deltaTime;
                t.position = D.P(Vector2.LerpUnclamped(from, to, ease(e / time)));
                yield return null;
            }
            if (t != null) t.position = D.P(to);
        }

        public static IEnumerator Scale(Transform t, float from, float to, float time, System.Func<float, float> ease = null)
        {
            ease ??= t => Ease.OutBack(t);
            float e = 0;
            while (e < time && t != null)
            {
                e += Time.deltaTime;
                float s = Mathf.LerpUnclamped(from, to, ease(e / time));
                t.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            if (t != null) t.localScale = new Vector3(to, to, 1);
        }

        public static IEnumerator FadeSprite(SpriteRenderer sr, float from, float to, float time, bool destroy = false)
        {
            float e = 0;
            var c = sr != null ? sr.color : Color.white;
            while (e < time && sr != null)
            {
                e += Time.deltaTime;
                c.a = Mathf.Lerp(from, to, e / time);
                sr.color = c;
                yield return null;
            }
            if (sr != null && destroy) Object.Destroy(sr.gameObject);
        }

        /// <summary>Sprite que crece y se apaga (anillos, círculos mágicos, destellos).</summary>
        public static IEnumerator Pulse(Transform parent, Sprite s, Vector2 at, Color c, float size0, float size1, float time, int order, bool add = true, float spin = 0, float squashY = 1)
        {
            var sr = Gfx.Spr(parent, s, at.x, at.y, order, 1, "pulse");
            if (add) sr.sharedMaterial = Art.Additive;
            float e = 0;
            float sw = s.rect.width / s.pixelsPerUnit * D.PPU;
            while (e < time && sr != null)
            {
                e += Time.deltaTime;
                float k = e / time;
                float size = Mathf.Lerp(size0, size1, Ease.OutCubic(k));
                sr.transform.localScale = new Vector3(size / sw, size / sw * squashY, 1);
                sr.transform.rotation = Quaternion.Euler(0, 0, spin * e);
                var cc = c;
                cc.a *= 1 - k * k;
                sr.color = cc;
                yield return null;
            }
            if (sr != null) Object.Destroy(sr.gameObject);
        }

        /// <summary>Número o texto que salta y se desvanece.</summary>
        public static IEnumerator Pop(Transform parent, string text, Vector2 at, float size, Color c, float time = 0.9f, float drift = 0, int order = 1200)
        {
            var t = new Txt(parent, text, at.x, at.y, size, c, Align.Center, order);
            float e = 0;
            while (e < time)
            {
                e += Time.deltaTime;
                float k = e / time;
                float s = k < 0.15f ? Mathf.Lerp(0.3f, 1.25f, k / 0.15f) : k < 0.3f ? Mathf.Lerp(1.25f, 1f, (k - 0.15f) / 0.15f) : 1f;
                t.Root.localScale = new Vector3(s, s, 1);
                float h = Ease.OutCubic(k) * 70;
                t.SetPos(at.x + drift * k, at.y - h);
                t.SetAlpha(k > 0.7f ? 1 - (k - 0.7f) / 0.3f : 1);
                yield return null;
            }
            t.Destroy();
        }
    }
}
