using System.Collections.Generic;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    public sealed class TitleScreen : GameScreen
    {
        readonly List<UiButton> _buttons = new List<UiButton>();
        UiButton _diff, _format;
        readonly List<(SpriteRenderer sr, HeroId id, Team team, float phase)> _parade = new List<(SpriteRenderer, HeroId, Team, float)>();
        readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        float _t;
        PixelText _title;

        public override void Enter()
        {
            G.Sfx.Music("menu");
            // cielo nocturno con estrellas
            Gfx.Rect(Root, 0, 0, V.W, V.H, V.C(30, 26, 48), 0);
            Gfx.Rect(Root, 0, 120, V.W, 60, V.C(38, 32, 60), 1);
            var rng = new Rng(3);
            for (int i = 0; i < 40; i++)
                _stars.Add(Gfx.Rect(Root, rng.Range(0, V.W), rng.Range(0, 150), 1, 1, V.White, 2));
            // suelo
            for (int x = 0; x < V.W; x += 16)
                Gfx.Sprite(Root, Art.Tile(x / 16 % 3 == 0 ? 1 : 0), x, 164, 3);

            Gfx.Sprite(Root, Art.Emblem, V.W / 2f - 16, 4, 5, "emblem");
            _title = new PixelText(Root, V.W / 2f, 38, "DRAFT SHOWDOWN", V.Gold, Align.Center, 20, 2);
            new PixelText(Root, V.W / 2f, 57, "Elige. Bloquea. Lucha.", V.White, Align.Center, 20);

            float bx = V.W / 2f - 60, by = 70;
            _buttons.Add(new UiButton(Root, new Rect(bx, by, 120, 14), "Jugar", StartMatch));
            _diff = new UiButton(Root, new Rect(bx, by + 17, 120, 14), "", () => { G.Difficulty = (Difficulty)(((int)G.Difficulty + 1) % 3); Labels(); });
            _format = new UiButton(Root, new Rect(bx, by + 34, 120, 14), "", () => { G.BestOf = G.BestOf == 1 ? 3 : 1; Labels(); });
            _buttons.Add(_diff);
            _buttons.Add(_format);
            _buttons.Add(new UiButton(Root, new Rect(bx, by + 51, 120, 14), "Cómo jugar", () => G.Go(new HelpScreen())));
            _buttons.Add(new UiButton(Root, new Rect(bx, by + 68, 120, 14), "Salir", () => G.Quit()));
            Labels();

            // desfile de héroes sobre la hierba
            int i2 = 0;
            foreach (var h in Heroes.All)
            {
                var team = i2 < 5 ? Team.Blue : Team.Red;
                float x = i2 < 5 ? 14 + i2 * 18 : V.W - 14 - (9 - i2) * 18;
                var sr = Gfx.Sprite(Root, Art.Hero(h.Id, team, 0), 0, 0, 10, h.Name);
                sr.transform.position = V.Point(x, 164);
                sr.flipX = team == Team.Red;
                _parade.Add((sr, h.Id, team, i2 * 0.37f));
                i2++;
            }
            new PixelText(Root, V.W - 3, 171, "F2: silenciar", V.Grey, Align.Right, 20);
            new PixelText(Root, 3, 171, "v0.1", V.Grey, Align.Left, 20);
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

        public override void Tick(float dt)
        {
            _t += dt;
            foreach (var b in _buttons.ToArray()) if (b.Tick(G)) return;
            if (InputX.Down(K.Enter) || InputX.Down(K.Space)) { _buttons[0].Press(); return; }
            if (InputX.Down(K.F1)) { G.Go(new HelpScreen()); return; }

            foreach (var (sr, id, team, phase) in _parade)
                sr.sprite = Art.Hero(id, team, (int)((_t + phase) * 2f) % 2);
            for (int i = 0; i < _stars.Count; i++)
                _stars[i].color = ((int)(_t * 2 + i * 0.7f) % 5 == 0) ? V.Grey : V.White;
            _title.SetColor(((int)(_t * 3)) % 8 == 0 ? V.White : V.Gold);

            if (G.AutoPlay && _t > 0.5f) { G.Capture("titulo"); _buttons[0].Press(); }
        }
    }

    public sealed class HelpScreen : GameScreen
    {
        UiButton _back;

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
            Gfx.Rect(Root, 0, 0, V.W, V.H, V.C(30, 26, 48), 0);
            Gfx.Nine(Root, Art.Panel, 8, 6, V.W - 16, V.H - 12, 5);
            new PixelText(Root, V.W / 2f, 12, "CÓMO JUGAR", V.Gold, Align.Center, 20);
            for (int i = 0; i < Lines.Length; i++)
                new PixelText(Root, 18, 26 + i * 10, Lines[i], i == 0 || i == 3 || i == 7 || i == 9 ? V.White : V.Grey, Align.Left, 20);
            _back = new UiButton(Root, new Rect(V.W / 2f - 40, V.H - 22, 80, 13), "Volver", () => G.Go(new TitleScreen()));
        }

        public override void Tick(float dt)
        {
            if (_back.Tick(G)) return;
            if (InputX.Down(K.Esc) || InputX.Down(K.Enter) || InputX.Down(K.Backspace)) _back.Press();
        }
    }
}
