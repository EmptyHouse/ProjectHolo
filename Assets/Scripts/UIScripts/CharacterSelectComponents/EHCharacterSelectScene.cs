using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectScene : EHBaseScene
    {
        private float EndTime;
        [SerializeField] 
        private TMP_Text TimeRemainingText;
        
        [SerializeField]
        private List<EHCharacterSelectInfo> CharacterInfoList = new List<EHCharacterSelectInfo>();

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
        }

        private void Update()
        {
            float TimeRemaining = EndTime - Time.time;
            TimeRemainingText.text = string.Format("00", TimeRemaining.ToString());
        }
        #endregion monobehaviour methods

        #region override methods
        protected override void SelectUIElement(int SelectableIndex)
        {
            base.SelectUIElement(SelectableIndex);
            SelectableIndex = EHMath.Mod(SelectableIndex, SelectableUIList.Count);
            
            string CharacterId = ((EHCharacterIcon)SelectableUIList[SelectableIndex]).CharacterId; ;
            if (!string.IsNullOrEmpty(CharacterId))
            {
                EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
                CharacterInfoList[0].UpdateFromCharacterData(CharacterData);
            }
            
        }

        public override void ShowScene()
        {
            base.ShowScene();
            EndTime = Time.time + 60;
        }
        #endregion override methods
    }
}