using System.Collections.Generic;
using UnityEngine;

namespace Pacto.Game
{
    public enum Align { Left, Center, Right }

    /// <summary>
    /// Texto con la fuente generada (relleno y contorno por separado). La posición es el centro vertical del bloque
    /// y, según la alineación, el borde izquierdo, el centro o el borde derecho.
    /// </summary>
    public sealed class Txt
    {
        static Texture2D _fill, _stroke;
        static Sprite[] _fillSpr, _strokeSpr;
        static Dictionary<char, int> _index;

        public readonly Transform Root;
        readonly Transform _inner;
        readonly List<SpriteRenderer> _fills = new List<SpriteRenderer>(), _strokes = new List<SpriteRenderer>();
        string _text = "";
        float _size;
        Color _color, _outline;
        bool _hasOutline;
        Align _align;
        int _order;
        float _maxWidth;
        float _alpha = 1;
        System.Func<int, Color> _colorFn;
        public float LineSpacing = 1.12f;

        public float Width { get; private set; }
        public float Height { get; private set; }
        public string Text => _text;

        public Txt(Transform parent, string text, float x, float y, float size, Color color, Align align = Align.Center,
            int order = 100, bool outline = true, float maxWidth = 0, bool local = false, Color? outlineColor = null)
        {
            Load();
            var go = new GameObject("txt");
            go.transform.SetParent(parent, false);
            Root = go.transform;
            if (local) Root.localPosition = D.L(x, y);
            else Root.position = D.P(x, y);
            var inner = new GameObject("glyphs");
            inner.transform.SetParent(Root, false);
            _inner = inner.transform;
            _size = size;
            _color = color;
            _outline = outlineColor ?? new Color(0.09f, 0.06f, 0.16f, 1);
            _hasOutline = outline;
            _align = align;
            _order = order;
            _maxWidth = maxWidth;
            Set(text);
        }

        static void Load()
        {
            if (_index != null) return;
            _fill = Art.Tex("fuente");
            _stroke = Art.Tex("fuente_borde");
            _index = new Dictionary<char, int>();
            int n = FontData.Chars.Length;
            _fillSpr = new Sprite[n];
            _strokeSpr = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                _index[FontData.Chars[i]] = i;
                float x = G(i, 0), y = G(i, 1), w = G(i, 2), h = G(i, 3);
                if (w <= 0) continue;
                var r = new Rect(x, FontData.AtlasH - y - h, w, h);
                _fillSpr[i] = Sprite.Create(_fill, r, new Vector2(0, 1), D.PPU, 0, SpriteMeshType.FullRect);
                _strokeSpr[i] = Sprite.Create(_stroke, r, new Vector2(0, 1), D.PPU, 0, SpriteMeshType.FullRect);
            }
        }

        static float G(int i, int k) => FontData.Glyphs[i * 7 + k];

        static int Idx(char c)
        {
            if (_index.TryGetValue(c, out int i)) return i;
            return _index.TryGetValue('?', out i) ? i : 0;
        }

        /// <summary>Ancho del texto a un tamaño dado (sin saltos de línea).</summary>
        public static float Measure(string s, float size)
        {
            Load();
            float w = 0;
            foreach (var c in s) w += G(Idx(c), 6);
            return w * size / FontData.Size;
        }

        List<string> Lines()
        {
            var result = new List<string>();
            foreach (var para in _text.Split('\n'))
            {
                if (_maxWidth <= 0) { result.Add(para); continue; }
                var words = para.Split(' ');
                string line = "";
                foreach (var word in words)
                {
                    string test = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Measure(test, _size) > _maxWidth) { result.Add(line); line = word; }
                    else line = test;
                }
                result.Add(line);
            }
            return result;
        }

        public void Set(string text)
        {
            text ??= "";
            _text = text;
            Rebuild();
        }

        void Rebuild()
        {
            float k = _size / FontData.Size;
            _inner.localScale = new Vector3(k, k, 1);
            var lines = Lines();
            float lineH = FontData.Size * LineSpacing;
            float blockH = lines.Count * lineH;
            int used = 0;
            Width = 0;
            for (int li = 0; li < lines.Count; li++)
            {
                string line = lines[li];
                float lw = 0;
                foreach (var c in line) lw += G(Idx(c), 6);
                Width = Mathf.Max(Width, lw * k);
                float x0 = _align == Align.Left ? 0 : _align == Align.Center ? -lw / 2 : -lw;
                // línea base: las mayúsculas (~0.73 del tamaño) quedan centradas en su línea
                float baseline = -blockH / 2 + li * lineH + lineH / 2 + FontData.Size * 0.365f;
                float pen = x0;
                foreach (var c in line)
                {
                    int i = Idx(c);
                    if (G(i, 2) > 0)
                    {
                        var f = Glyph(_fills, used, _fillSpr[i], _order + 1);
                        var s = _hasOutline ? Glyph(_strokes, used, _strokeSpr[i], _order) : null;
                        var p = new Vector3((pen + G(i, 4)) / D.PPU, -(baseline + G(i, 5)) / D.PPU, 0);
                        f.transform.localPosition = p;
                        if (s != null) s.transform.localPosition = p;
                        f.color = Tint(_colorFn != null ? _colorFn(used) : _color);
                        if (s != null) s.color = Tint(_outline);
                        used++;
                    }
                    pen += G(i, 6);
                }
            }
            Height = blockH * k;
            for (int i = used; i < _fills.Count; i++) _fills[i].enabled = false;
            for (int i = _hasOutline ? used : 0; i < _strokes.Count; i++) _strokes[i].enabled = false;
        }

        Color Tint(Color c) { c.a *= _alpha; return c; }

        SpriteRenderer Glyph(List<SpriteRenderer> list, int i, Sprite s, int order)
        {
            SpriteRenderer sr;
            if (i < list.Count) sr = list[i];
            else
            {
                var go = new GameObject("g");
                go.transform.SetParent(_inner, false);
                sr = go.AddComponent<SpriteRenderer>();
                list.Add(sr);
            }
            sr.enabled = true;
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        public void SetColor(Color c) { _color = c; _colorFn = null; Recolor(); }
        public void SetOutline(Color c) { _outline = c; Recolor(); }
        public void SetAlpha(float a) { _alpha = a; Recolor(); }
        public void SetSize(float s) { _size = s; Rebuild(); }
        public void SetOrder(int o) { _order = o; Rebuild(); }
        public void SetGlyphColors(System.Func<int, Color> fn) { _colorFn = fn; Recolor(); }

        void Recolor()
        {
            int n = 0;
            for (int i = 0; i < _fills.Count; i++)
            {
                if (!_fills[i].enabled) continue;
                _fills[i].color = Tint(_colorFn != null ? _colorFn(n) : _color);
                n++;
            }
            foreach (var s in _strokes) if (s.enabled) s.color = Tint(_outline);
        }

        public void SetPos(float x, float y) => Root.position = D.P(x, y);
        public void SetLocal(float x, float y) => Root.localPosition = D.L(x, y);
        public void SetActive(bool on) => Root.gameObject.SetActive(on);
        public void Destroy() => Object.Destroy(Root.gameObject);
    }
}
