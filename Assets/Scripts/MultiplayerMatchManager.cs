using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Gerencia as regras competitivas da partida Split-Screen (2 jogadores):
/// - Primeiro a cruzar a linha de chegada vence.
/// - Se um jogador morrer, ele é eliminado mas o outro continua correndo.
/// - Se ambos morrerem, vence quem percorreu maior distância (desempate por moedas + abates).
/// </summary>
[DefaultExecutionOrder(-90)]
public class MultiplayerMatchManager : MonoBehaviour
{
    public static MultiplayerMatchManager Instance { get; private set; }

    [Header("Referências de Cena")]
    [SerializeField] private MenuManager menuManager;
    [SerializeField] private GameObject matchResultPanel;
    [SerializeField] private GameObject[] uiToHideOnFinish;

    [Header("Textos do Painel de Resultado")]
    [SerializeField] private TextMeshProUGUI winnerTitleText;
    [SerializeField] private TextMeshProUGUI subtitleReasonText;

    [Header("Estatísticas Player 1")]
    [SerializeField] private TextMeshProUGUI p1HeaderText;
    [SerializeField] private TextMeshProUGUI p1DistanceText;
    [SerializeField] private TextMeshProUGUI p1CoinsText;
    [SerializeField] private TextMeshProUGUI p1EnemiesText;
    [SerializeField] private TextMeshProUGUI p1LivesText;
    [SerializeField] private TextMeshProUGUI p1TotalRewardText;

    [Header("Estatísticas Player 2")]
    [SerializeField] private TextMeshProUGUI p2HeaderText;
    [SerializeField] private TextMeshProUGUI p2DistanceText;
    [SerializeField] private TextMeshProUGUI p2CoinsText;
    [SerializeField] private TextMeshProUGUI p2EnemiesText;
    [SerializeField] private TextMeshProUGUI p2LivesText;
    [SerializeField] private TextMeshProUGUI p2TotalRewardText;

    [Header("Estilo e Configurações")]
    [SerializeField] private float allDeadResultDelay = 3f;
    [SerializeField] private bool endlessLastManStanding = true;
    [SerializeField] private TextMeshProUGUI chaseGoalText;
    [SerializeField] private bool creditOnlyWinnerCoins = false;
    [SerializeField] private Color winnerHeaderColor = new Color(0.30f, 0.87f, 0.50f, 1f);
    [SerializeField] private Color eliminatedHeaderColor = new Color(0.97f, 0.44f, 0.44f, 1f);
    [SerializeField] private Color neutralHeaderColor = Color.white;

    private readonly List<PlayerController> players = new List<PlayerController>();
    private bool matchEnded = false;
    private PlayerController chasingSurvivor = null;
    private float chaseTargetDistance = 0f;
    private int eliminatedPlayerIndex = -1;
    private float lastDeathTime = -999f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (matchResultPanel != null)
            matchResultPanel.SetActive(false);
        if (chaseGoalText != null)
            chaseGoalText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (matchEnded || !endlessLastManStanding || chasingSurvivor == null)
            return;

        if (chasingSurvivor.IsDead)
        {
            chasingSurvivor = null;
            return;
        }

        if (chasingSurvivor.DistanceTravelled > chaseTargetDistance)
        {
            int winnerIdx = chasingSurvivor.PlayerIndex;
            chasingSurvivor = null;
            if (chaseGoalText != null) chaseGoalText.gameObject.SetActive(false);

            string title = $"PLAYER {winnerIdx + 1} WINS!";
            string reason = $"Player {winnerIdx + 1} surpassed Player {eliminatedPlayerIndex + 1}'s distance ({chaseTargetDistance:F0} m)!";
            float remainingAnimTime = Mathf.Max(0f, allDeadResultDelay - (Time.time - lastDeathTime));

            if (remainingAnimTime > 0.05f)
            {
                StartCoroutine(EndMatchWithDeathAnimationDelay(title, reason, winnerIdx, remainingAnimTime));
            }
            else
            {
                EndMatch(title, reason, winnerIdx);
            }
        }
    }

    /// <summary>
    /// Regra pura e testável de Last Man Standing inteligente para o modo Infinite Runner.
    /// Retorna: 0 (P1 vence), 1 (P2 vence), -1 (empate ou partida em andamento).
    /// </summary>
    public static int EvaluateLastManStandingWinner(
        bool p1Dead, float p1Dist, int p1Score,
        bool p2Dead, float p2Dist, int p2Score,
        out bool matchShouldEnd)
    {
        if (!p1Dead && !p2Dead)
        {
            matchShouldEnd = false;
            return -1;
        }

        if (p1Dead && !p2Dead)
        {
            if (p2Dist > p1Dist)
            {
                matchShouldEnd = true;
                return 1;
            }
            matchShouldEnd = false;
            return -1;
        }

        if (!p1Dead && p2Dead)
        {
            if (p1Dist > p2Dist)
            {
                matchShouldEnd = true;
                return 0;
            }
            matchShouldEnd = false;
            return -1;
        }

        // Ambos eliminados
        matchShouldEnd = true;
        if (Mathf.Abs(p1Dist - p2Dist) > 0.5f)
            return p1Dist > p2Dist ? 0 : 1;

        if (p1Score != p2Score)
            return p1Score > p2Score ? 0 : 1;

        return -1;
    }

    private void Start()
    {
        if (GameSettings.Instance == null || !GameSettings.Instance.IsTwoPlayerMode)
            return;

        Invoke(nameof(RegisterPlayers), 0.1f);
    }

    private void OnDestroy()
    {
        foreach (var player in players)
        {
            if (player != null)
                player.OnPlayerDied -= HandlePlayerDied;
        }

        if (Instance == this)
            Instance = null;
    }

    public void RegisterPlayers()
    {
        if (PlayerManager.Instance == null) return;

        foreach (var existing in players)
        {
            if (existing != null)
                existing.OnPlayerDied -= HandlePlayerDied;
        }
        players.Clear();

        List<PlayerController> spawned = PlayerManager.Instance.GetAllPlayers();
        foreach (var player in spawned)
        {
            if (player == null) continue;
            players.Add(player);
            player.OnPlayerDied += HandlePlayerDied;
        }
    }

    /// <summary>
    /// Chamado quando um jogador cruza a linha de chegada.
    /// </summary>
    public void NotifyPlayerFinished(PlayerController winner)
    {
        if (matchEnded || winner == null) return;

        string title = $"PLAYER {winner.PlayerIndex + 1} WINS!";
        string reason = $"Player {winner.PlayerIndex + 1} crossed the bridge first!";
        EndMatch(title, reason, winner.PlayerIndex);
    }

    private void HandlePlayerDied(PlayerController deadPlayer)
    {
        if (matchEnded || deadPlayer == null) return;
        lastDeathTime = Time.time;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowPlayerEliminated(deadPlayer.PlayerIndex);
        }

        if (endlessLastManStanding && players.Count >= 2 && players[0] != null && players[1] != null)
        {
            PlayerController p1 = players[0];
            PlayerController p2 = players[1];
            int winnerIdx = EvaluateLastManStandingWinner(
                p1.IsDead, p1.DistanceTravelled, CalculatePlayerReward(p1),
                p2.IsDead, p2.DistanceTravelled, CalculatePlayerReward(p2),
                out bool shouldEnd);

            if (p1.IsDead && p2.IsDead)
            {
                chasingSurvivor = null;
                if (chaseGoalText != null) chaseGoalText.gameObject.SetActive(false);
                StartCoroutine(EndMatchAfterDeathDelayCoroutine());
                return;
            }

            if (shouldEnd && winnerIdx >= 0)
            {
                chasingSurvivor = null;
                if (chaseGoalText != null) chaseGoalText.gameObject.SetActive(false);
                StartCoroutine(EndMatchWithDeathAnimationDelay(
                    $"PLAYER {winnerIdx + 1} WINS!",
                    $"Player {winnerIdx + 1} outlasted Player {deadPlayer.PlayerIndex + 1} in the lead!",
                    winnerIdx,
                    allDeadResultDelay
                ));
                return;
            }

            // O sobrevivente ainda está atrás da distância do eliminado: modo perseguição!
            PlayerController survivor = p1.IsDead ? p2 : p1;
            chasingSurvivor = survivor;
            chaseTargetDistance = deadPlayer.DistanceTravelled;
            eliminatedPlayerIndex = deadPlayer.PlayerIndex;

            if (chaseGoalText != null)
            {
                chaseGoalText.text = $"PASS {chaseTargetDistance:F0} m TO WIN!";
                chaseGoalText.gameObject.SetActive(true);
            }
            return;
        }

        // Fallback clássico: espera ambos morrerem
        bool allDead = true;
        foreach (var p in players)
        {
            if (p != null && !p.IsDead)
            {
                allDead = false;
                break;
            }
        }

        if (allDead)
        {
            StartCoroutine(EndMatchAfterDeathDelayCoroutine());
        }
    }

    private IEnumerator EndMatchWithDeathAnimationDelay(string title, string reason, int winnerIndex, float delay)
    {
        // Marca partida como encerrando e para movimento/spawners, mas mantém Time.timeScale = 1
        // para a animação de morte e a deathCamera do jogador eliminado tocarem por completo
        matchEnded = true;

        foreach (var p in players)
        {
            if (p != null) p.StopPlayer();
        }

        foreach (var spawner in FindObjectsByType<SpawnManager>(FindObjectsSortMode.None))
            spawner.StopSpawning();

        foreach (var ps in FindObjectsByType<PatternSpawnManager>(FindObjectsSortMode.None))
            ps.StopSpawning();

        if (InfiniteBridgeManager.Instance != null)
            InfiniteBridgeManager.Instance.SetRunning(false);

        yield return new WaitForSeconds(delay);

        ShowMatchResult(title, reason, winnerIndex);
    }

    private IEnumerator EndMatchAfterDeathDelayCoroutine()
    {
        yield return new WaitForSeconds(allDeadResultDelay);

        if (matchEnded) yield break;

        PlayerController winner = DetermineWinnerByStats();
        if (winner != null)
        {
            EndMatch(
                $"PLAYER {winner.PlayerIndex + 1} WINS!",
                $"Both eliminated — Player {winner.PlayerIndex + 1} went further!",
                winner.PlayerIndex
            );
        }
        else
        {
            EndMatch("DRAW!", "Both players finished with the same score!", -1);
        }
    }

    private PlayerController DetermineWinnerByStats()
    {
        if (players.Count < 2) return players.Count == 1 ? players[0] : null;

        PlayerController p1 = players[0];
        PlayerController p2 = players[1];

        if (p1 == null) return p2;
        if (p2 == null) return p1;

        // Critério 1: Maior distância percorrida
        if (Mathf.Abs(p1.DistanceTravelled - p2.DistanceTravelled) > 0.5f)
            return p1.DistanceTravelled > p2.DistanceTravelled ? p1 : p2;

        // Critério 2 (desempate): Pontuação de moedas + abates
        int score1 = CalculatePlayerReward(p1);
        int score2 = CalculatePlayerReward(p2);
        if (score1 != score2)
            return score1 > score2 ? p1 : p2;

        return null; // Empate
    }

    private void EndMatch(string title, string reason, int winnerIndex)
    {
        matchEnded = true;

        // Para todos os jogadores e spawners
        foreach (var p in players)
        {
            if (p != null) p.StopPlayer();
        }

        SpawnManager[] spawners = FindObjectsByType<SpawnManager>(FindObjectsSortMode.None);
        foreach (var spawner in spawners)
        {
            spawner.StopSpawning();
        }

        PatternSpawnManager[] patternSpawners = FindObjectsByType<PatternSpawnManager>(FindObjectsSortMode.None);
        foreach (var ps in patternSpawners)
        {
            ps.StopSpawning();
        }

        if (InfiniteBridgeManager.Instance != null)
            InfiniteBridgeManager.Instance.SetRunning(false);

        ShowMatchResult(title, reason, winnerIndex);
    }

    private void ShowMatchResult(string title, string reason, int winnerIndex)
    {
        if (chaseGoalText != null)
            chaseGoalText.gameObject.SetActive(false);

        if (uiToHideOnFinish != null)
        {
            foreach (var ui in uiToHideOnFinish)
            {
                if (ui != null) ui.SetActive(false);
            }
        }

        if (menuManager != null)
            menuManager.PlayMenuMusic();

        if (winnerTitleText != null) winnerTitleText.text = title;
        if (subtitleReasonText != null) subtitleReasonText.text = reason;

        int totalRewardToSave = 0;

        if (players.Count > 0 && players[0] != null)
        {
            int reward1 = CalculatePlayerReward(players[0]);
            if (!creditOnlyWinnerCoins || winnerIndex == 0 || winnerIndex < 0)
                totalRewardToSave += reward1;

            ApplyHeaderStyle(p1HeaderText, players[0], winnerIndex == 0);
            FillPlayerStatsUI(players[0], reward1, p1DistanceText, p1CoinsText, p1EnemiesText, p1LivesText, p1TotalRewardText);
        }

        if (players.Count > 1 && players[1] != null)
        {
            int reward2 = CalculatePlayerReward(players[1]);
            if (!creditOnlyWinnerCoins || winnerIndex == 1 || winnerIndex < 0)
                totalRewardToSave += reward2;

            ApplyHeaderStyle(p2HeaderText, players[1], winnerIndex == 1);
            FillPlayerStatsUI(players[1], reward2, p2DistanceText, p2CoinsText, p2EnemiesText, p2LivesText, p2TotalRewardText);
        }

        if (CurrencyManager.Instance != null && totalRewardToSave > 0)
        {
            CurrencyManager.Instance.AddCurrency(totalRewardToSave);
        }

        Time.timeScale = 0f;

        if (matchResultPanel != null)
            matchResultPanel.SetActive(true);
    }

    private void ApplyHeaderStyle(TextMeshProUGUI headerText, PlayerController player, bool isWinner)
    {
        if (headerText == null || player == null) return;

        string baseLabel = $"Player {player.PlayerIndex + 1}";
        if (isWinner)
        {
            headerText.text = $"{baseLabel} (WINNER)";
            headerText.color = winnerHeaderColor;
        }
        else if (player.IsDead)
        {
            headerText.text = $"{baseLabel} (DEAD)";
            headerText.color = eliminatedHeaderColor;
        }
        else
        {
            headerText.text = baseLabel;
            headerText.color = neutralHeaderColor;
        }
    }

    private int CalculatePlayerReward(PlayerController player)
    {
        if (player == null) return 0;
        int lives = Mathf.Max(0, player.GetCurrentHealth());
        return player.CoinsCollected + (lives * 5) + (player.EnemiesDefeated * 10);
    }

    private void FillPlayerStatsUI(
        PlayerController player,
        int reward,
        TextMeshProUGUI distText,
        TextMeshProUGUI coinsText,
        TextMeshProUGUI enemiesText,
        TextMeshProUGUI livesText,
        TextMeshProUGUI rewardText)
    {
        if (distText != null) distText.text = $"{player.DistanceTravelled:F1} m";
        if (coinsText != null) coinsText.text = player.CoinsCollected.ToString();
        if (enemiesText != null) enemiesText.text = player.EnemiesDefeated.ToString();
        if (livesText != null) livesText.text = Mathf.Max(0, player.GetCurrentHealth()).ToString();
        if (rewardText != null) rewardText.text = reward.ToString();
    }
}
