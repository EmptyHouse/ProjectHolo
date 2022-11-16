using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectInfo : MonoBehaviour
    {
        private readonly int Anim_SelectChangeAnim = Animator.StringToHash("OnSelect");
        [SerializeField]
        private Text CharacterName;
        [SerializeField]
        private Image CharacterPortrait;

        private Animator CharacterSelectAnim;

        private void Awake()
        {
            CharacterSelectAnim = GetComponent<Animator>();
        }

        public void UpdateFromCharacterData(EHCharacterData CharacterData)
        {
            if (CharacterData == null)
            {
                Debug.LogWarning("Character Data Was Null");
                return;
            }
            CharacterName.text = CharacterData.CharacterName;
            CharacterPortrait.sprite = CharacterData.CharacterSelectImage;
            CharacterSelectAnim?.Play(Anim_SelectChangeAnim, -1, 0);
        }
    }
}