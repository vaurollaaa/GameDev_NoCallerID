using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class RedFlagDialog : MonoBehaviour
{
    public const int FlagPoints = 3;
    public const int WrongTapPenalty = 1;
    const float FeedbackSeconds = 1.4f;
    const string FoundColor = "#FF6B6B";
    const string MissedColor = "#E8C15A";
    static readonly Color HintColor = new Color32(190, 210, 185, 255);
    static readonly Color HitColor = new Color32(255, 120, 120, 255);
    static readonly Color MissColor = new Color32(170, 170, 170, 255);
    static readonly Regex FlagPattern = new Regex(@"\[(.+?)\]");

    TMP_Text dialog;
    TMP_Text counter;
    Action<int> onPoints;
    string source = "";
    bool[] found = new bool[0];
    readonly HashSet<int> wrongWords = new HashSet<int>();
    bool active;
    bool revealed;
    int hintIndex = -1;
    string feedback;
    Color feedbackColor;
    float feedbackUntil;

    public int Found => Array.FindAll(found, f => f).Length;
    public int Total => found.Length;

    public static string Plain(string text) => FlagPattern.Replace(text ?? "", "$1");

    public void Init(TMP_Text dialogText, TMP_Text counterText, Action<int> pointsChanged)
    {
        dialog = dialogText;
        counter = counterText;
        onPoints = pointsChanged;
        counter.gameObject.SetActive(false);
    }

    public void Begin(string text)
    {
        source = text ?? "";
        found = new bool[FlagPattern.Matches(source).Count];
        wrongWords.Clear();
        active = true;
        revealed = false;
        hintIndex = -1;
        feedbackUntil = 0f;
        counter.gameObject.SetActive(true);
        Render();
    }

    public void HintOne()
    {
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i]) continue;
            hintIndex = i;
            break;
        }
        Render();
    }

    public void SetSource(string text)
    {
        source = text ?? "";
        int count = FlagPattern.Matches(source).Count;
        if (count != found.Length) Array.Resize(ref found, count);
        wrongWords.Clear();
        Render();
    }

    public void End(bool reveal)
    {
        active = false;
        revealed = reveal;
        counter.gameObject.SetActive(false);
        Render();
    }

    public void Render()
    {
        int index = 0;
        dialog.text = FlagPattern.Replace(source, match => Mark(match.Groups[1].Value, index++));
        UpdateCounter();
    }

    string Mark(string phrase, int index)
    {
        if (found[index]) return $"<link=\"f{index}\"><color={FoundColor}><u>{phrase}</u></color></link>";
        if (index == hintIndex && !revealed) return $"<link=\"f{index}\"><color={MissedColor}><u>{phrase}</u></color></link>";
        if (revealed) return $"<color={MissedColor}><u>{phrase}</u></color>";
        return $"<link=\"f{index}\">{phrase}</link>";
    }

    void Update()
    {
        if (!active || Time.timeScale == 0f) return;
        if (feedbackUntil > 0f && Time.unscaledTime > feedbackUntil)
        {
            feedbackUntil = 0f;
            UpdateCounter();
        }

        Pointer pointer = Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame)
            HandleTap(pointer.position.ReadValue());
    }

    void HandleTap(Vector2 position)
    {
        Camera cam = CanvasCamera();
        int link = TMP_TextUtilities.FindIntersectingLink(dialog, position, cam);
        if (link >= 0)
        {
            int index = int.Parse(dialog.textInfo.linkInfo[link].GetLinkID().Substring(1));
            if (found[index]) return;
            found[index] = true;
            Flash(Loc.T("flags.hit", FlagPoints), HitColor);
            Render();
            onPoints(FlagPoints);
            return;
        }

        int word = TMP_TextUtilities.FindIntersectingWord(dialog, position, cam);
        if (word < 0 || !wrongWords.Add(word)) return;
        Flash(Loc.T("flags.miss", WrongTapPenalty), MissColor);
        onPoints(-WrongTapPenalty);
    }

    Camera CanvasCamera()
    {
        Canvas canvas = dialog.canvas;
        return canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
    }

    void Flash(string message, Color color)
    {
        feedback = message;
        feedbackColor = color;
        feedbackUntil = Time.unscaledTime + FeedbackSeconds;
        UpdateCounter();
    }

    void UpdateCounter()
    {
        if (!counter) return;
        if (feedbackUntil > 0f)
        {
            counter.text = feedback;
            counter.color = feedbackColor;
            return;
        }
        counter.color = HintColor;
        counter.text = Found > 0 ? Loc.T("flags.found", Found) : Loc.T("flags.hint");
    }

    public string Summary()
    {
        return Total > 0 ? Loc.T("flags.summary", Found, Total) : Loc.T("flags.none");
    }
}