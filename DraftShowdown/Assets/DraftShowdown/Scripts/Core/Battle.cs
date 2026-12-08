using System;
using System.Collections.Generic;
using System.Linq;

namespace DraftShowdown.Core
{
    public sealed class Unit
    {
        public int Id;
        public HeroId Hero;
        public Team Team;
        public Pos Pos;
        public int Hp;
        public bool Moved, Acted;
        public Pos MoveFrom;
        public int Cooldown;
        public List<Status> Statuses = new List<Status>();
        // estadísticas de la partida
        public int DamageDealt, DamageTaken, HealingDone, Kills;

        public HeroDef Def => Heroes.Get(Hero);
        public int MaxHp => Def.Hp;
        public bool Alive => Hp > 0;
        public bool Ready => Alive && !Acted;

        public bool Has(StatusKind k)
        {
            foreach (var s in Statuses) if (s.Kind == k) return true;
            return false;
        }

        public int Sum(StatusKind k)
        {
            int n = 0;
            foreach (var s in Statuses) if (s.Kind == k) n += s.Amount;
            return n;
        }

        /// <summary>Furia del berserker: +1 por cada 25% de vida perdida (máximo 3).</summary>
        public int Fury => Hero == HeroId.Berserker ? Math.Min(3, (MaxHp - Hp) * 4 / MaxHp) : 0;

        public int Atk => Def.Atk + Sum(StatusKind.AtkUp) + Fury;

        public Unit Clone()
        {
            var u = (Unit)MemberwiseClone();
            u.Statuses = Statuses.Select(s => s.Clone()).ToList();
            return u;
        }
    }

    public enum EvKind
    {
        TurnStart, Move, Undo, Attack, Ability, Damage, Heal, StatusAdd, StatusEnd,
        Push, PushBlocked, Teleport, Death, FrozenSkip, Wait, GameOver
    }

    /// <summary>Lo que ha pasado, en orden, para que la presentación lo anime.</summary>
    public sealed class BattleEvent
    {
        public EvKind Kind;
        public int Unit = -1, Target = -1;
        public Pos From, To;
        public List<Pos> Path;
        public List<Pos> Area;
        public int Amount, Absorbed;
        public StatusKind Status;
        public Team Team;
        public bool Lethal;
        public override string ToString() => $"{Kind} u{Unit} t{Target} {From}->{To} {Amount}";
    }

    public enum ActionKind { Wait, Attack, Ability }

    public sealed class Battle
    {
        public const int W = 10, H = 7;
        public readonly Terrain[,] Map;
        public List<Unit> Units = new List<Unit>();
        public Team Current;
        public Team First;
        public int Round = 1;
        public int MaxRounds = 20;
        public Team? Winner;
        public bool IsDraw;
        public bool Over => Winner.HasValue || IsDraw;
        public List<BattleEvent> Events = new List<BattleEvent>();
        public bool Record = true;

        public static readonly Pos[] BlueSpawns = { new Pos(1, 3), new Pos(1, 1), new Pos(1, 5) };
        public static Pos Mirror(Pos p) => new Pos(W - 1 - p.X, H - 1 - p.Y);

        Battle(Terrain[,] map) { Map = map; }

        public Battle(Terrain[,] map, IList<HeroId> blue, IList<HeroId> red, Team first) : this(map)
        {
            int id = 0;
            for (int i = 0; i < blue.Count; i++)
                Units.Add(NewUnit(id++, blue[i], Team.Blue, BlueSpawns[i]));
            for (int i = 0; i < red.Count; i++)
                Units.Add(NewUnit(id++, red[i], Team.Red, Mirror(BlueSpawns[i])));
            First = first;
            Current = first;
            StartTurn();
        }

        static Unit NewUnit(int id, HeroId h, Team t, Pos p) =>
            new Unit { Id = id, Hero = h, Team = t, Pos = p, Hp = Heroes.Get(h).Hp, MoveFrom = p };

        public Battle Clone()
        {
            var b = new Battle(Map)
            {
                Units = Units.Select(u => u.Clone()).ToList(),
                Current = Current, First = First, Round = Round, MaxRounds = MaxRounds,
                Winner = Winner, IsDraw = IsDraw, Record = false,
            };
            return b;
        }

        // ------------------------------------------------------------ consultas
        public bool InBounds(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < W && p.Y < H;
        public Terrain TerrainAt(Pos p) => Map[p.X, p.Y];
        public bool Walkable(Pos p) => InBounds(p) && (Map[p.X, p.Y] == Terrain.Grass || Map[p.X, p.Y] == Terrain.Bush);
        public Unit Get(int id) => Units[id];

        public Unit UnitAt(Pos p)
        {
            foreach (var u in Units) if (u.Alive && u.Pos == p) return u;
            return null;
        }

        public bool Free(Pos p) => Walkable(p) && UnitAt(p) == null;
        public IEnumerable<Unit> Alive(Team t) => Units.Where(u => u.Alive && u.Team == t);
        public IEnumerable<Unit> Enemies(Unit u) => Units.Where(o => o.Alive && o.Team != u.Team);

        /// <summary>Casillas a las que puede llegar con sus padres para reconstruir el camino.</summary>
        public Dictionary<Pos, Pos> ReachMap(Unit u, bool ignoreFlags = false)
        {
            var parent = new Dictionary<Pos, Pos> { [u.Pos] = u.Pos };
            if (!u.Alive) return parent;
            if (!ignoreFlags && (u.Moved || u.Acted)) return parent;
            var dist = new Dictionary<Pos, int> { [u.Pos] = 0 };
            var q = new Queue<Pos>();
            q.Enqueue(u.Pos);
            int mv = u.Def.Move;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                int d = dist[p];
                if (d >= mv) continue;
                foreach (var dir in Pos.Dirs)
                {
                    var n = p + dir;
                    if (!Walkable(n) || dist.ContainsKey(n)) continue;
                    var o = UnitAt(n);
                    if (o != null && o.Team != u.Team) continue; // se atraviesa a los aliados, no a los rivales
                    dist[n] = d + 1;
                    parent[n] = p;
                    q.Enqueue(n);
                }
            }
            // incluye casillas con aliados (se pueden atravesar); Reachable filtra dónde se puede terminar
            return parent;
        }

        public List<Pos> Reachable(Unit u, bool ignoreFlags = false)
        {
            var m = ReachMap(u, ignoreFlags);
            return m.Keys.Where(p => p == u.Pos || UnitAt(p) == null).ToList();
        }

        public List<Pos> PathTo(Unit u, Pos dest)
        {
            var m = ReachMap(u);
            var path = new List<Pos>();
            if (!m.ContainsKey(dest)) return path;
            var p = dest;
            path.Add(p);
            while (p != u.Pos) { p = m[p]; path.Add(p); }
            path.Reverse();
            return path;
        }

        public bool InAttackRange(Unit a, Pos from, Pos target)
        {
            int d = from.Dist(target);
            return d >= a.Def.MinRange && d <= a.Def.MaxRange;
        }

        public List<Unit> AttackTargets(Unit a) => AttackTargetsFrom(a, a.Pos);

        public List<Unit> AttackTargetsFrom(Unit a, Pos from)
        {
            var list = new List<Unit>();
            if (!a.Ready) return list;
            foreach (var e in Enemies(a)) if (InAttackRange(a, from, e.Pos)) list.Add(e);
            return list;
        }

        public int DefenseOf(Unit t) => t.Def.Def + (TerrainAt(t.Pos) == Terrain.Bush ? Heroes.BushDefense : 0);

        /// <summary>Daño de un ataque normal (antes de escudos).</summary>
        public int AttackDamage(Unit a, Unit t, int bonus = 0) => Math.Max(1, a.Atk + bonus - DefenseOf(t));

        /// <summary>Daño que de verdad perdería en vida (tras escudos).</summary>
        public int PreviewHpLoss(Unit a, Unit t)
        {
            int dmg = AttackDamage(a, t);
            return Math.Max(0, dmg - t.Sum(StatusKind.Shield));
        }

        // ------------------------------------------------------------ acciones del jugador
        public bool CanMove(Unit u, Pos dest) =>
            u.Alive && u.Team == Current && !u.Moved && !u.Acted && !Over && dest != u.Pos
            && Reachable(u).Contains(dest);

        public bool Move(Unit u, Pos dest)
        {
            if (!CanMove(u, dest)) return false;
            var path = PathTo(u, dest);
            u.MoveFrom = u.Pos;
            u.Pos = dest;
            u.Moved = true;
            Emit(new BattleEvent { Kind = EvKind.Move, Unit = u.Id, From = u.MoveFrom, To = dest, Path = path });
            return true;
        }

        public bool CanUndo(Unit u) => u.Alive && u.Team == Current && u.Moved && !u.Acted && !Over;

        public bool UndoMove(Unit u)
        {
            if (!CanUndo(u)) return false;
            var from = u.Pos;
            u.Pos = u.MoveFrom;
            u.Moved = false;
            Emit(new BattleEvent { Kind = EvKind.Undo, Unit = u.Id, From = from, To = u.Pos });
            return true;
        }

        public bool CanAttack(Unit a, Unit t) =>
            a.Ready && a.Team == Current && !Over && t != null && t.Alive && t.Team != a.Team && InAttackRange(a, a.Pos, t.Pos);

        public bool Attack(Unit a, Unit t)
        {
            if (!CanAttack(a, t)) return false;
            Emit(new BattleEvent { Kind = EvKind.Attack, Unit = a.Id, Target = t.Id, From = a.Pos, To = t.Pos });
            Hit(a, t, AttackDamage(a, t));
            Finish(a);
            return true;
        }

        public bool Wait(Unit u)
        {
            if (!u.Ready || u.Team != Current || Over) return false;
            Emit(new BattleEvent { Kind = EvKind.Wait, Unit = u.Id });
            Finish(u);
            return true;
        }

        void Finish(Unit u)
        {
            u.Acted = true;
            u.Moved = true;
            CheckWinner();
        }

        // ------------------------------------------------------------ habilidades
        public bool AbilityReady(Unit u) => u.Ready && u.Cooldown == 0 && u.Team == Current && !Over;

        public List<Pos> AbilityTargets(Unit u)
        {
            var list = new List<Pos>();
            if (!AbilityReady(u)) return list;
            var d = u.Def;
            switch (d.Targeting)
            {
                case AbilityTargeting.Self:
                    list.Add(u.Pos);
                    break;
                case AbilityTargeting.Ally:
                    foreach (var o in Units)
                        if (o.Alive && o.Team == u.Team && u.Pos.Dist(o.Pos) >= d.AbMin && u.Pos.Dist(o.Pos) <= d.AbMax)
                            list.Add(o.Pos);
                    break;
                case AbilityTargeting.Enemy:
                    foreach (var e in Enemies(u))
                    {
                        int dist = u.Pos.Dist(e.Pos);
                        if (dist < d.AbMin || dist > d.AbMax) continue;
                        if (u.Hero == HeroId.Picaro && ShadowStepLanding(u, e) == null) continue;
                        list.Add(e.Pos);
                    }
                    break;
                case AbilityTargeting.Tile:
                    for (int x = 0; x < W; x++)
                        for (int y = 0; y < H; y++)
                        {
                            var p = new Pos(x, y);
                            int dist = u.Pos.Dist(p);
                            if (dist >= d.AbMin && dist <= d.AbMax) list.Add(p);
                        }
                    break;
                case AbilityTargeting.EnemyLine:
                    foreach (var e in Enemies(u))
                        if (ChargeValid(u, e)) list.Add(e.Pos);
                    break;
            }
            return list;
        }

        /// <summary>Casillas afectadas (para resaltarlas antes de confirmar).</summary>
        public List<Pos> AbilityArea(Unit u, Pos target)
        {
            var area = new List<Pos>();
            switch (u.Hero)
            {
                case HeroId.Arquera:
                    area.Add(target);
                    foreach (var dir in Pos.Dirs) if (InBounds(target + dir)) area.Add(target + dir);
                    break;
                case HeroId.Caballero:
                case HeroId.Berserker:
                case HeroId.Golem:
                    if (u.Hero == HeroId.Caballero) area.Add(u.Pos);
                    foreach (var dir in Pos.Dirs) if (InBounds(u.Pos + dir)) area.Add(u.Pos + dir);
                    break;
                case HeroId.Bardo:
                    for (int x = 0; x < W; x++)
                        for (int y = 0; y < H; y++)
                        {
                            var p = new Pos(x, y);
                            if (p.Dist(u.Pos) <= Heroes.HymnRadius) area.Add(p);
                        }
                    break;
                default:
                    area.Add(target);
                    break;
            }
            return area;
        }

        public Pos? ShadowStepLanding(Unit u, Unit target)
        {
            Pos? best = null;
            int bestD = -1;
            foreach (var dir in Pos.Dirs)
            {
                var p = target.Pos + dir;
                if (!(p == u.Pos || Free(p))) continue;
                int d = p.Dist(u.Pos);
                if (d > bestD) { bestD = d; best = p; }
            }
            return best;
        }

        bool ChargeValid(Unit u, Unit e)
        {
            if (u.Pos.X != e.Pos.X && u.Pos.Y != e.Pos.Y) return false;
            int dist = u.Pos.Dist(e.Pos);
            if (dist < u.Def.AbMin || dist > u.Def.AbMax) return false;
            var dir = (e.Pos - u.Pos).Sign();
            for (var p = u.Pos + dir; p != e.Pos; p = p + dir)
                if (!Free(p)) return false;
            return true;
        }

        public bool UseAbility(Unit u, Pos target)
        {
            if (!AbilityTargets(u).Contains(target)) return false;
            var tu = UnitAt(target);
            Emit(new BattleEvent
            {
                Kind = EvKind.Ability, Unit = u.Id, Target = tu?.Id ?? -1, From = u.Pos, To = target,
                Area = AbilityArea(u, target),
            });
            switch (u.Hero)
            {
                case HeroId.Caballero:
                    AddStatus(u, StatusKind.Shield, Heroes.KnightShield, 1);
                    foreach (var dir in Pos.Dirs)
                    {
                        var o = UnitAt(u.Pos + dir);
                        if (o != null && o.Team == u.Team) AddStatus(o, StatusKind.Shield, Heroes.KnightShield, 1);
                    }
                    break;
                case HeroId.Arquera:
                    foreach (var p in AbilityArea(u, target))
                    {
                        var o = UnitAt(p);
                        if (o != null && o.Team != u.Team) Hit(u, o, Heroes.ArrowRainDamage);
                    }
                    break;
                case HeroId.Piromante:
                    Hit(u, tu, AttackDamage(u, tu, Heroes.FireballBonus));
                    if (tu.Alive) AddStatus(tu, StatusKind.Burn, Heroes.BurnDamage, Heroes.BurnTurns);
                    break;
                case HeroId.Clerigo:
                    Heal(u, tu, Heroes.HealAmount);
                    RemoveStatus(tu, StatusKind.Burn);
                    RemoveStatus(tu, StatusKind.Frozen);
                    break;
                case HeroId.Picaro:
                {
                    var land = ShadowStepLanding(u, tu).Value;
                    var from = u.Pos;
                    u.Pos = land;
                    Emit(new BattleEvent { Kind = EvKind.Teleport, Unit = u.Id, From = from, To = land });
                    Hit(u, tu, AttackDamage(u, tu, Heroes.ShadowStepBonus));
                    break;
                }
                case HeroId.Berserker:
                    foreach (var dir in Pos.Dirs)
                    {
                        var o = UnitAt(u.Pos + dir);
                        if (o != null && o.Team != u.Team) Hit(u, o, AttackDamage(u, o, Heroes.WhirlwindBonus));
                    }
                    break;
                case HeroId.Lancero:
                {
                    var dir = (tu.Pos - u.Pos).Sign();
                    var stop = tu.Pos - dir;
                    if (stop != u.Pos)
                    {
                        var path = new List<Pos>();
                        for (var p = u.Pos; p != stop; p = p + dir) path.Add(p);
                        path.Add(stop);
                        var from = u.Pos;
                        u.Pos = stop;
                        Emit(new BattleEvent { Kind = EvKind.Move, Unit = u.Id, From = from, To = stop, Path = path });
                    }
                    int dmg = AttackDamage(u, tu, Heroes.ChargeBonus);
                    if (!CanPush(tu, dir)) dmg += Heroes.ChargeBlockedBonus;
                    Hit(u, tu, dmg);
                    if (tu.Alive) Push(tu, dir);
                    break;
                }
                case HeroId.Criomante:
                    Hit(u, tu, Heroes.FreezeDamage);
                    if (tu.Alive) AddStatus(tu, StatusKind.Frozen, 0, 1);
                    break;
                case HeroId.Golem:
                {
                    var victims = Pos.Dirs.Select(d => (d, o: UnitAt(u.Pos + d)))
                        .Where(x => x.o != null && x.o.Team != u.Team).ToList();
                    foreach (var (d, o) in victims)
                    {
                        int dmg = Heroes.StompDamage + (CanPush(o, d) ? 0 : Heroes.StompBlockedBonus);
                        Hit(u, o, dmg);
                        if (o.Alive) Push(o, d);
                    }
                    break;
                }
                case HeroId.Bardo:
                    foreach (var o in Units)
                        if (o.Alive && o.Team == u.Team && o.Pos.Dist(u.Pos) <= Heroes.HymnRadius)
                        {
                            AddStatus(o, StatusKind.AtkUp, Heroes.HymnAtk, Heroes.HymnTurns);
                            if (o.Hp < o.MaxHp) Heal(u, o, Heroes.HymnHeal);
                        }
                    break;
            }
            u.Cooldown = u.Def.Cooldown;
            Finish(u);
            return true;
        }

        bool CanPush(Unit t, Pos dir) => Free(t.Pos + dir);

        void Push(Unit t, Pos dir)
        {
            var to = t.Pos + dir;
            if (Free(to))
            {
                var from = t.Pos;
                t.Pos = to;
                Emit(new BattleEvent { Kind = EvKind.Push, Unit = t.Id, From = from, To = to });
            }
            else
            {
                Emit(new BattleEvent { Kind = EvKind.PushBlocked, Unit = t.Id, From = t.Pos, To = to });
            }
        }

        // ------------------------------------------------------------ efectos
        void Hit(Unit src, Unit t, int dmg)
        {
            if (t == null || !t.Alive) return;
            int absorbed = 0;
            foreach (var s in t.Statuses)
            {
                if (s.Kind != StatusKind.Shield || dmg <= 0) continue;
                int a = Math.Min(s.Amount, dmg);
                s.Amount -= a;
                dmg -= a;
                absorbed += a;
            }
            t.Statuses.RemoveAll(s => s.Kind == StatusKind.Shield && s.Amount <= 0);
            int loss = Math.Min(dmg, t.Hp);
            t.Hp -= loss;
            t.DamageTaken += loss;
            if (src != null) src.DamageDealt += loss;
            Emit(new BattleEvent
            {
                Kind = EvKind.Damage, Unit = src?.Id ?? -1, Target = t.Id, Amount = loss, Absorbed = absorbed,
                Lethal = t.Hp <= 0, To = t.Pos,
            });
            if (t.Hp <= 0)
            {
                t.Statuses.Clear();
                if (src != null) src.Kills++;
                Emit(new BattleEvent { Kind = EvKind.Death, Unit = t.Id, To = t.Pos });
            }
        }

        void Heal(Unit src, Unit t, int amount)
        {
            int gain = Math.Min(amount, t.MaxHp - t.Hp);
            t.Hp += gain;
            src.HealingDone += gain;
            Emit(new BattleEvent { Kind = EvKind.Heal, Unit = src.Id, Target = t.Id, Amount = gain, To = t.Pos });
        }

        void AddStatus(Unit t, StatusKind k, int amount, int turns)
        {
            var existing = t.Statuses.FirstOrDefault(s => s.Kind == k);
            if (existing != null)
            {
                existing.Amount = Math.Max(existing.Amount, amount);
                existing.Turns = Math.Max(existing.Turns, turns);
            }
            else t.Statuses.Add(new Status { Kind = k, Amount = amount, Turns = turns });
            Emit(new BattleEvent { Kind = EvKind.StatusAdd, Target = t.Id, Status = k, Amount = amount, To = t.Pos });
        }

        void RemoveStatus(Unit t, StatusKind k)
        {
            if (t.Statuses.RemoveAll(s => s.Kind == k) > 0)
                Emit(new BattleEvent { Kind = EvKind.StatusEnd, Target = t.Id, Status = k, To = t.Pos });
        }

        // ------------------------------------------------------------ turnos
        public bool AllActed(Team t) => Alive(t).All(u => u.Acted);

        public void EndTurn()
        {
            if (Over) return;
            foreach (var u in Alive(Current))
            {
                foreach (var s in u.Statuses.Where(s => s.Kind == StatusKind.AtkUp)) s.Turns--;
                if (u.Statuses.RemoveAll(s => s.Kind == StatusKind.AtkUp && s.Turns <= 0) > 0)
                    Emit(new BattleEvent { Kind = EvKind.StatusEnd, Target = u.Id, Status = StatusKind.AtkUp, To = u.Pos });
            }
            Current = Current.Other();
            if (Current == First)
            {
                Round++;
                if (Round > MaxRounds) { DecideByHealth(); return; }
            }
            StartTurn();
        }

        void StartTurn()
        {
            Emit(new BattleEvent { Kind = EvKind.TurnStart, Team = Current, Amount = Round });
            foreach (var u in Alive(Current).ToList())
            {
                u.Moved = false;
                u.Acted = false;
                u.MoveFrom = u.Pos;
                if (u.Cooldown > 0) u.Cooldown--;
                RemoveStatus(u, StatusKind.Shield);
                var burn = u.Statuses.FirstOrDefault(s => s.Kind == StatusKind.Burn);
                if (burn != null)
                {
                    burn.Turns--;
                    int dmg = burn.Amount;
                    if (burn.Turns <= 0) RemoveStatus(u, StatusKind.Burn);
                    Hit(null, u, dmg);
                    if (!u.Alive) continue;
                }
                if (u.Has(StatusKind.Frozen))
                {
                    u.Statuses.RemoveAll(s => s.Kind == StatusKind.Frozen);
                    u.Moved = true;
                    u.Acted = true;
                    Emit(new BattleEvent { Kind = EvKind.FrozenSkip, Unit = u.Id, To = u.Pos });
                }
            }
            CheckWinner();
        }

        void CheckWinner()
        {
            if (Over) return;
            bool blue = Alive(Team.Blue).Any(), red = Alive(Team.Red).Any();
            if (blue && red) return;
            if (!blue && !red) IsDraw = true;
            else Winner = blue ? Team.Blue : Team.Red;
            Emit(new BattleEvent { Kind = EvKind.GameOver, Team = Winner ?? Team.Blue });
        }

        public float HealthRatio(Team t)
        {
            float hp = 0, max = 0;
            foreach (var u in Units.Where(u => u.Team == t)) { hp += Math.Max(0, u.Hp); max += u.MaxHp; }
            return max <= 0 ? 0 : hp / max;
        }

        void DecideByHealth()
        {
            Round = MaxRounds;
            float b = HealthRatio(Team.Blue), r = HealthRatio(Team.Red);
            if (Math.Abs(b - r) < 0.0001f) IsDraw = true;
            else Winner = b > r ? Team.Blue : Team.Red;
            Emit(new BattleEvent { Kind = EvKind.GameOver, Team = Winner ?? Team.Blue });
        }

        void Emit(BattleEvent e)
        {
            if (Record) Events.Add(e);
        }
    }
}
