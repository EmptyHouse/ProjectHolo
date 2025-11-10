using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHKiaraDamageComponent : EHCharacterDamageableComponent
    {
        private readonly int Anim_ParryTrigger = Animator.StringToHash("Parry");
        [HideInInspector] public bool AnimIsParryActive;
        private EHKiara CachedKiaraActor;

        protected override void Awake()
        {
            base.Awake();
            // Possibly in the future make it so that the player 
            CachedKiaraActor = (EHKiara)AssociatedActor;
        }

        public override bool TakeDamage(EHAttackComponent AttackSource, ref FHitData HitData, out bool WasHitIgnored)
        {
            // First pass at a basic parry mechanic
            if (AnimIsParryActive)
            {
                AssociatedActor.ActorStateMachine.SetTrigger(Anim_ParryTrigger);
                WasHitIgnored = true;
                if (AttackSource.GetAssociatedActor() is EHPlayableCharacter)
                {
                    EHParryEffect ParryEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(CachedKiaraActor.GetParryEffect());
                    AttackSource.GetActorOwner().EffectManagerComponent.ApplyEffect(ParryEffect);
                }
                return false;
            }
            return base.TakeDamage(AttackSource, ref HitData, out WasHitIgnored);
        }
    }
}

