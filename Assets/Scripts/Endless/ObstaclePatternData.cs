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
            // 1. Abertura rápida: fila longa de moedas + barreira baixa + viga suspensa com trilha de slide
            CreateRuntime("Opening_CoinsAndZombie", 24f, 0f, 1.3f, BuildElements(
                CoinLine(0, 2.5f, 5, 1.8f),
                new[]
                {
                    Elem(PatternElementType.LowConcreteBarrier, -1, 8f),
                    Elem(PatternElementType.Zombie, 1, 14f),
                    Elem(PatternElementType.HighBarrier, 0, 18f)
                },
                CoinLine(0, 15f, 5, 1.6f, -0.35f)
            )),

            // 2. Arco de 5 moedas pulável sobre barricada central + muro lateral + zumbi + fila de saída
            CreateRuntime("JumpArc_WithZombie", 24f, 0f, 1.3f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.Barricade, 0, 9f),
                    Elem(PatternElementType.FullBlocker, 1, 9f),
                    Elem(PatternElementType.Zombie, -1, 18f)
                },
                CoinArc(0, 9f, 5, 1.5f, 1.6f),
                CoinLine(1, 15.5f, 4, 1.8f)
            )),

            // 3. Escudo + fila guiando até dupla de zumbis + barreira de concreto
            CreateRuntime("Shield_ZombieRush", 25f, 0f, 1.4f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.Shield, 0, 3.5f),
                    Elem(PatternElementType.Zombie, 0, 14f),
                    Elem(PatternElementType.Zombie, -1, 18f),
                    Elem(PatternElementType.LowConcreteBarrier, 1, 20f)
                },
                CoinLine(0, 6f, 4, 1.7f),
                CoinLine(0, 17f, 4, 1.8f)
            )),

            // 4. Speed Boost + corredor longo de 7 moedas desviando de muros e viga suspensa
            CreateRuntime("SpeedBoost_LaneSprint", 28f, 15f, 1.2f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.SpeedBoost, 1, 3.5f),
                    Elem(PatternElementType.FullBlocker, -1, 9f),
                    Elem(PatternElementType.HighBarrier, 0, 17f),
                    Elem(PatternElementType.Zombie, -1, 22f)
                },
                CoinLine(1, 7f, 7, 2.0f)
            )),

            // 5. Zigue-zague rápido misturando muros altos e barreiras baixas (espaçamento justo para 2 faixas)
            CreateRuntime("ZigZag_Fast", 28f, 20f, 1.2f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.FullBlocker, -1, 5f),
                    Elem(PatternElementType.LowConcreteBarrier, 0, 5f),
                    Elem(PatternElementType.Barricade, 0, 17f),
                    Elem(PatternElementType.FullBlocker, 1, 17f),
                    Elem(PatternElementType.Zombie, 0, 25f)
                },
                CoinLine(1, 3.5f, 5, 1.7f),
                CoinLine(-1, 15.5f, 5, 1.7f)
            )),

            // 6. Emboscada de 2 zumbis + viga suspensa com trilha de slide + cura opcional
            CreateRuntime("ZombieAmbush_WithHeal", 26f, 30f, 1.1f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.Zombie, -1, 6f),
                    Elem(PatternElementType.HighBarrier, 1, 15f),
                    Elem(PatternElementType.Heal, 0, 15f),
                    Elem(PatternElementType.Zombie, 1, 22f)
                },
                CoinLine(1, 4f, 4, 1.8f),
                CoinLine(1, 12.5f, 4, 1.6f, -0.35f)
            )),

            // 7. Diagonal fluida de moedas com muro e barreira alternados
            CreateRuntime("Diagonal_CoinsSlalom", 24f, 0f, 1.1f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.FullBlocker, 1, 5f),
                    Elem(PatternElementType.Zombie, -1, 13f),
                    Elem(PatternElementType.LowConcreteBarrier, 0, 17f)
                },
                CoinLine(-1, 3f, 3, 1.7f),
                CoinLine(0, 8.5f, 3, 1.7f),
                CoinLine(1, 14f, 5, 1.7f)
            )),

            // 8. Portão duplo com fila central + arco de 5 moedas sobre barreira + escudo
            CreateRuntime("DoubleGate_ShieldReward", 26f, 40f, 1.1f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.FullBlocker, -1, 5f),
                    Elem(PatternElementType.FullBlocker, 1, 5f),
                    Elem(PatternElementType.LowConcreteBarrier, 0, 15f),
                    Elem(PatternElementType.Shield, 0, 21f),
                    Elem(PatternElementType.Zombie, -1, 24f)
                },
                CoinLine(0, 3.5f, 4, 1.7f),
                CoinArc(0, 15f, 5, 1.5f, 1.6f)
            )),

            // 9. Horda na ponte (3 zumbis espaçados + fileiras alternadas de moedas)
            CreateRuntime("BridgeHorde_TripleZombie", 28f, 60f, 1.2f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.Zombie, -1, 5f),
                    Elem(PatternElementType.Zombie, 1, 13f),
                    Elem(PatternElementType.HighBarrier, -1, 19f),
                    Elem(PatternElementType.Zombie, 0, 23f)
                },
                CoinLine(1, 4f, 4, 1.8f),
                CoinLine(0, 12f, 4, 1.8f),
                CoinLine(1, 20f, 4, 1.8f)
            )),

            // 10. Corredor de Speed Boost + Arco de Salto + Trilha de Slide
            CreateRuntime("TurboJump_Combo", 30f, 80f, 1.0f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.SpeedBoost, 0, 3.5f),
                    Elem(PatternElementType.LowConcreteBarrier, 0, 11f),
                    Elem(PatternElementType.FullBlocker, -1, 23f),
                    Elem(PatternElementType.HighBarrier, 0, 23f)
                },
                CoinArc(0, 11f, 5, 1.6f, 1.6f),
                CoinLine(0, 20f, 5, 1.7f, -0.35f)
            )),

            // 11. Cruzamento intenso: muros + cura + zumbis + fila de saída
            CreateRuntime("Gauntlet_HealOpportunity", 26f, 120f, 1.1f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.FullBlocker, -1, 5f),
                    Elem(PatternElementType.Barricade, 1, 5f),
                    Elem(PatternElementType.Heal, 0, 8f),
                    Elem(PatternElementType.Zombie, 0, 14f),
                    Elem(PatternElementType.LowConcreteBarrier, -1, 19f),
                    Elem(PatternElementType.Zombie, 1, 22f)
                },
                CoinLine(0, 3f, 3, 1.7f),
                CoinLine(0, 18f, 5, 1.7f)
            )),

            // 12. Alta velocidade: escudo + viga com moedas + chuva de moedas no fim
            CreateRuntime("HighSpeed_Chaos", 28f, 200f, 1.2f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.Shield, -1, 3.5f),
                    Elem(PatternElementType.HighBarrier, 0, 8f),
                    Elem(PatternElementType.Zombie, 1, 12f),
                    Elem(PatternElementType.Zombie, -1, 16f),
                    Elem(PatternElementType.FullBlocker, 1, 20f),
                    Elem(PatternElementType.Zombie, 0, 22f)
                },
                CoinLine(0, 5.5f, 4, 1.6f, -0.35f),
                CoinLine(-1, 20f, 4, 1.7f),
                CoinLine(0, 24f, 3, 1.6f)
            )),

            // 13. Slide clássico: viga suspensa com longa trilha de 6 moedas rente ao chão
            CreateRuntime("SlideUnder_Coins", 24f, 0f, 1.5f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.HighBarrier, 0, 8.5f),
                    Elem(PatternElementType.LowConcreteBarrier, -1, 17f),
                    Elem(PatternElementType.Zombie, 1, 20f)
                },
                CoinLine(0, 4.5f, 6, 1.6f, -0.35f),
                CoinArc(-1, 17f, 3, 1.6f, 1.6f)
            )),

            // 14. Muros altos obrigando troca de faixa + fila longa na rota livre + zumbi afastado
            CreateRuntime("FullBlocker_Slalom", 28f, 0f, 1.4f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.FullBlocker, -1, 5f),
                    Elem(PatternElementType.FullBlocker, 0, 5f),
                    Elem(PatternElementType.HighBarrier, 1, 15f),
                    Elem(PatternElementType.FullBlocker, -1, 15f),
                    Elem(PatternElementType.Zombie, 1, 24f)
                },
                CoinLine(1, 3.5f, 5, 1.8f),
                CoinLine(0, 13.5f, 5, 1.8f)
            )),

            // 15. Combo Subway Surfers: Pula (arco 5 moedas) -> Desliza (fila 5 moedas) -> Troca de Faixa (fila 4 moedas)
            CreateRuntime("Jump_Slide_Dodge_Combo", 33f, 15f, 1.4f, BuildElements(
                new[]
                {
                    Elem(PatternElementType.LowConcreteBarrier, 0, 6f),
                    Elem(PatternElementType.HighBarrier, 0, 17f),
                    Elem(PatternElementType.FullBlocker, 0, 27f),
                    Elem(PatternElementType.SpeedBoost, 1, 31.5f)
                },
                CoinArc(0, 6f, 5, 1.5f, 1.6f),
                CoinLine(0, 14f, 5, 1.6f, -0.35f),
                CoinLine(1, 24f, 4, 1.7f)
            ))
        };

        return list.ToArray();
    }

    private static PatternElement[] BuildElements(params PatternElement[][] groups)
    {
        int total = 0;
        for (int i = 0; i < groups.Length; i++)
            if (groups[i] != null) total += groups[i].Length;

        PatternElement[] result = new PatternElement[total];
        int cursor = 0;
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] == null) continue;
            for (int j = 0; j < groups[i].Length; j++)
                result[cursor++] = groups[i][j];
        }
        return result;
    }

    /// <summary>
    /// Gera uma fileira contínua de moedas na faixa informada.
    /// </summary>
    private static PatternElement[] CoinLine(int lane, float startZ, int count, float spacing = 1.8f, float yOffset = 0f)
    {
        PatternElement[] coins = new PatternElement[count];
        for (int i = 0; i < count; i++)
            coins[i] = Elem(PatternElementType.Coin, lane, startZ + (i * spacing), yOffset);
        return coins;
    }

    /// <summary>
    /// Gera um arco parabólico de moedas centrado sobre um obstáculo pulável.
    /// </summary>
    private static PatternElement[] CoinArc(int lane, float centerZ, int count = 5, float spacing = 1.5f, float peakY = 1.6f)
    {
        PatternElement[] coins = new PatternElement[count];
        float halfSpan = (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float normalized = halfSpan > 0f ? (i - halfSpan) / halfSpan : 0f; // -1 a +1
            float y = peakY * (1f - (normalized * normalized));
            float z = centerZ + ((i - halfSpan) * spacing);
            coins[i] = Elem(PatternElementType.Coin, lane, z, y);
        }
        return coins;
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
