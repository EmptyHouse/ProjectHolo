using UnityEngine;

public struct FRect2D
{

    public Vector2 RectPosition;
    public Vector2 RectSize;

    public Vector2 MinBounds { get { return RectPosition; } }
    public Vector2 MaxBounds { get { return RectPosition + RectSize; } }

    public bool IsOverlappingRect(FRect2D Other)
    {
        if (this.MinBounds.x >= Other.MaxBounds.x || Other.MinBounds.x >= this.MaxBounds.x) { return false; }
        if (this.MinBounds.y >= Other.MaxBounds.y || Other.MinBounds.y >= this.MaxBounds.y) { return false; }
        return true;
    }

    public override string ToString()
    {
        return "RectPos: [X: " + RectPosition.x + " Y: " + RectPosition.y + "] Size: [X: " + RectSize.x + " Y: " + RectSize.y + "]"; 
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
