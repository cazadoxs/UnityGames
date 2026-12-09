using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Botón 9-slice pixel: se ilumina al pasar el ratón y se hunde 2 píxeles al pulsar.</summary>
    public sealed class Button
    {
        public readonly Transform Root;
        readonly Transform _face;
        readonly SpriteRenderer _bg;
        readonly Txt _label;
        readonly string _color;
        SpriteRenderer _icon;
        public float W, H;
        public bool Enabled = true;
        public bool Hover { get; private set; }
        float _press;
        bool _wasHover;
        public K? Hotkey;

        public Button(Transform parent, string text, float x, float y, float w, float h, string color = "verde", int order = 1000, int textSize = 1)
        {
            Root = Gfx.Group(parent, "btn");
            Root.position = D.P(x, y);
            W = w; H = h;
            _color = color;
            _face = Gfx.Group(Root, "cara", 0, 0, true);
            _bg = Gfx.Nine(_face, Art.Button(color), 0, 0, w, h, order, true, "fondo");
            _label = new Txt(_face, text, 0, -1, textSize, Color.white, Align.Center, order + 2, true, 0, true);
        }

        public void SetText(string s)
        {
            _label.Set(s);
            if (_icon != null) LayoutIcon();
        }

        public void SetIcon(Sprite s)
        {
            if (_icon == null) _icon = Gfx.Spr(_face, s, 0, 0, _bg.sortingOrder + 2, 1, "icono", true);
            _icon.sprite = s;
            LayoutIcon();
        }

        void LayoutIcon()
        {
            float iw = _icon.sprite.rect.width;
            float total = iw + 3 + _label.Width;
            _icon.transform.localPosition = D.L(-total / 2 + iw / 2, -1);
            _label.SetLocal(-total / 2 + iw + 3 + _label.Width / 2, -1);
        }

        public void SetPos(float x, float y) => Root.position = D.P(x, y);
        public void SetActive(bool on) => Root.gameObject.SetActive(on);
        public bool Active => Root.gameObject.activeSelf;

        public bool Tick(GameRoot g, float dt)
        {
            if (!Root.gameObject.activeInHierarchy) return false;
            var c = Gfx.Pos(Root);
            var m = g.Mouse;
            // en el móvil solo se ilumina mientras el dedo lo toca
            Hover = Enabled && !g.Transitioning && (!InputX.Touch || InputX.Pressing) && Mathf.Abs(m.x - c.x) <= W / 2 && Mathf.Abs(m.y - c.y) <= H / 2;
            if (Hover && !_wasHover) g.Sfx.Play(Snd.Hover, 0.5f);
            _wasHover = Hover;
            _bg.sprite = Art.Button(Enabled ? _color : "gris");
            _bg.color = Hover ? new Color(1.15f, 1.15f, 1.15f) : Color.white;
            _label.SetAlpha(Enabled ? 1 : 0.6f);
            bool clicked = (Hover && g.Click) || (Enabled && Hotkey.HasValue && InputX.Down(Hotkey.Value) && !g.Transitioning);
            if (clicked)
            {
                g.ConsumeClick();
                _press = 0.12f;
                g.Sfx.Play(Snd.Click);
            }
            _press -= dt;
            _face.localPosition = D.L(0, _press > 0 ? 2 : Hover ? -1 : 0);
            return clicked;
        }
    }

    /// <summary>
    /// Carta pixel. Grande (76x100): ilustración, nombre, vida y ataque. Pequeña (58x76, para el mazo): ilustración y stats.
    /// </summary>
    public sealed class CardView
    {
        public readonly Transform Root;
        readonly Transform _front, _back;
        readonly SpriteRenderer _glow;
        public CardId Id { get; private set; }
        public int Stars { get; private set; }
        public readonly float W, H;
        readonly bool _big;
        readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        Txt _hp, _atk;
        bool _faceUp = true;
        readonly int _order;

        public CardView(Transform parent, CardId id, int stars, float x, float y, int order = 500, bool big = true)
        {
            Id = id;
            _big = big;
            _order = order;
            W = big ? 76 : 58;
            H = big ? 100 : 76;
            var d = Cards.Get(id);
            Root = Gfx.Group(parent, "carta_" + id);
            Root.position = D.P(x, y);

            _glow = Gfx.Sized(Root, Art.Glow, 0, 0, W * 1.6f, H * 1.4f, order - 2, true, "brillo");
            _glow.sharedMaterial = Art.Additive;
            _glow.color = Color.clear;
            var sh = Gfx.Rect(Root, -W / 2 + 2, -H / 2 + 3, W, H, new Color(0, 0, 0, 0.45f), order - 1, true, "sombra");

            _front = Gfx.Group(Root, "frente", 0, 0, true);
            Gfx.Nine(_front, Art.CardBody(d.Faction), 0, 0, W, H, order, true, "cuerpo");
            // ventana de la ilustración
            float aw = W - 10, ah = big ? 52 : 50, top = -H / 2 + 6;
            Gfx.Rect(_front, -aw / 2 - 1, top - 1, aw + 2, ah + 2, D.Ink, order + 1, true, "marco_arte");
            Gfx.Sized(_front, Art.CardBack(d.Faction), 0, top + ah / 2, aw, ah, order + 2, true, "fondo_arte");
            var art = Gfx.Spr(_front, Art.CardArt(id), 0, top + ah - (d.IsSpell ? 2 : 0), order + 3, 2, "arte", true);
            if (d.Count > 1)
            {
                // las cartas de grupo enseñan a sus compañeros detrás
                for (int k = 0; k < Mathf.Min(2, d.Count - 1); k++)
                {
                    var buddy = Gfx.Spr(_front, Art.CardArt(id), (k == 0 ? -1 : 1) * 15, top + ah - 4, order + 2, 1, "grupo", true);
                    buddy.color = new Color(0.75f, 0.75f, 0.85f);
                }
                new Txt(_front, "x" + d.Count, aw / 2 - 7, top + 6, 1, D.Gold, Align.Center, order + 6, true, 0, true);
            }
            Gfx.Nine(_front, Art.CardBorder(d.Rarity), 0, 0, W, H, order + 4, true, "marco");
            Gfx.Spr(_front, Art.Emblem(d.Faction), -W / 2 + 9, -H / 2 + 9, order + 5, 1, "emblema", true);

            float textY = top + ah + 3;
            if (big)
            {
                var name = new Txt(_front, d.Name, 0, 0, 1, Color.white, Align.Center, order + 6, true, W - 6, true);
                name.SetLocal(0, textY + name.Height / 2 + 1);
            }
            float statY = H / 2 - 9;
            if (d.IsSpell)
                new Txt(_front, d.Ability == "Arma" ? "ARMA" : "HECHIZO", 0, statY, 1, D.C("ffe9a0"), Align.Center, order + 6, true, 0, true);
            else
            {
                Gfx.Spr(_front, Art.Get("i_corazon"), -W / 2 + 8, statY, order + 5, 1, "vida", true);
                _hp = new Txt(_front, "", -W / 2 + 14, statY, 1, Color.white, Align.Left, order + 6, true, 0, true);
                Gfx.Spr(_front, Art.Get("i_espada"), 4, statY, order + 5, 1, "ataque", true);
                _atk = new Txt(_front, "", 10, statY, 1, Color.white, Align.Left, order + 6, true, 0, true);
            }

            _back = Gfx.Group(Root, "dorso", 0, 0, true);
            var back = Gfx.Sized(_back, Art.Get("c_dorso"), 0, 0, W, H, order, true, "dorso");
            _back.gameObject.SetActive(false);
            SetStars(stars);
        }

        public void SetStars(int stars)
        {
            Stars = stars;
            foreach (var s in _stars) Object.Destroy(s.gameObject);
            _stars.Clear();
            for (int i = 0; i < Cards.MaxStars; i++)
            {
                float x = (i - 1) * 11;
                _stars.Add(Gfx.Spr(_front, Art.Get(i < stars ? "i_estrella" : "i_estrella_vacia"), x, -H / 2 + 1, _order + 7, 1, "estrella", true));
            }
            var d = Cards.Get(Id);
            if (!d.IsSpell)
            {
                float m = Cards.StarMul[Mathf.Max(1, stars)];
                _hp.Set(Short(d.Hp * m, _big));
                _atk.Set(Short(d.Atk * m, _big));
            }
        }

        public Vector2 StarPos(int i) => Gfx.Pos(_stars[Mathf.Clamp(i, 0, _stars.Count - 1)].transform);

        static string Short(float v, bool big) =>
            v >= 1000 ? (big ? (v / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : Mathf.RoundToInt(v / 1000f).ToString()) + "K"
            : Mathf.RoundToInt(v).ToString();

        public void SetGlow(Color c) => _glow.color = c;

        public void SetFace(bool up)
        {
            _faceUp = up;
            _front.gameObject.SetActive(up);
            _back.gameObject.SetActive(!up);
        }

        public bool Contains(Vector2 p)
        {
            var c = Gfx.Pos(Root);
            var s = Root.lossyScale;
            return Mathf.Abs(p.x - c.x) <= W * Mathf.Abs(s.x) / 2 && Mathf.Abs(p.y - c.y) <= H * s.y / 2;
        }

        public void Scale(float s) => Root.localScale = new Vector3(s, s, 1);

        /// <summary>Volteo: se estrecha, cambia de cara y se ensancha.</summary>
        public IEnumerator Flip(float time)
        {
            float e = 0;
            bool swapped = false;
            while (e < time)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / time);
                if (!swapped && k >= 0.5f) { SetFace(!_faceUp); swapped = true; }
                if (Root == null) yield break;
                float sx = Mathf.Max(0.05f, Mathf.Abs(Mathf.Cos(k * Mathf.PI)));
                Root.localScale = new Vector3(sx, 1, 1);
                yield return null;
            }
            if (!swapped) SetFace(!_faceUp);
            if (Root != null) Root.localScale = Vector3.one;
        }

        public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); }
    }

    /// <summary>Fila de corazones (vidas).</summary>
    public sealed class Hearts
    {
        readonly List<SpriteRenderer> _h = new List<SpriteRenderer>();

        public Hearts(Transform parent, float x, float y, int max, int order, bool rightToLeft = false, int scale = 1)
        {
            for (int i = 0; i < max; i++)
                _h.Add(Gfx.Spr(parent, Art.Get("i_corazon"), x + (rightToLeft ? -i : i) * 11 * scale, y, order, scale, "corazon"));
        }

        public void Set(int lives)
        {
            for (int i = 0; i < _h.Count; i++)
                _h[i].color = i < lives ? Color.white : new Color(0.2f, 0.16f, 0.3f, 0.9f);
        }

        public IEnumerator Break(GameRoot g, int i)
        {
            if (i < 0 || i >= _h.Count) yield break;
            var sr = _h[i];
            var p = Gfx.Pos(sr.transform);
            g.Sfx.Play(Snd.HeartLoss);
            g.Fx.Burst(p, 14, Pfx.Sparks.With(D.C("ff8080"), D.C("ff2040")).At(1900));
            float e = 0;
            var basePos = sr.transform.position;
            while (e < 0.6f && sr != null)
            {
                e += Time.deltaTime;
                float k = e / 0.6f;
                sr.transform.position = basePos + new Vector3(Mathf.Round(Mathf.Sin(e * 60) * 2 * (1 - k)), Mathf.Round(Ease.Bump(Mathf.Min(1, k * 2)) * 4), 0);
                sr.color = (int)(e * 20) % 2 == 0 ? Color.white : new Color(1, 0.4f, 0.4f);
                yield return null;
            }
            if (sr != null)
            {
                sr.transform.position = basePos;
                sr.color = new Color(0.2f, 0.16f, 0.3f, 0.9f);
            }
        }
    }

    /// <summary>Público de las gradas: dos fotogramas que se alternan; con <see cref="Cheer"/> saltan y aplauden.</summary>
    public sealed class Crowd
    {
        readonly SpriteRenderer _sr;
        float _t, _cheer;

        public Crowd(Transform parent, int order = 2)
        {
            _sr = Gfx.Spr(parent, Art.Get("bg_publico0"), D.W / 2, D.H / 2, order, 1, "publico");
        }

        public void Cheer(float seconds) => _cheer = Mathf.Max(_cheer, seconds);

        public void Tick(float dt)
        {
            _t += dt;
            _cheer -= dt;
            // en reposo, un saltito de vez en cuando; animando, saltan sin parar
            bool up = _cheer > 0 ? (int)(_t * 9) % 2 == 0 : Mathf.Repeat(_t * 0.7f, 1) > 0.85f;
            _sr.sprite = Art.Get(up ? "bg_publico1" : "bg_publico0");
        }
    }

    /// <summary>Cinta con texto que entra de golpe (anuncios de ronda, victoria, furia...).</summary>
    public static class Banner
    {
        public static IEnumerator Show(Transform parent, string text, string color, float y, float hold, int size = 2, string sub = null, int order = 2200)
        {
            var root = Gfx.Group(parent, "cinta", D.W / 2, y);
            float w = Mathf.Max(180, Txt.Measure(text, size) + 30);
            float h = 10 * size + 14 + (sub != null ? 12 : 0);
            Gfx.Rect(root, -D.W / 2 - 10, -h / 2 - 3, D.W + 20, h + 6, new Color(0, 0, 0, 0.45f), order - 3, true);
            Gfx.Nine(root, Art.Button(color), 0, 0, w, h, order, true, "cinta");
            var t = new Txt(root, text, 0, sub != null ? -6 : -1, size, Color.white, Align.Center, order + 2, true, 0, true);
            if (sub != null) new Txt(root, sub, 0, h / 2 - 9, 1, D.White, Align.Center, order + 2, true, 0, true);
            var fader = new Fader(root);
            float e = 0;
            while (e < 0.25f)
            {
                e += Time.deltaTime;
                float k = Ease.OutBack(e / 0.25f, 2f);
                root.position = D.P(Mathf.LerpUnclamped(-D.W / 2, D.W / 2, k), y);
                yield return null;
            }
            root.position = D.P(D.W / 2, y);
            yield return new WaitForSeconds(hold);
            e = 0;
            while (e < 0.2f)
            {
                e += Time.deltaTime;
                float k = e / 0.2f;
                root.position = D.P(Mathf.Lerp(D.W / 2, D.W * 1.5f, Ease.InCubic(k)), y);
                fader.Set(1 - k);
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }

        /// <summary>Letrero gigante que cae sobre la pantalla con golpe y se desvanece creciendo («¡A LUCHAR!», «RONDA 2»).</summary>
        public static IEnumerator Punch(Transform parent, string text, Color color, Color outline, float y, float hold, int size = 4, int order = 2250)
        {
            var root = Gfx.Group(parent, "golpe", D.W / 2, y);
            new Txt(root, text, 0, 0, size, color, Align.Center, order, true, 0, true, outline);
            var fader = new Fader(root);
            float e = 0;
            while (e < 0.2f)
            {
                e += Time.deltaTime;
                float s = Mathf.LerpUnclamped(2.6f, 1, Ease.OutBack(Mathf.Clamp01(e / 0.2f), 1.6f));
                root.localScale = new Vector3(s, s, 1);
                fader.Set(Mathf.Clamp01(e / 0.12f));
                yield return null;
            }
            root.localScale = Vector3.one;
            if (GameRoot.Instance != null) GameRoot.Instance.Shake(0.2f, 3);
            yield return new WaitForSeconds(hold);
            e = 0;
            while (e < 0.25f)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / 0.25f);
                float s = 1 + 0.4f * k;
                root.localScale = new Vector3(s, s, 1);
                fader.Set(1 - k);
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }
    }
}
