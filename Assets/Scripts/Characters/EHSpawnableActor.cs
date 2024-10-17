
public class EHSpawnableActor : EHActor
{
    protected class SpawnableStateHolder : ActorStateHolder
    {
        public bool IsSpawned = false;
    }

    public bool r_IsSpawned
    {
        get => spawnableStateHolder.IsSpawned;
        set
        {
            spawnableStateHolder.IsSpawned = value; 
            this.gameObject.SetActive(value);
        } 
    }

    // There are cases where we want our spawnable actor to be tied to an actor owner.
    // for example if we have bullets and they despawn we still want them to know their previous owner in case we need to rollback
    private SpawnableStateHolder spawnableStateHolder;
    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        spawnableStateHolder = (SpawnableStateHolder)actorStateHolder;
        spawnableStateHolder.IsSpawned = gameObject.activeSelf;
    }
    #endregion monobehaviour methods
    #region override methods

    protected override void AddHitboxComponent()
    {
        // Hitbox Components will be added on spawned and removed on despawn instead...
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new SpawnableStateHolder();
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        spawnableStateHolder = ReloadedState as SpawnableStateHolder;
    }
    #endregion override methods

    public virtual void OnSpawned()
    {
        r_IsSpawned = true;
    }

    public virtual void OnDespawned()
    {
        r_IsSpawned = false;
    }

    public void DespawnMe()
    {
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
    }
}
