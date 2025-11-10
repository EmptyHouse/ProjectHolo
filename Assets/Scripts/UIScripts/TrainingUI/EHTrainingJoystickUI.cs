using System;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Controllers;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrainingJoystickUI : MonoBehaviour
    {
        [SerializeField]
        private EHTrailingLine PrefabTrailingLine;
        private Queue<EHTrailingLine> TrailingLines = new Queue<EHTrailingLine>();
    
        [SerializeField] private float JoystickOffset;
        [SerializeField] private Image JoystickIcon;

        private EHBaseController CachedPlayerOneController;
        private FVector2 PreviousPosition;

        public void SetJoystickPosition(EHPlayerController.EButtonInput JoystickInput)
        {
            FVector2 JoyVec = Vector2.zero;
            JoyVec += FVector2.Up * ((JoystickInput & EHBaseController.EButtonInput.Up) != 0 ? 1f : 0f);
            JoyVec += FVector2.Right * ((JoystickInput & EHBaseController.EButtonInput.Right) != 0 ? 1f : 0f);
            JoyVec += FVector2.Down * ((JoystickInput & EHBaseController.EButtonInput.Down) != 0 ? 1f : 0f);
            JoyVec += FVector2.Left * ((JoystickInput & EHBaseController.EButtonInput.Left) != 0 ? 1f : 0f);
            FVector2 AdjustedJoyPosition = JoyVec * JoystickOffset;
            JoystickIcon.rectTransform.localPosition = AdjustedJoyPosition;
            EHTrailingLine DrawLine = GetNextAvailableTrailingLine();
            DrawLine.StartTrailingLine(this, PreviousPosition, AdjustedJoyPosition);
            PreviousPosition = AdjustedJoyPosition;
        }

        public EHTrailingLine GetNextAvailableTrailingLine()
        {
            EHTrailingLine NextLine;
            if (TrailingLines.Count > 0)
            {
                NextLine = TrailingLines.Dequeue();
                NextLine.gameObject.SetActive(true);
                return NextLine;
            }

            NextLine = Instantiate(PrefabTrailingLine, this.transform);
            return NextLine;
        }

        public void OnTrailingLineComplete(EHTrailingLine TrailingLine)
        {
            TrailingLine.gameObject.SetActive(false);
            TrailingLines.Enqueue(TrailingLine);
        }
    }
}

