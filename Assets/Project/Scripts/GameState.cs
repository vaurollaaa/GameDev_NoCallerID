using System.Collections.Generic;
using UnityEngine;

public static class GameState
{
    public const int MaxShield = 3;
    public const int TotalNights = 3;
    static readonly int[] callsPerNight = { 3, 1, 1 };
    const string ProgressKey = "NoCallerID.Progress.v1";

    [System.Serializable]
    sealed class ProgressData
    {
        public int night;
        public int highestUnlockedNight;
        public int shield;
        public int score;
        public int correct;
        public int dreamsThisNight;
        public bool expeditionDone;
        public bool wakeAtDesk;
        public bool resumeNextNight;
        public bool nightMarked;
        public int scoreAtNightStart;
        public int correctAtNightStart;
        public int historyAtNightStart;
        public List<CallRecord> history;
    }

    public static int Night = 1;
    public static int HighestUnlockedNight = 1;
    public static int Shield = MaxShield;
    public static int Score;
    public static int Correct;
    public static int DreamsThisNight;
    public static bool ExpeditionDone;
    public static bool WakeAtDesk;
    public static bool ResumeNextNight;   // true = scene gameplay dimuat dari ResultScene untuk memulai malam berikutnya
    public static readonly List<CallRecord> History = new List<CallRecord>();

    static bool nightMarked;
    static int scoreAtNightStart;
    static int correctAtNightStart;
    static int historyAtNightStart;

    public static int NightCorrect => Correct - correctAtNightStart;
    public static bool IsLastNight => Night >= TotalNights;
    public static bool HasSavedProgress => PlayerPrefs.HasKey(ProgressKey);
    public static int CallCount => callsPerNight[Night - 1];
    public static int TotalCallCount
    {
        get
        {
            int total = 0;
            foreach (int count in callsPerNight) total += count;
            return total;
        }
    }

    public static bool CallsCompletedThrough(int exclusiveCallIndex)
    {
        if (exclusiveCallIndex < 0 || History.Count < exclusiveCallIndex)
            return false;

        for (int i = 0; i < exclusiveCallIndex; i++)
            if (History[i].index != i)
                return false;

        return true;
    }

    public static int FirstCallIndex => FirstCallIndexFor(Night);

    static int FirstCallIndexFor(int night)
    {
        int n = 0;
        for (int i = 0; i < night - 1; i++) n += callsPerNight[i];
        return n;
    }

    public static void NewGame()
    {
        ClearSavedProgress();
        Night = 1;
        HighestUnlockedNight = 1;
        Shield = MaxShield;
        Score = 0;
        Correct = 0;
        DreamsThisNight = 0;
        ExpeditionDone = false;
        WakeAtDesk = false;
        ResumeNextNight = false;
        History.Clear();
        nightMarked = false;
        scoreAtNightStart = 0;
        correctAtNightStart = 0;
        historyAtNightStart = 0;
    }

    public static void SaveProgress()
    {
        ProgressData data = new ProgressData
        {
            night = Night,
            highestUnlockedNight = Mathf.Max(HighestUnlockedNight, Night),
            shield = Shield,
            score = Score,
            correct = Correct,
            dreamsThisNight = DreamsThisNight,
            expeditionDone = ExpeditionDone,
            wakeAtDesk = WakeAtDesk,
            resumeNextNight = ResumeNextNight,
            nightMarked = nightMarked,
            scoreAtNightStart = scoreAtNightStart,
            correctAtNightStart = correctAtNightStart,
            historyAtNightStart = historyAtNightStart,
            history = new List<CallRecord>(History)
        };

        PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static bool LoadProgress()
    {
        if (!HasSavedProgress) return false;

        ProgressData data = JsonUtility.FromJson<ProgressData>(PlayerPrefs.GetString(ProgressKey));
        if (data == null || data.night < 1 || data.night > TotalNights
            || (data.highestUnlockedNight != 0 && (data.highestUnlockedNight < data.night || data.highestUnlockedNight > TotalNights))
            || data.shield < 0 || data.shield > MaxShield
            || data.score < 0 || data.correct < 0
            || data.dreamsThisNight < 0
            || data.history == null || data.history.Count < FirstCallIndexFor(data.night)
            || data.history.Count > TotalCallCount
            || data.historyAtNightStart < 0 || data.historyAtNightStart > data.history.Count)
        {
            Debug.LogWarning("Saved game progress is invalid and has been cleared.");
            ClearSavedProgress();
            return false;
        }

        for (int i = 0; i < data.history.Count; i++)
        {
            if (data.history[i].index == i) continue;
            Debug.LogWarning("Saved game call history is invalid and has been cleared.");
            ClearSavedProgress();
            return false;
        }

        Night = data.night;
        HighestUnlockedNight = data.highestUnlockedNight == 0 ? data.night : data.highestUnlockedNight;
        Shield = data.shield;
        Score = data.score;
        Correct = data.correct;
        DreamsThisNight = data.dreamsThisNight;
        ExpeditionDone = data.expeditionDone;
        WakeAtDesk = data.wakeAtDesk;
        ResumeNextNight = data.resumeNextNight;
        nightMarked = data.nightMarked;
        scoreAtNightStart = data.scoreAtNightStart;
        correctAtNightStart = data.correctAtNightStart;
        historyAtNightStart = data.historyAtNightStart;
        History.Clear();
        History.AddRange(data.history);
        return true;
    }

    public static bool LoadProgressForNight(int selectedNight)
    {
        if (selectedNight < 1 || selectedNight > TotalNights || !LoadProgress())
            return false;

        if (selectedNight > HighestUnlockedNight)
            return false;

        if (selectedNight != Night)
        {
            int firstCall = FirstCallIndexFor(selectedNight);
            if (History.Count > firstCall)
                History.RemoveRange(firstCall, History.Count - firstCall);
            while (History.Count < firstCall)
                History.Add(new CallRecord { index = History.Count });

            DreamsThisNight = 0;
            ExpeditionDone = false;
            WakeAtDesk = false;
            ResumeNextNight = selectedNight > 1;
            nightMarked = false;
            scoreAtNightStart = Score;
            correctAtNightStart = Correct;
            historyAtNightStart = History.Count;
        }

        Night = selectedNight;
        HighestUnlockedNight = Mathf.Max(HighestUnlockedNight, selectedNight);
        SaveProgress();
        return true;
    }

    public static void ClearSavedProgress()
    {
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }

    public static void MarkNightStartOnce()
    {
        if (nightMarked) return;
        nightMarked = true;
        scoreAtNightStart = Score;
        correctAtNightStart = Correct;
        historyAtNightStart = History.Count;
    }

    public static void RegisterDream()
    {
        DreamsThisNight++;
        WakeAtDesk = true;
        Score = scoreAtNightStart;
        Correct = correctAtNightStart;
        Shield = MaxShield;
        if (History.Count > historyAtNightStart)
            History.RemoveRange(historyAtNightStart, History.Count - historyAtNightStart);
    }

    public static void NextNight()
    {
        Night++;
        HighestUnlockedNight = Mathf.Max(HighestUnlockedNight, Night);
        DreamsThisNight = 0;
        nightMarked = false;
    }
}
