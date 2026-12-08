using System;
using System.Collections.Generic;

namespace Pacto.Core
{
    /// <summary>
    /// IA del draft: puntúa cada opción por su fuerza, las estrellas que gana, las sinergias de facción
    /// y el equilibrio del mazo (alguien delante, alguien detrás, no demasiados hechizos).
    /// </summary>
    public static class DraftAI
    {
        static float Power(CardId id, int stars)
        {
            var d = Cards.Get(id);
            float rar = d.Rarity == Rarity.Epica ? 1.25f : d.Rarity == Rarity.Rara ? 1.12f : 1f;
            return 10f * Cards.StarMul[stars] * rar * (d.Count > 1 ? 1.05f : 1f);
        }

        public static float Score(Loadout lo, CardId id, out int replace)
        {
            replace = -1;
            var d = Cards.Get(id);
            int have = lo.IndexOf(id);
            float before = Value(lo);
            var test = lo.Clone();
            if (have >= 0)
            {
                test.Slots[have].Stars++;
                return Value(test) - before;
            }
            if (!test.Full)
            {
                test.Slots[test.FirstEmpty()] = new Slot { Id = id };
                return Value(test) - before;
            }
            float best = float.MinValue;
            for (int i = 0; i < Loadout.Size; i++)
            {
                var t2 = lo.Clone();
                t2.Slots[i] = new Slot { Id = id };
                float v = Value(t2) - before;
                if (v > best) { best = v; replace = i; }
            }
            return best;
        }

        /// <summary>Valor aproximado de un mazo.</summary>
        public static float Value(Loadout lo)
        {
            float v = 0;
            int front = 0, back = 0, spells = 0;
            foreach (var s in lo.Slots)
            {
                if (s == null) continue;
                var d = Cards.Get(s.Id);
                v += Power(s.Id, s.Stars);
                if (d.IsSpell) spells++;
                else if (d.Role == Role.Tanque || d.Role == Role.Luchador || d.Role == Role.Asesino) front++;
                else back++;
            }
            foreach (Faction f in Enum.GetValues(typeof(Faction)))
            {
                int lv = Cards.SynergyLevel(lo.FactionCount(f));
                v += lv == 1 ? 6 : lv == 2 ? 16 : 0;
            }
            if (lo.Filled >= 2 && front == 0) v -= 12;
            if (lo.Filled >= 3 && back == 0) v -= 4;
            if (spells >= 2) v -= 8 * (spells - 1);
            if (lo.Filled - spells <= 1 && lo.Filled >= 3) v -= 15;
            return v;
        }

        /// <summary>Elige una opción de la oferta actual. Devuelve la carta y, si hace falta, el hueco a sustituir.</summary>
        public static CardId Choose(Match m, Team t, Difficulty diff, Rng rng, out int replace) => Choose(m, t, diff, rng, null, out replace);

        /// <summary>
        /// Personalidad de la IA según su líder: prefiere cartas de la facción del líder y un estilo de juego
        /// (Bruno ataca, Ayla y Sol aguantan, Nerea y Kael disparan y lanzan hechizos, Vex llena el campo).
        /// </summary>
        public static float StyleBonus(LeaderId? leader, CardId id)
        {
            if (!leader.HasValue) return 0;
            var d = Cards.Get(id);
            var ld = Atlas.Leader(leader.Value);
            float b = d.Faction == ld.Faction ? 3.5f : 0;
            switch (leader.Value)
            {
                case LeaderId.Bruno: if (d.Role == Role.Luchador || d.Role == Role.Asesino) b += 2; break;
                case LeaderId.Ayla: if (d.Role == Role.Tanque) b += 2; break;
                case LeaderId.Sol: if (d.Role == Role.Tanque || d.Role == Role.Apoyo) b += 2; break;
                case LeaderId.Nerea: if (d.IsSpell || d.Role == Role.Mago) b += 2; break;
                case LeaderId.Vex: if (d.Count > 1) b += 2.5f; break;
                case LeaderId.Tormenta: if (d.Role == Role.Tirador || d.Role == Role.Mago) b += 2; break;
            }
            return b;
        }

        public static string StyleName(LeaderId id) => id switch
        {
            LeaderId.Bruno => "AGRESIVO",
            LeaderId.Ayla => "MURALLA",
            LeaderId.Sol => "RESISTENTE",
            LeaderId.Nerea => "CONTROL",
            LeaderId.Vex => "ENJAMBRE",
            _ => "ARTILLERÍA",
        };

        public static CardId Choose(Match m, Team t, Difficulty diff, Rng rng, LeaderId? style, out int replace)
        {
            var p = m.P(t);
            float noise = diff == Difficulty.Facil ? 9f : diff == Difficulty.Normal ? 4f : 1f;
            float best = float.MinValue;
            CardId pick = p.Offer[0];
            replace = -1;
            foreach (var id in p.Offer)
            {
                float s = Score(p.Loadout, id, out int r) + StyleBonus(style, id) + rng.Range(-noise, noise);
                if (s > best) { best = s; pick = id; replace = r; }
            }
            if (m.NeedsReplace(t, pick) && replace < 0) replace = 0;
            return pick;
        }

        /// <summary>Hace todas las elecciones que le queden a ese jugador esta ronda.</summary>
        public static void DraftAll(Match m, Team t, Difficulty diff, Rng rng, LeaderId? style = null)
        {
            int guard = 0;
            while (!m.DraftDone(t) && guard++ < 10)
            {
                // con una oferta floja, la IA difícil usa el cambio de cartas si lo tiene
                if (m.CanReroll(t) && diff != Difficulty.Facil)
                {
                    float top = float.MinValue;
                    foreach (var id in m.P(t).Offer) top = Math.Max(top, Score(m.P(t).Loadout, id, out _));
                    if (top < 4) m.Reroll(t);
                }
                var pick = Choose(m, t, diff, rng, style, out int rep);
                m.Pick(t, pick, rep, out _);
            }
        }
    }
}
