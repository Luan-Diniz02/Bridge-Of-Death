using System.Collections.Generic;
using UnityEngine;

public enum PatternElementType
{
    Barricade,
    Coin,
    Zombie,
    Shield,
    SpeedBoost,
    Heal
}

[System.Serializable]
public struct PatternElement
{
    public PatternElementType type;
    [Range(-1, 1)] public int lane; // -1 = esquerda, 0 = centro, 1 = direita
    public float zOffset;           // distância positiva à frente do início da onda (aplicada em -Z)
    public float yOffset;           // deslocamento vertical adicional (ex.: arco de moedas sobre barricada)
}

/// <summary>
/// Define uma onda pré-desenhada de obstáculos, coletáveis e zumbis para o modo Infinite Runner,
/// garantindo que sempre exista pelo menos uma rota desviável.
/// </summary>
[CreateAssetMenu(fileName = "NewObstaclePattern", menuName = "Bridge of Death/Obstacle Pattern")]
public class ObstaclePatternData : ScriptableObject
{
    public string patternName = "Wave";
    [Min(5f)] public float patternLength = 30f;
    [Min(0f)] public float minDifficultyDistance = 0f;
    [Min(0.1f)] public float weight = 1f;
    public PatternElement[] elements;

    /// <summary>
    /// Gera um conjunto padrão balanceado em runtime caso nenhum asset tenha sido atribuído no Inspector.
    /// Todos os padrões garantem ao menos uma faixa livre ou pulável.
    /// </summary>
    public static ObstaclePatternData[] BuildFallbackPatterns()
    {
        List<ObstaclePatternData> list = new List<ObstaclePatternData>
        {
            // 1. Linha de moedas segura + 1 barricada lateral
            CreateRuntime("CoinLine_SideBarricade", 28f, 0f, 1.5f, new[]
            {
                Elem(PatternElementType.Coin, 0, 4f),
                Elem(PatternElementType.Coin, 0, 8f),
                Elem(PatternElementType.Coin, 0, 12f),
                Elem(PatternElementType.Coin, 0, 16f),
                Elem(PatternElementType.Barricade, -1, 10f),
                Elem(PatternElementType.Barricade, 1, 20f)
            }),

            // 2. Barricada central com arco de moedas pulável
            CreateRuntime("JumpArc_CenterBarricade", 30f, 0f, 1.4f, new[]
            {
                Elem(PatternElementType.Barricade, 0, 12f),
                Elem(PatternElementType.Coin, 0, 8f, 0.5f),
                Elem(PatternElementType.Coin, 0, 12f, 1.6f),
                Elem(PatternElementType.Coin, 0, 16f, 0.5f),
                Elem(PatternElementType.Coin, -1, 22f),
                Elem(PatternElementType.Coin, 1, 22f)
            }),

            // 3. Zigue-zague de barricadas (sempre 1 faixa aberta)
            CreateRuntime("ZigZag_Barricades", 34f, 100f, 1.2f, new[]
            {
                Elem(PatternElementType.Barricade, -1, 6f),
                Elem(PatternElementType.Barricade, 0, 6f),
                Elem(PatternElementType.Coin, 1, 6f),
                Elem(PatternElementType.Barricade, 0, 18f),
                Elem(PatternElementType.Barricade, 1, 18f),
                Elem(PatternElementType.Coin, -1, 18f),
                Elem(PatternElementType.Coin, -1, 22f)
            }),

            // 4. Emboscada de zumbi com recompensa de Shield
            CreateRuntime("Zombie_WithShield", 36f, 80f, 1.0f, new[]
            {
                Elem(PatternElementType.Shield, 0, 6f),
                Elem(PatternElementType.Zombie, -1, 16f),
                Elem(PatternElementType.Zombie, 1, 24f),
                Elem(PatternElementType.Coin, 0, 20f),
                Elem(PatternElementType.Coin, 0, 24f)
            }),

            // 5. Sprint com SpeedBoost e corredor de moedas
            CreateRuntime("SpeedBoost_Corridor", 40f, 150f, 0.9f, new[]
            {
                Elem(PatternElementType.SpeedBoost, 1, 6f),
                Elem(PatternElementType.Barricade, -1, 14f),
                Elem(PatternElementType.Coin, 1, 14f),
                Elem(PatternElementType.Coin, 1, 18f),
                Elem(PatternElementType.Coin, 1, 22f),
                Elem(PatternElementType.Barricade, 0, 26f),
                Elem(PatternElementType.Zombie, -1, 30f)
            }),

            // 6. Onda intensa (alta distância) com Heal opcional
            CreateRuntime("HighDifficulty_Gauntlet", 38f, 350f, 1.0f, new[]
            {
                Elem(PatternElementType.Barricade, -1, 6f),
                Elem(PatternElementType.Barricade, 1, 6f),
                Elem(PatternElementType.Heal, 0, 10f),
                Elem(PatternElementType.Zombie, 0, 18f),
                Elem(PatternElementType.Barricade, -1, 26f),
                Elem(PatternElementType.Zombie, 1, 28f),
                Elem(PatternElementType.Coin, 0, 32f)
            })
        };

        return list.ToArray();
    }

    private static ObstaclePatternData CreateRuntime(string name, float length, float minDist, float weight, PatternElement[] elements)
    {
        ObstaclePatternData data = CreateInstance<ObstaclePatternData>();
        data.patternName = name;
        data.patternLength = length;
        data.minDifficultyDistance = minDist;
        data.weight = weight;
        data.elements = elements;
        return data;
    }

    private static PatternElement Elem(PatternElementType type, int lane, float zOffset, float yOffset = 0f)
    {
        return new PatternElement { type = type, lane = lane, zOffset = zOffset, yOffset = yOffset };
    }
}
