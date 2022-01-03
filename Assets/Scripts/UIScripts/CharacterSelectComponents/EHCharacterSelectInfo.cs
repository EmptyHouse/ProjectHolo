using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectInfo : MonoBehaviour
    {
        [SerializeField]
        private Text CharacterName;

        public void UpdateFromCharacterData(EHCharacterData CharacterData)
        {
            if (CharacterData == null)
            {
                Debug.LogWarning("Character Data Was Null");
                return;
            }
            CharacterName.text = CharacterData.CharacterName;
        }
    }
}