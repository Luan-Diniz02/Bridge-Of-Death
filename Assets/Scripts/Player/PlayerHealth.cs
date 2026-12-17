using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Gerencia vida, dano, cura, invencibilidade temporária e estado de morte de um jogador.
/// Extraído do PlayerController para manter responsabilidade única.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public event Action<int, int> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDied;

    private int maxHealth = 3;
    private int currentHealth = 3;
    private float invincibilityDuration = 1.5f;
    private bool isDead = false;
    private bool isInvincible = false;
    private bool useGlobalPlayerStats = true;
    private Coroutine invincibilityCoroutine;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public bool IsInvincible => isInvincible;

    public void Configure(int maxHp, float invincibilityDur, bool useGlobalStats)
    {
        maxHealth = Mathf.Max(1, maxHp);
        invincibilityDuration = Mathf.Max(0f, invincibilityDur);
        useGlobalPlayerStats = useGlobalStats;
        currentHealth = maxHealth;
        isDead = false;
        isInvincible = false;

        if (useGlobalPlayerStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.SetMaxTotalHealth(maxHealth);
            PlayerStats.Instance.SetMaxHealth(maxHealth);
            Heal(maxHealth);
        }
        else
        {
            NotifyHealthChanged();
        }
    }

    public void SetUseGlobalStats(bool useGlobalStats)
    {
        useGlobalPlayerStats = useGlobalStats;
        NotifyHealthChanged();
    }

    public bool TakeDamage(bool isShieldActive)
    {
        if (isInvincible || isDead || isShieldActive) return false;

        currentHealth = Mathf.Max(0, currentHealth - 1);

        if (useGlobalPlayerStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.TakeDamage(1);
        }

        NotifyHealthChanged();

        if (currentHealth <= 0)
        {
            isDead = true;
            OnDied?.Invoke();
        }
        else
        {
            OnDamaged?.Invoke();
        }

        if (invincibilityCoroutine != null) StopCoroutine(invincibilityCoroutine);
        invincibilityCoroutine = StartCoroutine(InvincibilityCoroutine());
        return true;
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);

        if (useGlobalPlayerStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.Heal(amount);
        }

        NotifyHealthChanged();
    }

    public void NotifyHealthChanged()
    {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;
        yield return new WaitForSeconds(invincibilityDuration);
        isInvincible = false;
        invincibilityCoroutine = null;
    }
}
