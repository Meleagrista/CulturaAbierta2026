using UnityEngine;

public class TragantiaDebuff : Modifier
{
    private float HealthStolen;

    protected override void ApplyModifier()
    {
        Bunddle.Hit(HealthStolen);

        if (UnitAudioManager.Instance != null)
            UnitAudioManager.Instance.PlayTragantiaSteal();
    }

    public override void LoadParameters(ModifierDataSO modifierData)
    {
        TragantiaModifierDataSO data = (TragantiaModifierDataSO)modifierData;

        HealthStolen = data.HealthStolen;

        ApplyModifier();
    }
}