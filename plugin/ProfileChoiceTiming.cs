#if SOLOSTONE_PERF || MATCH_TESTS
using System;
using System.Diagnostics;
using System.Globalization;

// Opt-in only. The synchronous settings path starts and finishes on the UI thread.
// A purchase worker must never contribute its own save timings to a UI sample.
internal static class ProfileChoiceTiming
{
    private struct Sample
    {
        internal bool Difficulty;
        internal long Start, Snapshot, Commit, Persist, Published, Ready, Frame;
    }

    [ThreadStatic] private static Sample current;
    private static readonly Sample[] samples = new Sample[256];
    private static int next, count, awaitingFrame;

    internal static void Begin(bool difficulty) =>
        current = new Sample { Difficulty = difficulty, Start = Stopwatch.GetTimestamp() };

    internal static void MarkSnapshot() { if (current.Start != 0) current.Snapshot = Stopwatch.GetTimestamp(); }
    internal static void MarkCommit() { if (current.Start != 0) current.Commit = Stopwatch.GetTimestamp(); }
    internal static void MarkPersist() { if (current.Start != 0) current.Persist = Stopwatch.GetTimestamp(); }
    internal static void MarkPublished() { if (current.Start != 0) current.Published = Stopwatch.GetTimestamp(); }

    internal static void Ready()
    {
        if (current.Start == 0) return;
        current.Ready = Stopwatch.GetTimestamp();
        samples[next] = current;
        current = default;
        next = (next + 1) % samples.Length;
        count = Math.Min(count + 1, samples.Length);
        awaitingFrame = Math.Min(awaitingFrame + 1, samples.Length);
    }

    internal static void FrameEnded()
    {
        current = default; // Discard a failed choice that never reached Ready.
        if (awaitingFrame == 0) return;
        long now = Stopwatch.GetTimestamp();
        while (awaitingFrame > 0)
        {
            samples[(next + samples.Length - awaitingFrame) % samples.Length].Frame = now;
            awaitingFrame--;
        }
    }

    // Emit only numeric durations and the setting type. An unchanged choice has no publish time.
    internal static void Report(Action<string> log)
    {
        string Ms(long from, long to) => from == 0 || to == 0 ? "na" :
            ((to - from) * 1000.0 / Stopwatch.Frequency).ToString("F3", CultureInfo.InvariantCulture);
        for (int i = count; i > 0; i--)
        {
            var s = samples[(next + samples.Length - i) % samples.Length];
            log("PROFILE_CHOICE_MS kind=" + (s.Difficulty ? "difficulty" : "pace")
                + " snapshot=" + Ms(s.Snapshot, s.Commit) + " prepare=" + Ms(s.Commit, s.Persist)
                + " persist=" + Ms(s.Persist, s.Published) + " publishedAt=" + Ms(s.Start, s.Published)
                + " readyAt=" + Ms(s.Start, s.Ready) + " frameEndAt=" + Ms(s.Start, s.Frame));
        }
    }
}
#endif
