using System.Collections;
using System.Collections.Generic;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
{
    /// <summary>
    /// Fase de draft: tres veces por ronda se reparten cartas boca abajo, se voltean y eliges una.
    /// Si ya la tenías, sube de estrella; si el mazo está lleno, eliges a quién sustituir.
    /// </summary>
    public sealed class DraftScreen : GameScreen
    {
        enum St { Dealing, Choosing, Replacing, Busy, Done }

        const float OfferY = 445, OfferScale = 0.95f, SlotY = 890, SlotScale = 0.6f;
        static readonly float[] SlotX = { 560, 770, 980, 1190 };

        readonly Match _m;
        readonly Rng _aiRng;
        St _st = St.Busy;
        readonly List<CardView> _offer = new List<CardView>();
        readonly CardView[] _slots = new CardView[Loadout.Size];
        readonly SpriteRenderer[] _slotBg = new SpriteRenderer[Loadout.Size];
        Hearts _myHearts, _rivalHearts;
        Txt _round, _hint;
        bool _tagOn;
        readonly List<SpriteRenderer> _pips = new List<SpriteRenderer>();
        Button _reroll, _fight;
        Transform _syn;
        CardId _pendingId;
        int _hover = -1;
        float _time, _auto, _ambient;

        PlayerState Me => _m.P(Team.Player);

        public DraftScreen(Match m)
        {
            _m = m;
            _aiRng = new Rng(m.Seed * 31 + 7);
        }

        public override void Enter()
        {
            G.Sfx.Music("draft");
            _m.BeginRound();
            // el rival elige en secreto
            DraftAI.DraftAll(_m, Team.Enemy, _m.Difficulty, _aiRng);

            Gfx.Spr(Root, Art.Get("bg_draft"), D.W / 2, D.H / 2, 0, 1, "fondo");
            var v = Gfx.Sized(Root, Art.Get("ui_vineta"), D.W / 2, D.H / 2, D.W, D.H, 2, false, "vineta");
            v.color = new Color(1, 1, 1, 0.7f);

            // barra superior
            var top = Gfx.Nine(Root, Art.Panel, D.W / 2, 58, D.W + 60, 130, 50, false, "barra");
            top.color = new Color(1, 1, 1, 0.95f);
            new Txt(Root, "Tú", 50, 44, 36, D.Cyan, Align.Left, 55);
            _myHearts = new Hearts(Root, 70, 92, Match.StartLives, 50, 56);
            _myHearts.Set(Me.Lives);
            var rv = _m.P(Team.Enemy);
            new Txt(Root, rv.Name, D.W - 50, 44, 36, D.C("ff8a8a"), Align.Right, 55);
            _rivalHearts = new Hearts(Root, D.W - 70, 92, Match.StartLives, 50, 56, true);
            _rivalHearts.Set(rv.Lives);
            _round = new Txt(Root, "RONDA " + _m.Round, D.W / 2, 42, 52, D.Gold, Align.Center, 55);
            for (int i = 0; i < Match.DrawsPerRound; i++)
                _pips.Add(Gfx.Sized(Root, Art.Get("i_estrella_vacia"), D.W / 2 - 50 + i * 50, 92, 40, 40, 56, false, "pip"));
            _hint = new Txt(Root, "", D.W / 2, 166, 32, D.White, Align.Center, 60);

            // mazo
            var deck = Gfx.Nine(Root, Art.PanelLight, 875, SlotY - 22, 920, 356, 40, false, "mazo");
            deck.color = new Color(1, 1, 1, 0.9f);
            new Txt(Root, "TU MAZO", 875, 714, 26, D.Gold, Align.Center, 45);
            for (int i = 0; i < Loadout.Size; i++)
            {
                _slotBg[i] = Gfx.Spr(Root, Art.Get("c_hueco"), SlotX[i], SlotY, 41, SlotScale, "hueco");
                var s = Me.Loadout.Slots[i];
                if (s != null) _slots[i] = new CardView(Root, s.Id, s.Stars, SlotX[i], SlotY, 100 + i * 30, false);
                _slots[i]?.Scale(SlotScale);
            }

            _reroll = new Button(Root, "Cambiar", 200, SlotY, 260, 100, "morado", 300, 34);
            _reroll.SetIcon(Art.Get("i_cambiar"), 50);
            _fight = new Button(Root, "¡A COMBATIR!", D.W / 2, OfferY, 520, 140, "oro", 300, 56) { Hotkey = K.Enter };
            _fight.SetActive(false);
            BuildSynergies();
            UpdateTop();
            Run(RoundIntro());
        }

        IEnumerator RoundIntro()
        {
            yield return new WaitForSeconds(0.2f);
            if (Me.Comeback)
            {
                G.Sfx.Play(Snd.Spell);
                yield return Banner.Show(Root, "¡REMONTADA!", "oro", 420, 0.9f, 76, "+1 opción por elección" + (Me.Rerolls > 0 ? " y cambio de cartas" : ""));
            }
            else
            {
                G.Sfx.Play(Snd.Whoosh);
                yield return Banner.Show(Root, "RONDA " + _m.Round, "azul", 420, 0.6f, 80, "Elige 3 cartas");
            }
            yield return Deal();
        }

        // ---------------------------------------------------------------- reparto
        IEnumerator Deal()
        {
            _st = St.Dealing;
            ClearOffer();
            var ids = Me.Offer;
            int n = ids.Count;
            float gap = n >= 4 ? 320 : 360;
            float scale = n >= 4 ? 0.86f : OfferScale;
            for (int i = 0; i < n; i++)
            {
                var cv = new CardView(Root, ids[i], StarsIfPicked(ids[i]), D.W / 2, -300, 600 + i * 40);
                cv.SetFace(false);
                cv.Scale(scale);
                _offer.Add(cv);
            }
            for (int i = 0; i < n; i++)
            {
                var cv = _offer[i];
                var to = new Vector2(D.W / 2 + (i - (n - 1) / 2f) * gap, OfferY);
                G.Sfx.Play(Snd.Deal, 0.8f, 0);
                Run(Fly(cv, new Vector2(D.W / 2, -260), to, scale, scale, 0.38f, -60, Random.Range(-14f, 14f)));
                yield return new WaitForSeconds(0.09f);
            }
            yield return new WaitForSeconds(0.35f);
            for (int i = 0; i < n; i++)
            {
                var cv = _offer[i];
                Run(cv.Flip(0.28f, scale));
                G.Sfx.Play(Snd.Pick, 0.35f, 0);
                var p = Gfx.Pos(cv.Root);
                var rar = Cards.Get(cv.Id).Rarity;
                if (rar != Rarity.Comun)
                {
                    var c = rar == Rarity.Epica ? D.C("d070ff") : D.C("50b0ff");
                    G.Fx.Burst(p, rar == Rarity.Epica ? 26 : 14, Pfx.Magic(c).Bigger(1.3f).At(1300));
                    Run(Tw.Pulse(Root, Art.Get("fx_anillo"), p, c, 100, 520, 0.5f, 1299));
                    if (rar == Rarity.Epica) G.Sfx.Play(Snd.Sparkle, 0.7f);
                }
                yield return new WaitForSeconds(0.08f);
            }
            yield return new WaitForSeconds(0.25f);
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

        /// <summary>Vuelo con arco, cambio de escala y algo de giro.</summary>
        IEnumerator Fly(CardView cv, Vector2 from, Vector2 to, float s0, float s1, float time, float arc = -80, float spin = 0)
        {
            float e = 0;
            while (e < time && cv.Root != null)
            {
                e += Time.deltaTime;
                float k = Ease.OutCubic(e / time);
                var p = Vector2.LerpUnclamped(from, to, k) + new Vector2(0, arc * Mathf.Sin(k * Mathf.PI));
                cv.Root.position = D.P(p);
                float s = Mathf.Lerp(s0, s1, k);
                cv.Root.localScale = new Vector3(s, s, 1);
                cv.Root.rotation = Quaternion.Euler(0, 0, spin * (1 - k));
                yield return null;
            }
            if (cv.Root == null) yield break;
            cv.Root.position = D.P(to);
            cv.Root.localScale = new Vector3(s1, s1, 1);
            cv.Root.rotation = Quaternion.identity;
        }

        // ---------------------------------------------------------------- entrada
        public override void Tick(float dt)
        {
            _time += dt;
            _ambient -= dt;
            if (_ambient <= 0)
            {
                _ambient = 0.25f;
                G.Fx.Emit(new Vector2(Random.Range(0, D.W), D.H + 10), new Vector2(Random.Range(-10, 10), Random.Range(-60, -20)), Pfx.Firefly.With(D.C("e0c0ff", 0.7f), D.C("8060ff", 0)).At(3));
            }

            if (_reroll.Tick(G, dt) && _st == St.Choosing && _m.CanReroll(Team.Player))
            {
                _m.Reroll(Team.Player);
                G.Sfx.Play(Snd.Reroll);
                Run(RerollAnim());
            }
            if (_fight.Tick(G, dt) && _st == St.Done) StartBattle();

            if (_st == St.Choosing) Choosing(dt);
            else if (_st == St.Replacing) Replacing(dt);
            else HideTag();

            // animación suave de reposo de las cartas ofrecidas
            if (_st == St.Choosing)
            {
                float scale = _offer.Count >= 4 ? 0.86f : OfferScale;
                for (int i = 0; i < _offer.Count; i++)
                {
                    var cv = _offer[i];
                    float gap = _offer.Count >= 4 ? 320 : 360;
                    float tx = D.W / 2 + (i - (_offer.Count - 1) / 2f) * gap;
                    float lift = i == _hover ? -36 : Mathf.Sin(_time * 2 + i) * 6;
                    var cur = Gfx.Pos(cv.Root);
                    var target = new Vector2(tx, OfferY + lift);
                    cv.Root.position = D.P(Vector2.Lerp(cur, target, 1 - Mathf.Exp(-dt * 14)));
                    float ts = i == _hover ? scale * 1.07f : scale;
                    float s = Mathf.Lerp(cv.Root.localScale.x, ts, 1 - Mathf.Exp(-dt * 14));
                    cv.Root.localScale = new Vector3(s, s, 1);
                    var rar = Cards.Get(cv.Id).Rarity;
                    var gc = rar == Rarity.Epica ? D.C("c060ff") : rar == Rarity.Rara ? D.C("4aa0ff") : D.C("fff0c0");
                    gc.a = (i == _hover ? 0.75f : rar == Rarity.Comun ? 0 : 0.28f + 0.1f * Mathf.Sin(_time * 3 + i));
                    cv.SetGlow(gc);
                }
            }

            if (G.AutoPlay) AutoTick(dt);
        }

        void Choosing(float dt)
        {
            var m = G.Mouse;
            int hv = -1;
            for (int i = _offer.Count - 1; i >= 0; i--)
                if (_offer[i].Contains(m)) { hv = i; break; }
            if (hv != _hover && hv >= 0) G.Sfx.Play(Snd.Hover, 0.6f);
            _hover = hv;

            if (hv >= 0)
            {
                var id = _offer[hv].Id;
                var p = Gfx.Pos(_offer[hv].Root);
                var name = Cards.Get(id).Name;
                int have = Me.Loadout.IndexOf(id);
                if (have >= 0) ShowTag($"Mejorar: {name} pasa a {Me.Loadout.Slots[have].Stars + 1} estrellas", D.Gold);
                else if (Me.Loadout.Full) ShowTag($"Sustituir: {name} ocupará el hueco de otra carta", D.C("ff9a9a"));
                else ShowTag($"Nueva: {name} entra en tu mazo", D.C("a0ffb0"));
            }
            else HideTag();

            if (hv >= 0 && G.Click)
            {
                G.ConsumeClick();
                Choose(hv, -1);
            }
        }

        /// <summary>Al pasar por encima de una carta, la línea de ayuda explica qué pasará al cogerla.</summary>
        void ShowTag(string s, Color c)
        {
            _tagOn = true;
            if (_hint.Text != s) _hint.Set(s);
            _hint.SetColor(c);
        }

        void HideTag()
        {
            if (!_tagOn) return;
            _tagOn = false;
            UpdateTop();
        }

        void Choose(int index, int replaceSlot)
        {
            var id = _offer[index].Id;
            if (replaceSlot < 0 && _m.NeedsReplace(Team.Player, id))
            {
                _pendingId = id;
                _st = St.Replacing;
                _hint.Set("Elige qué carta de tu mazo sustituir (clic derecho para cancelar)");
                _hint.SetColor(D.C("ffb0b0"));
                G.Sfx.Play(Snd.Click);
                return;
            }
            var outcome = _m.Pick(Team.Player, id, replaceSlot, out int slot);
            if (outcome == PickOutcome.Invalid) { G.Sfx.Play(Snd.Error); return; }
            _st = St.Busy;
            HideTag();
            Run(PickAnim(index, slot, outcome));
        }

        void Replacing(float dt)
        {
            HideTag();
            var m = G.Mouse;
            int over = -1;
            for (int i = 0; i < Loadout.Size; i++)
            {
                var cv = _slots[i];
                if (cv == null) continue;
                bool h = cv.Contains(m);
                if (h) over = i;
                float wob = Mathf.Sin(_time * 18 + i) * (h ? 4 : 1.5f);
                cv.Root.rotation = Quaternion.Euler(0, 0, wob);
                cv.SetGlow(D.C("ff4040", h ? 0.8f : 0.3f));
            }
            // la carta elegida queda resaltada
            for (int i = 0; i < _offer.Count; i++)
                _offer[i].SetGlow(_offer[i].Id == _pendingId ? D.C("ffd040", 0.8f) : Color.clear);

            if (G.RightClick || InputX.Down(K.Esc))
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
            foreach (var cv in _slots)
            {
                if (cv == null) continue;
                cv.Root.rotation = Quaternion.identity;
                cv.SetGlow(Color.clear);
            }
        }

        IEnumerator RerollAnim()
        {
            _st = St.Busy;
            foreach (var cv in _offer)
            {
                var p = Gfx.Pos(cv.Root);
                G.Fx.Burst(p, 10, Pfx.Smoke.At(1300));
                Run(Fly(cv, p, new Vector2(p.x, -300), cv.Root.localScale.x, cv.Root.localScale.x * 0.8f, 0.3f, 0, Random.Range(-30, 30)));
            }
            yield return new WaitForSeconds(0.32f);
            yield return Deal();
        }

        // ---------------------------------------------------------------- elección
        IEnumerator PickAnim(int index, int slot, PickOutcome outcome)
        {
            var chosen = _offer[index];
            _offer.RemoveAt(index);
            // las demás se van
            foreach (var cv in _offer)
            {
                var p = Gfx.Pos(cv.Root);
                Run(Fly(cv, p, new Vector2(p.x + (p.x < D.W / 2 ? -500 : 500), p.y - 200), cv.Root.localScale.x, 0.5f, 0.35f, 0, Random.Range(-40, 40)));
            }
            var others = new List<CardView>(_offer);
            _offer.Clear();
            _hover = -1;

            var from = Gfx.Pos(chosen.Root);
            var to = new Vector2(SlotX[slot], SlotY);
            chosen.SetGlow(D.C("ffe080", 0.8f));
            G.Sfx.Play(outcome == PickOutcome.Upgraded ? Snd.Whoosh : Snd.Pick);
            G.Fx.Burst(from, 16, Pfx.Magic(D.Gold).At(1300));
            // pequeño salto antes de volar
            yield return Tw.Scale(chosen.Root, chosen.Root.localScale.x, chosen.Root.localScale.x * 1.12f, 0.12f, Ease.OutCubic);
            SetOrder(chosen, 1500);
            yield return Fly(chosen, from, to, chosen.Root.localScale.x, SlotScale, 0.42f, -120, 0);
            foreach (var o in others) o.Destroy();

            if (outcome == PickOutcome.Upgraded)
            {
                chosen.Destroy();
                var cv = _slots[slot];
                int stars = Me.Loadout.Slots[slot].Stars;
                G.Sfx.Play(Snd.Upgrade);
                G.Flash(D.C("fff0a0", 0.35f), 0.25f);
                G.Shake(0.15f, 6);
                cv.SetStars(stars);
                var sp = cv.StarPos(stars - 1);
                G.Fx.Burst(sp, 30, Pfx.Sparks.With(Color.white, D.C("ffc020", 0)).At(1400));
                G.Fx.Burst(to, 24, Pfx.Magic(D.Gold).Bigger(1.6f).At(1400));
                Run(Tw.Pulse(Root, Art.Get("fx_anillo"), to, D.C("ffd040"), 80, 460, 0.55f, 1399));
                Run(Tw.Pulse(Root, Art.Get("i_estrella"), sp, Color.white, 40, 160, 0.5f, 1401, true, 200));
                Run(Tw.Pop(Root, stars == Cards.MaxStars ? "¡MÁXIMO!" : stars + " ESTRELLAS", new Vector2(to.x, to.y - 170), 60, D.Gold, 1.1f));
                yield return Tw.Scale(cv.Root, SlotScale * 1.35f, SlotScale, 0.45f, Ease.OutElastic);
            }
            else
            {
                if (outcome == PickOutcome.Replaced && _slots[slot] != null)
                {
                    var old = _slots[slot];
                    G.Sfx.Play(Snd.Replace);
                    G.Fx.Burst(to, 22, Pfx.Smoke.Bigger(1.4f).At(1300));
                    Run(Fly(old, to, new Vector2(to.x, to.y + 400), SlotScale, SlotScale * 0.7f, 0.35f, 60, 30));
                    Run(DestroyLater(old, 0.4f));
                }
                chosen.Destroy();
                var s = Me.Loadout.Slots[slot];
                var nv = new CardView(Root, s.Id, s.Stars, to.x, to.y, 100 + slot * 30, false);
                _slots[slot] = nv;
                G.Sfx.Play(Snd.Drop);
                G.Fx.Burst(to, 12, Pfx.Dust.At(1300));
                Run(Tw.Pulse(Root, Art.Glow, to, D.FactionColor(Cards.Get(s.Id).Faction), 100, 420, 0.4f, 99));
                yield return Tw.Scale(nv.Root, SlotScale * 1.25f, SlotScale, 0.35f);
            }

            BuildSynergies();
            UpdateTop();
            yield return new WaitForSeconds(0.15f);
            if (_m.DraftDone(Team.Player)) yield return Finish();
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
            _hint.Set("¡Mazo listo! Tu rival también ha elegido.");
            _hint.SetColor(D.C("a0ffb0"));
            _fight.SetActive(true);
            G.Sfx.Play(Snd.RoundWin, 0.7f);
            yield return Tw.Scale(_fight.Root, 0.3f, 1f, 0.45f);
        }

        void StartBattle()
        {
            if (Me.Loadout.Filled == 0) return;
            _st = St.Busy;
            G.Go(new BattleScreen(_m));
        }

        // ---------------------------------------------------------------- interfaz
        void UpdateTop()
        {
            for (int i = 0; i < _pips.Count; i++)
            {
                bool done = i < Me.Picks;
                _pips[i].sprite = Art.Get(done ? "i_estrella" : "i_estrella_vacia");
            }
            bool canRe = _m.CanReroll(Team.Player);
            _reroll.SetActive(Me.Rerolls > 0 && _st != St.Done);
            _reroll.Enabled = canRe && _st == St.Choosing;
            _reroll.SetText($"Cambiar ({Me.Rerolls})");
            _reroll.SetIcon(Art.Get("i_cambiar"), 50);
            if (_st != St.Done && _st != St.Replacing)
            {
                _hint.Set($"Elección {Mathf.Min(Me.Picks + 1, Match.DrawsPerRound)} de {Match.DrawsPerRound}: elige una carta");
                _hint.SetColor(D.White);
            }
        }

        void BuildSynergies()
        {
            if (_syn != null) Object.Destroy(_syn.gameObject);
            _syn = Gfx.Group(Root, "sinergias", 1620, SlotY);
            Gfx.Nine(_syn, Art.Panel, 0, 0, 500, 320, 40, true);
            new Txt(_syn, "SINERGIAS", 0, -128, 28, D.Gold, Align.Center, 45, true, 0, true);
            int row = 0;
            foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
            {
                int n = Me.Loadout.FactionCount(f);
                int lv = Cards.SynergyLevel(n);
                float y = -72 + row * 62;
                var em = Gfx.Sized(_syn, Art.Emblem(f), -200, y, 52, 52, 44, true);
                var c = D.FactionColor(f);
                if (lv == 0) { em.color = new Color(0.5f, 0.5f, 0.6f, 0.6f); c = new Color(0.62f, 0.58f, 0.75f); }
                new Txt(_syn, $"{Cards.FactionName(f)} {n}/4", -165, y - 12, 24, c, Align.Left, 45, true, 0, true);
                string desc = lv > 0 ? Cards.SynergyDesc(f, lv) : "2: " + Cards.SynergyDesc(f, 1);
                new Txt(_syn, desc, -165, y + 14, 18, lv > 0 ? D.White : D.C("a9a3c4"), Align.Left, 45, false, 400, true);
                if (lv > 0)
                {
                    var g = Gfx.Sized(_syn, Art.Glow, -200, y, 120, 120, 43, true);
                    g.sharedMaterial = Art.Additive;
                    g.color = new Color(c.r, c.g, c.b, 0.5f);
                }
                row++;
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
                var id = DraftAI.Choose(_m, Team.Player, Difficulty.Normal, _aiRng, out int rep);
                int idx = _offer.FindIndex(c => c.Id == id);
                if (rep < 0 && _m.NeedsReplace(Team.Player, id)) rep = 0;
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
}
