using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.Shared;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.CharacterSelect
{
    public class EHStageSelectButton : EHButton
    {
        private static readonly int Anim_Selected = Animator.StringToHash("Selected");
    
        [SerializeField]
        private string stageId;

        public string StageId => stageId;
        private Animator Anim;

        private void Awake()
        {
            Anim = GetComponent<Animator>();
        }

        protected override void Start()
        {
            base.Start();
            UpdateButtonFromStageId();
            Anim.SetBool(Anim_Selected, IsSelected);
        }

        public void UpdateButtonFromStageId()
        {
            EHWorldDataRow StageData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(stageId);
            if (StageData == null)
            {
                Debug.LogWarning("No World Data Was Found for StageId");
                return;
            }
            UI_ButtonImage.sprite = StageData.PreviewIcon;
        }

        public override void OnSelected()
        {
            base.OnSelected();
            UI_ButtonImage.color = Color.white;
            Anim?.SetBool(Anim_Selected, true);
        }

        public override void OnDeselected()
        {
            base.OnDeselected();
            UI_ButtonImage.color = new Color(.5f, .5f, .5f, 1);
            Anim?.SetBool(Anim_Selected, false);
        }
    }
}
