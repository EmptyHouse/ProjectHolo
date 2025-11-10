using System;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Library;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace EmptyHouseGames.ProjectHolo.DataTables
{
    [CreateAssetMenu(fileName = "WorldTable", menuName = "ScriptableObjects/WorldTable", order = 1)]
    public class EHWorldTable : EHDataTable<EHWorldDataRow>
    {
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            
            foreach (EHWorldDataRow Row in Rows)
            {
                if (Row.Id == null) continue;
                
                Row.WorldId = WorldNameToId(Row.Id);
            }
        }
    
        public EHWorldDataRow GetWorldDataById(byte WorldId)
        {
            foreach (EHWorldDataRow Row in Rows)
            {
                if (Row != null && Row.WorldId == WorldId)
                {
                    return Row;
                }
            }
            return null;
        }
    
        public static byte WorldNameToId(string WorldName)
        {
            return (byte) (WorldName.GetHashCode() % (byte.MaxValue + 1));
        }
    
        public EHWorldDataRow GetRandomValidStage()
        {
            List<EHWorldDataRow> ValidStages = new List<EHWorldDataRow>();
            foreach (EHWorldDataRow Row in Rows)
            {
                if (Row.IsSceneValid)
                {
                    ValidStages.Add(Row);
                }
            }
    
            return ValidStages[Random.Range(0, ValidStages.Count)];
        }
    }
    
    [System.Serializable]
    public class EHWorldDataRow : EHTableRow
    {
        [SerializeField, HideInInspector] 
        public byte WorldId;
        [Tooltip("The display name that will appear in the selection screen UI")]
        public FText DisplayName;
        [Tooltip(("The background game scene that will be loaded for this world Id"))]
        public SceneField SceneToLoad;
        [Tooltip("The preview icon that will appear in the world selection UI")]
        public Sprite PreviewIcon;
        [Tooltip("Larger Icon Display for Stage Selector")]
        public Sprite PreviewIconLarge;
        [Tooltip("Determines if the world is allowed to be selected")]
        public bool IsSceneValid;
    }

}
