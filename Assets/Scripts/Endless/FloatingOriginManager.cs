using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rebaseia silenciosamente o mundo no eixo Z quando o jogador líder ultrapassa o limite configurado,
/// prevenindo jitter de ponto flutuante em corridas infinitas longas.
/// </summary>
public class FloatingOriginManager : MonoBehaviour
{
    public static FloatingOriginManager Instance { get; private set; }

    [SerializeField] private float originResetThreshold = 1000f;
    [SerializeField] private bool enabledInPlay = true;

    private PatternSpawnManager[] cachedSpawners;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        if (!enabledInPlay || PlayerManager.Instance == null)
            return;

        if (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentState != GameFlowManager.GameState.Playing)
            return;

        List<PlayerController> players = PlayerManager.Instance.GetAllPlayers();
        if (players.Count == 0) return;

        float leadZ = float.MaxValue;
        bool hasAlive = false;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerController p = players[i];
            if (p == null || p.IsDead) continue;
            if (p.transform.position.z < leadZ)
                leadZ = p.transform.position.z;
            hasAlive = true;
        }

        if (!hasAlive || Mathf.Abs(leadZ) < originResetThreshold)
            return;

        PerformOriginShift(new Vector3(0f, 0f, -leadZ), players);
    }

    private void PerformOriginShift(Vector3 shift, List<PlayerController> players)
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i] != null)
                players[i].ApplyOriginShift(shift);
        }

        if (CameraManager.Instance != null)
            CameraManager.Instance.NotifyOriginShift(shift);

        if (InfiniteBridgeManager.Instance != null)
            InfiniteBridgeManager.Instance.ApplyOriginShift(shift);

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ShiftAllActive(shift);

        if (cachedSpawners == null || cachedSpawners.Length == 0)
            cachedSpawners = FindObjectsByType<PatternSpawnManager>(FindObjectsSortMode.None);

        for (int i = 0; i < cachedSpawners.Length; i++)
        {
            if (cachedSpawners[i] != null)
                cachedSpawners[i].ApplyOriginShift(shift);
        }
    }
}
