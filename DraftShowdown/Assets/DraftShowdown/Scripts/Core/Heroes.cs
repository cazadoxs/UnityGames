using System.Collections.Generic;

namespace DraftShowdown.Core
{
    public enum AbilityTargeting { Self, Ally, Enemy, Tile, EnemyLine }

    public sealed class HeroDef
    {
        public HeroId Id;
        public string Name;
        public Role Role;
        public int Hp, Atk, Def, Move, MinRange, MaxRange;
        public string Ability, AbilityDesc, Passive;
        public int Cooldown;
        public AbilityTargeting Targeting;
        public int AbMin, AbMax;
        /// <summary>Valor base para la IA del draft (0-10).</summary>
        public float Power;
        public bool IsRanged => MaxRange > 1;
        public bool IsFrontline => Role == Role.Tanque || Role == Role.Luchador;
    }

    /// <summary>Todas las cifras de equilibrio de los héroes están aquí.</summary>
    public static class Heroes
    {
        public static readonly HeroDef[] All =
        {
            new HeroDef { Id = HeroId.Caballero, Name = "Caballero", Role = Role.Tanque,
                Hp = 30, Atk = 6, Def = 3, Move = 3, MinRange = 1, MaxRange = 1,
                Ability = "Muro de escudos", AbilityDesc = "Escudo 6 a ti y aliados adyacentes",
                Passive = "Aguanta en primera línea", Cooldown = 3, Targeting = AbilityTargeting.Self, Power = 6.2f },
            new HeroDef { Id = HeroId.Arquera, Name = "Arquera", Role = Role.Tirador,
                Hp = 18, Atk = 6, Def = 0, Move = 3, MinRange = 2, MaxRange = 4,
                Ability = "Lluvia de flechas", AbilityDesc = "5 de daño directo en cruz (alc. 2-5)",
                Passive = "No puede atacar cuerpo a cuerpo", Cooldown = 3, Targeting = AbilityTargeting.Tile,
                AbMin = 2, AbMax = 5, Power = 7f },
            new HeroDef { Id = HeroId.Piromante, Name = "Piromante", Role = Role.Mago,
                Hp = 16, Atk = 7, Def = 0, Move = 3, MinRange = 2, MaxRange = 3,
                Ability = "Bola de fuego", AbilityDesc = "Ataque +2 y quema 3 durante 2 turnos",
                Passive = "Frágil pero letal", Cooldown = 3, Targeting = AbilityTargeting.Enemy,
                AbMin = 1, AbMax = 4, Power = 7f },
            new HeroDef { Id = HeroId.Clerigo, Name = "Clériga", Role = Role.Apoyo,
                Hp = 22, Atk = 4, Def = 1, Move = 3, MinRange = 1, MaxRange = 2,
                Ability = "Sanación", AbilityDesc = "Cura 10 y quita quemadura y hielo",
                Passive = "Mantiene vivo al equipo", Cooldown = 2, Targeting = AbilityTargeting.Ally,
                AbMin = 0, AbMax = 3, Power = 6.5f },
            new HeroDef { Id = HeroId.Picaro, Name = "Pícaro", Role = Role.Luchador,
                Hp = 20, Atk = 7, Def = 1, Move = 5, MinRange = 1, MaxRange = 1,
                Ability = "Paso sombrío", AbilityDesc = "Salta junto a un rival (6) y ataca +5",
                Passive = "El más rápido", Cooldown = 3, Targeting = AbilityTargeting.Enemy,
                AbMin = 1, AbMax = 6, Power = 6.4f },
            new HeroDef { Id = HeroId.Berserker, Name = "Berserker", Role = Role.Luchador,
                Hp = 24, Atk = 7, Def = 1, Move = 4, MinRange = 1, MaxRange = 1,
                Ability = "Torbellino", AbilityDesc = "Ataca +1 a todos los rivales adyacentes",
                Passive = "Furia: +1 atq por cada 25% de vida menos", Cooldown = 2,
                Targeting = AbilityTargeting.Self, Power = 6.8f },
            new HeroDef { Id = HeroId.Lancero, Name = "Lancero", Role = Role.Luchador,
                Hp = 24, Atk = 7, Def = 2, Move = 3, MinRange = 1, MaxRange = 2,
                Ability = "Embestida", AbilityDesc = "Carga en línea (2-4), ataca +3 y empuja",
                Passive = "Su lanza alcanza 2 casillas", Cooldown = 3, Targeting = AbilityTargeting.EnemyLine,
                AbMin = 2, AbMax = 4, Power = 6.6f },
            new HeroDef { Id = HeroId.Criomante, Name = "Criomante", Role = Role.Mago,
                Hp = 18, Atk = 6, Def = 0, Move = 3, MinRange = 2, MaxRange = 3,
                Ability = "Congelar", AbilityDesc = "5 de daño directo y pierde su turno",
                Passive = "Control del campo", Cooldown = 3, Targeting = AbilityTargeting.Enemy,
                AbMin = 1, AbMax = 4, Power = 6.8f },
            new HeroDef { Id = HeroId.Golem, Name = "Gólem", Role = Role.Tanque,
                Hp = 36, Atk = 5, Def = 4, Move = 2, MinRange = 1, MaxRange = 1,
                Ability = "Pisotón", AbilityDesc = "5 directo a adyacentes y los empuja",
                Passive = "Una montaña que camina", Cooldown = 3, Targeting = AbilityTargeting.Self, Power = 6.2f },
            new HeroDef { Id = HeroId.Bardo, Name = "Bardo", Role = Role.Apoyo,
                Hp = 20, Atk = 6, Def = 1, Move = 3, MinRange = 1, MaxRange = 2,
                Ability = "Himno de guerra", AbilityDesc = "+3 ataque y cura 4 a aliados a 2 casillas",
                Passive = "Inspira a los suyos", Cooldown = 3, Targeting = AbilityTargeting.Self, Power = 5.8f },
        };

        public static HeroDef Get(HeroId id) => All[(int)id];

        public static IEnumerable<HeroId> Ids
        {
            get { foreach (var h in All) yield return h.Id; }
        }

        public static string RoleName(Role r) => r switch
        {
            Role.Tanque => "Tanque",
            Role.Luchador => "Luchador",
            Role.Tirador => "Tirador",
            Role.Mago => "Mago",
            _ => "Apoyo",
        };

        // Cifras de las habilidades, en un solo sitio.
        public const int KnightShield = 6;
        public const int ArrowRainDamage = 5;
        public const int FireballBonus = 2, BurnDamage = 3, BurnTurns = 2;
        public const int HealAmount = 10;
        public const int ShadowStepBonus = 5;
        public const int WhirlwindBonus = 1;
        public const int ChargeBonus = 3, ChargeBlockedBonus = 3;
        public const int FreezeDamage = 5;
        public const int StompDamage = 5, StompBlockedBonus = 2;
        public const int HymnAtk = 3, HymnTurns = 2, HymnRadius = 2, HymnHeal = 4;
        public const int BushDefense = 1;
    }
}
