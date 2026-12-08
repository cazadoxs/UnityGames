using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Menú principal: fondo al atardecer, título animado, campeones desfilando, liga y botones.</summary>
    public sealed class TitleScreen : GameScreen
    {
        Button _play, _help, _quit, _speed;
        Transform _title;
        readonly List<(Transform t, float phase, float baseY)> _heroes = new List<(Transform, float, float)>();
        float _time, _fireflies, _auto;

        public override void Enter()
        {
            G.Sfx.Music("menu");
            Gfx.Spr(Root, Art.Get("bg_menu"), D.W / 2, D.H / 2, 0, 1, "fondo");
            var v = Gfx.Sized(Root, Art.Get("ui_vineta"), D.W / 2, D.H / 2, D.W, D.H, 5, false, "vineta");
            v.color = new Color(1, 1, 1, 0.8f);

            // título
            _title = Gfx.Group(Root, "titulo", D.W / 2, 190);
            var glow = Gfx.Sized(_title, Art.Glow, 0, 0, 1500, 420, 20, true);
            glow.sharedMaterial = Art.Additive;
            glow.color = D.C("ffb040", 0.35f);
            new Txt(_title, "PACTO DE", 0, -78, 64, D.C("fff1c8"), Align.Center, 30, true, 0, true);
            var big = new Txt(_title, "CAMPEONES", 0, 26, 150, D.Gold, Align.Center, 30, true, 0, true, D.C("3a1a08"));
            big.SetGlyphColors(i => Color.Lerp(D.C("fff1a0"), D.C("ffa020"), (i % 9) / 8f));
            new Txt(_title, "Elige. Mejora. Vence.", 0, 130, 34, D.C("e8dcff"), Align.Center, 30, true, 0, true);

            // campeones en fila, encima de una sombra
            var ids = new[] { CardId.GuardianRoca, CardId.Piromante, CardId.Asesina, CardId.BrujaEscarcha, CardId.CaballeroBrasa, CardId.Nigromante, CardId.Druida, CardId.GolemHielo };
            for (int i = 0; i < ids.Length; i++)
            {
                float x = 250 + i * 203 + (i >= 4 ? 0 : 0);
                float y = 1000 + (i % 2) * 22;
                var sh = Gfx.Sized(Root, Art.Get("ui_sombra"), x, y - 6, 170, 46, 40 + i * 2);
                sh.color = new Color(0, 0, 0, 0.5f);
                var u = Gfx.Spr(Root, Art.Unit(ids[i]), x, y, 41 + i * 2, 1.05f, ids[i].ToString());
                if (i >= 4) u.flipX = true;
                _heroes.Add((u.transform, i * 0.8f, y));
            }

            // panel de liga
            int tr = G.Trophies, lg = Leagues.Of(tr);
            var panel = Gfx.Group(Root, "liga", D.W / 2, 395);
            Gfx.Nine(panel, Art.Panel, 0, 0, 640, 150, 100, true);
            Gfx.Sized(panel, Art.Get("i_trofeo"), -250, 0, 104, 104, 102, true);
            new Txt(panel, "Liga " + Leagues.Names[lg], -180, -36, 42, Leagues.Colors[lg], Align.Left, 103, true, 0, true);
            new Txt(panel, tr + " trofeos", 270, -36, 32, D.White, Align.Right, 103, true, 0, true);
            float prog = Leagues.Progress(tr);
            Gfx.Nine(panel, Art.Bar, 45, 22, 450, 30, 102, true).color = new Color(0.1f, 0.06f, 0.2f, 1);
            if (prog > 0.02f)
            {
                var fill = Gfx.Nine(panel, Art.BarShine, 45 - 225 + 225 * prog, 22, Mathf.Max(24, 450 * prog), 30, 103, true);
                fill.color = Leagues.Colors[lg];
            }
            string next = lg < Leagues.Names.Length - 1 ? $"{Leagues.Min[lg + 1] - tr} para {Leagues.Names[lg + 1]}" : "¡Liga máxima!";
            new Txt(panel, next, 45, 56, 22, D.C("d8ccf4"), Align.Center, 103, true, 0, true);

            _play = new Button(Root, "JUGAR", D.W / 2, 560, 420, 120, "verde", 300, 58) { Hotkey = K.Enter };
            _help = new Button(Root, "Cómo jugar", D.W / 2 - 150, 700, 280, 96, "azul", 300, 34);
            _quit = new Button(Root, "Salir", D.W / 2 + 150, 700, 280, 96, "rojo", 300, 34) { Hotkey = K.Esc };
            _speed = new Button(Root, "", 1780, 60, 220, 80, "morado", 300, 26);
            UpdateSpeedLabel();

            new Txt(Root, $"Partidas {G.Played} · Victorias {G.Won}", 30, 1060, 22, D.C("d8ccf4", 0.8f), Align.Left, 300);
            new Txt(Root, "F2: silencio", D.W - 30, 1060, 22, D.C("d8ccf4", 0.8f), Align.Right, 300);
            Run(Intro());
        }

        void UpdateSpeedLabel() => _speed.SetText(G.FastBattles ? "Combate x2" : "Combate x1");

        IEnumerator Intro()
        {
            yield return Tw.Scale(_title, 0.6f, 1f, 0.6f);
            G.Sfx.Play(Snd.Sparkle, 0.6f);
            G.Fx.Burst(D.FromWorld(_title.position), 30, Pfx.Magic(D.Gold).Bigger(1.5f).At(60));
        }

        public override void Tick(float dt)
        {
            _time += dt;
            foreach (var (t, ph, by) in _heroes)
            {
                float b = Mathf.Abs(Mathf.Sin(_time * 2.2f + ph)) * 8;
                t.position = D.P(D.FromWorld(t.position).x, by - b);
                float sq = 1 + Mathf.Sin(_time * 4.4f + ph * 2) * 0.02f;
                t.localScale = new Vector3(1.05f / sq, 1.05f * sq, 1);
            }
            _title.rotation = Quaternion.Euler(0, 0, Mathf.Sin(_time * 1.3f) * 1.2f);

            _fireflies -= dt;
            if (_fireflies <= 0)
            {
                _fireflies = 0.18f;
                G.Fx.Emit(new Vector2(Random.Range(0, D.W), Random.Range(500, 1000)), Random.insideUnitCircle * 20, Pfx.Firefly);
            }

            if (_play.Tick(G, dt)) G.Go(new DraftScreen(NewMatch()));
            if (_help.Tick(G, dt)) G.Go(new HelpScreen());
            if (_quit.Tick(G, dt)) G.Quit();
            if (_speed.Tick(G, dt)) { G.FastBattles = !G.FastBattles; UpdateSpeedLabel(); }

            if (G.AutoPlay)
            {
                _auto += dt;
                if (_auto > 1.2f && !G.Transitioning)
                {
                    G.Capture("titulo");
                    G.Go(new DraftScreen(NewMatch()));
                    _auto = -999;
                }
            }
        }

        Match NewMatch()
        {
            var r = new System.Random();
            int lg = Leagues.Of(G.Trophies);
            return new Match(Leagues.DifficultyOf(lg), r.Next(1, int.MaxValue), Leagues.RandomRival(r));
        }
    }

    /// <summary>Reglas en tres paneles.</summary>
    public sealed class HelpScreen : GameScreen
    {
        Button _back;

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_draft"), D.W / 2, D.H / 2, 0, 1, "fondo");
            new Txt(Root, "CÓMO JUGAR", D.W / 2, 90, 80, D.Gold, Align.Center, 50);
            Panel(330, "1. El draft", "i_cambiar",
                "Cada ronda eliges 3 veces una carta entre 3. Tu mazo tiene 4 huecos. Si coges una carta que ya tienes, sube de estrella (hasta 3) y se hace mucho más fuerte. Con el mazo lleno, al coger otra distinta eliges cuál sustituir.");
            Panel(960, "2. El combate", "i_espadas",
                "Tus campeones luchan solos. Los tanques y luchadores van delante; magos, tiradores y apoyos detrás. Cada ataque llena su maná y, al llenarse, lanzan su habilidad. Los hechizos actúan por su cuenta.");
            Panel(1590, "3. Vidas y ligas", "i_corazon",
                "Empezáis con 5 vidas. Quien pierde un combate pierde 1 (o 2 si el rival acaba con 3 o más unidades vivas). Si pierdes una ronda, la siguiente tienes remontada: una opción extra y un cambio de cartas. ¡Gana trofeos para subir de liga!");

            new Txt(Root, "Sinergias: 2 cartas de la misma facción activan un bonus; 4, el bonus mayor.", D.W / 2, 850, 30, D.White, Align.Center, 50);
            float x = 330;
            foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
            {
                Gfx.Sized(Root, Art.Emblem(f), x - 150, 920, 60, 60, 50);
                new Txt(Root, Cards.FactionName(f) + ": " + Cards.SynergyDesc(f, 1), x - 110, 920, 22, D.FactionColor(f), Align.Left, 50, true, 360);
                x += 420;
            }
            _back = new Button(Root, "Volver", D.W / 2, 1010, 300, 90, "azul", 300, 36) { Hotkey = K.Esc };
        }

        void Panel(float x, string title, string icon, string body)
        {
            var g = Gfx.Group(Root, "panel", x, 500);
            Gfx.Nine(g, Art.Panel, 0, 0, 560, 520, 40, true);
            Gfx.Sized(g, Art.Get(icon), 0, -180, 110, 110, 42, true);
            new Txt(g, title, 0, -95, 44, D.Gold, Align.Center, 43, true, 0, true);
            new Txt(g, body, 0, 70, 27, D.White, Align.Center, 43, false, 480, true);
        }

        public override void Tick(float dt)
        {
            if (_back.Tick(G, dt)) G.Go(new TitleScreen());
        }
    }
}
