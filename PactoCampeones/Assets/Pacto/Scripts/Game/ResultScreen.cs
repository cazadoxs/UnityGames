using System.Collections;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Fin de la partida: victoria o derrota, trofeos que suben o bajan y cambio de liga.</summary>
    public sealed class ResultScreen : GameScreen
    {
        readonly Match _m;
        Button _again, _menu;
        Txt _trophies;
        bool _won;
        float _time, _confetti, _auto;
        int _before, _after;

        public ResultScreen(Match m) { _m = m; }

        public override void Enter()
        {
            _won = _m.Winner == Team.Player;
            var me = _m.P(Team.Player);
            _before = G.Trophies;
            int lgBefore = Leagues.Of(_before);
            int delta = Leagues.Delta(_won, me.Lives, lgBefore);
            _after = Mathf.Max(0, _before + delta);
            G.Trophies = _after;
            G.Played++;
            if (_won) G.Won++;

            G.Sfx.Music("menu");
            Gfx.Spr(Root, Art.Get(_won ? "bg_menu" : "bg_draft"), D.W / 2, D.H / 2, 0, 1, "fondo");
            var dim = Gfx.Rect(Root, D.W / 2, D.H / 2, D.W, D.H, new Color(0.05f, 0.02f, 0.1f, 0.45f), 1);
            var v = Gfx.Sized(Root, Art.Get("ui_vineta"), D.W / 2, D.H / 2, D.W, D.H, 2);

            var rays = Gfx.Sized(Root, Art.Glow, D.W / 2, 330, 1500, 900, 5, false, "rayos");
            rays.sharedMaterial = Art.Additive;
            rays.color = _won ? D.C("ffc040", 0.55f) : D.C("6040a0", 0.5f);

            Run(Show(lgBefore, delta));
        }

        IEnumerator Show(int lgBefore, int delta)
        {
            var me = _m.P(Team.Player);
            var head = Gfx.Group(Root, "titulo", D.W / 2, 210);
            var icon = Gfx.Sized(head, Art.Get(_won ? "i_corona" : "i_calavera"), 0, -110, 170, 170, 20, true);
            var t = new Txt(head, _won ? "¡VICTORIA!" : "DERROTA", 0, 40, 150, _won ? D.Gold : D.C("ff7a7a"), Align.Center, 21, true, 0, true, D.C("2a1008"));
            if (_won) t.SetGlyphColors(i => Color.Lerp(D.C("fff1a0"), D.C("ffa020"), (i % 8) / 7f));
            G.Sfx.Play(_won ? Snd.Victory : Snd.Defeat);
            if (_won)
            {
                G.Flash(D.C("fff0b0", 0.6f), 0.5f);
                for (int i = 0; i < 6; i++)
                    G.Fx.Burst(new Vector2(200 + i * 300, -20), 30, Pfx.Confetti.With(Pfx.ConfettiColors[i], Pfx.ConfettiColors[(i + 3) % 8]).Angles(230, 310).Faster(0.6f));
            }
            yield return Tw.Scale(head, 0.3f, 1f, 0.6f, Ease.OutElastic);

            // resumen de la partida
            var panel = Gfx.Group(Root, "resumen", D.W / 2, 600);
            Gfx.Nine(panel, Art.Panel, 0, 0, 820, 400, 30, true);
            new Txt(panel, $"Rondas: {_m.Round}   ·   Ganadas: {me.Wins}   ·   Vidas: {me.Lives}", 0, -150, 30, D.White, Align.Center, 32, true, 0, true);
            int i2 = 0;
            foreach (var s in me.Loadout.Slots)
            {
                float x = -270 + i2 * 180;
                i2++;
                if (s == null) continue;
                var cv = new CardView(panel, s.Id, s.Stars, 0, 0, 40 + i2 * 30, false);
                cv.Root.localPosition = D.L(x, 10);
                cv.Scale(0.42f);
            }
            Gfx.Sized(panel, Art.Get("i_trofeo"), -120, 145, 86, 86, 33, true);
            _trophies = new Txt(panel, _before.ToString(), -60, 145, 60, D.Gold, Align.Left, 33, true, 0, true);
            var dt = new Txt(panel, (delta >= 0 ? "+" : "") + delta, 220, 145, 46, delta >= 0 ? D.C("7dff8a") : D.C("ff7a7a"), Align.Center, 33, true, 0, true);
            yield return new WaitForSeconds(0.5f);

            // cuenta de trofeos
            float e = 0;
            while (e < 1.1f)
            {
                e += Time.deltaTime;
                int val = Mathf.RoundToInt(Mathf.Lerp(_before, _after, Ease.OutCubic(e / 1.1f)));
                if (_trophies.Text != val.ToString()) { _trophies.Set(val.ToString()); G.Sfx.Play(Snd.Tick, 0.4f, 0.04f); }
                yield return null;
            }
            _trophies.Set(_after.ToString());
            G.Sfx.Play(Snd.Coin);
            int lgAfter = Leagues.Of(_after);
            if (lgAfter != lgBefore)
            {
                bool up = lgAfter > lgBefore;
                G.Sfx.Play(up ? Snd.Upgrade : Snd.RoundLose);
                if (up) G.Fx.Burst(new Vector2(D.W / 2, 860), 40, Pfx.Magic(Leagues.Colors[lgAfter]).Bigger(1.6f));
                Run(Banner.Show(Root, (up ? "¡Asciendes a " : "Bajas a ") + "Liga " + Leagues.Names[lgAfter] + (up ? "!" : ""), up ? "oro" : "roja", 870, 1.6f, 56));
                yield return new WaitForSeconds(2.2f);
            }

            _again = new Button(Root, "Jugar otra vez", D.W / 2 - 220, 960, 400, 110, "verde", 300, 38) { Hotkey = K.Enter };
            _menu = new Button(Root, "Menú", D.W / 2 + 220, 960, 300, 110, "azul", 300, 38) { Hotkey = K.Esc };
            G.Capture("resultado");
        }

        public override void Tick(float dt)
        {
            _time += dt;
            if (_won)
            {
                _confetti -= dt;
                if (_confetti <= 0)
                {
                    _confetti = 0.12f;
                    var c = Pfx.ConfettiColors[Random.Range(0, Pfx.ConfettiColors.Length)];
                    G.Fx.Emit(new Vector2(Random.Range(0, D.W), -10), new Vector2(Random.Range(-60, 60), Random.Range(80, 200)), Pfx.Confetti.With(c, c));
                }
            }
            if (_again != null && _again.Tick(G, dt))
            {
                var r = new System.Random();
                int lg = Leagues.Of(G.Trophies);
                G.Go(new DraftScreen(new Match(Leagues.DifficultyOf(lg), r.Next(1, int.MaxValue), Leagues.RandomRival(r))));
            }
            if (_menu != null && _menu.Tick(G, dt)) G.Go(new TitleScreen());

            if (G.AutoPlay && _menu != null)
            {
                _auto += dt;
                if (_auto > 1.5f) { Debug.Log("[Pacto] Prueba automática terminada"); G.Quit(); _auto = -999; }
            }
        }
    }
}
