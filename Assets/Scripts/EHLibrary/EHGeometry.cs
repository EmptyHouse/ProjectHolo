using EmptyHouseGames.ProjectHolo;

[System.Serializable]
public struct FRect2D
{
    public FVector2 RectPosition;
    public FVector2 RectSize;

    public FVector2 MinBounds { get { return RectPosition; } }
    public FVector2 MaxBounds { get { return RectPosition + RectSize; } }

    public bool IsOverlappingRect(FRect2D Other)
    {
        if (MinBounds.X >= Other.MaxBounds.X || Other.MinBounds.X >= MaxBounds.X) { return false; }
        if (MinBounds.Y >= Other.MaxBounds.Y || Other.MinBounds.Y >= MaxBounds.Y) { return false; }
        return true;
    }

    public override string ToString()
    {
        return "RectPos: [X: " + RectPosition.X + " Y: " + RectPosition.Y + "] Size: [X: " + RectSize.X + " Y: " + RectSize.Y + "]"; 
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
