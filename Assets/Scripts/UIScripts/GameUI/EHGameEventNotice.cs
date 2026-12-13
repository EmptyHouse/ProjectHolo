using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.PlayerState;

using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// "Counter" / "Break!" notice. A view of the notice saved in EHPlayerState: the animation is set to the number of
    /// frames since the notice fired, so a notice for a hit that a rollback undid disappears.
    /// </summary>
    public class EHGameEventNotice : MonoBehaviour
    {
        private const string EventNoticeClipName = "EventNoticeShow";
        private readonly int Anim_EventNoticeShow = Animator.StringToHash(EventNoticeClipName);
    
        private Animator Anim;
        [SerializeField] private TMP_Text EventNoticeText;

        private EHPlayerState PlayerState;
        private int AnimationFrames = 1;
        private int ShownNoticeTick = -1;
        private int ShownFrame = -1;
        private EEventNoticeType? ShownType;

        private void Awake()
        {
            Anim = GetComponent<Animator>();
        }

        public void InitializeBindCharacter(EHPlayableCharacter Character)
        {
            PlayerState = Character.CharacterController.PlayerState;
            AnimationFrames = EHHUDAnimation.SetUpTickDriven(Anim, EventNoticeClipName);
        }

        /// <param name="CurrentTick">GameState.r_SimulationTick</param>
        public void RefreshFromGameState(int CurrentTick)
        {
            if (!PlayerState) return;

            int NoticeTick = PlayerState.r_EventNoticeTick;
            if (NoticeTick < 0 && ShownFrame < 0) return; // no notice yet, leave it hidden

            EEventNoticeType NoticeType = PlayerState.r_LastEventNoticeType;
            if (ShownType != NoticeType)
            {
                ShownType = NoticeType;
                EventNoticeText.text = GetNoticeText(NoticeType);
            }

            int Frame = NoticeTick < 0 ? AnimationFrames : Mathf.Clamp(CurrentTick - NoticeTick, 0, AnimationFrames);
            if (Frame == ShownFrame && NoticeTick == ShownNoticeTick) return;
            ShownFrame = Frame;
            ShownNoticeTick = NoticeTick;
            EHHUDAnimation.ShowFrame(Anim, Anim_EventNoticeShow, Frame, AnimationFrames);
        }

        private static string GetNoticeText(EEventNoticeType EventNoticeType)
        {
            switch (EventNoticeType)
            {
                case EEventNoticeType.Counter:
                    return "Counter";
                case EEventNoticeType.ThrowBreak:
                    return "Break!";
            }
            return "";
        }
    }
}
