using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class EHParallax : MonoBehaviour
{
    public ParallaxNode[] BackgroundLayers;
    [SerializeField]
    private Transform CameraTransform;
    [SerializeField] 
    private Color CameraBackgroundColor;

    private void Start()
    {
        if (EHGameInstance.Instance)
        {
            EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
            CameraTransform = LocalGameMode.MainGameCamera.transform;
            EHFollowCamera FollowCamera = LocalGameMode.MainGameCamera;
            FollowCamera.SetCameraBackgroundColor(CameraBackgroundColor);
        }
        for (int i = 0; i < BackgroundLayers.Length; ++i)
        {
            BackgroundLayers[i].SpriteLength = BackgroundLayers[i].SpriteRenderer.bounds.size.x;
            BackgroundLayers[i].StartPosition = BackgroundLayers[i].SpriteRenderer.transform.position.x;
            BackgroundLayers[i].ParallaxEffectAmount = BackgroundLayers[i].SpriteRenderer.transform.localPosition.z / 10f;
        }

        enabled = CameraTransform != null;
        if (BackgroundLayers.Length <= 0)
        {
            enabled = false;
        }
    }

    private void OnValidate()
    {
        int i = 0;
        foreach (ParallaxNode BGNode in BackgroundLayers)
        {
            if (BGNode.SpriteRenderer)
            {
                BGNode.SpriteRenderer.sortingOrder = --i;
            }
        }
    }


    private void LateUpdate()
    {
        Vector3 CameraPosition = CameraTransform.position;

        foreach (ParallaxNode Layer in BackgroundLayers)
        {
            float temp = (CameraPosition.x * (1 - Layer.ParallaxEffectAmount));
            float dist = (CameraPosition.x * Layer.ParallaxEffectAmount);

            Layer.SpriteRenderer.transform.position = new Vector3(Layer.StartPosition + dist, Layer.SpriteRenderer.transform.position.y, Layer.SpriteRenderer.transform.position.z);
            if (temp > Layer.StartPosition + Layer.SpriteLength)
            {
                Layer.StartPosition += Layer.SpriteLength;
            }
            else if (temp < Layer.StartPosition - Layer.SpriteLength)
            {
                Layer.StartPosition -= Layer.SpriteLength;
            }
        }
    }

    [System.Serializable]
    public class ParallaxNode
    {
        public SpriteRenderer SpriteRenderer;
        [System.NonSerialized]
        public float ParallaxEffectAmount;
        [System.NonSerialized]
        public float SpriteLength;
        [System.NonSerialized]
        public float StartPosition;
    }
}