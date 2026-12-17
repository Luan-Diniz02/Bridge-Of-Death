using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// Single Responsibility: Gerencia apenas configurações de áudio
/// Open/Closed: Pode ser estendido sem modificar o código
/// </summary>
public class AudioSettingsManager : MonoBehaviour, ISettingsManager
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider audioVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    
    private SettingsDataManager dataManager;
    private const string AUDIO_PARAM = "AudioVolume";
    private const string MUSIC_PARAM = "MusicVolume";
    private float originalAudioVolume;
    
    public void SetDataManager(SettingsDataManager manager)
    {
        dataManager = manager;
    }
    
    public void Initialize()
    {
        if (audioVolumeSlider != null)
            audioVolumeSlider.onValueChanged.AddListener(SetAudioVolume);
            
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        
        // Salva o volume original de AudioVolume
        if (audioMixer != null)
        {
            audioMixer.GetFloat(AUDIO_PARAM, out originalAudioVolume);
        }
    }
    
    public void LoadSettings()
    {
        if (dataManager == null) return;
        
        float audioVolume = dataManager.GetAudioVolume();
        if (audioVolumeSlider != null)
        {
            audioVolumeSlider.value = audioVolume;
        }
        SetAudioVolume(audioVolume);
        
        float musicVolume = dataManager.GetMusicVolume();
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.value = musicVolume;
        }
        SetMusicVolume(musicVolume);
    }
    
    public void SaveSettings()
    {
        if (dataManager == null) return;
        
        if (audioVolumeSlider != null)
            dataManager.SetAudioVolume(audioVolumeSlider.value);
            
        if (musicVolumeSlider != null)
            dataManager.SetMusicVolume(musicVolumeSlider.value);
    }
    
    public void SetAudioVolume(float volume)
    {
        float dB = volume > 0 ? 20f * Mathf.Log10(volume) : -80f;
        originalAudioVolume = dB;

        if (audioMixer != null)
        {
            audioMixer.SetFloat(AUDIO_PARAM, dB);
        }
        
        if (dataManager != null)
            dataManager.SetAudioVolume(volume);
    }
    
    public void SetMusicVolume(float volume)
    {
        if (audioMixer != null)
        {
            float dB = volume > 0 ? 20f * Mathf.Log10(volume) : -80f;
            audioMixer.SetFloat(MUSIC_PARAM, dB);
        }
        
        if (dataManager != null)
            dataManager.SetMusicVolume(volume);
    }
    
    /// <summary>
    /// Silencia todos os sons do grupo AudioVolume (usado no menu)
    /// </summary>
    public void MuteGameplaySounds()
    {
        if (audioMixer != null)
        {
            audioMixer.SetFloat(AUDIO_PARAM, -80f);
        }
    }
    
    /// <summary>
    /// Restaura o volume salvo dos sons de gameplay (nunca restaura o -80 dB do mute temporário)
    /// </summary>
    public void UnmuteGameplaySounds()
    {
        if (audioMixer == null) return;

        float targetDb = originalAudioVolume;
        if (dataManager != null)
        {
            float savedVolume = dataManager.GetAudioVolume();
            targetDb = savedVolume > 0f ? 20f * Mathf.Log10(savedVolume) : -80f;
            originalAudioVolume = targetDb;
        }
        else if (targetDb <= -79f)
        {
            targetDb = 0f;
        }

        audioMixer.SetFloat(AUDIO_PARAM, targetDb);
    }
}
