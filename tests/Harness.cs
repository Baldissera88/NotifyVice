namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class T
    {
        public static int Passed, Failed;

        public static void Check(bool ok, string what)
        {
            if (ok) Passed++;
            else
            {
                Failed++;
                Console.WriteLine("FAIL: " + what);
            }
        }

        public static void Equal(object expected, object actual, string what)
        {
            Check(Equals(expected, actual), what + ": expected " + (expected ?? "null") + ", got " + (actual ?? "null"));
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            ActivityLog.Enabled = false;
            SentStore.Enabled = false;
            List<Type> suites = new List<Type>();
            foreach (Type t in typeof(T).Assembly.GetTypes())
            {
                if (!t.IsClass || !t.IsAbstract || !t.IsSealed || !t.IsPublic || t.Namespace != "NotifyVice.Tests" || !t.Name.EndsWith("Tests", StringComparison.Ordinal)) continue;
                System.Reflection.MethodInfo m = t.GetMethod("Run", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, Type.EmptyTypes, null);
                if (m != null && m.ReturnType == typeof(void)) suites.Add(t);
            }
            suites.Sort(delegate (Type a, Type b) { return string.CompareOrdinal(a.Name, b.Name); });
            foreach (Type t in suites)
            {
                try { t.GetMethod("Run", Type.EmptyTypes).Invoke(null, null); }
                catch (System.Reflection.TargetInvocationException ex)
                {
                    T.Failed++;
                    Console.WriteLine("FAIL: " + t.Name + " threw " + ex.InnerException);
                }
            }
            Console.WriteLine(T.Passed + " passed, " + T.Failed + " failed");
            if (T.Failed == 0) Console.WriteLine("ALL TESTS PASSED");
            return T.Failed == 0 ? 0 : 1;
        }
    }
}
