using UnityEngine;

/// <summary>
/// Persiste os recordes do modo Infinite Runner (melhor distância e maior pontuação) via PlayerPrefs.
/// </summary>
public static class HighScoreManager
{
    private const string BestDistanceKey = "Endless_BestDistance";
    private const string BestScoreKey = "Endless_BestScore";

    public static float BestDistance => PlayerPrefs.GetFloat(BestDistanceKey, 0f);
    public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);

    /// <summary>
    /// Verifica e salva novos recordes. Retorna true se a distância superou o recorde anterior.
    /// </summary>
    public static bool TrySaveRecord(float distance, int score)
    {
        bool isNewDistanceRecord = distance > BestDistance;
        bool changed = false;

        if (isNewDistanceRecord)
        {
            PlayerPrefs.SetFloat(BestDistanceKey, distance);
            changed = true;
        }

        if (score > BestScore)
        {
            PlayerPrefs.SetInt(BestScoreKey, score);
            changed = true;
        }

        if (changed)
            PlayerPrefs.Save();

        return isNewDistanceRecord;
    }

    public static void ResetRecords()
    {
        PlayerPrefs.DeleteKey(BestDistanceKey);
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.Save();
    }
}
