using UnityEngine;

/// <summary>
/// Gerencia elementos de UI e atribui automaticamente aos players
/// </summary>
[DefaultExecutionOrder(-98)] // Executa após PlayerManager e CameraManager
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }
    
    [Header("Player 1 UI References")]
    [SerializeField] private BarManager player1SpeedBoostBar;
    [SerializeField] private BarManager player1ShieldBar;
    [SerializeField] private HealthBarController player1HealthBar;
    [SerializeField] private CoinManager player1CoinManager;
    [SerializeField] private GameObject player1EliminatedOverlay;

    [Header("Player 2 UI References (Multiplayer)")]
    [SerializeField] private BarManager player2SpeedBoostBar;
    [SerializeField] private BarManager player2ShieldBar;
    [SerializeField] private HealthBarController player2HealthBar;
    [SerializeField] private CoinManager player2CoinManager;
    [SerializeField] private GameObject player2EliminatedOverlay;

    [Header("Settings")]
    [SerializeField] private bool autoAssignToPlayers = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (player1EliminatedOverlay != null) player1EliminatedOverlay.SetActive(false);
        if (player2EliminatedOverlay != null) player2EliminatedOverlay.SetActive(false);
    }

    void Start()
    {
        if (autoAssignToPlayers && GameFlowManager.Instance == null)
        {
            // Aguarda um frame para garantir que players foram spawnados
            Invoke(nameof(AssignUIToPlayers), 0.15f);
        }
    }

    /// <summary>
    /// Atribui elementos de UI aos players automaticamente
    /// </summary>
    public void AssignUIToPlayers()
    {
        if (PlayerManager.Instance == null)
        {
            Debug.LogWarning("PlayerManager não encontrado!");
            return;
        }

        bool isMultiplayer = GameSettings.Instance != null && GameSettings.Instance.IsTwoPlayerMode;

        // Player 1 (vincula barra de vida também no Single Player para respeitar MaxHealth de cada personagem)
        PlayerController player1 = PlayerManager.Instance.GetPlayer(0);
        if (player1 != null)
        {
            AssignUIToPlayer(player1, player1SpeedBoostBar, player1ShieldBar,
                player1HealthBar,
                isMultiplayer ? player1CoinManager : null);
            Debug.Log("UI atribuída ao Player 1");
        }

        // Player 2 (se existir)
        if (isMultiplayer)
        {
            PlayerController player2 = PlayerManager.Instance.GetPlayer(1);
            if (player2 != null)
            {
                AssignUIToPlayer(player2, player2SpeedBoostBar, player2ShieldBar, player2HealthBar, player2CoinManager);
                Debug.Log("UI atribuída ao Player 2");
            }
        }
    }

    /// <summary>
    /// Atribui barras de UI, vida e moedas a um player específico
    /// </summary>
    public void AssignUIToPlayer(
        PlayerController player,
        BarManager speedBoostBar,
        BarManager shieldBar,
        HealthBarController healthBar = null,
        CoinManager coinManager = null)
    {
        if (player == null)
        {
            Debug.LogWarning("Player nulo!");
            return;
        }

        player.SetUIBars(speedBoostBar, shieldBar);

        if (healthBar != null)
            healthBar.BindToPlayer(player);

        if (coinManager != null)
            coinManager.BindToPlayer(player);
    }

    /// <summary>
    /// Exibe o overlay de eliminado no lado da tela do jogador que morreu.
    /// </summary>
    public void ShowPlayerEliminated(int playerIndex)
    {
        if (playerIndex == 0 && player1EliminatedOverlay != null)
            player1EliminatedOverlay.SetActive(true);
        else if (playerIndex == 1 && player2EliminatedOverlay != null)
            player2EliminatedOverlay.SetActive(true);
    }
    
    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
