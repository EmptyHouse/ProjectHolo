using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;
using EmptyHouseGames.ProjectHolo.UI.Shared;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    /// <summary>
    /// One replay in the replay list: its number, file name, when it was recorded, the stage, the game version and the
    /// characters. A file that can't be read shows a message in place of the match details. A replay from a version this
    /// one can't play is see-through.
    /// </summary>
    public class EHReplayRow : EHButton
    {
        private const string DateFormat = "yyyy-MM-dd HH:mm";

        [SerializeField] private TMP_Text IndexText;
        [SerializeField] private TMP_Text FileNameText;
        [SerializeField] private TMP_Text DateText;
        [SerializeField] private EHLocalizedTextComponent StageText;
        [SerializeField] private TMP_Text VersionText;
        [Tooltip("One per player, left to right")]
        [SerializeField] private Image[] PlayerIcons;
        [Tooltip("Shown in place of the match details when the file can't be read")]
        [SerializeField] private EHLocalizedTextComponent UnreadableText;

        [Header("Colors")]
        [SerializeField] private Color TextColor = Color.white;
        [SerializeField] private Color UnreadableColor = new Color(.7f, .7f, .7f);

        [Header("Incompatible Versions")]
        [SerializeField] private CanvasGroup RowCanvasGroup;
        [Tooltip("How see-through the row is when this version of the game can't play the replay")]
        [Range(0, 1)]
        [SerializeField] private float IncompatibleAlpha = .35f;

        private readonly FText UnreadableId = "Rpl_Unreadable";

        private EHReplayFileEntry entry;

        public EHReplayFileEntry Entry => entry;

        public void ShowEntry(int Number, EHReplayFileEntry Entry)
        {
            entry = Entry;
            RowCanvasGroup.alpha = Entry.IsFromIncompatibleVersion() ? IncompatibleAlpha : 1;
            bool IsReadable = Entry.IsReadable();
            Color RowTextColor = IsReadable ? TextColor : UnreadableColor;
            IndexText.text = Number.ToString(CultureInfo.InvariantCulture) + ".";
            IndexText.color = RowTextColor;
            FileNameText.text = Entry.GetFileName();
            FileNameText.color = RowTextColor;
            DateText.text = Entry.RecordedTime.ToString(DateFormat, CultureInfo.InvariantCulture);
            DateText.color = RowTextColor;

            StageText.gameObject.SetActive(IsReadable);
            VersionText.gameObject.SetActive(IsReadable);
            UnreadableText.gameObject.SetActive(!IsReadable);
            if (!IsReadable)
            {
                UnreadableText.SetText(UnreadableId);
                UnreadableText.SetTextColor(UnreadableColor);
                foreach (Image Icon in PlayerIcons) Icon.gameObject.SetActive(false);
                return;
            }

            EHReplayData Replay = Entry.Replay;
            EHDataTableManager DataTables = EHGameInstance.Instance.DataTableManager;
            EHWorldDataRow Stage = DataTables.GetWorldDataById(Replay.WorldId);
            if (Stage != null)
            {
                StageText.SetText(Stage.DisplayName);
            }
            else
            {
                // A stage this version doesn't have
                StageText.TextComponent.text = Replay.WorldId;
            }

            VersionText.text = Replay.GameVersion;
            VersionText.color = TextColor;

            for (int i = 0; i < PlayerIcons.Length; ++i)
            {
                EHCharacterData Character = i < Replay.Players.Count ? DataTables.GetCharacterDataById(Replay.Players[i].CharacterId) : null;
                PlayerIcons[i].gameObject.SetActive(Character != null && Character.CharacterIcon != null);
                if (Character != null) PlayerIcons[i].sprite = Character.CharacterIcon;
            }
        }
    }
}
