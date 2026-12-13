using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Shared.Settings
{
    public abstract class EHSelectableSettingsUI : EHSelectableUI
    {
        [SerializeField] private TMP_Text TitleText;
        [SerializeField] private List<RuntimePlatform> ExcludePlatform;

        protected virtual void Awake()
        {
            if (DisableOnPlatform())
            {
                gameObject.SetActive(false);
                IsDisabled = true;
            }
        }

        protected override void Start()
        { 
            base.Start();
            InitializeSettingsValue();
        }

        private bool DisableOnPlatform()
        {
            foreach (RuntimePlatform runtimePlatform in ExcludePlatform)
            {
                if (Application.platform == runtimePlatform) return true;
            }

            return false;
        }

        public abstract void SaveValue();

        public abstract void InitializeSettingsValue();

        public override void SetDisabled(bool IsDisabled)
        {
            base.SetDisabled(IsDisabled);
            Color col = IsDisabled ? DisabledColor : Color.white;
            if (TitleText)
            {
                TitleText.color = col;
            }
        }
    }
}

