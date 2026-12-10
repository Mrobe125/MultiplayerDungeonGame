
using UnityEngine;

public class PanelToggle : MonoBehaviour
{
    [Header("Panel Reference")]
    [SerializeField] private GameObject panel;

    public void TogglePanel()
    {
        if (panel == null)
        {
            Debug.LogWarning("Panel reference is missing!");
            return;
        }

        panel.SetActive(!panel.activeSelf);
    }

    public void OpenPanel()
    {
        if (panel != null)
            panel.SetActive(true);
    }

    public void ClosePanel()
    {
        if (panel != null)
            panel.SetActive(false);
    }
}
