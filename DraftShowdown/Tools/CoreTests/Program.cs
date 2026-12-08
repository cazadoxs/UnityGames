using System;
using System.Collections.Generic;
using System.Linq;
using DraftShowdown.Core;

static class Program
{
    static int failures, checks;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { failures++; Console.WriteLine("  FALLO: " + what); }
    }

    static Terrain[,] Open() => new Terrain[Battle.W, Battle.H];

    /// <summary>Batalla de prueba con unidades colocadas a mano.</summary>
    static Battle Setup(Terrain[,] map, (HeroId h, Pos p)[] blue, (HeroId h, Pos p)[] red, Team first = Team.Blue)
    {
        var b = new Battle(map, blue.Select(x => x.h).ToList(), red.Select(x => x.h).ToList(), first);
        for (int i = 0; i < blue.Length; i++) b.Units[i].Pos = blue[i].p;
        for (int i = 0; i < red.Length; i++) b.Units[blue.Length + i].Pos = red[i].p;
        return b;
    }

    static int Main()
    {
        Console.WriteLine("Draft Showdown: pruebas del núcleo");
        Maps(); DraftRules(); Mechanics(); AiMatches();
        Console.WriteLine($"{checks - failures}/{checks} comprobaciones correctas");
        return failures == 0 ? 0 : 1;
    }

    static void Maps()
    {
        Console.WriteLine("- Mapas");
        for (int seed = 0; seed < 500; seed++)
        {
            var m = MapGen.Generate(seed);
            bool sym = true;
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                {
                    var mp = Battle.Mirror(new Pos(x, y));
                    if (m[x, y] != m[mp.X, mp.Y]) sym = false;
                }
            Check(sym, $"mapa {seed} simétrico");
            Check(MapGen.Connected(m), $"mapa {seed} conectado");
            foreach (var s in Battle.BlueSpawns)
            {
                Check(m[s.X, s.Y] == Terrain.Grass || m[s.X, s.Y] == Terrain.Bush, $"mapa {seed} salida {s}");
            }
        }
    }

    static void DraftRules()
    {
        Console.WriteLine("- Draft");
        var d = new Draft(Team.Blue);
        Check(d.Current.Action == DraftAction.Ban && d.Current.Team == Team.Blue, "empieza bloqueando el primero");
        Check(d.Choose(HeroId.Golem), "bloquear gólem");
        Check(!d.Choose(HeroId.Golem), "no se puede repetir un bloqueado");
        Check(d.Choose(HeroId.Bardo), "rojo bloquea");
        var order = new[] { Team.Blue, Team.Red, Team.Red, Team.Blue, Team.Blue, Team.Red };
        var heroes = new[] { HeroId.Caballero, HeroId.Arquera, HeroId.Piromante, HeroId.Clerigo, HeroId.Picaro, HeroId.Berserker };
        for (int i = 0; i < 6; i++)
        {
            Check(d.Current.Team == order[i] && d.Current.Action == DraftAction.Pick, $"turno de elección {i}");
            d.Choose(heroes[i]);
        }
        Check(d.Done, "draft terminado");
        Check(d.Picks[0].SequenceEqual(new[] { HeroId.Caballero, HeroId.Clerigo, HeroId.Picaro }), "elecciones de azul");
        Check(!d.Choose(HeroId.Lancero), "no se elige tras terminar");

        for (int seed = 0; seed < 200; seed++)
        {
            var rng = new Rng(seed);
            var dd = new Draft(seed % 2 == 0 ? Team.Blue : Team.Red);
            while (!dd.Done) dd.Choose(DraftAI.Choose(dd, (Difficulty)(seed % 3), rng));
            var all = dd.Picks[0].Concat(dd.Picks[1]).Concat(dd.Bans[0]).Concat(dd.Bans[1]).ToList();
            Check(all.Distinct().Count() == 8 && dd.Picks[0].Count == 3 && dd.Picks[1].Count == 3, $"draft IA {seed}");
            if (seed % 3 == 2)
                foreach (var t in dd.Picks)
                    Check(t.Any(h => Heroes.Get(h).IsFrontline), $"draft IA difícil {seed} lleva primera línea");
        }
    }

    static void Mechanics()
    {
        Console.WriteLine("- Mecánicas");
        // daño básico: berserker 8 contra caballero def 3 = 5
        var b = Setup(Open(), new[] { (HeroId.Berserker, new Pos(3, 3)) }, new[] { (HeroId.Caballero, new Pos(4, 3)) });
        var ber = b.Units[0]; var kn = b.Units[1];
        Check(b.AttackDamage(ber, kn) == 4, "daño = ataque - defensa");
        b.Map[4, 3] = Terrain.Bush;
        Check(b.AttackDamage(ber, kn) == 3, "el arbusto da +1 de defensa");
        b.Map[4, 3] = Terrain.Grass;
        Check(b.Attack(ber, kn) && kn.Hp == 26, "ataque quita vida");
        Check(!b.Attack(ber, kn), "no se ataca dos veces");
        Check(!b.Move(ber, new Pos(2, 3)), "no se mueve tras actuar");

        // furia
        ber.Hp = 12; // falta la mitad
        Check(ber.Atk == 7 + 2, "furia +2 a media vida");

        // escudo del caballero y su caducidad
        b = Setup(Open(), new[] { (HeroId.Caballero, new Pos(3, 3)), (HeroId.Arquera, new Pos(2, 3)) },
                         new[] { (HeroId.Berserker, new Pos(4, 3)) });
        kn = b.Units[0]; var arq = b.Units[1]; ber = b.Units[2];
        Check(b.UseAbility(kn, kn.Pos), "muro de escudos");
        Check(kn.Sum(StatusKind.Shield) == 6 && arq.Sum(StatusKind.Shield) == 6, "escudo a sí y al adyacente");
        Check(kn.Cooldown == 3, "recarga puesta");
        b.Wait(arq); b.EndTurn();
        Check(b.Attack(ber, kn) && kn.Hp == 30 && kn.Sum(StatusKind.Shield) == 2, "el escudo absorbe 4");
        b.EndTurn();
        Check(!kn.Has(StatusKind.Shield), "el escudo caduca al empezar tu turno");
        Check(kn.Cooldown == 2, "la recarga baja cada turno");

        // deshacer movimiento
        Check(b.Move(arq, new Pos(1, 3)) && b.UndoMove(arq) && arq.Pos == new Pos(2, 3) && !arq.Moved, "deshacer movimiento");

        // arquera no ataca adyacente
        b = Setup(Open(), new[] { (HeroId.Arquera, new Pos(3, 3)) }, new[] { (HeroId.Golem, new Pos(4, 3)) });
        Check(!b.Attack(b.Units[0], b.Units[1]), "la arquera no ataca cuerpo a cuerpo");

        // no se atraviesan rivales, sí aliados
        b = Setup(Open(), new[] { (HeroId.Picaro, new Pos(0, 3)), (HeroId.Golem, new Pos(1, 3)) },
                         new[] { (HeroId.Golem, new Pos(5, 3)) });
        var reach = b.Reachable(b.Units[0]);
        Check(reach.Contains(new Pos(2, 3)) && !reach.Contains(new Pos(1, 3)), "atraviesa aliados, no termina encima");
        Check(!reach.Contains(new Pos(5, 3)) && !reach.Contains(new Pos(6, 3)) || !reach.Contains(new Pos(5, 3)), "no termina en rivales");

        // quemadura
        b = Setup(Open(), new[] { (HeroId.Piromante, new Pos(2, 3)) }, new[] { (HeroId.Golem, new Pos(4, 3)) });
        var go = b.Units[1];
        Check(b.UseAbility(b.Units[0], go.Pos), "bola de fuego");
        Check(go.Hp == 36 - (7 + 2 - 4) && go.Has(StatusKind.Burn), "daño y quemadura");
        b.EndTurn();
        Check(go.Hp == 31 - 3, "quema al empezar su turno");
        b.EndTurn(); b.EndTurn();
        Check(go.Hp == 28 - 3 && !go.Has(StatusKind.Burn), "quema dos turnos y se apaga");

        // congelar
        b = Setup(Open(), new[] { (HeroId.Criomante, new Pos(2, 3)) }, new[] { (HeroId.Berserker, new Pos(5, 3)) });
        ber = b.Units[1];
        Check(b.UseAbility(b.Units[0], ber.Pos) && ber.Hp == 19, "congelar hace 5 directo");
        b.EndTurn();
        Check(ber.Acted && !b.Move(ber, new Pos(4, 3)), "congelado pierde el turno");
        b.EndTurn(); b.EndTurn();
        Check(!ber.Acted, "luego vuelve a actuar");

        // embestida con empuje bloqueado por roca
        var map = Open(); map[6, 3] = Terrain.Rock;
        b = Setup(map, new[] { (HeroId.Lancero, new Pos(2, 3)) }, new[] { (HeroId.Picaro, new Pos(5, 3)) });
        var lan = b.Units[0]; var pic = b.Units[1];
        Check(b.UseAbility(lan, pic.Pos), "embestida");
        Check(lan.Pos == new Pos(4, 3) && pic.Pos == new Pos(5, 3), "carga hasta el rival y el empuje se bloquea");
        Check(pic.Hp == 20 - (7 + 3 - 1 + 3), "daño extra por chocar");
        // embestida con empuje libre
        b = Setup(Open(), new[] { (HeroId.Lancero, new Pos(2, 3)) }, new[] { (HeroId.Golem, new Pos(5, 3)) });
        Check(b.UseAbility(b.Units[0], new Pos(5, 3)) && b.Units[1].Pos == new Pos(6, 3), "empuje libre");

        // pisotón
        b = Setup(Open(), new[] { (HeroId.Golem, new Pos(4, 3)) },
            new[] { (HeroId.Arquera, new Pos(5, 3)), (HeroId.Piromante, new Pos(4, 4)), (HeroId.Bardo, new Pos(0, 0)) });
        Check(b.UseAbility(b.Units[0], new Pos(4, 3)), "pisotón");
        Check(b.Units[1].Pos == new Pos(6, 3) && b.Units[2].Pos == new Pos(4, 5) && b.Units[1].Hp == 13, "pisotón empuja y daña");

        // lluvia de flechas
        b = Setup(Open(), new[] { (HeroId.Arquera, new Pos(1, 3)) },
            new[] { (HeroId.Golem, new Pos(5, 3)), (HeroId.Bardo, new Pos(5, 4)), (HeroId.Clerigo, new Pos(5, 6)) });
        Check(b.UseAbility(b.Units[0], new Pos(5, 3)), "lluvia");
        Check(b.Units[1].Hp == 31 && b.Units[2].Hp == 15 && b.Units[3].Hp == 22, "lluvia en cruz, daño directo");

        // paso sombrío
        b = Setup(Open(), new[] { (HeroId.Picaro, new Pos(1, 3)) }, new[] { (HeroId.Arquera, new Pos(6, 3)) });
        Check(b.UseAbility(b.Units[0], new Pos(6, 3)) && b.Units[0].Pos.Dist(new Pos(6, 3)) == 1, "paso sombrío salta al lado");
        Check(b.Units[0].Pos == new Pos(7, 3), "cae a la espalda");
        Check(b.Units[1].Hp == 18 - 12, "ataque +5");

        // himno y caducidad
        b = Setup(Open(), new[] { (HeroId.Bardo, new Pos(2, 3)), (HeroId.Berserker, new Pos(3, 4)) },
            new[] { (HeroId.Golem, new Pos(8, 3)) });
        Check(b.UseAbility(b.Units[0], new Pos(2, 3)) && b.Units[1].Atk == 10, "himno +3");
        b.EndTurn(); b.EndTurn();
        Check(b.Units[1].Atk == 10, "dura el turno siguiente");
        b.EndTurn();
        Check(b.Units[1].Atk == 7, "y luego se acaba");

        // curación
        b = Setup(Open(), new[] { (HeroId.Clerigo, new Pos(2, 3)), (HeroId.Golem, new Pos(3, 3)) },
            new[] { (HeroId.Golem, new Pos(8, 3)) });
        b.Units[1].Hp = 10;
        Check(b.UseAbility(b.Units[0], new Pos(3, 3)) && b.Units[1].Hp == 20, "cura 10");

        // victoria y límite de rondas
        b = Setup(Open(), new[] { (HeroId.Berserker, new Pos(3, 3)) }, new[] { (HeroId.Piromante, new Pos(4, 3)) });
        b.Units[1].Hp = 3;
        b.Attack(b.Units[0], b.Units[1]);
        Check(b.Winner == Team.Blue && b.Over, "victoria al eliminar a todos");
        b = Setup(Open(), new[] { (HeroId.Golem, new Pos(0, 0)) }, new[] { (HeroId.Golem, new Pos(9, 6)) });
        b.Units[1].Hp = 35;
        for (int i = 0; i < 100 && !b.Over; i++) b.EndTurn();
        Check(b.Winner == Team.Blue && b.Round == b.MaxRounds, "gana por vida al llegar al límite");
    }

    static void AiMatches()
    {
        Console.WriteLine("- Partidas IA contra IA");
        var heroWins = new Dictionary<HeroId, (int w, int n)>();
        int[] sideWins = new int[3];
        int hardVsEasy = 0, hardVsEasyN = 0;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        int games = 0;
        for (int seed = 0; seed < 240; seed++)
        {
            var diffBlue = (Difficulty)(seed % 3);
            var diffRed = seed % 6 < 3 ? Difficulty.Normal : (Difficulty)(2 - seed % 3);
            var m = new Match(1, diffBlue, seed);
            var rng = new Rng(seed * 13);
            while (!m.Draft.Done)
            {
                var d = m.Draft.Current.Team == Team.Blue ? diffBlue : diffRed;
                m.Draft.Choose(DraftAI.Choose(m.Draft, d, rng));
            }
            var b = m.StartBattle();
            int actions = 0;
            try
            {
                while (!b.Over && actions < 2000)
                {
                    var diff = b.Current == Team.Blue ? diffBlue : diffRed;
                    var p = BattleAI.BestPlan(b, b.Current, diff, rng);
                    if (p == null) b.EndTurn();
                    else BattleAI.Execute(b, p);
                    actions++;
                }
            }
            catch (Exception e)
            {
                Check(false, $"partida {seed}: excepción {e}");
                continue;
            }
            games++;
            Check(b.Over, $"partida {seed} termina");
            Check(b.Units.All(u => !u.Alive || b.Walkable(u.Pos)), $"partida {seed}: posiciones válidas");
            Check(b.Units.Where(u => u.Alive).Select(u => u.Pos).Distinct().Count() == b.Units.Count(u => u.Alive), $"partida {seed}: sin solapes");
            sideWins[b.Winner.HasValue ? (int)b.Winner.Value : 2]++;
            if (b.Winner.HasValue)
                foreach (var u in b.Units)
                {
                    heroWins.TryGetValue(u.Hero, out var s);
                    heroWins[u.Hero] = (s.w + (u.Team == b.Winner ? 1 : 0), s.n + 1);
                }
            if ((diffBlue == Difficulty.Hard && diffRed == Difficulty.Easy) || (diffBlue == Difficulty.Easy && diffRed == Difficulty.Hard))
            {
                hardVsEasyN++;
                var hardTeam = diffBlue == Difficulty.Hard ? Team.Blue : Team.Red;
                if (b.Winner == hardTeam) hardVsEasy++;
            }
        }
        Console.WriteLine($"  {games} partidas en {watch.ElapsedMilliseconds} ms. Azul {sideWins[0]}, rojo {sideWins[1]}, empates {sideWins[2]}");
        Console.WriteLine($"  Difícil contra fácil: {hardVsEasy}/{hardVsEasyN}");
        foreach (var kv in heroWins.OrderByDescending(k => (float)k.Value.w / k.Value.n))
            Console.WriteLine($"  {Heroes.Get(kv.Key).Name,-10} {100f * kv.Value.w / kv.Value.n,5:0}% de {kv.Value.n}");
        Check(hardVsEasyN == 0 || hardVsEasy * 2 > hardVsEasyN, "la IA difícil gana a la fácil más de la mitad de las veces");
    }
}
