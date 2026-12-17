using System.Collections;
using UnityEngine;

/// <summary>
/// Gerencia os power-ups ativos do jogador (Speed Boost e Shield), seus timers e barras de UI.
/// Extraído do PlayerController para manter responsabilidade única.
/// </summary>
public class PlayerPowerUps : MonoBehaviour
{
    private float powerUpBonus = 1f;
    private BarManager speedBoostBar;
    private BarManager shieldBar;

    private float speedMultiplier = 1f;
    private bool shieldActive = false;

    private Coroutine speedBoostCoroutine;
    private Coroutine shieldCoroutine;

    public float SpeedMultiplier => speedMultiplier;
    public bool IsShieldActive => shieldActive;
    public bool HasSpeedBoost => speedMultiplier > 1.01f;

    public void Configure(float bonusMultiplier, BarManager initialSpeedBar, BarManager initialShieldBar)
    {
        powerUpBonus = Mathf.Max(0.1f, bonusMultiplier);
        if (initialSpeedBar != null) speedBoostBar = initialSpeedBar;
        if (initialShieldBar != null) shieldBar = initialShieldBar;
    }

    public void SetUIBars(BarManager speedBoost, BarManager shield)
    {
        speedBoostBar = speedBoost;
        shieldBar = shield;
        Debug.Log($"UI Bars atribuídas ao player: SpeedBoost={speedBoost != null}, Shield={shield != null}");
    }

    public void ApplySpeedBoost(float duration, float effectValue)
    {
        float finalDuration = duration * powerUpBonus;

        if (speedBoostCoroutine != null)
        {
            StopCoroutine(speedBoostCoroutine);
            if (speedBoostBar != null) speedBoostBar.ResetTimer(finalDuration);
        }
        else
        {
            if (speedBoostBar != null) speedBoostBar.StartTimer(finalDuration);
        }

        speedBoostCoroutine = StartCoroutine(SpeedBoostCoroutine(finalDuration, effectValue));
    }

    public void ApplyShield(float duration)
    {
        float finalDuration = duration * powerUpBonus;

        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
            if (shieldBar != null) shieldBar.ResetTimer(finalDuration);
        }
        else
        {
            if (shieldBar != null) shieldBar.StartTimer(finalDuration);
        }

        shieldCoroutine = StartCoroutine(ShieldCoroutine(finalDuration));
    }

    private IEnumerator SpeedBoostCoroutine(float duration, float effectValue)
    {
        speedMultiplier = effectValue;
        yield return new WaitForSeconds(duration);

        speedMultiplier = 1f;
        speedBoostCoroutine = null;

        if (speedBoostBar != null) speedBoostBar.StopTimer();
    }

    private IEnumerator ShieldCoroutine(float duration)
    {
        shieldActive = true;
        Debug.Log("Shield ativado!");

        yield return new WaitForSeconds(duration);

        shieldActive = false;
        shieldCoroutine = null;
        Debug.Log("Shield desativado!");

        if (shieldBar != null) shieldBar.StopTimer();
    }
}
