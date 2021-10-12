using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct EHVector2
{
    public float X, Y;

    public EHVector2(float X, float Y)
    {
        this.X = X;
        this.Y = Y;
    }

    public static readonly EHVector2 Up = new EHVector2(0, 1);
    public static readonly EHVector2 Down = new EHVector2(0, -1);
    public static readonly EHVector2 Right = new EHVector2(1, 0);
    public static readonly EHVector2 Left = new EHVector2(-1, 0);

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
        return "[X: " + X + " Y: " + Y + "]";
    }
}