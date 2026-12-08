using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>
    /// Fondo nocturno con parallax (cielo con luna, montañas, bosque y castillo), brasas que suben
    /// y luciérnagas. Lo comparten el título, la ayuda, el draft, el VS y los resultados.
    /// </summary>
    public sealed class Scenery
    {
        readonly SpriteRenderer[] _far = new SpriteRenderer[2], _near = new SpriteRenderer[2], _front = new SpriteRenderer[2];
        readonly SpriteRenderer _dim;
        readonly bool _scroll;
        float _t, _emberClock, _flyClock;
        public float EmberRate = 6f, FlyRate = 1.2f;

        public Scenery(Transform root, float dim = 0, bool scroll = true)
        {
            _scroll = scroll;
            Gfx.Sprite(root, Art.BgSky, 0, 0, 0, "sky");
            for (int i = 0; i < 2; i++)
            {
                _far[i] = Gfx.Sprite(root, Art.BgFar, i * V.W, 60, 1, "far");
                _near[i] = Gfx.Sprite(root, Art.BgNear, i * V.W, 96, 2, "near");
                _front[i] = Gfx.Sprite(root, Art.BgFront, i * V.W, 134, 3, "front");
            }
            _dim = Gfx.Rect(root, 0, 0, V.W, V.H, new Color(0.06f, 0.04f, 0.1f, dim), 4, "dim");
            _dim.enabled = dim > 0;
        }

        public void SetDim(float a)
        {
            _dim.enabled = a > 0;
            _dim.color = new Color(0.06f, 0.04f, 0.1f, a);
        }

        public void Tick(float dt)
        {
            _t += dt;
            if (_scroll)
            {
                Layer(_far, 60, 2.5f);
                Layer(_near, 96, 6f);
                Layer(_front, 134, 13f);
            }
            var fx = GameRoot.Instance.Fx;
            _emberClock += dt * EmberRate;
            while (_emberClock > 1)
            {
                _emberClock -= 1;
                var s = PS.Embers.Faster(1.6f);
                s.Order = 5;
                s.Life0 = 2f; s.Life1 = 4f;
                fx.Emit(new Vector2(Random.Range(0, V.W), V.H + 2), new Vector2(Random.Range(-6f, 6f), -Random.Range(12f, 30f)), s);
            }
            _flyClock += dt * FlyRate;
            while (_flyClock > 1)
            {
                _flyClock -= 1;
                var s = PS.Firefly;
                s.Order = 5;
                fx.Burst(new Vector2(Random.Range(0, V.W), Random.Range(130, 170)), 1, s);
            }
        }

        void Layer(SpriteRenderer[] l, float y, float speed)
        {
            float off = -Mathf.Round((_t * speed) % V.W);
            for (int i = 0; i < 2; i++) Gfx.Place(l[i].transform, off + i * V.W, y, l[i].sprite.rect.height);
        }
    }
}
