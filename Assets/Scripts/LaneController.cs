using UnityEngine;

public class LaneController : MonoBehaviour
{
    [Header("Configurações de Faixa")]
    [SerializeField] private float laneWidth = 1.5f;
    [SerializeField] private float laneChangeSpeed = 10f;
    [SerializeField] private float [] lanePositionsX = new float[] { -8.1f, -6.6f, -5.1f }; // Posições X para faixas esquerda, centro e direita
    
    [SerializeField] private int currentLane; // -1: Esquerda, 0: Centro, 1: Direita
    [SerializeField] private float defaultCenterLaneX = -6.6f; // Posição X central padrão (Pista 1)
    private float centerLaneX; // A posição X central efetiva desta pista
    private bool centerLaneInitialized = false;
    private bool isChangingLane = false;
    private Vector3 horizontalVelocity;

    void Awake()
    {
        if (!centerLaneInitialized)
        {
            centerLaneX = defaultCenterLaneX;
            centerLaneInitialized = true;
        }
        CurrentLaneOnSpawn();
    }

    /// <summary>
    /// Define a posição X central da pista (útil para pistas paralelas em multiplayer).
    /// </summary>
    public void SetCenterLaneX(float newCenterX)
    {
        centerLaneX = newCenterX;
        centerLaneInitialized = true;
        isChangingLane = false;
        CurrentLaneOnSpawn();
    }

    public float CenterLaneX => centerLaneX;

    /// <summary>
    /// Calcula a velocidade horizontal necessária para alinhar o objeto à faixa atual.
    /// Deve ser chamado no Update do controlador principal.
    /// </summary>
    public Vector3 CalculateLaneMovement(Vector3 currentPosition)
    {
        if (!isChangingLane) return Vector3.zero;

        // Calcula a posição alvo no eixo X
        float targetX = centerLaneX + (currentLane * laneWidth);
        float deltaX = targetX - currentPosition.x;
        float distance = Mathf.Abs(deltaX);

        // Condição de parada precisa no centro da faixa
        if (distance <= 0.02f)
        {
            horizontalVelocity = Vector3.zero;
            isChangingLane = false;
            return Vector3.zero;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return Vector3.zero;

        // Velocidade lateral constante (evita desaceleração lenta no fim da troca de faixa)
        float maxStep = laneChangeSpeed * dt;
        float moveX = distance <= maxStep
            ? deltaX / dt
            : Mathf.Sign(deltaX) * laneChangeSpeed;

        horizontalVelocity = Vector3.right * moveX;
        return horizontalVelocity;
    }

    /// <summary>
    /// Tenta mudar a faixa atual baseado em um incremento (-1 para esquerda, +1 para direita).
    /// </summary>
    public void MoveLane(int direction)
    {
        int newLane = currentLane + direction;
        newLane = Mathf.Clamp(newLane, -1, 1);

        if (newLane != currentLane)
        {
            currentLane = newLane;
            isChangingLane = true;
        }
    }

    /// <summary>
    /// Move diretamente para a faixa informada (-1, 0 ou 1). Retorna true se houve mudança.
    /// </summary>
    public bool TryMoveToLane(int targetLane)
    {
        int clamped = Mathf.Clamp(targetLane, -1, 1);
        if (clamped == currentLane) return false;
        currentLane = clamped;
        isChangingLane = true;
        return true;
    }

    /// <summary>
    /// Retorna a coordenada X mundial de uma faixa específica (-1, 0 ou 1).
    /// </summary>
    public float GetLaneWorldX(int lane)
    {
        return centerLaneX + (Mathf.Clamp(lane, -1, 1) * laneWidth);
    }

    public void CurrentLaneOnSpawn()
    {
        int estimatedLane = Mathf.RoundToInt((transform.position.x - centerLaneX) / laneWidth);
        currentLane = Mathf.Clamp(estimatedLane, -1, 1);
    }

    // Getters úteis para animações ou lógica externa
    public bool IsChangingLane => isChangingLane;
    public int CurrentLane => currentLane;
}