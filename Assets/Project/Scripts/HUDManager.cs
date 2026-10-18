using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance;

    [Header("Grup")]
    public GameObject hudExplore;
    public GameObject hudSeated;
    public GameObject panelResult;

    [Header("Explore")]
    public TMP_Text objectiveText;

    [Header("Seated")]
    public Image[] shieldIcons;
    public TMP_Text scoreText;
    public Color shieldOn = new Color(0.3f, 0.85f, 1f, 1f);
    public Color shieldOff = new Color(0.25f, 0.25f, 0.25f, 0.6f);

    [Header("Result")]
    public TMP_Text resultTitle;
    public TMP_Text resultScore;
    public TMP_Text resultShield;
    public TMP_Text resultTip;

    [Header("Scene")]
    public string menuSceneName = "MainMenu";

    Coroutine objectiveRoutine;

    void Start()
    {
        ShowObjective("Masuk ke kios.", 6f);
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        ShowExplore();
        if (objectiveText) objectiveText.gameObject.SetActive(false);
    }

    // ---------- Mode HUD ----------
    public void ShowExplore()
    {
        hudExplore.SetActive(true);
        hudSeated.SetActive(false);
        panelResult.SetActive(false);
    }

    public void ShowSeated()
    {
        hudExplore.SetActive(false);
        hudSeated.SetActive(true);
        panelResult.SetActive(false);
        SetScore(0);
        SetShields(3);
    }

    // ---------- Isi HUD ----------
    public void SetScore(int score)
    {
        if (scoreText) scoreText.text = "Skor: " + score;
    }

    public void SetShields(int count)
    {
        for (int i = 0; i < shieldIcons.Length; i++)
            shieldIcons[i].color = i < count ? shieldOn : shieldOff;
    }

    public void ShowObjective(string text, float duration = 5f)
    {
        if (objectiveRoutine != null) StopCoroutine(objectiveRoutine);
        objectiveRoutine = StartCoroutine(ObjectiveRoutine(text, duration));
    }

    IEnumerator ObjectiveRoutine(string text, float duration)
    {
        objectiveText.text = text;
        objectiveText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        objectiveText.gameObject.SetActive(false);
    }

    // ---------- Hasil ----------
    public void ShowResult(bool win, int score, int shields, string tip)
    {
        hudSeated.SetActive(false);
        panelResult.SetActive(true);

        resultTitle.text = win ? "MENANG" : "KALAH";
        resultScore.text = "Skor: " + score;
        resultShield.text = "Perisai tersisa: " + shields;
        resultTip.text = tip;
        resultTitle.alignment = TextAlignmentOptions.Center;
        resultScore.alignment = TextAlignmentOptions.Center;
        resultShield.alignment = TextAlignmentOptions.Center;
        resultTip.alignment = TextAlignmentOptions.Center;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnReplay()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }

    // ---------- Tes cepat dari Inspector (Play mode) ----------
    [ContextMenu("Test Seated")] void TestSeated() { ShowSeated(); }
    [ContextMenu("Test Lose 1")] void TestLose1() { SetShields(2); SetScore(10); }
    [ContextMenu("Test Menang")] void TestWin() { ShowResult(true, 30, 2, "Jangan pernah berikan OTP."); }
    [ContextMenu("Test Kalah")] void TestLose() { ShowResult(false, 10, 0, "Verifikasi lewat nomor resmi."); }
}