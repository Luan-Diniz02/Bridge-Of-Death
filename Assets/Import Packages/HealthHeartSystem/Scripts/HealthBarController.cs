/*
 *  Author: ariel oliveira [o.arielg@gmail.com]
 */

using UnityEngine;
using UnityEngine.UI;

public class HealthBarController : MonoBehaviour
{
    private GameObject[] heartContainers;
    private Image[] heartFills;

    public Transform heartsParent;
    public GameObject heartContainerPrefab;

    private PlayerController boundPlayer;
    private bool boundToGlobalStats = false;

    private void Start()
    {
        if (boundPlayer != null) return;

        if (PlayerStats.Instance != null)
        {
            int maxTotal = (int)PlayerStats.Instance.MaxTotalHealth;
            RebuildContainers(maxTotal);
            PlayerStats.Instance.onHealthChangedCallback += UpdateHeartsHUD;
            boundToGlobalStats = true;
            UpdateHeartsHUD();
        }
    }

    private void OnDestroy()
    {
        if (boundToGlobalStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.onHealthChangedCallback -= UpdateHeartsHUD;
        }

        if (boundPlayer != null)
        {
            boundPlayer.OnHealthChanged -= HandlePlayerHealthChanged;
        }
    }

    /// <summary>
    /// Vincula esta barra de corações a um PlayerController específico (modo Multiplayer).
    /// </summary>
    public void BindToPlayer(PlayerController player)
    {
        if (player == null) return;

        if (boundToGlobalStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.onHealthChangedCallback -= UpdateHeartsHUD;
            boundToGlobalStats = false;
        }

        if (boundPlayer != null)
        {
            boundPlayer.OnHealthChanged -= HandlePlayerHealthChanged;
        }

        boundPlayer = player;
        boundPlayer.OnHealthChanged += HandlePlayerHealthChanged;

        RebuildContainers(boundPlayer.GetMaxHealth());
        UpdateHeartsFromValues(boundPlayer.GetCurrentHealth(), boundPlayer.GetMaxHealth());
    }

    private void HandlePlayerHealthChanged(PlayerController player, int currentHealth, int maxHealth)
    {
        if (heartContainers == null || heartContainers.Length < maxHealth)
        {
            RebuildContainers(maxHealth);
        }
        UpdateHeartsFromValues(currentHealth, maxHealth);
    }

    private void RebuildContainers(int total)
    {
        if (heartsParent == null || heartContainerPrefab == null) return;

        if (heartContainers != null)
        {
            for (int i = 0; i < heartContainers.Length; i++)
            {
                if (heartContainers[i] != null) Destroy(heartContainers[i]);
            }
        }

        heartContainers = new GameObject[total];
        heartFills = new Image[total];

        for (int i = 0; i < total; i++)
        {
            GameObject temp = Instantiate(heartContainerPrefab);
            temp.transform.SetParent(heartsParent, false);
            heartContainers[i] = temp;
            heartFills[i] = temp.transform.Find("HeartFill").GetComponent<Image>();
        }
    }

    public void UpdateHeartsHUD()
    {
        if (boundPlayer != null)
        {
            if (heartContainers == null || heartContainers.Length < boundPlayer.GetMaxHealth())
            {
                RebuildContainers(boundPlayer.GetMaxHealth());
            }
            UpdateHeartsFromValues(boundPlayer.GetCurrentHealth(), boundPlayer.GetMaxHealth());
            return;
        }

        if (PlayerStats.Instance == null) return;

        int requiredContainers = Mathf.Max((int)PlayerStats.Instance.MaxTotalHealth, (int)PlayerStats.Instance.MaxHealth);
        if (heartContainers == null || heartContainers.Length < requiredContainers)
        {
            RebuildContainers(requiredContainers);
        }

        UpdateHeartsFromValues(PlayerStats.Instance.Health, PlayerStats.Instance.MaxHealth);
    }

    private void UpdateHeartsFromValues(float currentHealth, float maxHealth)
    {
        if (heartContainers == null || heartFills == null) return;

        for (int i = 0; i < heartContainers.Length; i++)
        {
            heartContainers[i].SetActive(i < maxHealth);
        }

        for (int i = 0; i < heartFills.Length; i++)
        {
            heartFills[i].fillAmount = i < currentHealth ? 1f : 0f;
        }

        if (currentHealth % 1 != 0)
        {
            int lastPos = Mathf.FloorToInt(currentHealth);
            if (lastPos >= 0 && lastPos < heartFills.Length)
            {
                heartFills[lastPos].fillAmount = currentHealth % 1;
            }
        }
    }
}
