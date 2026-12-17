using System.Collections;
using UnityEngine;

public enum ObstacleType
{
    LowJumpable,     // Barricada baixa: jogador pula por cima; zumbi pula
    HighSlideable,   // Viga/barreira suspensa: jogador desliza por baixo; zumbi desvia ou bate a cabeça
    FullLaneBlocker  // Muro alto: bloqueia toda a faixa; jogador e zumbi precisam trocar de faixa
}

[RequireComponent(typeof(AudioSource))]
public class ObstacleController : MonoBehaviour, IPoolable
{
    [SerializeField] private ObstacleType obstacleType = ObstacleType.LowJumpable;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private float minHitPitch = 0.88f;
    [SerializeField] private float maxHitPitch = 1.12f;
    private AudioSource audioSource;
    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;
    private bool triggered = false;

    public ObstacleType Type => obstacleType;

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
            // Se for obstáculo suspenso e o jogador estiver deslizando, passa por baixo ileso
            if (obstacleType == ObstacleType.HighSlideable && hitPlayer.IsSliding)
                return;

            triggered = true;
            HideAndDestroyAfterSound(hitPlayer);
        }
    }

    private void HideAndDestroyAfterSound(PlayerController playerController)
    {
        playerController.DamagePlayer();
        SetVisualsAndColliders(false);

        float playedPitch = 1f;
        if (audioSource != null && hitSound != null)
        {
            playedPitch = Random.Range(minHitPitch, maxHitPitch);
            audioSource.pitch = playedPitch;
            audioSource.PlayOneShot(hitSound);
        }

        float soundLength = hitSound != null ? hitSound.length / Mathf.Max(0.1f, playedPitch) : 0f;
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
