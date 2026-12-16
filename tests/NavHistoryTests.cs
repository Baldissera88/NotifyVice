namespace NotifyVice.Tests
{
    using System;

    public static class NavHistoryTests
    {
        public static void Run()
        {
            NavHistory h = new NavHistory();
            T.Check(!h.CanBack && !h.CanForward && h.Current == null, "empty history");
            T.Check(h.Back() == null && h.Forward() == null, "nothing to go to");
            h.Push(new NavEntry(0, null));
            h.Push(new NavEntry(0, null));
            T.Equal(1, h.Count, "the same place twice is kept once");
            h.Push(new NavEntry(1, null));
            h.Push(new NavEntry(2, "s1"));
            h.Push(new NavEntry(2, "s2"));
            T.Equal(4, h.Count, "four places");
            T.Check(h.CanBack && !h.CanForward, "at the end: back only");
            NavEntry e = h.Back();
            T.Check(e.Tab == 2 && e.ScriptId == "s1", "back to the first message");
            e = h.Back();
            T.Check(e.Tab == 1 && e.ScriptId == null, "back to Devices");
            T.Check(h.CanForward, "forward is possible");
            e = h.Forward();
            T.Check(e.Tab == 2 && e.ScriptId == "s1", "forward again");
            h.Push(new NavEntry(3, null));
            T.Check(!h.CanForward, "a new place drops what was ahead");
            T.Equal(4, h.Count, "history is 0, 1, s1, Activity");
            h.Push(new NavEntry(3, null));
            T.Equal(4, h.Count, "no duplicate at the end");
            T.Equal("", new NavEntry(0, "").ScriptId ?? "", "empty script id is none");
            T.Equal("2|s1", new NavEntry(2, "s1").Key, "key");

            NavHistory big = new NavHistory();
            for (int i = 0; i < 100; i++) big.Push(new NavEntry(2, "m" + i));
            T.Equal(NavHistory.Max, big.Count, "at most 30 places");
            T.Equal("m99", big.Current.ScriptId, "the newest is current");
            int back = 0;
            while (big.Back() != null) back++;
            T.Equal(NavHistory.Max - 1, back, "back reaches the oldest kept place");
            T.Equal("m70", big.Current.ScriptId, "the oldest kept is the 71st");
            big.Clear();
            T.Check(big.Count == 0 && !big.CanBack, "clear");
        }
    }
}
