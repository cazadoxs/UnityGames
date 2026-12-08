using System.Collections;
using System.Collections.Generic;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Draft: 10 cartas en el centro, tus huecos a la izquierda, los del rival a la derecha.</summary>
    public sealed class DraftScreen : GameScreen
    {
        readonly Match _m;
        Draft D => _m.Draft;
        Team Me => _m.Player;

        sealed class Card
        {
            public HeroId Id;
            public Rect R;
            public SpriteRenderer Bg, Hero, Shade, Ban, Strip, Role, Glow, Stamp;
            public float Lift;
        }

        readonly List<Card> _cards = new List<Card>();
        readonly SpriteRenderer[][] _pickSlots = { new SpriteRenderer[3], new SpriteRenderer[3] };
        readonly SpriteRenderer[] _banSlots = new SpriteRenderer[2];
        readonly SpriteRenderer[] _banMarks = new SpriteRenderer[2];
        readonly List<SpriteRenderer> _track = new List<SpriteRenderer>();
        PixelText _status, _name, _role, _ability, _cd, _desc, _passive, _hint;
        readonly PixelText[] _stats = new PixelText[5];
        readonly SpriteRenderer[] _statIcons = new SpriteRenderer[5];
        SpriteRenderer _abIcon, _passIcon, _portrait;
        UiButton _confirm;
        HeroId? _hover, _selected, _aiHover, _flying;
        bool _busy;
        float _t;
        Scenery _bg;
        readonly SpriteRenderer[] _outline = new SpriteRenderer[4];
        readonly SpriteRenderer[] _flags = new SpriteRenderer[2];
        readonly Vector2[][] _pickPos = { new Vector2[3], new Vector2[3] };
        readonly Vector2[] _banPos = new Vector2[2];

        public DraftScreen(Match m) { _m = m; }

        public override void Enter()
        {
            G.Sfx.Music("menu");
            _bg = new Scenery(Root, 0.62f);
            _bg.EmberRate = 3f;
            Gfx.Rect(Root, 0, 0, V.W, 20, new Color(0.08f, 0.06f, 0.13f, 0.85f), 6);
            Gfx.Rect(Root, 0, 20, V.W, 1, V.C(120, 96, 60), 6);
            _status = new PixelText(Root, V.W / 2f, 3, "", V.White, Align.Center, 30);

            for (int i = 0; i < D.Steps.Length; i++)
                _track.Add(Gfx.Rect(Root, 96 + i * 16, 13, 14, 4, V.DarkGrey, 5));

            // columnas de los equipos
            Side(Team.Blue, 6, 34, "Tú", Align.Left, 6);
            Side(Team.Red, V.W - 26, V.W - 54, "Rival", Align.Right, V.W - 6);

            // cartas
            int idx = 0;
            foreach (var h in Heroes.All)
            {
                int col = idx % 5, row = idx / 5;
                var r = new Rect(66 + col * 38, 22 + row * 44, 36, 42);
                var c = new Card { Id = h.Id, R = r };
                c.Glow = Gfx.Sprite(Root, Art.GlowBig, 0, 0, 9, "glow", 2);
                c.Glow.transform.position = V.Point(r.center.x, r.center.y);
                c.Glow.color = Color.clear;
                c.Bg = Gfx.Nine(Root, Art.Card, r.x, r.y, r.width, r.height, 10);
                c.Hero = Gfx.Sprite(Root, Art.HeroUi(h.Id, Team.Blue), r.x + 2, r.y + 2, 12, h.Name, 2);
                c.Role = Gfx.Sprite(Root, Art.IconSprite(Art.RoleIcon(h.Role)), r.x + 14, r.y + 33, 13);
                c.Strip = Gfx.Rect(Root, r.x + 3, r.y + 33, 30, 6, Color.clear, 12);
                c.Shade = Gfx.Rect(Root, r.x + 2, r.y + 2, 32, 38, new Color(0.08f, 0.06f, 0.12f, 0.7f), 14);
                c.Ban = Gfx.Sprite(Root, Art.IconSprite(Icon.Prohibido), r.x + 10, r.y + 8, 15, "ban", 2);
                c.Ban.enabled = false;
                c.Stamp = Gfx.Sprite(Root, Art.Stamp, 0, 0, 17, "stamp");
                c.Stamp.transform.position = V.Point(r.center.x, r.center.y - 3);
                c.Stamp.enabled = false;
                _cards.Add(c);
                idx++;
            }

            for (int i = 0; i < 4; i++) { _outline[i] = Gfx.Rect(Root, 0, 0, 1, 1, V.Gold, 18, "outline"); _outline[i].enabled = false; }

            // panel de información
            Gfx.Nine(Root, Art.Panel, 2, 110, V.W - 4, 68, 20);
            _name = new PixelText(Root, 10, 115, "", V.Gold, Align.Left, 30);
            _role = new PixelText(Root, 120, 115, "", V.Grey, Align.Left, 30);
            Icon[] si = { Icon.Corazon, Icon.Espada, Icon.Escudo, Icon.Bota, Icon.Diana };
            for (int i = 0; i < 5; i++)
            {
                _statIcons[i] = Gfx.Sprite(Root, Art.IconSprite(si[i]), 10 + i * 40, 125, 30);
                _stats[i] = new PixelText(Root, 20 + i * 40, 125, "", V.White, Align.Left, 30);
            }
            _abIcon = Gfx.Sprite(Root, Art.IconSprite(Icon.Estrella), 10, 136, 30);
            _ability = new PixelText(Root, 20, 136, "", V.Gold, Align.Left, 30);
            _cd = new PixelText(Root, 20, 136, "", V.Grey, Align.Left, 30);
            _desc = new PixelText(Root, 20, 146, "", V.White, Align.Left, 30);
            _passIcon = Gfx.Sprite(Root, Art.IconSprite(Icon.Rayo), 10, 156, 30);
            _passive = new PixelText(Root, 20, 156, "", V.Grey, Align.Left, 30);
            _hint = new PixelText(Root, 10, 167, "", V.Grey, Align.Left, 30);
            Gfx.Nine(Root, Art.Portrait, 263, 113, 52, 48, 25);
            _portrait = Gfx.Sprite(Root, null, 0, 0, 30, "portrait", 3);
            _confirm = new UiButton(Root, new Rect(232, 163, 83, 13), "Confirmar", Confirm, 40);

            Refresh();
            ShowInfo(null);
            if (!D.Done && D.Current.Team != Me) G.Run(AiTurn());
        }

        void Side(Team t, float pickX, float banX, string label, Align a, float labelX)
        {
            new PixelText(Root, labelX, 23, label, V.TeamColor(t), a, 30);
            for (int i = 0; i < 3; i++)
            {
                Gfx.Nine(Root, Art.Portrait, pickX, 32 + i * 24, 20, 20, 10);
                _pickSlots[(int)t][i] = Gfx.Sprite(Root, null, pickX + 2, 34 + i * 24, 12, "pick");
                _pickSlots[(int)t][i].transform.position = V.World(pickX + 2, 34 + i * 24, 16);
                _pickPos[(int)t][i] = new Vector2(pickX + 2, 34 + i * 24);
            }
            _banPos[(int)t] = new Vector2(banX + 2, 34);
            _flags[(int)t] = Gfx.Sprite(Root, Art.Banner(t, 0), banX + 4, 70, 8, "flag");
            Gfx.Nine(Root, Art.Portrait, banX, 32, 20, 20, 10);
            _banSlots[(int)t] = Gfx.Sprite(Root, null, banX + 2, 34, 12, "ban");
            _banSlots[(int)t].transform.position = V.World(banX + 2, 34, 16);
            _banSlots[(int)t].color = new Color(0.6f, 0.6f, 0.6f);
            _banMarks[(int)t] = Gfx.Sprite(Root, Art.IconSprite(Icon.Prohibido), banX + 6, 38, 13);
            _banMarks[(int)t].enabled = false;
            new PixelText(Root, banX + 10, 54, "Ban", V.Grey, Align.Center, 30);
        }

        Team? OwnerOf(HeroId h)
        {
            if (D.Picks[0].Contains(h)) return Team.Blue;
            if (D.Picks[1].Contains(h)) return Team.Red;
            return null;
        }

        bool Banned(HeroId h) => D.Bans[0].Contains(h) || D.Bans[1].Contains(h);

        void Refresh()
        {
            foreach (var c in _cards)
            {
                bool banned = Banned(c.Id);
                var owner = OwnerOf(c.Id);
                bool lit = (_hover == c.Id || _selected == c.Id || _aiHover == c.Id) && D.Available(c.Id);
                c.Bg.sprite = lit ? Art.CardHi : Art.Card;
                c.Shade.enabled = banned || owner.HasValue;
                if (!banned) c.Stamp.enabled = false;
                else if (_flying != c.Id) { c.Stamp.enabled = true; c.Stamp.transform.localScale = Vector3.one; c.Stamp.color = Color.white; }
                c.Strip.color = owner.HasValue ? V.TeamColor(owner.Value) : Color.clear;
                c.Hero.sprite = Art.HeroUi(c.Id, owner ?? Team.Blue);
                c.Hero.color = banned ? new Color(0.5f, 0.5f, 0.5f) : Color.white;
                c.Shade.color = owner.HasValue ? new Color(0.08f, 0.06f, 0.12f, 0.45f) : new Color(0.08f, 0.06f, 0.12f, 0.7f);
            }
            for (int t = 0; t < 2; t++)
            {
                for (int i = 0; i < 3; i++)
                    _pickSlots[t][i].sprite = i < D.Picks[t].Count && D.Picks[t][i] != _flying ? Art.HeroUi(D.Picks[t][i], (Team)t) : null;
                bool hasBan = D.Bans[t].Count > 0 && D.Bans[t][0] != _flying;
                _banSlots[t].sprite = hasBan ? Art.HeroUi(D.Bans[t][0], (Team)t) : null;
                _banMarks[t].enabled = hasBan;
            }
            for (int i = 0; i < _track.Count; i++)
            {
                var s = D.Steps[i];
                var c = V.TeamColor(s.Team);
                if (i < D.Index) c = Color.Lerp(c, V.DarkGrey, 0.7f);
                else if (i == D.Index) c = ((int)(_t * 4)) % 2 == 0 ? V.White : c;
                else c = Color.Lerp(c, V.Ink, 0.4f);
                _track[i].color = c;
                Gfx.SetRect(_track[i], 96 + i * 16, s.Action == DraftAction.Ban ? 14 : 12, 14, s.Action == DraftAction.Ban ? 3 : 5);
            }

            if (D.Done)
            {
                _status.Set("¡Draft completo!");
                _status.SetColor(V.Gold);
                _confirm.SetText("¡A luchar!");
                _confirm.Enabled = true;
            }
            else
            {
                var s = D.Current;
                bool mine = s.Team == Me;
                string what = s.Action == DraftAction.Ban ? "bloquea un héroe" : "elige un héroe";
                _status.Set(mine ? "Tu turno: " + what : "El rival " + (s.Action == DraftAction.Ban ? "bloquea..." : "elige..."));
                _status.SetColor(mine ? V.TeamColor(Me) : V.TeamColor(Me.Other()));
                _confirm.SetText(s.Action == DraftAction.Ban ? "Bloquear" : "Elegir");
                _confirm.Enabled = mine && _selected.HasValue && !_busy;
            }
        }

        void ShowInfo(HeroId? id)
        {
            bool on = id.HasValue;
            foreach (var i in _statIcons) i.enabled = on;
            _abIcon.enabled = on;
            _passIcon.enabled = on;
            _portrait.enabled = on;
            if (!on)
            {
                _name.Set("Pasa el ratón por un héroe");
                _name.SetColor(V.Grey);
                _role.Set("");
                foreach (var s in _stats) s.Set("");
                _ability.Set(""); _cd.Set(""); _desc.Set(""); _passive.Set("");
            }
            else
            {
                var h = Heroes.Get(id.Value);
                _name.Set(h.Name);
                _name.SetColor(V.Gold);
                _role.SetPos(10 + _name.Width + 8, 115);
                _role.Set(Heroes.RoleName(h.Role));
                _stats[0].Set(h.Hp.ToString());
                _stats[1].Set(h.Atk.ToString());
                _stats[2].Set(h.Def.ToString());
                _stats[3].Set(h.Move.ToString());
                _stats[4].Set(h.MinRange == h.MaxRange ? h.MaxRange.ToString() : $"{h.MinRange}-{h.MaxRange}");
                _ability.Set(h.Ability);
                _cd.SetPos(20 + _ability.Width + 8, 136);
                _cd.Set($"recarga {h.Cooldown}");
                _desc.Set(h.AbilityDesc);
                _passive.Set(h.Passive);
                var owner = OwnerOf(id.Value) ?? Team.Blue;
                _portrait.sprite = Art.HeroUi(id.Value, owner);
                _portrait.transform.position = V.World(265, 113, 48);
            }
            _confirm.Glow = D.Done;
            if (D.Done) _hint.Set("Pulsa ¡A luchar! para empezar la batalla");
            else if (D.Current.Team == Me) _hint.Set("Clic para elegir - Enter para confirmar");
            else _hint.Set("Espera al rival...");
        }

        void Confirm()
        {
            if (D.Done) { G.Go(new VsScreen(_m)); return; }
            if (_busy || D.Current.Team != Me || !_selected.HasValue) return;
            G.Run(Lock(_selected.Value));
        }

        IEnumerator Lock(HeroId h)
        {
            _busy = true;
            var step = D.Current;
            var team = step.Team;
            bool ban = step.Action == DraftAction.Ban;
            int slot = ban ? 0 : D.Picks[(int)team].Count;
            var card = _cards[(int)h];
            var center = card.R.center;
            D.Choose(h);
            _selected = null;
            _aiHover = null;
            _flying = h;
            Refresh();

            if (ban)
            {
                // el sello cae sobre la carta
                G.Sfx.Play(Snd.Ban);
                card.Stamp.enabled = true;
                float e = 0;
                while (e < 0.16f)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / 0.16f);
                    card.Stamp.transform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, k * k);
                    card.Stamp.color = new Color(1, 1, 1, k);
                    yield return null;
                }
                card.Stamp.transform.localScale = Vector3.one;
                card.Stamp.color = Color.white;
                G.Sfx.Play(Snd.Slam);
                G.Shake(0.22f);
                G.Fx.Burst(center, 26, PS.Shards(V.Red, V.C(120, 24, 32)));
                G.Fx.Burst(center + new Vector2(0, 8), 14, PS.Smoke);
                Vfx.Flare(center, new Color(1, 0.3f, 0.25f, 0.8f), 40, 0.3f);
                yield return new WaitForSeconds(0.25f);
            }
            else
            {
                G.Sfx.Play(Snd.Pick);
                var flash = Gfx.Rect(Root, card.R.x + 2, card.R.y + 2, 32, 38, Color.white, 16);
                for (int i = 0; i < 4; i++)
                {
                    flash.enabled = i % 2 == 0;
                    yield return new WaitForSeconds(0.04f);
                }
                Object.Destroy(flash.gameObject);
                Vfx.Flare(center, V.TeamColor(team), 36, 0.3f);
                G.Fx.Burst(center, 18, PS.Magic(V.TeamColor(team)));
            }

            // el retrato vuela hasta su hueco dejando una estela
            var to = ban ? _banPos[(int)team] : _pickPos[(int)team][slot];
            var from = new Vector2(card.R.x + 2, card.R.y + 2);
            var fly = Gfx.Sprite(Root, Art.HeroUi(h, team), 0, 0, 60, "fly", 2);
            G.Sfx.Play(Snd.Swoosh, 0.6f);
            float ft = 0, dur = 0.38f;
            var trail = ban ? PS.Smoke : PS.Magic(V.TeamColor(team));
            while (ft < dur)
            {
                ft += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, ft / dur);
                float sc = Mathf.Lerp(2f, 1f, k);
                var p = Vector2.Lerp(from, to, k) + new Vector2(0, -Mathf.Sin(k * Mathf.PI) * 18);
                fly.transform.localScale = new Vector3(sc, sc, 1);
                fly.transform.position = V.World(Mathf.Round(p.x), Mathf.Round(p.y), 16 * sc);
                G.Fx.Burst(p + new Vector2(8 * sc, 8 * sc), 1, trail);
                yield return null;
            }
            Object.Destroy(fly.gameObject);
            _flying = null;
            Refresh();
            var mid = to + new Vector2(8, 8);
            if (!ban)
            {
                G.Sfx.Play(Snd.Coin, 0.7f);
                G.Fx.Ring(mid, 14, 9, PS.Sparks.With(Color.white, V.TeamColor(team)));
                G.Run(SlotGlow(to - new Vector2(4, 4), V.TeamColor(team)));
            }
            else G.Fx.Burst(mid, 8, PS.Smoke);

            ShowInfo(h);
            yield return new WaitForSeconds(0.15f);
            _busy = false;
            Refresh();
            if (D.Done)
            {
                G.Sfx.Play(Snd.Turn);
                G.Flash(new Color(1, 0.9f, 0.6f, 0.5f), 0.25f);
                for (int t = 0; t < 2; t++)
                    for (int i = 0; i < 3; i++) G.Fx.Burst(_pickPos[t][i] + new Vector2(8, 8), 6, PS.Magic(V.Gold));
                G.Capture("draft_completo");
                if (G.AutoPlay) { yield return new WaitForSeconds(0.5f); _confirm.Press(); }
            }
            else if (D.Current.Team != Me) G.Run(AiTurn());
        }

        IEnumerator SlotGlow(Vector2 at, Color c)
        {
            var sr = Gfx.Sprite(Root, Art.SlotGlow, at.x, at.y, 11, "slotglow");
            float e = 0;
            while (e < 0.6f && sr != null)
            {
                e += Time.deltaTime;
                sr.color = new Color(c.r, c.g, c.b, 1 - e / 0.6f);
                yield return null;
            }
            if (sr != null) Object.Destroy(sr.gameObject);
        }

        void Animate(float dt)
        {
            foreach (var c in _cards)
            {
                bool avail = D.Available(c.Id) && _flying != c.Id;
                bool up = avail && (_hover == c.Id || _selected == c.Id || _aiHover == c.Id);
                c.Lift = Mathf.MoveTowards(c.Lift, up ? 3 : 0, dt * 30);
                float y = c.R.y - Mathf.Round(c.Lift);
                Gfx.Place(c.Bg.transform, c.R.x, y, c.R.height);
                Gfx.Place(c.Hero.transform, c.R.x + 2, y + 2, 32);
                Gfx.Place(c.Role.transform, c.R.x + 14, y + 33, 8);
                Gfx.SetRect(c.Strip, c.R.x + 3, y + 33, 30, 6);
                Gfx.SetRect(c.Shade, c.R.x + 2, y + 2, 32, 38);
                float g = up ? 0.35f + 0.1f * Mathf.Sin(_t * 6) : 0;
                var gc = _aiHover == c.Id ? V.TeamColor(Me.Other()) : V.Gold;
                c.Glow.color = new Color(gc.r, gc.g, gc.b, Mathf.MoveTowards(c.Glow.color.a, g, dt * 3));
                if (up && Random.value < dt * 8)
                    G.Fx.Burst(new Vector2(c.R.x + Random.Range(2, 34), y + Random.Range(2, 40)), 1, PS.Magic(gc));
                else if (avail && Random.value < dt * 0.25f)
                    G.Fx.Burst(new Vector2(c.R.x + Random.Range(4, 32), y + Random.Range(4, 30)), 1, PS.Magic(V.Cyan));
            }

            // contorno dorado de la carta seleccionada
            bool sel = _selected.HasValue && _flying == null;
            foreach (var o in _outline) o.enabled = sel;
            if (sel)
            {
                var c = _cards[(int)_selected.Value];
                float x = c.R.x - 1, y = c.R.y - Mathf.Round(c.Lift) - 1, w = c.R.width + 2, hh = c.R.height + 2;
                var col = Color.Lerp(V.Gold, Color.white, 0.5f + 0.5f * Mathf.Sin(_t * 10));
                Gfx.SetRect(_outline[0], x, y, w, 1);
                Gfx.SetRect(_outline[1], x, y + hh - 1, w, 1);
                Gfx.SetRect(_outline[2], x, y, 1, hh);
                Gfx.SetRect(_outline[3], x + w - 1, y, 1, hh);
                foreach (var o in _outline) o.color = col;
            }
            for (int t = 0; t < 2; t++) _flags[t].sprite = Art.Banner((Team)t, ((int)(_t * 2.5f + t)) % 2);
        }

        IEnumerator AiTurn()
        {
            _busy = true;
            Refresh();
            yield return new WaitForSeconds(0.5f);
            var choice = DraftAI.Choose(D, _m.Difficulty, _m.Rng);
            // finge que duda un poco
            var avail = new List<HeroId>(D.AvailableHeroes);
            int looks = _m.Rng.Range(1, 4);
            for (int i = 0; i < looks; i++)
            {
                _aiHover = _m.Rng.Pick(avail);
                G.Sfx.Play(Snd.Hover);
                Refresh();
                yield return new WaitForSeconds(0.22f);
            }
            _aiHover = choice;
            G.Sfx.Play(Snd.Hover);
            Refresh();
            ShowInfo(choice);
            yield return new WaitForSeconds(0.4f);
            _busy = false;
            yield return Lock(choice);
        }

        public override void Tick(float dt)
        {
            _t += dt;
            _bg.Tick(dt);
            Animate(dt);
            if (_confirm.Tick(G)) return;
            if (InputX.Down(K.Esc)) { G.Go(new TitleScreen()); return; }

            var m = G.Mouse;
            HeroId? hover = null;
            foreach (var c in _cards) if (c.R.Contains(m)) hover = c.Id;
            if (hover != _hover)
            {
                _hover = hover;
                if (hover.HasValue && D.Available(hover.Value)) G.Sfx.Play(Snd.Hover);
            }

            bool myTurn = !D.Done && !_busy && D.Current.Team == Me;
            if (myTurn && _hover.HasValue && !D.Available(_hover.Value)) G.CursorKind = Art.CursorKind.Forbid;
            if (myTurn && G.AutoPlay)
            {
                _selected = DraftAI.Choose(D, _m.Difficulty, _m.Rng);
                if (D.Index == 0) G.Capture("draft");
                Confirm();
            }
            else if (myTurn && G.Click && _hover.HasValue)
            {
                if (!D.Available(_hover.Value)) G.Sfx.Play(Snd.Error);
                else if (_selected == _hover) Confirm(); // doble clic
                else { _selected = _hover; G.Sfx.Play(Snd.Select); }
            }
            if (myTurn && InputX.Down(K.Enter)) Confirm();
            if (D.Done && (InputX.Down(K.Enter) || InputX.Down(K.Space))) _confirm.Press();

            ShowInfo(_hover ?? _selected ?? _aiHover);
            Refresh();
        }
    }
}
