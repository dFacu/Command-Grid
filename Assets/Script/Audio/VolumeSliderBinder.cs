using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Conecta sliders de UI de Música y Efectos con AudioManager manteniendo su valor sincronizado.
/// </summary>
public class VolumeSliderBinder : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TextMeshProUGUI musicValueText;
    [SerializeField] private TextMeshProUGUI sfxValueText;

    private void OnEnable()
    {
        RefreshFromManager();

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
    }

    private void Start()
    {
        RefreshFromManager();
    }

    public void RefreshFromManager()
    {
        float m = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : PlayerPrefs.GetFloat("CommandGrid_MusicVol", 0.45f);
        float s = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : PlayerPrefs.GetFloat("CommandGrid_SfxVol", 0.75f);

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(m);

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(s);

        UpdateLabels(m, s);
    }

    private void OnMusicChanged(float val)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetMusicVolume(val);
        else
            PlayerPrefs.SetFloat("CommandGrid_MusicVol", Mathf.Clamp01(val));

        UpdateLabels(val, sfxSlider != null ? sfxSlider.value : 0.75f);
    }

    private void OnSfxChanged(float val)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetSfxVolume(val);
        else
            PlayerPrefs.SetFloat("CommandGrid_SfxVol", Mathf.Clamp01(val));

        UpdateLabels(musicSlider != null ? musicSlider.value : 0.45f, val);
    }

    private void UpdateLabels(float music, float sfx)
    {
        if (musicValueText != null)
            musicValueText.text = $"{Mathf.RoundToInt(music * 100f)}%";

        if (sfxValueText != null)
            sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
    }
}
