using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.TextCore.Text;

public enum EHitFXType
{
    HitConfirm,
    HitBlocked,
    TechEffect,
    JumpEffect,
    PushBlock,
    SuperEffect,
    Dash,
    GuraSplash,
}

public class EHHitFX : EHSpawnableActor
{
    private int GameFXLayer;
    private int DefaultLayer;
    [SerializeField]
    private List<FAnimProperties> FXClips = new List<FAnimProperties>();
    public EHitFXType HitFXType { get; private set; }
    [SerializeField] 
    private SpriteRenderer FXSprite;

    protected override void Awake()
    {
        base.Awake();
        GameFXLayer = LayerMask.NameToLayer("GameFX");
        DefaultLayer = LayerMask.NameToLayer("Default");
    }

    protected void OnValidate()
    {
        if (!Application.isEditor) return;
        foreach (FAnimProperties AnimProperty in FXClips)
        {
            if (AnimProperty.Clip)
                AnimProperty.ClipHash = Animator.StringToHash(AnimProperty.Clip.name);
        }
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        transform.rotation = Quaternion.identity;
    }

    public void StartHitFX(EHitFXType HitFXType, bool ShouldFlip = false)
    {
        this.HitFXType = HitFXType;
        int FXIndex = (int) HitFXType;
        if (FXIndex >= FXClips.Count)
        {
            Debug.LogWarning("Invalid parameter...");
            return;
        }
        FAnimProperties FXClip = FXClips[FXIndex];
        ActorStateMachine.PlayState(FXClip.ClipHash);
        r_Scale = new Vector2(ShouldFlip ? -1 : 1, 1);
        switch (HitFXType)
        {
            case EHitFXType.JumpEffect:
                FXSprite.gameObject.layer = DefaultLayer;
                break;
            default:
                FXSprite.gameObject.layer = GameFXLayer;
                break;
        }
    }
    
    // Called by the animator and will tell us to destroy our effect. This will have to be replaced by a spawnpool that will play nicely with rollback
    public void OnFXAnimationComplete()
    {
        DespawnMe();
    }

    [System.Serializable]
    private class FAnimProperties
    {
        public EHState Clip;
        [HideInInspector, SerializeField] 
        public int ClipHash;
    }
}
