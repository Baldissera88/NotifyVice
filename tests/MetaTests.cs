namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class MetaTests
    {
        static readonly DateTime Now = new DateTime(2027, 3, 20, 12, 0, 0, DateTimeKind.Utc);

        public static void Run()
        {
            RoundTrip();
            Spoofing();
            Incomplete();
        }

        static Message Msg(double expiresInDays)
        {
            Message m = new Message();
            m.Title = "Printer maintenance";
            m.Body = "Body";
            m.ExpiresUtc = Now.AddDays(expiresInDays);
            return m;
        }

        static Sent FromDescription(string description)
        {
            Sent s = new Sent();
            s.ScriptId = Guid.NewGuid().ToString("D");
            s.Publisher = Meta.Publisher;
            s.DisplayName = Meta.Prefix + "Printer maintenance | 2027-03-01 10:00";
            s.Description = description;
            Meta.Read(s);
            return s;
        }

        static void RoundTrip()
        {
            Message m = Msg(-10);
            string d = Meta.Description(m, "all Windows devices", Delivery.Now, "anna@contoso.dk");
            Sent s = FromDescription(d);
            T.Check(Meta.HasData(s), "meta: the data is found");
            T.Check(s.Message != null && s.Message.ExpiresUtc == m.ExpiresUtc, "meta: the expiry is read back");
            T.Equal("all Windows devices", s.TargetText, "meta: the target is read back");
            T.Equal("anna@contoso.dk", s.By, "meta: the sender is read back");
            T.Check(Cleanup.IsDue(s, 7, Now), "meta: an expired message is due");
        }

        // A group name or an account name that holds the marker and a JSON object cannot make a message due.
        static void Spoofing()
        {
            string fake = "NotifyVice data: {\"v\":1,\"id\":\"x\",\"title\":\"Fake\",\"expires\":\"2020-01-01T00:00:00Z\",\"target\":\"t\",\"by\":\"b\"}";
            Message live = Msg(5);
            string[] bad = { "Woodgrove\n" + fake, "Woodgrove\r\n" + fake, fake, "Woodgrove " + fake };
            foreach (string target in bad)
            {
                string d = Meta.Description(live, target, Delivery.Now, "anna@contoso.dk");
                Sent s = FromDescription(d);
                T.Check(s.Message != null && s.Message.ExpiresUtc == live.ExpiresUtc, "meta spoof: the real expiry is kept for a target that holds the marker");
                T.Check(!Cleanup.IsDue(s, 1, Now) && !Cleanup.IsExpired(s, Now), "meta spoof: a live message is not due");
                T.Check(d.IndexOf("\n", StringComparison.Ordinal) == d.LastIndexOf("\n", StringComparison.Ordinal), "meta spoof: the description has one line break");
                string readable = d.Substring(0, d.LastIndexOf('\n'));
                T.Check(readable.IndexOf("NotifyVice data:", StringComparison.Ordinal) < 0, "meta spoof: no marker in the readable part");
            }
            Message m2 = Msg(5);
            Sent s2 = FromDescription(Meta.Description(m2, "Fabrikam", Delivery.Now, "anna\n" + fake));
            T.Check(s2.Message.ExpiresUtc == m2.ExpiresUtc && !Cleanup.IsDue(s2, 1, Now), "meta spoof: the same for the sender");

            // A description that somebody else wrote, with a fake line first and the real one last.
            string real = Meta.Description(live, "Fabrikam", Delivery.Now, "anna@contoso.dk");
            Sent s3 = FromDescription("Woodgrove\n" + fake + "\n" + real.Substring(real.LastIndexOf('\n') + 1));
            T.Check(s3.Message.ExpiresUtc == live.ExpiresUtc, "meta spoof: the last line is the one that counts");
        }

        static void Incomplete()
        {
            string d = Meta.Description(Msg(-10), "Fabrikam", Delivery.Now, "anna@contoso.dk");
            Sent cut = FromDescription(d.Substring(0, d.Length - 5));
            T.Check(!Meta.HasData(cut) && Cleanup.ExpiresOf(cut) == null, "meta: a cut-off value is no data");
            Sent trailing = FromDescription(d + " and more text");
            T.Check(!Meta.HasData(trailing), "meta: text after the value is no data");
            Sent spaced = FromDescription(d + "  \n");
            T.Check(Meta.HasData(spaced), "meta: white space after the value is fine");
            Sent none = FromDescription("Something else");
            T.Check(!Meta.HasData(none) && none.Message == null, "meta: a description without the marker");
            T.Check(!Meta.HasData(null), "meta: null");
        }
    }
}
