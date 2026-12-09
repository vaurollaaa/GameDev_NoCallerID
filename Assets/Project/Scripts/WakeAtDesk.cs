using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WakeAtDesk : MonoBehaviour
{
    [Header("Referensi Scene")]
    public ChairInteract chair;
    public LightSwitch ceilingSwitch;
    public DoorController door;

    [Header("Tampilan")]
    public TMP_FontAsset font;
    public float fontSize = 54f;
    public Color textColor = new Color(0.85f, 0.85f, 0.85f, 1f);

    [Header("Waktu")]
    public float blackHold = 2.2f;
    public float textFadeIn = 0.8f;
    public float fadeOut = 2f;
    public float camRise = 0.5f;

    [Header("Audio")]
    public AudioSource alarm;

    void Start()
    {
        if (!GameState.WakeAtDesk) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        CanvasGroup black = BuildOverlay(out TMP_Text label);
        black.alpha = 1f;
        label.alpha = 0f;

        yield return null;

        GameState.WakeAtDesk = false;

        if (door) door.MoveTo(0f, 0.01f);
        if (ceilingSwitch) ceilingSwitch.SetOn(true);
        if (chair) chair.ForceSit();

        Camera cam = Camera.main;
        Vector3 camEnd = cam ? cam.transform.localPosition : Vector3.zero;
        if (cam) cam.transform.localPosition = camEnd + Vector3.down * camRise;

        if (alarm) alarm.Play();

        for (float t = 0f; t < textFadeIn; t += Time.deltaTime)
        {
            label.alpha = t / textFadeIn;
            yield return null;
        }
        label.alpha = 1f;

        yield return new WaitForSeconds(blackHold);
        if (alarm) alarm.Stop();

        for (float t = 0f; t < fadeOut; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / fadeOut);
            black.alpha = 1f - k;
            label.alpha = 1f - k;
            if (cam) cam.transform.localPosition = Vector3.Lerp(camEnd + Vector3.down * camRise, camEnd, k);
            yield return null;
        }

        if (cam) cam.transform.localPosition = camEnd;
        Destroy(black.transform.root.gameObject);
    }

    CanvasGroup BuildOverlay(out TMP_Text label)
    {
        var canvasObj = new GameObject("WakeOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = Color.black;

        var textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(canvasObj.transform, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        label = textObj.GetComponent<TMP_Text>();
        if (font) label.font = font;
        label.fontSize = fontSize;
        label.color = textColor;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = Loc.Language == Loc.English ? "...just a dream?" : "...hanya mimpi?";

        return canvasObj.GetComponent<CanvasGroup>();
    }
}