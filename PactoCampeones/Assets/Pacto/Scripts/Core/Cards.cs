using System.Collections.Generic;

namespace Pacto.Core
{
    public enum CardId
    {
        GuardianRoca, Druida, LoboAlba,
        CaballeroBrasa, Piromante, Diablillo,
        ArqueraGlacial, GolemHielo, BrujaEscarcha,
        Asesina, Nigromante, Espectro,
        LluviaMeteoros, Bendicion, Ventisca, Maldicion,
        BandaTrasgos, Lanceros, Barril,
        Murcielagos, Ballesteros, BombaHielo, Tronco,
        Esqueleto, // invocación, no sale en el draft
    }

    public sealed class CardDef
    {
        public CardId Id;
        public string Name, Ability, AbilityDesc, Passive;
        public Faction Faction;
        public CardKind Kind;
        public Role Role;
        public Rarity Rarity;
        public int Hp, Atk;
        public float AtkSpeed, Range, Speed;
        public int ManaMax;
        /// <summary>Unidades que salen al campo con esta carta (las de grupo sacan varias).</summary>
        public int Count = 1;
        public bool InDraft = true;
        public bool IsSpell => Kind == CardKind.Spell;
        public bool IsRanged => Range > 2f;
    }

    /// <summary>Todas las cartas. Las cifras son para 1 estrella; las estrellas multiplican vida, ataque y efectos.</summary>
    public static class Cards
    {
        public static readonly float[] StarMul = { 0, 1f, 1.8f, 3.1f };
        public const int MaxStars = 3;

        static readonly CardDef[] _all =
        {
            new CardDef { Id = CardId.GuardianRoca, Name = "Guardián de Roca", Faction = Faction.Raiz, Role = Role.Tanque, Rarity = Rarity.Comun,
                Hp = 950, Atk = 42, AtkSpeed = 0.7f, Range = 1.3f, Speed = 1.5f, ManaMax = 90,
                Ability = "Piel de piedra", AbilityDesc = "Gana un escudo enorme durante 4 s y provoca a los enemigos cercanos." },
            new CardDef { Id = CardId.Druida, Name = "Druida del Roble", Faction = Faction.Raiz, Role = Role.Apoyo, Rarity = Rarity.Rara,
                Hp = 520, Atk = 34, AtkSpeed = 0.8f, Range = 4.6f, Speed = 1.7f, ManaMax = 80,
                Ability = "Savia", AbilityDesc = "Cura mucho al aliado más herido y un poco a los demás." },
            new CardDef { Id = CardId.LoboAlba, Name = "Lobo del Alba", Faction = Faction.Raiz, Role = Role.Luchador, Rarity = Rarity.Comun,
                Hp = 620, Atk = 52, AtkSpeed = 1.15f, Range = 1.2f, Speed = 3.0f, ManaMax = 100,
                Ability = "Aullido", AbilityDesc = "Todos los aliados atacan un 35 % más rápido durante 4 s." },

            new CardDef { Id = CardId.CaballeroBrasa, Name = "Caballero Brasa", Faction = Faction.Llama, Role = Role.Luchador, Rarity = Rarity.Comun,
                Hp = 760, Atk = 58, AtkSpeed = 0.8f, Range = 1.3f, Speed = 1.9f, ManaMax = 90,
                Ability = "Tajo ígneo", AbilityDesc = "Golpe en arco que quema a todos los enemigos cercanos." },
            new CardDef { Id = CardId.Piromante, Name = "Piromante", Faction = Faction.Llama, Role = Role.Mago, Rarity = Rarity.Rara,
                Hp = 450, Atk = 42, AtkSpeed = 0.7f, Range = 5.0f, Speed = 1.7f, ManaMax = 75,
                Ability = "Bola de fuego", AbilityDesc = "Lanza una bola de fuego que explota en área." },
            new CardDef { Id = CardId.Diablillo, Name = "Diablillo", Faction = Faction.Llama, Role = Role.Asesino, Rarity = Rarity.Comun,
                Hp = 480, Atk = 50, AtkSpeed = 1.25f, Range = 1.1f, Speed = 2.8f, ManaMax = 0,
                Ability = "Último chispazo", AbilityDesc = "Sin habilidad activa.", Passive = "Al morir explota y daña a todo lo que tenga cerca." },

            new CardDef { Id = CardId.ArqueraGlacial, Name = "Arquera Glacial", Faction = Faction.Escarcha, Role = Role.Tirador, Rarity = Rarity.Comun,
                Hp = 450, Atk = 44, AtkSpeed = 1.0f, Range = 5.6f, Speed = 1.8f, ManaMax = 100,
                Ability = "Lluvia helada", AbilityDesc = "Dispara tres flechas a enemigos distintos y los ralentiza." },
            new CardDef { Id = CardId.GolemHielo, Name = "Gólem de Hielo", Faction = Faction.Escarcha, Role = Role.Tanque, Rarity = Rarity.Rara,
                Hp = 1150, Atk = 40, AtkSpeed = 0.6f, Range = 1.4f, Speed = 1.3f, ManaMax = 110,
                Ability = "Nova helada", AbilityDesc = "Daña y aturde a los enemigos que tiene alrededor." },
            new CardDef { Id = CardId.BrujaEscarcha, Name = "Bruja Escarcha", Faction = Faction.Escarcha, Role = Role.Mago, Rarity = Rarity.Epica,
                Hp = 450, Atk = 38, AtkSpeed = 0.75f, Range = 4.8f, Speed = 1.7f, ManaMax = 80,
                Ability = "Prisión de hielo", AbilityDesc = "Congela al enemigo más peligroso durante 2,5 s." },

            new CardDef { Id = CardId.Asesina, Name = "Hoja Sombría", Faction = Faction.Sombra, Role = Role.Asesino, Rarity = Rarity.Rara,
                Hp = 520, Atk = 62, AtkSpeed = 1.0f, Range = 1.1f, Speed = 2.9f, ManaMax = 90,
                Ability = "Golpe letal", AbilityDesc = "Gran daño; el doble si el objetivo está por debajo del 40 %.",
                Passive = "Al empezar salta a la retaguardia enemiga." },
            new CardDef { Id = CardId.Nigromante, Name = "Nigromante", Faction = Faction.Sombra, Role = Role.Mago, Rarity = Rarity.Epica,
                Hp = 460, Atk = 34, AtkSpeed = 0.75f, Range = 4.6f, Speed = 1.6f, ManaMax = 90,
                Ability = "Alzar muertos", AbilityDesc = "Invoca dos esqueletos que luchan a su lado." },
            new CardDef { Id = CardId.Espectro, Name = "Espectro", Faction = Faction.Sombra, Role = Role.Luchador, Rarity = Rarity.Comun,
                Hp = 580, Atk = 44, AtkSpeed = 0.9f, Range = 1.3f, Speed = 2.1f, ManaMax = 90,
                Ability = "Drenar alma", AbilityDesc = "Daña al objetivo y se cura lo mismo.", Passive = "Roba un 15 % del daño que hace." },

            new CardDef { Id = CardId.LluviaMeteoros, Name = "Lluvia de meteoros", Faction = Faction.Llama, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Epica,
                Atk = 250, Ability = "Hechizo", AbilityDesc = "A los 4 s caen tres meteoros sobre los grupos enemigos." },
            new CardDef { Id = CardId.Bendicion, Name = "Bendición del bosque", Faction = Faction.Raiz, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Rara,
                Atk = 25, Ability = "Hechizo", AbilityDesc = "Al empezar, tus unidades ganan vida máxima (25 % por estrella)." },
            new CardDef { Id = CardId.Ventisca, Name = "Ventisca", Faction = Faction.Escarcha, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Rara,
                Atk = 130, Ability = "Hechizo", AbilityDesc = "A los 3 s daña y ralentiza a la mitad a todos los enemigos." },
            new CardDef { Id = CardId.Maldicion, Name = "Maldición", Faction = Faction.Sombra, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Rara,
                Atk = 18, Ability = "Hechizo", AbilityDesc = "Al empezar, los enemigos pierden ataque (18 % por estrella, máx. 50 %)." },

            new CardDef { Id = CardId.BandaTrasgos, Name = "Banda de trasgos", Faction = Faction.Raiz, Role = Role.Luchador, Rarity = Rarity.Comun, Count = 3,
                Hp = 230, Atk = 32, AtkSpeed = 1.3f, Range = 1.0f, Speed = 3.2f, ManaMax = 0,
                Ability = "Grupo", AbilityDesc = "Sin habilidad.", Passive = "Saca 3 trasgos rápidos que rodean al enemigo." },
            new CardDef { Id = CardId.Lanceros, Name = "Lanceros del norte", Faction = Faction.Escarcha, Role = Role.Luchador, Rarity = Rarity.Comun, Count = 2,
                Hp = 400, Atk = 40, AtkSpeed = 0.85f, Range = 1.7f, Speed = 2.0f, ManaMax = 0,
                Ability = "Grupo", AbilityDesc = "Sin habilidad.", Passive = "Saca 2 lanceros que atacan desde algo más lejos." },
            new CardDef { Id = CardId.Barril, Name = "Barril explosivo", Faction = Faction.Llama, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Rara,
                Atk = 360, Ability = "Arma", AbilityDesc = "A los 2 s lanza un barril de pólvora al grupo enemigo más denso." },

            new CardDef { Id = CardId.Murcielagos, Name = "Enjambre de murciélagos", Faction = Faction.Sombra, Role = Role.Asesino, Rarity = Rarity.Comun, Count = 4,
                Hp = 150, Atk = 22, AtkSpeed = 1.5f, Range = 0.9f, Speed = 3.6f, ManaMax = 0,
                Ability = "Grupo", AbilityDesc = "Sin habilidad.", Passive = "Saca 4 murciélagos veloces que roban un 30 % del daño que hacen." },
            new CardDef { Id = CardId.Ballesteros, Name = "Ballesteros de brasa", Faction = Faction.Llama, Role = Role.Tirador, Rarity = Rarity.Rara, Count = 2,
                Hp = 300, Atk = 34, AtkSpeed = 0.9f, Range = 4.8f, Speed = 1.8f, ManaMax = 0,
                Ability = "Grupo", AbilityDesc = "Sin habilidad.", Passive = "Saca 2 ballesteros cuyos virotes queman durante 2 s." },
            new CardDef { Id = CardId.BombaHielo, Name = "Bomba de escarcha", Faction = Faction.Escarcha, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Rara,
                Atk = 250, Ability = "Arma", AbilityDesc = "A los 2,5 s lanza una bomba helada al grupo más denso: daña y congela." },
            new CardDef { Id = CardId.Tronco, Name = "Tronco rodante", Faction = Faction.Raiz, Kind = CardKind.Spell, Role = Role.Hechizo, Rarity = Rarity.Epica,
                Atk = 290, Ability = "Arma", AbilityDesc = "A los 3 s rueda un tronco por el carril más lleno: golpea, empuja y aturde." },

            new CardDef { Id = CardId.Esqueleto, Name = "Esqueleto", Faction = Faction.Sombra, Role = Role.Luchador, Rarity = Rarity.Comun, InDraft = false,
                Hp = 230, Atk = 28, AtkSpeed = 1.0f, Range = 1.1f, Speed = 2.2f, ManaMax = 0, Ability = "", AbilityDesc = "" },
        };

        public static IReadOnlyList<CardDef> All => _all;
        public static CardDef Get(CardId id) => _all[(int)id];

        public static readonly List<CardId> Draftable = new List<CardId>();
        static Cards()
        {
            foreach (var c in _all) if (c.InDraft) Draftable.Add(c.Id);
        }

        public static string FactionName(Faction f) => f switch
        {
            Faction.Llama => "Llama", Faction.Escarcha => "Escarcha", Faction.Raiz => "Raíz", _ => "Sombra",
        };

        public static string RoleName(Role r) => r switch
        {
            Role.Tanque => "Tanque", Role.Luchador => "Luchador", Role.Tirador => "Tirador", Role.Mago => "Mago",
            Role.Asesino => "Asesino", Role.Apoyo => "Apoyo", _ => "Hechizo",
        };

        public static string RarityName(Rarity r) => r == Rarity.Comun ? "Común" : r == Rarity.Rara ? "Rara" : "Épica";

        /// <summary>Bonificación de facción con 2 cartas (nivel 1) o 4 cartas (nivel 2).</summary>
        public static string SynergyDesc(Faction f, int level)
        {
            if (level <= 0) level = 1;
            switch (f)
            {
                case Faction.Llama: return level == 1 ? "+15 % de ataque" : "+35 % de ataque";
                case Faction.Escarcha: return level == 1 ? "Los ataques ralentizan un 20 %" : "Los ataques ralentizan un 40 %";
                case Faction.Raiz: return level == 1 ? "+20 % de vida" : "+45 % de vida";
                default: return level == 1 ? "Roban un 15 % de vida" : "Roban un 35 % de vida";
            }
        }

        public static int SynergyLevel(int count) => count >= 4 ? 2 : count >= 2 ? 1 : 0;
    }
}
