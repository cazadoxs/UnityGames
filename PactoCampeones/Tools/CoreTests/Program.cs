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

        // ---- partidas completas IA contra IA
        var wins = new Dictionary<CardId, int>(); var plays = new Dictionary<CardId, int>();
        foreach (var id in Cards.Draftable) { wins[id] = 0; plays[id] = 0; }
        int games = 300, totalRounds = 0, timeouts = 0, draws = 0, maxRounds = 0;
        float totalTime = 0; int battles = 0;
        for (int g = 0; g < games; g++)
        {
            var mm = new Match(Difficulty.Normal, 1000 + g, "IA");
            var rng = new Rng(g * 3 + 1);
            int guard = 0;
            while (!mm.Over && guard++ < 40)
            {
                mm.BeginRound();
                DraftAI.DraftAll(mm, Team.Player, Difficulty.Normal, rng);
                DraftAI.DraftAll(mm, Team.Enemy, Difficulty.Normal, rng);
                var bt = mm.StartBattle();
                bt.RunToEnd();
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

        Console.WriteLine($"{_ok}/{_ok + _fail} comprobaciones correctas");
        return _fail == 0 ? 0 : 1;
    }
}
