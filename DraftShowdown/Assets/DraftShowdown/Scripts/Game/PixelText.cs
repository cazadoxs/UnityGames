using System.Collections.Generic;
using UnityEngine;

namespace DraftShowdown.Game
{
    public enum Align { Left, Center, Right }

    /// <summary>Texto con la fuente pixel propia (un SpriteRenderer por letra, más su sombra).</summary>
    public sealed class PixelText
    {
        public readonly Transform Root;
        readonly List<SpriteRenderer> _glyphs = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _shadows = new List<SpriteRenderer>();
        string _text = "";
        Color _color;
        float _x, _y;
        readonly Align _align;
        readonly int _order, _scale;
        bool _shadow;
        System.Func<int, Color> _colorFn;
        static Dictionary<char, int> _index;

        public const int LineHeight = 9;

        public PixelText(Transform parent, float x, float yTop, string text, Color color,
            Align align = Align.Left, int order = 120, int scale = 1, bool shadow = true)
        {
            Root = Gfx.Group(parent, "text");
            _x = x; _y = yTop; _color = color; _align = align; _order = order; _scale = scale; _shadow = shadow;
            Set(text);
        }

        public string Text => _text;

        static int IndexOf(char c)
        {
            if (_index == null)
            {
                _index = new Dictionary<char, int>();
                for (int i = 0; i < FontData.Chars.Length; i++) _index[FontData.Chars[i]] = i;
            }
            if (_index.TryGetValue(c, out var i2)) return i2;
            return _index.TryGetValue('?', out var q) ? q : 0;
        }

        static string Normalize(string s) => (s ?? "").ToUpperInvariant();

        /// <summary>Ancho en píxeles de la línea más larga.</summary>
        public static int Measure(string s, int scale = 1)
        {
            s = Normalize(s);
            int best = 0, cur = 0;
            foreach (var ch in s)
            {
                if (ch == '\n') { best = Mathf.Max(best, cur); cur = 0; continue; }
                cur += FontData.Advance[IndexOf(ch)] * scale;
            }
            best = Mathf.Max(best, cur);
            return Mathf.Max(0, best - scale);
        }

        public int Width => Measure(_text, _scale);

        public void Set(string text)
        {
            text = Normalize(text);
            if (text == _text && _glyphs.Count > 0) return;
            _text = text;
            Layout();
        }

        public void SetColor(Color c)
        {
            _color = c;
            _colorFn = null;
            foreach (var g in _glyphs) g.color = c;
        }

        public void SetPos(float x, float yTop)
        {
            _x = x; _y = yTop;
            Layout();
        }

        public void SetActive(bool on) => Root.gameObject.SetActive(on);

        public void SetShadow(bool on)
        {
            if (_shadow == on) return;
            _shadow = on;
            if (!on) foreach (var s in _shadows) s.gameObject.SetActive(false);
            else Layout();
        }

        /// <summary>Color por letra (brillos que recorren un título, arcoíris...). null vuelve al color único.</summary>
        public void SetGlyphColors(System.Func<int, Color> fn)
        {
            _colorFn = fn;
            int n = 0;
            foreach (var g in _glyphs)
                if (g.gameObject.activeSelf) g.color = fn != null ? fn(n++) : _color;
        }

        SpriteRenderer Make(List<SpriteRenderer> list, int i, int order)
        {
            while (list.Count <= i)
            {
                var go = new GameObject("g");
                go.transform.SetParent(Root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = order;
                list.Add(sr);
            }
            return list[i];
        }

        void Layout()
        {
            var lines = _text.Split('\n');
            int n = 0;
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                int w = Measure(line, _scale);
                float cx = _align == Align.Left ? _x : _align == Align.Center ? _x - Mathf.Floor(w / 2f) : _x - w;
                float cy = _y + li * LineHeight * _scale;
                foreach (var ch in line)
                {
                    int idx = IndexOf(ch);
                    if (ch != ' ')
                    {
                        var g = Make(_glyphs, n, _order);
                        g.gameObject.SetActive(true);
                        g.sprite = Art.Glyph(idx);
                        g.color = _colorFn != null ? _colorFn(n) : _color;
                        g.transform.localScale = new Vector3(_scale, _scale, 1);
                        g.transform.position = V.World(cx, cy, FontData.GlyphH * _scale);
                        if (_shadow)
                        {
                            var s = Make(_shadows, n, _order - 1);
                            s.gameObject.SetActive(true);
                            s.sprite = g.sprite;
                            s.color = new Color(V.Ink.r, V.Ink.g, V.Ink.b, 0.9f);
                            s.transform.localScale = g.transform.localScale;
                            s.transform.position = V.World(cx + _scale, cy + _scale, FontData.GlyphH * _scale);
                        }
                        n++;
                    }
                    cx += FontData.Advance[idx] * _scale;
                }
            }
            for (int i = n; i < _glyphs.Count; i++) _glyphs[i].gameObject.SetActive(false);
            for (int i = n; i < _shadows.Count; i++) _shadows[i].gameObject.SetActive(false);
        }
    }
}
