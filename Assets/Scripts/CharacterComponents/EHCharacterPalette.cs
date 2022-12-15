using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterPalette : MonoBehaviour
{
    private Texture2D AltColorPalette;

    public void AssignColorPalette(Texture2D DefaultTexture, Texture2D ColorPalette)
    {
        if (DefaultTexture == null || ColorPalette == null)
        {
            Debug.LogWarning("No Default or Alt Texture Set...");
            return;
        }
        
        AltColorPalette = ColorPalette;
        Texture2D swapTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false, false);
        swapTexture.filterMode = FilterMode.Point;
        swapTexture.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < swapTexture.width; ++i)
        {
            for (int j = 0; j < swapTexture.height; ++j)
            {
                swapTexture.SetPixel(i, j, new Color(0, 0, 0, 0));
            }
        }
        Color DefaultPixelCol;
        Color32 PixelCol;
        HashSet<Vector2Int> VerifySet = new HashSet<Vector2Int>();
        for (int i = 0; i < DefaultTexture.width; ++i)
        {
            for (int j = 0; j < DefaultTexture.height; ++j)
            {
                DefaultPixelCol = DefaultTexture.GetPixel(i, j);
                int redIndex = (int)(255f * (DefaultPixelCol.r));
                int greenIndex = (int)(255f * (DefaultPixelCol.g));
                PixelCol = ColorPalette.GetPixel(i, j);
                
                if (DefaultPixelCol.a != 0)
                {
                    if (!VerifySet.Add(new Vector2Int(redIndex, greenIndex)))
                    {
                        Debug.LogError("There was a duplicate " + " " + DefaultPixelCol + " " + redIndex + " " + greenIndex);
                    }
                    else
                    {
                        swapTexture.SetPixel(redIndex, greenIndex, PixelCol);
                    }
                }
            }
        }
        
        swapTexture.Apply();
        SpriteRenderer CharacterRenderer = GetComponentInChildren<SpriteRenderer>();
        CharacterRenderer.material.SetTexture("_SwapTex", swapTexture);
    }
}
