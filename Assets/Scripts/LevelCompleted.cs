using TMPro;
using UnityEngine;

public class LevelCompleted : MonoBehaviour
{
    [SerializeField] private CoinManager coinManager;
    [SerializeField] private TextMeshProUGUI coinsCollectedText, enemiesDefeatedText, totalCoinsText, titleText;
    [SerializeField] private TextMeshProUGUI distanceText, bestDistanceText;
    [SerializeField] private GameObject newRecordBadge;
    [SerializeField] private float metersPerBonusCoin = 50f;
    [SerializeField] private GameObject levelCompletedPanel;
    [SerializeField] private GameObject [] OtherUI;
    [SerializeField] private MenuManager menuManager;
    [SerializeField] private Color normalBestColor = Color.white;
    [SerializeField] private Color newRecordColor = new Color(1f, 0.84f, 0f, 1f);
    private int coinsCollected;
    private int enemysDefeated;

    void Awake()
    {
        if(levelCompletedPanel != null) levelCompletedPanel.SetActive(false);
    }

    private PlayerController subscribedPlayer;

    void Start()
    {
        // Inscreve-se no evento de morte do player
        if (PlayerController.Instance != null)
        {
            RegisterSinglePlayer(PlayerController.Instance);
        }
    }

    public void RegisterSinglePlayer(PlayerController player)
    {
        if (subscribedPlayer != null)
        {
            subscribedPlayer.onPlayerDeath.RemoveListener(OnPlayerDeath);
        }

        subscribedPlayer = player;
        if (subscribedPlayer != null)
        {
            subscribedPlayer.onPlayerDeath.AddListener(OnPlayerDeath);
        }
    }

    void OnDestroy()
    {
        // Remove a inscrição ao destruir o objeto
        if (subscribedPlayer != null)
        {
            subscribedPlayer.onPlayerDeath.RemoveListener(OnPlayerDeath);
        }
    }

    private void OnPlayerDeath()
    {
        Debug.Log("LevelCompleted notificado: Player morreu!");
        DisplayLevelFailed();
    }

    public void IncrementEnemiesDefeated(int count)
    {
        enemysDefeated += count;
    }

    private void SetCoinsCollected()
    {
        coinsCollected = coinManager.GetTotalCoins();
        coinsCollectedText.text = coinsCollected.ToString();
    }

    private void DisableOtherUI()
    {
        foreach(GameObject ui in OtherUI)
        {
            if(ui != null) ui.SetActive(false);
        }
    }

    public void DisplayLevelCompletionStats()
    {
        Time.timeScale = 0;
        if(menuManager != null) menuManager.PlayMenuMusic();
        DisableOtherUI();
        SetCoinsCollected();

        int kills = subscribedPlayer != null ? Mathf.Max(enemysDefeated, subscribedPlayer.EnemiesDefeated) : enemysDefeated;
        float distance = subscribedPlayer != null ? subscribedPlayer.DistanceTravelled : 0f;
        int distanceBonus = metersPerBonusCoin > 0f ? Mathf.FloorToInt(distance / metersPerBonusCoin) : 0;

        if (enemiesDefeatedText != null) enemiesDefeatedText.text = kills.ToString();
        int totalCoins = coinsCollected + distanceBonus + (kills * 10);
        if (totalCoinsText != null) totalCoinsText.text = totalCoins.ToString();

        bool isNewRecord = HighScoreManager.TrySaveRecord(distance, totalCoins);
        if (distanceText != null) distanceText.text = $"{distance:F1} m";
        if (bestDistanceText != null)
        {
            bestDistanceText.text = isNewRecord
                ? "NEW RECORD!"
                : $"BEST: {HighScoreManager.BestDistance:F1} m";
            bestDistanceText.color = isNewRecord ? newRecordColor : normalBestColor;
        }
        if (newRecordBadge != null) newRecordBadge.SetActive(isNewRecord);

        // Para spawners e ponte infinita
        if (InfiniteBridgeManager.Instance != null) InfiniteBridgeManager.Instance.SetRunning(false);
        foreach (var spawner in FindObjectsByType<PatternSpawnManager>(FindObjectsSortMode.None))
            spawner.StopSpawning();

        // Adiciona as moedas ao total persistente do jogador
        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.AddCurrency(totalCoins);
        
        if(levelCompletedPanel != null) levelCompletedPanel.SetActive(true);
    }

    public void DisplayLevelFailed()
    {
        if(titleText != null) titleText.text = "YOU DIED";
        DisplayLevelCompletionStats();
    }
}
