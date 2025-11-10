using EmptyHouseGames.ProjectHolo.DataTables;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHCommandSegment : MonoBehaviour
    {
        [SerializeField] private TMP_Text CommandNameText;
        [SerializeField] private Image CommandIcon;
        [SerializeField] private Image CharacterSprite;

        public void SetCommandData(EHCharacterCommandData CommandData)
        {
            CommandNameText.text = CommandData.CommandName;
            CommandIcon.sprite = CommandData.CommandIcons;
            CharacterSprite.sprite = CommandData.CommandImage;
        }
    }

}
