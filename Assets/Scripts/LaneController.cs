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
    
    // Verifica a distância absoluta
    float distance = Mathf.Abs(currentPosition.x - targetX);

    // Condição de parada 
    if (distance < 0.1f)
    {
        horizontalVelocity = Vector3.zero;
        isChangingLane = false;
  
        return Vector3.zero; 
    }

    // Calcula a velocidade necessária para mover em direção à faixa
    float moveX = (targetX - currentPosition.x) * laneChangeSpeed;
    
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

    public void CurrentLaneOnSpawn()
    {
        int estimatedLane = Mathf.RoundToInt((transform.position.x - centerLaneX) / laneWidth);
        currentLane = Mathf.Clamp(estimatedLane, -1, 1);
    }

    // Getters úteis para animações ou lógica externa
    public bool IsChangingLane => isChangingLane;
    public int CurrentLane => currentLane;
}