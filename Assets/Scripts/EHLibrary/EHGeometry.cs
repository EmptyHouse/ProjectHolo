using UnityEngine;

[System.Serializable]
public struct FRect2D
{

    public EHVector2 RectPosition;
    public EHVector2 RectSize;

    public EHVector2 MinBounds { get { return RectPosition; } }
    public EHVector2 MaxBounds { get { return RectPosition + RectSize; } }

    public bool IsOverlappingRect(FRect2D Other)
    {
        if (this.MinBounds.X >= Other.MaxBounds.X || Other.MinBounds.X >= this.MaxBounds.X) { return false; }
        if (this.MinBounds.Y >= Other.MaxBounds.Y || Other.MinBounds.Y >= this.MaxBounds.Y) { return false; }
        return true;
    }

    public override string ToString()
    {
        return "RectPos: [X: " + RectPosition.X + " Y: " + RectPosition.Y + "] Size: [X: " + RectSize.X + " Y: " + RectSize.Y + "]"; 
    }
}


public struct FLine2D
{
    public Vector2 OriginPosition { get { return origin; } set { origin = value; end = origin + dir; } }
    private Vector2 origin;
    public Vector2 EndPosition { get { return end; } set { end = value; dir = end - origin; } }
    private Vector2 end;
    public Vector2 Direction { get { return dir; }  set { dir = value; end = origin + dir; } }
    private Vector2 dir;

}
