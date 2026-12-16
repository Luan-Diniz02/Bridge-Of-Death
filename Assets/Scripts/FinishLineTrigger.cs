using UnityEngine;

/// <summary>
/// Gatilho da linha de chegada compatível com Single Player e Multiplayer competitivo.
/// </summary>
public class FinishLineTrigger : MonoBehaviour
{
    [SerializeField] private LevelCompleted singlePlayerLevelCompleted;

    private bool triggeredInSinglePlayer = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out PlayerController player))
            return;

        if (MultiplayerMatchManager.Instance != null && GameSettings.Instance != null && GameSettings.Instance.IsTwoPlayerMode)
        {
            MultiplayerMatchManager.Instance.NotifyPlayerFinished(player);
            return;
        }

        if (!triggeredInSinglePlayer)
        {
            triggeredInSinglePlayer = true;
            if (singlePlayerLevelCompleted == null)
                singlePlayerLevelCompleted = FindFirstObjectByType<LevelCompleted>();

            singlePlayerLevelCompleted?.DisplayLevelCompletionStats();
        }
    }
}
