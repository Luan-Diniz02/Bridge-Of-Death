using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Gerencia câmeras e atribui automaticamente aos players
/// </summary>
[DefaultExecutionOrder(-99)] // Executa logo após PlayerManager
public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance { get; private set; }
    
    [Header("Menu Camera (Cena Unificada)")]
    [SerializeField] private CinemachineCamera menuVirtualCamera;
    [SerializeField] private int menuCameraPriority = 20;
    [SerializeField] private int gameplayCameraPriority = 10;

    [Header("Player 1 Camera References")]
    [SerializeField] private CinemachineCamera mainVirtualCamera;
    [SerializeField] private CinemachineCamera deathCamera;
    [SerializeField] private Camera mainCamera;

    [Header("Player 2 Camera References (Split-Screen)")]
    [SerializeField] private CinemachineCamera player2VirtualCamera;
    [SerializeField] private CinemachineCamera player2DeathCamera;
    [SerializeField] private Camera player2Camera;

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
        
        if (mainCamera == null)
            mainCamera = Camera.main;
    }
    
    void Start()
    {
        if (autoAssignToPlayers && GameFlowManager.Instance == null)
        {
            // Aguarda um frame para garantir que players foram spawnados
            Invoke(nameof(AssignCamerasToPlayers), 0.1f);
        }
    }
    
    /// <summary>
    /// Atribui câmeras aos players automaticamente (Single Player ou Split-Screen Vertical)
    /// </summary>
    public void AssignCamerasToPlayers()
    {
        if (PlayerManager.Instance == null)
        {
            Debug.LogWarning("PlayerManager não encontrado!");
            return;
        }

        bool isSplitScreen = GameSettings.Instance != null
            && GameSettings.Instance.IsTwoPlayerMode
            && GameSettings.Instance.SplitScreenEnabled;

        ConfigureCameraViewportsAndChannels(isSplitScreen);

        // Player 1
        PlayerController player1 = PlayerManager.Instance.GetPlayer(0);
        if (player1 != null)
        {
            AssignCameraToPlayer(player1, mainVirtualCamera, deathCamera, mainCamera);
            Debug.Log("Câmera atribuída ao Player 1");
        }

        // Player 2 (Split-Screen)
        if (isSplitScreen)
        {
            PlayerController player2 = PlayerManager.Instance.GetPlayer(1);
            if (player2 != null && player2Camera != null && player2VirtualCamera != null)
            {
                AssignCameraToPlayer(player2, player2VirtualCamera, player2DeathCamera, player2Camera);
                Debug.Log("Câmera Split-Screen atribuída ao Player 2");
            }
            else if (player2 != null)
            {
                Debug.LogWarning("CameraManager: Referências de câmera do Player 2 não atribuídas no Inspector!");
            }
        }
    }

    private void ConfigureCameraViewportsAndChannels(bool isSplitScreen)
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (!isSplitScreen)
        {
            if (mainCamera != null)
            {
                mainCamera.gameObject.SetActive(true);
                mainCamera.rect = new Rect(0f, 0f, 1f, 1f);
                if (mainCamera.TryGetComponent(out CinemachineBrain singleBrain))
                    singleBrain.ChannelMask = OutputChannels.Channel01;
            }

            if (mainVirtualCamera != null) mainVirtualCamera.OutputChannel = OutputChannels.Channel01;
            if (deathCamera != null) deathCamera.OutputChannel = OutputChannels.Channel01;

            if (player2Camera != null)
                player2Camera.gameObject.SetActive(false);

            return;
        }

        // Split-Screen Vertical: Player 1 à esquerda, Player 2 à direita
        if (mainCamera != null)
        {
            mainCamera.gameObject.SetActive(true);
            mainCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
            if (mainCamera.TryGetComponent(out CinemachineBrain brain1))
                brain1.ChannelMask = OutputChannels.Channel01;
        }

        if (mainVirtualCamera != null) mainVirtualCamera.OutputChannel = OutputChannels.Channel01;
        if (deathCamera != null) deathCamera.OutputChannel = OutputChannels.Channel01;

        if (player2Camera != null)
        {
            player2Camera.gameObject.SetActive(true);
            player2Camera.rect = new Rect(0.5f, 0f, 0.5f, 1f);

            // Garante apenas 1 AudioListener ativo na cena
            if (player2Camera.TryGetComponent(out AudioListener p2Listener))
                p2Listener.enabled = false;

            if (player2Camera.TryGetComponent(out CinemachineBrain brain2))
                brain2.ChannelMask = OutputChannels.Channel02;
        }

        if (player2VirtualCamera != null) player2VirtualCamera.OutputChannel = OutputChannels.Channel02;
        if (player2DeathCamera != null) player2DeathCamera.OutputChannel = OutputChannels.Channel02;
    }

    /// <summary>
    /// Atribui as câmeras a um player específico
    /// </summary>
    public void AssignCameraToPlayer(PlayerController player, CinemachineCamera vcam, CinemachineCamera deathCam, Camera targetCamera = null)
    {
        if (player == null || vcam == null)
        {
            Debug.LogWarning("Player ou câmera virtual nula!");
            return;
        }

        Transform lookAtTarget = FindLookAtTarget(player.transform);

        vcam.Follow = lookAtTarget != null ? lookAtTarget : player.transform;

        if (deathCam != null)
        {
            deathCam.Follow = lookAtTarget != null ? lookAtTarget : player.transform;
        }

        CameraController playerCamController = player.GetComponent<CameraController>();
        if (playerCamController != null)
        {
            playerCamController.SetCameras(vcam, deathCam, targetCamera != null ? targetCamera : mainCamera);
        }
    }
    
    /// <summary>
    /// Busca recursivamente o objeto filho com a tag "LookAt"
    /// </summary>
    private Transform FindLookAtTarget(Transform parent)
    {
        // Verifica todos os filhos
        foreach (Transform child in parent)
        {
            if (child.CompareTag("LookAt"))
            {
                return child;
            }
            
            // Busca recursivamente nos filhos dos filhos
            Transform found = FindLookAtTarget(child);
            if (found != null)
            {
                return found;
            }
        }
        
        return null; // Não encontrou
    }
    
    /// <summary>
    /// Ativa a câmera do Menu focada no personagem (cena unificada estilo Subway Surfers).
    /// </summary>
    public void ActivateMenuCamera(PlayerController previewPlayer)
    {
        ConfigureCameraViewportsAndChannels(false);

        if (menuVirtualCamera == null) return;

        menuVirtualCamera.OutputChannel = OutputChannels.Channel01;
        if (mainCamera != null && mainCamera.TryGetComponent(out CinemachineBrain brain1))
            brain1.ChannelMask = OutputChannels.Channel01;

        if (previewPlayer != null)
        {
            Transform target = FindLookAtTarget(previewPlayer.transform);
            Transform followTarget = target != null ? target : previewPlayer.transform;
            menuVirtualCamera.Follow = followTarget;
            menuVirtualCamera.LookAt = followTarget;
        }

        if (mainVirtualCamera != null) mainVirtualCamera.Priority = gameplayCameraPriority;
        menuVirtualCamera.Priority = menuCameraPriority;
    }

    /// <summary>
    /// Desativa a prioridade da câmera do Menu para a Cinemachine fazer blend suave até a câmera de gameplay.
    /// </summary>
    public void DeactivateMenuCamera()
    {
        if (menuVirtualCamera != null)
            menuVirtualCamera.Priority = 0;

        if (mainVirtualCamera != null)
            mainVirtualCamera.Priority = gameplayCameraPriority;

        if (player2VirtualCamera != null)
            player2VirtualCamera.Priority = gameplayCameraPriority;
    }

    /// <summary>
    /// Notifica todas as câmeras Cinemachine sobre um teleporte de Floating Origin para evitar trancos.
    /// </summary>
    public void NotifyOriginShift(Vector3 shift)
    {
        WarpCamera(mainVirtualCamera, shift);
        WarpCamera(deathCamera, shift);
        WarpCamera(player2VirtualCamera, shift);
        WarpCamera(player2DeathCamera, shift);
        WarpCamera(menuVirtualCamera, shift);
    }

    private void WarpCamera(CinemachineCamera vcam, Vector3 shift)
    {
        if (vcam != null && vcam.Follow != null)
        {
            vcam.OnTargetObjectWarped(vcam.Follow, shift);
        }
    }

    /// <summary>
    /// Obtém a câmera principal
    /// </summary>
    public Camera GetMainCamera()
    {
        return mainCamera;
    }
    
    /// <summary>
    /// Obtém a virtual camera principal
    /// </summary>
    public CinemachineCamera GetMainVirtualCamera()
    {
        return mainVirtualCamera;
    }
}
