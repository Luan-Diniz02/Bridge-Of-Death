using NUnit.Framework;
using UnityEngine;

public class EndlessModeTests
{
    private const string BestDistanceKey = "Endless_BestDistance";
    private const string BestScoreKey = "Endless_BestScore";

    private bool hadBestDistance;
    private float savedBestDistance;
    private bool hadBestScore;
    private int savedBestScore;

    [SetUp]
    public void SetUp()
    {
        hadBestDistance = PlayerPrefs.HasKey(BestDistanceKey);
        savedBestDistance = PlayerPrefs.GetFloat(BestDistanceKey, 0f);
        hadBestScore = PlayerPrefs.HasKey(BestScoreKey);
        savedBestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestDistance) PlayerPrefs.SetFloat(BestDistanceKey, savedBestDistance);
        else PlayerPrefs.DeleteKey(BestDistanceKey);

        if (hadBestScore) PlayerPrefs.SetInt(BestScoreKey, savedBestScore);
        else PlayerPrefs.DeleteKey(BestScoreKey);

        PlayerPrefs.Save();
    }

    [Test]
    public void LastManStanding_SurvivorAhead_WinsImmediately()
    {
        int winner = MultiplayerMatchManager.EvaluateLastManStandingWinner(
            p1Dead: true, p1Dist: 420f, p1Score: 50,
            p2Dead: false, p2Dist: 480f, p2Score: 30,
            out bool shouldEnd);

        Assert.IsTrue(shouldEnd);
        Assert.AreEqual(1, winner);
    }

    [Test]
    public void LastManStanding_SurvivorBehind_ContinuesChasing()
    {
        int winner = MultiplayerMatchManager.EvaluateLastManStandingWinner(
            p1Dead: true, p1Dist: 500f, p1Score: 50,
            p2Dead: false, p2Dist: 420f, p2Score: 60,
            out bool shouldEnd);

        Assert.IsFalse(shouldEnd);
        Assert.AreEqual(-1, winner);
    }

    [Test]
    public void LastManStanding_BothDead_HigherDistanceWins()
    {
        int winner = MultiplayerMatchManager.EvaluateLastManStandingWinner(
            p1Dead: true, p1Dist: 610f, p1Score: 20,
            p2Dead: true, p2Dist: 540f, p2Score: 90,
            out bool shouldEnd);

        Assert.IsTrue(shouldEnd);
        Assert.AreEqual(0, winner);
    }

    [Test]
    public void HighScore_UpdatesOnlyWhenBeaten()
    {
        HighScoreManager.ResetRecords();

        bool first = HighScoreManager.TrySaveRecord(320f, 45);
        Assert.IsTrue(first);
        Assert.AreEqual(320f, HighScoreManager.BestDistance, 0.01f);

        bool lower = HighScoreManager.TrySaveRecord(200f, 30);
        Assert.IsFalse(lower);
        Assert.AreEqual(320f, HighScoreManager.BestDistance, 0.01f);

        bool higher = HighScoreManager.TrySaveRecord(510f, 80);
        Assert.IsTrue(higher);
        Assert.AreEqual(510f, HighScoreManager.BestDistance, 0.01f);
        Assert.AreEqual(80, HighScoreManager.BestScore);
    }

    [Test]
    public void FallbackPatterns_AllValidAndNonEmpty()
    {
        ObstaclePatternData[] patterns = ObstaclePatternData.BuildFallbackPatterns();
        Assert.IsNotNull(patterns);
        Assert.GreaterOrEqual(patterns.Length, 5);

        foreach (var p in patterns)
        {
            Assert.IsNotNull(p);
            Assert.Greater(p.patternLength, 0f);
            Assert.IsNotNull(p.elements);
            Assert.Greater(p.elements.Length, 0);
            Object.DestroyImmediate(p);
        }
    }

    [Test]
    public void FallbackPatterns_AlwaysHavePassableRoute()
    {
        ObstaclePatternData[] patterns = ObstaclePatternData.BuildFallbackPatterns();
        foreach (var p in patterns)
        {
            // Para cada obstáculo, verifica numa janela de +-2.5m se todas as 3 faixas ficam simultaneamente bloqueadas
            for (int i = 0; i < p.elements.Length; i++)
            {
                var elem = p.elements[i];
                if (!IsHardObstacle(elem.type)) continue;

                bool laneLeftBlocked = false;
                bool laneCenterBlocked = false;
                bool laneRightBlocked = false;

                for (int j = 0; j < p.elements.Length; j++)
                {
                    var other = p.elements[j];
                    if (!IsHardObstacle(other.type)) continue;
                    if (Mathf.Abs(other.zOffset - elem.zOffset) > 2.5f) continue;

                    if (other.lane == -1) laneLeftBlocked = true;
                    else if (other.lane == 0) laneCenterBlocked = true;
                    else if (other.lane == 1) laneRightBlocked = true;
                }

                Assert.IsFalse(
                    laneLeftBlocked && laneCenterBlocked && laneRightBlocked,
                    $"Padrão '{p.patternName}' bloqueia as 3 faixas simultaneamente próximo de zOffset={elem.zOffset}.");
            }

            Object.DestroyImmediate(p);
        }
    }

    private static bool IsHardObstacle(PatternElementType type)
    {
        return type == PatternElementType.Barricade
            || type == PatternElementType.LowConcreteBarrier
            || type == PatternElementType.HighBarrier
            || type == PatternElementType.FullBlocker;
    }

    [Test]
    public void PlayerController_FloatingOriginShift_PreservesDistanceAndSpeedCap()
    {
        GameObject go = new GameObject("TestPlayer");
        go.transform.position = new Vector3(-6.6f, 0f, 200f);
        PlayerController player = go.AddComponent<PlayerController>();
        player.Initialize(0, -6.6f, false);

        // Simula movimento de 1000m em -Z
        go.transform.position = new Vector3(-6.6f, 0f, -800f);
        float distBefore = player.DistanceTravelled;
        Assert.AreEqual(1000f, distBefore, 0.1f);

        // Aplica Floating Origin shift (+800 em Z)
        player.ApplyOriginShift(new Vector3(0f, 0f, 800f));
        Assert.AreEqual(0f, go.transform.position.z, 0.01f);
        Assert.AreEqual(distBefore, player.DistanceTravelled, 0.1f);

        // Continua correndo mais 250m em -Z
        go.transform.position = new Vector3(-6.6f, 0f, -250f);
        Assert.AreEqual(1250f, player.DistanceTravelled, 0.1f);

        // Valida teto de velocidade (maxSpeed)
        for (int i = 0; i < 500; i++)
            player.AdvanceSpeedStep();

        Assert.LessOrEqual(player.CurrentSpeed, player.MaxSpeed + 0.001f);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void DynamicWeather_EvaluatePhaseProgress_TransitionsAndLoopsCleanly()
    {
        // Início da fase 0 (Noite Chuvosa): blend deve ser 0
        DynamicWeatherAndTimeManager.EvaluatePhaseProgress(0f, 5, 250f, 0.3f, out int from0, out int to0, out float blend0);
        Assert.AreEqual(0, from0);
        Assert.AreEqual(1, to0);
        Assert.AreEqual(0f, blend0, 0.001f);

        // Final da fase 0 (230m > 175m): blend deve estar entre 0 e 1
        DynamicWeatherAndTimeManager.EvaluatePhaseProgress(230f, 5, 250f, 0.3f, out int fromT, out int toT, out float blendT);
        Assert.AreEqual(0, fromT);
        Assert.AreEqual(1, toT);
        Assert.Greater(blendT, 0f);
        Assert.Less(blendT, 1f);

        // Loop completo (1250m = 5 * 250m): volta para a fase 0
        DynamicWeatherAndTimeManager.EvaluatePhaseProgress(1250f, 5, 250f, 0.3f, out int fromLoop, out int toLoop, out float blendLoop);
        Assert.AreEqual(0, fromLoop);
        Assert.AreEqual(1, toLoop);
        Assert.AreEqual(0f, blendLoop, 0.001f);
    }
}
