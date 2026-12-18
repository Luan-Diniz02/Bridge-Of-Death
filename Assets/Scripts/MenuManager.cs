using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gerencia a navegação unificada entre Menu Inicial, Menu de Pausa e Configurações
/// em um único Canvas, com retorno sensível ao contexto (Menu vs. Pausa).
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Configuração Geral")]
    [SerializeField] private int targetFrameRate = 60;

    [Header("Painéis Principais")]
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private GameObject settingsMenu;
    [SerializeField] private GameObject playMenu, storeMenu, exitMenu;

    [Header("Abas de Configurações")]
    [SerializeField] private GameObject audioPanel, videoPanel, creditsPanel;
    [SerializeField] private GameObject buttonAudioPressed, buttonVideoPressed, buttonCreditsPressed;

    [Header("HUD e Pausa")]
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject UI_Gameplay;

    [Header("Áudio de Fundo")]
    [SerializeField] private AudioSource audioSourceBackground;
    [SerializeField] private AudioClip audioClipMenu, audioClipGameplay;

    [Header("Gerenciadores")]
    [SerializeField] private AudioSettingsManager audioSettings;
    [SerializeField] private VideoSettingsManager videoSettings;
    [SerializeField] private SimpleStoreManager storeManager;

    private SettingsDataManager dataManager;
    private bool isPaused = false;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        Application.targetFrameRate = targetFrameRate;
        InitializeManagers();

        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (settingsMenu != null) settingsMenu.SetActive(false);
    }

    private void Start()
    {
        LoadAllSettings();
    }

    private void Update()
    {
        if (videoSettings != null)
            videoSettings.UpdateFPSDisplay();
    }

    private void InitializeManagers()
    {
        dataManager = new SettingsDataManager();

        if (audioSettings != null)
        {
            audioSettings.SetDataManager(dataManager);
            audioSettings.Initialize();
        }

        if (videoSettings != null)
        {
            videoSettings.SetDataManager(dataManager);
            videoSettings.Initialize();
        }
    }

    private void LoadAllSettings()
    {
        audioSettings?.LoadSettings();
        videoSettings?.LoadSettings();
    }

    public void SaveAllSettings()
    {
        audioSettings?.SaveSettings();
        videoSettings?.SaveSettings();
        dataManager?.Save();
    }

    // --- Navegação do Menu Inicial ---

    public void OpenPlayMenu()
    {
        ClearPlayer2SelectionFlag();
        SetActiveSafe(playMenu, true);
        SetActiveSafe(exitMenu, false);
        SetActiveSafe(storeMenu, false);
    }

    public void OpenExitMenu()
    {
        ClearPlayer2SelectionFlag();
        SetActiveSafe(exitMenu, true);
        SetActiveSafe(playMenu, false);
        SetActiveSafe(storeMenu, false);
    }

    public void CloseExitMenu() => SetActiveSafe(exitMenu, false);

    public void OpenStoreMenu()
    {
        ClearPlayer2SelectionFlag();
        ShowStorePanel();
    }

    /// <summary>
    /// Abre a loja em modo de seleção de personagem para o Player 2 (Split-Screen).
    /// </summary>
    public void OpenStoreMenuForPlayer2()
    {
        PlayerPrefs.SetInt("SelectingPlayer2", 1);
        PlayerPrefs.Save();
        ShowStorePanel();
    }

    private void ShowStorePanel()
    {
        SetActiveSafe(storeMenu, true);
        SetActiveSafe(playMenu, false);
        SetActiveSafe(exitMenu, false);

        if (storeManager == null)
            storeManager = FindFirstObjectByType<SimpleStoreManager>();

        storeManager?.RefreshAllCharactersUI();
    }

    private void ClearPlayer2SelectionFlag()
    {
        if (PlayerPrefs.GetInt("SelectingPlayer2", 0) != 0)
        {
            PlayerPrefs.SetInt("SelectingPlayer2", 0);
            PlayerPrefs.Save();
        }
    }

    // --- Menu de Pausa Unificado ---

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;

        SetActiveSafe(pauseButton, false);
        SetActiveSafe(UI_Gameplay, false);
        SetActiveSafe(settingsMenu, false);
        SetActiveSafe(pauseMenu, true);

        PlayMenuMusic();
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        SetActiveSafe(pauseMenu, false);
        SetActiveSafe(settingsMenu, false);
        SetActiveSafe(pauseButton, true);
        SetActiveSafe(UI_Gameplay, true);

        PlayGameplayMusic();
    }

    /// <summary>
    /// Compatibilidade com botões antigos: true = retoma gameplay, false = pausa.
    /// </summary>
    public void ShowPauseButton(bool state)
    {
        if (state) ResumeGame();
        else PauseGame();
    }

    // --- Configurações Compartilhadas (Menu Inicial e Pausa) ---

    public void OpenSettings()
    {
        ClearPlayer2SelectionFlag();

        if (isPaused)
            SetActiveSafe(pauseMenu, false);
        else
            SetActiveSafe(mainMenu, false);

        CloseAllSubmenus();
        SetActiveSafe(settingsMenu, true);

        OpenPanel(audioPanel);
        PressButton(buttonAudioPressed);
    }

    public void CloseSettings()
    {
        SaveAllSettings();
        SetActiveSafe(settingsMenu, false);

        if (isPaused)
            SetActiveSafe(pauseMenu, true);
        else
            SetActiveSafe(mainMenu, true);
    }

    public void OpenPanel(GameObject panel)
    {
        SetActiveSafe(audioPanel, false);
        SetActiveSafe(videoPanel, false);
        SetActiveSafe(creditsPanel, false);
        SetActiveSafe(panel, true);
    }

    public void ClosePanel(GameObject panel) => SetActiveSafe(panel, false);

    public void PressButton(GameObject button)
    {
        SetActiveSafe(buttonAudioPressed, false);
        SetActiveSafe(buttonVideoPressed, false);
        SetActiveSafe(buttonCreditsPressed, false);
        SetActiveSafe(button, true);
    }

    private void CloseAllSubmenus()
    {
        SetActiveSafe(playMenu, false);
        SetActiveSafe(exitMenu, false);
        SetActiveSafe(storeMenu, false);
    }

    // --- Áudio e Fluxo ---

    public void PlayMenuMusic()
    {
        PlayBackgroundClip(audioClipMenu);
        audioSettings?.MuteGameplaySounds();
    }

    public void PlayGameplayMusic()
    {
        PlayBackgroundClip(audioClipGameplay);
        audioSettings?.UnmuteGameplaySounds();
    }

    private void PlayBackgroundClip(AudioClip clip)
    {
        if (audioSourceBackground == null || clip == null) return;
        if (audioSourceBackground.clip == clip && audioSourceBackground.isPlaying) return;

        audioSourceBackground.clip = clip;
        audioSourceBackground.Play();
    }

    public void RestartMatch()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (GameFlowManager.Instance != null)
            GameFlowManager.Instance.RestartCurrentMatch();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (GameFlowManager.Instance != null)
            GameFlowManager.Instance.ReturnToMenu();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadScene(string sceneName)
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (GameFlowManager.Instance != null)
        {
            if (sceneName == "Menu")
            {
                GameFlowManager.Instance.ReturnToMenu();
                return;
            }

            if (sceneName == "Single Player" || sceneName == "Multiplayer")
            {
                GameFlowManager.Instance.RestartCurrentMatch();
                return;
            }
        }

        SceneManager.LoadScene(sceneName);
    }

    public void ExitGame() => Application.Quit();

    private static void SetActiveSafe(GameObject go, bool state)
    {
        if (go != null) go.SetActive(state);
    }
}
