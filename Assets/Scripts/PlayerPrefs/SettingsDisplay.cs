using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsDisplay : MonoBehaviour
{
    [Header("Settings Menu")]
    public TextMeshProUGUI mouseText;
    public TextMeshProUGUI volumeText;
    public GameObject postProcessing;
    public Slider mouseSlider;
    public Slider volSlider;
    public TMP_Dropdown dropdown;

    private void OnEnable()
    {
        postProcessing = GameObject.FindGameObjectWithTag("PP");
    }

    private void Start()
    {
        UpdateMouseSensitivityUI(PlayerPrefs.GetInt("sens", 2));
        UpdateVolumeUI(PlayerPrefs.GetFloat("vol", 1));
        OnChangePostProcessing(PlayerPrefs.GetInt("pp", 0));

        mouseSlider.value = PlayerPrefs.GetInt("sens", 2);
        volSlider.value = PlayerPrefs.GetFloat("vol", 1);
        dropdown.value = PlayerPrefs.GetInt("pp", 0);

        DontDestroyOnLoad(postProcessing);
    }

    #region Settings

    public void UpdateMouseSensitivityUI(float value)
    {
        if (value == 3)
        {
            mouseText.text = "High";
        }
        else if (value == 2)
        {
            mouseText.text = "Medium";
        }
        else
        {
            mouseText.text = "Low";
        }

        PlayerPrefsManager.instance.UpdateMouseSensitivity((int)value);
    }

    public void UpdateVolumeUI(float value)
    {
        volumeText.text = (value * 100).ToString("0.0") + "%";
        PlayerPrefsManager.instance.UpdateVolume(value);
    }

    public void OnChangePostProcessing(int value)
    {
        postProcessing.SetActive(value == 0);
        PlayerPrefs.SetInt("pp", value);
    }

    #endregion 
}
