using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterPreview : MonoBehaviour
{
    [SerializeField]
    private AnimationClip TestClip;
    private Animator PreviewAnimator;
    private Animation anim;

    #region monobehaviour methods
    private void Awake()
    {
        PreviewAnimator = GetComponent<Animator>();
        anim = GetComponent<Animation>();
        UpdateCharacterPreview("labrys");
    }
    #endregion monobehaivour methods

    public void UpdateCharacterPreview(string CharacterId)
    {
        //anim.clip = TestClip;
        //anim.Play();
    }
}
