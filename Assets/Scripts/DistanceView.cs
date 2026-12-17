using System;
using TMPro;
using UnityEngine;

public class DistanceView : MonoBehaviour
{
    [SerializeField] private int playerIndex = 0; // Qual player seguir (0 = Player 1, 1 = Player 2)
    [SerializeField] private TextMeshProUGUI distanceText;
    [SerializeField] private bool showBestInSinglePlayer = true;

    private PlayerController playerController;

    void Start()
    {
        if (distanceText == null)
        {
            Debug.LogError("DistanceView: Distance Text is not assigned.");
            return;
        }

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
        bool isSingle = GameSettings.Instance == null || !GameSettings.Instance.IsTwoPlayerMode;

        if (showBestInSinglePlayer && isSingle && HighScoreManager.BestDistance > 0f)
        {
            float best = Mathf.Max(distanceTravelled, HighScoreManager.BestDistance);
            distanceText.text = $"{distanceTravelled:F0} m  (BEST: {best:F0} m)";
        }
        else
        {
            distanceText.text = $"{distanceTravelled:F0} m";
        }
    }
}
