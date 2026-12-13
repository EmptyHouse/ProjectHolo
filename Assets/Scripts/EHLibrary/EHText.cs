using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Library
{
    [System.Serializable]
    public class FText : ISerializationCallbackReceiver
    {   
        [SerializeField]
        private string TextId;
        [SerializeField, HideInInspector]
        private int TextHashCode;

        public FText(string TextId)
        {
            this.TextId = TextId;
            if (string.IsNullOrEmpty(TextId))
            {
                return;
            }
            TextHashCode = this.TextId.GetHashCode();
        }
    
        public void OnAfterDeserialize()
        {
        }

        public void OnBeforeSerialize()
        {
            if (string.IsNullOrEmpty(TextId)) return;
            TextHashCode = TextId.GetHashCode();
        }

        private void UpdateHashCode()
        {
            if (string.IsNullOrEmpty(TextId)) return;
            TextHashCode = TextId.GetHashCode();
        }

        public bool IsValid() => TextHashCode != 0;

        public static implicit operator FText(string TextKey) => new FText(TextKey);

        public override string ToString()
        {
            return EHGameInstance.Instance.GetLocalizedManager().GetTextById(TextHashCode) ?? TextId;
        }
    }
}
