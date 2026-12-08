using System;
using System.Collections.Generic;

namespace DraftShowdown.Core
{
    public enum Team { Blue = 0, Red = 1 }

    public enum Terrain { Grass, Bush, Rock, Water }

    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>El orden coincide con las filas de heroes.png.</summary>
    public enum HeroId { Caballero, Arquera, Piromante, Clerigo, Picaro, Berserker, Lancero, Criomante, Golem, Bardo }

    public enum Role { Tanque, Luchador, Tirador, Mago, Apoyo }

    public enum StatusKind { Shield, Burn, Frozen, AtkUp }

    public static class TeamExt
    {
        public static Team Other(this Team t) => t == Team.Blue ? Team.Red : Team.Blue;
    }

    public readonly struct Pos : IEquatable<Pos>
    {
        public readonly int X, Y;
        public Pos(int x, int y) { X = x; Y = y; }

        public static readonly Pos[] Dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };

        public int Dist(Pos o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
        public static Pos operator +(Pos a, Pos b) => new Pos(a.X + b.X, a.Y + b.Y);
        public static Pos operator -(Pos a, Pos b) => new Pos(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(Pos a, Pos b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Pos a, Pos b) => !(a == b);
        public bool Equals(Pos o) => this == o;
        public override bool Equals(object obj) => obj is Pos p && this == p;
        public override int GetHashCode() => X * 73 + Y;
        public override string ToString() => $"({X},{Y})";

        /// <summary>Dirección unitaria (solo en línea recta) o cero.</summary>
        public Pos Sign() => new Pos(Math.Sign(X), Math.Sign(Y));
    }

    public sealed class Status
    {
        public StatusKind Kind;
        public int Amount;
        public int Turns;
        public Status Clone() => new Status { Kind = Kind, Amount = Amount, Turns = Turns };
    }

    /// <summary>Generador pseudoaleatorio determinista (xorshift32) para partidas reproducibles.</summary>
    public sealed class Rng
    {
        uint _s;
        public Rng(int seed) { _s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (_s == 0) _s = 1; Next(); }
        public uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
        public int Range(int min, int maxExclusive) => maxExclusive <= min ? min : min + (int)(Next() % (uint)(maxExclusive - min));
        public float Value() => (Next() & 0xFFFFFF) / 16777216f;
        public bool Chance(float p) => Value() < p;
        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];
    }
}
