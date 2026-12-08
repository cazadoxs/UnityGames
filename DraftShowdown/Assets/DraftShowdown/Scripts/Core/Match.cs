namespace DraftShowdown.Core
{
    /// <summary>Una serie completa: un draft y una o varias batallas (al mejor de 1 o de 3).</summary>
    public sealed class Match
    {
        public readonly int BestOf;
        public readonly Difficulty Difficulty;
        public readonly int Seed;
        public readonly Rng Rng;
        public readonly Draft Draft;
        public readonly int[] Wins = new int[2];
        public int Draws;
        public int BattleIndex;
        public Battle Battle { get; private set; }
        public readonly Team Player = Team.Blue;

        public Match(int bestOf, Difficulty diff, int seed)
        {
            BestOf = bestOf;
            Difficulty = diff;
            Seed = seed;
            Rng = new Rng(seed);
            Draft = new Draft(Rng.Chance(0.5f) ? Team.Blue : Team.Red);
        }

        public int WinsNeeded => BestOf / 2 + 1;
        public bool SeriesOver => Wins[0] >= WinsNeeded || Wins[1] >= WinsNeeded || BattleIndex >= BestOf + 2;
        public Team? SeriesWinner => Wins[0] >= WinsNeeded ? Team.Blue : Wins[1] >= WinsNeeded ? Team.Red : (Team?)null;

        /// <summary>Empieza la siguiente batalla. En la primera mueve antes quien eligió segundo en el draft.</summary>
        public Battle StartBattle()
        {
            var first = BattleIndex % 2 == 0 ? Draft.First.Other() : Draft.First;
            var map = MapGen.Generate(Seed * 31 + BattleIndex * 101 + 7);
            Battle = new Battle(map, Draft.Picks[0], Draft.Picks[1], first);
            BattleIndex++;
            return Battle;
        }

        public void RecordResult()
        {
            if (Battle == null) return;
            if (Battle.Winner.HasValue) Wins[(int)Battle.Winner.Value]++;
            else if (Battle.IsDraw) Draws++;
        }
    }
}
