using System.Collections.Generic;
using UnityEngine;

public class PlayerPrefsManager : MonoBehaviour
{
    public int mouseSensitivity = 2;
    public float volume = 1;

    public AudioListener listener;

    public static PlayerPrefsManager instance;

    private void Awake()
    {
        if (instance == null) instance = this;
        else if (instance != this) Destroy(gameObject);

        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("vol");
    }

    public void UpdateMouseSensitivity(int sens)
    {
        mouseSensitivity = sens;
        PlayerPrefs.SetInt("sens", sens);
    }

    public void UpdateVolume(float vol)
    {
        volume = vol;
        PlayerPrefs.SetFloat("vol", vol);
    }
}
