using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterPreview : MonoBehaviour
    {
        private const string IdleTag = "_Idle";
        private const string SelectedTag = "_Selected";
        private const string CharacterSelectScreenId = "SelectionScreen";
        
        private Animator PreviewAnimator;
        private AudioSource PreviewAudioSource;
        private EHCharacterPalette CharacterPalette;
        public int PlayerIndex => playerIndex;
        [SerializeField]
        private int playerIndex = 0;
        [SerializeField]
        private string DefaultId;
        private string CurrentCharacterId;
        private SpriteRenderer PreviewSprite;

        #region monobehaviour methods
        private void Awake()
        {
            PreviewAnimator = GetComponent<Animator>();
            CharacterPalette = GetComponent<EHCharacterPalette>();
            PreviewAudioSource = GetComponent<AudioSource>();
            PreviewSprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            //UpdateCharacterPreview(DefaultId);
        }

        #endregion monobehaivour methods

        public void UpdateCharacterPreview(string CharacterId)
        {
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            if (CharacterData == null)
            {
                Debug.LogWarning("Invalid Character Id: " + CharacterId);
                return;
            }
            
            CurrentCharacterId = CharacterId;
            PreviewAnimator?.Play(CharacterId + IdleTag);
            
            // Hack because kiara is the only character scaled up :(. if you make more characters update this to be better.
            float Sign = Mathf.Sign(PreviewSprite.transform.localScale.x);
            Vector3 Scale = CharacterId == "kiara" ? new Vector3(Sign * 1.2f, 1.2f, 1) : new Vector3(Sign, 1, 1);
            PreviewSprite.transform.localScale = Scale;
        }
        
        public void SetCharacterColorPalette(int Index)
        {
            EHCharacterData CharacterData =
                EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CurrentCharacterId);
            if (CharacterData == null)
            {
                return;
            }
            
            CharacterPalette?.AssignColorPalette(CharacterData.Id, Index);
        }

        public void PlayVoiceLine()
        {
            // TODO - Maybe add voice lines in the future when selecting characters
            // EHCharacterData CharacterData =
            //     EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CurrentCharacterId);
            // EHAudioSoundFX Audio = CharacterData.CharacterSelectAudio;
            // FAudioData Data = Audio.GetAudioData();
            // PreviewAudioSource.clip = Data.Clip;
            // PreviewAudioSource.volume = Data.Volume;
            // PreviewAudioSource.pitch = Data.Pitch;
            // PreviewAudioSource.loop = Data.IsLooping;
            //PreviewAudioSource.PlayDelayed(0.5f);
        }

        public void StopVoiceLine()
        {
            PreviewAudioSource.Stop();
        }
    }
}