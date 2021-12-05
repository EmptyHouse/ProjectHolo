using System.Collections.Generic;
using UnityEngine;

public class EHPlayableCharacter : EHBaseCharacter
{
    protected float ActorTimeScale {get; private set;}
    public EHBaseController CharacterController { get; private set; }
    public EHPhysics2D CharacterPhysics { get; set; }
    [Tooltip("The character id associated with our character. Can be used to gather information from various tables")]
    [SerializeField]
    private string CharacterId;
    protected override void Awake()
    {
        base.Awake();
        SetActorTimeScale(1f);
        CharacterPhysics = GetComponent<EHPhysics2D>();
    }
    
    // 
    public void PossessCharacter(EHBaseController CharacterController)
    {
        this.CharacterController = CharacterController;
        CharacterController.CharacterToSpawn = this;
    }

    //
    public void SetActorTimeScale(float TimeScale)
    {
        this.ActorTimeScale = TimeScale;
    }

    //
    public float GetTimeScale()
    {
        return ActorTimeScale * EHTime.DeltaTime;
    }
    
    //
    public string GetCharacterId()
    {
        return CharacterId;
    }

    public List<ITickable> GetAllTickComponents()
    {
        List<ITickable> AllTickableComponents = new List<ITickable>();
        foreach (MonoBehaviour component in GetComponentsInChildren<MonoBehaviour>())
        {
            if (component is ITickable)
            {
                AllTickableComponents.Add((ITickable)component);
            }
        }
        return AllTickableComponents;
    }
}
