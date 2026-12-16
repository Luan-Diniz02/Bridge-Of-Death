using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [SerializeField] private GameObject [] objectPrefab;
    [SerializeField] private float yPosition;
    [SerializeField] private float[] xPosition, zPosition;
    [SerializeField] private int totalObjects = 10;
    [SerializeField] private bool SpawnRoutineEnabled = true;

    [Header("Configuração de Pista (Multiplayer)")]
    [SerializeField] private bool autoCalculateTrackCenterX = true;
    [SerializeField] private float trackCenterLaneX = -6.6f;

    private float effectiveCenterLaneX;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        effectiveCenterLaneX = CalculateTrackCenterX();
        InitializeSpawn();
        if (SpawnRoutineEnabled) StartCoroutine(SpawnRoutine());
    }

    private float CalculateTrackCenterX()
    {
        if (!autoCalculateTrackCenterX || xPosition == null || xPosition.Length == 0)
            return trackCenterLaneX;

        float sum = 0f;
        for (int i = 0; i < xPosition.Length; i++)
            sum += xPosition[i];

        return sum / xPosition.Length;
    }

    private void InitializeSpawn()
    {
        for (int i = 0; i < totalObjects; i++)
        {
            SpawnObjectAtRandomZ();
        }
    }

    private void SpawnObjectAtRandomZ()
    {
        if (objectPrefab == null || objectPrefab.Length == 0 || xPosition == null || xPosition.Length == 0 || zPosition == null || zPosition.Length < 2)
            return;

        float spawnZ = Random.Range(zPosition[0], zPosition[1]);
        float spawnX = xPosition[Random.Range(0, xPosition.Length)];
        Vector3 spawnPosition = new(spawnX, yPosition, spawnZ);
        int i = Random.Range(0, objectPrefab.Length);
        GameObject spawned = Instantiate(objectPrefab[i], spawnPosition, Quaternion.identity);
        ConfigureSpawnedTrack(spawned);
    }

    private void SpawnObject()
    {
        if (objectPrefab == null || objectPrefab.Length == 0 || xPosition == null || xPosition.Length == 0 || zPosition == null || zPosition.Length == 0)
            return;

        float spawnZ = zPosition[0];
        float spawnX = xPosition[Random.Range(0, xPosition.Length)];
        Vector3 spawnPosition = new(spawnX, yPosition, spawnZ);
        int i = Random.Range(0, objectPrefab.Length);
        GameObject spawned = Instantiate(objectPrefab[i], spawnPosition, Quaternion.identity);
        ConfigureSpawnedTrack(spawned);
    }

    private void ConfigureSpawnedTrack(GameObject spawned)
    {
        if (spawned != null && spawned.TryGetComponent(out LaneController lane))
        {
            lane.SetCenterLaneX(effectiveCenterLaneX);
        }
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            SpawnObject();
            yield return new WaitForSeconds(2f);
        }
    }

    public void StopSpawning()
    {
        SpawnRoutineEnabled = false;
        StopAllCoroutines();
    }
}