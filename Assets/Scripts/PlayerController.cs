using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Fachada e orquestrador do jogador.
/// Mantém os atributos configuráveis por personagem nos prefabs e delega responsabilidades
/// para PlayerMovement, PlayerHealth, PlayerPowerUps e PlayerInputHandler.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(CameraController))]
[RequireComponent(typeof(LaneController))]
[RequireComponent(typeof(AudioSource))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    public int PlayerIndex { get; private set; } = 0;
    public bool IsDead => health != null ? health.IsDead : dead;
    public int CoinsCollected { get; private set; } = 0;
    public int EnemiesDefeated { get; private set; } = 0;
    public float DistanceTravelled => movement != null ? movement.DistanceTravelled : 0f;
    public float CurrentSpeed => (movement != null ? movement.BaseSpeed : speed) * (powerUps != null ? powerUps.SpeedMultiplier : 1f);
    public float MaxSpeed => maxSpeed;
    public bool IsSliding => movement != null && movement.IsSliding;

    public PlayerMovement Movement => movement;
    public PlayerHealth Health => health;
    public PlayerPowerUps PowerUps => powerUps;
    public PlayerInputHandler InputHandler => inputHandler;

    public event Action<PlayerController, int, int> OnHealthChanged;
    public event Action<PlayerController> OnPlayerDied;
    public event Action<PlayerController, int> OnCoinsChanged;
    public event Action<PlayerController, int> OnEnemiesDefeatedChanged;

    private Animator animator;
    private CameraController cameraController;
    private LaneController laneController;

    private PlayerMovement movement;
    private PlayerHealth health;
    private PlayerPowerUps powerUps;
    private PlayerInputHandler inputHandler;
    private bool subcomponentsInitialized = false;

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

    [Header("Responsividade de Input")]
    [SerializeField] private float jumpBufferDuration = 0.15f;
    [SerializeField] private float coyoteTimeDuration = 0.08f;
    [SerializeField] private float inputAxisDeadzone = 0.5f;

    [Header("Configurações de vida")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int currentHealth;
    [SerializeField] private bool dead = false;
    [SerializeField] private float invincibilityDuration = 1.5f;
    [SerializeField] private bool isInvincible = false;

    public UnityEvent onPlayerDeath;

    [Header("Incremento de Velocidade")]
    [SerializeField] private float speedIncreaseAmount = 0.1f;
    [SerializeField] private float speedIncreaseInterval = 1f;
    [SerializeField] private float maxSpeed = 16f;

    [Header("Áudio de Passos (Pitch por Velocidade)")]
    [SerializeField] private float minFootstepPitch = 0.95f;
    [SerializeField] private float maxFootstepPitch = 1.25f;
    [SerializeField] private float speedBoostFootstepPitch = 1.35f;

    void Awake()
    {
        if (Instance == null)
            Instance = this;

        EnsureSubcomponents();
    }

    private void EnsureSubcomponents()
    {
        if (subcomponentsInitialized) return;
        subcomponentsInitialized = true;

        animator = GetComponent<Animator>();
        cameraController = GetComponent<CameraController>();
        laneController = GetComponent<LaneController>();

        bool useGlobalStats = GameSettings.Instance == null || !GameSettings.Instance.IsTwoPlayerMode;

        movement = GetComponent<PlayerMovement>() ?? gameObject.AddComponent<PlayerMovement>();
        movement.Configure(
            new PlayerMovement.Config
            {
                speed = speed,
                jumpForce = jumpForce,
                gravity = gravity,
                allowMovement = allowMovement,
                slideDuration = slideDuration,
                slideHeightMultiplier = slideHeightMultiplier,
                jumpBufferDuration = jumpBufferDuration,
                coyoteTimeDuration = coyoteTimeDuration,
                speedIncreaseAmount = speedIncreaseAmount,
                speedIncreaseInterval = speedIncreaseInterval,
                maxSpeed = maxSpeed,
                minFootstepPitch = minFootstepPitch,
                maxFootstepPitch = maxFootstepPitch,
                speedBoostFootstepPitch = speedBoostFootstepPitch
            },
            GetComponent<CharacterController>(),
            animator,
            cameraController,
            laneController,
            GetComponent<AudioSource>());

        health = GetComponent<PlayerHealth>() ?? gameObject.AddComponent<PlayerHealth>();
        health.OnHealthChanged += HandleHealthChanged;
        health.OnDamaged += HandlePlayerDamaged;
        health.OnDied += HandlePlayerDied;
        health.Configure(maxHealth, invincibilityDuration, useGlobalStats);

        powerUps = GetComponent<PlayerPowerUps>() ?? gameObject.AddComponent<PlayerPowerUps>();
        powerUps.Configure(powerUpBonus, speedBoostBar, shieldBar);

        inputHandler = GetComponent<PlayerInputHandler>() ?? gameObject.AddComponent<PlayerInputHandler>();
        inputHandler.Configure(GetComponent<PlayerInput>(), inputAxisDeadzone);
        inputHandler.OnJumpPressed += HandleJumpInput;
        inputHandler.OnSlidePressed += HandleSlideInput;
        inputHandler.OnHorizontalPressed += HandleHorizontalInput;
    }

    void Update()
    {
        movement?.TickMovement(
            IsDead,
            powerUps != null ? powerUps.SpeedMultiplier : 1f,
            powerUps != null && powerUps.HasSpeedBoost);
    }

    public void Initialize(int playerIndex, float trackCenterX, bool isMultiplayer)
    {
        EnsureSubcomponents();
        PlayerIndex = playerIndex;
        movement?.ResetStartPosition();
        laneController?.SetCenterLaneX(trackCenterX);
        health?.SetUseGlobalStats(!isMultiplayer);

        OnCoinsChanged?.Invoke(this, CoinsCollected);
        OnEnemiesDefeatedChanged?.Invoke(this, EnemiesDefeated);
    }

    public void StopPlayer()
    {
        allowMovement = false;
        movement?.StopMovement();
        DisableInput();
    }

    public void SetMovementAllowed(bool allowed)
    {
        allowMovement = allowed;
        movement?.SetMovementAllowed(allowed);
        if (allowed) EnableInput();
        else DisableInput();
    }

    public void ApplyOriginShift(Vector3 shift) => movement?.ApplyOriginShift(shift);
    public void AdvanceSpeedStep() => movement?.AdvanceSpeedStep();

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

    // --- Input ---
    public void OnMove(InputAction.CallbackContext context) => inputHandler?.HandleMoveContext(context, !IsDead && allowMovement);
    public void DisableInput() => inputHandler?.DisableInput();
    public void EnableInput() => inputHandler?.EnableInput();
    public void ConfigureMultiplayerInput(InputActionAsset sourceAsset, string actionMapName, InputDevice optionalGamepad = null)
        => inputHandler?.ConfigureMultiplayerInput(sourceAsset, actionMapName, optionalGamepad, PlayerIndex, OnMove);

    private void HandleJumpInput() => movement?.RequestJump();
    private void HandleSlideInput() => movement?.RequestSlide(IsDead);
    private void HandleHorizontalInput(int currX) => movement?.RequestHorizontalMove(currX);

    // --- Vida / Dano ---
    public void DamagePlayer() => health?.TakeDamage(getIsShield());
    public void HealPlayer(int amount) => health?.Heal(amount);
    public int GetCurrentHealth() => health != null ? health.CurrentHealth : currentHealth;
    public int GetMaxHealth() => health != null ? health.MaxHealth : maxHealth;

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

    // --- Power-Ups ---
    public void SetUIBars(BarManager speedBoost, BarManager shield) => powerUps?.SetUIBars(speedBoost, shield);
    public void ApplySpeedBoost(float duration, float effectValue) => powerUps?.ApplySpeedBoost(duration, effectValue);
    public void ApplyShield(float duration) => powerUps?.ApplyShield(duration);
    public bool getIsShield() => powerUps != null && powerUps.IsShieldActive;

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
            inputHandler.OnJumpPressed -= HandleJumpInput;
            inputHandler.OnSlidePressed -= HandleSlideInput;
            inputHandler.OnHorizontalPressed -= HandleHorizontalInput;
        }

        if (Instance == this)
            Instance = null;
    }
}
