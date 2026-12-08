using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Espacio de diseño: 1920x1080 píxeles, origen arriba a la izquierda, 100 píxeles por unidad.</summary>
    public static class D
    {
        public const float W = 1920, H = 1080, PPU = 100;

        /// <summary>Posición del mundo para un punto de diseño.</summary>
        public static Vector3 P(float x, float y) => new Vector3(x / PPU, (H - y) / PPU, 0);
        public static Vector3 P(Vector2 p) => P(p.x, p.y);
        /// <summary>Desplazamiento local (en píxeles de diseño, y hacia abajo).</summary>
        public static Vector3 L(float dx, float dy) => new Vector3(dx / PPU, -dy / PPU, 0);
        public static Vector2 FromWorld(Vector3 w) => new Vector2(w.x * PPU, H - w.y * PPU);

        public static Color C(string hex, float a = 1)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = a;
            return c;
        }

        public static readonly Color White = C("f4f1ff");
        public static readonly Color Ink = C("1c1430");
        public static readonly Color Gold = C("ffd24a");
        public static readonly Color Grey = C("a9a3c4");
        public static readonly Color Blue = C("4a9cff");
        public static readonly Color Red = C("ff5050");
        public static readonly Color Green = C("6ee05a");
        public static readonly Color Cyan = C("62d6ff");
        public static readonly Color Purple = C("b07aff");
        public static readonly Color Orange = C("ff8a2a");

        public static Color TeamColor(Team t) => t == Team.Player ? Blue : Red;

        public static Color FactionColor(Faction f) => f switch
        {
            Faction.Llama => C("ff7a2a"), Faction.Escarcha => C("62c6ff"), Faction.Raiz => C("7fd35a"), _ => C("b07aff"),
        };
    }

    /// <summary>Carga perezosa del arte de Resources/Pacto.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Sprite _pixel;
        static Material _additive;

        public static Texture2D Tex(string name)
        {
            var t = Resources.Load<Texture2D>("Pacto/" + name);
            if (t == null)
            {
                Debug.LogError($"Falta Resources/Pacto/{name}. Ejecuta Tools/Arte/generar_arte.py");
                t = Texture2D.whiteTexture;
            }
            return t;
        }

        /// <summary>Sprite con el pivote en el centro (o el que se pida) y, si hace falta, bordes de 9-slice.</summary>
        public static Sprite Get(string name, float border = 0, Vector2? pivot = null)
        {
            string key = name + "|" + border + "|" + pivot;
            if (Cache.TryGetValue(key, out var s)) return s;
            var t = Tex(name);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot ?? new Vector2(0.5f, 0.5f), D.PPU, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            s.name = name;
            Cache[key] = s;
            return s;
        }

        public static Sprite Pixel
        {
            get
            {
                if (_pixel != null) return _pixel;
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px);
                t.Apply();
                _pixel = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                return _pixel;
            }
        }

        public static Material Additive
        {
            get
            {
                if (_additive != null) return _additive;
                var sh = Shader.Find("Pacto/Aditivo");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _additive = new Material(sh);
                return _additive;
            }
        }

        public static Sprite Unit(CardId id) => Get("u_" + id, 0, new Vector2(0.5f, 14f / 256f));
        public static Sprite UnitWhite(CardId id) => Get("u_" + id + "_b", 0, new Vector2(0.5f, 14f / 256f));

        public static Sprite SpellArt(CardId id) => id switch
        {
            CardId.LluviaMeteoros => Get("h_meteoro"),
            CardId.Bendicion => Get("h_bendicion"),
            CardId.Ventisca => Get("h_ventisca"),
            _ => Get("h_maldicion"),
        };

        /// <summary>Ilustración de la carta: el campeón o el arte del hechizo.</summary>
        public static Sprite CardArt(CardId id) => Cards.Get(id).IsSpell ? SpellArt(id) : Get("u_" + id);

        static string FactionKey(Faction f) => f switch
        {
            Faction.Llama => "llama", Faction.Escarcha => "escarcha", Faction.Raiz => "raiz", _ => "sombra",
        };

        public static Sprite CardBody(Faction f) => Get("c_" + FactionKey(f));
        public static Sprite Emblem(Faction f) => Get("e_" + FactionKey(f));
        public static Sprite CardBorder(Rarity r) => Get(r == Rarity.Comun ? "c_borde_comun" : r == Rarity.Rara ? "c_borde_rara" : "c_borde_epica");

        public static Sprite Button(string color) => Get("ui_boton_" + color, 34);
        public static Sprite Panel => Get("ui_panel", 40);
        public static Sprite PanelLight => Get("ui_panel_claro", 40);
        public static Sprite Bar => Get("ui_barra", 11);
        public static Sprite BarShine => Get("ui_barra_brillo", 11);
        public static Sprite Glow => Get("fx_brillo");
    }

    /// <summary>Atajos para crear sprites colocados en coordenadas de diseño (centro).</summary>
    public static class Gfx
    {
        public static Transform Group(Transform parent, string name, float x = 0, float y = 0, bool local = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = D.L(x, y);
            else if (x != 0 || y != 0) go.transform.position = D.P(x, y);
            return go.transform;
        }

        public static SpriteRenderer Spr(Transform parent, Sprite s, float x, float y, int order, float scale = 1, string name = "spr", bool local = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            go.transform.localScale = new Vector3(scale, scale, 1);
            if (local) go.transform.localPosition = D.L(x, y);
            else go.transform.position = D.P(x, y);
            return sr;
        }

        /// <summary>Sprite con tamaño en píxeles de diseño (escala el sprite para que mida w x h).</summary>
        public static SpriteRenderer Sized(Transform parent, Sprite s, float x, float y, float w, float h, int order, bool local = false, string name = "spr")
        {
            var sr = Spr(parent, s, x, y, order, 1, name, local);
            SetSize(sr, w, h);
            return sr;
        }

        public static void SetSize(SpriteRenderer sr, float w, float h)
        {
            var r = sr.sprite.rect;
            float ppu = sr.sprite.pixelsPerUnit;
            sr.transform.localScale = new Vector3(w / (r.width / ppu * D.PPU), h / (r.height / ppu * D.PPU), 1);
        }

        public static SpriteRenderer Rect(Transform parent, float x, float y, float w, float h, Color c, int order, bool local = false, string name = "rect")
        {
            var sr = Sized(parent, Art.Pixel, x, y, w, h, order, local, name);
            sr.color = c;
            return sr;
        }

        /// <summary>Panel 9-slice de w x h píxeles centrado en (x, y).</summary>
        public static SpriteRenderer Nine(Transform parent, Sprite s, float x, float y, float w, float h, int order, bool local = false, string name = "nine")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(w / D.PPU, h / D.PPU);
            sr.sortingOrder = order;
            if (local) go.transform.localPosition = D.L(x, y);
            else go.transform.position = D.P(x, y);
            return sr;
        }

        public static void SetNine(SpriteRenderer sr, float w, float h) => sr.size = new Vector2(w / D.PPU, h / D.PPU);

        public static void Place(Transform t, float x, float y) => t.position = D.P(x, y);
        public static void PlaceLocal(Transform t, float x, float y) => t.localPosition = D.L(x, y);
        public static Vector2 Pos(Transform t) => D.FromWorld(t.position);
    }
}
