using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Botón 9-slice con texto, que crece al pasar el ratón y se hunde al pulsar.</summary>
    public sealed class Button
    {
        public readonly Transform Root;
        readonly SpriteRenderer _bg;
        readonly Txt _label;
        readonly string _color;
        SpriteRenderer _icon;
        public float W, H;
        public bool Enabled = true;
        public bool Hover { get; private set; }
        float _scale = 1, _press;
        bool _wasHover;
        public K? Hotkey;

        public Button(Transform parent, string text, float x, float y, float w, float h, string color = "verde", int order = 1000, float textSize = 40)
        {
            Root = Gfx.Group(parent, "btn");
            Root.position = D.P(x, y);
            W = w; H = h;
            _color = color;
            var sh = Gfx.Sized(Root, Art.Get("ui_sombra"), 0, h * 0.42f, w * 1.05f, 40, order - 1, true, "sombra");
            sh.color = new Color(0, 0, 0, 0.55f);
            _bg = Gfx.Nine(Root, Art.Button(color), 0, 0, w, h, order, true, "fondo");
            _label = new Txt(Root, text, 0, -4, textSize, Color.white, Align.Center, order + 2, true, w - 40, true);
        }

        public void SetText(string s) => _label.Set(s);

        public void SetIcon(Sprite s, float size = 54)
        {
            if (_icon == null) _icon = Gfx.Spr(Root, s, 0, 0, _bg.sortingOrder + 2, 1, "icono", true);
            _icon.sprite = s;
            Gfx.SetSize(_icon, size, size);
            float tw = _label.Width;
            _icon.transform.localPosition = D.L(-(tw + size + 10) / 2 + size / 2, -4);
            _label.SetLocal(size / 2 + 5, -4);
        }

        public void SetPos(float x, float y) => Root.position = D.P(x, y);
        public void SetActive(bool on) => Root.gameObject.SetActive(on);
        public bool Active => Root.gameObject.activeSelf;

        /// <summary>Actualiza el botón y devuelve true si se ha pulsado este frame.</summary>
        public bool Tick(GameRoot g, float dt)
        {
            if (!Root.gameObject.activeInHierarchy) return false;
            var c = Gfx.Pos(Root);
            float sc = Root.lossyScale.x;
            var m = g.Mouse;
            Hover = Enabled && !g.Transitioning && Mathf.Abs(m.x - c.x) < W * sc / 2 && Mathf.Abs(m.y - c.y) < H * sc / 2;
            if (Hover && !_wasHover) g.Sfx.Play(Snd.Hover, 0.5f);
            _wasHover = Hover;
            _bg.sprite = Art.Button(Enabled ? _color : "gris");
            _label.SetAlpha(Enabled ? 1 : 0.6f);
            bool clicked = (Hover && g.Click) || (Enabled && Hotkey.HasValue && InputX.Down(Hotkey.Value) && !g.Transitioning);
            if (clicked)
            {
                g.ConsumeClick();
                _press = 0.12f;
                g.Sfx.Play(Snd.Click);
            }
            _press -= dt;
            float target = _press > 0 ? 0.93f : Hover ? 1.06f : 1f;
            _scale = Mathf.Lerp(_scale, target, 1 - Mathf.Exp(-dt * 18));
            Root.localScale = new Vector3(_scale, _scale, 1);
            return clicked;
        }
    }

    /// <summary>Una carta dibujada: cuerpo de facción, marco de rareza, ilustración, nombre, estrellas, stats y texto.</summary>
    public sealed class CardView
    {
        public const float W = 300, H = 420;
        public readonly Transform Root;
        readonly Transform _front, _back;
        readonly SpriteRenderer _glow;
        public CardId Id { get; private set; }
        public int Stars { get; private set; }
        readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        readonly Txt _hp, _atk, _name;
        bool _faceUp = true;
        int _order;

        public CardView(Transform parent, CardId id, int stars, float x, float y, int order = 500, bool details = true)
        {
            Id = id;
            Stars = stars;
            _order = order;
            var d = Cards.Get(id);
            Root = Gfx.Group(parent, "carta_" + id);
            Root.position = D.P(x, y);

            _glow = Gfx.Sized(Root, Art.Glow, 0, 0, W * 1.7f, H * 1.5f, order - 2, true, "brillo");
            _glow.sharedMaterial = Art.Additive;
            _glow.color = Color.clear;
            var sh = Gfx.Sized(Root, Art.Get("ui_sombra"), 0, H / 2 - 6, W * 1.1f, 60, order - 1, true, "sombra");
            sh.color = new Color(0, 0, 0, 0.6f);

            _front = Gfx.Group(Root, "frente", 0, 0, true);
            Gfx.Spr(_front, Art.CardBody(d.Faction), 0, 0, order, 1, "cuerpo", true);
            // ilustración en la ventana superior (10..290 x 10..262)
            var art = Gfx.Spr(_front, Art.CardArt(id), 0, -74, order + 1, 1, "arte", true);
            if (d.IsSpell) Gfx.SetSize(art, 276, 248);
            else Gfx.SetSize(art, 240, 240);
            Gfx.Spr(_front, Art.CardBorder(d.Rarity), 0, 0, order + 3, 1, "marco", true);
            var em = Gfx.Sized(_front, Art.Emblem(d.Faction), -112, -172, 64, 64, order + 4, true, "emblema");

            _name = new Txt(_front, d.Name, 0, 84, d.Name.Length > 15 ? 25 : 30, Color.white, Align.Center, order + 5, true, 270, true);
            if (details)
            {
                string desc = d.IsSpell ? d.AbilityDesc : $"{d.Ability}: {d.AbilityDesc}";
                if (!string.IsNullOrEmpty(d.Passive)) desc = d.Passive + " " + (d.ManaMax > 0 ? desc : "");
                var t = new Txt(_front, desc, 0, 148, 17, D.C("efe6ff"), Align.Center, order + 5, false, 262, true);
                t.LineSpacing = 1.05f;
                t.Set(desc);
                if (t.Height > 92) t.SetSize(15);
                new Txt(_front, d.IsSpell ? "HECHIZO" : Cards.RoleName(d.Role).ToUpperInvariant(), 0, 112, 15, D.C("ffe9a0"), Align.Center, order + 5, true, 0, true);
            }

            if (!d.IsSpell)
            {
                var hb = Gfx.Sized(_front, Art.Get("i_corazon"), -118, 14, 62, 62, order + 4, true, "vida");
                _hp = new Txt(_front, "", -118, 14, 24, Color.white, Align.Center, order + 6, true, 0, true);
                var ab = Gfx.Sized(_front, Art.Get("i_espada"), 118, 14, 62, 62, order + 4, true, "ataque");
                _atk = new Txt(_front, "", 118, 14, 24, Color.white, Align.Center, order + 6, true, 0, true);
            }

            _back = Gfx.Group(Root, "dorso", 0, 0, true);
            Gfx.Spr(_back, Art.Get("c_dorso"), 0, 0, order, 1, "dorso", true);
            _back.gameObject.SetActive(false);
            SetStars(stars);
        }

        public void SetStars(int stars)
        {
            Stars = stars;
            foreach (var s in _stars) Object.Destroy(s.gameObject);
            _stars.Clear();
            int n = Cards.MaxStars;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * 44;
                var s = Gfx.Sized(_front, Art.Get(i < stars ? "i_estrella" : "i_estrella_vacia"), x, -196, i < stars ? 50 : 40, i < stars ? 50 : 40, _order + 6, true, "estrella");
                _stars.Add(s);
            }
            var d = Cards.Get(Id);
            if (!d.IsSpell)
            {
                float m = Cards.StarMul[Mathf.Max(1, stars)];
                _hp.Set(Short(d.Hp * m));
                _atk.Set(Short(d.Atk * m));
            }
        }

        public Vector2 StarPos(int i) => Gfx.Pos(_stars[Mathf.Clamp(i, 0, _stars.Count - 1)].transform);

        static string Short(float v) => v >= 1000 ? (v / 1000f).ToString("0.#") + "k" : Mathf.RoundToInt(v).ToString();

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
            float s = Root.lossyScale.y;
            return Mathf.Abs(p.x - c.x) < W * Mathf.Abs(Root.lossyScale.x) / 2 && Mathf.Abs(p.y - c.y) < H * s / 2;
        }

        public void Scale(float s) => Root.localScale = new Vector3(s, s, 1);

        /// <summary>Volteo: se estrecha, cambia de cara y se ensancha.</summary>
        public IEnumerator Flip(float time, float scale = 1)
        {
            float e = 0;
            bool swapped = false;
            while (e < time)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / time);
                float sx = Mathf.Abs(Mathf.Cos(k * Mathf.PI));
                if (!swapped && k >= 0.5f) { SetFace(!_faceUp); swapped = true; }
                if (Root == null) yield break;
                Root.localScale = new Vector3(sx * scale, scale * (1 + 0.08f * Mathf.Sin(k * Mathf.PI)), 1);
                yield return null;
            }
            if (!swapped) SetFace(!_faceUp);
            if (Root != null) Root.localScale = new Vector3(scale, scale, 1);
        }

        public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); }
    }

    /// <summary>Fila de corazones (vidas).</summary>
    public sealed class Hearts
    {
        readonly List<SpriteRenderer> _h = new List<SpriteRenderer>();
        readonly float _size;

        public Hearts(Transform parent, float x, float y, int max, float size, int order, bool rightToLeft = false)
        {
            _size = size;
            for (int i = 0; i < max; i++)
            {
                float hx = x + (rightToLeft ? -i : i) * size * 0.92f;
                _h.Add(Gfx.Sized(parent, Art.Get("i_corazon"), hx, y, size, size, order, false, "corazon"));
            }
        }

        public void Set(int lives)
        {
            for (int i = 0; i < _h.Count; i++)
            {
                _h[i].color = i < lives ? Color.white : new Color(0.25f, 0.2f, 0.35f, 0.75f);
                Gfx.SetSize(_h[i], i < lives ? _size : _size * 0.8f, i < lives ? _size : _size * 0.8f);
            }
        }

        public Vector2 Pos(int i) => Gfx.Pos(_h[Mathf.Clamp(i, 0, _h.Count - 1)].transform);

        /// <summary>Un corazón que se rompe: salta, parpadea en blanco y se apaga.</summary>
        public IEnumerator Break(GameRoot g, int i)
        {
            if (i < 0 || i >= _h.Count) yield break;
            var sr = _h[i];
            var p = Gfx.Pos(sr.transform);
            g.Sfx.Play(Snd.HeartLoss);
            g.Fx.Burst(p, 14, Pfx.Sparks.With(D.C("ff8080"), D.C("ff2040", 0)).At(1900));
            g.Fx.Burst(p, 3, Pfx.Glow(D.C("ff5070", 0.8f)).At(1899));
            float e = 0;
            while (e < 0.55f && sr != null)
            {
                e += Time.deltaTime;
                float k = e / 0.55f;
                float s = _size * (1 + 0.5f * Ease.Bump(Mathf.Min(1, k * 2)));
                Gfx.SetSize(sr, s, s);
                sr.color = Color.Lerp(Color.white, new Color(0.25f, 0.2f, 0.35f, 0.75f), k);
                sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(e * 50) * 14 * (1 - k));
                yield return null;
            }
            if (sr != null)
            {
                sr.transform.rotation = Quaternion.identity;
                Gfx.SetSize(sr, _size * 0.8f, _size * 0.8f);
            }
        }
    }

    /// <summary>Cinta con texto que entra con rebote (anuncios de ronda, victoria, furia...).</summary>
    public static class Banner
    {
        /// <summary>Cinta 9-slice de ancho w (alto fijo de 163 px) centrada en (x, y) local.</summary>
        public static Transform Ribbon(Transform parent, string color, float w, float x, float y, int order, float k = 1.7f)
        {
            var g = Gfx.Group(parent, "cinta", x, y, true);
            g.localScale = new Vector3(k, k, 1);
            Gfx.Nine(g, Art.Get("ui_cinta_" + color, 44), 0, 0, w / k, 96, order, true);
            return g;
        }

        public static IEnumerator Show(Transform parent, string text, string color, float y, float hold, float size = 72, string sub = null, int order = 2200)
        {
            var root = Gfx.Group(parent, "cinta", D.W / 2, y);
            var glow = Gfx.Sized(root, Art.Glow, 0, 0, 1400, 360, order - 2, true);
            glow.sharedMaterial = Art.Additive;
            glow.color = color == "roja" ? D.C("ff4040", 0.5f) : color == "oro" ? D.C("ffc040", 0.5f) : D.C("40a0ff", 0.5f);
            Ribbon(root, color, Mathf.Max(760, Txt.Measure(text, size) + 300), 0, 0, order);
            var t = new Txt(root, text, 0, -8, size, Color.white, Align.Center, order + 2, true, 0, true);
            Txt st = null;
            if (sub != null) st = new Txt(root, sub, 0, 120, 34, D.White, Align.Center, order + 2, true, 0, true);
            var fader = new Fader(root);
            float e = 0;
            while (e < 0.4f)
            {
                e += Time.deltaTime;
                float k = Ease.OutBack(e / 0.4f, 2.2f);
                root.localScale = new Vector3(k, Mathf.Lerp(0.2f, 1, k), 1);
                fader.Set(Mathf.Clamp01(e / 0.15f));
                yield return null;
            }
            root.localScale = Vector3.one;
            yield return new WaitForSeconds(hold);
            e = 0;
            while (e < 0.3f)
            {
                e += Time.deltaTime;
                float k = e / 0.3f;
                root.localScale = new Vector3(1 + k * 0.15f, 1 - k * 0.6f, 1);
                fader.Set(1 - k);
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }
    }
}
