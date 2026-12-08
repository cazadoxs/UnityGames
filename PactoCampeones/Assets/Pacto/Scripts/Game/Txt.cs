using System.Collections.Generic;
using UnityEngine;

namespace Pacto.Game
{
    public enum Align { Left, Center, Right }

    /// <summary>
    /// Texto con la fuente pixel propia: un SpriteRenderer por letra y, debajo, su contorno de 1 píxel.
    /// El tamaño es un factor entero (1 = letras de 7 píxeles). La y es el centro vertical del bloque.
    /// </summary>
    public sealed class Txt
    {
        public readonly Transform Root;
        readonly Transform _inner;
        readonly List<SpriteRenderer> _fills = new List<SpriteRenderer>(), _strokes = new List<SpriteRenderer>();
        string _text = "";
        Color _color, _outline;
        float _alpha = 1;
        int _size, _order;
        readonly bool _hasOutline;
        readonly Align _align;
        readonly float _maxWidth;
        System.Func<int, Color> _colorFn;
        static Dictionary<char, int> _index;
        static Sprite[] _fill, _stroke;
        public int LineSpacing = 2;

        public float Width { get; private set; }
        public float Height { get; private set; }
        public string Text => _text;

        public Txt(Transform parent, string text, float x, float y, int size, Color color, Align align = Align.Center,
            int order = 100, bool outline = true, float maxWidth = 0, bool local = false, Color? outlineColor = null)
        {
            Load();
            Root = Gfx.Group(parent, "txt");
            if (local) Root.localPosition = D.L(x, y);
            else Root.position = D.P(x, y);
            _inner = Gfx.Group(Root, "letras");
            _size = Mathf.Max(1, size);
            _color = color;
            _outline = outlineColor ?? D.Ink;
            _hasOutline = outline;
            _align = align;
            _order = order;
            _maxWidth = maxWidth;
            Set(text);
        }

        static void Load()
        {
            if (_index != null) return;
            _index = new Dictionary<char, int>();
            int n = FontData.Chars.Length;
            _fill = new Sprite[n];
            _stroke = new Sprite[n];
            var tf = Art.Tex("fuente");
            for (int i = 0; i < n; i++)
            {
                _index[FontData.Chars[i]] = i;
                int cx = (i % FontData.Cols) * FontData.CellW, cy = (i / FontData.Cols) * FontData.CellH;
                // celda de 7x10: la letra empieza en (1, 1) y el contorno ocupa el borde
                var r = new Rect(cx, tf.height - cy - 10, 7, 10);
                _fill[i] = Art.Cut("fuente", r, new Vector2(0, 1));
                _stroke[i] = Art.Cut("fuente_borde", r, new Vector2(0, 1));
            }
        }

        static int Idx(char c)
        {
            if (_index.TryGetValue(c, out int i)) return i;
            return _index.TryGetValue('?', out i) ? i : 0;
        }

        static string Norm(string s) => (s ?? "").ToUpperInvariant();

        public static float Measure(string s, int size = 1)
        {
            Load();
            s = Norm(s);
            float w = 0;
            foreach (var c in s) w += FontData.Advance[Idx(c)];
            return Mathf.Max(0, w - 1) * Mathf.Max(1, size);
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
            text = Norm(text);
            if (text == _text && (_fills.Count > 0 || text.Length == 0)) return;
            _text = text;
            Rebuild();
        }

        void Rebuild()
        {
            _inner.localScale = new Vector3(_size, _size, 1);
            var lines = Lines();
            int lineH = FontData.GlyphH + LineSpacing;
            int blockH = lines.Count * lineH - LineSpacing;
            int used = 0;
            Width = 0;
            for (int li = 0; li < lines.Count; li++)
            {
                string line = lines[li];
                int lw = 0;
                foreach (var c in line) lw += FontData.Advance[Idx(c)];
                lw = Mathf.Max(0, lw - 1);
                Width = Mathf.Max(Width, lw * _size);
                int x0 = _align == Align.Left ? 0 : _align == Align.Center ? -lw / 2 : -lw;
                int top = -blockH / 2 + li * lineH;
                int pen = x0;
                foreach (var c in line)
                {
                    int i = Idx(c);
                    if (c != ' ')
                    {
                        var p = new Vector3(pen - 1, -(top - 1), 0);
                        var f = Glyph(_fills, used, _fill[i], _order + 1);
                        f.transform.localPosition = p;
                        f.color = Tint(_colorFn != null ? _colorFn(used) : _color);
                        if (_hasOutline)
                        {
                            var s = Glyph(_strokes, used, _stroke[i], _order);
                            s.transform.localPosition = p;
                            s.color = Tint(_outline);
                        }
                        used++;
                    }
                    pen += FontData.Advance[i];
                }
            }
            Height = blockH * _size;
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

        void Recolor()
        {
            int n = 0;
            foreach (var f in _fills) if (f.enabled) { f.color = Tint(_colorFn != null ? _colorFn(n) : _color); n++; }
            foreach (var s in _strokes) if (s.enabled) s.color = Tint(_outline);
        }

        public void SetColor(Color c) { _color = c; _colorFn = null; Recolor(); }
        public void SetOutline(Color c) { _outline = c; Recolor(); }
        public void SetAlpha(float a) { _alpha = a; Recolor(); }
        public void SetSize(int s) { _size = Mathf.Max(1, s); Rebuild(); }
        public void SetOrder(int o) { _order = o; Rebuild(); }
        public void SetGlyphColors(System.Func<int, Color> fn) { _colorFn = fn; Recolor(); }
        public void SetPos(float x, float y) => Root.position = D.P(x, y);
        public void SetLocal(float x, float y) => Root.localPosition = D.L(x, y);
        public void SetActive(bool on) => Root.gameObject.SetActive(on);
        public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); }
    }
}
