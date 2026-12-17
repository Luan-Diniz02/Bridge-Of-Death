using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Gerencia todos os players na cena (spawn, referências, multiplayer)
/// </summary>
[DefaultExecutionOrder(-100)] // Executa antes dos outros scripts
public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance { get; private set; }
    
    [Header("Spawn Configuration")]
    [SerializeField] private Transform[] spawnPoints; // Pontos de spawn para cada player
    [SerializeField] private bool spawnOnStart = true;

    [Header("Input Configuration (Multiplayer)")]
    [SerializeField] private InputActionAsset inputActionsAsset; // Opcional: usa o do PlayerInput se vazio
    
    [Header("Player Prefabs")]
    [SerializeField] private GameObject defaultPlayerPrefab; // Prefab padrão se não houver loja
    [SerializeField] private CharacterPrefabMapping[] characterPrefabs; // Mapeamento ID → Prefab
    
    [System.Serializable]
    public class CharacterPrefabMapping
    {
        public string characterID;
        public GameObject prefab;
    }
    
    private List<GameObject> playerGameObjects = new List<GameObject>();
    private List<PlayerController> playerControllers = new List<PlayerController>();
    
    public int PlayerCount => playerControllers.Count;
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureCharacterSelection();
    }

    private void EnsureCharacterSelection()
    {
        if (CharacterSelection.Instance == null)
        {
            GameObject selectionObj = new GameObject("CharacterSelection");
            selectionObj.AddComponent<CharacterSelection>();
        }
    }

    void Start()
    {
        EnsureCharacterSelection();

        if (spawnOnStart && GameFlowManager.Instance == null)
        {
            SpawnPlayers();
            
            // Notifica CameraManager para atribuir câmeras
            if (CameraManager.Instance != null)
            {
                CameraManager.Instance.AssignCamerasToPlayers();
            }
        }
    }
    
    /// <summary>
    /// Spawna os players baseado nas configurações
    /// </summary>
    public void SpawnPlayers()
    {
        SpawnPlayers(true);
    }

    /// <summary>
    /// Spawna os players podendo iniciar parados em Idle (ex.: durante contagem regressiva).
    /// </summary>
    public void SpawnPlayers(bool allowMovementOnSpawn)
    {
        ClearPlayers();

        int playerCount = GameSettings.Instance != null && GameSettings.Instance.IsTwoPlayerMode ? 2 : 1;

        for (int i = 0; i < playerCount; i++)
        {
            SpawnPlayer(i, allowMovementOnSpawn);
        }
    }

    /// <summary>
    /// Spawna apenas o Player 1 parado na pista 1 como preview no Menu inicial (estilo Subway Surfers).
    /// </summary>
    public PlayerController SpawnPreviewPlayer1()
    {
        ClearPlayers();
        SpawnPlayer(0, allowMovementOnSpawn: false);
        return GetPlayer(0);
    }

    /// <summary>
    /// Spawna um player específico
    /// </summary>
    private void SpawnPlayer(int playerIndex, bool allowMovementOnSpawn = true)
    {
        if (playerIndex >= spawnPoints.Length)
        {
            Debug.LogError($"Spawn point {playerIndex} não existe! Adicione mais spawn points.");
            return;
        }

        GameObject playerPrefab = GetPlayerPrefab(playerIndex);
        if (playerPrefab == null)
        {
            Debug.LogError($"Nenhum prefab disponível para player {playerIndex}");
            return;
        }

        Transform spawnPoint = spawnPoints[playerIndex];
        GameObject player = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);

        // Configura identificação (mantém tag "Player" para ambos, diferenciando por PlayerIndex e nome)
        player.name = $"Player{playerIndex + 1}";
        player.tag = "Player";

        // Adiciona às listas
        playerGameObjects.Add(player);

        PlayerController controller = player.GetComponent<PlayerController>();
        if (controller != null)
        {
            bool isMultiplayer = GameSettings.Instance != null && GameSettings.Instance.IsTwoPlayerMode;
            controller.Initialize(playerIndex, spawnPoint.position.x, isMultiplayer);
            playerControllers.Add(controller);
            ConfigurePlayerInput(controller, playerIndex);

            if (!allowMovementOnSpawn)
            {
                controller.SetMovementAllowed(false);
            }
        }

        Debug.Log($"Player {playerIndex + 1} spawnado em {spawnPoint.position}");
    }
    
    /// <summary>
    /// Obtém o prefab do personagem selecionado ou padrão
    /// </summary>
    private GameObject GetPlayerPrefab(int playerIndex)
    {
        EnsureCharacterSelection();

        // Player 2 em Split Screen - usa seleção separada
        if (playerIndex == 1 && CharacterSelection.Instance != null)
        {
            string player2ID = CharacterSelection.Instance.GetPlayer2CharacterID();
            
            if (!string.IsNullOrEmpty(player2ID))
            {
                // Tenta buscar prefab do CharacterSelection
                GameObject player2Prefab = CharacterSelection.Instance.GetPlayer2CharacterPrefab();
                
                // Se não tem prefab, tenta reconstruir do mapeamento
                if (player2Prefab == null)
                {
                    player2Prefab = GetPrefabByID(player2ID);
                    if (player2Prefab != null)
                    {
                        CharacterSelection.Instance.RebuildPlayer2PrefabReference(player2Prefab);
                    }
                }
                
                if (player2Prefab != null)
                {
                    Debug.Log($"Player 2: Usando personagem {player2ID}");
                    return player2Prefab;
                }
            }
        }
        
        // Player 1 (ou Player 2 sem seleção específica)
        // Prioridade 1: CharacterSelection com ID salvo
        if (CharacterSelection.Instance != null)
        {
            string selectedID = CharacterSelection.Instance.GetSelectedCharacterID();
            
            if (!string.IsNullOrEmpty(selectedID))
            {
                // Tenta buscar prefab do CharacterSelection
                GameObject prefab = CharacterSelection.Instance.GetSelectedCharacterPrefab();
                
                // Se não tem prefab, tenta reconstruir do mapeamento
                if (prefab == null)
                {
                    prefab = GetPrefabByID(selectedID);
                    
                    if (prefab != null)
                    {
                        CharacterSelection.Instance.RebuildPrefabReference(prefab);
                    }
                }
                
                if (prefab != null)
                {
                    Debug.Log($"Player {playerIndex + 1}: Usando personagem {selectedID}");
                    return prefab;
                }
            }
        }
        
        // Prioridade 2: Tenta obter da loja se estiver na mesma cena
        SimpleStoreManager storeManager = FindFirstObjectByType<SimpleStoreManager>();
        if (storeManager != null)
        {
            SimpleStoreCharacter selectedCharacter = storeManager.GetSelectedCharacter();
            if (selectedCharacter != null && selectedCharacter.CharacterPrefab != null)
            {
                Debug.Log($"Player {playerIndex + 1}: Usando personagem da loja: {selectedCharacter.CharacterID}");
                return selectedCharacter.CharacterPrefab;
            }
        }
        
        // Fallback para prefab padrão
        Debug.Log($"Player {playerIndex + 1}: Usando prefab padrão");
        return defaultPlayerPrefab;
    }
    
    /// <summary>
    /// Busca um prefab pelo ID no mapeamento
    /// </summary>
    private GameObject GetPrefabByID(string characterID)
    {
        if (characterPrefabs == null || characterPrefabs.Length == 0)
        {
            Debug.LogWarning("PlayerManager: Lista de characterPrefabs está vazia! Configure no Inspector.");
            return null;
        }
        
        foreach (var mapping in characterPrefabs)
        {
            if (mapping.characterID == characterID && mapping.prefab != null)
            {
                return mapping.prefab;
            }
        }
        
        Debug.LogWarning($"PlayerManager: Prefab não encontrado para ID '{characterID}'");
        return null;
    }
    
    /// <summary>
    /// Configura o input do player (mesmo teclado WASD/Setas + Gamepad opcional em Split-Screen)
    /// </summary>
    private void ConfigurePlayerInput(PlayerController controller, int playerIndex)
    {
        bool isMultiplayer = GameSettings.Instance != null && GameSettings.Instance.IsTwoPlayerMode;
        if (!isMultiplayer) return;

        PlayerInput playerInput = controller.GetComponent<PlayerInput>();
        InputActionAsset assetToUse = inputActionsAsset != null
            ? inputActionsAsset
            : (playerInput != null ? playerInput.actions : null);

        if (assetToUse == null)
        {
            Debug.LogWarning($"PlayerManager: InputActionAsset não encontrado para Player {playerIndex + 1}.");
            return;
        }

        string mapName = playerIndex == 0 ? "Player 1" : "Player 2";
        InputDevice assignedGamepad = null;

        int gamepadCount = Gamepad.all.Count;
        if (gamepadCount >= 2)
        {
            assignedGamepad = playerIndex < gamepadCount ? Gamepad.all[playerIndex] : null;
        }
        else if (gamepadCount == 1 && playerIndex == 1)
        {
            // Se houver apenas 1 controle conectado, permite que o P2 use Setas ou o Gamepad
            assignedGamepad = Gamepad.all[0];
        }

        controller.ConfigureMultiplayerInput(assetToUse, mapName, assignedGamepad);
    }
    
    /// <summary>
    /// Obtém um player específico por índice
    /// </summary>
    public PlayerController GetPlayer(int index)
    {
        if (index < 0 || index >= playerControllers.Count)
            return null;
        return playerControllers[index];
    }
    
    /// <summary>
    /// Obtém o GameObject do player por índice
    /// </summary>
    public GameObject GetPlayerGameObject(int index)
    {
        if (index < 0 || index >= playerGameObjects.Count)
            return null;
        return playerGameObjects[index];
    }
    
    /// <summary>
    /// Obtém o player mais próximo de uma posição
    /// </summary>
    public PlayerController GetClosestPlayer(Vector3 position)
    {
        if (playerControllers.Count == 0)
            return null;
        
        PlayerController closest = null;
        float minDistance = float.MaxValue;
        
        foreach (var player in playerControllers)
        {
            if (player == null) continue;
            
            float distance = Vector3.Distance(position, player.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closest = player;
            }
        }
        
        return closest;
    }
    
    /// <summary>
    /// Obtém o GameObject do player mais próximo
    /// </summary>
    public GameObject GetClosestPlayerGameObject(Vector3 position)
    {
        PlayerController controller = GetClosestPlayer(position);
        return controller?.gameObject;
    }
    
    /// <summary>
    /// Obtém todos os players ativos
    /// </summary>
    public List<PlayerController> GetAllPlayers()
    {
        return new List<PlayerController>(playerControllers);
    }
    
    /// <summary>
    /// Obtém todos os GameObjects dos players
    /// </summary>
    public List<GameObject> GetAllPlayerGameObjects()
    {
        return new List<GameObject>(playerGameObjects);
    }
    
    /// <summary>
    /// Limpa todos os players da cena
    /// </summary>
    private void ClearPlayers()
    {
        foreach (var player in playerGameObjects)
        {
            if (player != null)
                Destroy(player);
        }
        
        playerGameObjects.Clear();
        playerControllers.Clear();
    }
    
    /// <summary>
    /// Remove um player específico
    /// </summary>
    public void RemovePlayer(int index)
    {
        if (index < 0 || index >= playerGameObjects.Count)
            return;
        
        if (playerGameObjects[index] != null)
            Destroy(playerGameObjects[index]);
        
        playerGameObjects.RemoveAt(index);
        
        if (index < playerControllers.Count)
            playerControllers.RemoveAt(index);
    }
    
    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
