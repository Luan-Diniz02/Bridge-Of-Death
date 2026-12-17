using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using UnityEngine.Playables;
using System;
using UnityEngine.Events;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(CameraController))]
[RequireComponent(typeof(LaneController))] 
[RequireComponent(typeof(AudioSource))]
public class PlayerController : MonoBehaviour
{
    // Singleton para acesso rápido (útil para single player)
    // Em multiplayer, use PlayerManager.GetPlayer(index) ou GetClosestPlayer()
    public static PlayerController Instance { get; private set; }

    public int PlayerIndex { get; private set; } = 0;
    public bool IsDead => dead;
    public int CoinsCollected { get; private set; } = 0;
    public int EnemiesDefeated { get; private set; } = 0;
    public float DistanceTravelled => accumulatedDistanceOffset + Mathf.Abs(transform.position.z - startZPosition);
    public float CurrentSpeed => baseSpeed * speedMultiplier;
    public float MaxSpeed => maxSpeed;

    public event Action<PlayerController, int, int> OnHealthChanged;
    public event Action<PlayerController> OnPlayerDied;
    public event Action<PlayerController, int> OnCoinsChanged;
    public event Action<PlayerController, int> OnEnemiesDefeatedChanged;

    private bool useGlobalPlayerStats = true;
    private float startZPosition;

    // Input dedicado para modo Split-Screen (evita conflito de teclado compartilhado)
    private InputActionAsset runtimeInputActions;
    private InputActionMap runtimeActionMap;
    private InputAction runtimeMoveAction;
    
    private CharacterController characterController;
    private PlayerInput playerInput;
    private Animator animator;
    private CameraController cameraController;
    private LaneController laneController; 
    private AudioSource audioSource;
    
    [Header("UI Power-Ups")]
    [SerializeField] private BarManager speedBoostBar;
    [SerializeField] private BarManager shieldBar;
    [SerializeField] private float powerUpBonus = 1f;

    [Header("Configurações de Movimento")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float gravity = 18f;
    [SerializeField] private bool allowMovement = true;

    [Header("Configurações de Slide")]
    [SerializeField] private float slideDuration = 0.75f;
    [SerializeField] private float slideHeightMultiplier = 0.45f;
    private bool isSliding = false;
    private float originalControllerHeight;
    private Vector3 originalControllerCenter;
    private Coroutine slideCoroutine;

    [Header("Responsividade de Input")]
    [SerializeField] private float jumpBufferDuration = 0.15f;
    [SerializeField] private float coyoteTimeDuration = 0.08f;
    [SerializeField] private float inputAxisDeadzone = 0.5f;
    private float jumpBufferTimer = 0f;
    private float coyoteTimer = 0f;
    private int lastInputX = 0;
    private int lastInputY = 0;

    public bool IsSliding => isSliding;

    [Header("Configurações de vida")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int currentHealth;
    [SerializeField] private bool dead = false;
    [SerializeField] private float invincibilityDuration = 1.5f;
    [SerializeField] private bool isInvincible = false;
    private bool shieldActive = false;

    public UnityEvent onPlayerDeath;

    private float verticalVelocity;
    private Vector3 forwardVelocity;
    private Vector3 horizontalVelocity;
    private Vector3 verticalVelocityVector;
    private Vector3 targetPosition;
    private float baseSpeed;
    private float speedMultiplier = 1f;
    
    [Header("Incremento de Velocidade")]
    [SerializeField] private float speedIncreaseAmount = 0.1f;
    [SerializeField] private float speedIncreaseInterval = 1f;
    [SerializeField] private float maxSpeed = 16f;
    private float nextSpeedIncreaseTime;
    private float accumulatedDistanceOffset = 0f;

    [Header("Áudio de Passos (Pitch por Velocidade)")]
    [SerializeField] private float minFootstepPitch = 0.95f;
    [SerializeField] private float maxFootstepPitch = 1.25f;
    [SerializeField] private float speedBoostFootstepPitch = 1.35f;

    // Variáveis para controlar as Corrotinas ativas
    private Coroutine speedBoostCoroutine;
    private Coroutine shieldCoroutine;

    void Awake()
    {
        // Singleton (apenas para Player 1 / single player)
        if (Instance == null)
        {
            Instance = this;
        }
        
        characterController = GetComponent<CharacterController>();
        if (characterController != null)
        {
            originalControllerHeight = characterController.height;
            originalControllerCenter = characterController.center;
        }
        playerInput = GetComponent<PlayerInput>();
        animator = GetComponent<Animator>();
        cameraController = GetComponent<CameraController>();
        laneController = GetComponent<LaneController>(); 
        audioSource = GetComponent<AudioSource>();

        currentHealth = maxHealth;
        startZPosition = transform.position.z;
        useGlobalPlayerStats = GameSettings.Instance == null || !GameSettings.Instance.IsTwoPlayerMode;

        if (useGlobalPlayerStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.SetMaxTotalHealth(maxHealth);
            PlayerStats.Instance.SetMaxHealth(maxHealth);
            HealPlayer(maxHealth); // Atualiza UI de vida
        }
        else
        {
            OnHealthChanged?.Invoke(this, currentHealth, maxHealth);
        }

        baseSpeed = speed;
        nextSpeedIncreaseTime = Time.time + speedIncreaseInterval;
    }

    /// <summary>
    /// Configura identidade, pista e modo de jogo do jogador (chamado pelo PlayerManager).
    /// </summary>
    public void Initialize(int playerIndex, float trackCenterX, bool isMultiplayer)
    {
        PlayerIndex = playerIndex;
        useGlobalPlayerStats = !isMultiplayer;
        startZPosition = transform.position.z;

        if (laneController != null)
        {
            laneController.SetCenterLaneX(trackCenterX);
        }

        OnHealthChanged?.Invoke(this, currentHealth, maxHealth);
        OnCoinsChanged?.Invoke(this, CoinsCollected);
        OnEnemiesDefeatedChanged?.Invoke(this, EnemiesDefeated);
    }

    /// <summary>
    /// Interrompe a corrida e os inputs do jogador (usado ao encerrar a partida).
    /// </summary>
    public void StopPlayer()
    {
        allowMovement = false;
        DisableInput();
        if (animator != null) animator.SetFloat("Speed", 0f);
        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
    }

    /// <summary>
    /// Libera ou bloqueia a movimentação do jogador (usado no estado Menu e Contagem Regressiva).
    /// </summary>
    public void SetMovementAllowed(bool allowed)
    {
        allowMovement = allowed;
        if (allowed)
        {
            accumulatedDistanceOffset = 0f;
            startZPosition = transform.position.z;
            nextSpeedIncreaseTime = Time.time + speedIncreaseInterval;
            EnableInput();
        }
        else
        {
            DisableInput();
            lastInputX = 0;
            lastInputY = 0;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            if (animator != null) animator.SetFloat("Speed", 0f);
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        }
    }

    /// <summary>
    /// Desloca o jogador com segurança durante um rebase de Floating Origin sem alterar DistanceTravelled.
    /// </summary>
    public void ApplyOriginShift(Vector3 shift)
    {
        accumulatedDistanceOffset += Mathf.Abs(transform.position.z - startZPosition);

        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.position += shift;
            characterController.enabled = wasEnabled;
        }
        else
        {
            transform.position += shift;
        }

        startZPosition = transform.position.z;
    }

    /// <summary>
    /// Aplica um incremento de velocidade respeitando o teto maxSpeed (também útil em testes).
    /// </summary>
    public void AdvanceSpeedStep()
    {
        baseSpeed = Mathf.Min(baseSpeed + speedIncreaseAmount, maxSpeed);
    }

    public void AddCoins(int amount)
    {
        if (amount == 0) return;
        CoinsCollected += amount;
        OnCoinsChanged?.Invoke(this, CoinsCollected);
    }

    public void AddEnemyDefeated(int count = 1)
    {
        if (count <= 0) return;
        EnemiesDefeated += count;
        OnEnemiesDefeatedChanged?.Invoke(this, EnemiesDefeated);
    }

    void Update()
    {
        HandleMovement();
        UpdateSpeedIncrease();
    }

    private void HandleMovement()
    {
        if (characterController == null || cameraController == null) return;

        bool flowControl = CheckMovementAllowed();
        if (!flowControl) return; 

        Vector3 cameraForward = cameraController.GetCameraForwardDirection();

        float finalSpeed = baseSpeed * speedMultiplier;
        forwardVelocity = cameraForward * finalSpeed;

        horizontalVelocity = laneController.CalculateLaneMovement(transform.position);

        UpdateGravityAndJump();
        verticalVelocityVector = Vector3.up * verticalVelocity;

        targetPosition = forwardVelocity + horizontalVelocity + verticalVelocityVector;
        characterController.Move(targetPosition * Time.deltaTime);
    }

    private bool CheckMovementAllowed()
    {
        if (!allowMovement || dead)
        {
            animator.SetFloat("Speed", 0);
            if(audioSource != null && audioSource.isPlaying) audioSource.Stop();
            return false;
        }
        else
        {
            animator.SetFloat("Speed", 1);
            if (audioSource != null)
            {
                float speedRatio = maxSpeed > speed ? Mathf.Clamp01((baseSpeed - speed) / (maxSpeed - speed)) : 0f;
                float targetPitch = Mathf.Lerp(minFootstepPitch, maxFootstepPitch, speedRatio);
                if (speedMultiplier > 1.01f)
                    targetPitch = Mathf.Max(targetPitch, speedBoostFootstepPitch);

                audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * 6f);
                if (!audioSource.isPlaying) audioSource.Play();
            }
        }
        return true;
    }

    private void UpdateGravityAndJump()
    {
        if (characterController.isGrounded)
        {
            coyoteTimer = coyoteTimeDuration;
            if (verticalVelocity < 0) verticalVelocity = -2f;
        }
        else
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);
            verticalVelocity -= gravity * Time.deltaTime;
        }

        if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
            if (characterController.isGrounded || coyoteTimer > 0f)
            {
                ExecuteJump();
            }
        }
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            lastInputX = 0;
            lastInputY = 0;
            return;
        }

        if (!context.performed || dead || !allowMovement) return;

        Vector2 input = context.ReadValue<Vector2>();

        int currX = input.x > inputAxisDeadzone ? 1 : (input.x < -inputAxisDeadzone ? -1 : 0);
        int currY = input.y > inputAxisDeadzone ? 1 : (input.y < -inputAxisDeadzone ? -1 : 0);

        // Detecção por borda de subida em cada eixo separadamente (evita disparos duplicados ao combinar teclas)
        if (currY != lastInputY)
        {
            if (currY > 0) BufferJump();
            else if (currY < 0) Slider();
        }

        // Permite troca de faixa imediata (incluindo toque duplo rápido ou reversão no meio da transição)
        if (currX != lastInputX && currX != 0)
        {
            Vector3 cameraRight = cameraController.GetCameraRightDirection();
            float dotProduct = Vector3.Dot(cameraRight, Vector3.right);
            int direction = currX < 0
                ? (dotProduct > 0 ? -1 : 1)
                : (dotProduct > 0 ? 1 : -1);

            laneController.MoveLane(direction);
        }

        lastInputX = currX;
        lastInputY = currY;
    }

    private void BufferJump()
    {
        jumpBufferTimer = jumpBufferDuration;
        if (characterController != null && (characterController.isGrounded || coyoteTimer > 0f))
        {
            ExecuteJump();
        }
    }

    private void ExecuteJump()
    {
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;

        if (isSliding) EndSlide();
        verticalVelocity = jumpForce;

        if (animator != null)
        {
            animator.ResetTrigger("Slider");
            animator.SetTrigger("Jump");
        }
    }

    private void Slider()
    {
        if (dead || !allowMovement) return;

        // Cancela buffer de pulo caso o jogador decida mergulhar para o slide
        jumpBufferTimer = 0f;

        // Fast-fall se o jogador apertar Slide no ar (responsividade estilo Subway Surfers)
        if (characterController != null && !characterController.isGrounded && verticalVelocity > -jumpForce * 1.4f)
        {
            verticalVelocity = -jumpForce * 1.4f;
        }

        if (isSliding) return;

        if (slideCoroutine != null) StopCoroutine(slideCoroutine);
        slideCoroutine = StartCoroutine(SlideCoroutine());
    }

    private IEnumerator SlideCoroutine()
    {
        isSliding = true;
        if (animator != null)
        {
            animator.ResetTrigger("Jump");
            animator.SetTrigger("Slider");
        }

        if (characterController != null && originalControllerHeight > 0f)
        {
            float newHeight = originalControllerHeight * slideHeightMultiplier;
            float heightDiff = originalControllerHeight - newHeight;
            characterController.height = newHeight;
            characterController.center = new Vector3(
                originalControllerCenter.x,
                originalControllerCenter.y - (heightDiff * 0.5f),
                originalControllerCenter.z
            );
        }

        yield return new WaitForSeconds(slideDuration);
        EndSlide();
    }

    private void EndSlide()
    {
        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
            slideCoroutine = null;
        }

        if (characterController != null && originalControllerHeight > 0f)
        {
            characterController.height = originalControllerHeight;
            characterController.center = originalControllerCenter;
        }

        isSliding = false;
    }

    public void DamagePlayer()
    {
        if (isInvincible || dead || shieldActive) return;
        currentHealth = Mathf.Max(0, currentHealth - 1);

        if (useGlobalPlayerStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.TakeDamage(1);
        }
        OnHealthChanged?.Invoke(this, currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            dead = true;
            animator.SetTrigger("Dead");
            DisableInput();
            cameraController.ActivateDeathCamera();
            OnPlayerDied?.Invoke(this);
            if (onPlayerDeath != null) StartCoroutine(onPlayerDeathCoroutine());
        }
        else
        {
            animator.SetTrigger("Hit");
        }
        StartCoroutine(InvincibilityCoroutine());
    }

    private IEnumerator onPlayerDeathCoroutine()
    {
        yield return new WaitForSeconds(3f);
        if (onPlayerDeath != null) onPlayerDeath.Invoke();
    }
    

    public void HealPlayer(int amount)
    {
        if (dead) return;
        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        if (useGlobalPlayerStats && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.Heal(amount);
        }
        OnHealthChanged?.Invoke(this, currentHealth, maxHealth);
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;
        yield return new WaitForSeconds(invincibilityDuration);
        isInvincible = false;
    }

    public void DisableInput()
    {
        if (runtimeActionMap != null)
        {
            runtimeActionMap.Disable();
            return;
        }
        if (playerInput != null) playerInput.DeactivateInput();
    }

    public void EnableInput()
    {
        if (runtimeActionMap != null)
        {
            runtimeActionMap.Enable();
            return;
        }
        if (playerInput != null) playerInput.ActivateInput();
    }

    /// <summary>
    /// Configura um InputActionAsset clonado por jogador no modo Split-Screen,
    /// permitindo que WASD (Player 1) e Setas (Player 2) compartilhem o mesmo teclado
    /// sem conflito no PlayerInput, com suporte opcional a Gamepad.
    /// </summary>
    public void ConfigureMultiplayerInput(InputActionAsset sourceAsset, string actionMapName, InputDevice optionalGamepad = null)
    {
        if (sourceAsset == null)
        {
            Debug.LogWarning($"PlayerController (P{PlayerIndex + 1}): InputActionAsset nulo para modo multiplayer.");
            return;
        }

        CleanupRuntimeInput();

        if (playerInput != null)
        {
            playerInput.DeactivateInput();
            playerInput.enabled = false;
        }

        runtimeInputActions = Instantiate(sourceAsset);

        var devices = new System.Collections.Generic.List<InputDevice>();
        if (Keyboard.current != null) devices.Add(Keyboard.current);
        if (optionalGamepad != null) devices.Add(optionalGamepad);
        if (devices.Count > 0)
        {
            runtimeInputActions.devices = devices.ToArray();
        }

        runtimeActionMap = runtimeInputActions.FindActionMap(actionMapName, true);
        runtimeMoveAction = runtimeActionMap.FindAction("Move", true);
        runtimeMoveAction.performed += OnMove;
        runtimeMoveAction.canceled += OnMove;
        runtimeActionMap.Enable();
    }

    private void CleanupRuntimeInput()
    {
        if (runtimeMoveAction != null)
        {
            runtimeMoveAction.performed -= OnMove;
            runtimeMoveAction.canceled -= OnMove;
            runtimeMoveAction = null;
        }

        if (runtimeActionMap != null)
        {
            runtimeActionMap.Disable();
            runtimeActionMap = null;
        }

        if (runtimeInputActions != null)
        {
            Destroy(runtimeInputActions);
            runtimeInputActions = null;
        }
    }

    private void OnDestroy()
    {
        CleanupRuntimeInput();
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Define as barras de UI para os power-ups (usado pelo UIManager)
    /// </summary>
    public void SetUIBars(BarManager speedBoost, BarManager shield)
    {
        speedBoostBar = speedBoost;
        shieldBar = shield;
        Debug.Log($"UI Bars atribuídas ao player: SpeedBoost={speedBoost != null}, Shield={shield != null}");
    }

    // --- LÓGICA DE SPEED BOOST CORRIGIDA ---
    public void ApplySpeedBoost(float duration, float effectValue)
    {
        float finalDuration = duration * powerUpBonus;
        
        // Se já existe uma corrotina rodando, para ela IMEDIATAMENTE
        if (speedBoostCoroutine != null)
        {
            StopCoroutine(speedBoostCoroutine);
            // Reseta o timer com a nova duração
            if (speedBoostBar != null) speedBoostBar.ResetTimer(finalDuration);
        }
        else
        {
            // Inicia a barra do zero
            if (speedBoostBar != null) speedBoostBar.StartTimer(finalDuration);
        }

        // Inicia a nova corrotina e guarda a referência
        speedBoostCoroutine = StartCoroutine(SpeedBoostCoroutine(finalDuration, effectValue));
    }

    private IEnumerator SpeedBoostCoroutine(float duration, float effectValue)
    {
        speedMultiplier = effectValue;
        
        yield return new WaitForSeconds(duration);
        
        speedMultiplier = 1f;
        speedBoostCoroutine = null;
        
        if (speedBoostBar != null) speedBoostBar.StopTimer();
    }
    
    private void UpdateSpeedIncrease()
    {
        if (dead || !allowMovement) return;
        
        if (Time.time >= nextSpeedIncreaseTime)
        {
            AdvanceSpeedStep();
            nextSpeedIncreaseTime = Time.time + speedIncreaseInterval;
        }
    }

    // --- LÓGICA DE SHIELD CORRIGIDA ---
    public void ApplyShield(float duration)
    {
        float finalDuration = duration * powerUpBonus;
        
        // Para a corrotina anterior se existir
        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
            // Reseta o timer com a nova duração
            if (shieldBar != null) shieldBar.ResetTimer(finalDuration);
        }
        else
        {
            // Inicia a barra do zero
            if (shieldBar != null) shieldBar.StartTimer(finalDuration);
        }
        
        // Inicia e guarda referência
        shieldCoroutine = StartCoroutine(ShieldCoroutine(finalDuration));
    }

    private IEnumerator ShieldCoroutine(float duration)
    {
        shieldActive = true;
        Debug.Log("Shield ativado!");
        
        yield return new WaitForSeconds(duration);
        
        shieldActive = false;
        shieldCoroutine = null;
        Debug.Log("Shield desativado!");
        
        if (shieldBar != null) shieldBar.StopTimer();
    }

    public bool getIsShield()
    {
        return shieldActive;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }
}