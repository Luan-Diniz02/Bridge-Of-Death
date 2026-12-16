using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CoinManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI coinsText;
    private int coinCount = 0;
    private PlayerController boundPlayer;

    void Awake()
    {
        if (coinsText != null)
            coinsText.text = "0";
    }

    void OnDestroy()
    {
        if (boundPlayer != null)
        {
            boundPlayer.OnCoinsChanged -= HandlePlayerCoinsChanged;
        }
    }

    /// <summary>
    /// Vincula o contador de moedas a um PlayerController específico (modo Multiplayer).
    /// </summary>
    public void BindToPlayer(PlayerController player)
    {
        if (player == null) return;

        if (boundPlayer != null)
        {
            boundPlayer.OnCoinsChanged -= HandlePlayerCoinsChanged;
        }

        boundPlayer = player;
        boundPlayer.OnCoinsChanged += HandlePlayerCoinsChanged;
        HandlePlayerCoinsChanged(boundPlayer, boundPlayer.CoinsCollected);
    }

    private void HandlePlayerCoinsChanged(PlayerController player, int totalCoins)
    {
        coinCount = totalCoins;
        if (coinsText != null)
            coinsText.text = coinCount.ToString();
    }

    public void UpdateCoinCount(int amount)
    {
        if (boundPlayer != null) return; // Evita duplicar contagem quando vinculado via evento
        coinCount += amount;
        if (coinsText != null)
            coinsText.text = coinCount.ToString();
    }

    public int GetTotalCoins()
    {
        return coinCount;
    }
}
