using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenu : MonoBehaviour
{
    public GameObject panelHowTo;
    public string gameSceneName = "NoCallerID";

    [Header("Efek judul (opsional)")]
    public TMP_Text title;
    public Color titleColor = new Color(0.91f, 0.91f, 0.91f);
    public Color flickerColor = new Color(0.45f, 0.1f, 0.1f);

    float nextFlicker;
    float flickerEnd;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (panelHowTo) panelHowTo.SetActive(false);
        nextFlicker = Time.time + Random.Range(2f, 5f);
    }

    void Update()
    {
        if (title == null) return;

        if (Time.time >= nextFlicker)
        {
            flickerEnd = Time.time + Random.Range(0.08f, 0.25f);
            nextFlicker = Time.time + Random.Range(2f, 6f);
        }
        title.color = Time.time < flickerEnd && Random.value > 0.3f ? flickerColor : titleColor;
    }

    public void OnPlay() => SceneManager.LoadScene(gameSceneName);
    public void OnHowTo() => panelHowTo.SetActive(true);
    public void OnCloseHowTo() => panelHowTo.SetActive(false);

    public void OnQuit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}