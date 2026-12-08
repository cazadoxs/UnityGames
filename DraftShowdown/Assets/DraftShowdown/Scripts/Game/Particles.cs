using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Cómo se comporta una tanda de partículas. Ángulos en grados: 0 derecha, 90 arriba.</summary>
    public struct PStyle
    {
        public Color A, B;
        public float Speed0, Speed1;
        public float Angle0, Angle1;
        public float Gravity;   // píxeles/s², positivo hacia abajo
        public float Drag;      // 0..1 por segundo
        public float Life0, Life1;
        public float Size0, Size1;
        public float Spread;    // radio de aparición
        public int Order;
        public bool Glow;       // usa el brillo redondo en lugar del píxel
        public Sprite Sprite;   // sprite propio (p. ej. una nota musical)
        public bool Flicker;

        public PStyle With(Color a, Color b) { var s = this; s.A = a; s.B = b; return s; }
        public PStyle Faster(float speedMul) { var s = this; s.Speed0 *= speedMul; s.Speed1 *= speedMul; return s; }
        public PStyle Angles(float a0, float a1) { var s = this; s.Angle0 = a0; s.Angle1 = a1; return s; }
    }

    /// <summary>Partículas pixel: un pool de SpriteRenderers que se mueven en píxeles enteros.</summary>
    public sealed class Particles
    {
        sealed class P
        {
            public SpriteRenderer Sr;
            public Vector2 Pos, Vel;
            public float Life, Max, Gravity, Drag, S0, S1;
            public Color A, B;
            public bool Glow, Flicker, Custom;
        }

        const int Max = 700;
        readonly Transform _root;
        readonly List<P> _live = new List<P>();
        readonly Stack<P> _free = new Stack<P>();

        public Particles(Transform parent) { _root = Gfx.Group(parent, "Particles"); }

        public int Count => _live.Count;

        public void Clear()
        {
            foreach (var p in _live) { p.Sr.gameObject.SetActive(false); _free.Push(p); }
            _live.Clear();
        }

        public void Emit(Vector2 px, Vector2 vel, in PStyle s)
        {
            if (_live.Count >= Max) return;
            var p = _free.Count > 0 ? _free.Pop() : New();
            p.Sr.gameObject.SetActive(true);
            p.Custom = s.Sprite != null;
            p.Sr.sprite = s.Sprite != null ? s.Sprite : s.Glow ? Art.GlowSmall : Art.Pixel;
            p.Sr.sortingOrder = s.Order == 0 ? 95 : s.Order;
            p.Pos = px;
            p.Vel = vel;
            p.Max = p.Life = Random.Range(s.Life0, Mathf.Max(s.Life0, s.Life1));
            p.Gravity = s.Gravity;
            p.Drag = s.Drag;
            p.S0 = s.Size0 <= 0 ? 1 : s.Size0;
            p.S1 = s.Size1 <= 0 ? p.S0 : s.Size1;
            p.A = s.A;
            p.B = s.B.a == 0 && s.B.r == 0 && s.B.g == 0 && s.B.b == 0 ? new Color(s.A.r, s.A.g, s.A.b, 0) : s.B;
            p.Glow = s.Glow;
            p.Flicker = s.Flicker;
            _live.Add(p);
            Apply(p);
        }

        public void Burst(Vector2 px, int n, in PStyle s)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = Random.Range(s.Angle0, s.Angle1) * Mathf.Deg2Rad;
                float sp = Random.Range(s.Speed0, s.Speed1);
                var off = s.Spread > 0 ? Random.insideUnitCircle * s.Spread : Vector2.zero;
                Emit(px + off, new Vector2(Mathf.Cos(ang), -Mathf.Sin(ang)) * sp, s);
            }
        }

        /// <summary>Anillo de partículas que sale hacia fuera (onda expansiva).</summary>
        public void Ring(Vector2 px, int n, float radius, in PStyle s)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f);
                Emit(px + dir * radius, dir * Random.Range(s.Speed0, s.Speed1), s);
            }
        }

        P New()
        {
            var go = new GameObject("p");
            go.transform.SetParent(_root, false);
            return new P { Sr = go.AddComponent<SpriteRenderer>() };
        }

        public void Update(float dt)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Life -= dt;
                if (p.Life <= 0 || p.Sr == null)
                {
                    if (p.Sr != null) { p.Sr.gameObject.SetActive(false); _free.Push(p); }
                    _live.RemoveAt(i);
                    continue;
                }
                p.Vel.y += p.Gravity * dt;
                p.Vel *= Mathf.Clamp01(1f - p.Drag * dt);
                p.Pos += p.Vel * dt;
                Apply(p);
            }
        }

        void Apply(P p)
        {
            float k = 1f - p.Life / p.Max;
            var c = Color.Lerp(p.A, p.B, k);
            if (p.Flicker && Random.value < 0.25f) c.a *= 0.3f;
            p.Sr.color = c;
            float size = Mathf.Max(1, Mathf.Round(Mathf.Lerp(p.S0, p.S1, k)));
            var t = p.Sr.transform;
            if (p.Glow || p.Custom)
            {
                float sc = p.Glow ? size / 16f : 1f;
                t.localScale = new Vector3(sc, sc, 1);
                t.position = V.Point(Mathf.Round(p.Pos.x), Mathf.Round(p.Pos.y));
            }
            else
            {
                t.localScale = new Vector3(size, size, 1);
                t.position = V.World(Mathf.Round(p.Pos.x - size / 2f), Mathf.Round(p.Pos.y - size / 2f), size);
            }
        }
    }

    /// <summary>Estilos de partículas listos para usar.</summary>
    public static class PS
    {
        public static PStyle Sparks => new PStyle
        {
            A = V.White, B = new Color(1f, 0.75f, 0.2f, 0), Speed0 = 50, Speed1 = 130, Angle0 = 0, Angle1 = 360,
            Gravity = 160, Drag = 2.5f, Life0 = 0.15f, Life1 = 0.4f, Size0 = 1, Order = 96,
        };

        public static PStyle Embers => new PStyle
        {
            A = V.Gold, B = new Color(0.9f, 0.25f, 0.15f, 0), Speed0 = 8, Speed1 = 28, Angle0 = 70, Angle1 = 110,
            Gravity = -18, Drag = 0.5f, Life0 = 0.5f, Life1 = 1.2f, Size0 = 1, Order = 96, Flicker = true, Spread = 4,
        };

        public static PStyle Fire => new PStyle
        {
            A = new Color(1f, 0.95f, 0.6f), B = new Color(0.85f, 0.2f, 0.1f, 0), Speed0 = 20, Speed1 = 90, Angle0 = 0, Angle1 = 360,
            Gravity = -40, Drag = 3f, Life0 = 0.25f, Life1 = 0.6f, Size0 = 3, Size1 = 1, Order = 96, Spread = 3,
        };

        public static PStyle Smoke => new PStyle
        {
            A = new Color(0.45f, 0.42f, 0.5f, 0.8f), B = new Color(0.2f, 0.18f, 0.25f, 0), Speed0 = 5, Speed1 = 25, Angle0 = 60, Angle1 = 120,
            Gravity = -10, Drag = 1.5f, Life0 = 0.6f, Life1 = 1.2f, Size0 = 2, Size1 = 4, Order = 94, Spread = 5,
        };

        public static PStyle Dust => new PStyle
        {
            A = new Color(0.78f, 0.72f, 0.6f, 0.9f), B = new Color(0.6f, 0.55f, 0.45f, 0), Speed0 = 15, Speed1 = 45, Angle0 = 0, Angle1 = 180,
            Gravity = 20, Drag = 4f, Life0 = 0.3f, Life1 = 0.55f, Size0 = 2, Size1 = 1, Order = 29, Spread = 4,
        };

        public static PStyle Debris => new PStyle
        {
            A = V.C(138, 132, 128), B = V.C(86, 82, 86), Speed0 = 60, Speed1 = 140, Angle0 = 30, Angle1 = 150,
            Gravity = 400, Drag = 0.5f, Life0 = 0.4f, Life1 = 0.7f, Size0 = 2, Order = 96, Spread = 3,
        };

        public static PStyle Magic(Color c) => new PStyle
        {
            A = Color.white, B = new Color(c.r, c.g, c.b, 0), Speed0 = 10, Speed1 = 40, Angle0 = 0, Angle1 = 360,
            Gravity = -25, Drag = 1.5f, Life0 = 0.5f, Life1 = 1f, Size0 = 1, Order = 97, Spread = 6, Flicker = true,
        };

        public static PStyle Motes(Color c) => new PStyle
        {
            A = c, B = new Color(c.r, c.g, c.b, 0), Speed0 = 10, Speed1 = 30, Angle0 = 80, Angle1 = 100,
            Gravity = -30, Drag = 0.5f, Life0 = 0.5f, Life1 = 1f, Size0 = 1, Order = 97, Spread = 6,
        };

        public static PStyle Ice => new PStyle
        {
            A = Color.white, B = new Color(0.4f, 0.7f, 1f, 0), Speed0 = 40, Speed1 = 110, Angle0 = 0, Angle1 = 360,
            Gravity = 120, Drag = 2f, Life0 = 0.3f, Life1 = 0.6f, Size0 = 2, Size1 = 1, Order = 96,
        };

        public static PStyle Shards(Color a, Color b) => new PStyle
        {
            A = a, B = new Color(b.r, b.g, b.b, 0), Speed0 = 50, Speed1 = 150, Angle0 = 20, Angle1 = 160,
            Gravity = 380, Drag = 0.6f, Life0 = 0.4f, Life1 = 0.8f, Size0 = 2, Size1 = 1, Order = 96, Spread = 4,
        };

        public static PStyle Soul => new PStyle
        {
            A = new Color(1, 1, 1, 0.9f), B = new Color(0.6f, 0.8f, 1f, 0), Speed0 = 18, Speed1 = 24, Angle0 = 88, Angle1 = 92,
            Gravity = -10, Drag = 0.2f, Life0 = 1.1f, Life1 = 1.3f, Size0 = 10, Size1 = 4, Order = 98, Glow = true,
        };

        public static PStyle Flare(Color c, float size, float life) => new PStyle
        {
            A = c, B = new Color(c.r, c.g, c.b, 0), Speed0 = 0, Speed1 = 0, Life0 = life, Life1 = life,
            Size0 = size, Size1 = size * 1.4f, Order = 93, Glow = true,
        };

        public static PStyle Confetti => new PStyle
        {
            A = V.Gold, B = V.Gold, Speed0 = 30, Speed1 = 90, Angle0 = 250, Angle1 = 290,
            Gravity = 40, Drag = 1.2f, Life0 = 2.5f, Life1 = 4f, Size0 = 2, Order = 400, Spread = 160, Flicker = true,
        };

        public static PStyle Firefly => new PStyle
        {
            A = new Color(0.95f, 1f, 0.6f, 0.9f), B = new Color(0.6f, 1f, 0.4f, 0), Speed0 = 3, Speed1 = 9, Angle0 = 0, Angle1 = 360,
            Gravity = -2, Drag = 0, Life0 = 2f, Life1 = 4f, Size0 = 1, Order = 92, Flicker = true,
        };

        public static readonly Color[] ConfettiColors =
        {
            V.Gold, V.Red, V.Blue, V.Green, V.C(210, 84, 160), V.White, V.Orange,
        };
    }

    /// <summary>Efectos compuestos que se reutilizan en todas las pantallas.</summary>
    public static class Vfx
    {
        static GameRoot G => GameRoot.Instance;

        public static IEnumerator Fx32(Transform parent, int row, Vector2 px, float frameTime = 0.05f, int order = 88, float scale = 1, Color? tint = null)
        {
            var sr = Gfx.Sprite(parent, Art.Fx32(row, 0), 0, 0, order, "fx32", scale);
            sr.transform.position = V.Point(px.x, px.y);
            if (tint.HasValue) sr.color = tint.Value;
            for (int f = 0; f < 6; f++)
            {
                if (sr == null) yield break;
                sr.sprite = Art.Fx32(row, f);
                yield return new WaitForSeconds(frameTime);
            }
            if (sr != null) Object.Destroy(sr.gameObject);
        }

        /// <summary>Copia fantasma de un sprite que se desvanece (estelas de carga y saltos).</summary>
        public static IEnumerator Afterimage(Transform parent, Sprite s, Vector2 px, bool flip, Color c, float time = 0.3f, int order = 28)
        {
            var sr = Gfx.Sprite(parent, s, 0, 0, order, "ghost");
            sr.transform.position = V.Point(px.x, px.y);
            sr.flipX = flip;
            float e = 0;
            while (e < time && sr != null)
            {
                e += Time.deltaTime;
                sr.color = new Color(c.r, c.g, c.b, c.a * (1 - e / time));
                yield return null;
            }
            if (sr != null) Object.Destroy(sr.gameObject);
        }

        /// <summary>Mancha en el suelo que se apaga poco a poco (quemaduras, escarcha).</summary>
        public static IEnumerator Decal(Transform parent, Vector2 px, Color c, float time, int order = 6)
        {
            var sr = Gfx.Sprite(parent, Art.GlowSmall, 0, 0, order, "decal");
            sr.transform.position = V.Point(px.x, px.y);
            sr.transform.localScale = new Vector3(1.25f, 0.75f, 1);
            float e = 0;
            while (e < time && sr != null)
            {
                e += Time.deltaTime;
                sr.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(1.5f * (1 - e / time)));
                yield return null;
            }
            if (sr != null) Object.Destroy(sr.gameObject);
        }

        /// <summary>Texto que salta con un pequeño arco (números de daño).</summary>
        public static IEnumerator PopText(Transform parent, string text, Color c, Vector2 px, int scale = 1, float time = 0.9f, float drift = 0)
        {
            var t = new PixelText(parent, px.x, px.y, text, c, Align.Center, 170 + scale, scale);
            float e = 0;
            while (e < time)
            {
                e += Time.deltaTime;
                float k = e / time;
                // salto: sube rápido, baja un poco, y se queda
                float h = k < 0.25f ? Mathf.Sin(k / 0.25f * Mathf.PI * 0.5f) * 14 : 14 - Mathf.Min(4, (k - 0.25f) * 20);
                t.SetPos(Mathf.Round(px.x + drift * k), Mathf.Round(px.y - h));
                if (k > 0.75f) t.SetActive(((int)(e * 20)) % 2 == 0);
                yield return null;
            }
            Object.Destroy(t.Root.gameObject);
        }

        /// <summary>Destello de brillo que crece y se apaga.</summary>
        public static void Flare(Vector2 px, Color c, float size = 24, float life = 0.25f) =>
            G.Fx.Emit(px, Vector2.zero, PS.Flare(c, size, life));
    }
}
