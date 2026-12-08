using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Colección: todas las cartas por facción, con sus cifras y habilidades, y el campeón animado.</summary>
    public sealed class CollectionScreen : GameScreen
    {
        const int PerPage = 8;
        static readonly float[] ColX = { 37, 101, 165, 229 };
        static readonly float[] RowY = { 92, 174 };

        readonly List<CardId> _list = new List<CardId>();
        readonly List<CardView> _grid = new List<CardView>();
        readonly List<(Button b, Faction? f)> _tabs = new List<(Button, Faction?)>();
        Faction? _filter;
        int _page, _sel = -1;
        Button _prev, _next, _back;
        Txt _pageTxt, _name, _meta, _stats, _desc;
        Transform _detail;
        CardView _big;
        SpriteRenderer _hero, _heroShadow;
        CardId _heroId;
        float _time;

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_taberna"), D.W / 2, D.H / 2, 0, 1, "fondo");
            Gfx.Nine(Root, Art.Panel, D.W / 2, 12, D.W + 8, 28, 50, false, "barra");
            new Txt(Root, "CARTAS", D.W / 2, 12, 2, D.Gold, Align.Center, 55);

            string[] names = { "TODAS", "", "", "", "" };
            Faction?[] fs = { null, Faction.Llama, Faction.Escarcha, Faction.Raiz, Faction.Sombra };
            for (int i = 0; i < fs.Length; i++)
            {
                var b = new Button(Root, names[i], i == 0 ? 36 : 82 + (i - 1) * 50, 40, i == 0 ? 60 : 42, 20, "gris", 300);
                if (fs[i].HasValue) b.SetIcon(Art.Emblem(fs[i].Value));
                _tabs.Add((b, fs[i]));
            }

            _detail = Gfx.Group(Root, "detalle");
            Gfx.Nine(_detail, Art.PanelDark, D.W / 2, 318, 260, 168, 40);
            _name = new Txt(_detail, "", 100, 246, 1, D.Gold, Align.Left, 45, true, 160);
            _meta = new Txt(_detail, "", 100, 258, 1, D.C("ffe9a0"), Align.Left, 45);
            _stats = new Txt(_detail, "", 100, 284, 1, D.White, Align.Left, 45, true, 160);
            _desc = new Txt(_detail, "", D.W / 2, 377, 1, D.White, Align.Center, 45, false, 244);
            _heroShadow = Gfx.Spr(_detail, Art.Get("ui_sombra"), 230, 290, 44, 1, "sombra");
            _heroShadow.color = new Color(0, 0, 0, 0.45f);
            _hero = Gfx.Spr(_detail, Art.UnitFront(CardId.GuardianRoca), 230, 290, 45, 2, "heroe");

            _prev = new Button(Root, "<", 30, 452, 40, 24, "morado", 300) { Hotkey = K.Left };
            _next = new Button(Root, ">", 240, 452, 40, 24, "morado", 300) { Hotkey = K.Right };
            _back = new Button(Root, "VOLVER", D.W / 2, 452, 110, 24, "azul", 300) { Hotkey = K.Esc };
            _pageTxt = new Txt(Root, "", D.W / 2, 432, 1, D.Grey, Align.Center, 300);
            SetFilter(null);
        }

        void SetFilter(Faction? f)
        {
            _filter = f;
            _list.Clear();
            foreach (var id in Cards.Draftable)
                if (!f.HasValue || Cards.Get(id).Faction == f.Value) _list.Add(id);
            foreach (var (b, tf) in _tabs) b.Enabled = true;
            _page = 0;
            Build();
            Select(0);
        }

        int Pages => Mathf.Max(1, (_list.Count + PerPage - 1) / PerPage);

        void Build()
        {
            foreach (var c in _grid) c.Destroy();
            _grid.Clear();
            for (int i = 0; i < PerPage; i++)
            {
                int k = _page * PerPage + i;
                if (k >= _list.Count) break;
                var cv = new CardView(Root, _list[k], 1, ColX[i % 4], RowY[i / 4], 100 + i * 30, false);
                _grid.Add(cv);
            }
            _pageTxt.Set($"PÁGINA {_page + 1} DE {Pages}  ({_list.Count} CARTAS)");
            _prev.SetActive(Pages > 1);
            _next.SetActive(Pages > 1);
        }

        void Select(int i)
        {
            if (i < 0 || i >= _grid.Count) return;
            _sel = i;
            var id = _grid[i].Id;
            var d = Cards.Get(id);
            _big?.Destroy();
            _big = new CardView(_detail, id, 1, 50, 300, 60, true);
            _name.Set(d.Name);
            _name.SetColor(D.FactionColor(d.Faction));
            string type = d.IsSpell ? (d.Ability == "Arma" ? "ARMA" : "HECHIZO") : Cards.RoleName(d.Role) + (d.Count > 1 ? " X" + d.Count : "");
            _meta.Set(Cards.FactionName(d.Faction) + " - " + type);
            _meta.SetColor(d.Rarity == Rarity.Epica ? D.C("e0a0ff") : d.Rarity == Rarity.Rara ? D.C("80c8ff") : D.C("ffe9a0"));
            if (d.IsSpell) _stats.Set($"POTENCIA {d.Atk}\nRAREZA {Cards.RarityName(d.Rarity)}");
            else _stats.Set($"VIDA {d.Hp}\nATAQUE {d.Atk}\nGOLPES/S {d.AtkSpeed:0.0#}\nALCANCE {(d.IsRanged ? "LEJOS" : "CERCA")}");
            string desc = d.IsSpell ? d.AbilityDesc : (d.ManaMax > 0 ? d.Ability + ": " + d.AbilityDesc : "");
            if (!string.IsNullOrEmpty(d.Passive)) desc = (desc.Length > 0 ? desc + " " : "") + d.Passive;
            desc += " CON 2 Y 3 ESTRELLAS ES MUCHO MÁS FUERTE.";
            _desc.Set(desc);
            _heroId = id;
            _hero.enabled = _heroShadow.enabled = !d.IsSpell;
            G.Sfx.Play(Snd.Pick, 0.4f);
            for (int k = 0; k < _grid.Count; k++) _grid[k].SetGlow(k == i ? D.C("ffe080", 0.8f) : Color.clear);
        }

        public override void Tick(float dt)
        {
            _time += dt;
            if (_back.Tick(G, dt)) { G.Go(new TitleScreen()); return; }
            if (_prev.Tick(G, dt)) { _page = (_page + Pages - 1) % Pages; Build(); Select(0); G.Sfx.Play(Snd.Deal); }
            if (_next.Tick(G, dt)) { _page = (_page + 1) % Pages; Build(); Select(0); G.Sfx.Play(Snd.Deal); }
            foreach (var (b, f) in _tabs)
                if (b.Tick(G, dt) && f != _filter) { SetFilter(f); G.Sfx.Play(Snd.Click); }

            var m = G.Mouse;
            for (int i = 0; i < _grid.Count; i++)
            {
                var cv = _grid[i];
                bool h = cv.Contains(m);
                cv.Root.position = D.P(ColX[i % 4], RowY[i / 4] + (h || i == _sel ? -3 : 0));
                if (h && G.Click && i != _sel) { G.ConsumeClick(); Select(i); }
            }

            // el campeón se pasea en su sitio: anda, respira y ataca
            if (_hero.enabled)
            {
                int cycle = (int)(_time * 8) % 24;
                int frame = cycle < 8 ? 2 + cycle % 4 : cycle < 16 ? (cycle / 4) % 2 : (cycle < 20 ? 6 : 7);
                _hero.sprite = Art.UnitFrame(_heroId, Team.Enemy, frame);
            }
        }
    }
}
