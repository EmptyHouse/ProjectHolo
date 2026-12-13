using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Audio;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.SpecialFX;

namespace EmptyHouseGames.ProjectHolo.DataTables
{
    [CreateAssetMenu(fileName = "AttackDataTable", menuName = "ScriptableObjects/AttackTables", order = 1)]
    public class EHCharacterAttackTable : EHDataTable<EHHitDataRow>
    {
        public EHHitFX HitConfirmFX; // a little random to put this in here. but didn't know where else to put it
        private Dictionary<int, EHHitDataRow> AttackTableDictionary = new Dictionary<int, EHHitDataRow>();
    
        #region monobehaviour methods
        private void OnValidate()
        {
            foreach (EHHitDataRow Row in Rows)
            {
                if (Row.AttackClip != null)
                {
                    Row.Id = Row.AttackClip.name;
                    for (int i = 0; i < Row.HitDataList.Length; ++i)
                    {
                        FHitData HitData = Row.HitDataList[i].HitData;
                        HitData.TechStunFrames = HitData.HitStunFrames;
                        Row.HitDataList[i].HitData = HitData;
                    }
                }
            }
        }
        #endregion monobehaviour methods

        #region override methods
        public override void InitializeTable()
        {
            base.InitializeTable();
            //Set up our Row into a dictionary to faster searching
            foreach (EHHitDataRow Row in Rows)
            {
                if (Row.AttackClip == null)
                {
                    Debug.LogError(string.Format("Null Clip for Row: {0}", Row.Id));
                    continue;;
                }
                AttackTableDictionary.Add(Animator.StringToHash(Row.AttackClip.name), Row);
            }
        }
        #endregion override methods
        // Returns the hit data associated with the attack clip that was passed in.
        // NOTE: We may also want to include a list of hit data for multihit moves in the future.
        public bool GetHitDataFromAnimation(AnimationClip animClip, float NormalizedTime, out FHitData HitData)
        {
            return GetHitDataFromAnimationId(animClip.GetInstanceID(), NormalizedTime, out HitData);
        }

        public bool GetHitDataFromAnimationId(int AnimationId, float NormalizedTime, out FHitData HitData)
        {
            if (AttackTableDictionary.ContainsKey(AnimationId))
            {
                EHHitDataRow Row = AttackTableDictionary[AnimationId];
                for (int i = Row.HitDataList.Length - 1; i >= 0; --i)
                {
                    if (NormalizedTime >= Row.HitDataList[i].NormalizeTimeForHit)
                    {
                        HitData = Row.HitDataList[i].HitData;
                        return true;
                    }
                }
            }
            HitData = default;
            return false;
        }
    }

    public enum EAttackHeight
    {
        Mid, // Can be blocked either high or low
        Overhead, // Can only be blocked high
        Low, // Can only be blocked low
        Unblockable, // can not be blocked
    }

    [System.Serializable]
    public class EHHitDataRow : EHTableRow
    {
        [Tooltip("The animation clip that is associated with this attack data")]
        public AnimationClip AttackClip;
        [Tooltip("")]
        public FHitDataTime[] HitDataList;
    }

    [System.Serializable]
    public struct FHitDataTime
    {
        public float NormalizeTimeForHit;
        public FHitData HitData;
    }

    [System.Serializable]
    public struct FHitData
    {
        [Tooltip("Damage that will be applied to the opponent when hit")]
        public int Damage;
        [Tooltip("The direction and force that knockback will be applied to our opponent when hit")]
        public Vector2 Knockback;
        [Tooltip("The direction and force that knockback will be applied to an oppnonent that blocked an attack")]
        public Vector2 BlockedKnockback;
        [Tooltip("Knockback that will be applied if the opponent we hit is in the air")]
        public Vector2 InAirKnockback;
        [Tooltip("The number of frames that our opponent will be locked in hitstun when hit")]
        public int HitStunFrames;
        [Tooltip("The number of frames that our opponent will be locked into tech stun. This will only be applied to a character in the air")]
        public int TechStunFrames;
        [Tooltip("The number of frames that our opponent will be locked in shield stun")]
        public int ShieldStunFrames;
        [Tooltip("The initial frames that our characters will be frozen on hit")]
        public int HitFreezeFrames;
        [Tooltip("The type of hit that was applied when hit. Will dictate the action that the opponent will perforn when hit")]
        public EAttackType AttackType;
        [Tooltip("Determines if our attack was an overhead mid or low. position will effect the block type required")]
        public EAttackHeight AttackHeight;
        [Tooltip("If no override is set, we will use the default hit SoundFX")]
        public EHAudioSoundFX HitAudioOverride;
        [Tooltip("This will activate a Camera Shake on a successful hit")]
        public EHCameraShakeEffect CameraShakeOverride;

        /// <summary>
        /// Writes this hit data into a rollback save. Keep it in step with ReadState and with the fields above
        /// </summary>
        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(Damage, "HitData.Damage");
            Writer.Write(Knockback.x, "HitData.Knockback");
            Writer.Write(Knockback.y, "HitData.Knockback");
            Writer.Write(BlockedKnockback.x, "HitData.BlockedKnockback");
            Writer.Write(BlockedKnockback.y, "HitData.BlockedKnockback");
            Writer.Write(InAirKnockback.x, "HitData.InAirKnockback");
            Writer.Write(InAirKnockback.y, "HitData.InAirKnockback");
            Writer.Write(HitStunFrames, "HitData.HitStunFrames");
            Writer.Write(TechStunFrames, "HitData.TechStunFrames");
            Writer.Write(ShieldStunFrames, "HitData.ShieldStunFrames");
            Writer.Write(HitFreezeFrames, "HitData.HitFreezeFrames");
            Writer.Write((int)AttackType, "HitData.AttackType");
            Writer.Write((int)AttackHeight, "HitData.AttackHeight");
            Writer.WriteAsset(HitAudioOverride, "HitData.HitAudioOverride");
            Writer.WriteAsset(CameraShakeOverride, "HitData.CameraShakeOverride");
        }

        public void ReadState(EHStateReader Reader)
        {
            Damage = Reader.ReadInt();
            Knockback.x = Reader.ReadFloat();
            Knockback.y = Reader.ReadFloat();
            BlockedKnockback.x = Reader.ReadFloat();
            BlockedKnockback.y = Reader.ReadFloat();
            InAirKnockback.x = Reader.ReadFloat();
            InAirKnockback.y = Reader.ReadFloat();
            HitStunFrames = Reader.ReadInt();
            TechStunFrames = Reader.ReadInt();
            ShieldStunFrames = Reader.ReadInt();
            HitFreezeFrames = Reader.ReadInt();
            AttackType = (EAttackType)Reader.ReadInt();
            AttackHeight = (EAttackHeight)Reader.ReadInt();
            HitAudioOverride = Reader.ReadAsset<EHAudioSoundFX>();
            CameraShakeOverride = Reader.ReadAsset<EHCameraShakeEffect>();
        }
    }
}