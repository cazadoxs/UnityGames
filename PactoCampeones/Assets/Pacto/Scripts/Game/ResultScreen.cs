using System.Collections;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Fin de la partida: victoria o derrota, trofeos que suben o bajan y cambio de liga.</summary>
    public sealed class ResultScreen : GameScreen
    {
        readonly Session _s;
        readonly Match _m;
        Button _again, _menu;
        Txt _trophies;
        bool _won;
        float _time, _confetti, _auto;
        int _before, _after;
        SpriteRenderer _rays;

        public ResultScreen(Session s) { _s = s; _m = s.M; }

        public override void Enter()
        {
            // en el modo a dos "ganar" es que gane alguien: celebramos siempre
            _won = _s.Mode == Mode.Local ? _m.Winner.HasValue : _m.Winner == _s.Me;
            var me = _m.P(_s.Me);
            _before = G.Trophies;
            int lgBefore = Leagues.Of(_before);
            int delta = 0;
            if (_s.Ranked)
            {
                delta = Leagues.Delta(_won, me.Lives, lgBefore);
                _after = Mathf.Max(0, _before + delta);
                G.Trophies = _after;
                G.Played++;
                if (_won) G.Won++;
            }
            else _after = _before;
            _s.Net?.Dispose();

            G.Sfx.Music("menu");
            Gfx.Spr(Root, Art.Get(_won ? "bg_menu" : "bg_taberna"), D.W / 2, D.H / 2, 0, 1, "fondo");
            Gfx.Rect(Root, 0, 0, D.W, D.H, new Color(0.05f, 0.02f, 0.1f, 0.5f), 1);
            _rays = Gfx.Sized(Root, Art.Glow, D.W / 2, 100, 260, 260, 5, false, "rayos");
            _rays.sharedMaterial = Art.Additive;
            _rays.color = _won ? D.C("ffc040", 0.55f) : D.C("6040a0", 0.5f);

            Run(Show(lgBefore, delta));
        }

        IEnumerator Show(int lgBefore, int delta)
        {
            var me = _m.P(_s.Me);
            int bestBefore = G.Best;
            var head = Gfx.Group(Root, "titulo", D.W / 2, 100);
            Gfx.Spr(head, Art.Get(_won ? "i_corona" : "i_calavera"), 0, -34, 20, 3, "icono", true);
            string headline = _s.Mode == Mode.Local ? (_m.Winner.HasValue ? "¡GANA " + _s.Label(_m.Winner.Value) + "!" : "EMPATE") : _won ? "¡VICTORIA!" : "DERROTA";
            if (_s.Mode == Mode.Local && _m.Winner.HasValue) me = _m.P(_m.Winner.Value);
            var t = new Txt(head, headline, 0, 16, 3, _won ? D.Gold : D.C("ff7a7a"), Align.Center, 21, true, 0, true, D.C("2a1008"));
            if (_won) t.SetGlyphColors(i => (i % 2 == 0) ? D.C("fff1a0") : D.C("ffb030"));
            G.Sfx.Play(_won ? Snd.Victory : Snd.Defeat);
            if (_won)
            {
                G.Flash(D.C("fff0b0", 0.6f), 0.5f);
                for (int i = 0; i < 6; i++)
                    G.Fx.Burst(new Vector2(20 + i * 46, -6), 20, Pfx.Confetti.With(Pfx.ConfettiColors[i], Pfx.ConfettiColors[(i + 3) % 8]).Angles(240, 300));
            }
            yield return Tw.Scale(head, 0.3f, 1f, 0.5f, k => Ease.OutBack(k, 2f));
            head.localScale = Vector3.one;

            // resumen de la partida
            var panel = Gfx.Group(Root, "resumen", D.W / 2, 250);
            Gfx.Nine(panel, Art.Panel, 0, 0, 258, 170, 30, true);
            new Txt(panel, $"RONDAS {_m.Round} - GANADAS {me.Wins} - VIDAS {me.Lives}", 0, -70, 1, D.White, Align.Center, 32, true, 0, true);
            new Txt(panel, _s.Mode == Mode.Local ? "MAZO GANADOR" : "TU MAZO FINAL", 0, -56, 1, D.Gold, Align.Center, 32, true, 0, true);
            int i2 = 0;
            foreach (var s in me.Loadout.Slots)
            {
                float x = -93 + i2 * 62;
                i2++;
                if (s == null) continue;
                var cv = new CardView(panel, s.Id, s.Stars, 0, 0, 40 + i2 * 30, false);
                cv.Root.localPosition = D.L(x, -4);
            }
            if (!_s.Ranked)
            {
                new Txt(panel, _s.Mode == Mode.Local ? "PARTIDA AMISTOSA A DOS" : "PARTIDA EN RED (SIN TROFEOS)", 0, 60, 1, D.C("d8ccf4"), Align.Center, 33, true, 0, true);
                yield return new WaitForSeconds(0.6f);
                ShowButtons();
                yield break;
            }
            Gfx.Spr(panel, Art.Get("i_trofeo"), -40, 60, 33, 2, "trofeo", true);
            _trophies = new Txt(panel, _before.ToString(), -24, 60, 2, D.Gold, Align.Left, 33, true, 0, true);
            new Txt(panel, (delta >= 0 ? "+" : "") + delta, 90, 60, 2, delta >= 0 ? D.C("7dff8a") : D.C("ff7a7a"), Align.Center, 33, true, 0, true);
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
                if (up) G.Fx.Burst(new Vector2(D.W / 2, 360), 30, Pfx.Magic(Leagues.Colors[lgAfter]));
                Run(Banner.Show(Root, (up ? "¡SUBES A " : "BAJAS A ") + "LIGA " + Leagues.Names[lgAfter] + (up ? "!" : ""), up ? "oro" : "rojo", 360, 1.6f, 1));
                yield return new WaitForSeconds(2.2f);
            }

            // récord nuevo: nueva copa, nueva arena y quizá un líder nuevo
            G.Best = _after;
            int lgBest0 = Leagues.Of(bestBefore), lgBest1 = Leagues.Of(G.Best);
            if (lgBest1 > lgBest0)
            {
                G.Sfx.Play(Snd.Victory);
                G.Flash(D.C("fff0b0", 0.5f), 0.4f);
                Run(Banner.Show(Root, "¡NUEVA COPA: LIGA " + Leagues.Names[lgBest1] + "!", "oro", 330, 1.6f, 1, "ARENA: " + Atlas.Map(Atlas.MapOfLeague(lgBest1)).Name.ToUpperInvariant()));
                yield return new WaitForSeconds(2.1f);
                foreach (var ld in Atlas.Leaders)
                    if (ld.Unlock > bestBefore && ld.Unlock <= G.Best)
                    {
                        G.Sfx.Play(Snd.Summon);
                        var face = Gfx.Spr(Root, Art.Get("l_" + ld.Id), D.W / 2, 330, 2300, 3, "nuevo_lider");
                        G.Fx.Burst(new Vector2(D.W / 2, 330), 30, Pfx.Magic(D.FactionColor(ld.Faction)).At(2301));
                        Run(Banner.Show(Root, "¡NUEVO LÍDER: " + ld.Name.ToUpperInvariant() + "!", "morado", 380, 1.8f, 1, "PODER: " + ld.Power.ToUpperInvariant()));
                        yield return new WaitForSeconds(2.3f);
                        Object.Destroy(face.gameObject);
                    }
            }
            ShowButtons();
            G.Capture("resultado");
        }

        void ShowButtons()
        {
            string again = _s.Mode == Mode.Local ? "REVANCHA" : _s.Mode == Mode.Red ? "OTRA EN RED" : "JUGAR OTRA VEZ";
            _again = new Button(Root, again, D.W / 2, 392, 170, 28, "verde", 300, 1) { Hotkey = K.Enter };
            _menu = new Button(Root, "MENÚ", D.W / 2, 428, 120, 24, "azul", 300, 1) { Hotkey = K.Esc };
        }

        GameScreen Again()
        {
            switch (_s.Mode)
            {
                case Mode.Local:
                    return new DraftScreen(Session.NewLocal(_m.P(Team.Player).Leader ?? LeaderId.Ayla, _m.P(Team.Enemy).Leader ?? LeaderId.Bruno, _m.Map), Team.Player);
                case Mode.Red:
                    return new NetScreen();
                default:
                    return new DraftScreen(Session.NewRanked(), Team.Player);
            }
        }

        public override void Tick(float dt)
        {
            _time += dt;
            if (_rays != null) _rays.transform.localScale = Vector3.one * (1 + 0.05f * Mathf.Sin(_time * 2));
            if (_won)
            {
                _confetti -= dt;
                if (_confetti <= 0)
                {
                    _confetti = 0.12f;
                    var c = Pfx.ConfettiColors[Random.Range(0, Pfx.ConfettiColors.Length)];
                    G.Fx.Emit(new Vector2(Random.Range(0, D.W), -4), new Vector2(Random.Range(-12, 12), Random.Range(20, 50)), Pfx.Confetti.With(c, c));
                }
            }
            if (_again != null && _again.Tick(G, dt)) G.Go(Again());
            if (_menu != null && _menu.Tick(G, dt)) G.Go(new TitleScreen());

            if (G.AutoPlay && _menu != null)
            {
                _auto += dt;
                if (_auto > 1.5f) { Debug.Log("[Pacto] Prueba automática terminada"); G.Quit(); _auto = -999; }
            }
        }
    }
}
