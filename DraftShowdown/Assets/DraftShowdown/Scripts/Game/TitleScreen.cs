using System.Collections.Generic;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    public sealed class TitleScreen : GameScreen
    {
        readonly List<UiButton> _buttons = new List<UiButton>();
        UiButton _diff, _format;
        readonly List<(SpriteRenderer sr, HeroId id, Team team)> _parade = new List<(SpriteRenderer, HeroId, Team)>();
        SpriteRenderer _halo, _emblem;
        readonly SpriteRenderer[] _banners = new SpriteRenderer[2];
        Scenery _bg;
        float _t;
        PixelText _title, _subtitle;
        bool _landed;

        public override void Enter()
        {
            G.Sfx.Music("menu");
            _bg = new Scenery(Root);

            _halo = Gfx.Sprite(Root, Art.GlowBig, 0, 0, 6, "halo", 3);
            _halo.transform.position = V.Point(V.W / 2f, 20);
            _emblem = Gfx.Sprite(Root, Art.Emblem, V.W / 2f - 16, 4, 8, "emblem");
            _title = new PixelText(Root, V.W / 2f, -30, "DRAFT SHOWDOWN", V.Gold, Align.Center, 20, 2);
            _subtitle = new PixelText(Root, V.W / 2f, 57, "Elige. Bloquea. Lucha.", V.White, Align.Center, 20);
            _subtitle.SetActive(false);

            _banners[0] = Gfx.Sprite(Root, Art.Banner(Team.Blue, 0), 22, 6, 8, "banner", 2);
            _banners[1] = Gfx.Sprite(Root, Art.Banner(Team.Red, 0), V.W - 46, 6, 8, "banner", 2);

            float bx = V.W / 2f - 60, by = 70;
            var play = new UiButton(Root, new Rect(bx, by, 120, 15), "Jugar", StartMatch);
            _diff = new UiButton(Root, new Rect(bx, by + 17, 120, 15), "", () => { G.Difficulty = (Difficulty)(((int)G.Difficulty + 1) % 3); Labels(); });
            _format = new UiButton(Root, new Rect(bx, by + 34, 120, 15), "", () => { G.BestOf = G.BestOf == 1 ? 3 : 1; Labels(); });
            var help = new UiButton(Root, new Rect(bx, by + 51, 120, 15), "Cómo jugar", () => G.Go(new HelpScreen()));
            var quit = new UiButton(Root, new Rect(bx, by + 68, 120, 15), "Salir", () => G.Quit());
            _buttons.AddRange(new[] { play, _diff, _format, help, quit });
            foreach (var b in _buttons) b.ShowArrow = true;
            Labels();

            // desfile: los diez héroes marchando por la colina
            int i = 0;
            foreach (var h in Heroes.All)
            {
                var team = i % 2 == 0 ? Team.Blue : Team.Red;
                var sr = Gfx.Sprite(Root, Art.Hero(h.Id, team, 0), 0, 0, 10, h.Name);
                _parade.Add((sr, h.Id, team));
                i++;
            }
            new PixelText(Root, V.W - 3, 171, "F2: sonido", V.Grey, Align.Right, 20);
            new PixelText(Root, 3, 171, "v0.2", V.Grey, Align.Left, 20);
        }

        void Labels()
        {
            _diff.SetText("Dificultad: " + DiffName(G.Difficulty));
            _format.SetText(G.BestOf == 1 ? "Partida única" : "Al mejor de 3");
        }

        public static string DiffName(Difficulty d) => d == Difficulty.Easy ? "Fácil" : d == Difficulty.Normal ? "Normal" : "Difícil";

        void StartMatch()
        {
            int seed = G.AutoPlay ? 12345 : System.Environment.TickCount;
            G.Go(new DraftScreen(new Match(G.BestOf, G.Difficulty, seed)));
        }

        static float Bounce(float k)
        {
            if (k < 1 / 2.75f) return 7.5625f * k * k;
            if (k < 2 / 2.75f) { k -= 1.5f / 2.75f; return 7.5625f * k * k + 0.75f; }
            if (k < 2.5f / 2.75f) { k -= 2.25f / 2.75f; return 7.5625f * k * k + 0.9375f; }
            k -= 2.625f / 2.75f; return 7.5625f * k * k + 0.984375f;
        }

        public override void Tick(float dt)
        {
            _t += dt;
            _bg.Tick(dt);
            foreach (var b in _buttons.ToArray()) if (b.Tick(G)) return;
            if (InputX.Down(K.Enter) || InputX.Down(K.Space)) { _buttons[0].Press(); return; }
            if (InputX.Down(K.F1)) { G.Go(new HelpScreen()); return; }

            // el título cae rebotando y luego le pasa un brillo de vez en cuando
            float k = Mathf.Clamp01(_t / 0.8f);
            _title.SetPos(V.W / 2f, Mathf.Round(Mathf.Lerp(-30, 38, Bounce(k))));
            if (k >= 1 && !_landed)
            {
                _landed = true;
                G.Sfx.Play(Snd.Slam, 0.7f);
                G.Shake(0.15f);
                G.Fx.Burst(new Vector2(V.W / 2f, 54), 40, PS.Sparks.With(V.Gold, new Color(1, 0.4f, 0.1f, 0)));
                _subtitle.SetActive(true);
            }
            float sweep = (_t % 3.5f) * 14f - 4f;
            _title.SetGlyphColors(i =>
            {
                float d = Mathf.Abs(i - sweep);
                return d < 0.6f ? Color.white : d < 1.6f ? new Color(1f, 0.93f, 0.6f) : V.Gold;
            });
            _halo.color = new Color(1f, 0.8f, 0.4f, 0.25f + 0.1f * Mathf.Sin(_t * 2.5f));
            if (Random.value < dt * 3) G.Fx.Burst(new Vector2(V.W / 2f + Random.Range(-14, 14), Random.Range(8, 34)), 1, PS.Magic(V.Gold));

            for (int b = 0; b < 2; b++) _banners[b].sprite = Art.Banner((Team)b, ((int)(_t * 2.5f + b)) % 2);

            // desfile
            for (int i = 0; i < _parade.Count; i++)
            {
                var (sr, id, team) = _parade[i];
                float x = (_t * 14f + i * 26f) % (V.W + 40) - 20;
                bool step = ((int)(_t * 6 + i)) % 2 == 0;
                sr.sprite = step ? Art.HeroPose(id, Art.Pose.Step, team) : Art.Hero(id, team, 0);
                sr.transform.position = V.Point(Mathf.Round(x), 176 - (step ? 1 : 0));
                if (Random.value < dt * 2) G.Fx.Burst(new Vector2(x - 4, 175), 2, PS.Dust);
            }

            if (G.AutoPlay && _t > 1f) { G.Capture("titulo"); _buttons[0].Press(); _t = float.MinValue; }
        }
    }

    public sealed class HelpScreen : GameScreen
    {
        UiButton _back;
        Scenery _bg;

        static readonly string[] Lines =
        {
            "1. DRAFT: cada equipo bloquea un héroe y luego",
            "   elegís 3 por turnos (A, B, B, A, A, B).",
            "   Un héroe elegido o bloqueado ya no está.",
            "2. BATALLA: por turnos en un tablero de 10x7.",
            "   Cada héroe puede moverse y luego actuar:",
            "   atacar, usar su habilidad o esperar.",
            "   Clic derecho o Esc deshace el movimiento.",
            "3. Arbustos: +1 de defensa. Rocas y agua",
            "   bloquean el paso. Atraviesas a tus aliados.",
            "4. Gana quien elimine al equipo rival. En la",
            "   ronda 20 gana quien conserve más vida.",
            "Atajos: Q habilidad, E esperar, Espacio fin",
            "de turno, Tab siguiente héroe, F2 sonido.",
        };

        public override void Enter()
        {
            _bg = new Scenery(Root, 0.55f);
            Gfx.Nine(Root, Art.Panel, 8, 4, V.W - 16, V.H - 8, 10);
            new PixelText(Root, V.W / 2f, 11, "CÓMO JUGAR", V.Gold, Align.Center, 20);
            for (int i = 0; i < Lines.Length; i++)
                new PixelText(Root, 18, 24 + i * 10, Lines[i], i == 0 || i == 3 || i == 7 || i == 9 ? V.White : V.Grey, Align.Left, 20);
            _back = new UiButton(Root, new Rect(V.W / 2f - 40, V.H - 24, 80, 15), "Volver", () => G.Go(new TitleScreen()));
        }

        public override void Tick(float dt)
        {
            _bg.Tick(dt);
            if (_back.Tick(G)) return;
            if (InputX.Down(K.Esc) || InputX.Down(K.Enter) || InputX.Down(K.Backspace)) _back.Press();
        }
    }
}
