using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class EHGawrGura : EHPlayableCharacter
{
    public Material TestMat;
    public EHGuraTrident GuraTrident { get; set; }
    [SerializeField]
    private EHTridentHoldEffect GuraTridentHoldEffect;

    protected override void Awake()
    {
        base.Awake();
        CharacterInputComponent.OnButtonInputPressed += OnButtonInputPressed;
        List<Material> allMaterials = new List<Material>();
        SpriteComponent.GetMaterials(allMaterials);
        allMaterials.Add(TestMat);
        SpriteComponent.SetMaterials(allMaterials);
    }

    private void OnButtonInputPressed(EHBaseController.EButtonInput ButtonInput, bool PressedEvent)
    {
        if (!PressedEvent) return;
        
        switch (ButtonInput)
        {
            case EHBaseController.EButtonInput.Special:
                if (GuraTrident)
                {
                    GuraTrident.RedirectTrident();
                }
                return;
        }
    }

    public void OnTridentAttackStart()
    {
        EHTridentHoldEffect TridentHoldEffect = Instantiate(GuraTridentHoldEffect);
        EffectManagerComponent.ApplyEffect(TridentHoldEffect);
    }
}
