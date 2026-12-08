using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Vista de una unidad en combate: sombra, cuerpo pixel art, destello, barras, estrellas y estados.</summary>
    sealed class UView
    {
        public readonly BUnit U;
        public readonly Transform Root, Body;
        public readonly SpriteRenderer Spr, White, Shadow, Bubble, HpBg, HpFill, HpTrail, ShieldFill, ManaFill;
        readonly SpriteRenderer[] _stun = new SpriteRenderer[2];
        readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        readonly Transform _bars;
        public Vector2 Prev, Cur;
        public float Flash, LungeT, Trail = 1, Drop, DeathT = -1, LeapT = -1, Fade = 1, Cheer;
        public Vector2 LungeDir, LeapFrom, LeapTo;
        public bool Recoil;
        float _ember, _walk;
        int _frame = -1;
        bool _faceLeft, _flying;
        readonly SpriteRenderer _foot;
        const int BarW = 16;
        const float BarY = -28;

        public UView(Transform parent, BUnit u, Vector2 at)
        {
            U = u;
            Prev = Cur = at;
            Root = Gfx.Group(parent, "u_" + u.Card);
            Root.position = D.P(at);
            Shadow = Gfx.Spr(Root, Art.Get("ui_sombra"), 0, 0, 50, 1, "sombra", true);
            var tc = D.TeamColor(u.Team);
            // aro del color del equipo bajo los pies: se distingue de un vistazo quién es quién
            Shadow.color = new Color(tc.r, tc.g, tc.b, 0.55f);
            _foot = Gfx.Spr(Root, Art.Get("ui_sombra"), 0, -1, 49, 1, "sombra_oscura", true);
            _foot.transform.localScale = new Vector3(0.75f, 0.67f, 1);
            _foot.color = new Color(0, 0, 0, 0.45f);

            Body = Gfx.Group(Root, "cuerpo", 0, 0, true);
            Spr = Gfx.Spr(Body, Art.UnitFrame(u.Card, u.Team, 0), 0, 0, 200, 1, "spr", true);
            White = Gfx.Spr(Body, Art.UnitFrame(u.Card, u.Team, 0, true), 0, 0, 201, 1, "blanco", true);
            _faceLeft = u.Id % 2 == 1;
            _flying = u.Card == CardId.Murcielagos;
            White.color = Color.clear;
            Bubble = Gfx.Spr(Body, Art.Get("fx_burbuja"), 0, -11, 202, 1, "burbuja", true);
            Bubble.color = Color.clear;
            for (int i = 0; i < _stun.Length; i++)
            {
                _stun[i] = Gfx.Spr(Body, Art.Get("fx_chispa"), 0, -26, 203, 1, "aturdido", true);
                _stun[i].color = D.C("fff080");
                _stun[i].enabled = false;
            }

            _bars = Gfx.Group(Root, "barras", 0, BarY, true);
            HpBg = Gfx.Rect(_bars, -BarW / 2 - 1, -1, BarW + 2, 6, D.C("181425", 0.95f), 950, true, "hp_fondo");
            HpTrail = Gfx.Rect(_bars, -BarW / 2, 0, BarW, 3, D.C("fff0e0"), 951, true, "hp_estela");
            HpFill = Gfx.Rect(_bars, -BarW / 2, 0, BarW, 3, u.Team == Team.Player ? D.C("52d86a") : D.C("ff4f4f"), 952, true, "hp");
            ShieldFill = Gfx.Rect(_bars, -BarW / 2, 0, BarW, 1, D.C("e8f4ff"), 953, true, "escudo");
            ManaFill = Gfx.Rect(_bars, -BarW / 2, 4, BarW, 1, D.C("5ad0ff"), 952, true, "mana");
            if (u.ManaMax <= 0) HpBg.transform.localScale = new Vector3(BarW + 2, 5, 1);
            if (u.ManaMax <= 0) ManaFill.enabled = false;
            for (int i = 0; i < u.Stars; i++)
                _stars.Add(Gfx.Rect(_bars, -BarW / 2 + i * 3, -3, 2, 2, D.Gold, 954, true, "estrella"));
            SetVisible(false);
        }

        public void SetVisible(bool on) => Root.gameObject.SetActive(on);

        static void SetBar(SpriteRenderer sr, float ratio, float h, float y)
        {
            ratio = Mathf.Clamp01(ratio);
            int w = Mathf.RoundToInt(BarW * ratio);
            sr.enabled = w > 0;
            sr.transform.localScale = new Vector3(Mathf.Max(1, w), h, 1);
            sr.transform.localPosition = D.L(-BarW / 2, y);
        }

        public void Update(float dt, float alpha, float time)
        {
            if (!Root.gameObject.activeSelf) return;
            var pos = Vector2.Lerp(Prev, Cur, alpha);
            float hop = 0;
            if (LeapT >= 0)
            {
                LeapT += dt / 0.38f;
                float k = Mathf.Clamp01(LeapT);
                pos = Vector2.Lerp(LeapFrom, LeapTo, Ease.InOut(k));
                hop = Mathf.Sin(k * Mathf.PI) * 40;
                if (LeapT >= 1) LeapT = -1;
            }
            if (Drop > 0) { Drop -= dt; hop = Mathf.Max(hop, Ease.InCubic(Drop / 0.4f) * 160); }
            if (Cheer > 0) { Cheer -= dt; hop = Mathf.Max(hop, Mathf.Abs(Mathf.Sin(Cheer * 9)) * 5); }
            if (_flying && DeathT < 0) hop += 6 + Mathf.Round(Mathf.Sin(time * 7 + U.Id) * 2);
            Root.position = D.P(pos);

            int order = BattleScreen.Order(pos.y);
            Spr.sortingOrder = order;
            White.sortingOrder = order + 1;
            Bubble.sortingOrder = order + 2;
            foreach (var s in _stun) s.sortingOrder = order + 3;

            var vel = Cur - Prev;
            bool moving = vel.sqrMagnitude > 0.04f && U.Alive && !U.Stunned;
            if (moving && Mathf.Abs(vel.x) > 0.15f) _faceLeft = vel.x < 0;
            var off = Vector2.zero;
            int frame;
            if (LungeT > 0)
            {
                LungeT -= dt;
                float k = Ease.Bump(1 - LungeT / 0.18f);
                off = LungeDir * (Recoil ? -2 : 5) * k;
                if (Mathf.Abs(LungeDir.x) > 0.25f) _faceLeft = LungeDir.x < 0;
                frame = LungeT > 0.1f ? 6 : 7;
            }
            else if (!U.Alive || U.Stunned) frame = 0;
            else if (moving)
            {
                _walk += dt * (6 + U.Speed * 2);
                frame = 2 + (int)_walk % 4;
            }
            else frame = (int)(time * 2.2f + U.Id * 0.37f) % 2;
            if (_flying && U.Alive) frame = moving ? 2 + (int)(time * 14 + U.Id) % 4 : 2 + (int)(time * 10 + U.Id) % 4;
            if (frame != _frame)
            {
                _frame = frame;
                Spr.sprite = Art.UnitFrame(U.Card, U.Team, frame);
                White.sprite = Art.UnitFrame(U.Card, U.Team, frame, true);
            }
            if (Flash > 0) { Flash -= dt; off.x += Random.value < 0.5f ? -1 : 1; }
            Body.localPosition = D.L(off.x, off.y - hop);
            Spr.flipX = White.flipX = _faceLeft;
            float sa = Fade * Mathf.Clamp01(1 - hop / 80) * (_flying ? 0.7f : 1);
            var shc = Shadow.color; shc.a = 0.55f * sa; Shadow.color = shc;
            _foot.color = new Color(0, 0, 0, 0.45f * sa);

            // tinte de estados
            var tint = Color.white;
            if (U.Frozen && U.StunT > 0) tint = D.C("9fe0ff");
            else if (U.SlowT > 0) tint = D.C("c8e8ff");
            if (U.BurnT > 0) tint = Color.Lerp(tint, D.C("ffb080"), (int)(time * 8) % 2 == 0 ? 0.6f : 0.2f);
            if (U.HasteT > 0) tint = Color.Lerp(tint, D.C("fff0a0"), 0.3f);
            if (U.TauntT > 0) tint = Color.Lerp(tint, D.C("ffc0a0"), 0.2f);
            tint.a = Fade;
            Spr.color = tint;
            // destello corto y algo transparente: con muchos golpes seguidos no se queda en blanco
            White.color = new Color(1, 1, 1, Flash > 0.03f ? 0.85f * Fade : 0);

            Bubble.color = U.Shield > 0 && U.Alive ? D.C("bfe6ff", 0.55f + 0.15f * Mathf.Sin(time * 6)) : Color.clear;
            bool stunned = U.Alive && U.StunT > 0 && !U.Frozen;
            for (int i = 0; i < _stun.Length; i++)
            {
                _stun[i].enabled = stunned;
                if (!stunned) continue;
                float a = time * 6 + i * Mathf.PI;
                _stun[i].transform.localPosition = D.L(Mathf.Cos(a) * 7, -27 + Mathf.Sin(a) * 2);
            }

            // barras
            float hp = U.HpRatio;
            Trail = Mathf.Max(hp, Mathf.MoveTowards(Trail, hp, dt * 0.7f));
            SetBar(HpFill, hp, 3, 0);
            SetBar(HpTrail, Trail, 3, 0);
            SetBar(ShieldFill, U.Shield / Mathf.Max(1, U.MaxHp), 1, 0);
            if (U.ManaMax > 0) SetBar(ManaFill, U.Mana / U.ManaMax, 1, 4);
            _bars.gameObject.SetActive(U.Alive && Drop <= 0);
            _bars.localPosition = D.L(0, BarY - hop);

            if (DeathT >= 0)
            {
                DeathT += dt;
                float k = Mathf.Clamp01(DeathT / 0.6f);
                Fade = (int)(DeathT * 16) % 2 == 0 ? 1 - k : (1 - k) * 0.4f;
                Body.localRotation = Quaternion.Euler(0, 0, (_faceLeft ? -1 : 1) * (k > 0.25f ? 90 : 0));
                Body.localPosition += D.L(0, 4 * k);
                if (k >= 1) Root.gameObject.SetActive(false);
            }

            if (U.Alive && U.BurnT > 0)
            {
                _ember -= dt;
                if (_ember <= 0)
                {
                    _ember = 0.1f;
                    var p = D.FromWorld(Body.position) + new Vector2(Random.Range(-6, 6), -Random.Range(6, 20));
                    GameRoot.Instance.Fx.Emit(p, new Vector2(Random.Range(-4, 4), -Random.Range(10, 26)), Pfx.Fire);
                }
            }
        }

        public Vector2 Feet => D.FromWorld(Root.position);
        public Vector2 Chest => Feet + new Vector2(0, -10);
        public Vector2 Head => Feet + new Vector2(0, -32);
    }

    /// <summary>
    /// El combate automático en vertical: tu ejército abajo, el rival arriba. La simulación del núcleo
    /// avanza a pasos fijos y esta pantalla la dibuja con interpolación, efectos y sonido.
    /// </summary>
    public sealed class BattleScreen : GameScreen
    {
        readonly Match _m;
        Battle _b;
        readonly Dictionary<int, UView> _views = new Dictionary<int, UView>();
        readonly Dictionary<int, (SpriteRenderer sr, Vector2 prev, Vector2 cur, ProjKind kind)> _proj =
            new Dictionary<int, (SpriteRenderer, Vector2, Vector2, ProjKind)>();
        int _ev;
        float _acc, _time, _speed = 1;
        bool _running, _ended, _fury, _shot;
        Txt _timer;
        SpriteRenderer _furyTop, _furyBottom;
        Hearts _myHearts, _rivalHearts;
        Button _speedBtn;

        public BattleScreen(Match m) { _m = m; }

        // ---------------------------------------------------------------- mapeo del campo
        /// <summary>X de la simulación es el eje entre bases (tu base abajo); Y es el ancho del campo.</summary>
        public static Vector2 S(Vec2 p) => new Vector2(135 + p.Y * 22, 224 - p.X * 22);
        public static int Order(float sy) => 100 + Mathf.Clamp(Mathf.RoundToInt(sy), 0, 480);
        const float ChestH = 10;

        public override void Enter()
        {
            G.Sfx.Music("battle");
            _b = _m.StartBattle();
            _speed = G.FastBattles ? 2 : 1;

            Gfx.Spr(Root, Art.Get("bg_arena"), D.W / 2, D.H / 2, 0, 1, "fondo");
            _furyTop = Gfx.Rect(Root, 0, 26, D.W, 22, Color.clear, 49, false, "furia");
            _furyBottom = Gfx.Rect(Root, 0, 404, D.W, 22, Color.clear, 49, false, "furia");

            // marcador superior: el rival
            var rv = _m.P(Team.Enemy);
            new Txt(Root, rv.Name, 6, 8, 1, D.C("ff9a9a"), Align.Left, 1005);
            _rivalHearts = new Hearts(Root, D.W - 10, 9, Match.StartLives, 1006, true);
            _rivalHearts.Set(rv.Lives);
            new Txt(Root, "RONDA " + _m.Round, D.W / 2, 19, 1, D.Gold, Align.Center, 1005);

            // marcador inferior: tú
            new Txt(Root, "TÚ", 6, 438, 1, D.Cyan, Align.Left, 1005);
            _myHearts = new Hearts(Root, 10, 452, Match.StartLives, 1006);
            _myHearts.Set(_m.P(Team.Player).Lives);
            _timer = new Txt(Root, "0:45", D.W / 2, 452, 2, D.White, Align.Center, 1005);
            _speedBtn = new Button(Root, _speed > 1 ? "X2" : "X1", D.W - 30, 452, 44, 22, "morado", 1100) { Hotkey = K.Space };

            foreach (var u in _b.Units)
                _views[u.Id] = new UView(Root, u, S(u.Pos));
            _ev = 0;
            Run(Intro());
        }

        // ---------------------------------------------------------------- presentación
        IEnumerator Intro()
        {
            var vs = Gfx.Group(Root, "vs");
            var top = Side(vs, Team.Enemy);
            var bottom = Side(vs, Team.Player);
            var vsTxt = new Txt(vs, "VS", D.W / 2, 240, 4, D.Gold, Align.Center, 2105, true, 0, false, D.C("3a1a08"));
            var glow = Gfx.Sized(vs, Art.Glow, D.W / 2, 240, 120, 120, 2104);
            glow.sharedMaterial = Art.Additive;
            glow.color = D.C("ffb040", 0.7f);
            G.Sfx.Play(Snd.Whoosh);
            float e = 0;
            while (e < 0.45f)
            {
                e += Time.deltaTime;
                float k = Ease.OutBack(e / 0.45f, 1.3f);
                top.position = D.P(D.W / 2, Mathf.LerpUnclamped(-80, 150, k));
                bottom.position = D.P(D.W / 2, Mathf.LerpUnclamped(D.H + 80, 330, k));
                vsTxt.Root.localScale = (e > 0.25f ? Vector3.one : Vector3.zero);
                yield return null;
            }
            G.Sfx.Play(Snd.BigHit);
            G.Shake(0.3f, 3);
            G.Flash(D.C("fff0c0", 0.5f), 0.3f);
            G.Fx.Burst(new Vector2(D.W / 2, 240), 40, Pfx.Sparks.At(2106));
            yield return new WaitForSeconds(1.3f);
            G.Sfx.Play(Snd.Whoosh);
            var fader = new Fader(vs);
            e = 0;
            while (e < 0.35f)
            {
                e += Time.deltaTime;
                float k = Ease.InCubic(e / 0.35f);
                top.position = D.P(D.W / 2, Mathf.Lerp(150, -100, k));
                bottom.position = D.P(D.W / 2, Mathf.Lerp(330, D.H + 100, k));
                fader.Set(1 - k);
                yield return null;
            }
            Object.Destroy(vs.gameObject);

            // las unidades caen al campo, primero las del frente
            var list = new List<UView>(_views.Values);
            list.Sort((a, b) => Mathf.Abs(a.U.Pos.X).CompareTo(Mathf.Abs(b.U.Pos.X)));
            foreach (var uv in list)
            {
                uv.SetVisible(true);
                uv.Drop = 0.4f;
                Run(Land(uv));
                yield return new WaitForSeconds(0.09f);
            }
            yield return new WaitForSeconds(0.5f);
            Run(Banner.Show(Root, "¡A LUCHAR!", "oro", 224, 0.35f, 2));
            G.Sfx.Play(Snd.Fury, 0.5f);
            yield return new WaitForSeconds(0.3f);
            _running = true;
        }

        IEnumerator Land(UView uv)
        {
            yield return new WaitForSeconds(0.4f);
            var p = uv.Feet;
            G.Sfx.Play(Snd.Drop, 0.7f, 0.02f);
            G.Fx.Burst(p, 8, Pfx.Dust);
            G.Shake(0.08f, uv.U.Def.Role == Role.Tanque ? 2 : 1);
            Run(Tw.Pulse(Root, Art.Get("fx_anillo"), p, D.TeamColor(uv.U.Team), 8, 40, 0.4f, 60, true, 0, 0.4f));
        }

        Transform Side(Transform parent, Team t, int _ = 0)
        {
            var g = Gfx.Group(parent, "lado", D.W / 2, t == Team.Enemy ? -80 : D.H + 80);
            var p = Gfx.Nine(g, Art.Panel, 0, 0, 258, 120, 2100, true);
            p.color = t == Team.Player ? D.C("9ac8ff") : D.C("ffa0a0");
            var ps = _m.P(t);
            new Txt(g, t == Team.Player ? "TÚ" : ps.Name, 0, -48, 1, t == Team.Player ? D.Cyan : D.C("ff9a9a"), Align.Center, 2103, true, 0, true);
            int i = 0;
            foreach (var s in ps.Loadout.Slots)
            {
                float x = -93 + i * 62;
                i++;
                if (s == null) continue;
                var d = Cards.Get(s.Id);
                var frame = Gfx.Nine(g, Art.PanelDark, x, 4, 56, 64, 2101, true);
                frame.color = Color.Lerp(Color.white, D.FactionColor(d.Faction), 0.5f);
                Gfx.Spr(g, Art.CardArt(s.Id), x, 30, 2102, 2, "arte", true);
                for (int k = 0; k < s.Stars; k++)
                    Gfx.Spr(g, Art.Get("i_estrella"), x - (s.Stars - 1) * 5.5f + k * 11, -24, 2103, 1, "estrella", true);
                if (d.Count > 1) new Txt(g, "X" + d.Count, x + 20, 28, 1, D.Gold, Align.Right, 2104, true, 0, true);
            }
            return g;
        }

        // ---------------------------------------------------------------- bucle
        public override void Tick(float dt)
        {
            _time += dt;
            if (_speedBtn.Tick(G, dt))
            {
                _speed = _speed > 1 ? 1 : 2;
                G.FastBattles = _speed > 1;
                _speedBtn.SetText(_speed > 1 ? "X2" : "X1");
            }

            if (_running && !_ended)
            {
                _acc += dt * _speed;
                int guard = 0;
                while (_acc >= Battle.Dt && guard++ < 8)
                {
                    _acc -= Battle.Dt;
                    foreach (var v in _views.Values) v.Prev = v.Cur;
                    foreach (var k in new List<int>(_proj.Keys)) { var p = _proj[k]; p.prev = p.cur; _proj[k] = p; }
                    _b.Step();
                    foreach (var v in _views.Values) v.Cur = S(v.U.Pos);
                    foreach (var pr in _b.Projectiles)
                        if (_proj.TryGetValue(pr.Id, out var p)) { p.cur = S(pr.Pos); _proj[pr.Id] = p; }
                    Events();
                    if (_ended) break;
                }
                if (G.AutoPlay && !_shot && _b.Time > 7) { _shot = true; G.Capture("batalla_r" + _m.Round); }
            }

            float alpha = Mathf.Clamp01(_acc / Battle.Dt);
            foreach (var v in _views.Values) v.Update(dt, alpha, _time);
            foreach (var kv in _proj)
            {
                var (sr, prev, cur, kind) = kv.Value;
                var pos = Vector2.Lerp(prev, cur, alpha) + new Vector2(0, -ChestH);
                var dir = cur - prev;
                sr.transform.position = D.P(pos);
                if (dir.sqrMagnitude > 0.01f && kind != ProjKind.Fireball && kind != ProjKind.Shadow && kind != ProjKind.Ember)
                {
                    // giros en pasos de 45° para que el pixel art no se deforme demasiado
                    float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
                    sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(ang / 45) * 45);
                }
                if (Random.value < 0.5f) G.Fx.Emit(pos, Vector2.zero, TrailFx(kind));
            }

            float left = Mathf.Max(0, Battle.MaxTime - _b.Time);
            _timer.Set($"0:{Mathf.CeilToInt(left):00}");
            if (_fury)
            {
                bool on = (int)(_time * 4) % 2 == 0;
                _timer.SetColor(on ? D.Red : D.Orange);
                var fc = D.C("ff2010", on ? 0.35f : 0.18f);
                _furyTop.color = fc;
                _furyBottom.color = fc;
            }
        }

        static PS TrailFx(ProjKind k)
        {
            switch (k)
            {
                case ProjKind.Ember:
                case ProjKind.Bolt:
                case ProjKind.Fireball: return Pfx.Fire;
                case ProjKind.IceShard:
                case ProjKind.FrostArrow: return Pfx.Glow(D.C("a0e8ff", 0.7f));
                case ProjKind.Leaf: return Pfx.Glow(D.C("a0ff80", 0.6f));
                case ProjKind.Shadow: return Pfx.Shadow;
                default: return Pfx.Glow(D.C("fff0c0", 0.4f));
            }
        }

        static string ProjSprite(ProjKind k) => k switch
        {
            ProjKind.Arrow => "fx_flecha",
            ProjKind.FrostArrow => "fx_flecha_hielo",
            ProjKind.IceShard => "fx_esquirla",
            ProjKind.Leaf => "fx_hoja",
            ProjKind.Shadow => "fx_orbe_sombra",
            ProjKind.Ember => "fx_orbe_fuego",
            ProjKind.Bolt => "fx_virote",
            _ => "fx_bola_fuego",
        };

        UView V(int id) => id >= 0 && _views.TryGetValue(id, out var v) ? v : null;
        Vector2 SC(Vec2 p) => S(p) + new Vector2(0, -ChestH);

        // ---------------------------------------------------------------- eventos de la simulación
        void Events()
        {
            for (; _ev < _b.Events.Count; _ev++)
            {
                var e = _b.Events[_ev];
                switch (e.Kind)
                {
                    case BEv.Spawn: if (!_views.ContainsKey(e.Unit)) AddView(e.Unit, false); break;
                    case BEv.Summon: AddView(e.Unit, true); break;
                    case BEv.Attack: OnAttack(e); break;
                    case BEv.Projectile: OnProjectile(e); break;
                    case BEv.ProjectileEnd: OnProjectileEnd(e); break;
                    case BEv.Hit: OnHit(e); break;
                    case BEv.Heal: OnHeal(e); break;
                    case BEv.Cast: OnCast(e); break;
                    case BEv.Spell: Run(SpellCard(e)); break;
                    case BEv.SpellImpact: OnImpact(e); break;
                    case BEv.Status: OnStatus(e); break;
                    case BEv.Death: OnDeath(e); break;
                    case BEv.Leap: OnLeap(e); break;
                    case BEv.Explode: OnExplode(e); break;
                    case BEv.Shield: OnShield(e); break;
                    case BEv.Fury: OnFury(); break;
                    case BEv.End:
                        _ended = true;
                        _ev++;
                        Run(EndSequence());
                        return;
                }
            }
        }

        void AddView(int id, bool summon)
        {
            var u = _b.Get(id);
            if (u == null) return;
            var p = S(u.Pos);
            var v = new UView(Root, u, p);
            _views[id] = v;
            v.SetVisible(true);
            if (summon)
            {
                v.Flash = 0.3f;
                G.Fx.Burst(p, 10, Pfx.Shadow);
                G.Fx.Burst(p + new Vector2(0, -10), 8, Pfx.Magic(D.Purple));
                Run(Tw.Pulse(Root, Art.Get("fx_circulo"), p, D.C("b070ff"), 10, 36, 0.6f, 60, true, 120, 0.4f));
                G.Sfx.Play(Snd.Summon, 0.8f);
            }
        }

        void OnAttack(BEvent e)
        {
            var a = V(e.Unit);
            var t = V(e.Target);
            if (a == null) return;
            var dir = (S(e.Pos2) - S(e.Pos)).normalized;
            a.LungeDir = dir;
            a.LungeT = 0.18f;
            a.Recoil = a.U.Def.IsRanged;
            if (a.U.Def.IsRanged) G.Sfx.Play(Snd.Shoot, 0.45f, 0.05f);
            else if (t != null)
            {
                var p = t.Chest;
                var sr = Gfx.Spr(Root, Art.Get("fx_tajo"), p.x, p.y, 905, 1, "tajo");
                sr.sharedMaterial = Art.Additive;
                sr.flipX = dir.x < 0;
                sr.flipY = dir.y > 0;
                sr.color = a.U.Def.Faction == Faction.Llama ? D.C("ffb060") : a.U.Def.Faction == Faction.Escarcha ? D.C("b0f0ff")
                    : a.U.Def.Faction == Faction.Sombra ? D.C("d0a0ff") : D.C("fff6d0");
                Run(Tw.FadeSprite(sr, 1, 0, 0.16f, true));
                G.Sfx.Play(Snd.Slash, 0.4f, 0.04f);
            }
        }

        void OnProjectile(BEvent e)
        {
            var p = S(e.Pos);
            var sr = Gfx.Spr(Root, Art.Get(ProjSprite(e.Proj)), p.x, p.y - ChestH, 900, 1, "proyectil");
            if (e.Proj != ProjKind.Leaf && e.Proj != ProjKind.Arrow && e.Proj != ProjKind.Bolt) sr.sharedMaterial = Art.Additive;
            _proj[e.Amount] = (sr, p, p, e.Proj);
            if (e.Proj == ProjKind.Fireball) G.Sfx.Play(Snd.Fire, 0.7f);
            if (e.Proj == ProjKind.FrostArrow) G.Sfx.Play(Snd.Ice, 0.4f, 0.1f);
        }

        void OnProjectileEnd(BEvent e)
        {
            if (_proj.TryGetValue(e.Amount, out var p))
            {
                Object.Destroy(p.sr.gameObject);
                _proj.Remove(e.Amount);
            }
            var at = SC(e.Pos);
            switch (e.Proj)
            {
                case ProjKind.Fireball:
                    G.Fx.Burst(at, 26, Pfx.Fire.Faster(2f));
                    G.Fx.Burst(at, 8, Pfx.Smoke);
                    G.Fx.Burst(at, 12, Pfx.Sparks);
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), S(e.Pos), D.C("ff8a30"), 10, e.Radius * 22 * 2.2f, 0.45f, 880, true, 0, 0.5f));
                    G.Sfx.Play(Snd.Explosion, 0.8f);
                    G.Shake(0.25f, 3);
                    G.Flash(D.C("ffb060", 0.25f), 0.2f);
                    break;
                case ProjKind.Ember:
                case ProjKind.Bolt: G.Fx.Burst(at, 6, Pfx.Fire); break;
                case ProjKind.IceShard:
                case ProjKind.FrostArrow: G.Fx.Burst(at, 6, Pfx.Ice); break;
                case ProjKind.Leaf: G.Fx.Burst(at, 4, Pfx.Leaves); break;
                case ProjKind.Shadow: G.Fx.Burst(at, 6, Pfx.Shadow); break;
                default: G.Fx.Burst(at, 4, Pfx.Sparks); break;
            }
        }

        void OnHit(BEvent e)
        {
            var t = V(e.Target);
            if (t == null) return;
            t.Flash = Mathf.Max(t.Flash, e.Big ? 0.11f : 0.06f);
            var p = t.Chest;
            bool absorbed = e.Radius > 0 && e.Radius >= e.Amount - 0.5f;
            if (absorbed)
            {
                G.Fx.Burst(p, 4, Pfx.Sparks.With(Color.white, D.C("80c0ff", 0)));
                G.Sfx.Play(Snd.Shield, 0.3f, 0.08f);
            }
            else G.Fx.Burst(p, e.Big ? 8 : 3, Pfx.Sparks);
            if (e.Big)
            {
                G.Fx.Burst(p, 1, Pfx.Glow(D.C("fff0c0", 0.8f)));
                G.Sfx.Play(Snd.BigHit, 0.7f, 0.05f);
                G.HitStop(0.045f);
                G.Shake(0.12f, 2);
            }
            else G.Sfx.Play(Snd.Hit, 0.45f, 0.035f);
            if (e.Amount > 0 && (e.Big || Random.value < 0.6f))
            {
                var c = absorbed ? D.C("bfe6ff") : e.Big ? D.C("ffcf40") : t.U.Team == Team.Player ? D.C("ff9a9a") : Color.white;
                Run(Tw.Pop(Root, e.Amount.ToString(), t.Head + new Vector2(Random.Range(-6, 6), 0), 1, c, 0.7f, Random.Range(-6, 6)));
            }
        }

        void OnHeal(BEvent e)
        {
            var t = V(e.Target);
            if (t == null || e.Amount <= 0) return;
            G.Fx.Burst(t.Chest, e.Big ? 6 : 2, Pfx.Heal);
            if (e.Big)
            {
                Run(Tw.Pop(Root, "+" + e.Amount, t.Head + new Vector2(Random.Range(-4, 4), 2), 1, D.C("7dff8a"), 0.9f));
                G.Sfx.Play(Snd.Heal, 0.5f, 0.1f);
            }
        }

        void OnCast(BEvent e)
        {
            var a = V(e.Unit);
            if (a == null) return;
            var d = a.U.Def;
            var fc = D.FactionColor(d.Faction);
            Run(Tw.Pulse(Root, Art.Glow, a.Chest, new Color(fc.r, fc.g, fc.b, 0.9f), 10, 50, 0.45f, 880));
            Run(Tw.Pop(Root, d.Ability, a.Head + new Vector2(0, -6), 1, D.Gold, 1.1f));
            G.Fx.Burst(a.Chest, 10, Pfx.Magic(fc));
            G.Sfx.Play(Snd.Magic, 0.6f, 0.08f);
            a.Flash = 0.2f;
            var t = V(e.Target);
            switch (e.Card)
            {
                case CardId.Druida:
                    G.Fx.Burst(a.Chest, 12, Pfx.Leaves);
                    G.Sfx.Play(Snd.Heal);
                    break;
                case CardId.LoboAlba:
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), a.Feet, D.C("ffe070"), 10, 120, 0.6f, 60, true, 0, 0.45f));
                    G.Sfx.Play(Snd.Summon, 0.6f);
                    G.Shake(0.2f, 2);
                    break;
                case CardId.CaballeroBrasa:
                {
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), a.Feet, D.C("ff7a20"), 10, 1.9f * 22 * 2.2f, 0.4f, 880, true, 0, 0.5f));
                    G.Fx.Ring(a.Feet + new Vector2(0, -4), 18, 14, Pfx.Fire.Faster(2f));
                    var slash = Gfx.Spr(Root, Art.Get("fx_tajo"), a.Chest.x, a.Chest.y, 906, 2, "tajo");
                    slash.sharedMaterial = Art.Additive;
                    slash.color = D.C("ff9a40");
                    slash.flipX = a.U.Facing < 0;
                    Run(Tw.FadeSprite(slash, 1, 0, 0.3f, true));
                    G.Sfx.Play(Snd.Fire);
                    G.Shake(0.2f, 2);
                    break;
                }
                case CardId.Asesina:
                    if (t != null)
                    {
                        G.Fx.Burst(t.Chest, 12, Pfx.Shadow);
                        var x = Gfx.Spr(Root, Art.Get("fx_tajo"), t.Chest.x, t.Chest.y, 906, 2, "tajo");
                        x.sharedMaterial = Art.Additive;
                        x.color = D.C("c080ff");
                        x.flipY = true;
                        Run(Tw.FadeSprite(x, 1, 0, 0.3f, true));
                        G.Flash(D.C("6020a0", 0.3f), 0.2f);
                    }
                    break;
                case CardId.Espectro:
                    if (t != null) Run(Drain(t, a));
                    break;
                case CardId.BrujaEscarcha:
                    G.Fx.Burst(a.Chest, 10, Pfx.Snow);
                    break;
                case CardId.Nigromante:
                    G.Fx.Burst(a.Feet, 12, Pfx.Shadow);
                    break;
            }
        }

        IEnumerator Drain(UView from, UView to)
        {
            for (int i = 0; i < 12; i++)
            {
                if (from == null || to == null) yield break;
                var a = from.Chest;
                var b = to.Chest;
                G.Fx.Emit(a + Random.insideUnitCircle * 4, (b - a) * 2.2f, Pfx.Magic(D.C("a060ff")));
                yield return new WaitForSeconds(0.03f);
            }
        }

        void OnStatus(BEvent e)
        {
            if (e.Target < 0)
            {
                // avisos de hechizos que caen del cielo o se lanzan desde la base
                if (e.Card == CardId.LluviaMeteoros) Run(Meteor(S(e.Pos), e.Duration));
                else if (e.Card == CardId.Barril || e.Card == CardId.BombaHielo) Run(BarrelThrow(S(e.Pos2), S(e.Pos), e.Duration, e.Card, e.Radius));
                else if (e.Card == CardId.Tronco) Run(LogRoll(S(e.Pos), S(e.Pos2), e.Duration, e.Radius));
                return;
            }
            var t = V(e.Target);
            if (t == null) return;
            switch (e.Status)
            {
                case StatusFx.Freeze:
                    G.Fx.Burst(t.Chest, 12, Pfx.Ice);
                    Run(Tw.Pulse(Root, Art.Get("fx_burbuja"), t.Chest, D.C("a0e8ff"), 44, 28, 0.35f, 905, true));
                    Run(Tw.Pop(Root, "¡CONGELADO!", t.Head, 1, D.C("a0e8ff"), 1f));
                    G.Sfx.Play(Snd.Ice);
                    break;
                case StatusFx.Stun:
                    G.Fx.Burst(t.Head, 6, Pfx.Sparks.With(Color.white, D.C("fff080", 0)));
                    break;
                case StatusFx.Slow:
                    G.Fx.Burst(t.Chest, 3, Pfx.Snow);
                    break;
                case StatusFx.Burn:
                    G.Fx.Burst(t.Chest, 6, Pfx.Fire);
                    break;
                case StatusFx.Haste:
                    G.Fx.Burst(t.Chest, 6, Pfx.Sparks.With(D.C("fff6b0"), D.C("ffd040", 0)));
                    Run(Tw.Pulse(Root, Art.Glow, t.Chest, D.C("ffe070", 0.7f), 8, 36, 0.4f, 880));
                    break;
                case StatusFx.Taunt:
                    Run(Tw.Pop(Root, "¡AQUÍ!", t.Head, 1, D.C("ff9060"), 1f));
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), t.Feet, D.C("ff6030"), 10, 80, 0.6f, 60, true, 0, 0.45f));
                    break;
                case StatusFx.Blessing:
                    G.Fx.Burst(t.Chest, 10, Pfx.Leaves);
                    G.Fx.Burst(t.Chest, 6, Pfx.Heal);
                    Run(Tw.Pulse(Root, Art.Glow, t.Chest, D.C("80ff80", 0.8f), 10, 46, 0.6f, 880));
                    Run(Tw.Pop(Root, "+VIDA", t.Head, 1, D.C("7dff8a"), 1f));
                    break;
                case StatusFx.Curse:
                    G.Fx.Burst(t.Chest, 10, Pfx.Shadow);
                    Run(Tw.Pulse(Root, Art.Get("fx_circulo"), t.Feet, D.C("a050ff"), 10, 34, 0.7f, 60, true, -90, 0.45f));
                    Run(Tw.Pop(Root, "-ATAQUE", t.Head, 1, D.C("c890ff"), 1f));
                    break;
            }
        }

        IEnumerator Meteor(Vector2 at, float delay)
        {
            var warn = Gfx.Spr(Root, Art.Get("fx_circulo"), at.x, at.y, 60, 1, "aviso");
            warn.sharedMaterial = Art.Additive;
            var met = Gfx.Spr(Root, Art.Get("fx_meteoro"), at.x + 70, at.y - 220, 990, 1, "meteoro");
            met.sharedMaterial = Art.Additive;
            float e = 0;
            float size = 1.6f * 22 * 2 / 32f;
            while (e < delay && warn != null)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / delay);
                warn.transform.localScale = new Vector3(size * (0.6f + 0.4f * k), size * 0.45f * (0.6f + 0.4f * k), 1);
                warn.color = D.C("ff4020", (int)(e * 10) % 2 == 0 ? 0.7f : 0.3f);
                var mp = Vector2.Lerp(at + new Vector2(70, -220), at, Ease.InCubic(k));
                met.transform.position = D.P(mp);
                if (Random.value < 0.7f) G.Fx.Emit(mp, Vector2.zero, Pfx.Fire.At(985));
                yield return null;
            }
            if (warn != null) Object.Destroy(warn.gameObject);
            if (met != null) Object.Destroy(met.gameObject);
        }

        /// <summary>El barril sale volando desde la base de quien lo lanza hasta el grupo más denso.</summary>
        IEnumerator BarrelThrow(Vector2 from, Vector2 to, float time, CardId card, float radius)
        {
            bool ice = card == CardId.BombaHielo;
            from.x = to.x + (from.x - to.x) * 0.2f;
            var warn = Gfx.Spr(Root, Art.Get("fx_circulo"), to.x, to.y, 60, 1, "aviso");
            warn.sharedMaterial = Art.Additive;
            float ws = Mathf.Max(1.5f, radius) * 22 * 2 / 32f;
            warn.transform.localScale = new Vector3(ws, ws * 0.45f, 1);
            var barrel = Gfx.Spr(Root, Art.Get(ice ? "fx_bomba_hielo" : "fx_barril"), from.x, from.y, 990, 1, "barril");
            G.Sfx.Play(Snd.Whoosh, 0.8f);
            float e = 0;
            while (e < time && barrel != null)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / time);
                var p = Vector2.Lerp(from, to, k) + new Vector2(0, -Mathf.Sin(k * Mathf.PI) * 70);
                barrel.transform.position = D.P(p);
                barrel.transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(e * 12) * 90);
                warn.color = D.C(ice ? "60c8ff" : "ff6020", (int)(e * 12) % 2 == 0 ? 0.7f : 0.25f);
                if (Random.value < 0.5f) G.Fx.Emit(p + new Vector2(0, -6), new Vector2(Random.Range(-4, 4), -10), (ice ? Pfx.Snow : Pfx.Embers).At(985));
                yield return null;
            }
            if (warn != null) Object.Destroy(warn.gameObject);
            if (barrel != null) Object.Destroy(barrel.gameObject);
        }

        /// <summary>El tronco baja (o sube) rodando por todo el carril y arrolla a los enemigos.</summary>
        IEnumerator LogRoll(Vector2 from, Vector2 to, float time, float half)
        {
            var log = Gfx.Spr(Root, Art.Get("fx_tronco0"), from.x, from.y, 600, 1, "tronco");
            float w = half * 2 * 22;
            log.transform.localScale = new Vector3(w / 48f, 1, 1);
            G.Sfx.Play(Snd.Whoosh);
            float e = 0, dust = 0, thump = 0;
            while (e < time && log != null)
            {
                e += Time.deltaTime;
                var p = Vector2.Lerp(from, to, e / time);
                log.transform.position = D.P(p.x, p.y - 6);
                log.sortingOrder = Order(p.y) + 2;
                log.sprite = Art.Get((int)(e * 16) % 2 == 0 ? "fx_tronco0" : "fx_tronco1");
                dust -= Time.deltaTime;
                if (dust <= 0)
                {
                    dust = 0.04f;
                    G.Fx.Emit(p + new Vector2(Random.Range(-w / 2, w / 2), 0), new Vector2(Random.Range(-6, 6), Random.Range(-8, 0)), Pfx.Dust);
                    if (Random.value < 0.3f) G.Fx.Emit(p + new Vector2(Random.Range(-w / 2, w / 2), -4), new Vector2(Random.Range(-10, 10), -14), Pfx.Leaves);
                }
                thump -= Time.deltaTime;
                if (thump <= 0) { thump = 0.18f; G.Sfx.Play(Snd.Stomp, 0.35f, 0.1f); G.Shake(0.08f, 1); }
                yield return null;
            }
            if (log != null) Object.Destroy(log.gameObject);
        }

        void OnImpact(BEvent e)
        {
            var at = S(e.Pos);
            if (e.Card == CardId.BombaHielo)
            {
                G.Fx.Burst(at + new Vector2(0, -6), 30, Pfx.Ice.Faster(2.2f));
                G.Fx.Burst(at, 20, Pfx.Snow.Faster(3));
                G.Fx.Ring(at + new Vector2(0, -4), 20, 14, Pfx.Ice);
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("90e0ff"), 10, e.Radius * 22 * 2.4f, 0.5f, 880, true, 0, 0.5f));
                Run(Tw.Pulse(Root, Art.Glow, at + new Vector2(0, -8), D.C("e0f8ff"), 16, 90, 0.35f, 885));
                G.Sfx.Play(Snd.Ice);
                G.Sfx.Play(Snd.Explosion, 0.6f);
                G.Shake(0.3f, 3);
                G.Flash(D.C("c0f0ff", 0.45f), 0.3f);
                G.HitStop(0.06f);
                return;
            }
            G.Fx.Burst(at + new Vector2(0, -6), 34, Pfx.Fire.Faster(2.5f));
            G.Fx.Burst(at, 12, Pfx.Smoke);
            G.Fx.Burst(at, 20, Pfx.Sparks);
            G.Fx.Burst(at, 10, Pfx.Dust);
            Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("ffa040"), 10, e.Radius * 22 * 2.4f, 0.5f, 880, true, 0, 0.5f));
            Run(Tw.Pulse(Root, Art.Glow, at + new Vector2(0, -8), D.C("ffe0a0"), 16, 90, 0.35f, 885));
            G.Sfx.Play(Snd.Explosion);
            G.Shake(0.4f, 4);
            G.Flash(D.C("ffc080", 0.4f), 0.25f);
            G.HitStop(0.07f);
        }

        void OnDeath(BEvent e)
        {
            var t = V(e.Unit);
            if (t == null) return;
            t.DeathT = 0;
            t.Flash = 0.15f;
            var p = t.Chest;
            G.Fx.Burst(p, 10, Pfx.Smoke);
            G.Fx.Burst(p, 6, Pfx.Sparks);
            if (t.U.Def.Faction == Faction.Sombra) G.Fx.Burst(p, 8, Pfx.Shadow);
            Run(Tw.Pulse(Root, Art.Get("i_calavera"), t.Head, Color.white, 11, 11, 0.9f, 1100, false));
            G.Sfx.Play(Snd.Death, 0.7f, 0.05f);
            G.HitStop(0.05f);
            G.Shake(0.12f, 2);
        }

        void OnLeap(BEvent e)
        {
            var v = V(e.Unit);
            if (v == null) return;
            v.LeapFrom = S(e.Pos);
            v.LeapTo = S(e.Pos2);
            v.Prev = v.Cur = v.LeapTo;
            v.LeapT = 0;
            G.Fx.Burst(v.LeapFrom, 12, Pfx.Shadow);
            G.Fx.Burst(v.LeapTo, 12, Pfx.Shadow);
            Run(Tw.Pop(Root, "¡SALTO!", v.LeapFrom + new Vector2(0, -36), 1, D.C("d0a0ff"), 0.8f));
            G.Sfx.Play(Snd.Whoosh);
        }

        void OnExplode(BEvent e)
        {
            var at = S(e.Pos);
            if (e.Card == CardId.GolemHielo)
            {
                G.Fx.Ring(at + new Vector2(0, -6), 22, 10, Pfx.Ice.Faster(1.4f));
                G.Fx.Burst(at, 14, Pfx.Snow.Faster(3));
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("90e0ff"), 10, e.Radius * 22 * 2.4f, 0.5f, 880, true, 0, 0.5f));
                G.Flash(D.C("c0f0ff", 0.35f), 0.25f);
                G.Sfx.Play(Snd.Ice);
                G.Sfx.Play(Snd.Stomp);
                G.Shake(0.3f, 3);
            }
            else
            {
                G.Fx.Burst(at + new Vector2(0, -8), 26, Pfx.Fire.Faster(2.2f));
                G.Fx.Burst(at, 10, Pfx.Smoke);
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("ff7020"), 10, e.Radius * 22 * 2.4f, 0.45f, 880, true, 0, 0.5f));
                G.Sfx.Play(Snd.Explosion, 0.8f);
                G.Shake(0.3f, 3);
                G.Flash(D.C("ff9040", 0.3f), 0.2f);
            }
        }

        void OnShield(BEvent e)
        {
            var t = V(e.Target);
            if (t == null) return;
            Run(Tw.Pulse(Root, Art.Get("fx_burbuja"), t.Chest + new Vector2(0, -1), D.C("d0ecff"), 44, 30, 0.4f, 905));
            Run(Tw.Pop(Root, "+" + e.Amount, t.Head + new Vector2(0, 4), 1, D.C("bfe6ff"), 1f));
            G.Fx.Burst(t.Chest, 6, Pfx.Dust);
            G.Sfx.Play(Snd.Shield);
            G.Sfx.Play(Snd.Stomp, 0.5f);
            G.Shake(0.15f, 2);
        }

        void OnFury()
        {
            _fury = true;
            G.Sfx.Play(Snd.Fury);
            G.Flash(D.C("ff3010", 0.35f), 0.4f);
            G.Shake(0.4f, 2);
            Run(Banner.Show(Root, "¡FURIA!", "rojo", 224, 0.7f, 2, "EL DAÑO SUBE CADA SEGUNDO"));
        }

        IEnumerator SpellCard(BEvent e)
        {
            var team = (Team)e.Unit;
            // la carta asoma por el lado de quien la juega: la tuya por abajo, la del rival por arriba
            float y0 = team == Team.Player ? D.H + 60 : -60;
            float y1 = team == Team.Player ? 360 : 110;
            float x = team == Team.Player ? 40 : D.W - 40;
            var cv = new CardView(Root, e.Card, Mathf.Max(1, e.Amount), x, y0, 2000, false);
            var fcol = D.FactionColor(Cards.Get(e.Card).Faction);
            cv.SetGlow(new Color(fcol.r, fcol.g, fcol.b, 0.7f));
            var from = new Vector2(x, y0);
            var to = new Vector2(x, y1);
            G.Sfx.Play(Snd.Spell);
            float t = 0;
            while (t < 0.35f && cv.Root != null)
            {
                t += Time.deltaTime;
                cv.Root.position = D.P(Vector2.LerpUnclamped(from, to, Ease.OutBack(t / 0.35f)));
                yield return null;
            }
            G.Fx.Burst(to, 14, Pfx.Magic(fcol).At(2010));
            switch (e.Card)
            {
                case CardId.Ventisca:
                    G.Flash(D.C("d0f4ff", 0.45f), 0.4f);
                    float dir = team == Team.Player ? -1 : 1;
                    for (int i = 0; i < 60; i++)
                        G.Fx.Emit(new Vector2(Random.Range(0, D.W), Random.Range(40, 400)), new Vector2(Random.Range(-30, 30), dir * Random.Range(60, 140)), Pfx.Snow);
                    G.Sfx.Play(Snd.Ice);
                    G.Sfx.Play(Snd.Whoosh);
                    break;
                case CardId.LluviaMeteoros:
                    G.Flash(D.C("ff8040", 0.2f), 0.3f);
                    break;
            }
            yield return new WaitForSeconds(0.9f);
            t = 0;
            while (t < 0.3f && cv.Root != null)
            {
                t += Time.deltaTime;
                cv.Root.position = D.P(Vector2.Lerp(to, from, Ease.InCubic(t / 0.3f)));
                yield return null;
            }
            cv.Destroy();
        }

        // ---------------------------------------------------------------- final de la ronda
        IEnumerator EndSequence()
        {
            var winner = _b.Winner;
            G.HitStop(0.35f);
            yield return new WaitForSeconds(0.6f);
            foreach (var kv in _proj) Object.Destroy(kv.Value.sr.gameObject);
            _proj.Clear();
            int beforeMe = _m.P(Team.Player).Lives, beforeRival = _m.P(Team.Enemy).Lives;
            var loss = _m.ApplyResult();

            string title, color, sub;
            if (winner == Team.Player)
            {
                title = "¡RONDA GANADA!"; color = "oro";
                sub = loss[1] >= 2 ? "¡APLASTANTE! EL RIVAL PIERDE 2 VIDAS" : "EL RIVAL PIERDE 1 VIDA";
                G.Sfx.Play(Snd.RoundWin);
                foreach (var v in _views.Values) if (v.U.Alive && v.U.Team == Team.Player) v.Cheer = 1.2f;
                for (int i = 0; i < 4; i++)
                    G.Fx.Burst(new Vector2(Random.Range(30, D.W - 30), -6), 18, Pfx.Confetti.With(Col(i), Col(i + 3)).Angles(240, 300));
            }
            else if (winner == Team.Enemy)
            {
                title = "RONDA PERDIDA"; color = "rojo";
                sub = loss[0] >= 2 ? "PIERDES 2 VIDAS" : "PIERDES 1 VIDA";
                G.Sfx.Play(Snd.RoundLose);
                foreach (var v in _views.Values) if (v.U.Alive && v.U.Team == Team.Enemy) v.Cheer = 1.2f;
            }
            else
            {
                title = "EMPATE"; color = "azul";
                sub = "LOS DOS PERDÉIS 1 VIDA";
                G.Sfx.Play(Snd.RoundLose, 0.6f);
            }
            if (G.AutoPlay) G.Capture("fin_r" + _m.Round);
            Run(Banner.Show(Root, title, color, 224, 1.6f, 2, sub));
            yield return new WaitForSeconds(0.9f);
            for (int i = 0; i < loss[0]; i++) { Run(_myHearts.Break(G, beforeMe - 1 - i)); yield return new WaitForSeconds(0.25f); }
            for (int i = 0; i < loss[1]; i++) { Run(_rivalHearts.Break(G, beforeRival - 1 - i)); yield return new WaitForSeconds(0.25f); }
            yield return new WaitForSeconds(1.6f);
            if (_m.Over) G.Go(new ResultScreen(_m));
            else G.Go(new DraftScreen(_m));
        }

        static Color Col(int i) => Pfx.ConfettiColors[i % Pfx.ConfettiColors.Length];
    }
}
