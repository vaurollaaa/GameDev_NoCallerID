using System.Collections.Generic;

public static class GameState
{
    public const int MaxShield = 3;
    public const int TotalNights = 3;
    static readonly int[] callsPerNight = { 3, 1, 1 };

    public static int Night = 1;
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

    public static int FirstCallIndex
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Night - 1; i++) n += callsPerNight[i];
            return n;
        }
    }

    public static void NewGame()
    {
        Night = 1;
        Shield = MaxShield;
        Score = 0;
        Correct = 0;
        DreamsThisNight = 0;
        ExpeditionDone = false;
        WakeAtDesk = false;
        ResumeNextNight = false;
        History.Clear();
        nightMarked = false;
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
        DreamsThisNight = 0;
        nightMarked = false;
    }
}