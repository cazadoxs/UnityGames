using System;
using System.Collections.Generic;

namespace Pacto.Core
{
    public enum Team { Player = 0, Enemy = 1 }
    public enum Faction { Llama, Escarcha, Raiz, Sombra }
    public enum CardKind { Unit, Spell }
    public enum Role { Tanque, Luchador, Tirador, Mago, Asesino, Apoyo, Hechizo }
    public enum Rarity { Comun, Rara, Epica }
    public enum Difficulty { Facil, Normal, Dificil }

    public static class TeamExt
    {
        public static Team Other(this Team t) => t == Team.Player ? Team.Enemy : Team.Player;
    }

    /// <summary>Generador pseudoaleatorio propio (xorshift) para que las partidas sean reproducibles.</summary>
    public sealed class Rng
    {
        ulong _s;
        public Rng(int seed) { _s = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; if (_s == 0) _s = 1; Next(); Next(); }
        public ulong Next()
        {
            _s ^= _s << 13; _s ^= _s >> 7; _s ^= _s << 17;
            return _s;
        }
        public float Value() => (Next() >> 40) / (float)(1UL << 24);
        public int Range(int min, int max) => max <= min ? min : min + (int)(Next() % (ulong)(max - min));
        public float Range(float min, float max) => min + (max - min) * Value();
        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }

    /// <summary>Vector 2D mínimo (el núcleo no depende de Unity).</summary>
    public struct Vec2
    {
        public float X, Y;
        public Vec2(float x, float y) { X = x; Y = y; }
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public Vec2 Normalized { get { float l = Length; return l < 1e-5f ? new Vec2(0, 0) : new Vec2(X / l, Y / l); } }
        public static float Dist(Vec2 a, Vec2 b) => (a - b).Length;
        public override string ToString() => $"({X:0.0},{Y:0.0})";
    }
}
