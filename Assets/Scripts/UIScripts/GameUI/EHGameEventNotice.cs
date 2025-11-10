using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.PlayerState;

using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHGameEventNotice : MonoBehaviour
    {
        private readonly int Anim_EventNoticeShow = Animator.StringToHash("EventNoticeShow");
    
        private Animator Anim = new();
        [SerializeField] private TMP_Text EventNoticeText;

        private void Awake()
        {
            Anim = GetComponent<Animator>();
        }

        public void InitializeBindCharacter(EHPlayableCharacter Character)
        {
            Character.CharacterController.PlayerState.OnEventNotice += OnEventNoticeType;
        }

        public void OnEventNoticeType(EEventNoticeType EventNoticeType)
        {
            string TextToDisplay = "";
            switch (EventNoticeType)
            {
                case EEventNoticeType.Counter:
                    TextToDisplay = "Counter";
                    break;
                case EEventNoticeType.ThrowBreak:
                    TextToDisplay = "Break!";
                    break;
            }

            EventNoticeText.text = TextToDisplay;
            Anim.Play(Anim_EventNoticeShow);
        }
    }
}

