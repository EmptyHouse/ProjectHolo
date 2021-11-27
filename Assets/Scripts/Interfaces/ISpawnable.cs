using UnityEngine;

public interface ISpawnable
{
    public void OnSpawned();
    public void OnDespawned();
    public MonoBehaviour BaseBehaviour { get; }
}
