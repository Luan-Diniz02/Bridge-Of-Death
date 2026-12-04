using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ObstacleController : MonoBehaviour
{
    // [SerializeField] private PlayerController playerController; // REMOVIDO - detecta automaticamente
    [SerializeField] private AudioClip hitSound;
    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Verifica se tem PlayerController (funciona com qualquer player)
        PlayerController hitPlayer = other.GetComponent<PlayerController>();
        if (hitPlayer != null)
        {
            HideAndDestroyAfterSound(hitPlayer);
        }
    }

    private void HideAndDestroyAfterSound(PlayerController playerController)
    {
        playerController.DamagePlayer();
        // Desativa visual mas mantém objeto ativo para o som terminar
        if (GetComponent<Renderer>() != null) GetComponent<Renderer>().enabled = false;
        if (GetComponent<Collider>() != null) GetComponent<Collider>().enabled = false;

        if (audioSource != null && hitSound != null)
        {
            audioSource.PlayOneShot(hitSound);
        }

        float soundLength = hitSound != null ? hitSound.length : 0f;
        Destroy(gameObject, soundLength);
    }
}
