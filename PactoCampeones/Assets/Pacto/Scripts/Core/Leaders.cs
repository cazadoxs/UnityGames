using System;
using System.Collections.Generic;

namespace Pacto.Core
{
    /// <summary>Arenas: cada liga tiene la suya y algunas cambian las reglas del combate.</summary>
    public enum MapId { Pradera, Tundra, Desierto, Volcan, Ciudadela }

    public sealed class MapDef
    {
        public MapId Id;
        public string Name, Rule, Short;
        public int League;
    }

    public enum LeaderId { Ayla, Bruno, Nerea, Vex, Sol, Tormenta }

    /// <summary>Líder: el personaje que llevas a la partida. Tiene un poder que se usa una vez por combate.</summary>
    public sealed class LeaderDef
    {
        public LeaderId Id;
        public string Name, Title, Power, PowerDesc;
        public Faction Faction;
        /// <summary>Copas necesarias para desbloquearlo.</summary>
        public int Unlock;
    }

    public static class Atlas
    {
        public static readonly MapDef[] Maps =
        {
            new MapDef { Id = MapId.Pradera, Short = "Sin reglas especiales.", Name = "Pradera del Alba", League = 0, Rule = "Sin reglas especiales." },
            new MapDef { Id = MapId.Tundra, Short = "Todos van un 20 % más lentos.", Name = "Tundra Helada", League = 1, Rule = "El hielo frena: todos se mueven un 20 % más despacio." },
            new MapDef { Id = MapId.Desierto, Short = "Arenas movedizas que frenan.", Name = "Dunas de Sal", League = 2, Rule = "Dos pozos de arenas movedizas frenan a la mitad a quien los pisa." },
            new MapDef { Id = MapId.Volcan, Short = "Géiseres de lava cada 6 s.", Name = "Caldera Roja", League = 3, Rule = "Cada 6 s brotan géiseres de lava que dañan a los dos bandos." },
            new MapDef { Id = MapId.Ciudadela, Short = "La furia llega a los 18 s.", Name = "Ciudadela Umbría", League = 4, Rule = "La furia llega a los 18 s en vez de a los 28 s." },
        };

        public static MapDef Map(MapId id) => Maps[(int)id];
        public static MapId MapOfLeague(int league) => Maps[Math.Max(0, Math.Min(Maps.Length - 1, league))].Id;

        public static readonly LeaderDef[] Leaders =
        {
            new LeaderDef { Id = LeaderId.Ayla, Name = "Ayla", Title = "La Guardabosques", Faction = Faction.Raiz, Unlock = 0,
                Power = "Raíces", PowerDesc = "Raíces brotan bajo el grupo enemigo más denso: mucho daño y 2,5 s de aturdimiento." },
            new LeaderDef { Id = LeaderId.Bruno, Name = "Bruno", Title = "El Forjallamas", Faction = Faction.Llama, Unlock = 0,
                Power = "Grito de guerra", PowerDesc = "Tus tropas pegan un 50 % más fuerte y más rápido durante 5 s." },
            new LeaderDef { Id = LeaderId.Nerea, Name = "Nerea", Title = "La Reina del Hielo", Faction = Faction.Escarcha, Unlock = 200,
                Power = "Tormenta de hielo", PowerDesc = "Daña y frena a todos los enemigos y congela a los del centro." },
            new LeaderDef { Id = LeaderId.Vex, Name = "Vex", Title = "El Señor de los Huesos", Faction = Faction.Sombra, Unlock = 500,
                Power = "Legión de huesos", PowerDesc = "Invoca 3 esqueletos de 2 estrellas en tu primera línea." },
            new LeaderDef { Id = LeaderId.Sol, Name = "Sol", Title = "La Sanadora", Faction = Faction.Raiz, Unlock = 900,
                Power = "Luz sagrada", PowerDesc = "Cura un 40 % de la vida de tus tropas y les da un escudo." },
            new LeaderDef { Id = LeaderId.Tormenta, Name = "Kael", Title = "El Llamatormentas", Faction = Faction.Escarcha, Unlock = 1400,
                Power = "Rayo divino", PowerDesc = "Seis rayos caen sobre los enemigos más fuertes y los aturden." },
        };

        public static LeaderDef Leader(LeaderId id) => Leaders[(int)id];
    }

    /// <summary>Cuándo usa la IA el poder de su líder: cuando le saca partido, o al final como muy tarde.</summary>
    public static class PowerAI
    {
        public static bool ShouldUse(Battle b, Team t)
        {
            if (!b.CanPower(t)) return false;
            var leader = b.Leaders[(int)t];
            if (!leader.HasValue) return false;
            int mine = b.CountAlive(t), foes = b.CountAlive(t.Other());
            if (foes == 0 || mine == 0 && leader != LeaderId.Vex) return false;
            if (b.Time > 24) return true;
            switch (leader.Value)
            {
                case LeaderId.Ayla:
                case LeaderId.Nerea:
                    return b.DensestCount(t.Other(), 2.5f) >= Math.Min(3, foes);
                case LeaderId.Bruno:
                {
                    int fighting = 0;
                    foreach (var u in b.AliveOf(t)) if (u.Target >= 0 && b.InRangeOfTarget(u)) fighting++;
                    return fighting >= Math.Min(3, mine);
                }
                case LeaderId.Vex:
                    return b.Time > 5 && mine <= foes;
                case LeaderId.Sol:
                {
                    float hp = 0;
                    foreach (var u in b.AliveOf(t)) hp += u.HpRatio;
                    return hp / Math.Max(1, mine) < 0.55f;
                }
                default:
                    return b.Time > 6;
            }
        }
    }
}
