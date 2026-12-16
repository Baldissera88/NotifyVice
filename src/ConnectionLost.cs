namespace NotifyVice
{
    using System;
    using System.Globalization;
    using System.Net;

    // Tells a lost connection from an error that Microsoft Graph answered, and words what the window says about it.
    public static class ConnectionLost
    {
        public const string Prefix = "Could not reach";

        // The retry while the banner shows: at most one every this many seconds.
        public const int RetrySeconds = 10;

        // True for no network, a name that does not resolve, a proxy that is down or a request that timed out.
        // An answer of Graph, even an error one, is not a lost connection.
        public static bool IsLost(Exception ex)
        {
            for (int depth = 0; ex != null && depth < 6; depth++)
            {
                GraphException g = ex as GraphException;
                if (g != null && g.Message != null && g.Message.StartsWith(Prefix, StringComparison.Ordinal)) return true;
                WebException w = ex as WebException;
                if (w != null && w.Response == null) return true;
                if (ex is TimeoutException) return true;
                ex = ex.InnerException;
            }
            return false;
        }

        public static string Banner(DateTime? lastRead)
        {
            if (!lastRead.HasValue) return "No connection - nothing has been read yet.";
            return "No connection - showing what was read at " + lastRead.Value.ToString("HH:mm", CultureInfo.InvariantCulture) + ".";
        }
    }
}
