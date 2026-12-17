using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(LaneController))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(AudioSource))]
public class EnemyController : MonoBehaviour, IPoolable
{
    // [SerializeField] private GameObject player; // REMOVIDO - agora usa PlayerManager
    [SerializeField] private float speedEnemy = 3f;
    [SerializeField] private float detectionRange = 5f;
    [SerializeField] private float timeToDestroy = 5f;
    
    [Header("Configurações de Pulo")]
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float gravity = 18f;
    
    [Header("Configurações de Mudança de Faixa")]
    [SerializeField] private float minLaneChangeInterval = 2f;
    [SerializeField] private float maxLaneChangeInterval = 5f;

    [Header("Sons")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip deathSound;
    private AudioSource audioSource;

    [Header("Knockback Settings")]
    [SerializeField] private float knockbackForce = 10f; 
    [SerializeField] private float knockbackDrag = 2f;   
    
    [SerializeField] private UnityEvent onEnemyDeath;
    
    private Transform playerTransform;
    private Transform enemyTransform;
    private Animator enemyAnimator;    
    private float distanceToPlayer;
    private PlayerController playerController;
    private Collider enemyCollider;
    private bool hasNearbyPlayer = false;
    private LaneController laneController;
    private CharacterController characterController;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float nextLaneChangeTime;
    
    [Header("Detecção Antecipada de Obstáculos Altos")]
    [SerializeField] private float obstacleLookAheadDistance = 4.5f;
    private float nextObstacleScanTime;

    private bool isDead = false;
    private float initialSpeedEnemy;

    void Awake()
    {
        enemyTransform = transform;
        enemyAnimator = enemyTransform.GetComponent<Animator>();            
        enemyCollider = GetComponent<Collider>();
        laneController = GetComponent<LaneController>();
        characterController = GetComponent<CharacterController>();
        audioSource = GetComponent<AudioSource>();
        initialSpeedEnemy = speedEnemy;
        
        ScheduleNextLaneChange();
    }

    public void OnSpawnFromPool()
    {
        StopAllCoroutines();
        isDead = false;
        hasNearbyPlayer = false;
        speedEnemy = initialSpeedEnemy;
        verticalVelocity = 0f;
        horizontalVelocity = Vector3.zero;
        playerController = null;
        playerTransform = null;

        if (enemyCollider != null) enemyCollider.enabled = true;
        if (enemyAnimator != null)
        {
            enemyAnimator.Rebind();
            enemyAnimator.Update(0f);
            enemyAnimator.SetBool("Dead", false);
            enemyAnimator.SetFloat("Speed", 1f);
        }

        ScheduleNextLaneChange();
        FindTargetPlayer();
    }

    public void OnReturnToPool()
    {
        StopAllCoroutines();
    }

    private IEnumerator DespawnOrDestroyAfterDelay(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.IsPooled(gameObject))
            ObjectPoolManager.Instance.Despawn(gameObject);
        else
            Destroy(gameObject);
    }
    
    void Start()
    {
        // Tenta encontrar o player (pode não estar spawnado ainda)
        FindTargetPlayer();
    }
    
    private void FindTargetPlayer()
    {
        if (PlayerManager.Instance == null)
        {
            return; // PlayerManager ainda não existe, vai tentar no Update
        }
        
        // Pega o player mais próximo
        playerController = PlayerManager.Instance.GetClosestPlayer(transform.position);
        
        if (playerController != null)
        {
            playerTransform = playerController.transform;
            
            // Ignora colisão com o CharacterController do player
            CharacterController playerCharController = playerController.GetComponent<CharacterController>();
            if (playerCharController != null)
            {
                Physics.IgnoreCollision(characterController, playerCharController, true);
            }
        }
        // Não mostra warning aqui, vai tentar novamente no Update
    }

    void Update()
    {
        // Verifica se ainda tem referência ao player
        if (playerController == null || playerTransform == null)
        {
            FindTargetPlayer(); // Tenta encontrar novamente
            if (playerController == null) return; // Se ainda não tem, sai
        }
        
        if (isDead)
        {
            HandleDeadMovement();
            return;
        }

        // Durante a contagem regressiva (3, 2, 1), o zumbi já aparece na ponte mas aguarda em Idle até o "GO!"
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentState != GameFlowManager.GameState.Playing)
        {
            if (enemyAnimator != null)
                enemyAnimator.SetFloat("Speed", 0f);
            return;
        }

        if (!hasNearbyPlayer) CheckPlayerProximity();
        CheckObstacleAhead();
        CheckRandomLaneChange();
        MoveTowardsPlayer();
    }

    /// <summary>
    /// Detecta obstáculos altos ou muros à frente para o zumbi tentar desviar de faixa antecipadamente.
    /// </summary>
    private void CheckObstacleAhead()
    {
        if (Time.time < nextObstacleScanTime || laneController.IsChangingLane) return;
        nextObstacleScanTime = Time.time + 0.15f;

        // Testa na altura do tronco (1.1m para muros altos) e da cabeça (1.75m para vigas suspensas)
        if (HasHighObstacleAtHeight(1.1f) || HasHighObstacleAtHeight(1.75f))
        {
            PerformRandomLaneChange();
            ScheduleNextLaneChange();
        }
    }

    private bool HasHighObstacleAtHeight(float heightOffset)
    {
        Vector3 origin = enemyTransform.position + Vector3.up * heightOffset;
        if (Physics.Raycast(origin, Vector3.forward, out RaycastHit hit, obstacleLookAheadDistance, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.TryGetComponent(out ObstacleController obstacle)
                && (obstacle.Type == ObstacleType.HighSlideable || obstacle.Type == ObstacleType.FullLaneBlocker))
            {
                return true;
            }
        }
        return false;
    }

    private void CheckPlayerProximity()
    {
        distanceToPlayer = GetDistanceToPlayer();
        if (distanceToPlayer <= detectionRange)
        {
            hasNearbyPlayer = true;
            if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.IsPooled(gameObject))
                StartCoroutine(DespawnOrDestroyAfterDelay(timeToDestroy));
            else
                Destroy(gameObject, timeToDestroy);
        }
    }

    // Lógica separada para quando o inimigo está morto (Knockback + Gravidade)
    private void HandleDeadMovement()
    {
        UpdateGravityAndJump();
        Vector3 verticalMovement = Vector3.up * verticalVelocity;

        // Aplica um "drag" (atrito) para ele não deslizar para sempre
        horizontalVelocity = Vector3.Lerp(horizontalVelocity, Vector3.zero, Time.deltaTime * knockbackDrag);

        Vector3 totalMovement = horizontalVelocity + verticalMovement;
        characterController.Move(totalMovement * Time.deltaTime);
    }

    private void MoveTowardsPlayer()
    {
        Vector3 direction = Vector3.forward;
        Vector3 forwardMovement = direction * speedEnemy;
        
        // Calcula o movimento horizontal normal 
        horizontalVelocity = laneController.CalculateLaneMovement(enemyTransform.position);
        
        UpdateGravityAndJump();
        Vector3 verticalMovement = Vector3.up * verticalVelocity;
        
        Vector3 totalMovement = forwardMovement + horizontalVelocity + verticalMovement;
        characterController.Move(totalMovement * Time.deltaTime);
        
        enemyAnimator.SetFloat("Speed", 1f);
    }

    private float GetDistanceToPlayer()
    {
        return Vector3.Distance(enemyTransform.position, playerTransform.position);
    }

    void OnTriggerEnter(Collider other)
    {
        // Se já estiver morto, ignora colisões
        if (isDead) return;

        if (other.TryGetComponent(out PlayerController hitPlayer))
        {
            if (!hitPlayer.getIsShield())
            {
                TriggerEnemyAttack(hitPlayer);
            }
            else
            {
                Dead(hitPlayer);
            }
        }
        else if (other.TryGetComponent(out ObstacleController obstacle))
        {
            if (obstacle.Type == ObstacleType.LowJumpable)
            {
                Jump();
            }
            else
            {
                // Não desviou a tempo de uma viga alta ou muro: bate a cabeça e cai (sem pontuar abate)
                Dead(null);
            }
        }
        else if (other.CompareTag("Obstacle"))
        {
            Jump();
        }
    }

    private void TriggerEnemyAttack(PlayerController targetPlayer)
    {
        Debug.Log($"Enemy collided with Player {targetPlayer.PlayerIndex + 1}!");
        if (audioSource != null && attackSound != null) audioSource.PlayOneShot(attackSound);
        enemyAnimator.SetFloat("Speed", 0f);
        enemyAnimator.SetTrigger("Attack");
        targetPlayer.DamagePlayer();
        if (enemyCollider != null) enemyCollider.enabled = false;

        speedEnemy = 0f;
    }

    private void Dead(PlayerController killer = null)
    {
        if (isDead) return;

        isDead = true;
        killer?.AddEnemyDefeated(1);
        onEnemyDeath?.Invoke();
        Debug.Log("Enemy killed by shield!");

        speedEnemy = 0f;
        enemyAnimator.SetBool("Dead", true);
        if (audioSource != null && deathSound != null) audioSource.PlayOneShot(deathSound);

        if (enemyCollider != null) enemyCollider.enabled = false;

        ApplyKnockback();

        if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.IsPooled(gameObject))
            StartCoroutine(DespawnOrDestroyAfterDelay(2f));
        else
            Destroy(gameObject, 2f);
    }

    private void ApplyKnockback()
    {
        // Calcula a direção do knockback (para trás em relação ao inimigo)
        Vector3 knockbackDirection = -transform.forward; 
        
        verticalVelocity = jumpForce * 0.5f; // Pulo leve
        horizontalVelocity = knockbackDirection * knockbackForce; // Define a velocidade inicial do knockback
    }

    private void UpdateGravityAndJump()
    {
        if (characterController.isGrounded)
        {
            if (verticalVelocity < 0) verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
    }
    
    private void Jump()
    {
        if (characterController.isGrounded)
        {
            verticalVelocity = jumpForce;
        }
    }
    
    private void CheckRandomLaneChange()
    {
        if (Time.time >= nextLaneChangeTime && !laneController.IsChangingLane)
        {
            PerformRandomLaneChange();
            ScheduleNextLaneChange();
        }
    }
    
    private void PerformRandomLaneChange()
    {
        int currentLane = laneController.CurrentLane;
        int laneChangeDirection;
        
        if (currentLane == -1)
        {
            laneChangeDirection = 1;
        }
        else if (currentLane == 1)
        {
            laneChangeDirection = -1;
        }
        else
        {
            laneChangeDirection = Random.value < 0.5f ? -1 : 1;
        }
        
        laneController.MoveLane(laneChangeDirection);
    }
    
    private void ScheduleNextLaneChange()
    {
        float randomInterval = Random.Range(minLaneChangeInterval, maxLaneChangeInterval);
        nextLaneChangeTime = Time.time + randomInterval;
    }
}