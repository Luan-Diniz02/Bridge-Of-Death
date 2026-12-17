using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawner procedural baseado em padrões de ondas (ObstaclePatternData) com Object Pooling.
/// Deve haver uma instância por pista (Pista 1 e Pista 2), operando de forma aleatória e independente.
/// </summary>
public class PatternSpawnManager : MonoBehaviour
{
    [Header("Configuração da Pista")]
    [SerializeField] private int playerIndex = 0;
    [SerializeField] private float trackCenterX = -6.6f;
    [SerializeField] private float laneWidth = 1.5f;
    [SerializeField] private float groundY = 17.75f;
    [SerializeField] private float collectibleYOffset = 0.8f;

    [Header("Horizonte de Spawn (em -Z)")]
    [SerializeField] private float firstWaveAheadDistance = 20f;
    [SerializeField] private float spawnAheadDistance = 100f;
    [SerializeField] private float despawnBehindDistance = 25f;
    [SerializeField] private float minGapBetweenWaves = 5f;
    [SerializeField] private float maxExtraSpeedGap = 6f;

    [Header("Prefabs de Obstáculos")]
    [SerializeField] private GameObject barricadePrefab;
    [SerializeField] private GameObject lowConcreteBarrierPrefab;
    [SerializeField] private GameObject highBarrierPrefab;
    [SerializeField] private GameObject fullBlockerPrefab;

    [Header("Prefabs de Coletáveis e Inimigos")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private GameObject zombiePrefab;
    [SerializeField] private GameObject shieldPrefab;
    [SerializeField] private GameObject speedBoostPrefab;
    [SerializeField] private GameObject healPrefab;

    [Header("Padrões de Ondas (opcional: usa padrões embutidos se vazio)")]
    [SerializeField] private ObstaclePatternData[] patterns;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();
    private ObstaclePatternData[] activePatterns;
    private ObstaclePatternData lastChosenPattern;
    private int wavesSinceLastZombie = 0;
    private int wavesSinceLastPowerUp = 0;
    private PlayerController targetPlayer;
    private float nextWaveZ;
    private bool isSpawning = false;

    private void Awake()
    {
        EnsurePatterns();
    }

    private void Start()
    {
        // Pré-aquece os pools uma única vez (P1) durante o menu para eliminar engasgos no primeiro spawn
        if (playerIndex == 0 && ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.EnsurePrewarmed(coinPrefab, 60);
            ObjectPoolManager.Instance.EnsurePrewarmed(barricadePrefab, 8);
            ObjectPoolManager.Instance.EnsurePrewarmed(lowConcreteBarrierPrefab, 10);
            ObjectPoolManager.Instance.EnsurePrewarmed(highBarrierPrefab, 10);
            ObjectPoolManager.Instance.EnsurePrewarmed(fullBlockerPrefab, 12);
            ObjectPoolManager.Instance.EnsurePrewarmed(zombiePrefab, 10);
            ObjectPoolManager.Instance.EnsurePrewarmed(shieldPrefab, 3);
            ObjectPoolManager.Instance.EnsurePrewarmed(speedBoostPrefab, 3);
            ObjectPoolManager.Instance.EnsurePrewarmed(healPrefab, 3);
        }
    }

    private void Update()
    {
        if (!isSpawning) return;

        if (targetPlayer == null && PlayerManager.Instance != null)
            targetPlayer = PlayerManager.Instance.GetPlayer(playerIndex);

        if (targetPlayer == null || targetPlayer.IsDead) return;

        float playerZ = targetPlayer.transform.position.z;
        float distanceTravelled = targetPlayer.DistanceTravelled;

        // Preenche o horizonte à frente do jogador (em -Z)
        while (nextWaveZ > playerZ - spawnAheadDistance)
        {
            SpawnNextWave(distanceTravelled);
        }

        // Recicla objetos que ficaram para trás do jogador (em +Z)
        RecycleBehindPlayer(playerZ);
    }

    public void StartSpawning()
    {
        EnsurePatterns();
        targetPlayer = PlayerManager.Instance != null ? PlayerManager.Instance.GetPlayer(playerIndex) : null;

        float refZ = targetPlayer != null ? targetPlayer.transform.position.z : 213.64f;
        nextWaveZ = refZ - firstWaveAheadDistance;
        isSpawning = true;

        // Preenche imediatamente o horizonte visível (inclusive durante a contagem regressiva 3, 2, 1)
        float distanceTravelled = targetPlayer != null ? targetPlayer.DistanceTravelled : 0f;
        while (nextWaveZ > refZ - spawnAheadDistance)
        {
            SpawnNextWave(distanceTravelled);
        }
    }

    public void StopSpawning()
    {
        isSpawning = false;
    }

    public void ResetSpawner()
    {
        isSpawning = false;
        if (ObjectPoolManager.Instance != null)
        {
            for (int i = 0; i < spawnedObjects.Count; i++)
            {
                if (spawnedObjects[i] != null && spawnedObjects[i].activeSelf)
                    ObjectPoolManager.Instance.Despawn(spawnedObjects[i]);
            }
        }
        spawnedObjects.Clear();
        targetPlayer = null;
        lastChosenPattern = null;
        wavesSinceLastZombie = 0;
        wavesSinceLastPowerUp = 0;
    }

    public void ApplyOriginShift(Vector3 shift)
    {
        nextWaveZ += shift.z;
    }

    private void EnsurePatterns()
    {
        if (activePatterns != null && activePatterns.Length > 0) return;

        if (patterns != null && patterns.Length > 0)
            activePatterns = patterns;
        else
            activePatterns = ObstaclePatternData.BuildFallbackPatterns();
    }

    private void SpawnNextWave(float currentDistance)
    {
        ObstaclePatternData chosen = PickWeightedPattern(currentDistance);
        if (chosen == null)
        {
            nextWaveZ -= 25f;
            return;
        }

        // Espelha aleatoriamente as faixas (-1 <-> +1) para aumentar a variedade
        int mirrorSign = Random.value < 0.5f ? 1 : -1;

        if (chosen.elements != null)
        {
            for (int i = 0; i < chosen.elements.Length; i++)
            {
                PatternElement elem = chosen.elements[i];
                GameObject prefab = GetPrefabForType(elem.type);
                if (prefab == null) continue;

                int lane = Mathf.Clamp(elem.lane * mirrorSign, -1, 1);
                float x = trackCenterX + (lane * laneWidth);
                float y = groundY + elem.yOffset + (IsCollectible(elem.type) ? collectibleYOffset : 0f);
                float z = nextWaveZ - elem.zOffset;

                Vector3 spawnPos = new Vector3(x, y, z);
                Quaternion spawnRot = prefab.transform.rotation;

                GameObject instance = ObjectPoolManager.Instance != null
                    ? ObjectPoolManager.Instance.Spawn(prefab, spawnPos, spawnRot)
                    : Instantiate(prefab, spawnPos, spawnRot);

                if (instance != null)
                {
                    if (instance.TryGetComponent(out LaneController laneCtrl))
                        laneCtrl.SetCenterLaneX(trackCenterX);

                    spawnedObjects.Add(instance);
                }
            }
        }

        float dynamicGap = minGapBetweenWaves + ComputeSpeedGapBonus();
        nextWaveZ -= (chosen.patternLength + dynamicGap);
    }

    /// <summary>
    /// Aumenta progressivamente o respiro entre ondas conforme a velocidade do jogador cresce,
    /// preservando tempo de reação justo em velocidades altas e com Speed Boost.
    /// </summary>
    private float ComputeSpeedGapBonus()
    {
        if (targetPlayer == null || targetPlayer.MaxSpeed <= 5f) return 0f;
        float speedRatio = Mathf.Clamp01((targetPlayer.CurrentSpeed - 5f) / (targetPlayer.MaxSpeed - 5f));
        return speedRatio * maxExtraSpeedGap;
    }

    private void RecycleBehindPlayer(float playerZ)
    {
        float cutoffZ = playerZ + despawnBehindDistance;
        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = spawnedObjects[i];
            if (obj == null || !obj.activeSelf)
            {
                spawnedObjects.RemoveAt(i);
                continue;
            }

            if (obj.transform.position.z > cutoffZ)
            {
                if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.IsPooled(obj))
                    ObjectPoolManager.Instance.Despawn(obj);
                else
                    Destroy(obj);

                spawnedObjects.RemoveAt(i);
            }
        }
    }

    private ObstaclePatternData PickWeightedPattern(float currentDistance)
    {
        bool requireZombie = wavesSinceLastZombie >= 2;
        bool requirePowerUp = !requireZombie && wavesSinceLastPowerUp >= 3;

        ObstaclePatternData chosen = PickFiltered(currentDistance, requireZombie, requirePowerUp, avoidRepeat: true);
        if (chosen == null)
            chosen = PickFiltered(currentDistance, false, false, avoidRepeat: true);
        if (chosen == null)
            chosen = activePatterns[0];

        lastChosenPattern = chosen;
        wavesSinceLastZombie = chosen.ContainsZombie() ? 0 : wavesSinceLastZombie + 1;
        wavesSinceLastPowerUp = chosen.ContainsPowerUp() ? 0 : wavesSinceLastPowerUp + 1;

        return chosen;
    }

    private ObstaclePatternData PickFiltered(float currentDistance, bool requireZombie, bool requirePowerUp, bool avoidRepeat)
    {
        float totalWeight = 0f;
        for (int i = 0; i < activePatterns.Length; i++)
        {
            ObstaclePatternData p = activePatterns[i];
            if (!IsEligible(p, currentDistance, requireZombie, requirePowerUp, avoidRepeat)) continue;
            totalWeight += p.weight;
        }

        if (totalWeight <= 0f) return null;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        for (int i = 0; i < activePatterns.Length; i++)
        {
            ObstaclePatternData p = activePatterns[i];
            if (!IsEligible(p, currentDistance, requireZombie, requirePowerUp, avoidRepeat)) continue;
            cumulative += p.weight;
            if (roll <= cumulative) return p;
        }

        return null;
    }

    private bool IsEligible(ObstaclePatternData p, float currentDistance, bool requireZombie, bool requirePowerUp, bool avoidRepeat)
    {
        if (p == null || currentDistance < p.minDifficultyDistance) return false;
        if (avoidRepeat && activePatterns.Length > 1 && p == lastChosenPattern) return false;
        if (requireZombie && !p.ContainsZombie()) return false;
        if (requirePowerUp && !p.ContainsPowerUp()) return false;
        return true;
    }

    private GameObject GetPrefabForType(PatternElementType type)
    {
        switch (type)
        {
            case PatternElementType.Barricade: return barricadePrefab;
            case PatternElementType.LowConcreteBarrier: return lowConcreteBarrierPrefab != null ? lowConcreteBarrierPrefab : barricadePrefab;
            case PatternElementType.HighBarrier: return highBarrierPrefab != null ? highBarrierPrefab : barricadePrefab;
            case PatternElementType.FullBlocker: return fullBlockerPrefab != null ? fullBlockerPrefab : barricadePrefab;
            case PatternElementType.Coin: return coinPrefab;
            case PatternElementType.Zombie: return zombiePrefab;
            case PatternElementType.Shield: return shieldPrefab;
            case PatternElementType.SpeedBoost: return speedBoostPrefab;
            case PatternElementType.Heal: return healPrefab;
            default: return null;
        }
    }

    private bool IsCollectible(PatternElementType type)
    {
        return type == PatternElementType.Coin
            || type == PatternElementType.Shield
            || type == PatternElementType.SpeedBoost
            || type == PatternElementType.Heal;
    }
}
