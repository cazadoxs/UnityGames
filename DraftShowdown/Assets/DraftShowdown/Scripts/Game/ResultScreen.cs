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
        Scenery _bg;
        PixelText _title;
        Color _titleColor;
        bool _win, _landed;
        readonly System.Collections.Generic.List<(PixelText text, int value, string suffix, float delay)> _counters = new System.Collections.Generic.List<(PixelText, int, string, float)>();
        SpriteRenderer _crown;
        Vector2 _crownAt;

        public ResultScreen(Match m) { _m = m; }

        public override void Enter()
        {
            var b = _m.Battle;
            var me = _m.Player;
            _bg = new Scenery(Root, 0.55f);

            bool draw = !b.Winner.HasValue;
            bool win = b.Winner == me;
            string title = draw ? "Empate" : win ? "¡Victoria!" : "Derrota";
            if (G.AutoPlay && !draw) title = b.Winner == Team.Blue ? "Gana azul" : "Gana rojo";
            _titleColor = draw ? V.White : win ? V.Gold : V.Red;
            _win = win || (G.AutoPlay && !draw);
            _title = new PixelText(Root, V.W / 2f, -30, title, _titleColor, Align.Center, 30, 2);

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
            int rowIndex = 0;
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
                    float delay = 0.5f + rowIndex++ * 0.1f;
                    _counters.Add((new PixelText(Root, cx[0], y, "0", V.White, Align.Center, 30), u.DamageDealt, "", delay));
                    _counters.Add((new PixelText(Root, cx[1], y, "0", V.White, Align.Center, 30), u.HealingDone, "", delay));
                    _counters.Add((new PixelText(Root, cx[2], y, "0", V.White, Align.Center, 30), u.Kills, "", delay));
                    new PixelText(Root, cx[3], y, u.Alive ? $"{u.Hp}/{u.MaxHp}" : "KO", u.Alive ? V.Green : V.Red, Align.Center, 30);
                    row++;
                }
            }
            // el mejor de la batalla
            var mvp = b.Units.OrderByDescending(u => u.DamageDealt + u.HealingDone + u.Kills * 10).First();
            _crown = Gfx.Sprite(Root, Art.IconSprite(Icon.Corona), 20, 150, 30);
            _crownAt = new Vector2(20, 150);
            new PixelText(Root, 31, 150, $"Mejor de la batalla: {mvp.Def.Name}", V.Gold, Align.Left, 30);

            if (!_m.SeriesOver)
                _next = new UiButton(Root, new Rect(V.W / 2f - 100, 163, 110, 13), "Siguiente batalla", () => G.Go(new VsScreen(_m)));
            else
                _next = new UiButton(Root, new Rect(V.W / 2f - 100, 163, 110, 13), "Revancha", () =>
                    G.Go(new DraftScreen(new Match(_m.BestOf, _m.Difficulty, _m.Seed + 1))));
            _menu = new UiButton(Root, new Rect(V.W / 2f + 20, 163, 80, 13), "Menú", () => G.Go(new TitleScreen()));
            G.Sfx.Music("menu");
        }

        public override void Tick(float dt)
        {
            _t += dt;
            _bg.Tick(dt);

            // el título cae y golpea
            float k = Mathf.Clamp01(_t / 0.25f);
            _title.SetPos(V.W / 2f, Mathf.Round(Mathf.Lerp(-30, 6, k * k)));
            if (k >= 1 && !_landed)
            {
                _landed = true;
                G.Sfx.Play(Snd.Slam, 0.7f);
                G.Shake(0.15f);
                G.Fx.Burst(new Vector2(V.W / 2f, 18), 30, PS.Sparks.With(Color.white, _titleColor));
                if (_win)
                {
                    G.Flash(new Color(1, 0.95f, 0.7f, 0.4f), 0.25f);
                    for (int i = 0; i < 70; i++)
                    {
                        var s = PS.Confetti;
                        s.A = s.B = PS.ConfettiColors[Random.Range(0, PS.ConfettiColors.Length)];
                        s.Spread = 0;
                        G.Fx.Emit(new Vector2(Random.Range(0, V.W), Random.Range(-30, 0)), new Vector2(Random.Range(-25f, 25f), Random.Range(10f, 50f)), s);
                    }
                }
            }
            if (_landed)
            {
                float sw = (_t * 8) % 16 - 3;
                _title.SetGlyphColors(i => Mathf.Abs(i - sw) < 0.7f ? Color.white : _titleColor);
            }
            if (_win && Random.value < dt * 6)
            {
                var s = PS.Confetti;
                s.A = s.B = PS.ConfettiColors[Random.Range(0, PS.ConfettiColors.Length)];
                s.Spread = 0;
                G.Fx.Emit(new Vector2(Random.Range(0, V.W), -3), new Vector2(Random.Range(-15f, 15f), Random.Range(10f, 30f)), s);
            }

            // las cifras cuentan hacia arriba
            bool ticked = false;
            foreach (var (text, value, suffix, delay) in _counters)
            {
                float kk = Mathf.Clamp01((_t - delay) / 0.6f);
                string v = Mathf.RoundToInt(value * kk) + suffix;
                if (text.Text != v) { text.Set(v); ticked = true; }
            }
            if (ticked && ((int)(_t * 30)) % 3 == 0) G.Sfx.Play(Snd.Coin, 0.15f);

            // la corona del mejor bota y brilla
            float b = Mathf.Abs(Mathf.Sin(_t * 4)) * 3;
            Gfx.Place(_crown.transform, _crownAt.x, _crownAt.y - Mathf.Round(b), 8);
            if (Random.value < dt * 5) G.Fx.Burst(_crownAt + new Vector2(4, 2), 1, PS.Magic(V.Gold));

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
