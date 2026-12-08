using System;
using System.Collections.Generic;
using System.Linq;

namespace DraftShowdown.Core
{
    public sealed class Plan
    {
        public int UnitId;
        public Pos Dest;
        public ActionKind Action;
        public Pos Target;
        public float Score;
        public override string ToString() => $"u{UnitId} -> {Dest} {Action} {Target} ({Score:0.0})";
    }

    /// <summary>
    /// IA táctica voraz: para cada unidad lista, prueba cada casilla alcanzable y cada acción
    /// sobre una copia de la batalla, puntúa el resultado y elige el mejor plan del equipo.
    /// </summary>
    public static class BattleAI
    {
        public static Plan BestPlan(Battle b, Team team, Difficulty diff, Rng rng)
        {
            if (b.Over || b.Current != team) return null;
            Plan best = null;
            float baseline = Evaluate(b, team);
            foreach (var u in b.Alive(team).Where(u => u.Ready).ToList())
            {
                var p = BestForUnit(b, u, team, diff, rng, baseline);
                if (p != null && (best == null || p.Score > best.Score)) best = p;
            }
            return best;
        }

        public static Plan BestForUnit(Battle b, Unit u, Team team, Difficulty diff, Rng rng, float baseline)
        {
            Plan best = null;
            float noise = diff == Difficulty.Easy ? 6f : diff == Difficulty.Normal ? 1.5f : 0f;
            var dests = u.Moved ? new List<Pos> { u.Pos } : b.Reachable(u);
            foreach (var dest in dests)
            {
                var c = b.Clone();
                var cu = c.Get(u.Id);
                if (dest != cu.Pos && !c.Move(cu, dest)) continue;
                float pos = Positional(c, cu, diff);

                void Consider(ActionKind kind, Pos target, Battle after)
                {
                    float s = Evaluate(after, team) - baseline + pos + rng.Value() * noise;
                    if (kind == ActionKind.Ability) s -= 1.2f; // no gastar la habilidad por nada
                    if (kind == ActionKind.Wait) s -= 0.3f;
                    if (best == null || s > best.Score)
                        best = new Plan { UnitId = u.Id, Dest = dest, Action = kind, Target = target, Score = s };
                }

                {
                    var w = c.Clone();
                    w.Wait(w.Get(u.Id));
                    Consider(ActionKind.Wait, dest, w);
                }
                foreach (var t in c.AttackTargets(cu))
                {
                    var a = c.Clone();
                    a.Attack(a.Get(u.Id), a.Get(t.Id));
                    Consider(ActionKind.Attack, t.Pos, a);
                }
                foreach (var tp in c.AbilityTargets(cu))
                {
                    var a = c.Clone();
                    if (!a.UseAbility(a.Get(u.Id), tp)) continue;
                    Consider(ActionKind.Ability, tp, a);
                }
            }
            return best;
        }

        static float UnitValue(Unit u) =>
            u.Alive ? u.Hp + 12f + u.Def.Atk * 0.8f : 0f;

        /// <summary>Valor del estado desde el punto de vista de <paramref name="team"/>.</summary>
        public static float Evaluate(Battle b, Team team)
        {
            if (b.Winner == team) return 1000f;
            if (b.Winner == team.Other()) return -1000f;
            float s = 0;
            foreach (var u in b.Units)
            {
                float v = UnitValue(u);
                if (u.Alive)
                {
                    v += u.Sum(StatusKind.Shield) * 0.5f;
                    v += u.Sum(StatusKind.AtkUp) * 1.5f;
                    if (u.Has(StatusKind.Frozen)) v -= 7f;
                    foreach (var st in u.Statuses)
                        if (st.Kind == StatusKind.Burn) v -= st.Amount * st.Turns * 0.9f;
                }
                s += u.Team == team ? v : -v * 1.1f;
            }
            return s;
        }

        /// <summary>Peligro, cobertura y distancia ideal de la casilla final.</summary>
        static float Positional(Battle b, Unit u, Difficulty diff)
        {
            float threatW = diff == Difficulty.Easy ? 0.1f : diff == Difficulty.Normal ? 0.45f : 0.7f;
            float s = 0;
            int threat = 0;
            int nearest = int.MaxValue;
            foreach (var e in b.Enemies(u))
            {
                int d = e.Pos.Dist(u.Pos);
                nearest = Math.Min(nearest, d);
                if (e.Has(StatusKind.Frozen)) continue;
                if (d <= e.Def.Move + e.Def.MaxRange) threat += b.AttackDamage(e, u);
            }
            if (b.TerrainAt(u.Pos) == Terrain.Bush) s += 0.8f;
            s -= Math.Max(0, threat - u.Sum(StatusKind.Shield)) * threatW;
            if (nearest != int.MaxValue)
            {
                if (u.Def.IsRanged && u.Def.MinRange > 1)
                    s -= Math.Abs(nearest - u.Def.MaxRange) * 0.4f;
                else if (u.Def.Role == Role.Apoyo)
                    s -= Math.Abs(nearest - 3) * 0.3f;
                else
                    s -= nearest * 0.5f;
            }
            // apoyos y tanques cerca de sus aliados
            if (u.Def.Role == Role.Apoyo || u.Def.Role == Role.Tanque)
            {
                foreach (var a in b.Alive(u.Team))
                    if (a.Id != u.Id && a.Pos.Dist(u.Pos) <= 2) s += 0.4f;
            }
            return s;
        }

        /// <summary>Aplica un plan a la batalla real (el movimiento y la acción).</summary>
        public static void Execute(Battle b, Plan p)
        {
            var u = b.Get(p.UnitId);
            if (p.Dest != u.Pos) b.Move(u, p.Dest);
            ExecuteAction(b, p);
        }

        public static void ExecuteAction(Battle b, Plan p)
        {
            var u = b.Get(p.UnitId);
            switch (p.Action)
            {
                case ActionKind.Attack:
                    if (!b.Attack(u, b.UnitAt(p.Target))) b.Wait(u);
                    break;
                case ActionKind.Ability:
                    if (!b.UseAbility(u, p.Target)) b.Wait(u);
                    break;
                default:
                    b.Wait(u);
                    break;
            }
        }
    }
}
