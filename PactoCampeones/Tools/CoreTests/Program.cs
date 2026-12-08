using System;
using System.Collections.Generic;
using System.Linq;
using Pacto.Core;

static class Program
{
    static int _ok, _fail;
    static void Check(bool c, string what)
    {
        if (c) _ok++;
        else { _fail++; Console.WriteLine("FALLO: " + what); }
    }

    static Loadout L(params (CardId id, int stars)[] cards)
    {
        var l = new Loadout();
        for (int i = 0; i < cards.Length; i++) l.Slots[i] = new Slot { Id = cards[i].id, Stars = cards[i].stars };
        return l;
    }

    static int Main()
    {
        // ---- tabla de cartas
        for (int i = 0; i < Cards.All.Count; i++) Check((int)Cards.All[i].Id == i, "orden de cartas " + i);
        Check(Cards.All.Select(c => c.Name).Distinct().Count() == Cards.All.Count, "nombres únicos");
        Check(Cards.Draftable.Count == 23, "23 cartas en el draft");
        foreach (Faction f in Enum.GetValues(typeof(Faction)))
            Check(Cards.Draftable.Count(id => Cards.Get(id).Faction == f) >= 5, "al menos 5 cartas de " + f);

        // ---- rng
        var r1 = new Rng(7); var r2 = new Rng(7);
        bool same = true;
        for (int i = 0; i < 100; i++) same &= r1.Next() == r2.Next();
        Check(same, "rng reproducible");

        // ---- draft
        var m = new Match(Difficulty.Normal, 1, "Rival");
        m.BeginRound();
        var p = m.P(Team.Player);
        Check(p.Offer.Count == 3, "3 opciones en la primera ronda");
        Check(p.Offer.Distinct().Count() == p.Offer.Count, "opciones sin repetir");
        var first = p.Offer[0];
        Check(m.Pick(Team.Player, first, -1, out int s0) == PickOutcome.Placed && s0 == 0, "primera carta al hueco 0");
        Check(m.Pick(Team.Player, CardId.Esqueleto, -1, out _) == PickOutcome.Invalid, "no se puede coger algo que no se ofrece");
        // forzar una mejora
        p.Offer = new List<CardId> { first, CardId.Diablillo };
        Check(m.Pick(Team.Player, first, -1, out int s1) == PickOutcome.Upgraded && s1 == 0 && p.Loadout.Slots[0].Stars == 2, "subir estrella");
        p.Offer = new List<CardId> { first };
        m.Pick(Team.Player, first, -1, out _);
        Check(m.DraftDone(Team.Player), "tres elecciones por ronda");
        Check(p.Loadout.Slots[0].Stars == 3, "tres estrellas");
        // la carta de tres estrellas ya no se ofrece
        bool never3 = true;
        for (int k = 0; k < 40; k++) { m.BeginRound(); never3 &= !m.P(Team.Player).Offer.Contains(first); }
        Check(never3, "una carta al máximo no se vuelve a ofrecer");
        // sustituir con el mazo lleno
        var m2 = new Match(Difficulty.Normal, 2, "R");
        m2.BeginRound();
        var p2 = m2.P(Team.Player);
        var ids = new[] { CardId.GuardianRoca, CardId.Druida, CardId.Piromante, CardId.Espectro };
        for (int i = 0; i < 4; i++) p2.Loadout.Slots[i] = new Slot { Id = ids[i] };
        p2.Offer = new List<CardId> { CardId.Asesina };
        Check(m2.NeedsReplace(Team.Player, CardId.Asesina), "mazo lleno pide sustituir");
        Check(m2.Pick(Team.Player, CardId.Asesina, -1, out _) == PickOutcome.Invalid, "sin hueco no vale");
        Check(m2.Pick(Team.Player, CardId.Asesina, 2, out int s2) == PickOutcome.Replaced && s2 == 2 && p2.Loadout.Slots[2].Id == CardId.Asesina, "sustituir hueco 2");

        // remontada
        var m3 = new Match(Difficulty.Normal, 3, "R");
        m3.BeginRound();
        m3.P(Team.Player).LostLast = true;
        m3.P(Team.Player).Lives = 2;
        m3.BeginRound();
        Check(m3.P(Team.Player).Offer.Count == 4, "remontada: 4 opciones");
        Check(m3.P(Team.Player).Rerolls == 2, "remontada: cambios de cartas");
        Check(m3.P(Team.Enemy).Offer.Count == 3, "el que va ganando: 3 opciones");

        // ---- batalla
        var b = new Battle(L((CardId.GuardianRoca, 1), (CardId.Piromante, 1)), L((CardId.Espectro, 1), (CardId.ArqueraGlacial, 1)), 5);
        b.RunToEnd();
        Check(b.Over, "la batalla termina");
        Check(b.Time <= Battle.MaxTime + 0.1f, "dentro del tiempo");
        Check(b.Events.Last().Kind == BEv.End, "evento final");
        var bb = new Battle(L((CardId.GuardianRoca, 1), (CardId.Piromante, 1)), L((CardId.Espectro, 1), (CardId.ArqueraGlacial, 1)), 5);
        bb.RunToEnd();
        Check(bb.Winner == b.Winner && Math.Abs(bb.Time - b.Time) < 1e-4f, "batalla reproducible");
        // más estrellas gana
        var strong = new Battle(L((CardId.CaballeroBrasa, 3), (CardId.Piromante, 2)), L((CardId.CaballeroBrasa, 1), (CardId.Piromante, 1)), 9);
        strong.RunToEnd();
        Check(strong.Winner == Team.Player, "más estrellas gana");
        // hechizos solos contra nada
        var only = new Battle(L((CardId.Ventisca, 1)), L((CardId.LoboAlba, 1)), 3);
        only.RunToEnd();
        Check(only.Winner == Team.Enemy, "un mazo sin unidades pierde");
        // invocaciones
        var nec = new Battle(L((CardId.Nigromante, 2), (CardId.GolemHielo, 2)), L((CardId.GuardianRoca, 1), (CardId.LoboAlba, 1)), 4);
        nec.RunToEnd();
        Check(nec.Events.Any(e => e.Kind == BEv.Summon), "el nigromante invoca");
        Check(nec.Units.All(u => !float.IsNaN(u.Pos.X) && !float.IsNaN(u.Hp)), "sin NaN");

        // ---- líderes, poderes y mapas
        foreach (LeaderId ld in Enum.GetValues(typeof(LeaderId)))
        {
            var pb = new Battle(L((CardId.GuardianRoca, 1), (CardId.Piromante, 1)), L((CardId.Espectro, 1), (CardId.ArqueraGlacial, 1), (CardId.LoboAlba, 1)), 11, MapId.Pradera, ld, null);
            Check(!pb.CanPower(Team.Player), "el poder no está listo al empezar");
            Check(!pb.CanPower(Team.Enemy), "sin líder no hay poder");
            while (pb.Time < Battle.PowerReady + 0.1f) pb.Step();
            Check(pb.QueuePower(Team.Player), "poder de " + ld + " se puede usar");
            Check(!pb.QueuePower(Team.Player), "el poder solo se usa una vez");
            pb.Step();
            Check(pb.Events.Any(e => e.Kind == BEv.Power && e.Amount == (int)ld), "evento del poder " + ld);
            pb.RunToEnd();
            Check(pb.Units.All(u => !float.IsNaN(u.Hp)), "sin NaN con " + ld);
        }
        foreach (MapId mp in Enum.GetValues(typeof(MapId)))
        {
            var mb = new Battle(L((CardId.GuardianRoca, 1), (CardId.Piromante, 1)), L((CardId.Espectro, 1), (CardId.ArqueraGlacial, 1)), 12, mp);
            mb.RunToEnd();
            Check(mb.Over, "batalla en " + mp + " termina");
            if (mp == MapId.Volcan) Check(mb.Events.Any(e => e.Kind == BEv.HazardHit), "géiseres en el volcán");
        }
        Battle Twin() => new Battle(L((CardId.Nigromante, 2), (CardId.Lanceros, 1)), L((CardId.BandaTrasgos, 2), (CardId.Druida, 1)), 21, MapId.Volcan, LeaderId.Tormenta, LeaderId.Vex);
        var t1 = Twin(); var t2 = Twin();
        while (!t1.Over) { if (t1.Time > 6 && t1.Time < 6.05f) t1.QueuePower(Team.Player); if (PowerAI.ShouldUse(t1, Team.Enemy)) t1.QueuePower(Team.Enemy); t1.Step(); }
        while (!t2.Over) { if (t2.Time > 6 && t2.Time < 6.05f) t2.QueuePower(Team.Player); if (PowerAI.ShouldUse(t2, Team.Enemy)) t2.QueuePower(Team.Enemy); t2.Step(); }
        Check(t1.Winner == t2.Winner && t1.Events.Count == t2.Events.Count && Math.Abs(t1.Time - t2.Time) < 1e-5f, "con poderes y géiseres sigue siendo reproducible");

        // ---- partidas completas IA contra IA
        var wins = new Dictionary<CardId, int>(); var plays = new Dictionary<CardId, int>();
        foreach (var id in Cards.Draftable) { wins[id] = 0; plays[id] = 0; }
        var lw = new Dictionary<LeaderId, int>(); var lp = new Dictionary<LeaderId, int>();
        foreach (LeaderId ld in Enum.GetValues(typeof(LeaderId))) { lw[ld] = 0; lp[ld] = 0; }
        int games = 300, totalRounds = 0, timeouts = 0, draws = 0, maxRounds = 0;
        float totalTime = 0; int battles = 0;
        for (int g = 0; g < games; g++)
        {
            var mm = new Match(Difficulty.Normal, 1000 + g, "IA");
            mm.Map = (MapId)(g % 5);
            mm.P(Team.Player).Leader = (LeaderId)(g % 6);
            mm.P(Team.Enemy).Leader = (LeaderId)((g / 6 + g) % 6);
            var rng = new Rng(g * 3 + 1);
            int guard = 0;
            while (!mm.Over && guard++ < 40)
            {
                mm.BeginRound();
                DraftAI.DraftAll(mm, Team.Player, Difficulty.Normal, rng);
                DraftAI.DraftAll(mm, Team.Enemy, Difficulty.Normal, rng);
                var bt = mm.StartBattle();
                while (!bt.Over)
                {
                    foreach (var tt in new[] { Team.Player, Team.Enemy }) if (PowerAI.ShouldUse(bt, tt)) bt.QueuePower(tt);
                    bt.Step();
                }
                foreach (var tt in new[] { Team.Player, Team.Enemy })
                {
                    var ld = mm.P(tt).Leader.Value;
                    lp[ld]++;
                    if (bt.Winner == tt) lw[ld]++;
                }
                battles++; totalTime += bt.Time;
                if (bt.Time >= Battle.MaxTime) timeouts++;
                if (!bt.Winner.HasValue) draws++;
                foreach (var t in new[] { Team.Player, Team.Enemy })
                    foreach (var s in mm.P(t).Loadout.Slots)
                        if (s != null)
                        {
                            plays[s.Id]++;
                            if (bt.Winner == t) wins[s.Id]++;
                        }
                mm.ApplyResult();
            }
            Check(mm.Over, "partida " + g + " termina");
            totalRounds += mm.Round;
            maxRounds = Math.Max(maxRounds, mm.Round);
        }
        Console.WriteLine($"Partidas: {games}, rondas medias {totalRounds / (float)games:0.0} (máx {maxRounds}), batalla media {totalTime / battles:0.0} s, tiempo agotado {timeouts}, empates {draws}");
        Console.WriteLine("Victorias de batalla con cada carta en el mazo:");
        foreach (var id in Cards.Draftable.OrderByDescending(i => wins[i] / (float)Math.Max(1, plays[i])))
            Console.WriteLine($"  {Cards.Get(id).Name,-22} {100f * wins[id] / Math.Max(1, plays[id]),5:0}%  ({plays[id]})");

        Console.WriteLine("Victorias de batalla con cada líder:");
        foreach (var ld in lw.Keys.OrderByDescending(k => lw[k] / (float)Math.Max(1, lp[k])))
            Console.WriteLine($"  {Atlas.Leader(ld).Name,-10} {Atlas.Leader(ld).Power,-18} {100f * lw[ld] / Math.Max(1, lp[ld]),5:0}%  ({lp[ld]})");
        NetTest();
        // ---- personalidad de la IA: con un líder, la IA prefiere su facción
        {
            int styled = 0, plain = 0;
            for (int g = 0; g < 200; g++)
                for (int k = 0; k < 2; k++)
                {
                    var mm2 = new Match(Difficulty.Normal, 900 + g, "IA");
                    for (int r = 0; r < 3; r++) { mm2.BeginRound(); DraftAI.DraftAll(mm2, Team.Enemy, Difficulty.Normal, new Rng(g * 3 + r), k == 0 ? LeaderId.Bruno : (LeaderId?)null); }
                    int n = mm2.P(Team.Enemy).Loadout.FactionCount(Faction.Llama);
                    if (k == 0) styled += n; else plain += n;
                }
            Console.WriteLine($"IA con estilo de Bruno: {styled / 200f:0.00} cartas de Llama por mazo (sin estilo {plain / 200f:0.00})");
            Check(styled > plain * 1.3f, "la personalidad de la IA cambia su draft");
        }
        Console.WriteLine($"{_ok}/{_ok + _fail} comprobaciones correctas");
        return _fail == 0 ? 0 : 1;
    }

    // ---- red: dos clientes en este mismo ordenador juegan una partida entera por lockstep
    static void NetTest()
    {
        const int port = 7791;
        var host = Pacto.Net.Lockstep.Host(424242, MapId.Volcan, LeaderId.Bruno, "Ana Host", port);
        var guest = Pacto.Net.Lockstep.Join("127.0.0.1", LeaderId.Tormenta, "Leo", port);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while ((!host.Ready || !guest.Ready) && sw.ElapsedMilliseconds < 5000 && !host.Closed && !guest.Closed)
        {
            host.Poll(); guest.Poll();
            System.Threading.Thread.Sleep(2);
        }
        Check(host.Ready && guest.Ready, "red: saludo entre anfitrión e invitado (" + host.Error + guest.Error + ")");
        if (!host.Ready || !guest.Ready) return;
        Check(guest.Seed == 424242 && guest.Map == MapId.Volcan && guest.RemoteName == "Ana Host" && host.RemoteName == "Leo", "red: datos del saludo");
        Check(host.RemoteLeader == LeaderId.Tormenta && guest.RemoteLeader == LeaderId.Bruno, "red: líderes");

        var links = new[] { host, guest };
        var ms = new Match[2];
        var rngs = new[] { new Rng(1), new Rng(2) };
        for (int i = 0; i < 2; i++)
        {
            var l = links[i];
            ms[i] = new Match(Difficulty.Normal, l.Seed, "x") { Map = l.Map };
            ms[i].P(l.Me).Leader = i == 0 ? LeaderId.Bruno : LeaderId.Tormenta;
            ms[i].P(l.Me.Other()).Leader = l.RemoteLeader;
        }
        int powers = 0, stalls = 0;
        bool same = true;
        while (!ms[0].Over && !ms[1].Over && ms[0].Round < 30)
        {
            foreach (var m in ms) m.BeginRound();
            // draft: cada uno elige lo suyo y lo manda; el otro lo aplica cuando llega
            for (int i = 0; i < 2; i++)
            {
                var m = ms[i]; var l = links[i];
                while (!m.DraftDone(l.Me))
                {
                    var id = DraftAI.Choose(m, l.Me, Difficulty.Normal, rngs[i], out int rep);
                    if (rep < 0 && m.NeedsReplace(l.Me, id)) rep = 0;
                    m.Pick(l.Me, id, rep, out _);
                    l.SendPick(m.Round, id, rep);
                }
            }
            sw.Restart();
            while ((!ms[0].BothDone || !ms[1].BothDone) && sw.ElapsedMilliseconds < 5000)
            {
                for (int i = 0; i < 2; i++) { links[i].Poll(); links[i].ApplyRemoteDraft(ms[i]); }
                System.Threading.Thread.Sleep(1);
            }
            Check(ms[0].BothDone && ms[1].BothDone, "red: draft completo ronda " + ms[0].Round);
            for (int t = 0; t < 2; t++)
                for (int k = 0; k < Loadout.Size; k++)
                {
                    var a = ms[0].Players[t].Loadout.Slots[k]; var b = ms[1].Players[t].Loadout.Slots[k];
                    if ((a == null) != (b == null) || (a != null && (a.Id != b.Id || a.Stars != b.Stars))) same = false;
                }

            var bs = new[] { ms[0].StartBattle(), ms[1].StartBattle() };
            // el invitado empieza antes y manda entradas que deben guardarse hasta que el anfitrión llegue
            links[1].BeginBattle(ms[1].Round);
            for (int w = 0; w < 5; w++) { links[1].TryStep(0, out _, out _); links[0].Poll(); System.Threading.Thread.Sleep(2); }
            links[0].BeginBattle(ms[0].Round);
            int[] step = { 0, 0 };
            sw.Restart();
            while ((!bs[0].Over || !bs[1].Over) && sw.ElapsedMilliseconds < 20000)
            {
                for (int i = 0; i < 2; i++)
                {
                    var l = links[i]; var b = bs[i];
                    l.Poll();
                    if (b.Over) continue;
                    if (b.CanPower(l.Me) && PowerAI.ShouldUse(b, l.Me)) l.RequestPower();
                    if (!l.TryStep(step[i], out bool mine, out bool theirs)) { stalls++; continue; }
                    // mismo orden en los dos ordenadores: primero el de abajo, luego el de arriba
                    bool pPlayer = l.Me == Team.Player ? mine : theirs, pEnemy = l.Me == Team.Player ? theirs : mine;
                    if (pPlayer && b.QueuePower(Team.Player)) powers++;
                    if (pEnemy) b.QueuePower(Team.Enemy);
                    b.Step();
                    step[i]++;
                }
                System.Threading.Thread.Sleep(0);
            }
            Check(bs[0].Over && bs[1].Over, "red: los dos combates terminan");
            if (bs[0].Winner != bs[1].Winner || bs[0].Events.Count != bs[1].Events.Count || Math.Abs(bs[0].Time - bs[1].Time) > 1e-4f) same = false;
            foreach (var m in ms) m.ApplyResult();
            if (ms[0].P(Team.Player).Lives != ms[1].P(Team.Player).Lives || ms[0].P(Team.Enemy).Lives != ms[1].P(Team.Enemy).Lives) same = false;
        }
        Check(same, "red: los dos ordenadores ven exactamente la misma partida");
        Check(ms[0].Over && ms[1].Over, "red: la partida termina en los dos");
        Check(powers > 0, "red: se usan poderes por la red");
        Console.WriteLine($"Red: partida de {ms[0].Round} rondas por lockstep, {powers} poderes del anfitrión, {stalls} esperas de red");
        host.Dispose(); guest.Dispose();
    }
}
