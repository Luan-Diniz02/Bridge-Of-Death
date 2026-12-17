using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia uma fila circular de segmentos modulares da ponte (BridgeChunk normal + BridgeChunk com ArcoPonte)
/// ao longo do eixo -Z, com Object Pooling próprio e acompanhamento de água e chuva.
/// </summary>
public class InfiniteBridgeManager : MonoBehaviour
{
    public static InfiniteBridgeManager Instance { get; private set; }

    private struct ActiveChunkEntry
    {
        public Transform transform;
        public bool isArch;
    }

    [Header("Configuração dos Chunks da Ponte")]
    [SerializeField] private GameObject bridgeChunkPrefab;
    [SerializeField] private GameObject archBridgeChunkPrefab;
    [SerializeField] private int normalChunksPerArch = 3;
    [SerializeField] private Transform chunksParent;
    [SerializeField] private float chunkLength = 60f;
    [SerializeField] private int activeChunkCount = 5;
    [SerializeField] private Vector3 initialChunkOrigin = new Vector3(0f, 0f, 240f);
    [SerializeField] private float recycleBehindDistance = 35f;

    [Header("Elementos Contínuos que Acompanham os Jogadores")]
    [SerializeField] private Transform waterTransform;
    [SerializeField] private Transform rainTransform;

    private readonly Queue<ActiveChunkEntry> activeChunks = new Queue<ActiveChunkEntry>();
    private readonly Queue<Transform> normalPool = new Queue<Transform>();
    private readonly Queue<Transform> archPool = new Queue<Transform>();
    private readonly List<Light> cachedChunkLights = new List<Light>();
    private readonly List<float> cachedChunkLightBaseIntensities = new List<float>();
    private float currentStreetlampFactor = 1f;

    private float nextSpawnZ;
    private int normalSpawnedSinceArch = 0;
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

        int safety = activeChunks.Count;
        while (safety-- > 0 && activeChunks.Count > 0)
        {
            ActiveChunkEntry oldest = activeChunks.Peek();
            if (oldest.transform == null)
            {
                activeChunks.Dequeue();
                continue;
            }

            float chunkFarEdgeZ = oldest.transform.position.z - chunkLength;
            if (chunkFarEdgeZ > backMostZ + recycleBehindDistance)
            {
                activeChunks.Dequeue();
                ReturnChunkToPool(oldest);
                SpawnNextChunkInLine();
            }
            else
            {
                break;
            }
        }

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

        // Devolve todos os ativos aos pools
        while (activeChunks.Count > 0)
        {
            ReturnChunkToPool(activeChunks.Dequeue());
        }

        // Pré-aquece os pools para evitar Instantiate durante a corrida
        PrewarmPool(normalPool, bridgeChunkPrefab, activeChunkCount, "BridgeChunk");
        if (archBridgeChunkPrefab != null)
        {
            int neededArches = Mathf.Max(2, (activeChunkCount / Mathf.Max(1, normalChunksPerArch)) + 1);
            PrewarmPool(archPool, archBridgeChunkPrefab, neededArches, "BridgeChunk_Arch");
        }

        nextSpawnZ = initialChunkOrigin.z;
        normalSpawnedSinceArch = 0;

        for (int i = 0; i < activeChunkCount; i++)
        {
            SpawnNextChunkInLine();
        }
    }

    private void PrewarmPool(Queue<Transform> pool, GameObject prefab, int targetCount, string baseName)
    {
        while (pool.Count < targetCount)
        {
            GameObject obj = Instantiate(prefab, chunksParent);
            obj.name = $"{baseName}_{pool.Count + 1}";
            RegisterChunkLights(obj);
            obj.SetActive(false);
            pool.Enqueue(obj.transform);
        }
    }

    private void RegisterChunkLights(GameObject chunkObj)
    {
        Light[] lights = chunkObj.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || !l.enabled) continue;
            cachedChunkLights.Add(l);
            cachedChunkLightBaseIntensities.Add(l.intensity);
            ApplyLampFactorToLight(l, l.intensity, currentStreetlampFactor);
        }
    }

    /// <summary>
    /// Controla a intensidade das luzes dos postes em todos os chunks (0 = desligado de dia, 1 = noite/tempestade).
    /// </summary>
    public void SetStreetlampsFactor(float factor)
    {
        currentStreetlampFactor = Mathf.Clamp01(factor);
        for (int i = 0; i < cachedChunkLights.Count; i++)
        {
            Light l = cachedChunkLights[i];
            if (l == null) continue;
            ApplyLampFactorToLight(l, cachedChunkLightBaseIntensities[i], currentStreetlampFactor);
        }
    }

    private static void ApplyLampFactorToLight(Light l, float baseIntensity, float factor)
    {
        bool shouldBeOn = factor > 0.01f;
        l.enabled = shouldBeOn;
        if (shouldBeOn)
            l.intensity = baseIntensity * factor;
    }

    private void SpawnNextChunkInLine()
    {
        bool shouldSpawnArch = archBridgeChunkPrefab != null
            && normalChunksPerArch > 0
            && normalSpawnedSinceArch >= normalChunksPerArch;

        Transform chunk;
        if (shouldSpawnArch)
        {
            chunk = archPool.Count > 0
                ? archPool.Dequeue()
                : Instantiate(archBridgeChunkPrefab, chunksParent).transform;
            normalSpawnedSinceArch = 0;
        }
        else
        {
            chunk = normalPool.Count > 0
                ? normalPool.Dequeue()
                : Instantiate(bridgeChunkPrefab, chunksParent).transform;
            normalSpawnedSinceArch++;
        }

        chunk.position = new Vector3(initialChunkOrigin.x, initialChunkOrigin.y, nextSpawnZ);
        chunk.gameObject.SetActive(true);
        nextSpawnZ -= chunkLength;

        activeChunks.Enqueue(new ActiveChunkEntry { transform = chunk, isArch = shouldSpawnArch });
    }

    private void ReturnChunkToPool(ActiveChunkEntry entry)
    {
        if (entry.transform == null) return;
        entry.transform.gameObject.SetActive(false);

        if (entry.isArch)
            archPool.Enqueue(entry.transform);
        else
            normalPool.Enqueue(entry.transform);
    }

    public void SetRunning(bool running)
    {
        isRunning = running;
    }

    /// <summary>
    /// Desloca todos os chunks ativos, água e chuva (chamado pelo FloatingOriginManager).
    /// </summary>
    public void ApplyOriginShift(Vector3 shift)
    {
        foreach (ActiveChunkEntry entry in activeChunks)
        {
            if (entry.transform != null)
                entry.transform.position += shift;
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
