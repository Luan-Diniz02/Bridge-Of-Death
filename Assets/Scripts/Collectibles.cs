using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(AudioSource))]
public class Collectibles : MonoBehaviour, IPoolable
{
    public enum CollectibleType
    {
        Coin,
        SpeedBoost,
        Shield,
        Heal
    }
    
    [Header("Configurações")]
    [SerializeField] private CollectibleType collectibleType;
    
    [Header("Power-Up Settings (se aplicável)")]
    [SerializeField] private float duration = 5f;
    [SerializeField] private float effectValue = 2f;
    
    [Header("UI")]
    [SerializeField] private GameObject uiElement;
    [SerializeField] private TextMeshProUGUI infoText;
    [Header("Sons")]
    [SerializeField] private AudioClip collectSound;
    [SerializeField] private float coinComboStartPitch = 0.95f;
    [SerializeField] private float coinComboPitchStep = 0.05f;
    [SerializeField] private float coinComboMaxPitch = 1.35f;
    [SerializeField] private float coinComboWindow = 0.7f;
    private AudioSource audioSource;

    private static readonly float[] lastCoinCollectTimeByPlayer = new float[4];
    private static readonly int[] coinComboCountByPlayer = new int[4];
    
    [Header("Events")]
    [SerializeField] private UnityEvent onCollect;

    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;
    private bool collected = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        cachedColliders = GetComponentsInChildren<Collider>(true);
    }

    public void OnSpawnFromPool()
    {
        StopAllCoroutines();
        collected = false;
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
        if (collected) return;

        if (other.TryGetComponent(out PlayerController player))
        {
            collected = true;
            ApplyEffect(player);

            float playedPitch = 1f;
            if (audioSource != null && collectSound != null)
            {
                if (collectibleType == CollectibleType.Coin)
                {
                    playedPitch = ComputeCoinComboPitch(player.PlayerIndex);
                }
                audioSource.pitch = playedPitch;
                audioSource.PlayOneShot(collectSound);
            }

            onCollect.Invoke();

            HideAndDestroyAfterSound(playedPitch);
        }
    }

    private float ComputeCoinComboPitch(int playerIndex)
    {
        int slot = Mathf.Clamp(playerIndex, 0, lastCoinCollectTimeByPlayer.Length - 1);
        float now = Time.time;

        if (now - lastCoinCollectTimeByPlayer[slot] <= coinComboWindow)
            coinComboCountByPlayer[slot]++;
        else
            coinComboCountByPlayer[slot] = 0;

        lastCoinCollectTimeByPlayer[slot] = now;
        return Mathf.Min(coinComboStartPitch + (coinComboCountByPlayer[slot] * coinComboPitchStep), coinComboMaxPitch);
    }

    private void HideAndDestroyAfterSound(float playedPitch)
    {
        SetVisualsAndColliders(false);

        float soundLength = collectSound != null ? collectSound.length / Mathf.Max(0.1f, playedPitch) : 0f;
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

    private void ApplyEffect(PlayerController player)
    {
        switch (collectibleType)
        {
            case CollectibleType.Coin:
                player.AddCoins(1);
                Debug.Log($"Player {player.PlayerIndex + 1} coletou 1 moeda!");
                break;
                
            case CollectibleType.SpeedBoost:
                Debug.Log("Speed Boost ativado!");
                player.ApplySpeedBoost(duration, effectValue);
                break;
                
            case CollectibleType.Shield:
                Debug.Log("Shield ativado!");
                player.ApplyShield(duration);
                break;
                
            case CollectibleType.Heal:
                if(player.GetCurrentHealth() < player.GetMaxHealth())
                {
                    player.HealPlayer((int)effectValue);
                }
                Debug.Log("Heal ativado!");
                break;
        }
    }
}
