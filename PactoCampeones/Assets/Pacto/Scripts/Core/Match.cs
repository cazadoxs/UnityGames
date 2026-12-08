using System;
using System.Collections.Generic;

namespace Pacto.Core
{
    public sealed class Slot
    {
        public CardId Id;
        public int Stars = 1;
        public Slot Clone() => new Slot { Id = Id, Stars = Stars };
    }

    /// <summary>El mazo de cuatro cartas de un jugador.</summary>
    public sealed class Loadout
    {
        public const int Size = 4;
        public readonly Slot[] Slots = new Slot[Size];

        public int Filled { get { int n = 0; foreach (var s in Slots) if (s != null) n++; return n; } }
        public bool Full => Filled == Size;

        public int IndexOf(CardId id)
        {
            for (int i = 0; i < Size; i++) if (Slots[i] != null && Slots[i].Id == id) return i;
            return -1;
        }

        public int FirstEmpty()
        {
            for (int i = 0; i < Size; i++) if (Slots[i] == null) return i;
            return -1;
        }

        public int FactionCount(Faction f)
        {
            int n = 0;
            foreach (var s in Slots) if (s != null && Cards.Get(s.Id).Faction == f) n++;
            return n;
        }

        public int UnitCount()
        {
            int n = 0;
            foreach (var s in Slots) if (s != null && !Cards.Get(s.Id).IsSpell) n++;
            return n;
        }

        public Loadout Clone()
        {
            var l = new Loadout();
            for (int i = 0; i < Size; i++) l.Slots[i] = Slots[i]?.Clone();
            return l;
        }
    }

    public sealed class PlayerState
    {
        public Team Team;
        public string Name;
        public readonly Loadout Loadout = new Loadout();
        public int Lives = Match.StartLives;
        public bool LostLast;
        public int Rerolls;
        public int Picks;              // elecciones hechas en esta ronda
        public List<CardId> Offer = new List<CardId>();
        public bool Comeback;          // bonus de remontada activo esta ronda
        public int Wins;
        /// <summary>Líder elegido (su poder se usa una vez por combate).</summary>
        public LeaderId? Leader;
        /// <summary>Generador propio de ofertas: así el orden en que eligen los dos jugadores no cambia lo que sale (clave en red).</summary>
        public Rng Rng;
    }

    public enum PickOutcome { Placed, Upgraded, Replaced, Invalid }

    /// <summary>
    /// Una partida: rondas de draft (3 robos, se elige una carta de cada uno) seguidas de una batalla automática.
    /// Quien pierde la batalla pierde vidas; quien se queda sin vidas, pierde la partida.
    /// </summary>
    public sealed class Match
    {
        public const int StartLives = 5, DrawsPerRound = 3, BaseOptions = 3;

        public readonly PlayerState[] Players = new PlayerState[2];
        public readonly Rng Rng;
        public readonly Difficulty Difficulty;
        public readonly int Seed;
        public int Round;
        /// <summary>Arena donde se juega toda la partida.</summary>
        public MapId Map = MapId.Pradera;
        public Battle Battle { get; private set; }
        public bool Over => Players[0].Lives <= 0 || Players[1].Lives <= 0;
        public Team? Winner => !Over ? (Team?)null : Players[0].Lives > 0 ? Team.Player : Players[1].Lives > 0 ? Team.Enemy : (Team?)null;

        public PlayerState P(Team t) => Players[(int)t];

        public Match(Difficulty diff, int seed, string rivalName)
        {
            Seed = seed;
            Difficulty = diff;
            Rng = new Rng(seed);
            Players[0] = new PlayerState { Team = Team.Player, Name = "Tú" };
            Players[1] = new PlayerState { Team = Team.Enemy, Name = rivalName };
            Players[0].Rng = new Rng(seed * 7 + 1);
            Players[1].Rng = new Rng(seed * 13 + 5);
        }

        // ------------------------------------------------------------------ draft
        public void BeginRound()
        {
            Round++;
            foreach (var p in Players)
            {
                var o = P(p.Team.Other());
                p.Picks = 0;
                p.Comeback = Round > 1 && p.LostLast;
                p.Rerolls = p.Comeback ? 1 : 0;
                if (p.Lives <= o.Lives - 2) p.Rerolls++;
                p.Offer = MakeOffer(p);
            }
        }

        public int OptionCount(PlayerState p) => BaseOptions + (p.Comeback ? 1 : 0);
        public bool DraftDone(Team t) => P(t).Picks >= DrawsPerRound;
        public bool BothDone => DraftDone(Team.Player) && DraftDone(Team.Enemy);

        int[] RarityWeights()
        {
            int epic = Math.Min(24, 6 + (Round - 1) * 4);
            int rare = Math.Min(36, 24 + (Round - 1) * 3);
            return new[] { 100 - epic - rare, rare, epic };
        }

        bool Offerable(PlayerState p, CardId id)
        {
            int i = p.Loadout.IndexOf(id);
            return i < 0 || p.Loadout.Slots[i].Stars < Cards.MaxStars;
        }

        List<CardId> MakeOffer(PlayerState p)
        {
            var result = new List<CardId>();
            int n = OptionCount(p);
            var w = RarityWeights();
            int guard = 0;
            // a veces aparece una carta que ya tienes, para poder subirla de estrellas
            var rng = p.Rng;
            if (p.Loadout.Filled > 0 && rng.Value() < 0.45f)
            {
                var owned = new List<CardId>();
                foreach (var s in p.Loadout.Slots) if (s != null && s.Stars < Cards.MaxStars) owned.Add(s.Id);
                if (owned.Count > 0) result.Add(rng.Pick(owned));
            }
            while (result.Count < n && guard++ < 500)
            {
                int roll = rng.Range(0, 100);
                var rar = roll < w[0] ? Rarity.Comun : roll < w[0] + w[1] ? Rarity.Rara : Rarity.Epica;
                // la remontada garantiza que la opción extra sea al menos rara
                if (p.Comeback && result.Count == n - 1 && rar == Rarity.Comun) rar = Rarity.Rara;
                var pool = new List<CardId>();
                foreach (var id in Cards.Draftable)
                    if (Cards.Get(id).Rarity == rar && !result.Contains(id) && Offerable(p, id)) pool.Add(id);
                if (pool.Count == 0) continue;
                result.Add(rng.Pick(pool));
            }
            rng.Shuffle(result);
            return result;
        }

        public bool CanReroll(Team t) => P(t).Rerolls > 0 && !DraftDone(t);

        public void Reroll(Team t)
        {
            var p = P(t);
            if (!CanReroll(t)) return;
            p.Rerolls--;
            p.Offer = MakeOffer(p);
        }

        /// <summary>¿Hace falta elegir qué carta sustituir para coger esta?</summary>
        public bool NeedsReplace(Team t, CardId id)
        {
            var lo = P(t).Loadout;
            return lo.IndexOf(id) < 0 && lo.Full;
        }

        public PickOutcome Pick(Team t, CardId id, int replaceSlot, out int slot)
        {
            var p = P(t);
            slot = -1;
            if (DraftDone(t) || !p.Offer.Contains(id)) return PickOutcome.Invalid;
            var lo = p.Loadout;
            PickOutcome outcome;
            int have = lo.IndexOf(id);
            if (have >= 0)
            {
                if (lo.Slots[have].Stars >= Cards.MaxStars) return PickOutcome.Invalid;
                lo.Slots[have].Stars++;
                slot = have;
                outcome = PickOutcome.Upgraded;
            }
            else if (!lo.Full)
            {
                slot = lo.FirstEmpty();
                lo.Slots[slot] = new Slot { Id = id, Stars = 1 };
                outcome = PickOutcome.Placed;
            }
            else
            {
                if (replaceSlot < 0 || replaceSlot >= Loadout.Size) return PickOutcome.Invalid;
                slot = replaceSlot;
                lo.Slots[slot] = new Slot { Id = id, Stars = 1 };
                outcome = PickOutcome.Replaced;
            }
            p.Picks++;
            if (!DraftDone(t)) p.Offer = MakeOffer(p);
            else p.Offer = new List<CardId>();
            return outcome;
        }

        // ------------------------------------------------------------------ batalla
        public Battle StartBattle()
        {
            Battle = new Battle(P(Team.Player).Loadout.Clone(), P(Team.Enemy).Loadout.Clone(), Seed * 977 + Round * 131, Map,
                P(Team.Player).Leader, P(Team.Enemy).Leader);
            return Battle;
        }

        /// <summary>Vidas que pierde quien cae: 1, o 2 si el rival acaba con 3 o más unidades en pie.</summary>
        public static int LifeLoss(Battle b, Team loser) => b.CountAlive(loser.Other()) >= 3 ? 2 : 1;

        /// <summary>Aplica el resultado y devuelve cuántas vidas pierde cada uno.</summary>
        public int[] ApplyResult()
        {
            var loss = new int[2];
            var b = Battle;
            if (b.Winner.HasValue)
            {
                var loser = b.Winner.Value.Other();
                loss[(int)loser] = LifeLoss(b, loser);
                P(b.Winner.Value).Wins++;
            }
            else { loss[0] = 1; loss[1] = 1; }
            foreach (var p in Players)
            {
                p.Lives = Math.Max(0, p.Lives - loss[(int)p.Team]);
                p.LostLast = loss[(int)p.Team] > 0 && b.Winner.HasValue;
            }
            return loss;
        }
    }
}
