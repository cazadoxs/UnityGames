using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>
    /// Batalla táctica. El núcleo (Battle) decide qué pasa y deja una lista de eventos; esta pantalla
    /// los reproduce en orden con animaciones, y mientras tanto bloquea la entrada.
    /// </summary>
    public sealed class BattleScreen : GameScreen
    {
        const int GX = 80, GY = 20, TS = 16;
        readonly Match _m;
        Battle B => _m.Battle;
        Team Me => _m.Player;

        sealed class UnitView
        {
            public Unit U;
            public SpriteRenderer Body, Flash, Shadow, HpBg, HpFill, HpGhost, Outline, Bubble;
            public readonly SpriteRenderer[] Icons = new SpriteRenderer[4];
            public Vector2 Px;
            public float Phase, Ghost = 1, GhostWait, PoseUntil;
            public Art.Pose Pose;
            public int ShownHp;
            public bool Dead, FaceLeft;
        }

        sealed class SideRow
        {
            public int UnitId;
            public Rect R;
            public SpriteRenderer Hi, Portrait, Skull, HpBg, HpFill, HpGhost, Ab, Hurt;
            public readonly SpriteRenderer[] Icons = new SpriteRenderer[4];
            public PixelText Name, Hp, Cd;
            public float Ghost = 1, GhostWait, HitT;
            public Vector2 PortraitAt;
        }

        readonly Dictionary<int, UnitView> _views = new Dictionary<int, UnitView>();
        readonly List<SideRow> _rows = new List<SideRow>();
        SpriteRenderer[,] _tiles, _over;
        SpriteRenderer _cursor, _selMark;
        PixelText _round, _turn, _score;
        PixelText _iName, _iState, _iAbility, _iDesc;
        readonly PixelText[] _iStats = new PixelText[5];
        readonly SpriteRenderer[] _iIcons = new SpriteRenderer[5];
        SpriteRenderer _iAbIcon;
        readonly List<PixelText> _preview = new List<PixelText>();
        UiButton _abBtn, _waitBtn, _endBtn;
        Transform _fxLayer;
        readonly List<(SpriteRenderer torch, SpriteRenderer glow, Vector2 at)> _torches = new List<(SpriteRenderer, SpriteRenderer, Vector2)>();
        readonly List<SpriteRenderer> _steps = new List<SpriteRenderer>();
        readonly List<Pos> _water = new List<Pos>();

        int _evPtr;
        bool _busy, _abilityMode, _fastMove, _ended;
        Unit _sel;
        Pos? _hover, _aiTarget;
        float _t, _autoEnd;
        Rng _aiRng;

        public BattleScreen(Match m) { _m = m; }

        bool IsAi(Team t) => t != Me || G.AutoPlay;
        Difficulty AiDiff(Team t) => t == Me ? Difficulty.Hard : _m.Difficulty;

        static Vector2 TileTL(Pos p) => new Vector2(GX + p.X * TS, GY + p.Y * TS);
        static Vector2 Foot(Pos p) => new Vector2(GX + p.X * TS + 8, GY + p.Y * TS + 16);
        static Vector2 Center(Pos p) => new Vector2(GX + p.X * TS + 8, GY + p.Y * TS + 8);

        public override void Enter()
        {
            G.Sfx.Music("battle");
            _m.StartBattle();
            _aiRng = new Rng(_m.Seed * 7 + _m.BattleIndex);
            _fxLayer = Gfx.Group(Root, "fx");

            Gfx.Sprite(Root, Art.BgSky, 0, 0, 0, "sky");
            Gfx.Sprite(Root, Art.BgFar, 0, 60, 1, "far");
            Gfx.Sprite(Root, Art.BgNear, 0, 96, 1, "near");
            Gfx.Rect(Root, 0, 0, V.W, V.H, new Color(0.06f, 0.04f, 0.1f, 0.45f), 2, "dim");
            BuildMap();
            BuildTopBar();
            BuildSides();
            BuildBottom();
            foreach (var u in B.Units) BuildUnit(u);
            for (int i = 0; i < 6; i++)
            {
                var p = new PixelText(Root, 0, 0, "", V.Orange, Align.Center, 170);
                p.SetActive(false);
                _preview.Add(p);
            }
            RefreshAll();
            G.Run(Begin());
        }

        IEnumerator Begin()
        {
            _busy = true;
            yield return new WaitForSeconds(0.3f);
            string title = _m.BestOf > 1 ? $"Batalla {_m.BattleIndex}" : "¡A luchar!";
            yield return Banner(title, V.Gold, 0.9f);
            G.Capture($"batalla{_m.BattleIndex}_inicio");
            yield return PlayEvents();
            _busy = false;
            AfterEvents();
        }

        // ------------------------------------------------------------ construcción
        void BuildMap()
        {
            Gfx.Nine(Root, Art.Panel, GX - 4, GY - 4, Battle.W * TS + 8, Battle.H * TS + 8, 3);
            _tiles = new SpriteRenderer[Battle.W, Battle.H];
            _over = new SpriteRenderer[Battle.W, Battle.H];
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                {
                    var p = new Pos(x, y);
                    var tl = TileTL(p);
                    var sr = Gfx.Sprite(Root, Art.Tile(TileIndex(p, 0)), tl.x, tl.y, 5, $"tile{x}_{y}");
                    if ((x + y) % 2 == 1) sr.color = new Color(0.92f, 0.92f, 0.95f);
                    _tiles[x, y] = sr;
                    _over[x, y] = Gfx.Sprite(Root, Art.Tile(6), tl.x, tl.y, 7, "over");
                    _over[x, y].enabled = false;
                }
            // zonas de despliegue apenas teñidas
            for (int y = 0; y < Battle.H; y++)
            {
                Gfx.Rect(Root, GX, GY + y * TS, 2, TS, V.TeamColor(Team.Blue) * new Color(1, 1, 1, 0.5f), 6);
                Gfx.Rect(Root, GX + Battle.W * TS - 2, GY + y * TS, 2, TS, V.TeamColor(Team.Red) * new Color(1, 1, 1, 0.5f), 6);
            }
            // viñeta sobre el tablero, antorchas en las esquinas y pisadas para el camino
            Gfx.Sprite(Root, Art.Vignette, GX, GY, 9, "vignette");
            float left = GX - 4, right = GX + Battle.W * TS + 4;
            foreach (var at in new[] { new Vector2(left, GY - 1), new Vector2(right, GY - 1), new Vector2(left, GY + Battle.H * TS + 3), new Vector2(right, GY + Battle.H * TS + 3) })
            {
                var glow = Gfx.Sprite(Root, Art.GlowBig, 0, 0, 9, "torchglow", 2);
                glow.transform.position = V.Point(at.x, at.y - 12);
                var torch = Gfx.Sprite(Root, Art.Torch(0), 0, 0, 34, "torch");
                torch.transform.position = V.Point(at.x, at.y);
                _torches.Add((torch, glow, at));
            }
            for (int i = 0; i < 8; i++)
            {
                var d = Gfx.Rect(Root, 0, 0, 2, 2, new Color(1, 1, 1, 0.7f), 8, "step");
                d.enabled = false;
                _steps.Add(d);
            }
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                    if (B.Map[x, y] == Terrain.Water) _water.Add(new Pos(x, y));
            _selMark = Gfx.Sprite(Root, Art.Tile(10), 0, 0, 8, "sel");
            _cursor = Gfx.Sprite(Root, Art.Tile(9), 0, 0, 120, "cursor");
        }

        int TileIndex(Pos p, int frame)
        {
            switch (B.TerrainAt(p))
            {
                case Terrain.Bush: return 2;
                case Terrain.Rock: return 3;
                case Terrain.Water: return 4 + ((frame + p.X) & 1);
                default: return ((p.X * 7 + p.Y * 13 + _m.BattleIndex) % 5 == 0) ? 1 : 0;
            }
        }

        void BuildTopBar()
        {
            Gfx.Rect(Root, 0, 0, V.W, 15, new Color(0.08f, 0.06f, 0.13f, 0.9f), 3);
            Gfx.Rect(Root, 0, 15, V.W, 1, V.C(120, 96, 60), 3);
            _round = new PixelText(Root, 5, 4, "", V.Grey, Align.Left, 30);
            _turn = new PixelText(Root, V.W / 2f, 4, "", V.White, Align.Center, 30);
            _score = new PixelText(Root, V.W - 5, 4, "", V.Grey, Align.Right, 30);
        }

        void BuildSides()
        {
            Gfx.Nine(Root, Art.Panel, 2, 17, 74, 115, 3);
            Gfx.Nine(Root, Art.Panel, V.W - 76, 17, 74, 115, 3);
            foreach (var t in new[] { Team.Blue, Team.Red })
            {
                var units = B.Units.Where(u => u.Team == t).ToList();
                float x0 = t == Team.Blue ? 7 : V.W - 72;
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    float y0 = 22 + i * 36;
                    var r = new SideRow { UnitId = u.Id, R = new Rect(x0 - 2, y0 - 2, 69, 36) };
                    r.Hi = Gfx.Rect(Root, r.R.x, r.R.y, r.R.width, r.R.height, new Color(1, 0.85f, 0.3f, 0.18f), 4);
                    // nombre arriba a lo ancho; debajo retrato, vida, recarga y estados
                    r.Name = new PixelText(Root, x0, y0, u.Def.Name, V.TeamColor(t), Align.Left, 30);
                    Gfx.Rect(Root, x0, y0 + 9, 18, 18, V.Ink, 5);
                    Gfx.Rect(Root, x0, y0 + 26, 18, 1, V.TeamColor(t), 6);
                    r.Portrait = Gfx.Sprite(Root, Art.HeroUi(u.Hero, t), x0 + 1, y0 + 10, 6);
                    r.Skull = Gfx.Sprite(Root, Art.IconSprite(Icon.Calavera), x0 + 5, y0 + 14, 7);
                    r.HpBg = Gfx.Rect(Root, x0 + 21, y0 + 10, 45, 4, V.Ink, 5);
                    r.HpGhost = Gfx.Rect(Root, x0 + 22, y0 + 11, 43, 2, new Color(1, 0.95f, 0.8f), 6);
                    r.HpFill = Gfx.Rect(Root, x0 + 22, y0 + 11, 43, 2, V.Green, 7);
                    r.Hurt = Gfx.Rect(Root, x0, y0 + 9, 18, 18, new Color(1, 0.2f, 0.2f, 0), 8);
                    r.PortraitAt = new Vector2(x0 + 1, y0 + 10);
                    r.Hp = new PixelText(Root, x0 + 21, y0 + 16, "", V.White, Align.Left, 30);
                    r.Ab = Gfx.Sprite(Root, Art.IconSprite(Icon.Estrella), x0 + 51, y0 + 16, 6);
                    r.Cd = new PixelText(Root, x0 + 60, y0 + 16, "", V.Grey, Align.Left, 30);
                    for (int k = 0; k < 4; k++) r.Icons[k] = Gfx.Sprite(Root, Art.IconSprite(Icon.Burbuja), x0 + 21 + k * 9, y0 + 25, 6);
                    _rows.Add(r);
                }
            }
        }

        void BuildBottom()
        {
            Gfx.Nine(Root, Art.Panel, 2, 134, V.W - 4, 44, 3);
            _iName = new PixelText(Root, 9, 138, "", V.White, Align.Left, 30);
            _iState = new PixelText(Root, 150, 138, "", V.Grey, Align.Left, 30);
            Icon[] si = { Icon.Corazon, Icon.Espada, Icon.Escudo, Icon.Bota, Icon.Diana };
            float[] sx = { 9, 61, 97, 133, 163 };
            for (int i = 0; i < 5; i++)
            {
                _iIcons[i] = Gfx.Sprite(Root, Art.IconSprite(si[i]), sx[i], 147, 30);
                _iStats[i] = new PixelText(Root, sx[i] + 10, 147, "", V.White, Align.Left, 30);
            }
            _iAbIcon = Gfx.Sprite(Root, Art.IconSprite(Icon.Estrella), 9, 156, 30);
            _iAbility = new PixelText(Root, 19, 156, "", V.Gold, Align.Left, 30);
            _iDesc = new PixelText(Root, 9, 165, "", V.Grey, Align.Left, 30);

            _abBtn = new UiButton(Root, new Rect(244, 137, 72, 12), "Habilidad", ToggleAbility);
            _waitBtn = new UiButton(Root, new Rect(244, 150, 72, 12), "Esperar", WaitSelected);
            _endBtn = new UiButton(Root, new Rect(244, 163, 72, 12), "Fin turno", EndTurnPlayer);
        }

        void BuildUnit(Unit u)
        {
            var v = new UnitView { U = u, Phase = u.Id * 0.31f, ShownHp = u.Hp, FaceLeft = u.Team == Team.Red };
            v.Shadow = Gfx.Sprite(Root, Art.Tile(11), 0, 0, 25, "shadow");
            v.Outline = Gfx.Sprite(Root, Art.HeroPose(u.Hero, Art.Pose.Outline, u.Team), 0, 0, 29, "outline");
            v.Outline.enabled = false;
            v.Body = Gfx.Sprite(Root, Art.Hero(u.Hero, u.Team, 0), 0, 0, 30, u.Def.Name);
            v.Bubble = Gfx.Sprite(Root, Art.GlowBig, 0, 0, 32, "bubble");
            v.Bubble.enabled = false;
            v.Flash = Gfx.Sprite(Root, Art.HeroFlash(u.Hero), 0, 0, 31, "flash");
            v.Flash.enabled = false;
            v.HpBg = Gfx.Rect(Root, 0, 0, 14, 3, V.Ink, 64);
            v.HpGhost = Gfx.Rect(Root, 0, 0, 12, 1, new Color(1, 0.95f, 0.8f), 65);
            v.HpFill = Gfx.Rect(Root, 0, 0, 12, 1, V.Green, 66);
            for (int k = 0; k < 4; k++) v.Icons[k] = Gfx.Sprite(Root, Art.IconSprite(Icon.Burbuja), 0, 0, 67);
            _views[u.Id] = v;
            SetPx(v, Foot(u.Pos));
        }

        void SetPx(UnitView v, Vector2 px)
        {
            v.Px = px;
            v.Body.transform.position = V.Point(px.x, px.y);
            v.Flash.transform.position = v.Body.transform.position;
            v.Outline.transform.position = v.Body.transform.position;
            v.Bubble.transform.position = V.Point(px.x, px.y - 8);
            int order = 30 + Mathf.RoundToInt((px.y - GY) / TS) * 4;
            v.Outline.sortingOrder = order - 1;
            v.Body.sortingOrder = order;
            v.Flash.sortingOrder = order + 1;
            v.Bubble.sortingOrder = order + 2;
            Gfx.Place(v.Shadow.transform, px.x - 8, px.y - 16, 16);
            Gfx.SetRect(v.HpBg, px.x - 7, px.y - 19, 14, 3);
            float ratio = Mathf.Clamp01((float)v.ShownHp / v.U.MaxHp);
            Gfx.SetRect(v.HpFill, px.x - 6, px.y - 18, Mathf.Round(12 * ratio), 1);
            Gfx.SetRect(v.HpGhost, px.x - 6, px.y - 18, Mathf.Round(12 * Mathf.Max(ratio, v.Ghost)), 1);
            v.HpFill.color = HpColor(ratio);
            int n = 0;
            foreach (var s in v.U.Statuses)
            {
                if (n >= 4) break;
                v.Icons[n].sprite = Art.IconSprite(Art.StatusIcon(s.Kind));
                v.Icons[n].enabled = !v.Dead;
                n++;
            }
            float start = px.x - n * 4.5f;
            for (int k = 0; k < 4; k++)
            {
                if (k >= n) { v.Icons[k].enabled = false; continue; }
                Gfx.Place(v.Icons[k].transform, Mathf.Round(start + k * 9), px.y - 28, 8);
            }
        }

        static Color HpColor(float r) => r > 0.5f ? V.Green : r > 0.25f ? V.Gold : V.Red;

        // ------------------------------------------------------------ refresco
        void RefreshAll()
        {
            foreach (var v in _views.Values)
            {
                v.ShownHp = Mathf.Max(0, v.U.Hp);
                if (!v.Dead && !v.U.Alive) Kill(v, false);
                if (!v.Dead) SetPx(v, Foot(v.U.Pos));
            }
            RefreshSides();
            RefreshTop();
        }

        void RefreshTop()
        {
            _round.Set($"Ronda {B.Round}/{B.MaxRounds}");
            if (B.Over) { _turn.Set(""); }
            else if (G.AutoPlay) { _turn.Set(B.Current == Team.Blue ? "Turno azul" : "Turno rojo"); _turn.SetColor(V.TeamColor(B.Current)); }
            else { _turn.Set(B.Current == Me ? "Tu turno" : "Turno rival"); _turn.SetColor(V.TeamColor(B.Current)); }
            _score.Set(_m.BestOf > 1 ? $"Serie {_m.Wins[0]}-{_m.Wins[1]}" : "");
        }

        void RefreshSides()
        {
            foreach (var r in _rows)
            {
                var u = B.Get(r.UnitId);
                var v = _views[u.Id];
                bool dead = !u.Alive;
                r.Skull.enabled = dead;
                r.Portrait.color = dead ? new Color(0.3f, 0.3f, 0.35f) : (u.Acted && u.Team == B.Current ? new Color(0.55f, 0.55f, 0.6f) : Color.white);
                r.Name.SetColor(dead ? V.DarkGrey : V.TeamColor(u.Team));
                float ratio = Mathf.Clamp01((float)(v?.ShownHp ?? u.Hp) / u.MaxHp);
                Gfx.SetRect(r.HpFill, r.R.x + 2 + 22, r.R.y + 2 + 11, Mathf.Round(43 * ratio), 2);
                if (ratio > r.Ghost) r.Ghost = ratio;
                Gfx.SetRect(r.HpGhost, r.R.x + 2 + 22, r.R.y + 2 + 11, Mathf.Round(43 * r.Ghost), 2);
                r.HpFill.color = HpColor(ratio);
                r.Hp.Set(dead ? "Fuera" : $"{Mathf.Max(0, v?.ShownHp ?? u.Hp)}/{u.MaxHp}");
                int n = 0;
                if (!dead)
                    foreach (var s in u.Statuses)
                    {
                        if (n >= 4) break;
                        r.Icons[n].sprite = Art.IconSprite(Art.StatusIcon(s.Kind));
                        r.Icons[n].enabled = true;
                        n++;
                    }
                for (int k = n; k < 4; k++) r.Icons[k].enabled = false;
                r.Ab.enabled = !dead;
                r.Ab.sprite = Art.IconSprite(u.Cooldown == 0 ? Icon.Estrella : Icon.Reloj);
                r.Cd.Set(dead || u.Cooldown == 0 ? "" : u.Cooldown.ToString());
                r.Hi.enabled = !dead && (_sel != null && _sel.Id == u.Id || HoverUnit() == u);
            }
        }

        void RefreshInfo()
        {
            var u = HoverUnit() ?? _sel;
            bool show = u != null;
            foreach (var i in _iIcons) i.enabled = show;
            _iAbIcon.enabled = show;
            if (!show)
            {
                bool mine = !B.Over && B.Current == Me && !G.AutoPlay;
                _iName.Set(mine ? "Tu turno: elige uno de tus héroes" : B.Over ? "" : "El rival está pensando...");
                _iName.SetColor(mine ? V.White : V.Grey);
                _iState.Set("");
                foreach (var s in _iStats) s.Set("");
                _iAbility.Set("");
                _iDesc.Set(mine ? "Espacio: fin de turno - Tab: siguiente héroe" : "");
                return;
            }
            var d = u.Def;
            _iName.Set(d.Name);
            _iName.SetColor(V.TeamColor(u.Team));
            string state = !u.Alive ? "Fuera de combate"
                : u.Team != B.Current ? (u.Team == Me ? "Esperando" : "Rival")
                : u.Acted ? "Ya ha actuado" : u.Moved ? "Movido: puede actuar" : "Listo";
            if (u.Alive && u.Has(StatusKind.Frozen)) state = "Congelado";
            _iState.SetPos(9 + _iName.Width + 8, 138);
            _iState.Set(state);
            _iStats[0].Set($"{Mathf.Max(0, u.Hp)}/{u.MaxHp}");
            _iStats[1].Set(u.Atk.ToString());
            _iStats[1].SetColor(u.Atk > d.Atk ? V.Green : V.White);
            int def = B.DefenseOf(u);
            _iStats[2].Set(def.ToString());
            _iStats[2].SetColor(def > d.Def ? V.Green : V.White);
            _iStats[3].Set(d.Move.ToString());
            _iStats[4].Set(d.MinRange == d.MaxRange ? d.MaxRange.ToString() : $"{d.MinRange}-{d.MaxRange}");
            string cd = u.Cooldown == 0 ? " (lista)" : $" (en {u.Cooldown})";
            _iAbility.Set(d.Ability + cd);
            _iAbility.SetColor(u.Cooldown == 0 ? V.Gold : V.Grey);
            if (_abilityMode && u == _sel) _iDesc.Set("Elige objetivo - clic derecho cancela");
            else _iDesc.Set(d.AbilityDesc);
            _iDesc.SetColor(_abilityMode && u == _sel ? V.Gold : V.Grey);
        }

        Unit HoverUnit() => _hover.HasValue ? B.UnitAt(_hover.Value) : RowUnderMouse();

        Unit RowUnderMouse()
        {
            var m = G.Mouse;
            foreach (var r in _rows)
                if (r.R.Contains(m)) { var u = B.Get(r.UnitId); return u.Alive ? u : null; }
            return null;
        }

        void RefreshHighlights()
        {
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                {
                    _over[x, y].enabled = false;
                    _over[x, y].color = Color.white;
                }
            foreach (var p in _preview) p.SetActive(false);

            _selMark.enabled = _sel != null && _sel.Alive;
            if (_selMark.enabled) Gfx.Place(_selMark.transform, TileTL(_sel.Pos).x, TileTL(_sel.Pos).y, 16);

            bool myTurn = !B.Over && B.Current == Me && !G.AutoPlay;
            if (_sel != null && _sel.Alive && !_busy && myTurn && _sel.Team == Me)
            {
                if (_abilityMode)
                {
                    var targets = B.AbilityTargets(_sel);
                    foreach (var p in targets) Over(p, 8);
                    if (_hover.HasValue && targets.Contains(_hover.Value))
                    {
                        foreach (var p in B.AbilityArea(_sel, _hover.Value)) if (B.InBounds(p)) Over(p, 7);
                        Preview(b => b.UseAbility(b.Get(_sel.Id), _hover.Value));
                    }
                }
                else
                {
                    if (!_sel.Moved && !_sel.Acted)
                        foreach (var p in B.Reachable(_sel)) if (p != _sel.Pos) Over(p, 6);
                    foreach (var e in B.AttackTargets(_sel)) Over(e.Pos, 7);
                    var hu = _hover.HasValue ? B.UnitAt(_hover.Value) : null;
                    if (hu != null && B.CanAttack(_sel, hu)) Preview(b => b.Attack(b.Get(_sel.Id), b.Get(hu.Id)));
                }
            }
            else if (!_busy && _hover.HasValue)
            {
                // alcance de cualquier héroe al pasar el ratón por encima
                var hu = B.UnitAt(_hover.Value);
                if (hu != null)
                {
                    foreach (var p in B.Reachable(hu, true))
                    {
                        Over(p, hu.Team == Me ? 6 : 7);
                        _over[p.X, p.Y].color = new Color(1, 1, 1, 0.6f);
                    }
                }
            }

            // las casillas de alcance laten un poco
            float pulse = 0.78f + 0.22f * Mathf.Sin(_t * 5f);
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                    if (_over[x, y].enabled) { var oc = _over[x, y].color; _over[x, y].color = new Color(oc.r, oc.g, oc.b, oc.a * pulse); }

            // pisadas por el camino que seguiría el héroe
            foreach (var d in _steps) d.enabled = false;
            if (_sel != null && _sel.Alive && !_busy && myTurn && !_abilityMode && _hover.HasValue && B.CanMove(_sel, _hover.Value))
            {
                var path = B.PathTo(_sel, _hover.Value);
                if (path != null)
                    for (int i = 1; i < path.Count && i - 1 < _steps.Count; i++)
                    {
                        var c = Center(path[i]);
                        var d = _steps[i - 1];
                        d.enabled = true;
                        bool hop = ((int)(_t * 8) - i) % path.Count == 0;
                        Gfx.SetRect(d, c.x - 1 + (i % 2 == 0 ? 2 : -2), c.y + 2 - (hop ? 1 : 0), 2, 2);
                        d.color = hop ? Color.white : new Color(1, 1, 1, 0.55f);
                    }
            }

            var cur = _aiTarget ?? (_busy ? null : _hover);
            _cursor.enabled = cur.HasValue;
            if (cur.HasValue) Gfx.Place(_cursor.transform, TileTL(cur.Value).x, TileTL(cur.Value).y, 16);
        }

        void Over(Pos p, int tile)
        {
            _over[p.X, p.Y].sprite = Art.Tile(tile);
            _over[p.X, p.Y].enabled = true;
        }

        /// <summary>Simula la acción en una copia y enseña cuánto cambia la vida de cada héroe.</summary>
        void Preview(System.Action<Battle> act)
        {
            var c = B.Clone();
            act(c);
            int n = 0;
            foreach (var u in B.Units)
            {
                if (!u.Alive || n >= _preview.Count) continue;
                var cu = c.Get(u.Id);
                int diff = cu.Hp - u.Hp;
                if (diff == 0) continue;
                var pt = _preview[n++];
                var f = Foot(cu.Pos);
                pt.SetPos(f.x, f.y - 30);
                pt.Set(diff > 0 ? $"+{diff}" : cu.Hp <= 0 ? $"{diff} KO" : diff.ToString());
                pt.SetColor(diff > 0 ? V.Green : cu.Hp <= 0 ? V.Red : V.Orange);
                pt.SetActive(true);
            }
        }

        // ------------------------------------------------------------ bucle
        public override void Tick(float dt)
        {
            _t += dt;
            AnimateIdle();
            if (_ended) return;

            var m = G.Mouse;
            int tx = Mathf.FloorToInt((m.x - GX) / TS), ty = Mathf.FloorToInt((m.y - GY) / TS);
            var hp = new Pos(tx, ty);
            var newHover = B.InBounds(hp) && m.x >= GX && m.y >= GY ? hp : (Pos?)null;
            if (newHover != _hover && newHover.HasValue && !_busy) G.Sfx.Play(Snd.Hover, 0.5f);
            _hover = newHover;

            bool myTurn = !_busy && !B.Over && B.Current == Me && !G.AutoPlay;
            _abBtn.Enabled = myTurn && _sel != null && _sel.Ready && B.AbilityTargets(_sel).Count > 0;
            _abBtn.SetText(_abilityMode ? "Cancelar" : "Habilidad");
            _waitBtn.Enabled = myTurn && _sel != null && _sel.Ready;
            _endBtn.Enabled = myTurn;
            _abBtn.Glow = _abBtn.Enabled && !_abilityMode;
            bool pressed = _abBtn.Tick(G) | _waitBtn.Tick(G) | _endBtn.Tick(G);
            if (myTurn && _sel != null && _hover.HasValue)
            {
                var hu = B.UnitAt(_hover.Value);
                if (_abilityMode) G.CursorKind = B.AbilityTargets(_sel).Contains(_hover.Value) ? Art.CursorKind.Ability : Art.CursorKind.Forbid;
                else if (hu != null && B.CanAttack(_sel, hu)) G.CursorKind = Art.CursorKind.Attack;
                else if (B.CanMove(_sel, _hover.Value)) G.CursorKind = Art.CursorKind.Move;
            }

            if (myTurn && !pressed) PlayerInput();

            if (myTurn && B.AllActed(Me))
            {
                _autoEnd += dt;
                if (_autoEnd > 0.4f) EndTurnPlayer();
            }
            else _autoEnd = 0;

            if (InputX.Down(K.Esc) && !myTurn && !_busy && B.Over) G.Go(new TitleScreen());

            RefreshHighlights();
            RefreshInfo();
            RefreshSides();
        }

        void AnimateIdle()
        {
            AnimateAmbient();
            // agua animada
            if (((int)(_t * 2)) % 2 != ((int)((_t - Time.deltaTime) * 2)) % 2)
                for (int x = 0; x < Battle.W; x++)
                    for (int y = 0; y < Battle.H; y++)
                        if (B.Map[x, y] == Terrain.Water) _tiles[x, y].sprite = Art.Tile(TileIndex(new Pos(x, y), (int)(_t * 2)));
            foreach (var v in _views.Values)
            {
                if (v.Dead) continue;
                var u = v.U;
                bool still = u.Acted && u.Team == B.Current || u.Has(StatusKind.Frozen);
                int frame = still ? 0 : ((int)((_t + v.Phase) * 2f)) % 2;
                v.Body.sprite = _t < v.PoseUntil ? Art.HeroPose(u.Hero, v.Pose, u.Team) : Art.Hero(u.Hero, u.Team, frame);
                v.Body.flipX = v.FaceLeft;
                v.Flash.flipX = v.FaceLeft;
                v.Outline.flipX = v.FaceLeft;

                // contorno: dorado si está seleccionado, rojo si es un objetivo bajo el ratón
                bool selected = _sel == u;
                var hovered = _hover.HasValue ? B.UnitAt(_hover.Value) : null;
                bool target = hovered == u && _sel != null && !_busy && _sel.Team == Me && (_abilityMode ? B.AbilityTargets(_sel).Contains(u.Pos) : B.CanAttack(_sel, u));
                v.Outline.enabled = selected || target;
                if (v.Outline.enabled)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(_t * 8);
                    v.Outline.color = target ? Color.Lerp(V.Red, Color.white, k * 0.4f) : Color.Lerp(V.Gold, Color.white, k * 0.6f);
                }

                // barra fantasma: se queda un momento y luego baja hasta la vida real
                float ratio = Mathf.Clamp01((float)v.ShownHp / u.MaxHp);
                if (ratio > v.Ghost) v.Ghost = ratio;
                if (v.GhostWait > 0) v.GhostWait -= Time.deltaTime;
                else if (v.Ghost > ratio) { v.Ghost = Mathf.MoveTowards(v.Ghost, ratio, Time.deltaTime * 0.8f); Gfx.SetRect(v.HpGhost, v.Px.x - 6, v.Px.y - 18, Mathf.Round(12 * Mathf.Max(ratio, v.Ghost)), 1); }

                // estados visibles
                v.Bubble.enabled = u.Has(StatusKind.Shield);
                if (v.Bubble.enabled) v.Bubble.color = new Color(0.55f, 0.85f, 1f, 0.28f + 0.1f * Mathf.Sin(_t * 4 + v.Phase));
                var mid = v.Px + new Vector2(0, -8);
                if (u.Has(StatusKind.Burn) && Random.value < Time.deltaTime * 14) G.Fx.Burst(mid + new Vector2(Random.Range(-4, 5), 2), 1, PS.Embers);
                if (u.Has(StatusKind.Frozen) && Random.value < Time.deltaTime * 6) G.Fx.Burst(mid + new Vector2(Random.Range(-5, 6), -6), 1, PS.Ice.Faster(0.25f));
                if (u.Has(StatusKind.AtkUp) && Random.value < Time.deltaTime * 6) G.Fx.Burst(v.Px + new Vector2(Random.Range(-5, 6), -2), 1, PS.Motes(V.Red));
                Color c = Color.white;
                if (u.Has(StatusKind.Frozen)) c = new Color(0.55f, 0.85f, 1f);
                else if (u.Acted && u.Team == B.Current && !B.Over) c = new Color(0.55f, 0.55f, 0.62f);
                v.Body.color = c;
            }
        }

        void AnimateAmbient()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _torches.Count; i++)
            {
                var (torch, glow, at) = _torches[i];
                torch.sprite = Art.Torch((int)(_t * 8 + i * 1.7f));
                float f = 0.14f + 0.05f * Mathf.Sin(_t * 9 + i * 2) + 0.03f * Mathf.Sin(_t * 23 + i);
                glow.color = new Color(1f, 0.6f, 0.25f, f);
                if (Random.value < dt * 5) G.Fx.Burst(at + new Vector2(0, -14), 1, PS.Embers);
            }
            // luciérnagas y polen sobre el tablero
            if (Random.value < dt * 0.8f)
                G.Fx.Burst(new Vector2(GX + Random.Range(8, Battle.W * TS - 8), GY + Random.Range(8, Battle.H * TS - 8)), 1, PS.Firefly);
            if (Random.value < dt * 1.5f)
            {
                var s = PS.Motes(new Color(1f, 0.95f, 0.75f, 0.6f));
                s.Order = 26;
                G.Fx.Burst(new Vector2(GX + Random.Range(4, Battle.W * TS - 4), GY + Random.Range(10, Battle.H * TS)), 1, s);
            }
            // destellos en el agua
            if (_water.Count > 0 && Random.value < dt * 4)
            {
                var c = TileTL(_water[Random.Range(0, _water.Count)]) + new Vector2(Random.Range(2, 14), Random.Range(3, 13));
                var s = PS.Magic(V.Cyan);
                s.Order = 9; s.Speed0 = 0; s.Speed1 = 3; s.Gravity = 0; s.Life0 = 0.2f; s.Life1 = 0.4f;
                G.Fx.Burst(c, 1, s);
            }
            // filas laterales: barra fantasma y retrato que tiembla al recibir daño
            foreach (var r in _rows)
            {
                var u = B.Get(r.UnitId);
                var v = _views[u.Id];
                float ratio = Mathf.Clamp01((float)Mathf.Max(0, v.ShownHp) / u.MaxHp);
                if (r.GhostWait > 0) r.GhostWait -= dt;
                else if (r.Ghost > ratio) { r.Ghost = Mathf.MoveTowards(r.Ghost, ratio, dt * 0.8f); Gfx.SetRect(r.HpGhost, r.R.x + 24, r.R.y + 13, Mathf.Round(43 * r.Ghost), 2); }
                if (r.HitT > 0)
                {
                    r.HitT -= dt;
                    float k = Mathf.Max(0, r.HitT) / 0.35f;
                    Gfx.Place(r.Portrait.transform, r.PortraitAt.x + Mathf.Round(Mathf.Sin(_t * 70) * 2 * k), r.PortraitAt.y, 16);
                    r.Hurt.color = new Color(1, 0.2f, 0.2f, 0.6f * k);
                }
            }
        }

        void Hurt(UnitView t, UnitView from)
        {
            foreach (var r in _rows)
                if (r.UnitId == t.U.Id) { r.HitT = 0.35f; r.GhostWait = 0.4f; }
            t.GhostWait = 0.4f;
            t.Pose = Art.Pose.Hurt;
            t.PoseUntil = _t + 0.3f;
        }

        void Pose(UnitView v, Art.Pose p, float time)
        {
            v.Pose = p;
            v.PoseUntil = _t + time;
        }

        void PlayerInput()
        {
            if (InputX.Down(K.Space)) { EndTurnPlayer(); return; }
            if (InputX.Down(K.Q)) { ToggleAbility(); return; }
            if (InputX.Down(K.E)) { WaitSelected(); return; }
            if (InputX.Down(K.Tab)) { CycleSelection(); return; }
            if (InputX.Down(K.Esc) || G.RightClick) { Cancel(); return; }
            if (!G.Click) return;

            // clic en una fila del panel lateral
            var rowUnit = RowUnderMouse();
            if (rowUnit != null && !_hover.HasValue)
            {
                if (rowUnit.Team == Me && rowUnit.Ready) Select(rowUnit);
                return;
            }
            if (!_hover.HasValue) return;
            var p = _hover.Value;
            var u = B.UnitAt(p);

            if (_abilityMode)
            {
                if (B.AbilityTargets(_sel).Contains(p)) DoAbility(p);
                else { _abilityMode = false; G.Sfx.Play(Snd.Cancel); }
                return;
            }
            if (u != null && u.Team == Me && u.Ready)
            {
                if (_sel != u) Select(u);
                return;
            }
            if (_sel != null && u != null && B.CanAttack(_sel, u)) { DoAttack(u); return; }
            if (_sel != null && B.CanMove(_sel, p)) { DoMove(p); return; }
            if (_sel != null) { _sel = null; G.Sfx.Play(Snd.Cancel); }
        }

        void Select(Unit u)
        {
            _sel = u;
            _abilityMode = false;
            G.Sfx.Play(Snd.Select);
        }

        void CycleSelection()
        {
            var ready = B.Alive(Me).Where(u => u.Ready).ToList();
            if (ready.Count == 0) return;
            int i = _sel == null ? -1 : ready.IndexOf(_sel);
            Select(ready[(i + 1) % ready.Count]);
        }

        void Cancel()
        {
            if (_abilityMode) { _abilityMode = false; G.Sfx.Play(Snd.Cancel); return; }
            if (_sel != null && B.CanUndo(_sel)) { B.UndoMove(_sel); G.Run(Act()); return; }
            if (_sel != null) { _sel = null; G.Sfx.Play(Snd.Cancel); }
        }

        void ToggleAbility()
        {
            if (_busy || _sel == null) return;
            if (_abilityMode) { _abilityMode = false; G.Sfx.Play(Snd.Cancel); return; }
            if (B.AbilityTargets(_sel).Count == 0) { G.Sfx.Play(Snd.Error); return; }
            _abilityMode = true;
            G.Sfx.Play(Snd.Select);
        }

        void WaitSelected()
        {
            if (_busy || _sel == null || !_sel.Ready) return;
            B.Wait(_sel);
            _sel = null;
            G.Run(Act());
        }

        void DoMove(Pos p) { B.Move(_sel, p); G.Run(Act()); }

        void DoAttack(Unit t)
        {
            B.Attack(_sel, t);
            _sel = null;
            G.Run(Act());
        }

        void DoAbility(Pos p)
        {
            B.UseAbility(_sel, p);
            _abilityMode = false;
            _sel = null;
            G.Run(Act());
        }

        void EndTurnPlayer()
        {
            if (_busy || B.Over || B.Current != Me) return;
            _sel = null;
            _abilityMode = false;
            _autoEnd = 0;
            B.EndTurn();
            G.Run(Act());
        }

        /// <summary>Reproduce lo que acaba de pasar y decide quién juega después.</summary>
        IEnumerator Act()
        {
            _busy = true;
            yield return PlayEvents();
            _busy = false;
            if (_sel != null && !_sel.Ready) _sel = null;
            AfterEvents();
        }

        void AfterEvents()
        {
            if (B.Over) { G.Run(EndBattle()); return; }
            if (IsAi(B.Current)) G.Run(AiTurn(B.Current));
        }

        IEnumerator AiTurn(Team team)
        {
            _busy = true;
            yield return new WaitForSeconds(0.35f);
            int guard = 0;
            while (!B.Over && B.Current == team && guard++ < 12)
            {
                var plan = BattleAI.BestPlan(B, team, AiDiff(team), _aiRng);
                if (plan == null) break;
                var u = B.Get(plan.UnitId);
                _sel = u;
                yield return new WaitForSeconds(0.25f);
                if (plan.Dest != u.Pos)
                {
                    B.Move(u, plan.Dest);
                    yield return PlayEvents();
                    yield return new WaitForSeconds(0.12f);
                }
                if (plan.Action != ActionKind.Wait)
                {
                    _aiTarget = plan.Target;
                    yield return new WaitForSeconds(0.3f);
                    _aiTarget = null;
                }
                BattleAI.ExecuteAction(B, plan);
                _sel = null;
                yield return PlayEvents();
                yield return new WaitForSeconds(0.15f);
            }
            if (!B.Over && B.Current == team)
            {
                B.EndTurn();
                yield return PlayEvents();
            }
            _busy = false;
            AfterEvents();
        }

        IEnumerator EndBattle()
        {
            if (_ended) yield break;
            _ended = true;
            _busy = true;
            _sel = null;
            yield return new WaitForSeconds(0.6f);
            bool draw = !B.Winner.HasValue;
            bool win = B.Winner == Me;
            string text = draw ? "Empate" : G.AutoPlay ? (B.Winner == Team.Blue ? "Gana azul" : "Gana rojo") : win ? "¡Victoria!" : "Derrota";
            G.Sfx.Play(win || G.AutoPlay ? Snd.Victory : Snd.Defeat);
            _m.RecordResult();
            RefreshTop();
            G.Run(BannerStay(text, draw ? V.White : win ? V.Gold : V.Red));
            G.Run(win || (G.AutoPlay && !draw) ? Confetti() : Ash());
            yield return new WaitForSeconds(0.6f);
            G.Capture($"batalla{_m.BattleIndex}_final");
            yield return new WaitForSeconds(1.4f);
            G.Go(new ResultScreen(_m));
        }

        // ------------------------------------------------------------ reproducción de eventos
        IEnumerator PlayEvents()
        {
            while (_evPtr < B.Events.Count)
            {
                var e = B.Events[_evPtr++];
                yield return PlayEvent(e);
            }
            RefreshAll();
        }

        UnitView View(int id) => id >= 0 && _views.TryGetValue(id, out var v) ? v : null;

        Vector2 Head(UnitView v) => v.Px + new Vector2(0, -18);
        Vector2 Mid(UnitView v) => v.Px + new Vector2(0, -8);

        IEnumerator PlayEvent(BattleEvent e)
        {
            var v = View(e.Unit);
            var t = View(e.Target);
            switch (e.Kind)
            {
                case EvKind.TurnStart:
                {
                    RefreshTop();
                    foreach (var uv in _views.Values) if (!uv.Dead) uv.FaceLeft = uv.U.Team == Team.Red;
                    G.Sfx.Play(Snd.Turn);
                    string txt = G.AutoPlay ? (e.Team == Team.Blue ? "Turno azul" : "Turno rojo") : e.Team == Me ? "Tu turno" : "Turno rival";
                    yield return Banner(txt, V.TeamColor(e.Team), 0.7f, $"Ronda {e.Amount}");
                    break;
                }
                case EvKind.Move:
                {
                    float step = _fastMove ? 0.035f : 0.075f;
                    _fastMove = false;
                    var path = e.Path ?? new List<Pos> { e.From, e.To };
                    for (int i = 1; i < path.Count; i++)
                    {
                        var a = Foot(path[i - 1]);
                        var b = Foot(path[i]);
                        if (b.x != a.x) v.FaceLeft = b.x < a.x;
                        G.Sfx.Play(Snd.Step, 0.6f);
                        Pose(v, Art.Pose.Step, step * 0.6f);
                        G.Fx.Burst(a + new Vector2(0, -1), 2, PS.Dust);
                        if (_fastMove || step < 0.05f) G.Run(Vfx.Afterimage(_fxLayer, Art.Hero(v.U.Hero, v.U.Team, 0), a, v.FaceLeft, new Color(1, 1, 1, 0.5f), 0.25f, 28));
                        yield return Slide(v, a, b, step);
                    }
                    G.Run(Anim.Fx(_fxLayer, 5, Foot(e.To) + new Vector2(0, -4), 0.05f, 28));
                    G.Fx.Burst(Foot(e.To), 5, PS.Dust);
                    break;
                }
                case EvKind.Undo:
                    SetPx(v, Foot(e.To));
                    G.Sfx.Play(Snd.Cancel);
                    break;
                case EvKind.Attack:
                {
                    var tv = t;
                    v.FaceLeft = tv.Px.x < v.Px.x || (tv.Px.x == v.Px.x && v.FaceLeft);
                    int dist = e.From.Dist(e.To);
                    Pose(v, Art.Pose.Attack, 0.3f);
                    if (dist > 1 && v.U.Def.IsRanged && v.U.Hero != HeroId.Lancero)
                    {
                        yield return Lunge(v, tv.Px, 2);
                        yield return Shot(v.U.Hero, Mid(v), Mid(tv));
                    }
                    else
                    {
                        G.Sfx.Play(Snd.Whoosh, 0.6f);
                        G.Run(Vfx.Afterimage(_fxLayer, Art.HeroPose(v.U.Hero, Art.Pose.Attack, v.U.Team), v.Px, v.FaceLeft, new Color(1, 1, 1, 0.5f), 0.2f, 28));
                        yield return Lunge(v, tv.Px, 6);
                        G.Run(Anim.Fx(_fxLayer, 0, Mid(tv), 0.04f, 85));
                        if (v.U.Hero == HeroId.Berserker || v.U.Hero == HeroId.Caballero || v.U.Hero == HeroId.Golem)
                            G.Run(Vfx.Fx32(_fxLayer, 7, Mid(tv), 0.035f, 86));
                    }
                    break;
                }
                case EvKind.Ability:
                    yield return AbilityIntro(e, v, t);
                    break;
                case EvKind.Damage:
                {
                    if (t == null) break;
                    t.ShownHp = Mathf.Max(0, t.ShownHp - e.Amount);
                    if (e.Amount == 0 && e.Absorbed == 0) break;
                    G.Run(Anim.Fx(_fxLayer, 1, Mid(t), 0.05f, 86));
                    bool big = e.Lethal || e.Amount >= 8;
                    var from = v != null && v != t ? Mid(v) : Mid(t) + new Vector2(t.FaceLeft ? -8 : 8, 0);
                    var dir = (Mid(t) - from).normalized;
                    if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                    float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
                    if (e.Amount > 0)
                    {
                        Hurt(t, v);
                        G.Fx.Burst(Mid(t), big ? 22 : 12, PS.Sparks.Angles(ang - 50, ang + 50).Faster(big ? 1.4f : 1f));
                        G.Fx.Burst(Mid(t), big ? 8 : 4, PS.Shards(V.Red, V.C(120, 20, 30)).Angles(ang - 40, ang + 40));
                        Vfx.Flare(Mid(t), new Color(1, 0.9f, 0.7f, 0.7f), big ? 30 : 18, 0.15f);
                        G.Run(Vfx.PopText(_fxLayer, e.Amount.ToString(), big ? V.Gold : V.White, Head(t) + new Vector2(0, -2), big ? 2 : 1, 0.9f, dir.x * 6));
                        G.Sfx.Play(big ? Snd.BigHit : Snd.Hit);
                        G.Shake(e.Lethal ? 0.3f : big ? 0.18f : 0.1f);
                        if (big) G.HitStop(e.Lethal ? 0.12f : 0.06f);
                        if (e.Lethal) G.Flash(new Color(1, 1, 1, 0.55f), 0.15f);
                    }
                    else { G.Sfx.Play(Snd.Shield); G.Fx.Ring(Mid(t), 12, 9, PS.Magic(V.Cyan)); }
                    if (e.Absorbed > 0)
                        G.Run(Vfx.PopText(_fxLayer, e.Absorbed.ToString(), V.Cyan, Head(t) + new Vector2(e.Amount > 0 ? 12 : 0, 2), 1, 0.8f, 4));
                    SetPx(t, t.Px);
                    RefreshSides();
                    // retroceso
                    var home = t.Px;
                    var knock = home + new Vector2(Mathf.Round(dir.x * 3), Mathf.Round(dir.y * 2));
                    if (e.Amount > 0) SetPx(t, knock);
                    yield return Blink(t);
                    if (!t.Dead) yield return Slide(t, t.Px, home, 0.06f);
                    yield return new WaitForSeconds(0.12f);
                    break;
                }
                case EvKind.Heal:
                    if (t == null) break;
                    t.ShownHp = Mathf.Min(t.U.MaxHp, t.ShownHp + e.Amount);
                    G.Run(Anim.Fx(_fxLayer, 2, Mid(t), 0.08f, 86));
                    G.Fx.Burst(t.Px + new Vector2(0, -4), 14, PS.Motes(V.Green));
                    Vfx.Flare(Mid(t), new Color(0.6f, 1f, 0.6f, 0.6f), 26, 0.3f);
                    if (e.Amount > 0) G.Run(Vfx.PopText(_fxLayer, "+" + e.Amount, V.Green, Head(t) + new Vector2(0, -2)));
                    G.Sfx.Play(Snd.Heal, 0.8f);
                    SetPx(t, t.Px);
                    RefreshSides();
                    yield return new WaitForSeconds(0.25f);
                    break;
                case EvKind.StatusAdd:
                    if (t == null) break;
                    G.Run(Anim.FloatIcon(_fxLayer, Art.StatusIcon(e.Status), Head(t)));
                    G.Sfx.Play(e.Status == StatusKind.Shield ? Snd.Shield : e.Status == StatusKind.Burn ? Snd.Fire
                        : e.Status == StatusKind.Frozen ? Snd.Ice : Snd.Buff, 0.6f);
                    if (e.Status == StatusKind.Shield)
                    {
                        G.Run(Anim.Still(_fxLayer, Art.Fx(7, 0), Mid(t), 0.35f, 84));
                        G.Fx.Ring(Mid(t), 16, 11, PS.Magic(V.Cyan));
                    }
                    else if (e.Status == StatusKind.Burn) G.Fx.Burst(Mid(t), 14, PS.Fire);
                    else if (e.Status == StatusKind.Frozen) { G.Run(Vfx.Fx32(_fxLayer, 4, Mid(t), 0.05f, 87)); G.Fx.Burst(Mid(t), 12, PS.Ice); }
                    else if (e.Status == StatusKind.AtkUp) G.Fx.Burst(t.Px, 10, PS.Motes(V.Red));
                    SetPx(t, t.Px);
                    yield return new WaitForSeconds(0.12f);
                    break;
                case EvKind.StatusEnd:
                    if (t != null && !t.Dead) SetPx(t, t.Px);
                    break;
                case EvKind.Push:
                    G.Sfx.Play(Snd.Step);
                    Pose(v, Art.Pose.Hurt, 0.2f);
                    G.Run(Vfx.Afterimage(_fxLayer, Art.HeroPose(v.U.Hero, Art.Pose.Hurt, v.U.Team), Foot(e.From), v.FaceLeft, new Color(1, 1, 1, 0.5f), 0.25f, 28));
                    yield return Slide(v, Foot(e.From), Foot(e.To), 0.1f);
                    G.Fx.Burst(Foot(e.To), 6, PS.Dust);
                    G.Run(Anim.Fx(_fxLayer, 5, Foot(e.To) + new Vector2(0, -4), 0.05f, 28));
                    break;
                case EvKind.PushBlocked:
                {
                    var dir = (Foot(e.To) - Foot(e.From)).normalized * 3f;
                    yield return Slide(v, v.Px, v.Px + dir, 0.05f);
                    G.Run(Anim.FloatText(_fxLayer, "¡Choque!", V.White, Head(v) + new Vector2(0, -12), 0.7f));
                    G.Fx.Burst(v.Px + dir * 2 + new Vector2(0, -8), 10, PS.Debris);
                    G.Shake(0.12f);
                    yield return Slide(v, v.Px, Foot(e.From), 0.06f);
                    break;
                }
                case EvKind.Teleport:
                    G.Sfx.Play(Snd.Whoosh);
                    G.Run(Anim.Fx(_fxLayer, 5, Mid(v), 0.06f, 88));
                    G.Run(Vfx.Fx32(_fxLayer, 8, Mid(v), 0.05f, 88));
                    G.Fx.Burst(Mid(v), 14, PS.Smoke.With(V.C(120, 70, 170, 220), new Color(0.2f, 0.1f, 0.3f, 0)));
                    G.Run(Vfx.Afterimage(_fxLayer, v.Body.sprite, v.Px, v.FaceLeft, new Color(0.6f, 0.3f, 0.9f, 0.7f), 0.4f, 28));
                    v.Body.enabled = false;
                    yield return new WaitForSeconds(0.12f);
                    SetPx(v, Foot(e.To));
                    v.FaceLeft = t != null ? t.Px.x < v.Px.x : v.FaceLeft;
                    v.Body.enabled = true;
                    G.Run(Anim.Fx(_fxLayer, 5, Mid(v), 0.06f, 88));
                    G.Run(Vfx.Fx32(_fxLayer, 8, Mid(v), 0.05f, 88));
                    G.Fx.Burst(Mid(v), 10, PS.Smoke.With(V.C(120, 70, 170, 220), new Color(0.2f, 0.1f, 0.3f, 0)));
                    Pose(v, Art.Pose.Attack, 0.25f);
                    yield return new WaitForSeconds(0.1f);
                    break;
                case EvKind.Death:
                    if (v == null) break;
                    G.Sfx.Play(Snd.Death);
                    G.Run(Vfx.PopText(_fxLayer, "KO", V.Red, Head(v) + new Vector2(0, -6), 2, 1.1f));
                    yield return new WaitForSeconds(0.1f);
                    Kill(v, true);
                    yield return new WaitForSeconds(0.45f);
                    break;
                case EvKind.FrozenSkip:
                    G.Run(Anim.FloatText(_fxLayer, "Congelado", V.Cyan, Head(v) + new Vector2(0, -6), 0.8f));
                    G.Fx.Burst(Mid(v), 10, PS.Ice.Faster(0.5f));
                    G.Sfx.Play(Snd.Ice, 0.6f);
                    yield return new WaitForSeconds(0.4f);
                    break;
                case EvKind.Wait:
                case EvKind.GameOver:
                    break;
            }
        }

        IEnumerator AbilityIntro(BattleEvent e, UnitView v, UnitView t)
        {
            var u = v.U;
            G.Run(Anim.FloatText(_fxLayer, u.Def.Ability, V.Gold, Head(v) + new Vector2(0, -8), 1f));
            Pose(v, Art.Pose.Attack, 0.45f);
            G.Sfx.Play(Snd.Charge, 0.5f);
            G.Fx.Ring(Mid(v), 14, 12, PS.Magic(V.Gold));
            Vfx.Flare(Mid(v), new Color(1, 0.85f, 0.4f, 0.5f), 28, 0.3f);
            if (t != null && t != v) v.FaceLeft = t.Px.x < v.Px.x || (t.Px.x == v.Px.x && v.FaceLeft);
            switch (u.Hero)
            {
                case HeroId.Caballero:
                    yield return Lunge(v, v.Px + new Vector2(0, -6), 2);
                    G.Run(Vfx.Fx32(_fxLayer, 1, Mid(v), 0.04f, 87, 1, new Color(0.7f, 0.9f, 1f)));
                    G.Fx.Burst(Mid(v), 16, PS.Magic(V.Cyan));
                    break;
                case HeroId.Arquera:
                {
                    G.Sfx.Play(Snd.Whoosh);
                    yield return Lunge(v, v.Px + new Vector2(0, -10), 2);
                    foreach (var p in e.Area)
                    {
                        var c = Center(p);
                        G.Run(Anim.Projectile(_fxLayer, Art.Fx(6, 0), null, c + new Vector2(-6, -70), c, 300f, 90));
                        G.Run(Anim.Projectile(_fxLayer, Art.Fx(6, 0), null, c + new Vector2(-12, -90), c + new Vector2(-4, 4), 320f, 90));
                        G.Run(Anim.Projectile(_fxLayer, Art.Fx(6, 0), null, c + new Vector2(2, -80), c + new Vector2(5, -3), 280f, 90));
                    }
                    yield return new WaitForSeconds(0.3f);
                    G.Shake(0.15f);
                    foreach (var p in e.Area) { G.Run(Anim.Fx(_fxLayer, 1, Center(p), 0.04f, 86)); G.Fx.Burst(Foot(p), 6, PS.Dust); }
                    break;
                }
                case HeroId.Piromante:
                    G.Sfx.Play(Snd.Fire);
                    yield return Lunge(v, t.Px, 2);
                    yield return Fireball(Mid(v), Mid(t));
                    G.Sfx.Play(Snd.Boom);
                    G.Run(Vfx.Fx32(_fxLayer, 0, Mid(t), 0.05f, 88, 1.5f));
                    G.Run(Vfx.Fx32(_fxLayer, 1, Mid(t), 0.05f, 87, 2, new Color(1, 0.7f, 0.4f)));
                    G.Fx.Burst(Mid(t), 30, PS.Fire.Faster(1.3f));
                    G.Fx.Burst(Mid(t), 12, PS.Smoke);
                    G.Run(Vfx.Decal(_fxLayer, Foot(t.U.Pos) + new Vector2(0, -3), new Color(0.15f, 0.08f, 0.05f, 0.7f), 4f));
                    G.Flash(new Color(1, 0.55f, 0.2f, 0.35f), 0.2f);
                    G.Shake(0.25f);
                    G.HitStop(0.05f);
                    break;
                case HeroId.Clerigo:
                    yield return Lunge(v, v.Px + new Vector2(0, -6), 2);
                    G.Sfx.Play(Snd.Sparkle);
                    foreach (var p in e.Area ?? new List<Pos>())
                    {
                        var o = B.UnitAt(p);
                        if (o == null || o.Team != u.Team) continue;
                        var ov = View(o.Id);
                        G.Run(Vfx.Fx32(_fxLayer, 2, Mid(ov) + new Vector2(0, -6), 0.06f, 88));
                        G.Fx.Burst(ov.Px, 10, PS.Motes(new Color(1f, 0.95f, 0.6f)));
                    }
                    if (t != null) G.Run(Vfx.Fx32(_fxLayer, 2, Mid(t) + new Vector2(0, -6), 0.06f, 88));
                    break;
                case HeroId.Picaro:
                    G.Fx.Burst(Mid(v), 10, PS.Smoke.With(V.C(120, 70, 170, 220), new Color(0.2f, 0.1f, 0.3f, 0)));
                    break;
                case HeroId.Berserker:
                    G.Sfx.Play(Snd.Whoosh);
                    G.Run(Vfx.Fx32(_fxLayer, 6, Mid(v), 0.04f, 87, 1.5f));
                    G.Fx.Ring(Mid(v), 20, 14, PS.Sparks);
                    foreach (var d in Pos.Dirs)
                    {
                        G.Run(Anim.Fx(_fxLayer, 0, Center(u.Pos + d), 0.035f, 86));
                        v.FaceLeft = !v.FaceLeft;
                        yield return new WaitForSeconds(0.05f);
                    }
                    break;
                case HeroId.Lancero:
                    G.Sfx.Play(Snd.Whoosh);
                    G.Fx.Burst(v.Px, 10, PS.Dust.Faster(1.5f));
                    _fastMove = true;
                    break;
                case HeroId.Criomante:
                    yield return Lunge(v, t.Px, 2);
                    yield return Anim.Projectile(_fxLayer, Art.Fx(6, 3), null, Mid(v), Mid(t), 220f);
                    G.Run(Anim.Fx(_fxLayer, 4, Mid(t), 0.08f, 87));
                    G.Run(Vfx.Fx32(_fxLayer, 4, Mid(t), 0.06f, 88, 1.5f));
                    G.Fx.Burst(Mid(t), 24, PS.Ice);
                    G.Fx.Burst(Mid(t), 10, PS.Shards(Color.white, V.Cyan));
                    G.Run(Vfx.Decal(_fxLayer, Foot(t.U.Pos) + new Vector2(0, -3), new Color(0.7f, 0.9f, 1f, 0.6f), 3f));
                    G.Flash(new Color(0.6f, 0.85f, 1f, 0.3f), 0.15f);
                    G.Sfx.Play(Snd.Ice);
                    break;
                case HeroId.Golem:
                    yield return Slide(v, v.Px, v.Px + new Vector2(0, -6), 0.12f);
                    yield return Slide(v, v.Px, Foot(u.Pos), 0.06f);
                    G.Sfx.Play(Snd.Stomp);
                    G.Sfx.Play(Snd.Boom, 0.6f);
                    G.Shake(0.45f);
                    G.HitStop(0.05f);
                    G.Run(Vfx.Fx32(_fxLayer, 1, v.Px + new Vector2(0, -4), 0.05f, 27, 2, new Color(0.9f, 0.8f, 0.6f)));
                    G.Fx.Burst(v.Px, 20, PS.Debris);
                    G.Fx.Burst(v.Px, 16, PS.Dust.Faster(2f));
                    foreach (var d in Pos.Dirs)
                        if (B.InBounds(u.Pos + d)) G.Run(Anim.Fx(_fxLayer, 5, Foot(u.Pos + d) + new Vector2(0, -4), 0.06f, 86));
                    break;
                case HeroId.Bardo:
                    G.Sfx.Play(Snd.Buff);
                    G.Run(Vfx.Fx32(_fxLayer, 3, v.Px + new Vector2(0, -3), 0.07f, 27, 2, new Color(1f, 0.85f, 0.5f)));
                    {
                        var notes = PS.Motes(V.Gold);
                        notes.Sprite = Art.Fx(7, 1);
                        notes.Life0 = 0.8f; notes.Life1 = 1.2f;
                        G.Fx.Burst(Mid(v), 6, notes);
                    }
                    foreach (var o in _views.Values)
                        if (!o.Dead && o.U.Team == u.Team && o.U.Pos.Dist(u.Pos) <= Heroes.HymnRadius)
                            G.Run(Anim.Still(_fxLayer, Art.Fx(7, 1), Head(o) + new Vector2(5, -2), 0.5f, 88));
                    yield return Lunge(v, v.Px + new Vector2(0, -6), 2);
                    break;
            }
        }

        IEnumerator Fireball(Vector2 from, Vector2 to)
        {
            var sr = Gfx.Sprite(_fxLayer, Art.Fx(6, 1), 0, 0, 90, "fireball");
            var glow = Gfx.Sprite(_fxLayer, Art.GlowSmall, 0, 0, 89, "fbglow", 2);
            glow.color = new Color(1, 0.6f, 0.2f, 0.6f);
            float time = Mathf.Max(0.1f, (to - from).magnitude / 170f), e = 0;
            while (e < time)
            {
                e += Time.deltaTime;
                var p = Vector2.Lerp(from, to, Mathf.Clamp01(e / time)) + new Vector2(0, -Mathf.Sin(Mathf.Clamp01(e / time) * Mathf.PI) * 10);
                sr.sprite = Art.Fx(6, ((int)(e * 16)) % 2 == 0 ? 1 : 2);
                sr.transform.position = V.Point(Mathf.Round(p.x), Mathf.Round(p.y));
                glow.transform.position = sr.transform.position;
                G.Fx.Burst(p, 2, PS.Embers.Faster(2f));
                if (Random.value < 0.4f) G.Fx.Burst(p, 1, PS.Smoke);
                yield return null;
            }
            Object.Destroy(sr.gameObject);
            Object.Destroy(glow.gameObject);
        }

        IEnumerator Shot(HeroId h, Vector2 from, Vector2 to)
        {
            switch (h)
            {
                case HeroId.Arquera:
                    G.Sfx.Play(Snd.Whoosh, 0.7f);
                    yield return Anim.Projectile(_fxLayer, Art.Fx(6, 0), null, from, to, 260f);
                    break;
                case HeroId.Piromante:
                    G.Sfx.Play(Snd.Fire, 0.6f);
                    yield return Fireball(from, to);
                    G.Run(Anim.Fx(_fxLayer, 3, to, 0.05f, 87, 2));
                    G.Fx.Burst(to, 12, PS.Fire);
                    break;
                case HeroId.Criomante:
                    G.Sfx.Play(Snd.Ice, 0.5f);
                    yield return Anim.Projectile(_fxLayer, Art.Fx(6, 3), null, from, to, 220f);
                    G.Fx.Burst(to, 8, PS.Ice);
                    break;
                case HeroId.Bardo:
                    G.Sfx.Play(Snd.Buff, 0.5f);
                    yield return Anim.Projectile(_fxLayer, Art.Fx(7, 1), null, from, to, 160f);
                    break;
                default:
                    G.Sfx.Play(Snd.Heal, 0.4f);
                    yield return Anim.Projectile(_fxLayer, Art.Fx(2, 1), null, from, to, 160f);
                    break;
            }
        }

        IEnumerator Slide(UnitView v, Vector2 a, Vector2 b, float time)
        {
            float e = 0;
            while (e < time)
            {
                e += Time.deltaTime;
                var p = Vector2.Lerp(a, b, Mathf.Clamp01(e / time));
                SetPx(v, new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)));
                yield return null;
            }
            SetPx(v, b);
        }

        IEnumerator Lunge(UnitView v, Vector2 target, float px)
        {
            var home = v.Px;
            var dir = target - home;
            if (dir.sqrMagnitude < 0.01f) yield break;
            var to = home + dir.normalized * px;
            yield return Slide(v, home, to, 0.05f);
            yield return Slide(v, to, home, 0.07f);
        }

        IEnumerator Blink(UnitView v)
        {
            for (int i = 0; i < 4; i++)
            {
                v.Flash.enabled = i % 2 == 0;
                yield return new WaitForSeconds(0.04f);
            }
            v.Flash.enabled = false;
        }

        void Kill(UnitView v, bool animate)
        {
            v.Dead = true;
            v.HpBg.enabled = v.HpFill.enabled = v.HpGhost.enabled = false;
            v.Outline.enabled = v.Bubble.enabled = false;
            foreach (var i in v.Icons) i.enabled = false;
            v.Flash.enabled = false;
            if (animate)
            {
                G.Run(Anim.Still(_fxLayer, Art.Fx(7, 3), Mid(v), 0.7f, 90));
                var tc = V.TeamColor(v.U.Team);
                G.Fx.Burst(Mid(v), 30, PS.Shards(Color.white, tc).Angles(0, 360));
                G.Fx.Burst(Mid(v), 14, PS.Smoke);
                G.Fx.Emit(Mid(v), new Vector2(0, -20), PS.Soul);
                Vfx.Flare(Mid(v), new Color(tc.r, tc.g, tc.b, 0.8f), 34, 0.35f);
                G.Run(Fade(v));
            }
            else
            {
                v.Body.enabled = false;
                v.Shadow.enabled = false;
            }
        }

        IEnumerator Fade(UnitView v)
        {
            float e = 0;
            while (e < 0.45f)
            {
                e += Time.deltaTime;
                float a = 1 - e / 0.45f;
                v.Body.color = new Color(1, 1, 1, ((int)(e * 20)) % 2 == 0 ? a : a * 0.3f);
                yield return null;
            }
            v.Body.enabled = false;
            v.Shadow.enabled = false;
        }

        IEnumerator Banner(string text, Color c, float time, string sub = null)
        {
            var root = Gfx.Group(Root, "banner");
            float h = sub != null ? 32 : 24, cy = 62 + h / 2f;
            var band = Gfx.Rect(root, 0, cy, V.W, 0, new Color(0.08f, 0.06f, 0.12f, 0.88f), 180);
            var top = Gfx.Rect(root, 0, cy, V.W, 1, c, 181);
            var bot = Gfx.Rect(root, 0, cy, V.W, 1, c, 181);
            var sweep1 = Gfx.Rect(root, -60, 62, 40, h, new Color(c.r, c.g, c.b, 0.35f), 182);
            var sweep2 = Gfx.Rect(root, V.W, 62, 24, h, new Color(1, 1, 1, 0.25f), 182);
            var label = new PixelText(root, V.W / 2f, 66, text, c, Align.Center, 190, 2);
            PixelText subT = sub != null ? new PixelText(root, V.W / 2f, 84, sub, V.Grey, Align.Center, 190) : null;
            label.SetActive(false);
            subT?.SetActive(false);
            float e = 0;
            bool landed = false;
            while (e < time)
            {
                e += Time.deltaTime;
                // la franja se abre desde el centro
                float k = Mathf.Clamp01(e / 0.1f);
                float hh = Mathf.Round(h * k);
                Gfx.SetRect(band, 0, cy - hh / 2f, V.W, hh);
                Gfx.SetRect(top, 0, cy - hh / 2f, V.W, 1);
                Gfx.SetRect(bot, 0, cy + hh / 2f - 1, V.W, 1);
                // destellos que cruzan la franja
                Gfx.SetRect(sweep1, Mathf.Round(-60 + e * 700), cy - hh / 2f, 40, hh);
                Gfx.SetRect(sweep2, Mathf.Round(V.W - e * 520), cy - hh / 2f, 24, hh);
                // el texto cae desde arriba y golpea
                float kt = Mathf.Clamp01((e - 0.06f) / 0.1f);
                label.SetActive(e > 0.06f);
                label.SetPos(V.W / 2f, Mathf.Round(Mathf.Lerp(40, 66, kt * kt)));
                if (kt >= 1 && !landed)
                {
                    landed = true;
                    subT?.SetActive(true);
                    G.Fx.Burst(new Vector2(V.W / 2f, 78), 24, PS.Sparks.With(Color.white, c));
                    G.Shake(0.08f);
                }
                if (e > time - 0.12f)
                {
                    float out_ = Mathf.Clamp01((time - e) / 0.12f);
                    float oh = Mathf.Round(h * out_);
                    Gfx.SetRect(band, 0, cy - oh / 2f, V.W, oh);
                    label.SetActive(out_ > 0.4f);
                    subT?.SetActive(out_ > 0.4f);
                }
                yield return null;
            }
            Object.Destroy(root.gameObject);
        }

        IEnumerator Confetti()
        {
            G.Flash(new Color(1, 0.95f, 0.7f, 0.5f), 0.3f);
            G.Fx.Burst(new Vector2(V.W / 2f, 72), 40, PS.Sparks.With(Color.white, V.Gold).Faster(1.8f));
            for (int i = 0; i < 40; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    var s = PS.Confetti;
                    var col = PS.ConfettiColors[Random.Range(0, PS.ConfettiColors.Length)];
                    s.A = s.B = col;
                    s.Spread = 0;
                    G.Fx.Emit(new Vector2(Random.Range(0, V.W), -4), new Vector2(Random.Range(-20f, 20f), Random.Range(20f, 60f)), s);
                }
                yield return new WaitForSeconds(0.05f);
            }
        }

        IEnumerator Ash()
        {
            for (int i = 0; i < 40; i++)
            {
                var s = PS.Embers.With(new Color(0.55f, 0.52f, 0.6f, 0.9f), new Color(0.2f, 0.2f, 0.25f, 0));
                s.Gravity = 10; s.Life0 = 2f; s.Life1 = 3f; s.Order = 400;
                G.Fx.Emit(new Vector2(Random.Range(0, V.W), -2), new Vector2(Random.Range(-6f, 6f), Random.Range(8f, 20f)), s);
                yield return new WaitForSeconds(0.06f);
            }
        }

        IEnumerator BannerStay(string text, Color c)
        {
            var root = Gfx.Group(Root, "final");
            Gfx.Rect(root, 0, 58, V.W, 30, new Color(0.08f, 0.06f, 0.12f, 0.9f), 180);
            Gfx.Rect(root, 0, 58, V.W, 1, c, 181);
            Gfx.Rect(root, 0, 87, V.W, 1, c, 181);
            var glow = Gfx.Sprite(root, Art.GlowBig, 0, 0, 179, "glow", 4);
            glow.transform.position = V.Point(V.W / 2f, 73);
            var label = new PixelText(root, V.W / 2f, 65, text, c, Align.Center, 190, 2);
            float e = 0;
            while (root != null)
            {
                e += Time.deltaTime;
                glow.color = new Color(c.r, c.g, c.b, 0.25f + 0.1f * Mathf.Sin(e * 4));
                float sw = (e * 10) % 16 - 3;
                label.SetGlyphColors(i => Mathf.Abs(i - sw) < 0.7f ? Color.white : c);
                yield return null;
            }
        }
    }
}
