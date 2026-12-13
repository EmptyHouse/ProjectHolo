using System;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.World
{
    public class EHParticleCameraFollow : MonoBehaviour
    {
        [Flags]
        private enum EFollowConstraints
        {
            LockVertical = 0x01,
            LockHorizontal = 0x02,
        }
    
        [SerializeField]
        private EFollowConstraints FollowConstraints;

        private Transform CameraFollowTransform;
    
        private void Start()
        {
            if (EHGameInstance.Instance)
            {
                EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
                CameraFollowTransform = LocalGameMode.MainGameCamera.transform;
            }

            enabled = CameraFollowTransform != null;
        }

        private void Update()
        {
            Vector3 CameraPosition = CameraFollowTransform.position;
            if ((FollowConstraints & EFollowConstraints.LockVertical) != 0)
            {
                CameraPosition.y = transform.position.y;
            }

            if ((FollowConstraints & EFollowConstraints.LockHorizontal) != 0)
            {
                CameraPosition.x = transform.position.x;
            }

            transform.position = CameraPosition;
        }
    }
}