using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class EHDebug
{
    public static void DebugDrawBox2D(FRect2D BoxParams)
    {
        DebugDrawBox2D(BoxParams, Color.red);
    }

    public static void DebugDrawBox2D(FRect2D BoxParams, Color BoxColor, bool Fill = false)
    {
#if UNITY_EDITOR
        Rect UnityRect = new Rect(BoxParams.MinBounds, BoxParams.RectSize);
        Color FillColor = BoxColor;
        if (Fill) FillColor.a = .25f;
        else FillColor.a = 0;
        Handles.DrawSolidRectangleWithOutline(UnityRect, FillColor, BoxColor);
#endif
    }
}