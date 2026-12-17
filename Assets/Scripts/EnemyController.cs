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
    [SerializeField] private float minAudioPitch = 0.85f;
    [SerializeField] private float maxAudioPitch = 1.15f;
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
    [SerializeField] private float obstacleLookAheadDistance = 7.5f;
    [SerializeField] private float obstacleScanInterval = 0.06f;
    private float nextObstacleScanTime;
    private readonly RaycastHit[] obstacleHitBuffer = new RaycastHit[8];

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
    /// Detecta obstáculos altos ou muros à frente (atravessando moedas/coletáveis)
    /// e escolhe proativamente uma faixa livre para desviar.
    /// </summary>
    private void CheckObstacleAhead()
    {
        if (Time.time < nextObstacleScanTime) return;
        nextObstacleScanTime = Time.time + obstacleScanInterval;

        int currentLane = laneController.CurrentLane;
        if (!IsLaneBlockedByHighObstacle(currentLane, obstacleLookAheadDistance)) return;

        int safeLane = FindSafeLane(currentLane, obstacleLookAheadDistance);
        if (safeLane != currentLane)
        {
            laneController.TryMoveToLane(safeLane);
            ScheduleNextLaneChange();
        }
    }

    private bool IsLaneBlockedByHighObstacle(int lane, float lookAhead)
    {
        float laneX = laneController.GetLaneWorldX(lane);
        // Começa levemente atrás do centro do zumbi (-0.4m) para detectar obstáculos já muito próximos
        float startZ = enemyTransform.position.z - 0.4f;
        float scanDist = lookAhead + 0.4f;

        return HasHighObstacleAlongRay(new Vector3(laneX, enemyTransform.position.y + 1.0f, startZ), scanDist)
            || HasHighObstacleAlongRay(new Vector3(laneX, enemyTransform.position.y + 1.75f, startZ), scanDist);
    }

    private bool HasHighObstacleAlongRay(Vector3 origin, float distance)
    {
        int hitCount = Physics.RaycastNonAlloc(origin, Vector3.forward, obstacleHitBuffer, distance, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hitCount; i++)
        {
            Collider col = obstacleHitBuffer[i].collider;
            if (col == null || col == enemyCollider) continue;

            if (col.TryGetComponent(out ObstacleController obstacle)
                && (obstacle.Type == ObstacleType.HighSlideable || obstacle.Type == ObstacleType.FullLaneBlocker))
            {
                return true;
            }
        }
        return false;
    }

    private int FindSafeLane(int currentLane, float lookAhead)
    {
        // Ordem de preferência: faixas adjacentes primeiro (ordem aleatória se estiver no centro)
        int firstAdj = currentLane == -1 ? 0 : (currentLane == 1 ? 0 : (Random.value < 0.5f ? -1 : 1));
        int secondAdj = currentLane == 0 ? -firstAdj : (currentLane == -1 ? 1 : -1);

        if (!IsLaneBlockedByHighObstacle(firstAdj, lookAhead)) return firstAdj;
        if (!IsLaneBlockedByHighObstacle(secondAdj, lookAhead)) return secondAdj;

        return currentLane;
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
        if (audioSource != null && attackSound != null)
        {
            audioSource.pitch = Random.Range(minAudioPitch, maxAudioPitch);
            audioSource.PlayOneShot(attackSound);
        }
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
        Debug.Log(killer != null
            ? $"Enemy killed by Player {killer.PlayerIndex + 1} shield!"
            : "Enemy knocked out by high obstacle!");

        speedEnemy = 0f;
        enemyAnimator.SetBool("Dead", true);
        if (audioSource != null && deathSound != null)
        {
            audioSource.pitch = Random.Range(minAudioPitch, maxAudioPitch);
            audioSource.PlayOneShot(deathSound);
        }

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
        int safeLane = FindSafeLane(currentLane, obstacleLookAheadDistance);

        // Só troca de faixa aleatoriamente se houver uma faixa segura (evita entrar de propósito em um muro)
        if (safeLane != currentLane)
        {
            laneController.TryMoveToLane(safeLane);
        }
    }
    
    private void ScheduleNextLaneChange()
    {
        float randomInterval = Random.Range(minLaneChangeInterval, maxLaneChangeInterval);
        nextLaneChangeTime = Time.time + randomInterval;
    }
}