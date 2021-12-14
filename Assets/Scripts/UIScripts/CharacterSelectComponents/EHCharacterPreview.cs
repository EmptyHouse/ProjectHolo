using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterPreview : MonoBehaviour
{
    private const string IdleTag = "_Idle";
    [SerializeField]
    private AnimationClip TestClip;
    private Animator PreviewAnimator;

    #region monobehaviour methods
    private void Awake()
    {
        PreviewAnimator = GetComponent<Animator>();
        UpdateCharacterPreview("labrys");
    }
    #endregion monobehaivour methods

    public void UpdateCharacterPreview(string CharacterId)
    {
        PreviewAnimator.Play(CharacterId + IdleTag);
    }
}
