using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Orquestra a cena unificada (estilo Subway Surfers):
/// Menu (personagem em Idle na ponte + MenuCamera) -> Countdown (3, 2, 1, GO! + blend de câmera) -> Playing.
/// Suporta Single Player e Multiplayer Split-Screen sem recarregar cena ao iniciar.
/// </summary>
[DefaultExecutionOrder(-110)]
public class GameFlowManager : MonoBehaviour
{
    public enum GameState
    {
        Menu,
        Countdown,
        Playing
    }

    public static GameFlowManager Instance { get; private set; }
    private static bool skipMenuOnNextLoad = false;

    public GameState CurrentState { get; private set; } = GameState.Menu;

    [Header("Referências de Menus e HUD")]
    [SerializeField] private MenuManager menuManager;
    [SerializeField] private GameObject menuCanvasRoot;
    [SerializeField] private GameObject gameplayCanvasRoot;
    [SerializeField] private RectTransform player1HudPanel;
    [SerializeField] private GameObject player2HudPanel;
    [SerializeField] private GameObject splitDividerLine;

    [Header("Gerenciadores da Cena")]
    [SerializeField] private LevelCompleted singlePlayerLevelCompleted;
    [SerializeField] private MultiplayerMatchManager multiplayerMatchManager;
    [SerializeField] private GameObject track1SpawnersRoot;
    [SerializeField] private GameObject track2SpawnersRoot;

    [Header("Modo Infinite Runner (Opcional)")]
    [SerializeField] private InfiniteBridgeManager infiniteBridgeManager;
    [SerializeField] private PatternSpawnManager track1PatternSpawner;
    [SerializeField] private PatternSpawnManager track2PatternSpawner;

    [Header("Contagem Regressiva (3, 2, 1, GO!)")]
    [SerializeField] private GameObject countdownOverlay;
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private int countdownSeconds = 3;
    [SerializeField] private float goDisplayDuration = 0.6f;
    [SerializeField] private AudioSource countdownAudioSource;
    [SerializeField] private AudioClip beepClip;
    [SerializeField] private AudioClip goClip;

    private Coroutine countdownCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Mantém spawners desativados até o fim da contagem regressiva
        if (track1SpawnersRoot != null) track1SpawnersRoot.SetActive(false);
        if (track2SpawnersRoot != null) track2SpawnersRoot.SetActive(false);
        if (countdownOverlay != null) countdownOverlay.SetActive(false);
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (skipMenuOnNextLoad)
        {
            skipMenuOnNextLoad = false;
            bool isMultiplayer = GameSettings.Instance != null && GameSettings.Instance.IsTwoPlayerMode;
            StartMatch(isMultiplayer);
        }
        else
        {
            EnterMenuState();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Coloca a cena no estado de Menu inicial com o personagem do P1 em Idle na ponte.
    /// </summary>
    public void EnterMenuState()
    {
        CurrentState = GameState.Menu;

        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = false;
            GameSettings.Instance.SplitScreenEnabled = false;
        }

        if (track1SpawnersRoot != null) track1SpawnersRoot.SetActive(false);
        if (track2SpawnersRoot != null) track2SpawnersRoot.SetActive(false);
        if (track1PatternSpawner != null) track1PatternSpawner.ResetSpawner();
        if (track2PatternSpawner != null) track2PatternSpawner.ResetSpawner();
        if (ObjectPoolManager.Instance != null) ObjectPoolManager.Instance.DespawnAllActive();
        if (infiniteBridgeManager != null)
        {
            infiniteBridgeManager.ResetBridge();
            infiniteBridgeManager.SetRunning(false);
        }

        if (DynamicWeatherAndTimeManager.Instance != null)
        {
            DynamicWeatherAndTimeManager.Instance.ResetToStart();
        }
        if (gameplayCanvasRoot != null) gameplayCanvasRoot.SetActive(false);
        if (menuCanvasRoot != null) menuCanvasRoot.SetActive(true);
        if (countdownOverlay != null) countdownOverlay.SetActive(false);

        if (menuManager != null)
            menuManager.PlayMenuMusic();

        RefreshMenuPreviewCharacter();
    }

    /// <summary>
    /// Atualiza ao vivo o modelo 3D do personagem do Player 1 na ponte enquanto estiver no Menu/Loja.
    /// </summary>
    public void RefreshMenuPreviewCharacter()
    {
        if (CurrentState != GameState.Menu || PlayerManager.Instance == null)
            return;

        PlayerController previewPlayer = PlayerManager.Instance.SpawnPreviewPlayer1();
        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.ActivateMenuCamera(previewPlayer);
        }
    }

    /// <summary>
    /// Inicia uma partida Single Player direto da cena atual (sem LoadScene).
    /// </summary>
    public void StartSinglePlayer()
    {
        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = false;
            GameSettings.Instance.SplitScreenEnabled = false;
        }

        StartMatch(isMultiplayer: false);
    }

    /// <summary>
    /// Inicia uma partida Multiplayer Split-Screen direto da cena atual (sem LoadScene).
    /// </summary>
    public void StartMultiplayer()
    {
        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = true;
            GameSettings.Instance.SplitScreenEnabled = true;
        }

        StartMatch(isMultiplayer: true);
    }

    private void StartMatch(bool isMultiplayer)
    {
        if (countdownCoroutine != null)
            StopCoroutine(countdownCoroutine);

        CurrentState = GameState.Countdown;
        Time.timeScale = 1f;

        if (menuCanvasRoot != null) menuCanvasRoot.SetActive(false);
        if (gameplayCanvasRoot != null) gameplayCanvasRoot.SetActive(true);

        ConfigureHudLayout(isMultiplayer);
        ConfigureMatchManagers(isMultiplayer);

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.DespawnAllActive();

        if (infiniteBridgeManager != null)
        {
            infiniteBridgeManager.ResetBridge();
            infiniteBridgeManager.SetRunning(false);
        }

        if (DynamicWeatherAndTimeManager.Instance != null)
        {
            DynamicWeatherAndTimeManager.Instance.ResetToStart();
        }

        // Spawna jogadores em Idle (parados) na largada
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.SpawnPlayers(allowMovementOnSpawn: false);
        }

        // Faz blend suave da MenuCamera para a(s) câmera(s) de gameplay
        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.DeactivateMenuCamera();
            CameraManager.Instance.AssignCamerasToPlayers();
        }

        // Vincula HUD de vida, moedas e power-ups
        if (UIManager.Instance != null)
        {
            UIManager.Instance.AssignUIToPlayers();
        }

        // Registra jogadores nos gerenciadores de fim de partida
        if (isMultiplayer)
        {
            multiplayerMatchManager?.RegisterPlayers();
        }
        else if (PlayerManager.Instance != null)
        {
            singlePlayerLevelCompleted?.RegisterSinglePlayer(PlayerManager.Instance.GetPlayer(0));
        }

        if (menuManager != null)
            menuManager.PlayGameplayMusic();

        // Popula a ponte já durante a contagem regressiva (3, 2, 1) para a estrada não começar vazia
        if (track1PatternSpawner != null)
        {
            track1PatternSpawner.StartSpawning();
            if (isMultiplayer && track2PatternSpawner != null)
                track2PatternSpawner.StartSpawning();
        }

        countdownCoroutine = StartCoroutine(CountdownRoutine(isMultiplayer));
    }

    private void ConfigureHudLayout(bool isMultiplayer)
    {
        if (player1HudPanel != null)
        {
            player1HudPanel.anchorMin = new Vector2(0f, 0f);
            player1HudPanel.anchorMax = new Vector2(isMultiplayer ? 0.5f : 1f, 1f);
            player1HudPanel.offsetMin = Vector2.zero;
            player1HudPanel.offsetMax = Vector2.zero;
        }

        if (player2HudPanel != null)
            player2HudPanel.SetActive(isMultiplayer);

        if (splitDividerLine != null)
            splitDividerLine.SetActive(isMultiplayer);
    }

    private void ConfigureMatchManagers(bool isMultiplayer)
    {
        if (singlePlayerLevelCompleted != null)
            singlePlayerLevelCompleted.enabled = !isMultiplayer;

        if (multiplayerMatchManager != null)
            multiplayerMatchManager.enabled = isMultiplayer;
    }

    private IEnumerator CountdownRoutine(bool isMultiplayer)
    {
        if (countdownOverlay != null) countdownOverlay.SetActive(true);

        for (int count = countdownSeconds; count > 0; count--)
        {
            if (countdownText != null)
            {
                countdownText.text = count.ToString();
                StartCoroutine(PulseCountdownText());
            }

            if (countdownAudioSource != null && beepClip != null)
                countdownAudioSource.PlayOneShot(beepClip);

            yield return new WaitForSeconds(1f);
        }

        // Libera corrida e spawners no "GO!"
        CurrentState = GameState.Playing;

        if (countdownText != null)
        {
            countdownText.text = "GO!";
            StartCoroutine(PulseCountdownText());
        }

        if (countdownAudioSource != null && goClip != null)
            countdownAudioSource.PlayOneShot(goClip);

        if (infiniteBridgeManager != null)
            infiniteBridgeManager.SetRunning(true);

        if (track1PatternSpawner == null)
        {
            if (track1SpawnersRoot != null) track1SpawnersRoot.SetActive(true);
            if (track2SpawnersRoot != null) track2SpawnersRoot.SetActive(isMultiplayer);
        }

        if (PlayerManager.Instance != null)
        {
            foreach (var player in PlayerManager.Instance.GetAllPlayers())
            {
                if (player != null)
                    player.SetMovementAllowed(true);
            }
        }

        yield return new WaitForSeconds(goDisplayDuration);

        if (countdownOverlay != null) countdownOverlay.SetActive(false);
        countdownCoroutine = null;
    }

    private IEnumerator PulseCountdownText()
    {
        if (countdownText == null) yield break;

        Transform t = countdownText.transform;
        Vector3 startScale = Vector3.one * 1.4f;
        Vector3 endScale = Vector3.one;
        float duration = 0.25f;
        float elapsed = 0f;

        t.localScale = startScale;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            t.localScale = Vector3.Lerp(startScale, endScale, elapsed / duration);
            yield return null;
        }
        t.localScale = endScale;
    }

    /// <summary>
    /// Para conectar no botão "Try Again": recarrega a cena pulando direto para a contagem regressiva.
    /// </summary>
    public void RestartCurrentMatch()
    {
        skipMenuOnNextLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Para conectar no botão "Return": recarrega a cena voltando para o Menu inicial na ponte.
    /// </summary>
    public void ReturnToMenu()
    {
        skipMenuOnNextLoad = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
