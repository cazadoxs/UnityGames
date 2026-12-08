using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>Vista de una unidad en combate: sombra, cuerpo, destello, barras, estrellas y estados.</summary>
    sealed class UView
    {
        public readonly BUnit U;
        public readonly Transform Root, Body;
        public readonly SpriteRenderer Spr, White, Shadow, Ring, Bubble, HpBg, HpFill, HpTrail, ShieldFill, ManaBg, ManaFill;
        readonly SpriteRenderer[] _stun = new SpriteRenderer[3];
        readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        readonly Transform _bars;
        public Vector2 Prev, Cur;
        public float Flash, LungeT, Trail = 1, Drop, DeathT = -1, LeapT = -1, Fade = 1, Cheer;
        public Vector2 LungeDir, LeapFrom, LeapTo;
        public bool Recoil;
        float _ember;
        public readonly float BaseScale;
        const float BarW = 124;

        public UView(Transform parent, BUnit u, Vector2 at)
        {
            U = u;
            Prev = Cur = at;
            Root = Gfx.Group(parent, "u_" + u.Card);
            Root.position = D.P(at);
            BaseScale = (u.Card == CardId.Esqueleto || u.Card == CardId.Diablillo ? 0.72f : u.Def.Role == Role.Tanque ? 0.95f : 0.84f)
                        * (1 + 0.07f * (u.Stars - 1));
            Shadow = Gfx.Sized(Root, Art.Get("ui_sombra"), 0, 0, 150 * BaseScale / 0.84f, 44, 50, true, "sombra");
            Shadow.color = new Color(0, 0, 0, 0.45f);
            Ring = Gfx.Spr(Root, Art.Get("fx_circulo"), 0, 0, 51, 1, "aro", true);
            Ring.color = u.Team == Team.Player ? D.C("4ab0ff", 0.55f) : D.C("ff4a4a", 0.55f);
            Ring.transform.localScale = new Vector3(0.62f * BaseScale / 0.84f, 0.2f * BaseScale / 0.84f, 1);
            Ring.sharedMaterial = Art.Additive;

            Body = Gfx.Group(Root, "cuerpo", 0, 0, true);
            Spr = Gfx.Spr(Body, Art.Unit(u.Card), 0, 0, 200, 1, "spr", true);
            White = Gfx.Spr(Body, Art.UnitWhite(u.Card), 0, 0, 201, 1, "blanco", true);
            White.color = Color.clear;
            Bubble = Gfx.Spr(Body, Art.Get("fx_burbuja"), 0, -100, 202, 0.95f, "burbuja", true);
            Bubble.color = Color.clear;
            for (int i = 0; i < 3; i++)
            {
                _stun[i] = Gfx.Sized(Body, Art.Get("i_estrella"), 0, -210, 30, 30, 203, true, "aturdido");
                _stun[i].enabled = false;
            }

            _bars = Gfx.Group(Root, "barras", 0, -230 * BaseScale, true);
            HpBg = Gfx.Nine(_bars, Art.Bar, 0, 0, BarW + 8, 22, 950, true, "hp_fondo");
            HpBg.color = new Color(0.08f, 0.05f, 0.14f, 0.95f);
            HpTrail = Gfx.Nine(_bars, Art.Bar, 0, 0, BarW, 16, 951, true, "hp_estela");
            HpTrail.color = D.C("fff0e0");
            HpFill = Gfx.Nine(_bars, Art.BarShine, 0, 0, BarW, 16, 952, true, "hp");
            HpFill.color = u.Team == Team.Player ? D.C("52d86a") : D.C("ff4f4f");
            ShieldFill = Gfx.Nine(_bars, Art.BarShine, 0, 0, BarW, 10, 953, true, "escudo");
            ShieldFill.color = D.C("e8f4ff", 0.9f);
            ManaBg = Gfx.Nine(_bars, Art.Bar, 0, 16, BarW + 8, 12, 950, true, "mana_fondo");
            ManaBg.color = new Color(0.08f, 0.05f, 0.14f, 0.95f);
            ManaFill = Gfx.Nine(_bars, Art.BarShine, 0, 16, BarW, 8, 952, true, "mana");
            ManaFill.color = D.C("5ad0ff");
            if (u.ManaMax <= 0) { ManaBg.enabled = false; ManaFill.enabled = false; }
            for (int i = 0; i < u.Stars; i++)
                _stars.Add(Gfx.Sized(_bars, Art.Get("i_estrella"), -BarW / 2 - 18 - i * 0, -4 - i * 0, 30, 30, 954, true, "estrella"));
            for (int i = 0; i < _stars.Count; i++) _stars[i].transform.localPosition = D.L(-BarW / 2 - 16, 8 - i * 18);
            SetVisible(false);
        }

        public void SetVisible(bool on)
        {
            Root.gameObject.SetActive(on);
        }

        static void SetBar(SpriteRenderer sr, float ratio, float h, float y)
        {
            ratio = Mathf.Clamp01(ratio);
            sr.enabled = ratio > 0.005f;
            float w = Mathf.Max(h + 2, BarW * ratio);
            Gfx.SetNine(sr, w, h);
            sr.transform.localPosition = D.L(-BarW / 2 + w / 2, y);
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
                hop = Mathf.Sin(k * Mathf.PI) * 220;
                if (LeapT >= 1) LeapT = -1;
            }
            if (Drop > 0) { Drop -= dt; hop = Mathf.Max(hop, Ease.InCubic(Drop / 0.4f) * 700); }
            if (Cheer > 0) { Cheer -= dt; hop = Mathf.Max(hop, Mathf.Abs(Mathf.Sin(Cheer * 9)) * 40); }
            Root.position = D.P(pos);

            float depth = BattleScreen.DepthScale(pos.y);
            int order = BattleScreen.Order(pos.y);
            Spr.sortingOrder = order;
            White.sortingOrder = order + 1;
            Bubble.sortingOrder = order + 2;
            foreach (var s in _stun) s.sortingOrder = order + 3;
            Root.localScale = new Vector3(depth, depth, 1);

            bool moving = (Cur - Prev).sqrMagnitude > 0.6f && U.Alive && !U.Stunned;
            float bob = moving ? Mathf.Abs(Mathf.Sin(time * 11 + U.Id)) * 9 : 0;
            float sq = moving ? 1 + Mathf.Sin(time * 22 + U.Id * 2) * 0.03f : 1 + Mathf.Sin(time * 3 + U.Id) * 0.018f;
            var off = Vector2.zero;
            if (LungeT > 0)
            {
                LungeT -= dt;
                float k = Ease.Bump(1 - LungeT / 0.18f);
                off = LungeDir * (Recoil ? -14 : 34) * k;
                sq *= 1 - 0.08f * k;
            }
            if (Flash > 0) { Flash -= dt; off += new Vector2(Random.Range(-4f, 4f), 0); }
            Body.localPosition = D.L(off.x, off.y - bob - hop);
            float sx = BaseScale / sq, sy = BaseScale * sq;
            Body.localScale = new Vector3(sx, sy, 1);
            Spr.flipX = White.flipX = U.Facing < 0;
            Shadow.transform.localScale = new Vector3(Shadow.transform.localScale.x, Shadow.transform.localScale.y, 1);
            var shc = Shadow.color; shc.a = 0.45f * Fade * Mathf.Clamp01(1 - hop / 400); Shadow.color = shc;

            // tinte de estados
            var tint = Color.white;
            if (U.Frozen && U.StunT > 0) tint = D.C("9fe0ff");
            else if (U.SlowT > 0) tint = D.C("c8e8ff");
            if (U.BurnT > 0) tint = Color.Lerp(tint, D.C("ffb080"), 0.5f + 0.2f * Mathf.Sin(time * 14));
            if (U.HasteT > 0) tint = Color.Lerp(tint, D.C("fff0a0"), 0.25f);
            tint.a = Fade;
            Spr.color = tint;
            White.color = new Color(1, 1, 1, Mathf.Clamp01(Flash / 0.12f) * Fade);

            Bubble.color = U.Shield > 0 && U.Alive ? D.C("bfe6ff", 0.5f + 0.15f * Mathf.Sin(time * 6)) : Color.clear;
            bool stunned = U.Alive && U.StunT > 0 && !U.Frozen;
            for (int i = 0; i < 3; i++)
            {
                _stun[i].enabled = stunned;
                if (!stunned) continue;
                float a = time * 5 + i * 2.094f;
                _stun[i].transform.localPosition = D.L(Mathf.Cos(a) * 44, -215 + Mathf.Sin(a) * 12);
            }
            Ring.color = new Color(Ring.color.r, Ring.color.g, Ring.color.b, (U.TauntT > 0 ? 0.9f : 0.5f) * Fade);

            // barras
            float hp = U.HpRatio;
            Trail = Mathf.Max(hp, Mathf.MoveTowards(Trail, hp, dt * 0.7f));
            SetBar(HpFill, hp, 16, 0);
            SetBar(HpTrail, Trail, 16, 0);
            SetBar(ShieldFill, U.Shield / Mathf.Max(1, U.MaxHp), 8, -4);
            if (U.ManaMax > 0) SetBar(ManaFill, U.Mana / U.ManaMax, 8, 16);
            _bars.gameObject.SetActive(U.Alive && Drop <= 0);
            _bars.localPosition = D.L(0, -230 * BaseScale - hop);

            if (DeathT >= 0)
            {
                DeathT += dt;
                float k = Mathf.Clamp01(DeathT / 0.7f);
                Fade = 1 - k;
                Body.localRotation = Quaternion.Euler(0, 0, (U.Facing > 0 ? 1 : -1) * 80 * Ease.OutCubic(k));
                Body.localPosition += D.L(0, 30 * k);
                if (k >= 1) Root.gameObject.SetActive(false);
            }

            if (U.Alive && U.BurnT > 0)
            {
                _ember -= dt;
                if (_ember <= 0)
                {
                    _ember = 0.08f;
                    var p = D.FromWorld(Body.position) + new Vector2(Random.Range(-30, 30), -Random.Range(40, 140) * BaseScale);
                    GameRoot.Instance.Fx.Emit(p, new Vector2(Random.Range(-20, 20), -Random.Range(40, 120)), Pfx.Fire.Bigger(0.5f));
                }
            }
        }

        /// <summary>Punto del pecho en coordenadas de diseño.</summary>
        public Vector2 Chest => D.FromWorld(Root.position) + new Vector2(0, -100 * BaseScale * Root.localScale.y);
        public Vector2 Head => D.FromWorld(Root.position) + new Vector2(0, -250 * BaseScale * Root.localScale.y);
    }

    /// <summary>
    /// El combate automático: la simulación del núcleo avanza a pasos fijos y esta pantalla la dibuja
    /// con interpolación, efectos y sonido a partir de la lista de eventos.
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
        Txt _timer, _timerSub;
        SpriteRenderer _furyVignette;
        Hearts _myHearts, _rivalHearts;
        Button _speedBtn;

        public BattleScreen(Match m) { _m = m; }

        // ---------------------------------------------------------------- mapeo del campo
        public static Vector2 S(Vec2 p) => new Vector2(960 + p.X * 95, 715 + p.Y * 95);
        public static float DepthScale(float sy) => Mathf.Lerp(0.86f, 1.04f, Mathf.InverseLerp(470, 960, sy));
        public static int Order(float sy) => 100 + Mathf.Clamp((int)((sy - 400) * 1.2f), 0, 700) * 1;

        public override void Enter()
        {
            G.Sfx.Music("battle");
            _b = _m.StartBattle();
            _speed = G.FastBattles ? 2 : 1;

            Gfx.Spr(Root, Art.Get("bg_arena"), D.W / 2, D.H / 2, 0, 1, "fondo");
            var v = Gfx.Sized(Root, Art.Get("ui_vineta"), D.W / 2, D.H / 2, D.W, D.H, 960, false, "vineta");
            v.color = new Color(1, 1, 1, 0.55f);
            _furyVignette = Gfx.Sized(Root, Art.Get("ui_vineta"), D.W / 2, D.H / 2, D.W, D.H, 961, false, "furia");
            _furyVignette.color = Color.clear;

            // marcador
            var top = Gfx.Nine(Root, Art.Panel, D.W / 2, 58, D.W + 60, 130, 1000, false, "barra");
            top.color = new Color(1, 1, 1, 0.95f);
            new Txt(Root, "Tú", 50, 44, 36, D.Cyan, Align.Left, 1005);
            _myHearts = new Hearts(Root, 70, 92, Match.StartLives, 50, 1006);
            _myHearts.Set(_m.P(Team.Player).Lives);
            new Txt(Root, _m.P(Team.Enemy).Name, D.W - 50, 44, 36, D.C("ff8a8a"), Align.Right, 1005);
            _rivalHearts = new Hearts(Root, D.W - 70, 92, Match.StartLives, 50, 1006, true);
            _rivalHearts.Set(_m.P(Team.Enemy).Lives);
            _timer = new Txt(Root, "0:45", D.W / 2, 46, 56, D.White, Align.Center, 1005);
            _timerSub = new Txt(Root, "RONDA " + _m.Round, D.W / 2, 96, 24, D.Gold, Align.Center, 1005);
            _speedBtn = new Button(Root, "", 1810, 1030, 180, 76, "morado", 1100, 30) { Hotkey = K.Space };
            _speedBtn.SetText(_speed > 1 ? "x2" : "x1");

            foreach (var u in _b.Units)
                _views[u.Id] = new UView(Root, u, S(u.Pos));
            _ev = 0;
            Run(Intro());
        }

        // ---------------------------------------------------------------- presentación
        IEnumerator Intro()
        {
            var vs = Gfx.Group(Root, "vs");
            var left = Side(vs, Team.Player, -1);
            var right = Side(vs, Team.Enemy, 1);
            var vsTxt = new Txt(vs, "VS", D.W / 2, 540, 160, D.Gold, Align.Center, 2105, true, 0, false, D.C("3a1a08"));
            var glow = Gfx.Sized(vs, Art.Glow, D.W / 2, 540, 700, 700, 2104);
            glow.sharedMaterial = Art.Additive;
            glow.color = D.C("ffb040", 0.7f);
            G.Sfx.Play(Snd.Whoosh);
            float e = 0;
            while (e < 0.45f)
            {
                e += Time.deltaTime;
                float k = Ease.OutBack(e / 0.45f, 1.3f);
                left.position = D.P(Mathf.Lerp(-500, 500, k), 540);
                right.position = D.P(Mathf.Lerp(D.W + 500, D.W - 500, k), 540);
                float vk = Ease.OutElastic(Mathf.Clamp01((e - 0.15f) / 0.3f));
                vsTxt.Root.localScale = new Vector3(vk, vk, 1);
                yield return null;
            }
            G.Sfx.Play(Snd.BigHit);
            G.Shake(0.3f, 14);
            G.Flash(D.C("fff0c0", 0.5f), 0.3f);
            G.Fx.Burst(new Vector2(D.W / 2, 540), 40, Pfx.Sparks.Bigger(1.5f).At(2106));
            yield return new WaitForSeconds(1.3f);
            G.Sfx.Play(Snd.Whoosh);
            var fader = new Fader(vs);
            e = 0;
            while (e < 0.35f)
            {
                e += Time.deltaTime;
                float k = Ease.InCubic(e / 0.35f);
                left.position = D.P(Mathf.Lerp(500, -600, k), 540);
                right.position = D.P(Mathf.Lerp(D.W - 500, D.W + 600, k), 540);
                fader.Set(1 - k);
                yield return null;
            }
            Object.Destroy(vs.gameObject);

            // las unidades caen al campo
            var list = new List<UView>(_views.Values);
            list.Sort((a, b) => Mathf.Abs(a.U.Pos.X).CompareTo(Mathf.Abs(b.U.Pos.X)));
            foreach (var uv in list)
            {
                uv.SetVisible(true);
                uv.Drop = 0.4f;
                Run(Land(uv));
                yield return new WaitForSeconds(0.11f);
            }
            yield return new WaitForSeconds(0.5f);
            Run(Banner.Show(Root, "¡A LUCHAR!", "oro", 330, 0.35f, 84));
            G.Sfx.Play(Snd.Fury, 0.5f);
            yield return new WaitForSeconds(0.3f);
            _running = true;
        }

        IEnumerator Land(UView uv)
        {
            yield return new WaitForSeconds(0.4f);
            var p = D.FromWorld(uv.Root.position);
            G.Sfx.Play(Snd.Drop, 0.7f, 0.02f);
            G.Fx.Burst(p, 12, Pfx.Dust);
            G.Shake(0.08f, uv.U.Def.Role == Role.Tanque ? 10 : 5);
            Run(Tw.Pulse(Root, Art.Get("fx_anillo"), p, uv.U.Team == Team.Player ? D.C("60c0ff") : D.C("ff6060"), 60, 260, 0.4f, 60, true, 0, 0.3f));
        }

        Transform Side(Transform parent, Team t, int dir)
        {
            var g = Gfx.Group(parent, "lado", dir < 0 ? -500 : D.W + 500, 540);
            var p = Gfx.Nine(g, Art.Panel, 0, 0, 900, 330, 2100, true);
            p.color = t == Team.Player ? D.C("7ab8ff") : D.C("ff8a8a");
            var ps = _m.P(t);
            new Txt(g, t == Team.Player ? "TÚ" : ps.Name, 0, -118, 52, t == Team.Player ? D.Cyan : D.C("ff9a9a"), Align.Center, 2103, true, 0, true);
            int i = 0;
            foreach (var s in ps.Loadout.Slots)
            {
                float x = -315 + i * 210;
                i++;
                if (s == null) continue;
                var d = Cards.Get(s.Id);
                var frame = Gfx.Nine(g, Art.PanelLight, x, 40, 190, 190, 2101, true);
                frame.color = D.FactionColor(d.Faction);
                var a = Gfx.Spr(g, Art.CardArt(s.Id), x, 40, 2102, 1, "arte", true);
                Gfx.SetSize(a, 170, 170);
                if (dir > 0 && !d.IsSpell) a.flipX = true;
                for (int k = 0; k < s.Stars; k++)
                    Gfx.Sized(g, Art.Get("i_estrella"), x - (s.Stars - 1) * 16 + k * 32, 128, 36, 36, 2103, true);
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
                _speedBtn.SetText(_speed > 1 ? "x2" : "x1");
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
                var pos = Vector2.Lerp(prev, cur, alpha) + new Vector2(0, -95);
                var dir = cur - prev;
                sr.transform.position = D.P(pos);
                if (dir.sqrMagnitude > 0.01f && kind != ProjKind.Fireball && kind != ProjKind.Shadow && kind != ProjKind.Ember)
                    sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg);
                else sr.transform.Rotate(0, 0, 360 * dt);
                if (Random.value < 0.6f) G.Fx.Emit(pos, Vector2.zero, TrailFx(kind));
            }

            float left = Mathf.Max(0, Battle.MaxTime - _b.Time);
            _timer.Set($"0:{Mathf.CeilToInt(left):00}");
            if (_fury)
            {
                _timer.SetColor(Color.Lerp(D.Red, D.Orange, Mathf.PingPong(_time * 3, 1)));
                _furyVignette.color = D.C("ff2010", 0.35f + 0.15f * Mathf.Sin(_time * 5));
            }
        }

        static PS TrailFx(ProjKind k)
        {
            switch (k)
            {
                case ProjKind.Ember:
                case ProjKind.Fireball: return Pfx.Fire.Faster(0.3f).Bigger(k == ProjKind.Fireball ? 0.9f : 0.5f);
                case ProjKind.IceShard:
                case ProjKind.FrostArrow: return Pfx.Glow(D.C("a0e8ff", 0.6f)).Bigger(0.25f);
                case ProjKind.Leaf: return Pfx.Glow(D.C("a0ff80", 0.5f)).Bigger(0.2f);
                case ProjKind.Shadow: return Pfx.Shadow.Bigger(0.4f).Faster(0.2f);
                default: return Pfx.Glow(D.C("fff0c0", 0.35f)).Bigger(0.15f);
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
            _ => "fx_bola_fuego",
        };

        UView V(int id) => id >= 0 && _views.TryGetValue(id, out var v) ? v : null;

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
            var v = new UView(Root, u, S(u.Pos));
            _views[id] = v;
            v.SetVisible(true);
            var p = S(u.Pos);
            if (summon)
            {
                v.Flash = 0.3f;
                G.Fx.Burst(p, 16, Pfx.Shadow);
                G.Fx.Burst(p + new Vector2(0, -60), 12, Pfx.Magic(D.Purple));
                Run(Tw.Pulse(Root, Art.Get("fx_circulo"), p, D.C("b070ff"), 80, 240, 0.6f, 60, true, 120, 0.35f));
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
                var sr = Gfx.Spr(Root, Art.Get("fx_tajo"), p.x, p.y, 905, 0.9f, "tajo");
                sr.sharedMaterial = Art.Additive;
                sr.flipX = dir.x < 0;
                sr.color = a.U.Def.Faction == Faction.Llama ? D.C("ffb060") : a.U.Def.Faction == Faction.Escarcha ? D.C("b0f0ff")
                    : a.U.Def.Faction == Faction.Sombra ? D.C("d0a0ff") : D.C("fff6d0");
                sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-25f, 25f));
                Run(Tw.FadeSprite(sr, 1, 0, 0.18f, true));
                G.Sfx.Play(Snd.Slash, 0.4f, 0.04f);
            }
        }

        void OnProjectile(BEvent e)
        {
            var p = S(e.Pos);
            var sr = Gfx.Spr(Root, Art.Get(ProjSprite(e.Proj)), p.x, p.y - 95, 900, 1, "proyectil");
            float size = e.Proj == ProjKind.Fireball ? 110 : e.Proj == ProjKind.Arrow || e.Proj == ProjKind.FrostArrow ? 90 : 60;
            float w = sr.sprite.rect.width;
            sr.transform.localScale = Vector3.one * (size / w);
            if (e.Proj != ProjKind.Leaf && e.Proj != ProjKind.Arrow) sr.sharedMaterial = Art.Additive;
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
            var at = S(e.Pos) + new Vector2(0, -95);
            switch (e.Proj)
            {
                case ProjKind.Fireball:
                    G.Fx.Burst(at, 40, Pfx.Fire.Faster(2f).Bigger(1.3f));
                    G.Fx.Burst(at, 12, Pfx.Smoke.Bigger(1.3f));
                    G.Fx.Burst(at, 20, Pfx.Sparks);
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at + new Vector2(0, 95), D.C("ff8a30"), 60, e.Radius * 95 * 2.4f, 0.45f, 880, true, 0, 0.45f));
                    G.Sfx.Play(Snd.Explosion, 0.8f);
                    G.Shake(0.25f, 12);
                    G.Flash(D.C("ffb060", 0.25f), 0.2f);
                    break;
                case ProjKind.Ember: G.Fx.Burst(at, 10, Pfx.Fire.Bigger(0.6f)); break;
                case ProjKind.IceShard:
                case ProjKind.FrostArrow: G.Fx.Burst(at, 8, Pfx.Ice.Bigger(0.7f)); break;
                case ProjKind.Leaf: G.Fx.Burst(at, 6, Pfx.Leaves); break;
                case ProjKind.Shadow: G.Fx.Burst(at, 8, Pfx.Shadow.Bigger(0.7f)); break;
                default: G.Fx.Burst(at, 6, Pfx.Sparks.Bigger(0.6f)); break;
            }
        }

        void OnHit(BEvent e)
        {
            var t = V(e.Target);
            if (t == null) return;
            t.Flash = e.Big ? 0.14f : 0.1f;
            var p = t.Chest;
            bool absorbed = e.Radius > 0 && e.Radius >= e.Amount - 0.5f;
            if (absorbed)
            {
                G.Fx.Burst(p, 6, Pfx.Sparks.With(Color.white, D.C("80c0ff", 0)));
                G.Sfx.Play(Snd.Shield, 0.3f, 0.08f);
            }
            else G.Fx.Burst(p, e.Big ? 12 : 5, Pfx.Sparks.Bigger(e.Big ? 1.2f : 0.8f));
            if (e.Big)
            {
                G.Fx.Burst(p, 1, Pfx.Glow(D.C("fff0c0", 0.8f)));
                G.Sfx.Play(Snd.BigHit, 0.7f, 0.05f);
                G.HitStop(0.045f);
                G.Shake(0.12f, 7);
            }
            else G.Sfx.Play(Snd.Hit, 0.45f, 0.035f);
            if (e.Amount > 0)
            {
                var c = absorbed ? D.C("bfe6ff") : e.Big ? D.C("ffcf40") : t.U.Team == Team.Player ? D.C("ff9a9a") : Color.white;
                float size = e.Big ? 50 : 34;
                Run(Tw.Pop(Root, e.Amount.ToString(), t.Head + new Vector2(Random.Range(-30, 30), 0), size, c, 0.8f, Random.Range(-30, 30)));
            }
        }

        void OnHeal(BEvent e)
        {
            var t = V(e.Target);
            if (t == null || e.Amount <= 0) return;
            G.Fx.Burst(t.Chest, e.Big ? 8 : 3, Pfx.Heal);
            if (e.Big)
            {
                Run(Tw.Pop(Root, "+" + e.Amount, t.Head + new Vector2(Random.Range(-20, 20), 10), 38, D.C("7dff8a"), 0.9f));
                G.Sfx.Play(Snd.Heal, 0.5f, 0.1f);
            }
        }

        void OnCast(BEvent e)
        {
            var a = V(e.Unit);
            if (a == null) return;
            var d = a.U.Def;
            var fc = D.FactionColor(d.Faction);
            Run(Tw.Pulse(Root, Art.Glow, a.Chest, new Color(fc.r, fc.g, fc.b, 0.9f), 80, 340, 0.45f, 880));
            Run(Tw.Pop(Root, d.Ability, a.Head + new Vector2(0, -30), 32, D.Gold, 1.1f));
            G.Fx.Burst(a.Chest, 14, Pfx.Magic(fc));
            G.Sfx.Play(Snd.Magic, 0.6f, 0.08f);
            a.Flash = 0.2f;
            var t = V(e.Target);
            switch (e.Card)
            {
                case CardId.Druida:
                    G.Fx.Burst(a.Chest, 18, Pfx.Leaves);
                    G.Sfx.Play(Snd.Heal);
                    break;
                case CardId.LoboAlba:
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), S(a.U.Pos), D.C("ffe070"), 60, 700, 0.6f, 60, true, 0, 0.35f));
                    G.Sfx.Play(Snd.Summon, 0.6f);
                    G.Shake(0.2f, 6);
                    break;
                case CardId.CaballeroBrasa:
                {
                    var p = S(a.U.Pos);
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), p, D.C("ff7a20"), 60, 1.9f * 95 * 2.2f, 0.4f, 880, true, 0, 0.4f));
                    G.Fx.Ring(p + new Vector2(0, -40), 26, 60, Pfx.Fire.Faster(2.2f));
                    var slash = Gfx.Spr(Root, Art.Get("fx_tajo"), a.Chest.x, a.Chest.y, 906, 2.2f, "tajo");
                    slash.sharedMaterial = Art.Additive;
                    slash.color = D.C("ff9a40");
                    slash.flipX = a.U.Facing < 0;
                    Run(Tw.FadeSprite(slash, 1, 0, 0.3f, true));
                    G.Sfx.Play(Snd.Fire);
                    G.Shake(0.2f, 9);
                    break;
                }
                case CardId.Asesina:
                    if (t != null)
                    {
                        G.Fx.Burst(t.Chest, 20, Pfx.Shadow);
                        var x = Gfx.Spr(Root, Art.Get("fx_tajo"), t.Chest.x, t.Chest.y, 906, 1.8f, "tajo");
                        x.sharedMaterial = Art.Additive;
                        x.color = D.C("c080ff");
                        x.transform.rotation = Quaternion.Euler(0, 0, 35);
                        Run(Tw.FadeSprite(x, 1, 0, 0.3f, true));
                        G.Flash(D.C("6020a0", 0.3f), 0.2f);
                    }
                    break;
                case CardId.Espectro:
                    if (t != null) Run(Drain(t, a));
                    break;
                case CardId.BrujaEscarcha:
                    G.Fx.Burst(a.Chest, 16, Pfx.Snow);
                    break;
                case CardId.Nigromante:
                    G.Fx.Burst(S(a.U.Pos), 20, Pfx.Shadow.Bigger(1.3f));
                    break;
            }
        }

        IEnumerator Drain(UView from, UView to)
        {
            for (int i = 0; i < 14; i++)
            {
                if (from == null || to == null) yield break;
                var a = from.Chest;
                var b = to.Chest;
                G.Fx.Emit(a + Random.insideUnitCircle * 20, (b - a) * 2.2f, Pfx.Magic(D.C("a060ff")).Bigger(1.4f));
                yield return new WaitForSeconds(0.025f);
            }
        }

        void OnStatus(BEvent e)
        {
            if (e.Target < 0)
            {
                // aviso de meteoro
                if (e.Card == CardId.LluviaMeteoros) Run(Meteor(S(e.Pos), e.Duration));
                return;
            }
            var t = V(e.Target);
            if (t == null) return;
            switch (e.Status)
            {
                case StatusFx.Freeze:
                    G.Fx.Burst(t.Chest, 18, Pfx.Ice);
                    Run(Tw.Pulse(Root, Art.Get("fx_burbuja"), t.Chest, D.C("a0e8ff"), 260, 180, 0.35f, 905, true));
                    Run(Tw.Pop(Root, "¡Congelado!", t.Head, 30, D.C("a0e8ff"), 1f));
                    G.Sfx.Play(Snd.Ice);
                    break;
                case StatusFx.Stun:
                    G.Fx.Burst(t.Head, 8, Pfx.Sparks.With(Color.white, D.C("fff080", 0)));
                    break;
                case StatusFx.Slow:
                    G.Fx.Burst(t.Chest, 5, Pfx.Snow);
                    break;
                case StatusFx.Burn:
                    G.Fx.Burst(t.Chest, 8, Pfx.Fire.Bigger(0.7f));
                    break;
                case StatusFx.Haste:
                    G.Fx.Burst(t.Chest, 8, Pfx.Sparks.With(D.C("fff6b0"), D.C("ffd040", 0)));
                    Run(Tw.Pulse(Root, Art.Glow, t.Chest, D.C("ffe070", 0.7f), 60, 240, 0.4f, 880));
                    break;
                case StatusFx.Taunt:
                    Run(Tw.Pop(Root, "¡Aquí!", t.Head, 32, D.C("ff9060"), 1f));
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), S(t.U.Pos), D.C("ff6030"), 80, 460, 0.6f, 60, true, 0, 0.35f));
                    break;
                case StatusFx.Blessing:
                    G.Fx.Burst(t.Chest, 14, Pfx.Leaves);
                    G.Fx.Burst(t.Chest, 8, Pfx.Heal);
                    Run(Tw.Pulse(Root, Art.Glow, t.Chest, D.C("80ff80", 0.8f), 80, 300, 0.6f, 880));
                    Run(Tw.Pop(Root, "+Vida", t.Head, 32, D.C("7dff8a"), 1f));
                    break;
                case StatusFx.Curse:
                    G.Fx.Burst(t.Chest, 14, Pfx.Shadow);
                    Run(Tw.Pulse(Root, Art.Get("fx_circulo"), S(t.U.Pos), D.C("a050ff"), 60, 220, 0.7f, 60, true, -90, 0.35f));
                    Run(Tw.Pop(Root, "-Ataque", t.Head, 32, D.C("c890ff"), 1f));
                    break;
            }
        }

        IEnumerator Meteor(Vector2 at, float delay)
        {
            var warn = Gfx.Spr(Root, Art.Get("fx_circulo"), at.x, at.y, 60, 1, "aviso");
            warn.sharedMaterial = Art.Additive;
            var met = Gfx.Spr(Root, Art.Get("fx_meteoro"), at.x + 500, at.y - 900, 990, 1, "meteoro");
            met.sharedMaterial = Art.Additive;
            float e = 0;
            float size = 1.6f * 95 * 2;
            while (e < delay && warn != null)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / delay);
                warn.transform.localScale = new Vector3(size / 256 * (0.6f + 0.4f * k), size / 256 * 0.4f * (0.6f + 0.4f * k), 1);
                warn.color = D.C("ff4020", 0.3f + 0.4f * Mathf.PingPong(e * 6, 1));
                var mp = Vector2.Lerp(at + new Vector2(500, -900), at, Ease.InCubic(k));
                met.transform.position = D.P(mp);
                met.transform.localScale = Vector3.one * (0.8f + 0.6f * k);
                met.transform.rotation = Quaternion.Euler(0, 0, 0);
                G.Fx.Emit(mp, Vector2.zero, Pfx.Fire.Bigger(1.2f).At(985));
                yield return null;
            }
            if (warn != null) Object.Destroy(warn.gameObject);
            if (met != null) Object.Destroy(met.gameObject);
        }

        void OnImpact(BEvent e)
        {
            var at = S(e.Pos);
            G.Fx.Burst(at + new Vector2(0, -40), 50, Pfx.Fire.Faster(2.5f).Bigger(1.6f));
            G.Fx.Burst(at, 20, Pfx.Smoke.Bigger(1.8f));
            G.Fx.Burst(at, 30, Pfx.Sparks.Bigger(1.3f));
            G.Fx.Burst(at, 16, Pfx.Dust.Bigger(1.4f));
            Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("ffa040"), 80, e.Radius * 95 * 2.6f, 0.5f, 880, true, 0, 0.4f));
            Run(Tw.Pulse(Root, Art.Glow, at + new Vector2(0, -60), D.C("ffe0a0"), 100, 600, 0.35f, 885));
            G.Sfx.Play(Snd.Explosion);
            G.Shake(0.4f, 18);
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
            G.Fx.Burst(p, 14, Pfx.Smoke);
            G.Fx.Burst(p, 10, Pfx.Sparks);
            if (t.U.Def.Faction == Faction.Sombra) G.Fx.Burst(p, 12, Pfx.Shadow);
            Run(Tw.Pulse(Root, Art.Get("i_calavera"), t.Head, Color.white, 50, 110, 0.9f, 1100, false));
            G.Sfx.Play(Snd.Death, 0.7f, 0.05f);
            G.HitStop(0.06f);
            G.Shake(0.15f, 8);
        }

        void OnLeap(BEvent e)
        {
            var v = V(e.Unit);
            if (v == null) return;
            v.LeapFrom = S(e.Pos);
            v.LeapTo = S(e.Pos2);
            v.Prev = v.Cur = v.LeapTo;
            v.LeapT = 0;
            G.Fx.Burst(v.LeapFrom, 18, Pfx.Shadow);
            G.Fx.Burst(v.LeapTo, 18, Pfx.Shadow);
            Run(Tw.Pop(Root, "¡Salto!", v.LeapFrom + new Vector2(0, -200), 30, D.C("d0a0ff"), 0.8f));
            G.Sfx.Play(Snd.Whoosh);
        }

        void OnExplode(BEvent e)
        {
            var at = S(e.Pos);
            if (e.Card == CardId.GolemHielo)
            {
                G.Fx.Ring(at + new Vector2(0, -40), 30, 40, Pfx.Ice.Faster(1.4f));
                G.Fx.Burst(at, 20, Pfx.Snow.Faster(4));
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("90e0ff"), 80, e.Radius * 95 * 2.4f, 0.5f, 880, true, 0, 0.4f));
                G.Flash(D.C("c0f0ff", 0.35f), 0.25f);
                G.Sfx.Play(Snd.Ice);
                G.Sfx.Play(Snd.Stomp);
                G.Shake(0.3f, 14);
            }
            else
            {
                G.Fx.Burst(at + new Vector2(0, -60), 40, Pfx.Fire.Faster(2.2f).Bigger(1.3f));
                G.Fx.Burst(at, 14, Pfx.Smoke.Bigger(1.5f));
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), at, D.C("ff7020"), 60, e.Radius * 95 * 2.4f, 0.45f, 880, true, 0, 0.4f));
                G.Sfx.Play(Snd.Explosion, 0.8f);
                G.Shake(0.3f, 14);
                G.Flash(D.C("ff9040", 0.3f), 0.2f);
            }
        }

        void OnShield(BEvent e)
        {
            var t = V(e.Target);
            if (t == null) return;
            Run(Tw.Pulse(Root, Art.Get("fx_burbuja"), t.Chest, D.C("d0ecff"), 300, 220, 0.4f, 905));
            Run(Tw.Pop(Root, "+" + e.Amount, t.Head + new Vector2(0, 20), 34, D.C("bfe6ff"), 1f));
            G.Fx.Burst(t.Chest, 10, Pfx.Dust);
            G.Sfx.Play(Snd.Shield);
            G.Sfx.Play(Snd.Stomp, 0.5f);
            G.Shake(0.15f, 6);
        }

        void OnFury()
        {
            _fury = true;
            G.Sfx.Play(Snd.Fury);
            G.Flash(D.C("ff3010", 0.35f), 0.4f);
            G.Shake(0.4f, 10);
            Run(Banner.Show(Root, "¡FURIA!", "roja", 320, 0.7f, 84, "El daño aumenta cada segundo"));
        }

        IEnumerator SpellCard(BEvent e)
        {
            var team = (Team)e.Unit;
            float dir = team == Team.Player ? -1 : 1;
            var cv = new CardView(Root, e.Card, Mathf.Max(1, e.Amount), D.W / 2 + dir * 1200, 560, 2000, false);
            cv.Scale(0.62f);
            cv.SetGlow(D.FactionColor(Cards.Get(e.Card).Faction) * new Color(1, 1, 1, 0.7f));
            var from = new Vector2(D.W / 2 + dir * 1200, 560);
            var to = new Vector2(D.W / 2 + dir * 640, 560);
            G.Sfx.Play(Snd.Spell);
            float t = 0;
            while (t < 0.35f && cv.Root != null)
            {
                t += Time.deltaTime;
                cv.Root.position = D.P(Vector2.LerpUnclamped(from, to, Ease.OutBack(t / 0.35f)));
                yield return null;
            }
            var cardPos = Gfx.Pos(cv.Root);
            G.Fx.Burst(cardPos, 20, Pfx.Magic(D.FactionColor(Cards.Get(e.Card).Faction)).Bigger(1.4f));
            switch (e.Card)
            {
                case CardId.Ventisca:
                    G.Flash(D.C("d0f4ff", 0.45f), 0.4f);
                    for (int i = 0; i < 70; i++)
                        G.Fx.Emit(new Vector2(Random.Range(0, D.W), Random.Range(200, 700)), new Vector2(dir * -Random.Range(300, 700), Random.Range(80, 250)), Pfx.Snow.Bigger(1.6f));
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
                sub = loss[1] >= 2 ? "¡Aplastante! El rival pierde 2 vidas" : "El rival pierde 1 vida";
                G.Sfx.Play(Snd.RoundWin);
                foreach (var v in _views.Values) if (v.U.Alive && v.U.Team == Team.Player) v.Cheer = 1.2f;
                for (int i = 0; i < 4; i++)
                    G.Fx.Burst(new Vector2(Random.Range(300, 1600), -20), 25, Pfx.Confetti.With(Fx(i), Fx(i + 3)).Angles(230, 310).Faster(0.5f));
            }
            else if (winner == Team.Enemy)
            {
                title = "RONDA PERDIDA"; color = "roja";
                sub = loss[0] >= 2 ? "Pierdes 2 vidas" : "Pierdes 1 vida";
                G.Sfx.Play(Snd.RoundLose);
                foreach (var v in _views.Values) if (v.U.Alive && v.U.Team == Team.Enemy) v.Cheer = 1.2f;
            }
            else
            {
                title = "EMPATE"; color = "azul";
                sub = "Los dos perdéis 1 vida";
                G.Sfx.Play(Snd.RoundLose, 0.6f);
            }
            if (G.AutoPlay) G.Capture("fin_r" + _m.Round);
            Run(Banner.Show(Root, title, color, 420, 1.6f, 90, sub));
            yield return new WaitForSeconds(0.9f);
            for (int i = 0; i < loss[0]; i++) { Run(_myHearts.Break(G, beforeMe - 1 - i)); yield return new WaitForSeconds(0.25f); }
            for (int i = 0; i < loss[1]; i++) { Run(_rivalHearts.Break(G, beforeRival - 1 - i)); yield return new WaitForSeconds(0.25f); }
            yield return new WaitForSeconds(1.6f);
            if (_m.Over) G.Go(new ResultScreen(_m));
            else G.Go(new DraftScreen(_m));
        }

        static Color Fx(int i) => Pfx.ConfettiColors[i % Pfx.ConfettiColors.Length];
    }
}
