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
        private static readonly int AnimIsParryActiveHash = Animator.StringToHash(nameof(AnimIsParryActive));
        private EHKiara CachedKiaraActor;

        public override bool SetAnimatedField(int FieldHash, float Value)
        {
            if (FieldHash != AnimIsParryActiveHash) return base.SetAnimatedField(FieldHash, Value);
            AnimIsParryActive = Value > 0.5f;
            return true;
        }

        public override bool TryGetAnimatedField(int FieldHash, out float Value)
        {
            if (FieldHash != AnimIsParryActiveHash) return base.TryGetAnimatedField(FieldHash, out Value);
            Value = AnimIsParryActive ? 1f : 0f;
            return true;
        }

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

