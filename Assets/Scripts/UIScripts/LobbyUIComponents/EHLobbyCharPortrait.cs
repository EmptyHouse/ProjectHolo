using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class EHLobbyCharPortrait : MonoBehaviour
{
    private readonly int Anim_PortraitTalking = Animator.StringToHash("Talking");
    private Animator Anim;
    
    private void Awake()
    {
        Anim = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        StartCoroutine(BobCharacterPortrait());
    }

    private IEnumerator BobCharacterPortrait()
    {
        bool IsTalking = false;
        yield return null;
        Anim.SetBool(Anim_PortraitTalking, IsTalking);
        while (true)
        {
            float RandomTime = Random.Range(1, 5);
            yield return new WaitForSeconds(RandomTime);
            IsTalking = !IsTalking;
            Anim.SetBool(Anim_PortraitTalking, IsTalking);
        }
    }
}
