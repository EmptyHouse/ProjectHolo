using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct EHVector2
{
    public float X, Y;

    public EHVector2(float X) : this(X, 0) { }

    public EHVector2(float X, float Y)
    {
        this.X = X;
        this.Y = Y;
    }

    public static readonly EHVector2 Up = new EHVector2(0, 1);
    public static readonly EHVector2 Down = new EHVector2(0, -1);
    public static readonly EHVector2 Right = new EHVector2(1, 0);
    public static readonly EHVector2 Left = new EHVector2(-1, 0);
    public static readonly EHVector2 One = new EHVector2(1, 1);
    public static readonly EHVector2 Zero = new EHVector2(0, 0);

    public static implicit operator Vector2(EHVector2 ehVec)
        => new Vector2(ehVec.X, ehVec.Y);
    public static implicit operator EHVector2(Vector2 v)
        => new EHVector2(v.x, v.y);
    public static implicit operator EHVector2(Vector3 v)
        => new EHVector2(v.x, v.y);
    public static implicit operator Vector3(EHVector2 v)
        => new Vector3(v.X, v.Y, 0);
    public static EHVector2 operator +(EHVector2 a, EHVector2 b)
        => new EHVector2(a.X + b.X, a.Y + b.Y);
    public static EHVector2 operator -(EHVector2 a, EHVector2 b)
        => new EHVector2(a.X - b.X, a.Y - b.Y);
    public static EHVector2 operator *(EHVector2 a, EHVector2 b)
        => new EHVector2(a.X * b.X, a.Y * b.Y);
    public static EHVector2 operator *(float m, EHVector2 a)
        => new EHVector2(a.X * m, a.Y * m);
    public static EHVector2 operator *(EHVector2 a, float m)
        => new EHVector2(a.X * m, a.Y * m);
    public static EHVector2 operator /(EHVector2 a, float m)
        => new EHVector2(a.X / m, a.Y / m);
    public override string ToString()
    {
        return "[X: " + X + ", Y: " + Y + "]";
    }
}

[System.Serializable]
public struct EHVector2Int
{
    public int X, Y;

    public EHVector2Int(int X) : this(X, 0) { }

    public EHVector2Int(int X, int Y)
    {
        this.X = X;
        this.Y = Y;
    }

    public static readonly EHVector2Int One = new EHVector2Int(1, 1);
    public static readonly EHVector2Int Zero = new EHVector2Int(0, 0);

    public static implicit operator Vector2Int(EHVector2Int vec)
        => new Vector2Int(vec.X, vec.Y);
    public static implicit operator EHVector2Int(Vector2Int vec)
        => new EHVector2Int(vec.x, vec.y);

    public static EHVector2Int operator +(EHVector2Int a, EHVector2Int b)
        => new EHVector2Int(a.X + b.X, a.Y + b.Y);
    public static EHVector2Int operator -(EHVector2Int a, EHVector2Int b)
        => new EHVector2Int(a.X - b.X, a.Y - b.Y);
    public static EHVector2Int operator *(EHVector2Int a, EHVector2Int b)
        => new EHVector2Int(a.X * b.X, a.Y * b.Y);
    public static EHVector2Int operator /(EHVector2Int a, EHVector2Int b)
        => new EHVector2Int(a.X / b.X, a.Y / b.Y);
    public static EHVector2Int operator *(int m, EHVector2Int a)
        => new EHVector2Int(m * a.X, m * a.Y);
    public static EHVector2Int operator *(EHVector2Int a, int m)
        => new EHVector2Int(m * a.X, m * a.Y);

    public override string ToString()
    {
        return "[X: " + X + ", Y: " + Y + "]";
    }
}