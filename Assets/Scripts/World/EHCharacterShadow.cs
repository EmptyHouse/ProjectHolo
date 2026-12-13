using EmptyHouseGames.ProjectHolo.Characters;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.World
{
    public class EHCharacterShadow : MonoBehaviour
    {
        private const float MaxHeight = 8;
        public EHPlayableCharacter AssociatedCharacter { get; set; }
    
        public void LateUpdate()
        {
            transform.position = new Vector2(AssociatedCharacter.r_Position.X, 0);
            transform.localScale =
                Vector3.one * Mathf.Clamp(1 - (AssociatedCharacter.r_Position.Y) / MaxHeight, 0, 1);
        }
    }
}