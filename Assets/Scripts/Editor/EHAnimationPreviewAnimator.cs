using EmptyHouseGames.ProjectHolo.Animation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.EditorTools
{
    /// <summary>
    /// Match prefabs have no Animator: EHStateMachine applies baked data instead. The Animation window still needs one to
    /// edit and preview clips, so opening such a prefab in prefab mode adds a temporary Animator that plays the state
    /// machine's Animation Controller. It is never saved into the prefab.
    /// </summary>
    [InitializeOnLoad]
    internal static class EHAnimationPreviewAnimator
    {
        static EHAnimationPreviewAnimator()
        {
            PrefabStage.prefabStageOpened += AddPreviewAnimators;
        }

        private static void AddPreviewAnimators(PrefabStage Stage)
        {
            foreach (EHStateMachine StateMachine in Stage.prefabContentsRoot.GetComponentsInChildren<EHStateMachine>(true))
            {
                RuntimeAnimatorController Controller = StateMachine.Editor_AnimationController;
                if (!Controller || StateMachine.GetComponent<Animator>()) continue;
                Animator Preview = StateMachine.gameObject.AddComponent<Animator>();
                Preview.hideFlags = HideFlags.DontSave;
                Preview.runtimeAnimatorController = Controller;
                // Clip events are fired by EHStateMachine from the baked data, never by an Animator
                Preview.fireEvents = false;
            }
        }
    }
}
