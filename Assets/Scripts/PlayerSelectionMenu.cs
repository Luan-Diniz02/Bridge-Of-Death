using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu de seleção de modo de jogo (Single Player / Split Screen)
/// </summary>
public class PlayerSelectionMenu : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string storeSceneName = "Menu";
    [SerializeField] private string gameplaySceneName = "Single Player";
    [SerializeField] private string multiplayerSceneName = "Multiplayer";

    [Header("Menu & Character Selection (apenas para Split Screen)")]
    [SerializeField] private MenuManager menuManager;
    [SerializeField] private GameObject player2SelectionPanel; // Painel dedicado para escolher segundo personagem

    /// <summary>
    /// Chamado quando o botão "Single Player" é clicado
    /// </summary>
    public void OnSinglePlayerClicked()
    {
        PlayerPrefs.SetInt("SelectingPlayer2", 0);
        PlayerPrefs.Save();

        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = false;
            GameSettings.Instance.SplitScreenEnabled = false;
        }

        Debug.Log("Modo Single Player selecionado");
        Time.timeScale = 1f;

        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.StartSinglePlayer();
            return;
        }

        SceneManager.LoadScene(gameplaySceneName);
    }

    /// <summary>
    /// Chamado quando o botão "Split Screen" é clicado
    /// </summary>
    public void OnSplitScreenClicked()
    {
        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = true;
            GameSettings.Instance.SplitScreenEnabled = true;
        }

        Debug.Log("Modo Split Screen selecionado - Abrindo seleção de personagem do Player 2");
        OpenPlayer2Selection();
    }

    /// <summary>
    /// Inicia a partida Split-Screen imediatamente usando os personagens já salvos.
    /// </summary>
    public void StartSplitScreenMatch()
    {
        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = true;
            GameSettings.Instance.SplitScreenEnabled = true;
        }

        PlayerPrefs.SetInt("SelectingPlayer2", 0);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.StartMultiplayer();
            return;
        }

        SceneManager.LoadScene(multiplayerSceneName);
    }

    /// <summary>
    /// Abre a tela de seleção do segundo personagem
    /// </summary>
    private void OpenPlayer2Selection()
    {
        PlayerPrefs.SetInt("SelectingPlayer2", 1);
        PlayerPrefs.Save();

        // Opção 1: Mostrar painel dedicado na mesma cena
        if (player2SelectionPanel != null)
        {
            player2SelectionPanel.SetActive(true);
            return;
        }

        // Opção 2: Abrir a loja na mesma cena em modo "selecionar Player 2"
        if (menuManager != null)
        {
            menuManager.OpenStoreMenuForPlayer2();
            return;
        }

        // Opção 3: Carregar cena da loja
        SceneManager.LoadScene(storeSceneName);
    }

    /// <summary>
    /// Chamado quando o segundo personagem foi selecionado
    /// </summary>
    public void OnPlayer2Selected(string characterID, GameObject prefab)
    {
        PlayerPrefs.SetInt("SelectingPlayer2", 0);
        PlayerPrefs.Save();

        if (CharacterSelection.Instance != null)
        {
            CharacterSelection.Instance.SetPlayer2Character(characterID, prefab);
        }
        else
        {
            PlayerPrefs.SetString("SelectedCharacter_Player2", characterID);
            PlayerPrefs.Save();
        }

        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.IsTwoPlayerMode = true;
            GameSettings.Instance.SplitScreenEnabled = true;
        }

        Debug.Log($"Player 2 selecionado: {characterID} — Carregando {multiplayerSceneName}");
        Time.timeScale = 1f;

        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.StartMultiplayer();
            return;
        }

        SceneManager.LoadScene(multiplayerSceneName);
    }

    /// <summary>
    /// Cancela a seleção do Player 2 (ex.: ao voltar ao menu principal)
    /// </summary>
    public void CancelPlayer2Selection()
    {
        PlayerPrefs.SetInt("SelectingPlayer2", 0);
        PlayerPrefs.Save();
        if (player2SelectionPanel != null)
            player2SelectionPanel.SetActive(false);
    }

    /// <summary>
    /// Verifica se está em modo de seleção do Player 2
    /// </summary>
    public static bool IsSelectingPlayer2()
    {
        return PlayerPrefs.GetInt("SelectingPlayer2", 0) == 1;
    }
}
