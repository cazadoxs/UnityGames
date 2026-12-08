using System;
using System.Collections.Generic;

namespace Pacto.Core
{
    public enum BEv
    {
        Spawn, Attack, Projectile, Fury, ProjectileEnd, Hit, Heal, Cast, Spell, SpellImpact, Status, Death, Summon, Leap, Explode, Shield, End,
        Power, HazardWarn, HazardHit, Lightning,
    }

    public enum ProjKind { Arrow, Ember, IceShard, Leaf, Shadow, Fireball, FrostArrow, Bolt }
    public enum StatusFx { Stun, Freeze, Slow, Burn, Haste, Taunt, Curse, Blessing }

    /// <summary>Lo que pasa en la batalla, para que la presentación lo anime.</summary>
    public sealed class BEvent
    {
        public BEv Kind;
        public int Unit = -1, Target = -1, Amount;
        public Vec2 Pos, Pos2;
        public CardId Card;
        public ProjKind Proj;
        public StatusFx Status;
        public bool Big, Lethal;
        public float Radius, Duration;
        public override string ToString() => $"{Kind} u{Unit} t{Target} {Amount} {Pos}";
    }

    public sealed class BUnit
    {
        public int Id;
        public Team Team;
        public CardId Card;
        public CardDef Def;
        public int Stars;
        public Vec2 Pos;
        public float Hp, MaxHp, Atk, AtkSpeed, Range, Speed, Mana;
        public int ManaMax;
        public float PowerBuffT, AtkCd, Shield, ShieldT, StunT, SlowT, SlowAmt, HasteT, BurnT, BurnDps, BurnTick, TauntT, RetargetT;
        public float Lifesteal, SlowOnHit, AtkMul = 1;
        public bool Alive = true, Summon, Leaped, Frozen;
        public int Target = -1;
        public int Facing = 1;
        public float DamageDealt, Healing;
        public int Kills;
        public float Radius => Def.Role == Role.Tanque ? 0.55f : Card == CardId.Murcielagos ? 0.3f : 0.42f;
        public float HpRatio => MaxHp <= 0 ? 0 : Math.Max(0, Hp) / MaxHp;
        public bool Stunned => StunT > 0;
        public float S => Cards.StarMul[Stars];
    }

    public sealed class Projectile
    {
        public int Id, Source, Target;
        public Team Team;
        public Vec2 Pos, Dest;
        public float Speed, Damage, Aoe, SlowAmt, SlowTime;
        public ProjKind Kind;
        public bool Done;
    }

    /// <summary>Hechizo de una carta, con el momento en que se lanza.</summary>
    public sealed class SpellCast
    {
        public Team Team;
        public CardId Card;
        public int Stars;
        public float At;
        public bool Fired;
    }

    sealed class Impact
    {
        public Team Team;
        public Vec2 Pos;
        public float At, Damage, Radius, Freeze;
        public CardId Card;
    }

    /// <summary>
    /// Combate automático en tiempo continuo. Se avanza con Step(dt) a paso fijo y deja una lista de eventos.
    /// Arena: x de -8 a 8 (el jugador empieza a la izquierda), y de -2.6 a 2.6 (profundidad).
    /// </summary>
    sealed class Roller
    {
        public Team Team;
        public Vec2 Pos;
        public float Dir, Damage;
        public int Stars;
        public readonly HashSet<int> Hit = new HashSet<int>();
    }

    public sealed class Battle
    {
        public const float Dt = 1f / 30f, MaxTime = 45f, HalfW = 8f, HalfH = 5.5f, PowerReady = 4f;
        public readonly float FuryTime;
        public readonly MapId Map;
        /// <summary>Líder de cada bando (puede no haber).</summary>
        public readonly LeaderId?[] Leaders = new LeaderId?[2];
        public readonly bool[] PowerUsed = new bool[2];
        readonly bool[] _powerQueued = new bool[2];
        float _nextGeyser = 6f;
        readonly List<(Vec2 pos, float at)> _geysers = new List<(Vec2, float)>();
        /// <summary>Pozos de arenas movedizas (mapa del desierto).</summary>
        public static readonly Vec2[] Pits = { new Vec2(0, -3f), new Vec2(0, 3f) };
        public const float PitRadius = 1.2f, GeyserRadius = 1.3f;
        bool _fury;
        /// <summary>A partir de FuryTime todo el daño crece para que la batalla acabe.</summary>
        public float FuryMul => Time < FuryTime ? 1f : 1f + (Time - FuryTime) / 4f;

        public readonly List<BUnit> Units = new List<BUnit>();
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly List<BEvent> Events = new List<BEvent>();
        public readonly List<SpellCast> Spells = new List<SpellCast>();
        readonly List<Impact> _impacts = new List<Impact>();
        readonly List<Roller> _rollers = new List<Roller>();
        readonly Rng _rng;
        int _nextId, _nextProj;
        public float Time;
        public bool Over;
        public Team? Winner;

        public Battle(Loadout player, Loadout enemy, int seed, MapId map = MapId.Pradera, LeaderId? playerLeader = null, LeaderId? enemyLeader = null)
        {
            _rng = new Rng(seed);
            Map = map;
            FuryTime = map == MapId.Ciudadela ? 18f : 28f;
            Leaders[0] = playerLeader;
            Leaders[1] = enemyLeader;
            Deploy(Team.Player, player);
            Deploy(Team.Enemy, enemy);
            // hechizos de inicio
            foreach (var s in Spells)
                if (s.At <= 0) FireSpell(s);
        }

        public BUnit Get(int id)
        {
            foreach (var u in Units) if (u.Id == id) return u;
            return null;
        }

        public IEnumerable<BUnit> AliveOf(Team t)
        {
            foreach (var u in Units) if (u.Alive && u.Team == t) yield return u;
        }

        public int CountAlive(Team t)
        {
            int n = 0;
            foreach (var u in Units) if (u.Alive && u.Team == t) n++;
            return n;
        }

        void Emit(BEvent e) => Events.Add(e);

        // ------------------------------------------------------------------ despliegue
        void Deploy(Team team, Loadout lo)
        {
            float side = team == Team.Player ? -1 : 1;
            var front = new List<Slot>();
            var back = new List<Slot>();
            foreach (var s in lo.Slots)
            {
                if (s == null) continue;
                var d = Cards.Get(s.Id);
                if (d.IsSpell)
                {
                    float at = s.Id == CardId.LluviaMeteoros ? 4f : s.Id == CardId.Ventisca || s.Id == CardId.Tronco ? 3f : s.Id == CardId.Barril ? 2f : s.Id == CardId.BombaHielo ? 2.5f : 0f;
                    Spells.Add(new SpellCast { Team = team, Card = s.Id, Stars = s.Stars, At = at });
                    continue;
                }
                bool isFront = d.Role == Role.Tanque || d.Role == Role.Luchador || d.Role == Role.Asesino;
                (isFront ? front : back).Add(s);
            }
            Place(team, lo, front, side * 2.4f);
            Place(team, lo, back, side * 5.4f);
        }

        void Place(Team team, Loadout lo, List<Slot> row, float x)
        {
            for (int i = 0; i < row.Count; i++)
            {
                float y = row.Count == 1 ? 0 : -3.6f + 7.2f * i / (row.Count - 1);
                int n = Math.Max(1, Cards.Get(row[i].Id).Count);
                for (int k = 0; k < n; k++)
                {
                    // las cartas de grupo reparten sus unidades alrededor del hueco
                    float oy = n == 1 ? 0 : (k - (n - 1) / 2f) * (n >= 4 ? 0.8f : 1.0f);
                    float ox = n == 1 ? 0 : (k % 2 == 0 ? 0 : 0.5f) * (team == Team.Player ? -1 : 1);
                    var u = MakeUnit(team, row[i].Id, row[i].Stars, Clamp(new Vec2(x + ox, y + oy)), false);
                    ApplySynergies(u, lo);
                }
            }
        }

        BUnit MakeUnit(Team team, CardId id, int stars, Vec2 pos, bool summon)
        {
            var d = Cards.Get(id);
            float s = Cards.StarMul[stars];
            var u = new BUnit
            {
                Id = _nextId++, Team = team, Card = id, Def = d, Stars = stars, Pos = pos,
                MaxHp = d.Hp * s, Atk = d.Atk * s, AtkSpeed = d.AtkSpeed, Range = d.Range, Speed = d.Speed,
                ManaMax = d.ManaMax, Summon = summon, Facing = team == Team.Player ? 1 : -1,
            };
            u.Hp = u.MaxHp;
            u.AtkCd = 0.25f + _rng.Value() * 0.4f;
            Units.Add(u);
            Emit(new BEvent { Kind = summon ? BEv.Summon : BEv.Spawn, Unit = u.Id, Pos = pos, Card = id });
            return u;
        }

        static void ApplySynergies(BUnit u, Loadout lo)
        {
            foreach (Faction f in Enum.GetValues(typeof(Faction)))
            {
                int lv = Cards.SynergyLevel(lo.FactionCount(f));
                if (lv == 0) continue;
                switch (f)
                {
                    case Faction.Llama: u.Atk *= lv == 1 ? 1.15f : 1.35f; break;
                    case Faction.Raiz: u.MaxHp *= lv == 1 ? 1.2f : 1.45f; u.Hp = u.MaxHp; break;
                    case Faction.Escarcha: u.SlowOnHit = lv == 1 ? 0.2f : 0.4f; break;
                    case Faction.Sombra: u.Lifesteal += lv == 1 ? 0.15f : 0.35f; break;
                }
            }
            if (u.Card == CardId.Espectro) u.Lifesteal += 0.15f;
            if (u.Card == CardId.Murcielagos) u.Lifesteal += 0.3f;
        }

        // ------------------------------------------------------------------ bucle
        public void Step()
        {
            if (Over) return;
            float dt = Dt;
            Time += dt;

            if (!_fury && Time >= FuryTime) { _fury = true; Emit(new BEvent { Kind = BEv.Fury }); }
            foreach (var s in Spells)
                if (!s.Fired && Time >= s.At) FireSpell(s);
            for (int i = 0; i < 2; i++)
                if (_powerQueued[i]) { _powerQueued[i] = false; FirePower((Team)i); }
            UpdateHazards();

            for (int i = _impacts.Count - 1; i >= 0; i--)
            {
                var im = _impacts[i];
                if (Time < im.At) continue;
                _impacts.RemoveAt(i);
                Emit(new BEvent { Kind = BEv.SpellImpact, Pos = im.Pos, Radius = im.Radius, Card = im.Card, Amount = (int)im.Damage });
                AreaDamage(null, im.Team.Other(), im.Pos, im.Radius, im.Damage);
                if (im.Freeze > 0)
                    foreach (var e in Units.ToArray())
                        if (e.Alive && e.Team != im.Team && Vec2.Dist(e.Pos, im.Pos) <= im.Radius + e.Radius) Stun(e, im.Freeze, true);
            }

            // la lista puede crecer (invocaciones) mientras se recorre
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.Alive) continue;
                Tick(u, dt);
            }
            Separate(dt);
            UpdateProjectiles(dt);
            UpdateRollers(dt);
            CheckEnd();
        }

        void Tick(BUnit u, float dt)
        {
            if (u.ShieldT > 0) { u.ShieldT -= dt; if (u.ShieldT <= 0) u.Shield = 0; }
            if (u.SlowT > 0) { u.SlowT -= dt; if (u.SlowT <= 0) u.SlowAmt = 0; }
            if (u.HasteT > 0) u.HasteT -= dt;
            if (u.PowerBuffT > 0) { u.PowerBuffT -= dt; if (u.PowerBuffT <= 0) u.AtkMul /= 1.5f; }
            if (u.TauntT > 0) u.TauntT -= dt;
            if (u.BurnT > 0)
            {
                u.BurnT -= dt;
                u.BurnTick -= dt;
                if (u.BurnTick <= 0)
                {
                    u.BurnTick = 0.5f;
                    Damage(null, u, u.BurnDps * 0.5f, false, true);
                    if (!u.Alive) return;
                }
            }
            if (u.StunT > 0)
            {
                u.StunT -= dt;
                if (u.StunT <= 0) u.Frozen = false;
                return;
            }

            // salto de la asesina a la retaguardia
            if (u.Card == CardId.Asesina && !u.Leaped && Time > 0.5f)
            {
                u.Leaped = true;
                BUnit far = null;
                foreach (var e in AliveOf(u.Team.Other()))
                    if (far == null || Math.Abs(e.Pos.X) > Math.Abs(far.Pos.X)) far = e;
                if (far != null)
                {
                    var from = u.Pos;
                    float behind = far.Team == Team.Enemy ? 0.9f : -0.9f;
                    u.Pos = Clamp(new Vec2(far.Pos.X + behind, far.Pos.Y));
                    u.Target = far.Id;
                    u.Facing = far.Pos.X < u.Pos.X ? -1 : 1;
                    Emit(new BEvent { Kind = BEv.Leap, Unit = u.Id, Pos = from, Pos2 = u.Pos });
                    return;
                }
            }

            var t = PickTarget(u, dt);
            if (t == null) return;
            if (t.Pos.X != u.Pos.X) u.Facing = t.Pos.X < u.Pos.X ? -1 : 1;
            float dist = Vec2.Dist(u.Pos, t.Pos) - t.Radius;
            if (dist > u.Range)
            {
                float sp = u.Speed * (1 - u.SlowAmt);
                if (Map == MapId.Tundra) sp *= 0.8f;
                if (Map == MapId.Desierto && InPit(u.Pos)) sp *= 0.5f;
                var dir = (t.Pos - u.Pos).Normalized;
                u.Pos = Clamp(u.Pos + dir * (sp * dt));
                return;
            }

            float haste = u.HasteT > 0 ? 1.35f : 1f;
            u.AtkCd -= dt * haste * (1 - u.SlowAmt * 0.5f);
            if (u.AtkCd > 0) return;
            u.AtkCd = 1f / u.AtkSpeed;
            Attack(u, t);
            if (u.ManaMax > 0 && u.Alive)
            {
                u.Mana += 12;
                if (u.Mana >= u.ManaMax) { u.Mana = 0; Cast(u, t); }
            }
        }

        BUnit PickTarget(BUnit u, float dt)
        {
            var cur = u.Target >= 0 ? Get(u.Target) : null;
            u.RetargetT -= dt;
            bool keep = cur != null && cur.Alive && (u.Card == CardId.Asesina || u.RetargetT > 0);
            if (keep) return cur;
            u.RetargetT = 0.6f;
            BUnit best = null;
            float bd = float.MaxValue;
            foreach (var e in Units)
            {
                if (!e.Alive || e.Team == u.Team) continue;
                float d = Vec2.Dist(u.Pos, e.Pos);
                if (e.TauntT > 0 && d < 3.5f) d -= 100;
                if (d < bd) { bd = d; best = e; }
            }
            u.Target = best?.Id ?? -1;
            return best;
        }

        static Vec2 Clamp(Vec2 p) =>
            new Vec2(Math.Max(-HalfW, Math.Min(HalfW, p.X)), Math.Max(-HalfH, Math.Min(HalfH, p.Y)));

        void Separate(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var a = Units[i];
                if (!a.Alive) continue;
                for (int j = i + 1; j < Units.Count; j++)
                {
                    var b = Units[j];
                    if (!b.Alive) continue;
                    var d = b.Pos - a.Pos;
                    float min = a.Radius + b.Radius;
                    float l = d.Length;
                    if (l >= min) continue;
                    var n = l < 1e-4f ? new Vec2(0, a.Id < b.Id ? 1 : -1) : d * (1f / l);
                    float push = (min - l) * 0.5f;
                    a.Pos = Clamp(a.Pos - n * push);
                    b.Pos = Clamp(b.Pos + n * push);
                }
            }
        }

        // ------------------------------------------------------------------ ataques
        void Attack(BUnit u, BUnit t)
        {
            Emit(new BEvent { Kind = BEv.Attack, Unit = u.Id, Target = t.Id, Pos = u.Pos, Pos2 = t.Pos });
            float dmg = u.Atk * u.AtkMul;
            if (u.Def.IsRanged)
            {
                var kind = u.Card switch
                {
                    CardId.Piromante => ProjKind.Ember,
                    CardId.ArqueraGlacial => ProjKind.Arrow,
                    CardId.BrujaEscarcha => ProjKind.IceShard,
                    CardId.Druida => ProjKind.Leaf,
                    CardId.Ballesteros => ProjKind.Bolt,
                    _ => ProjKind.Shadow,
                };
                Shoot(u, t, kind, dmg, 0, 0, 0);
            }
            else Damage(u, t, dmg, false);
        }

        void Shoot(BUnit u, BUnit t, ProjKind kind, float dmg, float aoe, float slow, float slowTime)
        {
            var p = new Projectile
            {
                Id = _nextProj++, Source = u.Id, Target = t.Id, Team = u.Team, Pos = u.Pos + new Vec2(0.3f * u.Facing, 0),
                Dest = t.Pos, Speed = kind == ProjKind.Fireball ? 8f : 12f, Damage = dmg, Aoe = aoe, Kind = kind,
                SlowAmt = slow, SlowTime = slowTime,
            };
            Projectiles.Add(p);
            Emit(new BEvent { Kind = BEv.Projectile, Unit = u.Id, Target = t.Id, Amount = p.Id, Pos = p.Pos, Pos2 = t.Pos, Proj = kind });
        }

        void UpdateProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                var t = Get(p.Target);
                if (t != null && t.Alive) p.Dest = t.Pos;
                var d = p.Dest - p.Pos;
                float step = p.Speed * dt;
                if (d.Length > step + 0.05f) { p.Pos = p.Pos + d.Normalized * step; continue; }
                p.Pos = p.Dest;
                p.Done = true;
                Projectiles.RemoveAt(i);
                Emit(new BEvent { Kind = BEv.ProjectileEnd, Amount = p.Id, Pos = p.Pos, Proj = p.Kind, Radius = p.Aoe });
                var src = Get(p.Source);
                if (p.Aoe > 0) AreaDamage(src, p.Team.Other(), p.Pos, p.Aoe, p.Damage);
                else if (t != null && t.Alive)
                {
                    Damage(src, t, p.Damage, p.Kind == ProjKind.FrostArrow);
                    if (p.SlowAmt > 0 && t.Alive) Slow(t, p.SlowAmt, p.SlowTime);
                    if (p.Kind == ProjKind.Bolt && t.Alive && src != null) Burn(t, 2f, 9 * src.S);
                }
            }
        }

        void AreaDamage(BUnit src, Team victims, Vec2 at, float radius, float dmg)
        {
            foreach (var e in Units.ToArray())
                if (e.Alive && e.Team == victims && Vec2.Dist(e.Pos, at) <= radius + e.Radius)
                    Damage(src, e, dmg, true);
        }

        public void Damage(BUnit src, BUnit t, float amount, bool big, bool dot = false)
        {
            if (!t.Alive || amount <= 0) return;
            amount *= FuryMul;
            float absorbed = 0;
            if (t.Shield > 0)
            {
                absorbed = Math.Min(t.Shield, amount);
                t.Shield -= absorbed;
                amount -= absorbed;
            }
            t.Hp -= amount;
            if (!dot && t.ManaMax > 0) t.Mana = Math.Min(t.ManaMax, t.Mana + 5);
            if (src != null)
            {
                src.DamageDealt += amount + absorbed;
                if (src.Lifesteal > 0 && src.Alive && amount > 0) Heal(src, src, amount * src.Lifesteal, true);
                if (src.SlowOnHit > 0 && !dot && t.Hp > 0) Slow(t, src.SlowOnHit, 1.5f);
            }
            bool lethal = t.Hp <= 0;
            Emit(new BEvent
            {
                Kind = BEv.Hit, Unit = src?.Id ?? -1, Target = t.Id, Amount = (int)Math.Round(amount + absorbed), Pos = t.Pos,
                Big = big, Lethal = lethal, Status = dot ? StatusFx.Burn : StatusFx.Stun, Radius = absorbed,
            });
            if (lethal) Kill(t, src);
        }

        void Kill(BUnit t, BUnit src)
        {
            t.Alive = false;
            t.Hp = 0;
            if (src != null) src.Kills++;
            Emit(new BEvent { Kind = BEv.Death, Unit = t.Id, Pos = t.Pos, Card = t.Card });
            if (t.Card == CardId.Diablillo)
            {
                float dmg = 140 * t.S;
                Emit(new BEvent { Kind = BEv.Explode, Unit = t.Id, Pos = t.Pos, Radius = 1.7f, Amount = (int)dmg });
                AreaDamage(t, t.Team.Other(), t.Pos, 1.7f, dmg);
            }
        }

        void Heal(BUnit src, BUnit t, float amount, bool quiet = false)
        {
            if (!t.Alive || amount <= 0) return;
            float real = Math.Min(amount, t.MaxHp - t.Hp);
            t.Hp += real;
            if (src != null) src.Healing += real;
            if (real >= 1 && (!quiet || real >= 15))
                Emit(new BEvent { Kind = BEv.Heal, Unit = src?.Id ?? -1, Target = t.Id, Amount = (int)Math.Round(real), Pos = t.Pos, Big = !quiet });
        }

        void Slow(BUnit t, float amt, float time)
        {
            bool fresh = t.SlowT <= 0;
            t.SlowAmt = Math.Max(t.SlowAmt, amt);
            t.SlowT = Math.Max(t.SlowT, time);
            if (fresh) Emit(new BEvent { Kind = BEv.Status, Target = t.Id, Status = StatusFx.Slow, Duration = time, Pos = t.Pos });
        }

        void Burn(BUnit t, float time, float dps)
        {
            bool fresh = t.BurnT <= 0;
            t.BurnT = Math.Max(t.BurnT, time);
            t.BurnDps = Math.Max(t.BurnDps, dps);
            if (fresh) { t.BurnTick = 0.5f; Emit(new BEvent { Kind = BEv.Status, Target = t.Id, Status = StatusFx.Burn, Duration = time, Pos = t.Pos }); }
        }

        void Stun(BUnit t, float time, bool freeze)
        {
            t.StunT = Math.Max(t.StunT, time);
            t.Frozen |= freeze;
            Emit(new BEvent { Kind = BEv.Status, Target = t.Id, Status = freeze ? StatusFx.Freeze : StatusFx.Stun, Duration = time, Pos = t.Pos });
        }

        // ------------------------------------------------------------------ habilidades
        void Cast(BUnit u, BUnit t)
        {
            float s = u.S;
            Emit(new BEvent { Kind = BEv.Cast, Unit = u.Id, Target = t.Id, Card = u.Card, Pos = u.Pos, Pos2 = t.Pos });
            switch (u.Card)
            {
                case CardId.GuardianRoca:
                    u.Shield += 350 * s;
                    u.ShieldT = 4f;
                    u.TauntT = 4f;
                    Emit(new BEvent { Kind = BEv.Shield, Target = u.Id, Amount = (int)(350 * s), Pos = u.Pos, Duration = 4f });
                    Emit(new BEvent { Kind = BEv.Status, Target = u.Id, Status = StatusFx.Taunt, Duration = 4f, Pos = u.Pos });
                    break;
                case CardId.Druida:
                {
                    BUnit low = null;
                    foreach (var a in AliveOf(u.Team)) if (low == null || a.HpRatio < low.HpRatio) low = a;
                    foreach (var a in AliveOf(u.Team)) Heal(u, a, a == low ? 240 * s : 60 * s);
                    break;
                }
                case CardId.LoboAlba:
                    foreach (var a in AliveOf(u.Team))
                    {
                        a.HasteT = 4f;
                        Emit(new BEvent { Kind = BEv.Status, Target = a.Id, Status = StatusFx.Haste, Duration = 4f, Pos = a.Pos });
                    }
                    break;
                case CardId.CaballeroBrasa:
                    foreach (var e in Units.ToArray())
                        if (e.Alive && e.Team != u.Team && Vec2.Dist(e.Pos, u.Pos) <= 1.9f + e.Radius)
                        {
                            Damage(u, e, 150 * s, true);
                            if (e.Alive)
                            {
                                e.BurnT = 3f; e.BurnDps = 22 * s; e.BurnTick = 0.5f;
                                Emit(new BEvent { Kind = BEv.Status, Target = e.Id, Status = StatusFx.Burn, Duration = 3f, Pos = e.Pos });
                            }
                        }
                    break;
                case CardId.Piromante:
                    Shoot(u, t, ProjKind.Fireball, 230 * s, 1.5f, 0, 0);
                    break;
                case CardId.ArqueraGlacial:
                {
                    var list = new List<BUnit>(AliveOf(u.Team.Other()));
                    _rng.Shuffle(list);
                    list.Remove(t);
                    list.Insert(0, t);
                    for (int i = 0; i < Math.Min(3, list.Count); i++) Shoot(u, list[i], ProjKind.FrostArrow, 120 * s, 0, 0.3f, 2f);
                    break;
                }
                case CardId.GolemHielo:
                    Emit(new BEvent { Kind = BEv.Explode, Unit = u.Id, Pos = u.Pos, Radius = 2.2f, Card = u.Card });
                    foreach (var e in Units.ToArray())
                        if (e.Alive && e.Team != u.Team && Vec2.Dist(e.Pos, u.Pos) <= 2.2f + e.Radius)
                        {
                            Damage(u, e, 90 * s, true);
                            if (e.Alive) Stun(e, 1.5f, false);
                        }
                    break;
                case CardId.BrujaEscarcha:
                {
                    BUnit best = null;
                    foreach (var e in AliveOf(u.Team.Other())) if (best == null || e.Atk * e.AtkSpeed > best.Atk * best.AtkSpeed) best = e;
                    if (best == null) break;
                    Damage(u, best, 120 * s, true);
                    if (best.Alive) Stun(best, 2.5f, true);
                    break;
                }
                case CardId.Asesina:
                    Damage(u, t, (t.HpRatio < 0.4f ? 460 : 230) * s, true);
                    break;
                case CardId.Nigromante:
                    for (int k = 0; k < 2; k++)
                    {
                        var p = Clamp(u.Pos + new Vec2(0.9f * u.Facing, k == 0 ? -0.8f : 0.8f));
                        var sk = MakeUnit(u.Team, CardId.Esqueleto, u.Stars, p, true);
                        sk.Facing = u.Facing;
                    }
                    break;
                case CardId.Espectro:
                {
                    float before = t.Hp;
                    Damage(u, t, 160 * s, true);
                    Heal(u, u, 160 * s);
                    break;
                }
            }
        }

        void FireSpell(SpellCast sc)
        {
            sc.Fired = true;
            float s = Cards.StarMul[sc.Stars];
            var d = Cards.Get(sc.Card);
            Emit(new BEvent { Kind = BEv.Spell, Card = sc.Card, Amount = sc.Stars, Pos = new Vec2(sc.Team == Team.Player ? -4 : 4, 0), Unit = (int)sc.Team });
            switch (sc.Card)
            {
                case CardId.Bendicion:
                    foreach (var a in AliveOf(sc.Team))
                    {
                        float mul = 1 + 0.25f * sc.Stars;
                        a.MaxHp *= mul; a.Hp *= mul;
                        Emit(new BEvent { Kind = BEv.Status, Target = a.Id, Status = StatusFx.Blessing, Pos = a.Pos, Duration = 1 });
                    }
                    break;
                case CardId.Maldicion:
                    foreach (var e in AliveOf(sc.Team.Other()))
                    {
                        e.AtkMul *= 1 - Math.Min(0.5f, 0.18f * sc.Stars);
                        Emit(new BEvent { Kind = BEv.Status, Target = e.Id, Status = StatusFx.Curse, Pos = e.Pos, Duration = 1 });
                    }
                    break;
                case CardId.Ventisca:
                    foreach (var e in new List<BUnit>(AliveOf(sc.Team.Other())))
                    {
                        Damage(null, e, d.Atk * s, true);
                        if (e.Alive) Slow(e, 0.5f, 4f);
                    }
                    break;
                case CardId.Barril:
                case CardId.BombaHielo:
                {
                    var foes = new List<BUnit>(AliveOf(sc.Team.Other()));
                    if (foes.Count == 0) break;
                    var dense = Densest(foes);
                    float r = sc.Card == CardId.Barril ? 1.8f : 1.7f;
                    _impacts.Add(new Impact { Team = sc.Team, Pos = dense.Pos, At = Time + 0.7f, Damage = d.Atk * s, Radius = r, Card = sc.Card,
                        Freeze = sc.Card == CardId.BombaHielo ? 1.4f + 0.5f * sc.Stars : 0 });
                    Emit(new BEvent { Kind = BEv.Status, Pos = dense.Pos, Pos2 = new Vec2(sc.Team == Team.Player ? -HalfW : HalfW, 0), Status = StatusFx.Burn,
                        Duration = 0.7f, Card = sc.Card, Target = -1, Big = true, Radius = r });
                    break;
                }
                case CardId.Tronco:
                {
                    var foes = new List<BUnit>(AliveOf(sc.Team.Other()));
                    if (foes.Count == 0) break;
                    // el carril (posición a lo ancho) donde más enemigos hay
                    float lane = 0; int bestN = -1;
                    for (float y = -HalfH + 1; y <= HalfH - 1; y += 0.5f)
                    {
                        int n = 0;
                        foreach (var f in foes) if (Math.Abs(f.Pos.Y - y) <= RollerHalf) n++;
                        if (n > bestN || (n == bestN && Math.Abs(y) < Math.Abs(lane))) { bestN = n; lane = y; }
                    }
                    float dir = sc.Team == Team.Player ? 1 : -1;
                    var r = new Roller { Team = sc.Team, Pos = new Vec2(-dir * HalfW, lane), Dir = dir, Damage = d.Atk * s, Stars = sc.Stars };
                    _rollers.Add(r);
                    Emit(new BEvent { Kind = BEv.Status, Pos = r.Pos, Pos2 = new Vec2(dir * HalfW, lane), Status = StatusFx.Stun,
                        Duration = 2 * HalfW / RollerSpeed, Card = sc.Card, Target = -1, Big = true, Radius = RollerHalf });
                    break;
                }
                case CardId.LluviaMeteoros:
                {
                    var foes = new List<BUnit>(AliveOf(sc.Team.Other()));
                    if (foes.Count == 0) break;
                    // el primero cae sobre el grupo más denso; los demás, sobre enemigos al azar
                    var dense = Densest(foes);
                    for (int k = 0; k < 3; k++)
                    {
                        var target = k == 0 ? dense : _rng.Pick(foes);
                        var at = target.Pos + new Vec2(_rng.Range(-0.3f, 0.3f), _rng.Range(-0.3f, 0.3f));
                        _impacts.Add(new Impact { Team = sc.Team, Pos = at, At = Time + 0.6f + k * 0.25f, Damage = d.Atk * s, Radius = 1.6f, Card = sc.Card });
                        Emit(new BEvent { Kind = BEv.Status, Pos = at, Status = StatusFx.Burn, Duration = 0.6f + k * 0.25f, Card = sc.Card, Target = -1, Big = true });
                    }
                    break;
                }
            }
        }

        static BUnit Densest(List<BUnit> foes)
        {
            BUnit dense = foes[0];
            int bestN = -1;
            foreach (var f in foes)
            {
                int n = 0;
                foreach (var g in foes) if (Vec2.Dist(f.Pos, g.Pos) < 1.8f) n++;
                if (n > bestN) { bestN = n; dense = f; }
            }
            return dense;
        }

        // ------------------------------------------------------------------ tronco rodante
        public const float RollerSpeed = 7f, RollerHalf = 1.2f;

        void UpdateRollers(float dt)
        {
            for (int i = _rollers.Count - 1; i >= 0; i--)
            {
                var r = _rollers[i];
                r.Pos = new Vec2(r.Pos.X + r.Dir * RollerSpeed * dt, r.Pos.Y);
                foreach (var e in Units.ToArray())
                {
                    if (!e.Alive || e.Team == r.Team || r.Hit.Contains(e.Id)) continue;
                    if (Math.Abs(e.Pos.X - r.Pos.X) > 0.5f || Math.Abs(e.Pos.Y - r.Pos.Y) > RollerHalf + e.Radius) continue;
                    r.Hit.Add(e.Id);
                    Damage(null, e, r.Damage, true);
                    if (!e.Alive) continue;
                    e.Pos = Clamp(new Vec2(e.Pos.X + r.Dir * 1.2f, e.Pos.Y));
                    Stun(e, 0.4f + 0.2f * r.Stars, false);
                }
                if (Math.Abs(r.Pos.X) > HalfW + 0.5f) _rollers.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ mapas
        public static bool InPit(Vec2 p)
        {
            foreach (var c in Pits) if (Vec2.Dist(p, c) < PitRadius) return true;
            return false;
        }

        void UpdateHazards()
        {
            if (Map != MapId.Volcan) return;
            if (Time >= _nextGeyser)
            {
                _nextGeyser += 6f;
                for (int k = 0; k < 2; k++)
                {
                    // un géiser cerca de donde más se pelea y otro al azar
                    Vec2 at;
                    var alive = new List<BUnit>();
                    foreach (var u in Units) if (u.Alive) alive.Add(u);
                    if (k == 0 && alive.Count > 0) { var c = _rng.Pick(alive).Pos; at = new Vec2(c.X + _rng.Range(-1f, 1f), c.Y + _rng.Range(-1f, 1f)); }
                    else at = new Vec2(_rng.Range(-3.5f, 3.5f), _rng.Range(-HalfH + 1, HalfH - 1));
                    at = Clamp(at);
                    _geysers.Add((at, Time + 1.2f));
                    Emit(new BEvent { Kind = BEv.HazardWarn, Pos = at, Radius = GeyserRadius, Duration = 1.2f });
                }
            }
            for (int i = _geysers.Count - 1; i >= 0; i--)
            {
                if (Time < _geysers[i].at) continue;
                var g = _geysers[i].pos;
                _geysers.RemoveAt(i);
                Emit(new BEvent { Kind = BEv.HazardHit, Pos = g, Radius = GeyserRadius, Amount = 140 });
                foreach (var e in Units.ToArray())
                    if (e.Alive && Vec2.Dist(e.Pos, g) <= GeyserRadius + e.Radius)
                    {
                        Damage(null, e, 140, true);
                        if (e.Alive) Burn(e, 2f, 15);
                    }
            }
        }

        // ------------------------------------------------------------------ poderes de los líderes
        public bool CanPower(Team t) => Leaders[(int)t].HasValue && !PowerUsed[(int)t] && Time >= PowerReady && !Over;

        /// <summary>Pide usar el poder: se aplica al empezar el siguiente paso (así las partidas en red siguen iguales).</summary>
        public bool QueuePower(Team t)
        {
            if (!CanPower(t)) return false;
            PowerUsed[(int)t] = true;
            _powerQueued[(int)t] = true;
            return true;
        }

        public int DensestCount(Team victims, float radius)
        {
            int best = 0;
            foreach (var f in AliveOf(victims))
            {
                int n = 0;
                foreach (var g in AliveOf(victims)) if (Vec2.Dist(f.Pos, g.Pos) <= radius) n++;
                best = Math.Max(best, n);
            }
            return best;
        }

        public bool InRangeOfTarget(BUnit u)
        {
            var t = u.Target >= 0 ? Get(u.Target) : null;
            return t != null && t.Alive && Vec2.Dist(u.Pos, t.Pos) - t.Radius <= u.Range + 0.3f;
        }

        void FirePower(Team team)
        {
            var leader = Leaders[(int)team];
            if (!leader.HasValue) return;
            var foes = new List<BUnit>(AliveOf(team.Other()));
            var allies = new List<BUnit>(AliveOf(team));
            Vec2 center = foes.Count > 0 ? Densest(foes).Pos : new Vec2(0, 0);
            Emit(new BEvent { Kind = BEv.Power, Unit = (int)team, Amount = (int)leader.Value, Pos = center });
            switch (leader.Value)
            {
                case LeaderId.Ayla:
                    foreach (var e in foes)
                        if (Vec2.Dist(e.Pos, center) <= 3.1f + e.Radius)
                        {
                            Damage(null, e, 230, true);
                            if (e.Alive) Stun(e, 2.5f, false);
                        }
                    break;
                case LeaderId.Bruno:
                    foreach (var a in allies)
                    {
                        a.AtkMul *= 1.5f;
                        a.HasteT = Math.Max(a.HasteT, 5f);
                        a.PowerBuffT = 5f;
                        Emit(new BEvent { Kind = BEv.Status, Target = a.Id, Status = StatusFx.Haste, Duration = 5f, Pos = a.Pos });
                    }
                    break;
                case LeaderId.Nerea:
                    foreach (var e in foes)
                    {
                        Damage(null, e, 115, true);
                        if (!e.Alive) continue;
                        Slow(e, 0.6f, 4f);
                        if (Vec2.Dist(e.Pos, center) <= 2f + e.Radius) Stun(e, 1.5f, true);
                    }
                    break;
                case LeaderId.Vex:
                {
                    float x = team == Team.Player ? -2.4f : 2.4f;
                    var front = allies.Count > 0 ? allies[0].Pos.X : x;
                    foreach (var a in allies) front = team == Team.Player ? Math.Max(front, a.Pos.X) : Math.Min(front, a.Pos.X);
                    for (int k = 0; k < 3; k++)
                    {
                        var sk = MakeUnit(team, CardId.Esqueleto, 2, Clamp(new Vec2(front, (k - 1) * 1.6f + center.Y * 0.3f)), true);
                        sk.Facing = team == Team.Player ? 1 : -1;
                    }
                    break;
                }
                case LeaderId.Sol:
                    foreach (var a in allies)
                    {
                        Heal(null, a, a.MaxHp * 0.4f);
                        a.Shield += a.MaxHp * 0.15f;
                        a.ShieldT = Math.Max(a.ShieldT, 4f);
                        Emit(new BEvent { Kind = BEv.Status, Target = a.Id, Status = StatusFx.Blessing, Duration = 1f, Pos = a.Pos });
                    }
                    break;
                case LeaderId.Tormenta:
                {
                    foes.Sort((p, q) => (q.Hp).CompareTo(p.Hp));
                    for (int k = 0; k < 6 && foes.Count > 0; k++)
                    {
                        var e = foes[k % foes.Count];
                        if (!e.Alive) continue;
                        Emit(new BEvent { Kind = BEv.Lightning, Pos = e.Pos, Target = e.Id, Unit = k });
                        Damage(null, e, 170, true);
                        if (e.Alive) Stun(e, 0.6f, false);
                    }
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ final
        void CheckEnd()
        {
            int p = CountAlive(Team.Player), e = CountAlive(Team.Enemy);
            if (p > 0 && e > 0 && Time < MaxTime) return;
            Over = true;
            if (p > 0 && e == 0) Winner = Team.Player;
            else if (e > 0 && p == 0) Winner = Team.Enemy;
            else if (p > 0 && e > 0)
            {
                // tiempo agotado: gana quien conserve más vida en proporción
                float hp = 0, he = 0;
                foreach (var u in Units)
                    if (u.Alive) { if (u.Team == Team.Player) hp += u.HpRatio; else he += u.HpRatio; }
                if (Math.Abs(hp - he) > 0.05f) Winner = hp > he ? Team.Player : Team.Enemy;
            }
            Emit(new BEvent { Kind = BEv.End, Amount = Winner.HasValue ? (int)Winner.Value : -1 });
        }

        /// <summary>Simula la batalla entera de golpe (pruebas e IA).</summary>
        public void RunToEnd()
        {
            int guard = 0;
            while (!Over && guard++ < 100000) Step();
        }
    }
}
