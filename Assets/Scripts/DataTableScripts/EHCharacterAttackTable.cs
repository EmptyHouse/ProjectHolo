using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AttackDataTable", menuName = "ScriptableObjects/AttackTables", order = 1)]
public class EHCharacterAttackTable : EHDataTable<FHitData>
{

}
[System.Serializable]
public class FHitData : EHTableRow
{
    public int Damage;
    public EHVector2 Knockback;
    public int HitStunFrames;
    public EAttackType AttackType;
}