using UnityEngine;

/// <summary>
/// Interface that will be attached to all pooled objects. All spawnable objects must be type Monobehaviour and reference its base script
/// </summary>
public interface ISpawnable
{
    public void OnSpawned();
    public void OnDespawned();
    public MonoBehaviour BaseBehaviour { get; }
}
