using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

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
    public bool IsDead => health != null ? health.IsDead : dead;
    public int CoinsCollected { get; private set; } = 0;
    public int EnemiesDefeated { get; private set; } = 0;
    public float DistanceTravelled => accumulatedDistanceOffset + Mathf.Abs(transform.position.z - startZPosition);
    public float CurrentSpeed => baseSpeed * (powerUps != null ? powerUps.SpeedMultiplier : 1f);
    public float MaxSpeed => maxSpeed;
    public bool IsSliding => isSliding;

    public PlayerHealth Health => health;
    public PlayerPowerUps PowerUps => powerUps;
    public PlayerInputHandler InputHandler => inputHandler;

    public event Action<PlayerController, int, int> OnHealthChanged;
    public event Action<PlayerController> OnPlayerDied;
    public event Action<PlayerController, int> OnCoinsChanged;
    public event Action<PlayerController, int> OnEnemiesDefeatedChanged;

    private CharacterController characterController;
    private PlayerInput playerInput;
    private Animator animator;
    private CameraController cameraController;
    private LaneController laneController;
    private AudioSource audioSource;

    private PlayerHealth health;
    private PlayerPowerUps powerUps;
    private PlayerInputHandler inputHandler;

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

    [Header("Configurações de vida")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int currentHealth;
    [SerializeField] private bool dead = false;
    [SerializeField] private float invincibilityDuration = 1.5f;
    [SerializeField] private bool isInvincible = false;

    public UnityEvent onPlayerDeath;

    private float verticalVelocity;
    private float baseSpeed;
    private float startZPosition;
    private float accumulatedDistanceOffset = 0f;

    [Header("Incremento de Velocidade")]
    [SerializeField] private float speedIncreaseAmount = 0.1f;
    [SerializeField] private float speedIncreaseInterval = 1f;
    [SerializeField] private float maxSpeed = 16f;
    private float nextSpeedIncreaseTime;

    [Header("Áudio de Passos (Pitch por Velocidade)")]
    [SerializeField] private float minFootstepPitch = 0.95f;
    [SerializeField] private float maxFootstepPitch = 1.25f;
    [SerializeField] private float speedBoostFootstepPitch = 1.35f;

    void Awake()
    {
        if (Instance == null)
            Instance = this;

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

        SetupSubcomponents();

        startZPosition = transform.position.z;
        baseSpeed = speed;
        nextSpeedIncreaseTime = Time.time + speedIncreaseInterval;
    }

    private void SetupSubcomponents()
    {
        bool useGlobalStats = GameSettings.Instance == null || !GameSettings.Instance.IsTwoPlayerMode;

        health = GetComponent<PlayerHealth>() ?? gameObject.AddComponent<PlayerHealth>();
        health.OnHealthChanged += HandleHealthChanged;
        health.OnDamaged += HandlePlayerDamaged;
        health.OnDied += HandlePlayerDied;
        health.Configure(maxHealth, invincibilityDuration, useGlobalStats);

        powerUps = GetComponent<PlayerPowerUps>() ?? gameObject.AddComponent<PlayerPowerUps>();
        powerUps.Configure(powerUpBonus, speedBoostBar, shieldBar);

        inputHandler = GetComponent<PlayerInputHandler>() ?? gameObject.AddComponent<PlayerInputHandler>();
        inputHandler.Configure(playerInput, inputAxisDeadzone);
        inputHandler.OnJumpPressed += BufferJump;
        inputHandler.OnSlidePressed += Slider;
        inputHandler.OnHorizontalPressed += HandleHorizontalMove;
    }

    /// <summary>
    /// Configura identidade, pista e modo de jogo do jogador (chamado pelo PlayerManager).
    /// </summary>
    public void Initialize(int playerIndex, float trackCenterX, bool isMultiplayer)
    {
        PlayerIndex = playerIndex;
        startZPosition = transform.position.z;

        if (laneController != null)
            laneController.SetCenterLaneX(trackCenterX);

        if (health != null)
            health.SetUseGlobalStats(!isMultiplayer);

        OnCoinsChanged?.Invoke(this, CoinsCollected);
        OnEnemiesDefeatedChanged?.Invoke(this, EnemiesDefeated);
    }

    public void StopPlayer()
    {
        allowMovement = false;
        DisableInput();
        if (animator != null) animator.SetFloat("Speed", 0f);
        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
    }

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
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            if (animator != null) animator.SetFloat("Speed", 0f);
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        }
    }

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
        if (!CheckMovementAllowed()) return;

        Vector3 cameraForward = cameraController.GetCameraForwardDirection();
        Vector3 forwardVelocity = cameraForward * CurrentSpeed;
        Vector3 horizontalVelocity = laneController.CalculateLaneMovement(transform.position);

        UpdateGravityAndJump();
        Vector3 verticalVelocityVector = Vector3.up * verticalVelocity;

        Vector3 moveDelta = (forwardVelocity + horizontalVelocity + verticalVelocityVector) * Time.deltaTime;
        characterController.Move(moveDelta);
    }

    private bool CheckMovementAllowed()
    {
        if (!allowMovement || IsDead)
        {
            if (animator != null) animator.SetFloat("Speed", 0f);
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
            return false;
        }

        if (animator != null) animator.SetFloat("Speed", 1f);
        UpdateFootstepAudio();
        return true;
    }

    private void UpdateFootstepAudio()
    {
        if (audioSource == null) return;

        float speedRatio = maxSpeed > speed ? Mathf.Clamp01((baseSpeed - speed) / (maxSpeed - speed)) : 0f;
        float targetPitch = Mathf.Lerp(minFootstepPitch, maxFootstepPitch, speedRatio);
        if (powerUps != null && powerUps.HasSpeedBoost)
            targetPitch = Mathf.Max(targetPitch, speedBoostFootstepPitch);

        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * 6f);
        if (!audioSource.isPlaying) audioSource.Play();
    }

    private void UpdateGravityAndJump()
    {
        if (characterController.isGrounded)
        {
            coyoteTimer = coyoteTimeDuration;
            if (verticalVelocity < 0f) verticalVelocity = -2f;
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
                ExecuteJump();
        }
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        inputHandler?.HandleMoveContext(context, !IsDead && allowMovement);
    }

    private void HandleHorizontalMove(int currX)
    {
        Vector3 cameraRight = cameraController.GetCameraRightDirection();
        float dotProduct = Vector3.Dot(cameraRight, Vector3.right);
        int direction = currX < 0
            ? (dotProduct > 0f ? -1 : 1)
            : (dotProduct > 0f ? 1 : -1);

        laneController.MoveLane(direction);
    }

    private void BufferJump()
    {
        jumpBufferTimer = jumpBufferDuration;
        if (characterController != null && (characterController.isGrounded || coyoteTimer > 0f))
            ExecuteJump();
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
        if (IsDead || !allowMovement) return;

        jumpBufferTimer = 0f;

        if (characterController != null && !characterController.isGrounded && verticalVelocity > -jumpForce * 1.4f)
            verticalVelocity = -jumpForce * 1.4f;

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

    // --- Delegação de Vida / Dano ---
    public void DamagePlayer()
    {
        health?.TakeDamage(getIsShield());
    }

    public void HealPlayer(int amount)
    {
        health?.Heal(amount);
    }

    private void HandleHealthChanged(int current, int max)
    {
        currentHealth = current;
        dead = health != null && health.IsDead;
        isInvincible = health != null && health.IsInvincible;
        OnHealthChanged?.Invoke(this, current, max);
    }

    private void HandlePlayerDamaged()
    {
        if (animator != null) animator.SetTrigger("Hit");
    }

    private void HandlePlayerDied()
    {
        dead = true;
        if (animator != null) animator.SetTrigger("Dead");
        DisableInput();
        cameraController?.ActivateDeathCamera();
        OnPlayerDied?.Invoke(this);
        if (onPlayerDeath != null) StartCoroutine(OnPlayerDeathCoroutine());
    }

    private IEnumerator OnPlayerDeathCoroutine()
    {
        yield return new WaitForSeconds(3f);
        onPlayerDeath?.Invoke();
    }

    // --- Delegação de Input ---
    public void DisableInput() => inputHandler?.DisableInput();
    public void EnableInput() => inputHandler?.EnableInput();

    public void ConfigureMultiplayerInput(InputActionAsset sourceAsset, string actionMapName, InputDevice optionalGamepad = null)
    {
        inputHandler?.ConfigureMultiplayerInput(sourceAsset, actionMapName, optionalGamepad, PlayerIndex, OnMove);
    }

    // --- Delegação de Power-Ups ---
    public void SetUIBars(BarManager speedBoost, BarManager shield)
    {
        powerUps?.SetUIBars(speedBoost, shield);
    }

    public void ApplySpeedBoost(float duration, float effectValue)
    {
        powerUps?.ApplySpeedBoost(duration, effectValue);
    }

    public void ApplyShield(float duration)
    {
        powerUps?.ApplyShield(duration);
    }

    public bool getIsShield() => powerUps != null && powerUps.IsShieldActive;
    public int GetCurrentHealth() => health != null ? health.CurrentHealth : currentHealth;
    public int GetMaxHealth() => health != null ? health.MaxHealth : maxHealth;

    private void UpdateSpeedIncrease()
    {
        if (IsDead || !allowMovement) return;

        if (Time.time >= nextSpeedIncreaseTime)
        {
            AdvanceSpeedStep();
            nextSpeedIncreaseTime = Time.time + speedIncreaseInterval;
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnHealthChanged -= HandleHealthChanged;
            health.OnDamaged -= HandlePlayerDamaged;
            health.OnDied -= HandlePlayerDied;
        }

        if (inputHandler != null)
        {
            inputHandler.OnJumpPressed -= BufferJump;
            inputHandler.OnSlidePressed -= Slider;
            inputHandler.OnHorizontalPressed -= HandleHorizontalMove;
        }

        if (Instance == this)
            Instance = null;
    }
}
