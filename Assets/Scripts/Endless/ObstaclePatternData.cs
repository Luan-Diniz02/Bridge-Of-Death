using System.Collections.Generic;
using UnityEngine;

public enum PatternElementType
{
    Barricade,          // Barricada baixa pulável (Prop_Barrier02)
    LowConcreteBarrier, // Barreira de concreto baixa pulável (ConcreteBarrier_08_v2)
    HighBarrier,        // Viga suspensa: passar deslizando por baixo (Props_Traffic Control Barrier Fence)
    FullBlocker,        // Muro alto: bloqueia toda a faixa (ConcreteBarrier_39_v2)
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
    [Min(5f)] public float patternLength = 22f;
    [Min(0f)] public float minDifficultyDistance = 0f;
    [Min(0.1f)] public float weight = 1f;
    public PatternElement[] elements;

    public bool ContainsZombie()
    {
        if (elements == null) return false;
        for (int i = 0; i < elements.Length; i++)
            if (elements[i].type == PatternElementType.Zombie) return true;
        return false;
    }

    public bool ContainsPowerUp()
    {
        if (elements == null) return false;
        for (int i = 0; i < elements.Length; i++)
        {
            var t = elements[i].type;
            if (t == PatternElementType.Shield || t == PatternElementType.SpeedBoost || t == PatternElementType.Heal)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Gera 12 padrões balanceados e dinâmicos em runtime (caso nenhum asset tenha sido atribuído no Inspector).
    /// Zumbis e power-ups já aparecem desde o início da corrida, mantendo sempre pelo menos 1 faixa desviável.
    /// </summary>
    public static ObstaclePatternData[] BuildFallbackPatterns()
    {
        List<ObstaclePatternData> list = new List<ObstaclePatternData>
        {
            // 1. Abertura rápida: linha de moedas + barreira de concreto baixa + primeiro zumbi
            CreateRuntime("Opening_CoinsAndZombie", 22f, 0f, 1.3f, new[]
            {
                Elem(PatternElementType.Coin, 0, 3f),
                Elem(PatternElementType.Coin, 0, 6f),
                Elem(PatternElementType.Coin, 0, 9f),
                Elem(PatternElementType.LowConcreteBarrier, -1, 8f),
                Elem(PatternElementType.Zombie, 1, 14f),
                Elem(PatternElementType.HighBarrier, 0, 17f),
                Elem(PatternElementType.Coin, 0, 17f, -0.35f)
            }),

            // 2. Arco de moedas pulável sobre barricada central + muro lateral + zumbi
            CreateRuntime("JumpArc_WithZombie", 22f, 0f, 1.3f, new[]
            {
                Elem(PatternElementType.Barricade, 0, 9f),
                Elem(PatternElementType.FullBlocker, 1, 9f),
                Elem(PatternElementType.Coin, 0, 6f, 0.5f),
                Elem(PatternElementType.Coin, 0, 9f, 1.6f),
                Elem(PatternElementType.Coin, 0, 12f, 0.5f),
                Elem(PatternElementType.Zombie, -1, 17f),
                Elem(PatternElementType.Coin, 1, 17f)
            }),

            // 3. Escudo + dupla de zumbis + barreira de concreto
            CreateRuntime("Shield_ZombieRush", 24f, 0f, 1.4f, new[]
            {
                Elem(PatternElementType.Shield, 0, 4f),
                Elem(PatternElementType.Coin, 0, 8f),
                Elem(PatternElementType.Zombie, 0, 13f),
                Elem(PatternElementType.Zombie, -1, 17f),
                Elem(PatternElementType.LowConcreteBarrier, 1, 19f),
                Elem(PatternElementType.Coin, 0, 21f)
            }),

            // 4. Speed Boost + corredor de moedas desviando de muros e barricadas
            CreateRuntime("SpeedBoost_LaneSprint", 26f, 15f, 1.2f, new[]
            {
                Elem(PatternElementType.SpeedBoost, 1, 4f),
                Elem(PatternElementType.FullBlocker, -1, 9f),
                Elem(PatternElementType.Coin, 1, 9f),
                Elem(PatternElementType.Coin, 1, 12f),
                Elem(PatternElementType.Coin, 1, 15f),
                Elem(PatternElementType.HighBarrier, 0, 16f),
                Elem(PatternElementType.Zombie, -1, 20f),
                Elem(PatternElementType.Coin, 1, 21f)
            }),

            // 5. Zigue-zague rápido misturando muros altos e barreiras baixas (espaçamento justo para 2 faixas)
            CreateRuntime("ZigZag_Fast", 28f, 20f, 1.2f, new[]
            {
                Elem(PatternElementType.FullBlocker, -1, 5f),
                Elem(PatternElementType.LowConcreteBarrier, 0, 5f),
                Elem(PatternElementType.Coin, 1, 5f),
                Elem(PatternElementType.Coin, 1, 9f),
                Elem(PatternElementType.Barricade, 0, 17f),
                Elem(PatternElementType.FullBlocker, 1, 17f),
                Elem(PatternElementType.Coin, -1, 17f),
                Elem(PatternElementType.Coin, -1, 20f),
                Elem(PatternElementType.Zombie, 0, 25f)
            }),

            // 6. Emboscada de 2 zumbis + viga suspensa + cura opcional
            CreateRuntime("ZombieAmbush_WithHeal", 24f, 30f, 1.1f, new[]
            {
                Elem(PatternElementType.Zombie, -1, 6f),
                Elem(PatternElementType.Coin, 1, 6f),
                Elem(PatternElementType.Coin, 1, 9f),
                Elem(PatternElementType.HighBarrier, 1, 14f),
                Elem(PatternElementType.Heal, 0, 14f),
                Elem(PatternElementType.Zombie, 1, 20f)
            }),

            // 7. Diagonal de moedas com barricadas e muro alternados
            CreateRuntime("Diagonal_CoinsSlalom", 22f, 0f, 1.1f, new[]
            {
                Elem(PatternElementType.Coin, -1, 4f),
                Elem(PatternElementType.FullBlocker, 1, 5f),
                Elem(PatternElementType.Coin, 0, 9f),
                Elem(PatternElementType.Zombie, -1, 12f),
                Elem(PatternElementType.Coin, 1, 14f),
                Elem(PatternElementType.LowConcreteBarrier, 0, 16f),
                Elem(PatternElementType.Coin, 1, 18f)
            }),

            // 8. Portão duplo com salto central + escudo de recompensa
            CreateRuntime("DoubleGate_ShieldReward", 26f, 40f, 1.1f, new[]
            {
                Elem(PatternElementType.FullBlocker, -1, 5f),
                Elem(PatternElementType.FullBlocker, 1, 5f),
                Elem(PatternElementType.Coin, 0, 5f),
                Elem(PatternElementType.LowConcreteBarrier, 0, 15f),
                Elem(PatternElementType.Coin, 0, 15f, 1.6f),
                Elem(PatternElementType.Shield, 0, 20f),
                Elem(PatternElementType.Zombie, -1, 23f)
            }),

            // 9. Horda na ponte (3 zumbis espaçados + moedas)
            CreateRuntime("BridgeHorde_TripleZombie", 26f, 60f, 1.2f, new[]
            {
                Elem(PatternElementType.Zombie, -1, 5f),
                Elem(PatternElementType.Coin, 1, 6f),
                Elem(PatternElementType.Zombie, 1, 12f),
                Elem(PatternElementType.Coin, 0, 13f),
                Elem(PatternElementType.HighBarrier, -1, 18f),
                Elem(PatternElementType.Zombie, 0, 21f),
                Elem(PatternElementType.Coin, 1, 22f)
            }),

            // 10. Corredor de Speed Boost + Salto + Slide (rota lateral livre para segurança em alta velocidade)
            CreateRuntime("TurboJump_Combo", 30f, 80f, 1.0f, new[]
            {
                Elem(PatternElementType.SpeedBoost, 0, 4f),
                Elem(PatternElementType.LowConcreteBarrier, 0, 11f),
                Elem(PatternElementType.Coin, 0, 11f, 1.6f),
                Elem(PatternElementType.FullBlocker, -1, 23f),
                Elem(PatternElementType.HighBarrier, 0, 23f),
                Elem(PatternElementType.Coin, 0, 23f, -0.35f),
                Elem(PatternElementType.Coin, 0, 26f)
            }),

            // 11. Cruzamento intenso: muros + zumbi + coração
            CreateRuntime("Gauntlet_HealOpportunity", 26f, 120f, 1.1f, new[]
            {
                Elem(PatternElementType.FullBlocker, -1, 5f),
                Elem(PatternElementType.Barricade, 1, 5f),
                Elem(PatternElementType.Heal, 0, 8f),
                Elem(PatternElementType.Zombie, 0, 13f),
                Elem(PatternElementType.LowConcreteBarrier, -1, 19f),
                Elem(PatternElementType.Zombie, 1, 21f),
                Elem(PatternElementType.Coin, 0, 23f)
            }),

            // 12. Alta velocidade: chuva de moedas + zumbis + escudo
            CreateRuntime("HighSpeed_Chaos", 26f, 200f, 1.2f, new[]
            {
                Elem(PatternElementType.Shield, -1, 4f),
                Elem(PatternElementType.HighBarrier, 0, 7f),
                Elem(PatternElementType.Zombie, 1, 10f),
                Elem(PatternElementType.Zombie, -1, 14f),
                Elem(PatternElementType.FullBlocker, 1, 18f),
                Elem(PatternElementType.Zombie, 0, 20f),
                Elem(PatternElementType.Coin, -1, 22f),
                Elem(PatternElementType.Coin, 0, 23f),
                Elem(PatternElementType.Coin, 1, 24f)
            }),

            // 13. Slide clássico: viga suspensa com moedas rente ao chão
            CreateRuntime("SlideUnder_Coins", 22f, 0f, 1.5f, new[]
            {
                Elem(PatternElementType.HighBarrier, 0, 8f),
                Elem(PatternElementType.Coin, 0, 5f, -0.35f),
                Elem(PatternElementType.Coin, 0, 8f, -0.35f),
                Elem(PatternElementType.Coin, 0, 11f, -0.35f),
                Elem(PatternElementType.LowConcreteBarrier, -1, 15f),
                Elem(PatternElementType.Zombie, 1, 18f)
            }),

            // 14. Muros altos obrigando troca de faixa + zumbi afastado do gargalo
            CreateRuntime("FullBlocker_Slalom", 28f, 0f, 1.4f, new[]
            {
                Elem(PatternElementType.FullBlocker, -1, 5f),
                Elem(PatternElementType.FullBlocker, 0, 5f),
                Elem(PatternElementType.Coin, 1, 5f),
                Elem(PatternElementType.Coin, 1, 9f),
                Elem(PatternElementType.HighBarrier, 1, 15f),
                Elem(PatternElementType.FullBlocker, -1, 15f),
                Elem(PatternElementType.Coin, 0, 15f),
                Elem(PatternElementType.Zombie, 1, 24f)
            }),

            // 15. Combo Subway Surfers: Pula -> Desliza -> Troca de Faixa (espaçamento seguro em alta velocidade)
            CreateRuntime("Jump_Slide_Dodge_Combo", 32f, 15f, 1.4f, new[]
            {
                Elem(PatternElementType.LowConcreteBarrier, 0, 5f),
                Elem(PatternElementType.Coin, 0, 5f, 1.6f),
                Elem(PatternElementType.HighBarrier, 0, 17f),
                Elem(PatternElementType.Coin, 0, 17f, -0.35f),
                Elem(PatternElementType.FullBlocker, 0, 27f),
                Elem(PatternElementType.Coin, 1, 27f),
                Elem(PatternElementType.SpeedBoost, 1, 30f)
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
