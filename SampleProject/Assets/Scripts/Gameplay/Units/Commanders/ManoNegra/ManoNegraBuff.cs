using UnityEngine;

public class ManoNegraBuff : Modifier
{
    private float ActivationHealthPercentage = 0.4f;
    private float HealthPerSecond = 10;
    private float Duration = 10;


    private float BuffStartTime = -1;

    private float LastHealTime = -1;

    private bool bHasHealed = false;

    public override void LoadParameters(ModifierDataSO modifierData)
    {
        ManoNegraModifierDataSO data = (ManoNegraModifierDataSO)modifierData;

        ActivationHealthPercentage = data.ActivationHealthPercentage;
        HealthPerSecond = data.HealthPerSecond;
        Duration = data.Duration;
    }

    protected override void ApplyModifier()
    {
        BuffStartTime = Time.time;

        if (UnitAudioManager.Instance != null)
            UnitAudioManager.Instance.PlayManoNegraHeal();
    }

    public void Update()
    {
        if (BuffStartTime != -1)
        {
            if (BuffStartTime + Duration <= Time.time)
            {
                BuffStartTime = -1;
            }

            if (LastHealTime + 1 <= Time.time)
            {
                LastHealTime = Time.time;
                Bunddle.Heal(HealthPerSecond);
            }
        }

        if (!bHasHealed && Bunddle.GetCurrentHealth() / Bunddle.GetMaxHealth() <= ActivationHealthPercentage)
        {
            ApplyModifier();
            bHasHealed = true;
        }
    }
}