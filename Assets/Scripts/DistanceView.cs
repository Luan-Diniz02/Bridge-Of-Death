using System.Collections;
using TMPro;
using UnityEngine;

public class DistanceView : MonoBehaviour
{
    [SerializeField] private int playerIndex = 0; // Qual player seguir (0 = Player 1, 1 = Player 2)
    [SerializeField] private TextMeshProUGUI distanceText;

    [Header("Feedback de Recorde (Single Player)")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color newRecordColor = new Color(1f, 0.84f, 0f, 1f); // Dourado ao bater o recorde

    private PlayerController playerController;
    private float recordToBeat = 0f;
    private bool recordBeatenNotified = false;
    private int lastDisplayedMeters = -1;

    void Start()
    {
        if (distanceText == null)
        {
            Debug.LogError("DistanceView: Distance Text is not assigned.");
            return;
        }

        distanceText.color = normalColor;
        recordToBeat = HighScoreManager.BestDistance;
        FindPlayer();
    }

    private void FindPlayer()
    {
        if (PlayerManager.Instance == null) return;
        playerController = PlayerManager.Instance.GetPlayer(playerIndex);
    }

    void Update()
    {
        if (distanceText == null) return;

        if (playerController == null)
        {
            FindPlayer();
            if (playerController == null) return;
        }

        float distanceTravelled = playerController.DistanceTravelled;
        int currentMeters = Mathf.FloorToInt(distanceTravelled);
        if (currentMeters != lastDisplayedMeters)
        {
            lastDisplayedMeters = currentMeters;
            distanceText.SetText("{0} m", currentMeters);
        }

        bool isSingle = GameSettings.Instance == null || !GameSettings.Instance.IsTwoPlayerMode;
        if (isSingle && !recordBeatenNotified && recordToBeat > 0f && distanceTravelled > recordToBeat)
        {
            recordBeatenNotified = true;
            distanceText.color = newRecordColor;
            StartCoroutine(PulseRecordCoroutine());
        }
    }

    private IEnumerator PulseRecordCoroutine()
    {
        Transform t = distanceText.transform;
        Vector3 peak = Vector3.one * 1.35f;
        float duration = 0.35f;
        float elapsed = 0f;

        t.localScale = peak;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            t.localScale = Vector3.Lerp(peak, Vector3.one, elapsed / duration);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
