using Pacto.Core;

namespace Pacto.Game
{
    public enum Mode { Clasificatoria, Local, Red }

    /// <summary>Una partida en curso y cómo se juega: contra la IA, a dos en el mismo PC o en red.</summary>
    public sealed class Session
    {
        public Match M;
        public Mode Mode;
        /// <summary>El bando de quien mira esta pantalla (en red, el invitado es el bando de arriba en la simulación).</summary>
        public Team Me = Team.Player;
        public Pacto.Net.Lockstep Net;

        public Team Rival => Me.Other();
        public bool Ranked => Mode == Mode.Clasificatoria;

        /// <summary>Nombre corto para la interfaz.</summary>
        public string Label(Team t)
        {
            if (Mode == Mode.Local) return t == Team.Player ? "J1" : "J2";
            return t == Me ? "TÚ" : M.P(t).Name;
        }

        /// <summary>Clasificatoria contra la IA: el rival, su líder (y su estilo) y la arena dependen de tu liga.</summary>
        public static Session NewRanked()
        {
            var g = GameRoot.Instance;
            var r = new System.Random();
            int lg = Leagues.Of(g.Trophies);
            var m = new Match(Leagues.DifficultyOf(lg), r.Next(1, int.MaxValue), Leagues.RandomRival(r)) { Map = Atlas.MapOfLeague(lg) };
            m.P(Team.Player).Leader = g.Leader;
            // la IA usa líderes de tu liga o inferiores
            var pool = new System.Collections.Generic.List<LeaderId>();
            foreach (var ld in Atlas.Leaders) if (ld.Unlock <= Leagues.Min[lg]) pool.Add(ld.Id);
            m.P(Team.Enemy).Leader = pool[r.Next(pool.Count)];
            return new Session { M = m, Mode = Mode.Clasificatoria };
        }

        /// <summary>Dos jugadores en el mismo ordenador: J1 abajo, J2 arriba.</summary>
        public static Session NewLocal(LeaderId p1, LeaderId p2, MapId map)
        {
            var m = new Match(Difficulty.Normal, new System.Random().Next(1, int.MaxValue), "J2") { Map = map };
            m.P(Team.Player).Name = "J1";
            m.P(Team.Player).Leader = p1;
            m.P(Team.Enemy).Leader = p2;
            return new Session { M = m, Mode = Mode.Local };
        }

        /// <summary>Partida en red ya conectada: los dos crean la misma partida con la semilla del anfitrión.</summary>
        public static Session NewOnline(Pacto.Net.Lockstep net, LeaderId mine, string myName)
        {
            var m = new Match(Difficulty.Normal, net.Seed, net.RemoteName) { Map = net.Map };
            m.P(net.Me).Name = myName;
            m.P(net.Me).Leader = mine;
            m.P(net.Me.Other()).Name = net.RemoteName;
            m.P(net.Me.Other()).Leader = net.RemoteLeader;
            return new Session { M = m, Mode = Mode.Red, Me = net.Me, Net = net };
        }
    }
}
