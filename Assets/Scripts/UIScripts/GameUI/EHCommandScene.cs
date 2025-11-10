using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;


namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHCommandScene : EHBaseScene
    {
        private string[] CharacterIdList = new[]
        {
            "gura",
            "ina",
            "kiara"
        };

        [SerializeField] private EHUIInputKey InputKey;
        private List<EHCommandSegment> CommandSegments = new List<EHCommandSegment>();
        [SerializeField] private ScrollRect CommandScroll;
        [SerializeField] private Image CharacterPortrait;
        [FormerlySerializedAs("TitleText")] [SerializeField]
        private EHLocalizedTextComponent TitleTextComponent;
        [SerializeField] private EHCommandSegment SegmentPrefab;

        private int CurrentIndex = -1;
        private int CachedInputDirection;
        private FText titleText = "Com_Tit";
        protected override void Start()
        {
            base.Start();
            CommandScroll.content.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (CachedInputDirection == 0) return;
        
            CommandScroll.content.anchoredPosition = new Vector2(0,  CommandScroll.content.anchoredPosition.y - 
                                                                     (CachedInputDirection * CommandScroll.scrollSensitivity * Time.deltaTime));
        }

        public override void OnShowScene()
        {
            base.OnShowScene();
            AssociatedHUD.UIPlayerController.OnDirectionalEvent += OnDirectionalEvent;
            StartCoroutine(ShowAfterOneFrame());
        }

        public override void OnHideScene()
        {
            base.OnHideScene();
            AssociatedHUD.UIPlayerController.OnDirectionalEvent -= OnDirectionalEvent;
        }

        public void OnDirectionalEvent(FVector2Int Direction, int Index)
        {
            CachedInputDirection = Direction.Y;
        }

        public override void OnRebindButtonPressed(bool IsDown, int Index)
        {
            base.OnRebindButtonPressed(IsDown, Index);
            if (IsDown)
                SetNextCharacter();
        }

        public void SetPlayerControllerNum(int PlayerIndex)
        {
            EHBaseController Controller = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerIndex);
            InputKey.SetControllerTypeByPlayerIndex(PlayerIndex);
            if (Controller != null)
            {
                string CharacterId = Controller.PossessedCharacter.GetCharacterId();
                for (int i = 0; i < CharacterIdList.Length; ++i)
                {
                    if (CharacterId == CharacterIdList[i])
                    {
                        CurrentIndex = i;
                        SetupCharacterCommands(CharacterId);
                        return;
                    }
                }
                Debug.LogWarning("Could not find associated CharacterId: " + CharacterId);
            }

            CurrentIndex = 0;
            SetupCharacterCommands(CharacterIdList[CurrentIndex]);
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            PopMe();
        }

        private void SetupCharacterCommands(string CharacterId)
        {
            CommandScroll.content.position = Vector2.zero;
            EHCharacterData Data = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            CharacterPortrait.sprite = Data.CharacterSelectImage;
            TitleTextComponent.SetTextWithParams(titleText, Data.CharacterName);
            HideAllCommandSegments();
            for (int i = 0; i < Data.CharacterCommandList.Count; ++i)
            {
                SetCommandSegment(i, Data.CharacterCommandList[i]);
            }
        }

        private void SetCommandSegment(int Index, EHCharacterCommandData CommandData)
        {
            EHCommandSegment Segment;
            if (CommandSegments.Count < Index)
            {
                Segment = CommandSegments[Index];
            }
            else
            {
                Segment = Instantiate(SegmentPrefab, CommandScroll.content);
                CommandSegments.Add(Segment);
            }

            Segment.gameObject.SetActive(true);
            Segment.SetCommandData(CommandData);
        }

        private void HideAllCommandSegments()
        {
            foreach (EHCommandSegment Segment in CommandSegments) { Segment.gameObject.SetActive(false);}
        }

        private void SetNextCharacter()
        {
            CurrentIndex = (CurrentIndex + 1) % CharacterIdList.Length;
            SetupCharacterCommands(CharacterIdList[CurrentIndex]);
        }

        private IEnumerator ShowAfterOneFrame()
        {
            yield return null;
            CommandScroll.content.anchoredPosition = Vector2.zero;
        }
    }
}