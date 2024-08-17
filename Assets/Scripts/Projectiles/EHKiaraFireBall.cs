using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHKiaraFireBall : EHBaseProjectile, ITickable
{
    private readonly int Anim_DestroyFireBall = Animator.StringToHash("Destroy");
    [SerializeField] private int MaxHits;
    [SerializeField] private int DelayBetweenHits;
    [SerializeField] private EHHitbox Hitbox;
    private int CurrentHits;
    private int FramesRemaining;
    
    protected override void Awake()
    {
        base.Awake();
        CachedAttackComponent.OnAttackEvent += OnFireBallHitPlayer;
    }

    public void Tick()
    {
        if (CheckOutsideWorldBounds())
        {
            OnDespawnFireball();
            return;
        }

        if (FramesRemaining > 0)
        {
            FramesRemaining--;
            if (FramesRemaining <= 0)
            {
                Hitbox.gameObject.SetActive(true);
            }
        }
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        Hitbox.gameObject.SetActive(true);
        FramesRemaining = 0;
    }

    public void OnDespawnFireball()
    {
        ActorStateMachine.ResetToDefault();
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);;
    }

    private void OnFireBallHitPlayer()
    {
        ++CurrentHits;
        if (CurrentHits >= MaxHits)
        {
            StartFireBallDestroy();
            return;
        }

        Hitbox.gameObject.SetActive(false);
        FramesRemaining = DelayBetweenHits;
    }

    private void StartFireBallDestroy()
    {
        ActorStateMachine.SetTrigger(Anim_DestroyFireBall);
    }
}
