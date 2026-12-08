using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Menú principal: castillo al anochecer, título, campeones, liga y botones.</summary>
    public sealed class TitleScreen : GameScreen
    {
        Button _play, _cards, _help, _quit;
        Transform _title;
        readonly List<(SpriteRenderer sr, CardId id, float phase)> _anim = new List<(SpriteRenderer, CardId, float)>();
        readonly List<(Transform t, float phase, float baseY, float x)> _heroes = new List<(Transform, float, float, float)>();
        float _time, _fireflies, _auto;

        public override void Enter()
        {
            G.Sfx.Music("menu");
            Gfx.Spr(Root, Art.Get("bg_menu"), D.W / 2, D.H / 2, 0, 1, "fondo");

            _title = Gfx.Group(Root, "titulo", D.W / 2, 92);
            var glow = Gfx.Sized(_title, Art.Glow, 0, 0, 260, 90, 20, true);
            glow.sharedMaterial = Art.Additive;
            glow.color = D.C("ffb040", 0.35f);
            new Txt(_title, "PACTO DE", 0, -24, 2, D.C("fff1c8"), Align.Center, 30, true, 0, true);
            var big = new Txt(_title, "CAMPEONES", 0, 2, 3, D.Gold, Align.Center, 30, true, 0, true, D.C("3a1a08"));
            big.SetGlyphColors(i => i % 2 == 0 ? D.C("fff1a0") : D.Gold);
            new Txt(_title, "ELIGE. MEJORA. VENCE.", 0, 26, 1, D.C("e8dcff"), Align.Center, 30, true, 0, true);

            var ids = new[] { CardId.GuardianRoca, CardId.Piromante, CardId.Asesina, CardId.BrujaEscarcha, CardId.LoboAlba, CardId.Nigromante };
            for (int i = 0; i < ids.Length; i++)
            {
                float x = 30 + i * 42;
                float y = 404 + (i % 2) * 8;
                var sh = Gfx.Spr(Root, Art.Get("ui_sombra"), x, y, 40 + i * 2, 1);
                sh.color = new Color(0, 0, 0, 0.4f);
                var u = Gfx.Spr(Root, i % 2 == 0 ? Art.UnitFront(ids[i]) : Art.UnitFrame(ids[i], Team.Enemy, 0), x, y, 41 + i * 2, 1, ids[i].ToString());
                _heroes.Add((u.transform, i * 0.7f, y, x));
                if (i % 2 == 1) _anim.Add((u, ids[i], i * 0.7f));
            }

            int tr = G.Trophies, lg = Leagues.Of(tr);
            var panel = Gfx.Group(Root, "liga", D.W / 2, 168);
            Gfx.Nine(panel, Art.Panel, 0, 0, 200, 48, 100, true);
            Gfx.Spr(panel, Art.Get("i_trofeo"), -84, -8, 102, 1, "trofeo", true);
            new Txt(panel, "LIGA " + Leagues.Names[lg], -72, -10, 1, Leagues.Colors[lg], Align.Left, 103, true, 0, true);
            new Txt(panel, tr.ToString(), 90, -10, 1, D.White, Align.Right, 103, true, 0, true);
            float prog = Leagues.Progress(tr);
            Gfx.Rect(panel, -88, 2, 176, 6, D.Ink, 102, true);
            if (prog > 0) Gfx.Rect(panel, -87, 3, Mathf.Max(1, 174 * prog), 4, Leagues.Colors[lg], 103, true);
            string next = lg < Leagues.Names.Length - 1 ? $"{Leagues.Min[lg + 1] - tr} PARA {Leagues.Names[lg + 1]}" : "¡LIGA MÁXIMA!";
            new Txt(panel, next, 0, 15, 1, D.C("d8ccf4"), Align.Center, 103, true, 0, true);

            _play = new Button(Root, "JUGAR", D.W / 2, 222, 140, 30, "verde", 300, 2) { Hotkey = K.Enter };
            _cards = new Button(Root, "CARTAS", D.W / 2, 256, 120, 22, "oro", 300);
            _help = new Button(Root, "CÓMO JUGAR", D.W / 2, 282, 120, 22, "azul", 300);
            _quit = new Button(Root, "SALIR", D.W / 2, 308, 120, 22, "rojo", 300) { Hotkey = K.Esc };

            new Txt(Root, $"PARTIDAS {G.Played}  VICTORIAS {G.Won}", D.W / 2, 470, 1, D.C("d8ccf4"), Align.Center, 300);
            Run(Intro());
        }

        IEnumerator Intro()
        {
            float e = 0;
            while (e < 0.5f)
            {
                e += Time.deltaTime;
                _title.position = D.P(D.W / 2, Mathf.Lerp(-40, 92, Ease.OutBack(e / 0.5f)));
                yield return null;
            }
            G.Sfx.Play(Snd.Sparkle, 0.6f);
            G.Shake(0.15f, 2);
            G.Fx.Burst(new Vector2(D.W / 2, 92), 30, Pfx.Magic(D.Gold).At(60));
        }

        public override void Tick(float dt)
        {
            _time += dt;
            foreach (var (t, ph, by, x) in _heroes)
            {
                float b = Mathf.Abs(Mathf.Sin(_time * 3f + ph)) * 3;
                t.position = D.P(x, by - b);
            }
            foreach (var (sr, id, ph) in _anim) sr.sprite = Art.UnitFrame(id, Team.Enemy, (int)(_time * 2.5f + ph) % 2);

            _fireflies -= dt;
            if (_fireflies <= 0)
            {
                _fireflies = 0.2f;
                G.Fx.Emit(new Vector2(Random.Range(0, D.W), Random.Range(330, 470)), Random.insideUnitCircle * 4, Pfx.Firefly);
            }

            if (_play.Tick(G, dt)) G.Go(new DraftScreen(NewMatch()));
            if (_help.Tick(G, dt)) G.Go(new HelpScreen());
            if (_cards.Tick(G, dt)) G.Go(new CollectionScreen());
            if (_quit.Tick(G, dt)) G.Quit();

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

        internal static Match NewMatch()
        {
            var r = new System.Random();
            int lg = Leagues.Of(GameRoot.Instance.Trophies);
            return new Match(Leagues.DifficultyOf(lg), r.Next(1, int.MaxValue), Leagues.RandomRival(r));
        }
    }

    /// <summary>Reglas del juego, en una sola columna.</summary>
    public sealed class HelpScreen : GameScreen
    {
        Button _back;

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_taberna"), D.W / 2, D.H / 2, 0, 1, "fondo");
            new Txt(Root, "CÓMO JUGAR", D.W / 2, 22, 2, D.Gold, Align.Center, 50);
            float y = 50;
            y = Block(y, "i_cambiar", "DRAFT", "Cada ronda eliges 3 veces una carta entre 3. Tu mazo tiene 4 huecos. Si repites una carta, sube de estrella (hasta 3). Con el mazo lleno, eliges qué carta sustituir.");
            y = Block(y, "i_espada", "COMBATE", "Tus tropas suben solas por el campo hacia la base rival y luchan sin que intervengas. Al llenar el maná lanzan su habilidad. Las cartas de grupo sacan varias tropas y las armas y hechizos actúan por su cuenta.");
            y = Block(y, "i_corazon", "VIDAS", "Empezáis con 5. Quien pierde un combate pierde 1 (o 2 si el rival acaba con 3 o más tropas vivas). Si pierdes una ronda, en la siguiente tienes remontada: una opción más y un cambio de cartas.");
            y = Block(y, "i_trofeo", "SINERGIAS Y LIGAS", "2 cartas de la misma facción dan un bonus; 4, el bonus grande. Gana trofeos para subir de Bronce a Maestro.");
            _back = new Button(Root, "VOLVER", D.W / 2, 452, 110, 24, "azul", 300) { Hotkey = K.Esc };
        }

        float Block(float y, string icon, string title, string body)
        {
            var t = new Txt(Root, body, D.W / 2, 0, 1, D.White, Align.Center, 43, false, 236);
            float h = t.Height + 32;
            Gfx.Nine(Root, Art.Panel, D.W / 2, y + h / 2, 254, h, 40);
            Gfx.Spr(Root, Art.Get(icon), 24, y + 12, 42);
            new Txt(Root, title, 36, y + 12, 1, D.Gold, Align.Left, 43);
            t.SetPos(D.W / 2, y + 24 + t.Height / 2);
            return y + h + 8;
        }

        public override void Tick(float dt)
        {
            if (_back.Tick(G, dt)) G.Go(new TitleScreen());
        }
    }
}
