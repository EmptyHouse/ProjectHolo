using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

/// <summary>
/// The letterbox bars shown during a super. A view of the super attack effect: each frame the effect reports which
/// clip and frame to show (from its saved counters), and the HUD draws that after the frame. If no super reported
/// anything on the frame being drawn, the bars are hidden. This keeps them right after a rollback.
/// </summary>
public class EHCinematicUI : MonoBehaviour
{
    public enum ECinematicState
    {
        Intro,
        Outro,
        None,
    }
    
    [SerializeField]
    private AnimationClip IntroAnimationClip;
    [SerializeField]
    private AnimationClip OutroAnimationClip;

    private Animator CinematicScreenAnimator;
    private int IntroClipId;
    private int OutroClipId;
    private int IntroFrames = 1;
    private int OutroFrames = 1;

    // Reported by the super attack effect during a game tick
    private ECinematicState RequestedState = ECinematicState.None;
    private int RequestedFrame;
    private int RequestedTick = -1;

    // What is on screen
    private ECinematicState ShownState = ECinematicState.None;
    private int ShownFrame = -1;

    private void Awake()
    {
        CinematicScreenAnimator = GetComponent<Animator>();
        CinematicScreenAnimator.speed = 0; // only moves when we set its frame
        IntroClipId = Animator.StringToHash(IntroAnimationClip.name);
        OutroClipId = Animator.StringToHash(OutroAnimationClip.name);
        IntroFrames = Mathf.Max(1, Mathf.RoundToInt(IntroAnimationClip.length / EHTime.FixedDeltaTime));
        OutroFrames = Mathf.Max(1, Mathf.RoundToInt(OutroAnimationClip.length / EHTime.FixedDeltaTime));
    }

    /// <summary>
    /// Called by the super attack effect every tick it is active, with the frame of the given clip to show
    /// </summary>
    public void RequestFrame(ECinematicState CinematicState, int Frame)
    {
        RequestedState = CinematicState;
        RequestedFrame = Frame;
        RequestedTick = EHGameInstance.Instance.GameState.r_SimulationTick;
    }

    /// <param name="CurrentTick">GameState.r_SimulationTick</param>
    public void RefreshFromGameState(int CurrentTick)
    {
        ECinematicState State = RequestedTick == CurrentTick ? RequestedState : ECinematicState.None;
        int Frame = State == ECinematicState.None ? 0 : RequestedFrame;
        if (State == ShownState && Frame == ShownFrame) return;
        ShownState = State;
        ShownFrame = Frame;
        switch (State)
        {
            case ECinematicState.Intro:
                ShowFrame(IntroClipId, Frame, IntroFrames);
                break;
            case ECinematicState.Outro:
                ShowFrame(OutroClipId, Frame, OutroFrames);
                break;
            default:
                ShowFrame(IntroClipId, 0, 1); // the start of the intro has the bars hidden
                break;
        }
    }

    private void ShowFrame(int ClipId, int Frame, int FramesInAnimation)
    {
        CinematicScreenAnimator.Play(ClipId, 0, (float)Frame / FramesInAnimation);
        CinematicScreenAnimator.Update(0);
    }
}
