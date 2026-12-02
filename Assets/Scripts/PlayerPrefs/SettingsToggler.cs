using UnityEngine;

public class SettingsToggler : MonoBehaviour
{
    public bool isInSettings;
    public GameObject settingsMenu;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleSettings(!isInSettings);
        }

        settingsMenu.SetActive(isInSettings);
    }

    public void ToggleSettings(bool toggle)
    {
        isInSettings = toggle;
    }
}
