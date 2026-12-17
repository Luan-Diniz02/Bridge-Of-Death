using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ObstacleController : MonoBehaviour, IPoolable
{
    [SerializeField] private AudioClip hitSound;
    private AudioSource audioSource;
    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;
    private bool triggered = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        cachedColliders = GetComponentsInChildren<Collider>(true);
    }

    public void OnSpawnFromPool()
    {
        StopAllCoroutines();
        triggered = false;
        SetVisualsAndColliders(true);
    }

    public void OnReturnToPool()
    {
        StopAllCoroutines();
    }

    private void SetVisualsAndColliders(bool state)
    {
        if (cachedRenderers != null)
        {
            for (int i = 0; i < cachedRenderers.Length; i++)
                if (cachedRenderers[i] != null) cachedRenderers[i].enabled = state;
        }

        if (cachedColliders != null)
        {
            for (int i = 0; i < cachedColliders.Length; i++)
                if (cachedColliders[i] != null) cachedColliders[i].enabled = state;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        PlayerController hitPlayer = other.GetComponent<PlayerController>();
        if (hitPlayer != null)
        {
            triggered = true;
            HideAndDestroyAfterSound(hitPlayer);
        }
    }

    private void HideAndDestroyAfterSound(PlayerController playerController)
    {
        playerController.DamagePlayer();
        SetVisualsAndColliders(false);

        if (audioSource != null && hitSound != null)
        {
            audioSource.PlayOneShot(hitSound);
        }

        float soundLength = hitSound != null ? hitSound.length : 0f;
        if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.IsPooled(gameObject))
        {
            StartCoroutine(DespawnAfterDelay(soundLength));
        }
        else
        {
            Destroy(gameObject, soundLength);
        }
    }

    private IEnumerator DespawnAfterDelay(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Despawn(gameObject);
    }
}
