using UnityEngine;

[System.Serializable]
public struct FVector2
{
    public float X, Y;

    public FVector2(float X) : this(X, 0) { }

    public FVector2(float X, float Y)
    {
        this.X = X;
        this.Y = Y;
    }

    public static readonly FVector2 Up = new FVector2(0, 1);
    public static readonly FVector2 Down = new FVector2(0, -1);
    public static readonly FVector2 Right = new FVector2(1, 0);
    public static readonly FVector2 Left = new FVector2(-1, 0);
    public static readonly FVector2 One = new FVector2(1, 1);
    public static readonly FVector2 Zero = new FVector2(0, 0);

    public static implicit operator Vector2(FVector2 ehVec)
        => new Vector2(ehVec.X, ehVec.Y);
    public static implicit operator FVector2(Vector2 v)
        => new FVector2(v.x, v.y);
    public static implicit operator FVector2(Vector3 v)
        => new FVector2(v.x, v.y);
    public static implicit operator Vector3(FVector2 v)
        => new Vector3(v.X, v.Y, 0);
    public static FVector2 operator +(FVector2 a, FVector2 b)
        => new FVector2(a.X + b.X, a.Y + b.Y);
    public static FVector2 operator -(FVector2 a, FVector2 b)
        => new FVector2(a.X - b.X, a.Y - b.Y);
    public static FVector2 operator *(FVector2 a, FVector2 b)
        => new FVector2(a.X * b.X, a.Y * b.Y);
    public static FVector2 operator *(float m, FVector2 a)
        => new FVector2(a.X * m, a.Y * m);
    public static FVector2 operator *(FVector2 a, float m)
        => new FVector2(a.X * m, a.Y * m);
    public static FVector2 operator /(FVector2 a, float m)
        => new FVector2(a.X / m, a.Y / m);
    public override string ToString()
    {
        return "[X: " + X + ", Y: " + Y + "]";
    }
}

[System.Serializable]
public struct FVector2Int
{
    public int X, Y;

    public FVector2Int(int X) : this(X, 0) { }

    public FVector2Int(int X, int Y)
    {
        this.X = X;
        this.Y = Y;
    }

    public static readonly FVector2Int One = new FVector2Int(1, 1);
    public static readonly FVector2Int Zero = new FVector2Int(0, 0);

    public static implicit operator Vector2Int(FVector2Int vec)
        => new Vector2Int(vec.X, vec.Y);
    public static implicit operator FVector2Int(Vector2Int vec)
        => new FVector2Int(vec.x, vec.y);

    public static FVector2Int operator +(FVector2Int a, FVector2Int b)
        => new FVector2Int(a.X + b.X, a.Y + b.Y);
    public static FVector2Int operator -(FVector2Int a, FVector2Int b)
        => new FVector2Int(a.X - b.X, a.Y - b.Y);
    public static FVector2Int operator *(FVector2Int a, FVector2Int b)
        => new FVector2Int(a.X * b.X, a.Y * b.Y);
    public static FVector2Int operator /(FVector2Int a, FVector2Int b)
        => new FVector2Int(a.X / b.X, a.Y / b.Y);
    public static FVector2Int operator *(int m, FVector2Int a)
        => new FVector2Int(m * a.X, m * a.Y);
    public static FVector2Int operator *(FVector2Int a, int m)
        => new FVector2Int(m * a.X, m * a.Y);

    public override string ToString()
    {
        return "[X: " + X + ", Y: " + Y + "]";
    }
}

