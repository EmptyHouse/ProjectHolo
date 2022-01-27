using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public class EHFollowCamera : MonoBehaviour, ITickable, ISerializable
{
    public FVector2 CameraOffset;
    private List<EHPlayableCharacter> CachedCharacterList = new List<EHPlayableCharacter>();

    #region monobehaviour methods

    public void Start()
    {
        foreach (EHPlayerController Character in EHGameInstance.Instance.GameState.PlayerControllers)
        {
            CachedCharacterList.Add(Character.PossessedCharacter);
        }
    }
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    {
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        Bounds bounds = new Bounds();
        foreach (EHPlayableCharacter Character in CachedCharacterList)
        {
            bounds.Encapsulate(Character.Position);
        }
        transform.position = new Vector3(CameraOffset.X, CameraOffset.Y, transform.position.z) + new Vector3(bounds.center.x, bounds.center.y);
    }

    private void UpdateZoom()
    {

    }

    public EHStateHolder SaveStateHolder()
    {
        throw new System.NotImplementedException();
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        throw new System.NotImplementedException();
    }

    public MonoBehaviour BaseBehaviour { get { return this; } }

    #endregion override methods
}
