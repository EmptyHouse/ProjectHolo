using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;


/// <summary>
/// Base class of an object that exists in the scene. This default object does not have any kind of display. Good objects such as cameras, that exist in the world, but do not
/// have a visual component to them.
/// For Objects that exist in the world with a visual component, you may want to use BaseActor instead
///
/// NOTE: this likely should be moved to another section of the code base. perhaps the core folder...
/// </summary>
public class EHSceneComponent : MonoBehaviour, ISerializable
{
    /// <summary>
    /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
    /// Saved state refers to this object by this id. -1 while not registered.
    /// </summary>
    public int SimId { get; set; } = -1;

    protected class SceneComponentState
    {
        public FVector2 Position;
        public FVector2 Scale;
        public float ZRotation;
        public bool IsActive;
    }

    public FVector2 r_Position
    {
        get => sceneComponentState.Position;
        set
        {
            sceneComponentState.Position = value;
            transform.position = new Vector3(value.X, value.Y, transform.position.z);
        }
    }

    public FVector2 r_Scale
    {
        get => sceneComponentState.Scale;
        set
        {
            sceneComponentState.Scale = value;
            transform.localScale = new Vector3(value.X, value.Y, 1);
        }
    }

    public float r_ZRotation
    {
        get => sceneComponentState.ZRotation;
        set
        {
            sceneComponentState.ZRotation = value;
            transform.rotation = Quaternion.Euler(0, 0, value);
        }
    }

    public bool r_IsActive
    {
        get => sceneComponentState.IsActive;
        set
        {
            sceneComponentState.IsActive = value;
            gameObject.SetActive(value);
        }
    }

    protected SceneComponentState sceneComponentState = new SceneComponentState();

    #region monobehaviour methods
    protected virtual void Awake()
    {
        sceneComponentState = InitializeActorStateHolder();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (sceneComponentState.GetType() != SavedStateType)
        {
            Debug.LogError($"[Rollback] {GetType().Name} keeps its state in a {sceneComponentState.GetType().Name}, but nothing saves that " +
                           "class's fields. Override SavedStateType, WriteStateFields and ReadStateFields.");
        }
#endif

        // Apply default values from our world transform
        sceneComponentState.Position = transform.position;
        sceneComponentState.Scale = transform.localScale;
        sceneComponentState.ZRotation = transform.eulerAngles.z;
        sceneComponentState.IsActive = gameObject.activeSelf;

    }
    #endregion monobehaviour methods

    protected virtual SceneComponentState InitializeActorStateHolder()
    {
        return new SceneComponentState();
    }
    #region rollback state
    /// <summary>
    /// The state holder type whose fields WriteStateFields/ReadStateFields write and read. A class with its own state
    /// holder overrides this, WriteStateFields and ReadStateFields together.
    /// </summary>
    protected virtual System.Type SavedStateType => typeof(SceneComponentState);

    public void WriteState(EHStateWriter Writer) => WriteStateFields(Writer);

    public void ReadState(EHStateReader Reader)
    {
        ReadStateFields(Reader);
        ApplyLoadedState();
    }

    /// <summary>
    /// Write this class's saved fields. Overrides call base first, then write their own fields.
    /// </summary>
    protected virtual void WriteStateFields(EHStateWriter Writer)
    {
        Writer.Write(sceneComponentState.Position, "Position");
        Writer.Write(sceneComponentState.Scale, "Scale");
        Writer.Write(sceneComponentState.ZRotation, "ZRotation");
        Writer.Write(sceneComponentState.IsActive, "IsActive");
    }

    /// <summary>
    /// Read the fields written by WriteStateFields, in the same order. Only set fields here: anything that
    /// has side effects (transform, SetActive, events) goes in ApplyLoadedState, which runs once every class has
    /// read its fields.
    /// </summary>
    protected virtual void ReadStateFields(EHStateReader Reader)
    {
        sceneComponentState.Position = Reader.ReadVector2();
        sceneComponentState.Scale = Reader.ReadVector2();
        sceneComponentState.ZRotation = Reader.ReadFloat();
        sceneComponentState.IsActive = Reader.ReadBool();
    }

    /// <summary>
    /// Pushes the loaded state to Unity (transform, active). Called after ReadStateFields.
    /// </summary>
    protected virtual void ApplyLoadedState()
    {
        transform.position = sceneComponentState.Position;
        transform.localScale = new Vector3(sceneComponentState.Scale.X, sceneComponentState.Scale.Y, 1);
        transform.rotation = Quaternion.Euler(0, 0, sceneComponentState.ZRotation);
        gameObject.SetActive(sceneComponentState.IsActive);
    }
    #endregion rollback state

    #region event functions
    public EHGameInstance GetGameInstance() => EHGameInstance.Instance;

    public T GetGameMode<T>() where T : EHBaseGameMode
    {
        return (T) EHGameInstance.Instance.GameMode;
    }

    public T GetGameState<T>() where T : EHGameState
    {
        return (T) EHGameInstance.Instance.GameState;
    }

    #endregion event functions
    
    #region getters/setters

    public FVector2 GetLocation() => r_Position;
    public FVector2 GetScale() => r_Scale;
    public float GetRotation() => r_ZRotation;
    #endregion
}
