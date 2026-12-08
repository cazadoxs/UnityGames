using System;
using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using Pacto.Net;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Pacto.Game
{
    /// <summary>Selección de líder: 6 personajes con su poder; los bloqueados piden un récord de trofeos.</summary>
    public sealed class LeaderScreen : GameScreen
    {
        readonly string _title;
        readonly bool _anyUnlocked;
        readonly Func<LeaderId, GameScreen> _next;
        readonly List<(Transform root, LeaderDef ld, SpriteRenderer glow, bool open)> _cards = new List<(Transform, LeaderDef, SpriteRenderer, bool)>();
        LeaderId _sel;
        Txt _name, _power, _desc, _style;
        SpriteRenderer _bigFace;
        Button _ok, _back;
        float _time;

        /// <param name="next">Pantalla a la que ir con el líder elegido.</param>
        public LeaderScreen(string title, bool anyUnlocked, Func<LeaderId, GameScreen> next)
        {
            _title = title;
            _anyUnlocked = anyUnlocked;
            _next = next;
        }

        bool Open(LeaderDef ld) => G.Unlocked(ld.Id);

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_taberna"), D.W / 2, D.H / 2, 0, 1, "fondo");
            Gfx.Rect(Root, 0, 0, D.W, D.H, new Color(0.04f, 0.02f, 0.08f, 0.45f), 1);
            new Txt(Root, _title, D.W / 2, 18, 2, D.Gold, Align.Center, 50, false, 0, true, D.C("3a1a08"));
            _sel = G.Leader;
            for (int i = 0; i < Atlas.Leaders.Length; i++)
            {
                var ld = Atlas.Leaders[i];
                bool open = Open(ld);
                float x = i % 2 == 0 ? 70 : 200, y = 74 + (i / 2) * 84;
                var g = Gfx.Group(Root, "lider_" + ld.Name, x, y);
                var fc = D.FactionColor(ld.Faction);
                var glow = Gfx.Sized(g, Art.Glow, 0, -4, 120, 100, 60, true);
                glow.sharedMaterial = Art.Additive;
                glow.color = Color.clear;
                var panel = Gfx.Nine(g, open ? Art.Panel : Art.PanelDark, 0, 0, 124, 78, 61, true);
                if (open) panel.color = Color.Lerp(Color.white, fc, 0.35f);
                var face = Gfx.Spr(g, Art.Get("l_" + ld.Id), -32, -6, 62, 1.5f, "retrato", true);
                if (!open) face.color = new Color(0.12f, 0.1f, 0.18f);
                new Txt(g, ld.Name.ToUpperInvariant(), 26, -26, 1, open ? D.Gold : D.Grey, Align.Center, 63, true, 0, true);
                if (open)
                {
                    new Txt(g, ld.Power.ToUpperInvariant(), 26, -12, 1, fc, Align.Center, 63, true, 60, true);
                    Gfx.Spr(g, Art.Emblem(ld.Faction), 26, 16, 63, 1, "faccion", true);
                }
                else
                {
                    Gfx.Spr(g, Art.Get("i_trofeo"), 10, 4, 63, 1, "trofeo", true);
                    new Txt(g, ld.Unlock.ToString(), 20, 2, 1, D.White, Align.Left, 63, true, 0, true);
                    new Txt(g, "BLOQUEADO", 26, 18, 1, D.C("ff9a9a"), Align.Center, 63, true, 0, true);
                }
                _cards.Add((g, ld, glow, open));
            }
            if (!Open(Atlas.Leader(_sel))) _sel = LeaderId.Ayla;

            Gfx.Nine(Root, Art.PanelDark, D.W / 2, 362, 256, 82, 60);
            _bigFace = Gfx.Spr(Root, Art.Get("l_" + _sel), 36, 362, 62, 1.5f, "grande");
            _name = new Txt(Root, "", 66, 330, 1, D.Gold, Align.Left, 63);
            _style = new Txt(Root, "", D.W - 12, 330, 1, D.C("d8ccf4"), Align.Right, 63);
            _power = new Txt(Root, "", 66, 342, 1, D.White, Align.Left, 63);
            _desc = new Txt(Root, "", 66, 354, 1, D.C("e8dcff"), Align.Left, 63, false, 190);
            Show(_sel);

            _ok = new Button(Root, "ELEGIR", 180, 446, 110, 28, "verde", 300, 1) { Hotkey = K.Enter };
            _back = new Button(Root, "VOLVER", 70, 446, 90, 24, "azul", 300) { Hotkey = K.Esc };
        }

        void Show(LeaderId id)
        {
            _sel = id;
            var ld = Atlas.Leader(id);
            _bigFace.sprite = Art.Get("l_" + id);
            _name.Set(ld.Name + ", " + ld.Title);
            _style.Set(DraftAI.StyleName(id));
            _power.Set("PODER: " + ld.Power);
            _power.SetColor(D.FactionColor(ld.Faction));
            _desc.Set(ld.PowerDesc);
        }

        public override void Tick(float dt)
        {
            _time += dt;
            var m = G.Mouse;
            foreach (var (root, ld, glow, open) in _cards)
            {
                var c = Gfx.Pos(root);
                bool hover = Mathf.Abs(m.x - c.x) <= 62 && Mathf.Abs(m.y - c.y) <= 39;
                var fc = D.FactionColor(ld.Faction);
                float a = ld.Id == _sel ? 0.6f + 0.2f * Mathf.Sin(_time * 4) : hover && open ? 0.3f : 0;
                glow.color = new Color(fc.r, fc.g, fc.b, a);
                root.localScale = Vector3.one * (ld.Id == _sel ? 1.04f : 1);
                if (hover && G.Click)
                {
                    G.ConsumeClick();
                    if (open)
                    {
                        Show(ld.Id);
                        G.Sfx.Play(Snd.Pick);
                        G.Fx.Burst(c, 14, Pfx.Magic(fc).At(70));
                    }
                    else
                    {
                        G.Sfx.Play(Snd.Error);
                        Run(Tw.Pop(Root, "CONSIGUE " + ld.Unlock + " TROFEOS", c, 1, D.C("ff9a9a"), 1f));
                    }
                }
            }
            if (InputX.Down(K.Left) || InputX.Down(K.Right))
            {
                int dir = InputX.Down(K.Left) ? -1 : 1;
                for (int k = 1; k <= Atlas.Leaders.Length; k++)
                {
                    var cand = Atlas.Leaders[((int)_sel + dir * k + Atlas.Leaders.Length * 2) % Atlas.Leaders.Length];
                    if (Open(cand)) { Show(cand.Id); G.Sfx.Play(Snd.Hover); break; }
                }
            }
            if (_ok.Tick(G, dt)) G.Go(_next(_sel));
            if (_back.Tick(G, dt)) G.Go(new TitleScreen());
        }
    }

    /// <summary>
    /// Camino de ligas: de Bronce (abajo) a Maestro (arriba). Cada liga tiene su arena con sus reglas
    /// y desbloquea un líder. Las copas son las ligas que ya has alcanzado alguna vez.
    /// </summary>
    public sealed class LeagueRoadScreen : GameScreen
    {
        Button _back;
        Transform _marker;
        float _time, _markerY;

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_menu"), D.W / 2, D.H / 2, 0, 1, "fondo");
            Gfx.Rect(Root, 0, 0, D.W, D.H, new Color(0.04f, 0.02f, 0.08f, 0.55f), 1);
            new Txt(Root, "CAMINO DE LIGAS", D.W / 2, 14, 2, D.Gold, Align.Center, 50, false, 0, true, D.C("3a1a08"));
            int tr = G.Trophies, best = G.Best, cur = Leagues.Of(tr);
            int cups = Leagues.Of(best) + 1;
            new Txt(Root, $"TROFEOS {tr}  -  RÉCORD {best}  -  COPAS {cups}/{Leagues.Names.Length}", D.W / 2, 31, 1, D.C("d8ccf4"), Align.Center, 50);

            // camino que une las ligas
            for (int y = 70; y < 400; y += 6) Gfx.Rect(Root, 18, y, 3, 3, D.C("ffd24a", 0.5f), 5);

            for (int l = 0; l < Leagues.Names.Length; l++)
            {
                float y = RowY(l);
                bool reached = best >= Leagues.Min[l];
                var map = Atlas.Map(Atlas.MapOfLeague(l));
                var col = Leagues.Colors[l];
                var g = Gfx.Group(Root, "liga_" + l, D.W / 2 + 8, y);
                var panel = Gfx.Nine(g, reached ? Art.Panel : Art.PanelDark, 0, 0, 244, 70, 20, true);
                if (l == cur) panel.color = Color.Lerp(Color.white, col, 0.4f);
                // miniatura de la arena: una franja del fondo
                var thumb = Gfx.Spr(g, Art.Cut("bg_arena_" + map.Id, new Rect(0, 330, 270, 130), new Vector2(0.5f, 0.5f)), -76, 2, 21, 0.33f, "arena", true);
                if (!reached) thumb.color = new Color(0.25f, 0.22f, 0.32f);
                Gfx.Nine(g, Art.Get("ui_hueco", 3), -76, 2, 94, 46, 22, true);
                new Txt(g, "LIGA " + Leagues.Names[l].ToUpperInvariant(), -24, -24, 1, col, Align.Left, 23, true, 0, true);
                Gfx.Spr(g, Art.Get("i_trofeo"), 104, -24, 23, 1, "trofeo", true);
                new Txt(g, Leagues.Min[l].ToString(), 96, -24, 1, D.White, Align.Right, 23, true, 0, true);
                new Txt(g, map.Name.ToUpperInvariant(), -24, -11, 1, reached ? D.White : D.Grey, Align.Left, 23, true, 0, true);
                new Txt(g, map.Short, -24, 9, 1, reached ? D.C("e8dcff") : D.Grey, Align.Left, 23, true, 104, true);
                // líder que se desbloquea en esta liga
                foreach (var ld in Atlas.Leaders)
                    if (ld.Unlock == Leagues.Min[l] && ld.Unlock > 0)
                    {
                        var f = Gfx.Spr(g, Art.Get("l_" + ld.Id), 102, 10, 24, 1, "lider", true);
                        if (!reached) f.color = new Color(0.12f, 0.1f, 0.18f);
                        new Txt(g, reached ? ld.Name.ToUpperInvariant() : "?", 102, 30, 1, reached ? D.Gold : D.Grey, Align.Center, 25, true, 0, true);
                    }
                // copa en el camino
                var cup = Gfx.Spr(Root, Art.Get(reached ? "i_corona" : "i_estrella_vacia"), 20, y, 30, 1, "copa");
                if (reached) cup.color = col;
            }

            _markerY = RowY(cur);
            _marker = Gfx.Group(Root, "tu", 20, _markerY);
            var glow = Gfx.Sized(_marker, Art.Glow, 0, 0, 40, 40, 31, true);
            glow.sharedMaterial = Art.Additive;
            glow.color = D.C("7fd8ff", 0.7f);
            new Txt(_marker, "TÚ", 0, -16, 1, D.Cyan, Align.Center, 33, true, 0, true);

            _back = new Button(Root, "VOLVER", D.W / 2, 452, 110, 24, "azul", 300) { Hotkey = K.Esc };
        }

        static float RowY(int league) => 392 - league * 78;

        public override void Tick(float dt)
        {
            _time += dt;
            _marker.position = D.P(20, _markerY - Mathf.Abs(Mathf.Sin(_time * 3)) * 3);
            if (Random.value < 0.1f) G.Fx.Emit(new Vector2(Random.Range(0, D.W), Random.Range(60, 420)), Random.insideUnitCircle * 4, Pfx.Firefly);
            if (_back.Tick(G, dt)) G.Go(new TitleScreen());
        }
    }

    /// <summary>
    /// Partida en red local (LAN): uno crea la partida y el otro escribe su IP. No hace falta servidor:
    /// los dos ordenadores se hablan directamente por el puerto 7777.
    /// </summary>
    public sealed class NetScreen : GameScreen
    {
        enum St { Menu, Hosting, Typing, Joining }
        St _st;
        Button _host, _join, _connect, _back;
        readonly List<(Button b, char c)> _keys = new List<(Button, char)>();
        Txt _status, _ip, _info;
        Lockstep _net;
        string _typed;
        float _time;

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_taberna"), D.W / 2, D.H / 2, 0, 1, "fondo");
            Gfx.Rect(Root, 0, 0, D.W, D.H, new Color(0.04f, 0.02f, 0.08f, 0.5f), 1);
            new Txt(Root, "EN RED (LAN)", D.W / 2, 22, 2, D.Gold, Align.Center, 50, false, 0, true, D.C("3a1a08"));
            Gfx.Nine(Root, Art.Panel, D.W / 2, 92, 254, 80, 40);
            _info = new Txt(Root, "LOS DOS MÓVILES EN LA MISMA RED WIFI. UNO CREA LA PARTIDA Y EL OTRO SE UNE ESCRIBIENDO SU IP. CADA UNO JUEGA CON SU LÍDER.", D.W / 2, 92, 1, D.White, Align.Center, 43, false, 236);
            var ld = Atlas.Leader(G.Leader);
            Gfx.Spr(Root, Art.Get("l_" + ld.Id), 40, 164, 45, 1, "lider");
            new Txt(Root, "TU LÍDER: " + ld.Name.ToUpperInvariant() + " (" + ld.Power.ToUpperInvariant() + ")", 62, 164, 1, D.Gold, Align.Left, 45);

            _host = new Button(Root, "CREAR PARTIDA", D.W / 2, 212, 160, 28, "verde", 300, 1);
            _join = new Button(Root, "UNIRSE A UNA PARTIDA", D.W / 2, 248, 160, 24, "morado", 300);
            _ip = new Txt(Root, "", D.W / 2, 289, 2, D.White, Align.Center, 60);
            // teclado numérico en pantalla (en el móvil no hay teclado físico)
            string pad = "123456789.0<";
            for (int i = 0; i < pad.Length; i++)
            {
                char c = pad[i];
                var b = new Button(Root, c == '<' ? "BORRAR" : c.ToString(), 75 + (i % 3) * 60, 312 + (i / 3) * 26, 54, 22, c == '<' ? "rojo" : "morado", 300);
                b.SetActive(false);
                _keys.Add((b, c));
            }
            _connect = new Button(Root, "CONECTAR", 205, 420, 100, 24, "verde", 300) { Hotkey = K.Enter };
            _connect.SetActive(false);
            _status = new Txt(Root, "", D.W / 2, 282, 1, D.C("ffd080"), Align.Center, 60, false, 240);
            _back = new Button(Root, "VOLVER", 70, 452, 100, 24, "azul", 300) { Hotkey = K.Esc };
        }

        void ShowPad(bool on)
        {
            foreach (var (b, _) in _keys) b.SetActive(on);
            _connect.SetActive(on);
        }

        public override void Tick(float dt)
        {
            _time += dt;
            if (_back.Tick(G, dt))
            {
                _net?.Dispose();
                G.Go(new TitleScreen());
                return;
            }
            if (_host.Tick(G, dt) && _st != St.Hosting && _st != St.Joining)
            {
                // la arena es la de la liga más alta de quien crea la partida
                var map = Atlas.MapOfLeague(Leagues.Of(G.Best));
                _net = Lockstep.Host(new System.Random().Next(1, int.MaxValue), map, G.Leader, G.PlayerName);
                _st = St.Hosting;
                ShowPad(false);
                _ip.Set(string.Join(" / ", Lockstep.LocalAddresses()));
                _ip.SetColor(D.Cyan);
                _status.SetPos(D.W / 2, 320);
            }
            if (_join.Tick(G, dt) && _st != St.Hosting && _st != St.Joining)
            {
                _st = St.Typing;
                _typed = G.LastIp;
                ShowPad(true);
                _status.SetPos(D.W / 2, 268);
                _status.Set("ESCRIBE LA IP DEL OTRO MÓVIL U ORDENADOR");
            }

            if (_st == St.Typing)
            {
                string add = InputX.Typed();
                foreach (var (b, c) in _keys)
                    if (b.Tick(G, dt))
                    {
                        if (c == '<') { if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1); }
                        else add += c;
                    }
                if (add.Length > 0 && _typed.Length < 15) { _typed += add; G.Sfx.Play(Snd.Tick, 0.5f); }
                if (InputX.Down(K.Backspace) && _typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1);
                _ip.Set(_typed + ((int)(_time * 2) % 2 == 0 ? "_" : " "));
                _ip.SetColor(D.White);
                if (_connect.Tick(G, dt) && _typed.Length >= 7)
                {
                    G.LastIp = _typed;
                    _net = Lockstep.Join(_typed, G.Leader, G.PlayerName);
                    _st = St.Joining;
                    ShowPad(false);
                    _status.SetPos(D.W / 2, 320);
                }
            }

            if (_net != null)
            {
                _net.Poll();
                string dots = new string('.', 1 + (int)(_time * 2) % 3);
                if (_net.Closed)
                {
                    _status.Set("ERROR: " + (_net.Error ?? "CONEXIÓN CERRADA"));
                    _status.SetColor(D.C("ff9a9a"));
                    _net.Dispose();
                    _net = null;
                    _st = St.Menu;
                }
                else if (_net.Ready)
                {
                    G.Sfx.Play(Snd.RoundWin);
                    var s = Session.NewOnline(_net, G.Leader, G.PlayerName);
                    _net = null;
                    G.Go(new DraftScreen(s, s.Me));
                }
                else if (_st == St.Hosting) _status.Set("DILE AL OTRO JUGADOR ESTA IP. ESPERANDO RIVAL" + dots);
                else if (_st == St.Joining) _status.Set("CONECTANDO" + dots);
            }
        }
    }
}
