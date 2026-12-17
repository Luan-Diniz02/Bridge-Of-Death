using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia uma fila circular de segmentos modulares da ponte (BridgeChunk) ao longo do eixo -Z,
/// mantendo a ponte visualmente infinita e acompanhando água e chuva com os jogadores.
/// </summary>
public class InfiniteBridgeManager : MonoBehaviour
{
    public static InfiniteBridgeManager Instance { get; private set; }

    [Header("Configuração dos Chunks da Ponte")]
    [SerializeField] private GameObject bridgeChunkPrefab;
    [SerializeField] private Transform chunksParent;
    [SerializeField] private float chunkLength = 60f;
    [SerializeField] private int activeChunkCount = 6;
    [SerializeField] private Vector3 initialChunkOrigin = new Vector3(0f, 0f, 240f);
    [SerializeField] private float recycleBehindDistance = 35f;

    [Header("Elementos Contínuos que Acompanham os Jogadores")]
    [SerializeField] private Transform waterTransform;
    [SerializeField] private Transform rainTransform;

    private readonly Queue<Transform> activeChunks = new Queue<Transform>();
    private float nextSpawnZ;
    private bool isRunning = false;
    private float waterInitialZOffset;
    private float rainInitialZOffset;
    private bool offsetsRecorded = false;

    public float ChunkLength => chunkLength;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (chunksParent == null)
            chunksParent = transform;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!isRunning || activeChunks.Count == 0 || PlayerManager.Instance == null)
            return;

        if (!TryGetPlayerZBounds(out float frontMostZ, out float backMostZ))
            return;

        // Jogadores correm em -Z: um chunk fica para trás quando sua borda traseira (chunk.z - chunkLength)
        // ainda está atrás (maior Z) de backMostZ + recycleBehindDistance.
        int safety = activeChunks.Count;
        while (safety-- > 0 && activeChunks.Count > 0)
        {
            Transform oldest = activeChunks.Peek();
            if (oldest == null)
            {
                activeChunks.Dequeue();
                continue;
            }

            float chunkFarEdgeZ = oldest.position.z - chunkLength;
            if (chunkFarEdgeZ > backMostZ + recycleBehindDistance)
            {
                activeChunks.Dequeue();
                Vector3 pos = oldest.position;
                pos.z = nextSpawnZ;
                oldest.position = pos;
                nextSpawnZ -= chunkLength;
                activeChunks.Enqueue(oldest);
            }
            else
            {
                break;
            }
        }

        // Mantém água e chuva centradas no eixo Z médio dos jogadores ativos
        float midZ = (frontMostZ + backMostZ) * 0.5f;
        UpdateFollowerZ(waterTransform, midZ + waterInitialZOffset);
        UpdateFollowerZ(rainTransform, midZ + rainInitialZOffset);
    }

    /// <summary>
    /// Inicializa ou reposiciona toda a fila de chunks na posição inicial da ponte.
    /// </summary>
    public void ResetBridge()
    {
        if (bridgeChunkPrefab == null)
        {
            Debug.LogWarning("InfiniteBridgeManager: bridgeChunkPrefab não atribuído no Inspector.");
            return;
        }

        if (!offsetsRecorded)
        {
            float refZ = initialChunkOrigin.z - chunkLength * 0.5f;
            if (waterTransform != null) waterInitialZOffset = waterTransform.position.z - refZ;
            if (rainTransform != null) rainInitialZOffset = rainTransform.position.z - refZ;
            offsetsRecorded = true;
        }

        // Cria os chunks na primeira vez
        while (activeChunks.Count < activeChunkCount)
        {
            GameObject chunkObj = Instantiate(bridgeChunkPrefab, chunksParent);
            chunkObj.name = $"BridgeChunk_{activeChunks.Count + 1}";
            activeChunks.Enqueue(chunkObj.transform);
        }

        // Reposiciona todos em sequência ao longo de -Z
        nextSpawnZ = initialChunkOrigin.z;
        int count = activeChunks.Count;
        for (int i = 0; i < count; i++)
        {
            Transform chunk = activeChunks.Dequeue();
            chunk.position = new Vector3(initialChunkOrigin.x, initialChunkOrigin.y, nextSpawnZ);
            nextSpawnZ -= chunkLength;
            activeChunks.Enqueue(chunk);
        }
    }

    public void SetRunning(bool running)
    {
        isRunning = running;
    }

    /// <summary>
    /// Desloca todos os chunks, água e chuva (chamado pelo FloatingOriginManager).
    /// </summary>
    public void ApplyOriginShift(Vector3 shift)
    {
        foreach (Transform chunk in activeChunks)
        {
            if (chunk != null)
                chunk.position += shift;
        }

        nextSpawnZ += shift.z;

        if (waterTransform != null) waterTransform.position += shift;
        if (rainTransform != null) rainTransform.position += shift;
    }

    private bool TryGetPlayerZBounds(out float frontMostZ, out float backMostZ)
    {
        frontMostZ = float.MaxValue;
        backMostZ = float.MinValue;
        bool foundAny = false;

        List<PlayerController> players = PlayerManager.Instance.GetAllPlayers();
        for (int i = 0; i < players.Count; i++)
        {
            PlayerController p = players[i];
            if (p == null || p.IsDead) continue;

            float z = p.transform.position.z;
            if (z < frontMostZ) frontMostZ = z;
            if (z > backMostZ) backMostZ = z;
            foundAny = true;
        }

        return foundAny;
    }

    private void UpdateFollowerZ(Transform target, float targetZ)
    {
        if (target == null) return;
        Vector3 pos = target.position;
        pos.z = targetZ;
        target.position = pos;
    }
}
