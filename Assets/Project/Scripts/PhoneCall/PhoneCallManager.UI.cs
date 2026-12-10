using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class PhoneCallManager : MonoBehaviour
{
    static string CallText(int index, string field, string inspectorValue)
    {
        string key = $"call.{index}.{field}";
        return Loc.Has(key) ? Loc.T(key) : inspectorValue;
    }

    public static string CallerFor(int index)
    {
        if (cachedCalls == null || index < 0 || index >= cachedCalls.Length) return Loc.T("call.unknownCaller");
        string name = CallText(index, "caller", cachedCalls[index].callerName);
        return string.IsNullOrWhiteSpace(name) ? Loc.T("call.unknownCaller") : name.ToUpperInvariant();
    }

    public static string LessonFor(int index)
    {
        if (cachedCalls == null || index < 0 || index >= cachedCalls.Length) return "";
        return Lesson(TipOf(index, 0, true));
    }

    static string TipOf(int index, int pick, bool correct)
    {
        CallData call = cachedCalls[index];
        if (correct) return CallText(index, "tipCorrect", call.tipCorrect);
        string specific = pick == 0 ? CallText(index, "tipGiveWrong", call.tipGiveWrong)
                        : pick == 1 ? CallText(index, "tipVerifyWrong", call.tipVerifyWrong)
                        : CallText(index, "tipCloseWrong", call.tipCloseWrong);
        return string.IsNullOrEmpty(specific) ? CallText(index, "tipWrong", call.tipWrong) : specific;
    }

    string CallerLabel(int index) => CallerFor(index);

    string TipFor(int index, int pick, bool correct) => TipOf(index, pick, correct);

    string TipWithFlags(string tip) => tip + "\n<size=80%>" + redFlags.Summary() + "</size>";

    void RefreshCallTexts()
    {
        if (currentCall < 0 || !panelCall || !panelCall.activeSelf) return;
        callerText.text = CallerLabel(currentCall);
        SetButtonLabels(currentCall);
        if (choosing)
        {
            redFlags.SetSource(CallText(currentCall, "dialog", calls[currentCall].dialog));
            return;
        }
        if (choice < 0 || !tipText.gameObject.activeSelf) return;
        bool correct = history.Count > 0 && history[history.Count - 1].correct;
        lastTip = TipFor(currentCall, choice, correct);
        tipText.text = TipWithFlags(lastTip);
    }

    void ApplyCallUiStyle()
    {
        if (!panelCall) return;

        if (callFont)
        {
            foreach (TMP_Text text in panelCall.GetComponentsInChildren<TMP_Text>(true))
                text.font = callFont;
        }

        Image panelImage = panelCall.GetComponent<Image>();
        if (panelImage)
        {
            panelImage.color = CallPanelColor;
            panelImage.raycastTarget = false;

            Outline outline = panelCall.GetComponent<Outline>();
            if (!outline) outline = panelCall.AddComponent<Outline>();
            outline.effectColor = new Color(0.42f, 0.46f, 0.52f, 0.9f);
            outline.effectDistance = new Vector2(2f, 2f);
            outline.useGraphicAlpha = false;

            Shadow shadow = panelCall.GetComponent<Shadow>();
            if (!shadow) shadow = panelCall.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -9f);
            shadow.useGraphicAlpha = true;
        }

        if (callerText)
        {
            if (callerFont) callerText.font = callerFont;
            callerText.color = new Color32(217, 166, 126, 255);
            callerText.alignment = TextAlignmentOptions.Center;
            callerText.fontSize = 38f;
            callerText.enableAutoSizing = true;
            callerText.fontSizeMin = 28f;
            callerText.fontSizeMax = 40f;
            callerText.characterSpacing = 2f;
            callerText.fontStyle = FontStyles.Bold;
            callerText.textWrappingMode = TextWrappingModes.NoWrap;
            SetCallElementLayout(callerText.rectTransform, new Vector2(780f, 60f), new Vector2(0f, 265f));
        }

        if (dialogText)
        {
            dialogText.color = new Color32(238, 232, 218, 255);
            dialogText.alignment = TextAlignmentOptions.MidlineLeft;
            dialogText.fontSize = 34f;
            dialogText.enableAutoSizing = true;
            dialogText.fontSizeMin = 26f;
            dialogText.fontSizeMax = 34f;
            dialogText.characterSpacing = 0f;
            dialogText.margin = new Vector4(30f, 18f, 30f, 18f);
            dialogText.textWrappingMode = TextWrappingModes.Normal;
            SetCallElementLayout(dialogText.rectTransform, new Vector2(800f, 190f), new Vector2(0f, 105f));
        }

        if (tipText)
        {
            tipText.color = new Color32(190, 210, 185, 255);
            tipText.alignment = TextAlignmentOptions.MidlineLeft;
            tipText.fontSize = 26f;
            tipText.enableAutoSizing = true;
            tipText.fontSizeMin = 21f;
            tipText.fontSizeMax = 27f;
            tipText.margin = new Vector4(24f, 12f, 24f, 12f);
            tipText.textWrappingMode = TextWrappingModes.Normal;
            SetCallElementLayout(tipText.rectTransform, new Vector2(800f, 100f), new Vector2(0f, -160f));
        }

        SetCallDecoration("CallMessageBacking", new Vector2(820f, 210f), new Vector2(0f, 105f),
            new Color32(24, 29, 35, 255));
        SetCallDecoration("CallTipBacking", new Vector2(820f, 110f), new Vector2(0f, -160f),
            new Color32(28, 37, 34, 255));

        StyleCallButton(btnGive, new Vector2(-275f, -45f));
        StyleCallButton(btnVerify, new Vector2(0f, -45f));
        StyleCallButton(btnClose, new Vector2(275f, -45f));
        if (btnContinue)
        {
            SetCallElementLayout(btnContinue.GetComponent<RectTransform>(), new Vector2(280f, 62f), new Vector2(0f, -263f));
            if (btnContinue.image) btnContinue.image.color = new Color32(58, 68, 80, 255);
            foreach (TMP_Text label in btnContinue.GetComponentsInChildren<TMP_Text>(true))
                label.color = Color.white;
        }
    }

    void SetCallElementLayout(RectTransform rect, Vector2 size, Vector2 position)
    {
        if (!rect) return;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    void SetCallDecoration(string objectName, Vector2 size, Vector2 position, Color color)
    {
        Transform existing = panelCall.transform.Find(objectName);
        GameObject decoration = existing
            ? existing.gameObject
            : new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        RectTransform rect = decoration.GetComponent<RectTransform>();
        if (!existing) rect.SetParent(panelCall.transform, false);
        SetCallElementLayout(rect, size, position);

        Image image = decoration.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        rect.SetAsFirstSibling();
    }

    void StyleCallButton(Button button, Vector2 position)
    {
        if (!button) return;
        SetCallElementLayout(button.GetComponent<RectTransform>(), new Vector2(240f, 72f), position);
        if (button.image) button.image.color = CallButtonColor;

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            label.color = new Color32(232, 229, 219, 255);
            label.fontSize = 26f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 28f;
        }
    }

    static void SetButtonLabel(Button button, string custom, ref string cache)
    {
        if (!button) return;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (!label) return;
        if (cache == null) cache = label.text;
        if (!string.IsNullOrWhiteSpace(custom)) label.text = custom;
        else label.text = SceneTextLocalizer.Localized(label) ?? cache;
    }

    void SetButtonLabels(int index)
    {
        CallData call = calls[index];
        string give = Loc.Language == Loc.English ? call.giveLabelEn : call.giveLabel;
        SetButtonLabel(btnGive, CallText(index, "btnGive", give), ref defaultGiveLabel);
        SetButtonLabel(btnVerify, CallText(index, "btnVerify", null), ref defaultVerifyLabel);
        SetButtonLabel(btnClose, CallText(index, "btnClose", null), ref defaultCloseLabel);
    }

    TMP_Text CreateFlagCounter()
    {
        var go = new GameObject("FlagCounter", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(panelCall.transform, false);
        TMP_Text counter = go.GetComponent<TMP_Text>();
        if (callFont) counter.font = callFont;
        counter.fontSize = 26f;
        counter.alignment = TextAlignmentOptions.Center;
        counter.raycastTarget = false;
        SetCallElementLayout(counter.rectTransform, new Vector2(800f, 100f), new Vector2(0f, -160f));
        return counter;
    }
}
