using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Pantalla virtual vertical de 270x480 píxeles (1 unidad = 1 píxel), origen arriba a la izquierda.</summary>
    public static class D
    {
        public const int W = 270, H = 480;
        public const float PPU = 1;

        public static Vector3 P(float x, float y) => new Vector3(Mathf.Round(x), H - Mathf.Round(y), 0);
        public static Vector3 P(Vector2 p) => P(p.x, p.y);
        public static Vector3 L(float dx, float dy) => new Vector3(Mathf.Round(dx), -Mathf.Round(dy), 0);
        public static Vector2 FromWorld(Vector3 w) => new Vector2(w.x, H - w.y);

        public static Color C(string hex, float a = 1)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = a;
            return c;
        }

        public static readonly Color White = C("f4f1ff");
        public static readonly Color Ink = C("181425");
        public static readonly Color Gold = C("fad250");
        public static readonly Color Grey = C("a9a3c4");
        public static readonly Color Blue = C("4a9cff");
        public static readonly Color Red = C("ff5050");
        public static readonly Color Green = C("6ee05a");
        public static readonly Color Cyan = C("7fd8ff");
        public static readonly Color Purple = C("b07aff");
        public static readonly Color Orange = C("ff8a2a");

        public static Color TeamColor(Team t) => t == Team.Player ? Blue : Red;

        public static Color FactionColor(Faction f) => f switch
        {
            Faction.Llama => C("ff7a3a"), Faction.Escarcha => C("72c8ff"), Faction.Raiz => C("8ad860"), _ => C("c08aff"),
        };
    }

    /// <summary>Carga perezosa del pixel art de Resources/Pacto (filtrado por puntos).</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Material _additive;

        public static Texture2D Tex(string name)
        {
            var t = Resources.Load<Texture2D>("Pacto/" + name);
            if (t == null)
            {
                Debug.LogError($"Falta Resources/Pacto/{name}.png. Ejecuta Tools/PixelArt/generar_pixelart.py");
                t = Texture2D.whiteTexture;
            }
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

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

        public static Sprite Cut(string name, Rect r, Vector2 pivot)
        {
            string key = name + "|" + r + "|" + pivot;
            if (Cache.TryGetValue(key, out var s)) return s;
            s = Sprite.Create(Tex(name), r, pivot, D.PPU, 0, SpriteMeshType.FullRect);
            Cache[key] = s;
            return s;
        }

        public static Sprite Pixel => Get("ui_pixel");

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

        static readonly Vector2 Feet = new Vector2(0.5f, 1f / 24f);
        public const int UnitFrames = 8;
        /// <summary>Fotogramas de la tira: 0-1 reposo, 2-5 andar, 6-7 ataque. Tus tropas, de espaldas; las del rival, de frente.</summary>
        public static Sprite UnitFrame(CardId id, Team t, int frame, bool white = false) =>
            Cut("u_" + id + (t == Team.Player ? "_azul" : "_rojo") + (white ? "_b" : ""), new Rect(Mathf.Clamp(frame, 0, UnitFrames - 1) * 24, 0, 24, 24), Feet);
        public static Sprite Unit(CardId id, Team t) => UnitFrame(id, t, 0);
        /// <summary>El campeón de frente y en azul (cartas, menú).</summary>
        public static Sprite UnitFront(CardId id) => Get("u_" + id + "_carta", 0, Feet);

        /// <summary>Ilustración de la carta: el campeón (en azul) o el arte del hechizo, con el pivote abajo.</summary>
        public static Sprite CardArt(CardId id) =>
            Cards.Get(id).IsSpell ? Get("h_" + id, 0, new Vector2(0.5f, 0)) : Get("u_" + id + "_carta", 0, new Vector2(0.5f, 0));

        public static string FactionKey(Faction f) => f switch
        {
            Faction.Llama => "llama", Faction.Escarcha => "escarcha", Faction.Raiz => "raiz", _ => "sombra",
        };

        public static Sprite CardBody(Faction f) => Get("c_" + FactionKey(f), 4);
        public static Sprite CardBack(Faction f) => Get("c_fondo_" + FactionKey(f));
        public static Sprite Emblem(Faction f) => Get("e_" + FactionKey(f));
        public static Sprite CardBorder(Rarity r) => Get(r == Rarity.Comun ? "c_borde_comun" : r == Rarity.Rara ? "c_borde_rara" : "c_borde_epica", 4);
        public static Sprite Button(string color) => Get("ui_boton_" + color, 4);
        public static Sprite Panel => Get("ui_panel", 4);
        public static Sprite PanelLight => Get("ui_panel_claro", 4);
        public static Sprite PanelDark => Get("ui_panel_oscuro", 4);
        public static Sprite Bar => Get("ui_barra", 1);
        public static Sprite Glow => Get("fx_brillo");
    }

    /// <summary>Atajos para crear sprites en coordenadas de la pantalla virtual (centro del sprite).</summary>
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

        /// <summary>Sprite estirado a w x h píxeles (para fondos, brillos y rectángulos).</summary>
        public static SpriteRenderer Sized(Transform parent, Sprite s, float x, float y, float w, float h, int order, bool local = false, string name = "spr")
        {
            var sr = Spr(parent, s, x, y, order, 1, name, local);
            SetSize(sr, w, h);
            return sr;
        }

        public static void SetSize(SpriteRenderer sr, float w, float h)
        {
            var r = sr.sprite.rect;
            sr.transform.localScale = new Vector3(w / r.width, h / r.height, 1);
        }

        /// <summary>Rectángulo liso con la esquina superior izquierda en (x, y).</summary>
        public static SpriteRenderer Rect(Transform parent, float x, float y, float w, float h, Color c, int order, bool local = false, string name = "rect")
        {
            var sr = Sized(parent, Art.Pixel, x + w / 2f, y + h / 2f, w, h, order, local, name);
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
            sr.size = new Vector2(Mathf.Round(w), Mathf.Round(h));
            sr.sortingOrder = order;
            // con tamaño impar, medio píxel para que los bordes caigan en la rejilla
            var off = new Vector3(Mathf.Round(w) % 2 == 1 ? 0.5f : 0, Mathf.Round(h) % 2 == 1 ? -0.5f : 0, 0);
            if (local) go.transform.localPosition = D.L(x, y) + off;
            else go.transform.position = D.P(x, y) + off;
            return sr;
        }

        public static void SetNine(SpriteRenderer sr, float w, float h) => sr.size = new Vector2(Mathf.Round(w), Mathf.Round(h));

        public static void Place(Transform t, float x, float y) => t.position = D.P(x, y);
        public static void PlaceLocal(Transform t, float x, float y) => t.localPosition = D.L(x, y);
        public static Vector2 Pos(Transform t) => D.FromWorld(t.position);
    }
}
