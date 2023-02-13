using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[System.Serializable]
public struct FRect2D
{
    public FVector2 RectPosition { get { return rectPosition; } set { rectPosition = value; OnRectValuesUpdated(); } }
    public FVector2 RectSize { get { return rectSize; } set { rectSize = value; OnRectValuesUpdated(); } }
    private FVector2 rectPosition;
    private FVector2 rectSize;

    public FVector2 MinBounds { get; private set; }
    public FVector2 MaxBounds { get; private set; }

    public bool IsOverlappingRect(FRect2D Other)
    {
        if (MinBounds.X >= Other.MaxBounds.X || Other.MinBounds.X >= MaxBounds.X) { return false; }
        if (MinBounds.Y >= Other.MaxBounds.Y || Other.MinBounds.Y >= MaxBounds.Y) { return false; }
        return true;
    }

    public bool IsPointInsideRect(FVector2 Point)
    {
        return Point.X >= MinBounds.X && Point.X <= MaxBounds.X && Point.Y >= MinBounds.Y
               && Point.Y <= MaxBounds.Y;
    }

    public static FRect2D GetOverlappingRect(FRect2D R1, FRect2D R2)
    {
        float MaxX = Mathf.Min(R1.MaxBounds.X, R2.MaxBounds.X);
        float MinX = Mathf.Max(R1.MinBounds.X, R2.MinBounds.X);
        float MaxY = Mathf.Min(R1.MaxBounds.Y, R2.MaxBounds.Y);
        float MinY = Mathf.Max(R1.MinBounds.Y, R2.MinBounds.Y);
        return new FRect2D()
        {
            RectPosition = new FVector2(MinX, MinY),
            RectSize = new FVector2(MaxX - MinX, MaxY - MinY),
        };
    }
    
    public override string ToString()
    {
        return "RectPos: [X: " + RectPosition.X + " Y: " + RectPosition.Y + "] Size: [X: " + RectSize.X + " Y: " + RectSize.Y + "]"; 
    }

    private void OnRectValuesUpdated()
    {
        MinBounds = new FVector2(Mathf.Min(rectPosition.X, rectPosition.X + rectSize.X), Mathf.Min(rectPosition.Y, rectPosition.Y + rectSize.Y));
        MaxBounds = new FVector2(Mathf.Max(rectPosition.X, rectPosition.X + rectSize.X), Mathf.Max(rectPosition.Y, rectPosition.Y + rectSize.Y));
    }

    public FVector2 GetCenterPoint()
    {
        return (MinBounds + MaxBounds) / 2;
    }
}

[System.Serializable]
public struct FLine2D
{
    public FVector2 OriginPosition { get { return origin; } set { origin = value; end = origin + dir; } }
    private FVector2 origin;
    public FVector2 EndPosition { get { return end; } set { end = value; dir = end - origin; } }
    private FVector2 end;
    public FVector2 Direction { get { return dir; }  set { dir = value; end = origin + dir; } }
    private FVector2 dir;

}
