using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia o horizonte (Neblina/Fog + Skybox) e o ciclo dinâmico de horário e clima
/// conforme a distância percorrida pelos jogadores no modo Infinite Run.
/// </summary>
public class DynamicWeatherAndTimeManager : MonoBehaviour
{
    public static DynamicWeatherAndTimeManager Instance { get; private set; }

    [System.Serializable]
    public struct WeatherTimePhase
    {
        public string phaseName;
        public Material skyboxMaterial;
        public Color directionalLightColor;
        public float directionalLightIntensity;
        public Vector3 directionalLightEuler;
        public Color ambientColor;
        public Color fogColor;
        public float fogStartDistance;
        public float fogEndDistance;
        [Range(0f, 1f)] public float rainIntensity;
        [Range(0f, 1f)] public float streetlampIntensity;
    }

    [Header("Referências da Cena")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private GameObject rainRoot;
    [SerializeField] private AudioSource[] rainAudioSourcesOverride;

    [Header("Skybox com Crossfade Suave")]
    [Tooltip("Material usando o shader BridgeOfDeath/SkyboxBlendedCubemap (criado automaticamente em runtime se vazio).")]
    [SerializeField] private Material blendedSkyboxMaterial;

    [Header("Configuração do Ciclo por Distância")]
    [Tooltip("Distância (em metros) de cada fase completa do ciclo.")]
    [SerializeField] private float metersPerPhase = 250f;
    [Tooltip("Fração final da fase usada para interpolar suavemente para a próxima fase (0.1 a 0.85).")]
    [Range(0.1f, 0.85f)] [SerializeField] private float transitionFraction = 0.55f;
    [Tooltip("Velocidade de suavização visual ao aplicar o estado alvo.")]
    [SerializeField] private float visualLerpSpeed = 3f;

    [Header("Fases de Clima e Horário (opcional: usa presets padrão se vazio)")]
    [SerializeField] private WeatherTimePhase[] phases;

    private readonly List<ParticleSystem> rainParticles = new List<ParticleSystem>();
    private readonly List<float> rainBaseRates = new List<float>();
    private readonly List<AudioSource> rainAudioSources = new List<AudioSource>();
    private readonly List<float> rainBaseVolumes = new List<float>();
    private Material runtimeBlendedSkybox;
    private Material activeSkybox;
    private Texture lastSkyTexA;
    private Texture lastSkyTexB;
    private float currentSmoothedDistance = 0f;
    private float lastAppliedStreetlampFactor = -1f;

    private static readonly int PropTexA = Shader.PropertyToID("_TexA");
    private static readonly int PropTexB = Shader.PropertyToID("_TexB");
    private static readonly int PropBlend = Shader.PropertyToID("_Blend");
    private static readonly int PropTex = Shader.PropertyToID("_Tex");

    public int CurrentPhaseIndex { get; private set; } = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        EnsureDefaultPhases();
        SetupBlendedSkybox();
        CacheRainSystems();
    }

    private void SetupBlendedSkybox()
    {
        if (blendedSkyboxMaterial != null)
        {
            runtimeBlendedSkybox = new Material(blendedSkyboxMaterial);
            return;
        }

        Shader blendShader = Shader.Find("BridgeOfDeath/SkyboxBlendedCubemap");
        if (blendShader != null)
        {
            runtimeBlendedSkybox = new Material(blendShader);
        }
    }

    private void Start()
    {
        ApplyAtmosphereForDistance(0f, immediate: true);
    }

    private void OnDestroy()
    {
        if (runtimeBlendedSkybox != null)
        {
            Destroy(runtimeBlendedSkybox);
            runtimeBlendedSkybox = null;
        }

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (phases == null || phases.Length == 0) return;

        float targetDistance = GetLeadingPlayerDistance();
        currentSmoothedDistance = Mathf.Lerp(currentSmoothedDistance, targetDistance, Time.deltaTime * visualLerpSpeed);
        ApplyAtmosphereForDistance(currentSmoothedDistance, immediate: false);
    }

    /// <summary>
    /// Reseta clima e horário para o início da corrida (Noite Chuvosa).
    /// </summary>
    public void ResetToStart()
    {
        currentSmoothedDistance = 0f;
        lastAppliedStreetlampFactor = -1f;
        ApplyAtmosphereForDistance(0f, immediate: true);
    }

    /// <summary>
    /// Permite calcular o índice de fase e fator de blend para uma distância qualquer (útil em testes).
    /// </summary>
    public static void EvaluatePhaseProgress(
        float distance,
        int phaseCount,
        float metersPerPhase,
        float transitionFraction,
        out int fromIndex,
        out int toIndex,
        out float blend)
    {
        if (phaseCount <= 1 || metersPerPhase <= 0f)
        {
            fromIndex = 0;
            toIndex = 0;
            blend = 0f;
            return;
        }

        float safeDist = Mathf.Max(0f, distance);
        float totalPhaseUnits = safeDist / metersPerPhase;
        int rawIndex = Mathf.FloorToInt(totalPhaseUnits);
        fromIndex = rawIndex % phaseCount;
        toIndex = (fromIndex + 1) % phaseCount;

        float phaseLocalProgress = totalPhaseUnits - rawIndex;
        float transStart = Mathf.Clamp01(1f - Mathf.Clamp(transitionFraction, 0.05f, 0.95f));
        if (phaseLocalProgress <= transStart)
        {
            blend = 0f;
        }
        else
        {
            float t = (phaseLocalProgress - transStart) / Mathf.Max(0.0001f, 1f - transStart);
            blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }
    }

    private void ApplyAtmosphereForDistance(float distance, bool immediate)
    {
        if (phases == null || phases.Length == 0) return;

        EvaluatePhaseProgress(
            distance,
            phases.Length,
            metersPerPhase,
            transitionFraction,
            out int fromIdx,
            out int toIdx,
            out float blend);

        CurrentPhaseIndex = blend < 0.5f ? fromIdx : toIdx;

        WeatherTimePhase from = phases[fromIdx];
        WeatherTimePhase to = phases[toIdx];

        // 1. Neblina (Fog Linear sincronizada com o horizonte da ponte)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Color.Lerp(from.fogColor, to.fogColor, blend);
        RenderSettings.fogStartDistance = Mathf.Lerp(from.fogStartDistance, to.fogStartDistance, blend);
        RenderSettings.fogEndDistance = Mathf.Lerp(from.fogEndDistance, to.fogEndDistance, blend);

        // 2. Luz Ambiente
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(from.ambientColor, to.ambientColor, blend);

        // 3. Skybox (crossfade contínuo via Cubemap Blend quando disponível; fallback para troca simples)
        ApplySkyboxBlend(from.skyboxMaterial, to.skyboxMaterial, blend);

        // 4. Luz Direcional (Sol / Lua)
        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(from.directionalLightColor, to.directionalLightColor, blend);
            directionalLight.intensity = Mathf.Lerp(from.directionalLightIntensity, to.directionalLightIntensity, blend);
            Quaternion fromRot = Quaternion.Euler(from.directionalLightEuler);
            Quaternion toRot = Quaternion.Euler(to.directionalLightEuler);
            directionalLight.transform.rotation = Quaternion.Slerp(fromRot, toRot, blend);
        }

        // 5. Chuva (partículas + áudio)
        float rainFactor = Mathf.Lerp(from.rainIntensity, to.rainIntensity, blend);
        ApplyRainFactor(rainFactor);

        // 6. Postes da ponte (ligados à noite/tempestade, desligados de dia)
        float lampFactor = Mathf.Lerp(from.streetlampIntensity, to.streetlampIntensity, blend);
        if (immediate || Mathf.Abs(lampFactor - lastAppliedStreetlampFactor) > 0.02f)
        {
            lastAppliedStreetlampFactor = lampFactor;
            if (InfiniteBridgeManager.Instance != null)
                InfiniteBridgeManager.Instance.SetStreetlampsFactor(lampFactor);
        }
    }

    private void ApplySkyboxBlend(Material fromMat, Material toMat, float blend)
    {
        if (runtimeBlendedSkybox != null
            && TryGetCubemapTexture(fromMat, out Texture texA)
            && TryGetCubemapTexture(toMat, out Texture texB))
        {
            if (RenderSettings.skybox != runtimeBlendedSkybox)
                RenderSettings.skybox = runtimeBlendedSkybox;

            if (lastSkyTexA != texA)
            {
                runtimeBlendedSkybox.SetTexture(PropTexA, texA);
                lastSkyTexA = texA;
            }

            if (lastSkyTexB != texB)
            {
                runtimeBlendedSkybox.SetTexture(PropTexB, texB);
                lastSkyTexB = texB;
            }

            runtimeBlendedSkybox.SetFloat(PropBlend, blend);
            return;
        }

        // Fallback para materiais de skybox sem cubemap _Tex
        Material desiredSkybox = blend < 0.5f ? fromMat : toMat;
        if (desiredSkybox != null && desiredSkybox != activeSkybox)
        {
            activeSkybox = desiredSkybox;
            RenderSettings.skybox = activeSkybox;
        }
    }

    private static bool TryGetCubemapTexture(Material mat, out Texture tex)
    {
        tex = null;
        if (mat == null || !mat.HasProperty(PropTex)) return false;
        tex = mat.GetTexture(PropTex);
        return tex != null;
    }

    private void CacheRainSystems()
    {
        rainParticles.Clear();
        rainBaseRates.Clear();
        rainAudioSources.Clear();
        rainBaseVolumes.Clear();

        if (rainRoot != null)
        {
            ParticleSystem[] systems = rainRoot.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null) continue;
                rainParticles.Add(ps);
                rainBaseRates.Add(ps.emission.rateOverTime.constant);
            }
        }

        // Coleta TODOS os AudioSources de chuva (suporta múltiplos filhos como Chuva, Chuva (1), Chuva (2))
        AudioSource[] sources = (rainAudioSourcesOverride != null && rainAudioSourcesOverride.Length > 0)
            ? rainAudioSourcesOverride
            : (rainRoot != null ? rainRoot.GetComponentsInChildren<AudioSource>(true) : null);

        if (sources != null)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource src = sources[i];
                if (src == null) continue;
                rainAudioSources.Add(src);
                rainBaseVolumes.Add(src.volume);
            }
        }
    }

    private void ApplyRainFactor(float factor)
    {
        float clamped = Mathf.Clamp01(factor);
        for (int i = 0; i < rainParticles.Count; i++)
        {
            ParticleSystem ps = rainParticles[i];
            if (ps == null) continue;

            var emission = ps.emission;
            emission.enabled = clamped > 0.01f;
            if (clamped > 0.01f)
            {
                emission.rateOverTime = rainBaseRates[i] * clamped;
                if (!ps.isPlaying) ps.Play();
            }
        }

        for (int i = 0; i < rainAudioSources.Count; i++)
        {
            AudioSource src = rainAudioSources[i];
            if (src == null) continue;

            src.volume = rainBaseVolumes[i] * clamped;
            if (clamped <= 0.01f)
            {
                if (src.isPlaying) src.Pause();
            }
            else if (!src.isPlaying)
            {
                src.UnPause();
                if (!src.isPlaying) src.Play();
            }
        }
    }

    private float GetLeadingPlayerDistance()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentState == GameFlowManager.GameState.Menu)
            return 0f;

        if (PlayerManager.Instance == null) return 0f;

        float maxDist = 0f;
        List<PlayerController> players = PlayerManager.Instance.GetAllPlayers();
        for (int i = 0; i < players.Count; i++)
        {
            PlayerController p = players[i];
            if (p != null && p.DistanceTravelled > maxDist)
                maxDist = p.DistanceTravelled;
        }
        return maxDist;
    }

    private void EnsureDefaultPhases()
    {
        if (phases != null && phases.Length > 0) return;

        phases = new[]
        {
            new WeatherTimePhase
            {
                phaseName = "Noite Chuvosa",
                skyboxMaterial = RenderSettings.skybox,
                directionalLightColor = new Color(0.58f, 0.68f, 0.90f),
                directionalLightIntensity = 0.80f,
                directionalLightEuler = new Vector3(38f, -30f, 0f),
                ambientColor = new Color(0.24f, 0.28f, 0.38f),
                fogColor = new Color(0.11f, 0.15f, 0.24f),
                fogStartDistance = 75f,
                fogEndDistance = 195f,
                rainIntensity = 1f,
                streetlampIntensity = 1f
            },
            new WeatherTimePhase
            {
                phaseName = "Amanhecer",
                skyboxMaterial = RenderSettings.skybox,
                directionalLightColor = new Color(1.0f, 0.68f, 0.48f),
                directionalLightIntensity = 0.85f,
                directionalLightEuler = new Vector3(18f, -55f, 0f),
                ambientColor = new Color(0.30f, 0.24f, 0.28f),
                fogColor = new Color(0.46f, 0.34f, 0.40f),
                fogStartDistance = 95f,
                fogEndDistance = 225f,
                rainIntensity = 0.25f,
                streetlampIntensity = 0.35f
            },
            new WeatherTimePhase
            {
                phaseName = "Dia Claro",
                skyboxMaterial = RenderSettings.skybox,
                directionalLightColor = new Color(1.0f, 0.96f, 0.88f),
                directionalLightIntensity = 1.25f,
                directionalLightEuler = new Vector3(52f, -35f, 0f),
                ambientColor = new Color(0.42f, 0.48f, 0.56f),
                fogColor = new Color(0.60f, 0.72f, 0.84f),
                fogStartDistance = 115f,
                fogEndDistance = 245f,
                rainIntensity = 0f,
                streetlampIntensity = 0f
            },
            new WeatherTimePhase
            {
                phaseName = "Entardecer",
                skyboxMaterial = RenderSettings.skybox,
                directionalLightColor = new Color(1.0f, 0.52f, 0.28f),
                directionalLightIntensity = 0.90f,
                directionalLightEuler = new Vector3(15f, 45f, 0f),
                ambientColor = new Color(0.32f, 0.20f, 0.22f),
                fogColor = new Color(0.40f, 0.23f, 0.23f),
                fogStartDistance = 90f,
                fogEndDistance = 220f,
                rainIntensity = 0f,
                streetlampIntensity = 0.65f
            },
            new WeatherTimePhase
            {
                phaseName = "Tempestade Nublada",
                skyboxMaterial = RenderSettings.skybox,
                directionalLightColor = new Color(0.55f, 0.62f, 0.72f),
                directionalLightIntensity = 0.50f,
                directionalLightEuler = new Vector3(40f, 15f, 0f),
                ambientColor = new Color(0.18f, 0.21f, 0.26f),
                fogColor = new Color(0.18f, 0.22f, 0.28f),
                fogStartDistance = 65f,
                fogEndDistance = 175f,
                rainIntensity = 1f,
                streetlampIntensity = 1f
            }
        };
    }
}
