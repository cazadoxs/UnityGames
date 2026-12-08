using System.Linq;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Resultado de una batalla: estadísticas por héroe y marcador de la serie.</summary>
    public sealed class ResultScreen : GameScreen
    {
        readonly Match _m;
        UiButton _next, _menu;
        float _t;

        public ResultScreen(Match m) { _m = m; }

        public override void Enter()
        {
            var b = _m.Battle;
            var me = _m.Player;
            Gfx.Rect(Root, 0, 0, V.W, V.H, V.C(30, 26, 48), 0);

            bool draw = !b.Winner.HasValue;
            bool win = b.Winner == me;
            string title = draw ? "Empate" : win ? "¡Victoria!" : "Derrota";
            if (G.AutoPlay && !draw) title = b.Winner == Team.Blue ? "Gana azul" : "Gana rojo";
            new PixelText(Root, V.W / 2f, 6, title, draw ? V.White : win ? V.Gold : V.Red, Align.Center, 30, 2);

            string sub;
            if (_m.BestOf > 1)
            {
                sub = $"Serie: tú {_m.Wins[0]} - {_m.Wins[1]} rival";
                if (_m.SeriesOver)
                    sub += _m.SeriesWinner == me ? "  ¡Has ganado la serie!" : _m.SeriesWinner.HasValue ? "  El rival gana la serie" : "  Serie empatada";
            }
            else sub = b.Winner.HasValue ? $"Ronda {b.Round} - vida restante {Mathf.RoundToInt(b.HealthRatio(b.Winner.Value) * 100)}%" : "Nadie se impuso";
            new PixelText(Root, V.W / 2f, 26, sub, V.White, Align.Center, 30);

            // tabla de estadísticas
            Gfx.Nine(Root, Art.Panel, 10, 38, V.W - 20, 108, 5);
            string[] heads = { "Daño", "Cura", "Bajas", "Vida" };
            float[] cx = { 150, 190, 230, 272 };
            for (int i = 0; i < heads.Length; i++)
                new PixelText(Root, cx[i], 43, heads[i], V.Grey, Align.Center, 30);
            int row = 0;
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                foreach (var u in b.Units.Where(x => x.Team == team))
                {
                    float y = 54 + row * 15 + (team == Team.Red ? 4 : 0);
                    var spr = Gfx.Sprite(Root, Art.HeroUi(u.Hero, team), 20, y - 4, 20);
                    if (!u.Alive) spr.color = new Color(0.4f, 0.4f, 0.45f);
                    new PixelText(Root, 40, y, u.Def.Name, V.TeamColor(team), Align.Left, 30);
                    new PixelText(Root, cx[0], y, u.DamageDealt.ToString(), V.White, Align.Center, 30);
                    new PixelText(Root, cx[1], y, u.HealingDone.ToString(), V.White, Align.Center, 30);
                    new PixelText(Root, cx[2], y, u.Kills.ToString(), V.White, Align.Center, 30);
                    new PixelText(Root, cx[3], y, u.Alive ? $"{u.Hp}/{u.MaxHp}" : "KO", u.Alive ? V.Green : V.Red, Align.Center, 30);
                    row++;
                }
            }
            // el mejor de la batalla
            var mvp = b.Units.OrderByDescending(u => u.DamageDealt + u.HealingDone + u.Kills * 10).First();
            Gfx.Sprite(Root, Art.IconSprite(Icon.Corona), 20, 150, 30);
            new PixelText(Root, 31, 150, $"Mejor de la batalla: {mvp.Def.Name}", V.Gold, Align.Left, 30);

            if (!_m.SeriesOver)
                _next = new UiButton(Root, new Rect(V.W / 2f - 100, 163, 110, 13), "Siguiente batalla", () => G.Go(new BattleScreen(_m)));
            else
                _next = new UiButton(Root, new Rect(V.W / 2f - 100, 163, 110, 13), "Revancha", () =>
                    G.Go(new DraftScreen(new Match(_m.BestOf, _m.Difficulty, _m.Seed + 1))));
            _menu = new UiButton(Root, new Rect(V.W / 2f + 20, 163, 80, 13), "Menú", () => G.Go(new TitleScreen()));
            G.Sfx.Music("menu");
        }

        public override void Tick(float dt)
        {
            _t += dt;
            if (_next.Tick(G) || _menu.Tick(G)) return;
            if (InputX.Down(K.Enter) || InputX.Down(K.Space)) { _next.Press(); return; }
            if (InputX.Down(K.Esc)) { _menu.Press(); return; }
            if (G.AutoPlay && _t > 1f)
            {
                G.Capture("resultado");
                if (_m.SeriesOver)
                {
                    Debug.Log($"[DraftShowdown] Prueba automática terminada: azul {_m.Wins[0]} - rojo {_m.Wins[1]}");
                    G.Quit();
                    _t = float.MinValue;
                }
                else _next.Press();
            }
        }
    }
}
