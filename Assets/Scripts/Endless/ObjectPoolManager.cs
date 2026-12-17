using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerenciador genérico de Object Pooling para obstáculos, coletáveis e inimigos no modo Infinite Runner.
/// Evita Instantiate/Destroy contínuo e oferece suporte a deslocamento de Floating Origin.
/// </summary>
[DefaultExecutionOrder(-105)]
public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance { get; private set; }

    [SerializeField] private Transform poolContainer;

    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    private readonly Dictionary<GameObject, GameObject> instanceToPrefab = new Dictionary<GameObject, GameObject>();
    private readonly Dictionary<GameObject, IPoolable[]> cachedPoolables = new Dictionary<GameObject, IPoolable[]>();
    private readonly Dictionary<GameObject, CharacterController> cachedCharControllers = new Dictionary<GameObject, CharacterController>();
    private readonly HashSet<GameObject> activeInstances = new HashSet<GameObject>();
    private readonly List<GameObject> despawnBuffer = new List<GameObject>();

    public int ActiveCount => activeInstances.Count;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (poolContainer == null)
        {
            GameObject container = new GameObject("PooledObjects");
            container.transform.SetParent(transform, false);
            poolContainer = container.transform;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool IsPooled(GameObject instance)
    {
        return instance != null && instanceToPrefab.ContainsKey(instance);
    }

    /// <summary>
    /// Pré-aquece o pool de um prefab até atingir pelo menos targetCount instâncias disponíveis,
    /// evitando picos de Instantiate() durante os primeiros segundos da corrida.
    /// </summary>
    public void EnsurePrewarmed(GameObject prefab, int targetCount)
    {
        if (prefab == null || targetCount <= 0) return;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>(targetCount);
            pools[prefab] = queue;
        }

        while (queue.Count < targetCount)
        {
            GameObject instance = CreatePooledInstance(prefab, Vector3.zero, prefab.transform.rotation);
            instance.SetActive(false);
            queue.Enqueue(instance);
        }
    }

    private GameObject CreatePooledInstance(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        GameObject instance = Instantiate(prefab, position, rotation, poolContainer);
        instanceToPrefab[instance] = prefab;
        cachedPoolables[instance] = instance.GetComponents<IPoolable>();
        if (instance.TryGetComponent(out CharacterController cc))
            cachedCharControllers[instance] = cc;
        return instance;
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }

        GameObject instance = null;
        while (queue.Count > 0 && instance == null)
        {
            instance = queue.Dequeue();
        }

        if (instance == null)
        {
            instance = CreatePooledInstance(prefab, position, rotation);
        }
        else
        {
            if (cachedCharControllers.TryGetValue(instance, out CharacterController cc) && cc != null)
            {
                bool wasEnabled = cc.enabled;
                cc.enabled = false;
                instance.transform.SetPositionAndRotation(position, rotation);
                cc.enabled = wasEnabled;
            }
            else
            {
                instance.transform.SetPositionAndRotation(position, rotation);
            }
        }

        instance.SetActive(true);
        activeInstances.Add(instance);

        if (cachedPoolables.TryGetValue(instance, out IPoolable[] poolables))
        {
            for (int i = 0; i < poolables.Length; i++)
                poolables[i].OnSpawnFromPool();
        }

        return instance;
    }

    public void Despawn(GameObject instance)
    {
        if (instance == null) return;

        if (!instanceToPrefab.TryGetValue(instance, out GameObject prefab))
        {
            Destroy(instance);
            return;
        }

        if (!activeInstances.Remove(instance))
            return;

        if (cachedPoolables.TryGetValue(instance, out IPoolable[] poolables))
        {
            for (int i = 0; i < poolables.Length; i++)
                poolables[i].OnReturnToPool();
        }

        instance.SetActive(false);

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }
        queue.Enqueue(instance);
    }

    public void DespawnAllActive()
    {
        if (activeInstances.Count == 0) return;

        despawnBuffer.Clear();
        foreach (GameObject obj in activeInstances)
            despawnBuffer.Add(obj);

        for (int i = 0; i < despawnBuffer.Count; i++)
        {
            if (despawnBuffer[i] != null)
                Despawn(despawnBuffer[i]);
        }
        despawnBuffer.Clear();
        activeInstances.Clear();
    }

    /// <summary>
    /// Desloca todos os objetos ativos do pool (chamado pelo FloatingOriginManager).
    /// </summary>
    public void ShiftAllActive(Vector3 offset)
    {
        foreach (GameObject obj in activeInstances)
        {
            if (obj == null) continue;

            if (cachedCharControllers.TryGetValue(obj, out CharacterController cc) && cc != null)
            {
                bool wasEnabled = cc.enabled;
                cc.enabled = false;
                obj.transform.position += offset;
                cc.enabled = wasEnabled;
            }
            else
            {
                obj.transform.position += offset;
            }
        }
    }
}
