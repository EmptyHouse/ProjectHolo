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
}

public class EHHitFX : EHSpawnableActor
{
    [SerializeField]
    private List<FAnimProperties> FXClips = new List<FAnimProperties>();
    public EHitFXType HitFXType { get; private set; }
    
    protected void OnValidate()
    {
        if (!Application.isEditor) return;
        foreach (FAnimProperties AnimProperty in FXClips)
        {
            if (AnimProperty.Clip)
                AnimProperty.ClipHash = Animator.StringToHash(AnimProperty.Clip.name);
        }
    }

    public void StartHitFX(EHitFXType HitFXType)
    {
        this.HitFXType = HitFXType;
        int FXIndex = (int) HitFXType;
        if (FXIndex >= FXClips.Count)
        {
            Debug.LogWarning("Invalid parameter...");
            return;
        }
        FAnimProperties FXClip = FXClips[FXIndex];
        CharacterAnimator.PlayClipByHash(FXClip.ClipHash);
    }
    
    // Called by the animator and will tell us to destroy our effect. This will have to be replaced by a spawnpool that will play nicely with rollback
    public void OnFXAnimationComplete()
    {
        EHGameInstance.DestroyActor(this);
    }

    [System.Serializable]
    private class FAnimProperties
    {
        public AnimationClip Clip;
        [HideInInspector, SerializeField] 
        public int ClipHash;
    }
}
