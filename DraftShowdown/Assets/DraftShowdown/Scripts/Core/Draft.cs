using System;
using System.Collections.Generic;
using System.Linq;

namespace DraftShowdown.Core
{
    public enum DraftAction { Ban, Pick }

    public readonly struct DraftStep
    {
        public readonly Team Team;
        public readonly DraftAction Action;
        public DraftStep(Team t, DraftAction a) { Team = t; Action = a; }
    }

    /// <summary>
    /// Draft por turnos: cada equipo bloquea 1 héroe y luego se eligen 3 por cabeza en serpiente
    /// (A, B, B, A, A, B). Ningún héroe puede estar en los dos equipos.
    /// </summary>
    public sealed class Draft
    {
        public const int PicksPerTeam = 3;
        public readonly Team First;
        public readonly DraftStep[] Steps;
        public int Index { get; private set; }
        public readonly List<HeroId>[] Bans = { new List<HeroId>(), new List<HeroId>() };
        public readonly List<HeroId>[] Picks = { new List<HeroId>(), new List<HeroId>() };
        /// <summary>Historial en orden, para la interfaz.</summary>
        public readonly List<(DraftStep step, HeroId hero)> History = new List<(DraftStep, HeroId)>();

        public Draft(Team first)
        {
            First = first;
            var a = first;
            var b = first.Other();
            Steps = new[]
            {
                new DraftStep(a, DraftAction.Ban), new DraftStep(b, DraftAction.Ban),
                new DraftStep(a, DraftAction.Pick), new DraftStep(b, DraftAction.Pick),
                new DraftStep(b, DraftAction.Pick), new DraftStep(a, DraftAction.Pick),
                new DraftStep(a, DraftAction.Pick), new DraftStep(b, DraftAction.Pick),
            };
        }

        public bool Done => Index >= Steps.Length;
        public DraftStep Current => Steps[Math.Min(Index, Steps.Length - 1)];

        public bool Available(HeroId h) =>
            !Bans[0].Contains(h) && !Bans[1].Contains(h) && !Picks[0].Contains(h) && !Picks[1].Contains(h);

        public IEnumerable<HeroId> AvailableHeroes => Heroes.Ids.Where(Available);

        public bool Choose(HeroId h)
        {
            if (Done || !Available(h)) return false;
            var s = Current;
            (s.Action == DraftAction.Ban ? Bans : Picks)[(int)s.Team].Add(h);
            History.Add((s, h));
            Index++;
            return true;
        }
    }

    /// <summary>IA del draft: valora poder, equilibrio de roles, sinergias y contraataques.</summary>
    public static class DraftAI
    {
        static readonly (HeroId a, HeroId b, float v)[] Synergies =
        {
            (HeroId.Bardo, HeroId.Berserker, 1.5f), (HeroId.Bardo, HeroId.Picaro, 1.2f), (HeroId.Bardo, HeroId.Arquera, 1.2f),
            (HeroId.Clerigo, HeroId.Berserker, 1f), (HeroId.Clerigo, HeroId.Caballero, 0.8f), (HeroId.Clerigo, HeroId.Golem, 0.8f),
            (HeroId.Caballero, HeroId.Arquera, 1f), (HeroId.Caballero, HeroId.Piromante, 1f), (HeroId.Caballero, HeroId.Criomante, 0.8f),
            (HeroId.Golem, HeroId.Arquera, 1f), (HeroId.Golem, HeroId.Piromante, 0.8f),
            (HeroId.Criomante, HeroId.Lancero, 1f), (HeroId.Criomante, HeroId.Picaro, 1f), (HeroId.Criomante, HeroId.Berserker, 0.8f),
            (HeroId.Lancero, HeroId.Arquera, 0.6f),
        };

        /// <summary>Cuánto vale <paramref name="h"/> contra cada rival ya elegido.</summary>
        static float Counter(HeroId h, HeroId enemy)
        {
            var me = Heroes.Get(h);
            var e = Heroes.Get(enemy);
            float v = 0;
            if (h == HeroId.Picaro && (e.Role == Role.Tirador || e.Role == Role.Mago)) v += 1.2f;
            if (h == HeroId.Criomante && (enemy == HeroId.Berserker || enemy == HeroId.Golem)) v += 1.2f;
            if (h == HeroId.Piromante && (enemy == HeroId.Golem || enemy == HeroId.Caballero)) v += 1f;
            if (h == HeroId.Golem && enemy == HeroId.Picaro) v += 1f;
            if (h == HeroId.Caballero && (enemy == HeroId.Picaro || enemy == HeroId.Berserker)) v += 0.8f;
            if (h == HeroId.Arquera && (enemy == HeroId.Golem || enemy == HeroId.Caballero)) v -= 0.8f;
            if (h == HeroId.Lancero && e.Role == Role.Luchador) v += 0.6f;
            if (me.IsRanged && enemy == HeroId.Picaro) v -= 0.5f;
            return v;
        }

        public static float PickScore(Draft d, Team team, HeroId h)
        {
            var mine = d.Picks[(int)team];
            var theirs = d.Picks[(int)team.Other()];
            var def = Heroes.Get(h);
            float s = def.Power;
            bool hasFront = mine.Any(x => Heroes.Get(x).IsFrontline);
            bool hasRanged = mine.Any(x => Heroes.Get(x).IsRanged);
            bool hasSupport = mine.Any(x => Heroes.Get(x).Role == Role.Apoyo);
            int left = Draft.PicksPerTeam - mine.Count;
            if (!hasFront && def.IsFrontline) s += left == 1 ? 4f : 2.5f;
            if (!hasRanged && def.IsRanged) s += left == 1 ? 3.5f : 2f;
            if (!hasSupport && def.Role == Role.Apoyo && mine.Count >= 1) s += 0.8f;
            if (mine.Any(x => Heroes.Get(x).Role == def.Role)) s -= 2.2f;
            foreach (var m in mine)
                foreach (var (a, b, v) in Synergies)
                    if ((a == h && b == m) || (b == h && a == m)) s += v;
            foreach (var e in theirs) s += Counter(h, e);
            return s;
        }

        public static HeroId Choose(Draft d, Difficulty diff, Rng rng)
        {
            var step = d.Current;
            float noise = diff == Difficulty.Easy ? 4f : diff == Difficulty.Normal ? 1.2f : 0.3f;
            HeroId best = d.AvailableHeroes.First();
            float bestScore = float.MinValue;
            foreach (var h in d.AvailableHeroes)
            {
                float s = step.Action == DraftAction.Pick
                    ? PickScore(d, step.Team, h)
                    : PickScore(d, step.Team.Other(), h); // bloquear lo que más le convendría al rival
                s += rng.Value() * (step.Action == DraftAction.Ban ? noise * 2f + 1f : noise);
                if (s > bestScore) { bestScore = s; best = h; }
            }
            return best;
        }
    }
}
