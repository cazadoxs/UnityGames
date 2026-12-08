using System;
using System.Collections;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Botón 9-slice con texto pixel. Se actualiza a mano desde la pantalla que lo tiene.</summary>
    public sealed class UiButton
    {
        public Rect R;
        public bool Enabled = true;
        public bool Visible = true;
        public bool Hover { get; private set; }
        readonly SpriteRenderer _bg;
        readonly PixelText _label;
        readonly Action _onClick;
        readonly Transform _root;

        public UiButton(Transform parent, Rect r, string text, Action onClick, int order = 140)
        {
            R = r;
            _onClick = onClick;
            _root = Gfx.Group(parent, "button");
            _bg = Gfx.Nine(_root, Art.Button, r.x, r.y, r.width, r.height, order);
            _label = new PixelText(_root, r.x + r.width / 2f, r.y + Mathf.Floor((r.height - 8) / 2f), text, V.Ink, Align.Center, order + 2, 1, false);
        }

        public void SetText(string t) => _label.Set(t);

        /// <summary>Devuelve true si se ha pulsado este fotograma.</summary>
        public bool Tick(GameRoot g)
        {
            _root.gameObject.SetActive(Visible);
            if (!Visible) { Hover = false; return false; }
            bool was = Hover;
            Hover = Enabled && R.Contains(g.Mouse);
            if (Hover && !was) g.Sfx.Play(Snd.Hover);
            _bg.sprite = !Enabled ? Art.ButtonOff : Hover ? Art.ButtonHover : Art.Button;
            _label.SetColor(Enabled ? V.Ink : V.Grey);
            if (Hover && g.Click)
            {
                g.ConsumeClick();
                g.Sfx.Play(Snd.Click);
                _onClick?.Invoke();
                return true;
            }
            if (!Enabled && R.Contains(g.Mouse) && g.Click) { g.ConsumeClick(); g.Sfx.Play(Snd.Error); }
            return false;
        }

        public void Press()
        {
            if (!Visible || !Enabled) return;
            GameRoot.Instance.Sfx.Play(Snd.Click);
            _onClick?.Invoke();
        }
    }

    /// <summary>Efectos de un solo uso: animaciones de sprites, textos flotantes y desplazamientos.</summary>
    public static class Anim
    {
        public static IEnumerator Fx(Transform parent, int row, Vector2 px, float frameTime = 0.06f, int order = 80, int frames = 4)
        {
            var sr = Gfx.Sprite(parent, Art.Fx(row, 0), 0, 0, order, "fx");
            sr.transform.position = V.Point(px.x, px.y);
            for (int f = 0; f < frames; f++)
            {
                if (sr == null) yield break;
                sr.sprite = Art.Fx(row, f);
                yield return new WaitForSeconds(frameTime);
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        /// <summary>Un sprite de efecto concreto que se queda quieto un rato.</summary>
        public static IEnumerator Still(Transform parent, Sprite s, Vector2 px, float time, int order = 80)
        {
            var sr = Gfx.Sprite(parent, s, 0, 0, order, "still");
            sr.transform.position = V.Point(px.x, px.y);
            yield return new WaitForSeconds(time);
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        public static IEnumerator FloatText(Transform parent, string text, Color c, Vector2 px, float time = 0.8f, int order = 160)
        {
            var t = new PixelText(parent, px.x, px.y, text, c, Align.Center, order);
            float e = 0;
            while (e < time)
            {
                e += Time.deltaTime;
                float k = e / time;
                float rise = Mathf.Round(Mathf.Min(1f, k * 3f) * 10f);
                t.SetPos(px.x, px.y - rise);
                yield return null;
            }
            UnityEngine.Object.Destroy(t.Root.gameObject);
        }

        public static IEnumerator FloatIcon(Transform parent, Icon icon, Vector2 px, float time = 0.7f, int order = 160)
        {
            var sr = Gfx.Sprite(parent, Art.IconSprite(icon), px.x - 4, px.y, order, "icon");
            float e = 0;
            while (e < time && sr != null)
            {
                e += Time.deltaTime;
                float rise = Mathf.Round(Mathf.Min(1f, e / time * 2f) * 8f);
                sr.transform.position = V.World(px.x - 4, px.y - rise, 8);
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        /// <summary>Mueve un sprite en línea recta (en píxeles virtuales, redondeando para no emborronar).</summary>
        public static IEnumerator Fly(Transform t, Vector2 from, Vector2 to, float time)
        {
            float e = 0;
            while (e < time && t != null)
            {
                e += Time.deltaTime;
                var p = Vector2.Lerp(from, to, Mathf.Clamp01(e / time));
                t.position = V.Point(Mathf.Round(p.x), Mathf.Round(p.y));
                yield return null;
            }
            if (t != null) t.position = V.Point(to.x, to.y);
        }

        public static IEnumerator Projectile(Transform parent, Sprite s, Sprite s2, Vector2 from, Vector2 to, float speed = 220f, int order = 90)
        {
            var sr = Gfx.Sprite(parent, s, 0, 0, order, "proj");
            var d = to - from;
            float ang = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; // y de la pantalla virtual va hacia abajo
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(ang / 45f) * 45f);
            float time = Mathf.Max(0.08f, d.magnitude / speed);
            float e = 0;
            while (e < time)
            {
                e += Time.deltaTime;
                var p = Vector2.Lerp(from, to, Mathf.Clamp01(e / time));
                sr.transform.position = V.Point(Mathf.Round(p.x), Mathf.Round(p.y));
                if (s2 != null) sr.sprite = ((int)(e * 16)) % 2 == 0 ? s : s2;
                yield return null;
            }
            UnityEngine.Object.Destroy(sr.gameObject);
        }
    }
}
