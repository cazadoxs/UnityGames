using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>
    /// Fase de draft en vertical: arriba se reparten las cartas, en medio se explica la que señalas,
    /// abajo está tu mazo de 4 huecos y tus sinergias.
    /// </summary>
    public sealed class DraftScreen : GameScreen
    {
        enum St { Dealing, Choosing, Replacing, Busy, Done }

        const float OfferY = 108, SlotY = 296, InfoY = 196;
        static readonly float[] SlotX = { 37, 101, 165, 229 };

        readonly Session _s;
        readonly Match _m;
        readonly Team _t;
        readonly Rng _aiRng;
        bool _netLost;
        St _st = St.Busy;
        readonly List<CardView> _offer = new List<CardView>();
        readonly CardView[] _slots = new CardView[Loadout.Size];
        Hearts _myHearts, _rivalHearts;
        Txt _hint, _infoName, _infoType, _infoDesc;
        readonly List<SpriteRenderer> _pips = new List<SpriteRenderer>();
        Button _reroll, _fight;
        Transform _syn;
        CardId _pendingId;
        int _hover = -1;
        CardId? _shown;
        float _time, _auto, _ambient;
        Crowd _crowd;

        PlayerState Me => _m.P(_t);
        Team Rival => _t.Other();

        /// <summary>Draft del bando <paramref name="t"/>: en el modo a dos, primero J1 (abajo) y luego J2 (arriba).</summary>
        public DraftScreen(Session s, Team t)
        {
            _s = s;
            _m = s.M;
            _t = t;
            _aiRng = new Rng(_m.Seed * 31 + 7 + _m.Round);
        }

        public override void Enter()
        {
            G.Sfx.Music("draft");
            // en el modo a dos, la ronda ya la empezó J1
            if (!(_s.Mode == Mode.Local && _t == Team.Enemy)) _m.BeginRound();
            if (_s.Mode == Mode.Clasificatoria) DraftAI.DraftAll(_m, Rival, _m.Difficulty, _aiRng, _m.P(Rival).Leader);

            // el draft se hace en la propia arena, con el público mirando
            Gfx.Spr(Root, Art.Get("bg_arena_" + _m.Map), D.W / 2, D.H / 2, 0, 1, "fondo");
            _crowd = new Crowd(Root, 2);

            // barra superior
            // barra partida: quien elige a la izquierda (azul) y el rival a la derecha (rojo)
            bool blueLeft = _t == Team.Player || _s.Mode != Mode.Local;
            Gfx.Rect(Root, 0, 0, D.W / 2, 27, D.C(blueLeft ? "3460c0" : "b03a4a"), 50, false, "barra");
            Gfx.Rect(Root, D.W / 2, 0, D.W / 2, 27, D.C(blueLeft ? "b03a4a" : "3460c0"), 50, false, "barra");
            Gfx.Rect(Root, 0, 27, D.W, 1, D.Ink, 51, false, "borde");
            new Txt(Root, _s.Label(_t), 6, 7, 1, _t == Team.Player || _s.Mode != Mode.Local ? D.Cyan : D.C("ff9a9a"), Align.Left, 55);
            _myHearts = new Hearts(Root, 10, 18, Match.StartLives, 56);
            _myHearts.Set(Me.Lives);
            var rv = _m.P(Rival);
            new Txt(Root, _s.Label(Rival), D.W - 6, 7, 1, D.C("ff9a9a"), Align.Right, 55);
            _rivalHearts = new Hearts(Root, D.W - 10, 18, Match.StartLives, 56, true);
            _rivalHearts.Set(rv.Lives);
            new Txt(Root, "RONDA " + _m.Round, D.W / 2, 8, 1, D.Gold, Align.Center, 55);
            for (int i = 0; i < Match.DrawsPerRound; i++)
                _pips.Add(Gfx.Spr(Root, Art.Get("i_estrella_vacia"), D.W / 2 - 11 + i * 11, 19, 56, 1, "pip"));
            _hint = new Txt(Root, "", D.W / 2, 33, 1, D.White, Align.Center, 60, true, 256);

            // panel de información
            Gfx.Nine(Root, Art.PanelDark, D.W / 2, InfoY, 256, 58, 40, false, "info");
            _infoName = new Txt(Root, "", 14, InfoY - 19, 1, D.Gold, Align.Left, 45);
            _infoType = new Txt(Root, "", D.W - 14, InfoY - 19, 1, D.C("ffe9a0"), Align.Right, 45);
            _infoDesc = new Txt(Root, "", D.W / 2, InfoY + 7, 1, D.White, Align.Center, 45, false, 240);

            // mazo
            new Txt(Root, _s.Mode == Mode.Local ? "MAZO DE " + _s.Label(_t) : "TU MAZO", D.W / 2, 246, 1, D.Gold, Align.Center, 45);
            Gfx.Nine(Root, Art.PanelDark, D.W / 2, SlotY, 262, 88, 38, false, "mazo");
            for (int i = 0; i < Loadout.Size; i++)
            {
                Gfx.Nine(Root, Art.Get("ui_hueco", 3), SlotX[i], SlotY, 58, 76, 40, false, "hueco");
                var s = Me.Loadout.Slots[i];
                if (s != null) _slots[i] = new CardView(Root, s.Id, s.Stars, SlotX[i], SlotY, 100 + i * 30, false);
            }

            _reroll = new Button(Root, "CAMBIAR", 66, 430, 110, 24, "morado", 300);
            _reroll.SetIcon(Art.Get("i_cambiar"));
            _fight = new Button(Root, "¡A LUCHAR!", D.W / 2, 430, 150, 30, "oro", 300, 2) { Hotkey = K.Enter };
            _fight.SetActive(false);
            BuildSynergies();
            UpdateTop();
            Run(RoundIntro());
        }

        IEnumerator RoundIntro()
        {
            yield return new WaitForSeconds(0.15f);
            if (Me.Comeback)
            {
                G.Sfx.Play(Snd.Spell);
                yield return Banner.Show(Root, "¡REMONTADA!", "oro", 108, 0.9f, 2, Me.Rerolls > 0 ? "+1 OPCIÓN Y CAMBIO DE CARTAS" : "+1 OPCIÓN POR ELECCIÓN");
            }
            else
            {
                G.Sfx.Play(Snd.Whoosh);
                yield return Banner.Show(Root, "RONDA " + _m.Round, "azul", 108, 0.6f, 2, "ELIGE 3 CARTAS");
            }
            yield return Deal();
        }

        // ---------------------------------------------------------------- reparto
        float OfferX(int i, int n)
        {
            float gap = n >= 4 ? 64 : 86;
            return D.W / 2 + (i - (n - 1) / 2f) * gap;
        }

        bool BigOffer => Me.Offer.Count < 4;

        IEnumerator Deal()
        {
            _st = St.Dealing;
            ClearOffer();
            var ids = Me.Offer;
            int n = ids.Count;
            for (int i = 0; i < n; i++)
            {
                var cv = new CardView(Root, ids[i], StarsIfPicked(ids[i]), D.W / 2, -80, 600 + i * 40, n < 4);
                cv.SetFace(false);
                _offer.Add(cv);
                // etiqueta encima de la carta: mejora una que ya tienes, es nueva o sustituirá a otra
                bool up = Me.Loadout.IndexOf(ids[i]) >= 0;
                string label = up ? "MEJORA" : Me.Loadout.Full ? "CAMBIO" : "NUEVA";
                int ord = 600 + i * 40 + 30;
                Gfx.Nine(cv.Root, Art.Button(up ? "oro" : Me.Loadout.Full ? "rojo" : "verde"), 0, -cv.H / 2 - 12, Txt.Measure(label) + 10, 13, ord, true, "etiqueta");
                new Txt(cv.Root, label, 0, -cv.H / 2 - 13, 1, Color.white, Align.Center, ord + 1, true, 0, true);
            }
            for (int i = 0; i < n; i++)
            {
                G.Sfx.Play(Snd.Deal, 0.8f, 0);
                Run(Fly(_offer[i], new Vector2(D.W / 2, -70), new Vector2(OfferX(i, n), OfferY), 0.3f, -10));
                yield return new WaitForSeconds(0.08f);
            }
            yield return new WaitForSeconds(0.3f);
            foreach (var cv in _offer)
            {
                Run(cv.Flip(0.22f));
                G.Sfx.Play(Snd.Pick, 0.35f, 0);
                var p = Gfx.Pos(cv.Root);
                var rar = Cards.Get(cv.Id).Rarity;
                if (rar != Rarity.Comun)
                {
                    var c = rar == Rarity.Epica ? D.C("e080ff") : D.C("60b8ff");
                    G.Fx.Burst(p, rar == Rarity.Epica ? 24 : 12, Pfx.Magic(c).At(1300));
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), p, c, 20, 110, 0.45f, 1299));
                    if (rar == Rarity.Epica) G.Sfx.Play(Snd.Sparkle, 0.7f);
                }
                yield return new WaitForSeconds(0.07f);
            }
            yield return new WaitForSeconds(0.2f);
            _st = St.Choosing;
            UpdateTop();
        }

        int StarsIfPicked(CardId id)
        {
            int i = Me.Loadout.IndexOf(id);
            return i >= 0 ? Mathf.Min(Cards.MaxStars, Me.Loadout.Slots[i].Stars + 1) : 1;
        }

        void ClearOffer()
        {
            foreach (var c in _offer) c.Destroy();
            _offer.Clear();
            _hover = -1;
        }

        IEnumerator Fly(CardView cv, Vector2 from, Vector2 to, float time, float arc = -20, float s0 = 1, float s1 = 1)
        {
            float e = 0;
            while (e < time && cv.Root != null)
            {
                e += Time.deltaTime;
                float k = Ease.OutCubic(e / time);
                cv.Root.position = D.P(Vector2.LerpUnclamped(from, to, k) + new Vector2(0, arc * Mathf.Sin(k * Mathf.PI)));
                float s = Mathf.Lerp(s0, s1, k);
                cv.Root.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            if (cv.Root == null) yield break;
            cv.Root.position = D.P(to);
            cv.Root.localScale = new Vector3(s1, s1, 1);
        }

        // ---------------------------------------------------------------- entrada
        public override void Tick(float dt)
        {
            _time += dt;
            _crowd.Tick(dt);
            _ambient -= dt;
            if (_ambient <= 0)
            {
                _ambient = 0.3f;
                G.Fx.Emit(new Vector2(Random.Range(0, D.W), D.H + 4), new Vector2(Random.Range(-2, 2), Random.Range(-14, -6)), Pfx.Firefly.With(D.C("ffd890", 0.8f), D.C("ff9040", 0)).At(3));
            }

            NetTick();
            if (_reroll.Tick(G, dt) && _st == St.Choosing && _m.CanReroll(_t))
            {
                _m.Reroll(_t);
                _s.Net?.SendReroll(_m.Round);
                G.Sfx.Play(Snd.Reroll);
                Run(RerollAnim());
            }
            if (_fight.Tick(G, dt) && _st == St.Done) StartBattle();
            if (_st == St.Done && _s.Mode == Mode.Red && !_fight.Active && _m.DraftDone(Rival)) ShowFight();

            if (_st == St.Choosing) Choosing();
            else if (_st == St.Replacing) Replacing();

            if (_st == St.Choosing)
            {
                for (int i = 0; i < _offer.Count; i++)
                {
                    var cv = _offer[i];
                    float lift = i == _hover ? -6 : Mathf.Round(Mathf.Sin(_time * 2.5f + i * 1.3f));
                    cv.Root.position = D.P(OfferX(i, _offer.Count), OfferY + lift);
                    var rar = Cards.Get(cv.Id).Rarity;
                    var gc = rar == Rarity.Epica ? D.C("c060ff") : rar == Rarity.Rara ? D.C("4aa0ff") : D.C("fff0c0");
                    gc.a = i == _hover ? 0.8f : rar == Rarity.Comun ? 0 : 0.3f + 0.1f * Mathf.Sin(_time * 3 + i);
                    cv.SetGlow(gc);
                }
            }

            if (G.AutoPlay) AutoTick(dt);
        }

        void ShowInfo(CardId id)
        {
            if (_shown == id) return;
            _shown = id;
            var d = Cards.Get(id);
            _infoName.Set(d.Name);
            _infoName.SetColor(D.FactionColor(d.Faction));
            string type = d.IsSpell ? (d.Ability == "Arma" ? "ARMA" : "HECHIZO") : Cards.RoleName(d.Role) + (d.Count > 1 ? " x" + d.Count : "");
            _infoType.Set(type + " - " + Cards.RarityName(d.Rarity));
            string desc = d.IsSpell ? d.AbilityDesc : (d.ManaMax > 0 ? d.Ability + ": " + d.AbilityDesc : "");
            if (!string.IsNullOrEmpty(d.Passive)) desc = (desc.Length > 0 ? desc + " " : "") + d.Passive;
            _infoDesc.Set(desc);
        }

        void Choosing()
        {
            var m = G.Mouse;
            int hv = -1;
            for (int i = _offer.Count - 1; i >= 0; i--)
                if (_offer[i].Contains(m)) { hv = i; break; }
            if (InputX.Touch)
            {
                // en el móvil: un toque señala la carta (y la explica), otro toque la elige
                if (G.Click)
                {
                    if (hv >= 0 && hv == _hover) { G.ConsumeClick(); Choose(hv, -1); return; }
                    if (hv >= 0) { G.ConsumeClick(); _hover = hv; G.Sfx.Play(Snd.Hover, 0.8f); }
                    else
                    {
                        _hover = -1;
                        for (int i = 0; i < Loadout.Size; i++)
                            if (_slots[i] != null && _slots[i].Contains(m)) ShowInfo(_slots[i].Id);
                    }
                }
                if (_hover >= 0)
                {
                    var tid = _offer[_hover].Id;
                    ShowInfo(tid);
                    int th = Me.Loadout.IndexOf(tid);
                    string what = th >= 0 ? $"MEJORA A {Me.Loadout.Slots[th].Stars + 1} ESTRELLAS" : Me.Loadout.Full ? "SUSTITUIRÁ A UNA DE TU MAZO" : "CARTA NUEVA";
                    Hint(what + ". TOCA OTRA VEZ PARA ELEGIRLA", th >= 0 ? D.Gold : Me.Loadout.Full ? D.C("ff9a9a") : D.C("a0ffb0"));
                }
                else UpdateTop();
                return;
            }
            if (hv != _hover && hv >= 0) G.Sfx.Play(Snd.Hover, 0.6f);
            _hover = hv;
            if (hv >= 0)
            {
                var id = _offer[hv].Id;
                ShowInfo(id);
                int have = Me.Loadout.IndexOf(id);
                if (have >= 0) Hint($"MEJORAR A {Me.Loadout.Slots[have].Stars + 1} ESTRELLAS", D.Gold);
                else if (Me.Loadout.Full) Hint("SUSTITUIRÁ A UNA CARTA DE TU MAZO", D.C("ff9a9a"));
                else Hint("NUEVA CARTA PARA TU MAZO", D.C("a0ffb0"));
                if (G.Click)
                {
                    G.ConsumeClick();
                    Choose(hv, -1);
                }
            }
            else
            {
                UpdateTop();
                // en el mazo también se puede consultar
                for (int i = 0; i < Loadout.Size; i++)
                    if (_slots[i] != null && _slots[i].Contains(m)) ShowInfo(_slots[i].Id);
            }
        }

        void Hint(string s, Color c)
        {
            if (_hint.Text != s.ToUpperInvariant()) _hint.Set(s);
            _hint.SetColor(c);
        }

        void Choose(int index, int replaceSlot)
        {
            var id = _offer[index].Id;
            if (replaceSlot < 0 && _m.NeedsReplace(_t, id))
            {
                _pendingId = id;
                _st = St.Replacing;
                Hint(InputX.Touch ? "¿CUÁL SUSTITUYES? (TOCA FUERA PARA CANCELAR)" : "¿CUÁL SUSTITUYES? (CLIC DCHO: CANCELAR)", D.C("ffb0b0"));
                G.Sfx.Play(Snd.Click);
                return;
            }
            var outcome = _m.Pick(_t, id, replaceSlot, out int slot);
            if (outcome == PickOutcome.Invalid) { G.Sfx.Play(Snd.Error); return; }
            _s.Net?.SendPick(_m.Round, id, replaceSlot);
            _st = St.Busy;
            Run(PickAnim(index, slot, outcome));
        }

        void Replacing()
        {
            var m = G.Mouse;
            int over = -1;
            for (int i = 0; i < Loadout.Size; i++)
            {
                var cv = _slots[i];
                if (cv == null) continue;
                bool h = cv.Contains(m);
                if (h) { over = i; ShowInfo(cv.Id); }
                cv.Root.position = D.P(SlotX[i] + ((int)(_time * 20 + i) % 2 == 0 && h ? 1 : 0), SlotY + (h ? -3 : 0));
                cv.SetGlow(D.C("ff4040", h ? 0.9f : 0.35f));
            }
            for (int i = 0; i < _offer.Count; i++)
                _offer[i].SetGlow(_offer[i].Id == _pendingId ? D.C("ffd040", 0.8f) : Color.clear);

            if (G.RightClick || InputX.Down(K.Esc) || (G.Click && over < 0))
            {
                EndReplace();
                _st = St.Choosing;
                UpdateTop();
                return;
            }
            if (over >= 0 && G.Click)
            {
                G.ConsumeClick();
                EndReplace();
                int idx = _offer.FindIndex(c => c.Id == _pendingId);
                if (idx >= 0) Choose(idx, over);
            }
        }

        void EndReplace()
        {
            for (int i = 0; i < Loadout.Size; i++)
            {
                if (_slots[i] == null) continue;
                _slots[i].Root.position = D.P(SlotX[i], SlotY);
                _slots[i].SetGlow(Color.clear);
            }
        }

        IEnumerator RerollAnim()
        {
            _st = St.Busy;
            foreach (var cv in _offer)
            {
                var p = Gfx.Pos(cv.Root);
                G.Fx.Burst(p, 10, Pfx.Smoke.At(1300));
                Run(Fly(cv, p, new Vector2(p.x, -80), 0.25f, 0));
            }
            yield return new WaitForSeconds(0.28f);
            yield return Deal();
        }

        // ---------------------------------------------------------------- elección
        IEnumerator PickAnim(int index, int slot, PickOutcome outcome)
        {
            _crowd.Cheer(0.8f);
            var chosen = _offer[index];
            _offer.RemoveAt(index);
            foreach (var cv in _offer)
            {
                var p = Gfx.Pos(cv.Root);
                Run(Fly(cv, p, new Vector2(p.x + (p.x < D.W / 2 ? -200 : 200), p.y - 40), 0.3f, 0));
            }
            var others = new List<CardView>(_offer);
            _offer.Clear();
            _hover = -1;

            var from = Gfx.Pos(chosen.Root);
            var to = new Vector2(SlotX[slot], SlotY);
            chosen.SetGlow(D.C("ffe080", 0.8f));
            G.Sfx.Play(outcome == PickOutcome.Upgraded ? Snd.Whoosh : Snd.Pick);
            G.Fx.Burst(from, 16, Pfx.Magic(D.Gold).At(1300));
            SetOrder(chosen, 1500);
            yield return Fly(chosen, from, to, 0.38f, -30, 1, chosen.W > 60 ? 58f / 76f : 1);
            foreach (var o in others) o.Destroy();

            if (outcome == PickOutcome.Upgraded)
            {
                chosen.Destroy();
                var cv = _slots[slot];
                int stars = Me.Loadout.Slots[slot].Stars;
                G.Sfx.Play(Snd.Upgrade);
                G.Flash(D.C("fff0a0", 0.35f), 0.2f);
                G.Shake(0.15f, 2);
                cv.SetStars(stars);
                var sp = cv.StarPos(stars - 1);
                G.Fx.Burst(sp, 24, Pfx.Sparks.With(Color.white, D.C("ffc020")).At(1400));
                G.Fx.Burst(to, 20, Pfx.Magic(D.Gold).At(1400));
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), to, D.C("ffd040"), 20, 100, 0.5f, 1399));
                Run(Tw.Pop(Root, stars == Cards.MaxStars ? "¡MÁXIMO!" : stars + " ESTRELLAS", new Vector2(to.x, to.y - 48), 1, D.Gold, 1.1f));
                for (int k = 0; k < 3; k++)
                {
                    cv.Root.position = D.P(to.x, to.y - 4);
                    yield return new WaitForSeconds(0.05f);
                    cv.Root.position = D.P(to);
                    yield return new WaitForSeconds(0.05f);
                }
            }
            else
            {
                if (outcome == PickOutcome.Replaced && _slots[slot] != null)
                {
                    var old = _slots[slot];
                    G.Sfx.Play(Snd.Replace);
                    G.Fx.Burst(to, 20, Pfx.Smoke.At(1300));
                    Run(Fly(old, to, new Vector2(to.x, to.y + 160), 0.3f, 10));
                    Run(DestroyLater(old, 0.35f));
                }
                chosen.Destroy();
                var s = Me.Loadout.Slots[slot];
                _slots[slot] = new CardView(Root, s.Id, s.Stars, to.x, to.y, 100 + slot * 30, false);
                G.Sfx.Play(Snd.Drop);
                G.Fx.Burst(to + new Vector2(0, 30), 10, Pfx.Dust.At(1300));
                Run(Tw.Pulse(Root, Art.Glow, to, D.FactionColor(Cards.Get(s.Id).Faction), 30, 110, 0.4f, 99));
            }

            BuildSynergies();
            UpdateTop();
            yield return new WaitForSeconds(0.15f);
            if (_m.DraftDone(_t)) yield return Finish();
            else yield return Deal();
        }

        IEnumerator DestroyLater(CardView cv, float t)
        {
            yield return new WaitForSeconds(t);
            cv.Destroy();
        }

        static void SetOrder(CardView cv, int baseOrder)
        {
            var srs = cv.Root.GetComponentsInChildren<SpriteRenderer>(true);
            int min = int.MaxValue;
            foreach (var s in srs) min = Mathf.Min(min, s.sortingOrder);
            foreach (var s in srs) s.sortingOrder = s.sortingOrder - min + baseOrder;
        }

        IEnumerator Finish()
        {
            _st = St.Done;
            UpdateTop();
            G.Sfx.Play(Snd.RoundWin, 0.7f);
            G.Fx.Burst(new Vector2(D.W / 2, OfferY), 24, Pfx.Magic(D.Gold).At(1300));
            if (_s.Mode == Mode.Red && !_m.DraftDone(Rival))
            {
                Hint("¡MAZO LISTO! ESPERANDO A QUE EL RIVAL ELIJA...", D.C("ffd080"));
                yield break;
            }
            ShowFight();
            yield return null;
        }

        void ShowFight()
        {
            bool handoff = _s.Mode == Mode.Local && _t == Team.Player;
            Hint(handoff ? "¡MAZO LISTO! AHORA ELIGE J2" : _s.Mode == Mode.Local ? "¡MAZOS LISTOS!" : "¡MAZO LISTO! TU RIVAL TAMBIÉN HA ELEGIDO", D.C("a0ffb0"));
            _fight.SetText(handoff ? "TURNO DE J2" : "¡A LUCHAR!");
            _fight.SetActive(true);
            _fight.SetPos(D.W / 2, OfferY);
            if (_s.Mode == Mode.Red) G.Sfx.Play(Snd.Spell);
        }

        void StartBattle()
        {
            if (Me.Loadout.Filled == 0) return;
            _st = St.Busy;
            if (_s.Mode == Mode.Local && _t == Team.Player) G.Go(new HandoffScreen(_s));
            else G.Go(new BattleScreen(_s));
        }

        /// <summary>En red: aplica lo que elige el rival y vigila la conexión.</summary>
        void NetTick()
        {
            var net = _s.Net;
            if (net == null || _netLost) return;
            net.Poll();
            net.ApplyRemoteDraft(_m);
            if (net.Closed)
            {
                _netLost = true;
                _st = St.Busy;
                Run(Banner.Show(Root, "SIN CONEXIÓN", "rojo", 224, 2.5f, 2, (net.Error ?? "EL RIVAL SE HA IDO").ToUpperInvariant()));
                Run(Leave());
            }
        }

        IEnumerator Leave()
        {
            yield return new WaitForSeconds(3f);
            _s.Net?.Dispose();
            G.Go(new TitleScreen());
        }

        // ---------------------------------------------------------------- interfaz
        void UpdateTop()
        {
            for (int i = 0; i < _pips.Count; i++)
                _pips[i].sprite = Art.Get(i < Me.Picks ? "i_estrella" : "i_estrella_vacia");
            _reroll.SetActive(Me.Rerolls > 0 && _st != St.Done);
            _reroll.Enabled = _m.CanReroll(_t) && _st == St.Choosing;
            _reroll.SetText($"CAMBIAR ({Me.Rerolls})");
            if (_st != St.Done && _st != St.Replacing)
                Hint($"ELECCIÓN {Mathf.Min(Me.Picks + 1, Match.DrawsPerRound)} DE {Match.DrawsPerRound}: " + (InputX.Touch ? "TOCA UNA CARTA" : "ELIGE UNA CARTA"), D.White);
        }

        void BuildSynergies()
        {
            if (_syn != null) Object.Destroy(_syn.gameObject);
            _syn = Gfx.Group(Root, "sinergias", 0, 0);
            new Txt(_syn, "SINERGIAS", D.W / 2, 352, 1, D.Gold, Align.Center, 45);
            int i = 0;
            foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
            {
                int n = Me.Loadout.FactionCount(f);
                int lv = Cards.SynergyLevel(n);
                float x = 37 + i * 64;
                Gfx.Nine(_syn, lv > 0 ? Art.Panel : Art.PanelDark, x, 382, 60, 40, 40);
                var em = Gfx.Spr(_syn, Art.Emblem(f), x - 18, 374, 44);
                var c = lv > 0 ? D.FactionColor(f) : D.Grey;
                if (lv == 0) em.color = new Color(0.6f, 0.6f, 0.7f, 0.7f);
                new Txt(_syn, n + "/4", x + 10, 374, 1, c, Align.Center, 45);
                string bonus = lv == 0 ? "2: BONUS" : f == Faction.Llama ? (lv == 1 ? "+15% ATQ" : "+35% ATQ") : f == Faction.Raiz ? (lv == 1 ? "+20% VIDA" : "+45% VIDA")
                    : f == Faction.Escarcha ? (lv == 1 ? "FRENA 20%" : "FRENA 40%") : (lv == 1 ? "ROBO 15%" : "ROBO 35%");
                new Txt(_syn, bonus, x, 391, 1, lv > 0 ? D.White : D.Grey, Align.Center, 45);
                if (lv > 0)
                {
                    var g = Gfx.Sized(_syn, Art.Glow, x - 18, 374, 28, 28, 43);
                    g.sharedMaterial = Art.Additive;
                    g.color = new Color(c.r, c.g, c.b, 0.6f);
                }
                i++;
            }
        }

        // ---------------------------------------------------------------- prueba automática
        void AutoTick(float dt)
        {
            _auto += dt;
            if (_st == St.Choosing && _auto > 0.5f)
            {
                _auto = 0;
                if (Me.Picks == 0 && _m.Round == 1) G.Capture("draft");
                var id = DraftAI.Choose(_m, _t, Difficulty.Normal, _aiRng, out int rep);
                int idx = _offer.FindIndex(c => c.Id == id);
                if (rep < 0 && _m.NeedsReplace(_t, id)) rep = 0;
                if (idx >= 0) Choose(idx, rep);
            }
            else if (_st == St.Done && _auto > 0.8f && !G.Transitioning)
            {
                _auto = 0;
                G.Capture("mazo");
                StartBattle();
            }
        }
    }

    /// <summary>Modo a dos: pantalla intermedia para que J1 no vea lo que elige J2 (y al revés).</summary>
    public sealed class HandoffScreen : GameScreen
    {
        readonly Session _s;
        Button _ok;
        float _time;

        public HandoffScreen(Session s) { _s = s; }

        public override void Enter()
        {
            Gfx.Spr(Root, Art.Get("bg_taberna"), D.W / 2, D.H / 2, 0, 1, "fondo");
            Gfx.Rect(Root, 0, 0, D.W, D.H, new Color(0.04f, 0.02f, 0.08f, 0.75f), 1);
            new Txt(Root, "TURNO DE J2", D.W / 2, 150, 3, D.C("ff9a9a"), Align.Center, 20, false, 0, true, D.C("2a0808"));
            new Txt(Root, "PASA EL ORDENADOR A J2. J1, ¡NO MIRES!", D.W / 2, 200, 1, D.White, Align.Center, 20, false, 240, true);
            var ld = _s.M.P(Team.Enemy).Leader;
            if (ld.HasValue) Gfx.Spr(Root, Art.Get("l_" + ld.Value), D.W / 2, 260, 20, 2, "lider");
            new Txt(Root, InputX.Touch ? "EN COMBATE, J2 USA SU PODER TOCANDO SU RETRATO (ARRIBA)" : "EN COMBATE, J2 USA SU PODER CON LA TECLA P O TOCANDO SU RETRATO", D.W / 2, 310, 1, D.Gold, Align.Center, 20, false, 240, true);
            _ok = new Button(Root, "ESTOY LISTO", D.W / 2, 370, 150, 30, "rojo", 300, 1) { Hotkey = K.Enter };
            G.Sfx.Play(Snd.Whoosh);
        }

        public override void Tick(float dt)
        {
            _time += dt;
            if (_ok.Tick(G, dt)) G.Go(new DraftScreen(_s, Team.Enemy));
        }
    }
}
