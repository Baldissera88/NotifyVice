namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Sockets;
    using System.Text;
    using System.Threading;

    public static class SignInTests
    {
        const string Policy = "d3590ed6-52b3-4102-aeff-aad2292ab01c";
        const string Mine = "11111111-2222-3333-4444-555555555555";

        public static void Run()
        {
            PkceChecks();
            ParseChecks();
            AuthorizeUrlChecks();
            MethodChecks();
            ClientIdChecks();
            ExplainChecks();
            PageChecks();
            LoopbackChecks();
        }

        static void PkceChecks()
        {
            // The example of RFC 7636 appendix B.
            T.Equal("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"), "pkce: the challenge of the RFC example");
            string v = Pkce.NewVerifier();
            T.Check(Pkce.VerifierOk(v) && v.Length == 64, "pkce: a new verifier is valid");
            T.Check(Pkce.NewVerifier() != v, "pkce: verifiers differ");
            T.Check(!Pkce.VerifierOk("short") && !Pkce.VerifierOk(null) && !Pkce.VerifierOk(new string('a', 129)) && !Pkce.VerifierOk(new string('a', 42) + "!"), "pkce: bad verifiers are refused");
            T.Equal(32, Pkce.Random(32).Length, "pkce: random length");
            T.Equal(1, Pkce.Random(0).Length, "pkce: random is at least one");
            T.Check(Pkce.Challenge(v).IndexOfAny(new char[] { '+', '/', '=' }) < 0, "pkce: the challenge is base64url without padding");
        }

        static void ParseChecks()
        {
            BrowserReply r = BrowserAuth.Parse("GET /?code=abc%20d&state=xyz HTTP/1.1", "xyz");
            T.Check(r.Kind == BrowserReplyKind.Code && r.Code == "abc d", "parse: a code");
            r = BrowserAuth.Parse("GET /?code=abc&state=other HTTP/1.1", "xyz");
            T.Check(r.Kind == BrowserReplyKind.StateMismatch && r.Code == null, "parse: a wrong state is refused");
            r = BrowserAuth.Parse("GET /?code=abc HTTP/1.1", "xyz");
            T.Check(r.Kind == BrowserReplyKind.StateMismatch, "parse: no state is refused");
            r = BrowserAuth.Parse("GET /?code=abc&state=xyz HTTP/1.1", "");
            T.Check(r.Kind == BrowserReplyKind.StateMismatch, "parse: an empty expected state is refused");
            r = BrowserAuth.Parse("GET /?error=access_denied&error_description=AADSTS65001%3A+no&state=xyz HTTP/1.1", "xyz");
            T.Check(r.Kind == BrowserReplyKind.Error && r.Error == "access_denied" && r.Description == "AADSTS65001: no", "parse: an error");
            T.Check(BrowserAuth.Parse("GET /favicon.ico HTTP/1.1", "xyz").Kind == BrowserReplyKind.Ignore, "parse: another path is ignored");
            T.Check(BrowserAuth.Parse("GET /other?code=a&state=xyz HTTP/1.1", "xyz").Kind == BrowserReplyKind.Ignore, "parse: a code on another path is ignored");
            T.Check(BrowserAuth.Parse("POST /?code=a&state=xyz HTTP/1.1", "xyz").Kind == BrowserReplyKind.Ignore, "parse: POST is ignored");
            T.Check(BrowserAuth.Parse("GET / HTTP/1.1", "xyz").Kind == BrowserReplyKind.Ignore, "parse: no query is ignored");
            T.Check(BrowserAuth.Parse("GET /?x=1 HTTP/1.1", "xyz").Kind == BrowserReplyKind.Ignore, "parse: no code and no error is ignored");
            T.Check(BrowserAuth.Parse(null, "xyz").Kind == BrowserReplyKind.Ignore && BrowserAuth.Parse("junk", "xyz").Kind == BrowserReplyKind.Ignore, "parse: junk is ignored");
            T.Check(BrowserAuth.Parse("GET /?code=" + new string('a', 9000) + "&state=xyz HTTP/1.1", "xyz").Kind == BrowserReplyKind.Ignore, "parse: a line that is too long is ignored");
            T.Equal("1", BrowserAuth.Query("a=1&a=2")["a"], "query: the first of a name wins");
            T.Equal("x y", BrowserAuth.Query("a=x+y")["a"], "query: plus is a space");

            MemoryStream ms = new MemoryStream(Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: x\r\n\r\n"));
            T.Equal("GET / HTTP/1.1", BrowserAuth.ReadRequestLine(ms, 100), "request line: read up to the line break");
            T.Check(BrowserAuth.ReadRequestLine(new MemoryStream(Encoding.ASCII.GetBytes("no end")), 100) == null, "request line: no end gives null");
            T.Check(BrowserAuth.ReadRequestLine(new MemoryStream(Encoding.ASCII.GetBytes(new string('a', 50) + "\n")), 10) == null, "request line: too long gives null");
        }

        static void AuthorizeUrlChecks()
        {
            string url = BrowserAuth.AuthorizeUrl("contoso.onmicrosoft.com", Mine, "http://localhost:5555/", GraphSession.Scopes, "st&te", null, "chal", null, false);
            T.Check(url.StartsWith("https://login.microsoftonline.com/contoso.onmicrosoft.com/oauth2/v2.0/authorize?client_id=" + Mine + "&response_type=code", StringComparison.Ordinal), "url: the tenant and the client");
            T.Check(url.Contains("&redirect_uri=http%3A%2F%2Flocalhost%3A5555%2F"), "url: the redirect address is encoded");
            T.Check(url.Contains("&state=st%26te"), "url: the state is encoded");
            T.Check(url.Contains("&code_challenge=chal&code_challenge_method=S256"), "url: PKCE with S256");
            T.Check(url.Contains("&scope=https%3A%2F%2Fgraph.microsoft.com%2FDeviceManagementConfiguration.ReadWrite.All%20") && url.Contains("offline_access"), "url: the scopes are encoded");
            T.Check(!url.Contains("nonce=") && !url.Contains("prompt=") && !url.Contains("login_hint="), "url: no nonce, prompt or hint when not asked");
            T.Check(BrowserAuth.AuthorizeUrl("", Mine, "http://localhost:1/", "s", "a", "n", "c", null, false).Contains("/organizations/oauth2/v2.0/authorize?") , "url: organizations when no tenant is known");
            T.Check(BrowserAuth.AuthorizeUrl("t", Mine, "http://localhost:1/", "s", "a", "n", "c", null, false).Contains("&nonce=n"), "url: a nonce when there is one");
            T.Check(BrowserAuth.AuthorizeUrl("t", Mine, "http://localhost:1/", "s", "a", null, "c", "ann@contoso.com", false).Contains("&login_hint=ann%40contoso.com"), "url: a login hint is encoded");
            T.Check(BrowserAuth.AuthorizeUrl("t", Mine, "http://localhost:1/", "s", "a", null, "c", "ann@contoso.com", true).Contains("&prompt=select_account") && !BrowserAuth.AuthorizeUrl("t", Mine, "http://localhost:1/", "s", "a", null, "c", "ann@contoso.com", true).Contains("login_hint"), "url: another account asks to pick one");
            T.Check(BrowserAuth.AuthorizeUrl("a b/c", Mine, "http://localhost:1/", "s", "a", null, "c", null, false).Contains("/a%20b%2Fc/oauth2"), "url: the tenant is encoded");
        }

        static void MethodChecks()
        {
            T.Equal("Browser", SignInMethods.Resolve(null, null), "method: the browser is the default");
            T.Equal("DeviceCode", SignInMethods.Resolve("devicecode", "Browser"), "method: the policy wins, ignoring case");
            T.Equal("Browser", SignInMethods.Resolve("Browser", "DeviceCode"), "method: the browser policy wins over the user");
            T.Equal("DeviceCode", SignInMethods.Resolve(null, "Code"), "method: the user choice");
            T.Equal("Browser", SignInMethods.Resolve("nonsense", "also nonsense"), "method: unknown values give the browser");
            T.Equal("DeviceCode", SignInMethods.Resolve("  deviceCODE ", null), "method: text is trimmed");
            MemoryRegistry reg = new MemoryRegistry();
            reg.Set(NotifyPolicy.Key, NotifyPolicy.SignInMethod, "DeviceCode");
            T.Equal("DeviceCode", SignInMethods.Resolve(NotifyPolicy.Text(reg, NotifyPolicy.SignInMethod), "Browser"), "method: read from the policy key");
        }

        static void ClientIdChecks()
        {
            T.Equal(Policy, GraphSession.ResolveClientId("{" + Policy.ToUpperInvariant() + "}", Mine), "client id: the policy first");
            T.Equal(Mine, GraphSession.ResolveClientId(null, Mine), "client id: then the tenant");
            T.Equal(Mine, GraphSession.ResolveClientId("not a guid", " " + Mine + " "), "client id: a policy that is not a GUID is skipped");
            T.Equal(GraphSession.DefaultClientId, GraphSession.ResolveClientId("", "nope"), "client id: then the default");
            T.Equal(GraphSession.DefaultClientId, GraphSession.ResolveClientId(null, null), "client id: the default when nothing is set");
            GraphSession s = new GraphSession(" contoso.onmicrosoft.com ", Mine);
            T.Equal("contoso.onmicrosoft.com", s.Tenant, "session: the tenant is trimmed");
            T.Check(s.ClientId == Mine || NotifyPolicy.ClientId(NotifyPolicy.Live) != null, "session: the client ID of the tenant is used when no policy is set");
            T.Check(!s.SignedIn, "session: not signed in at the start");
        }

        static void ExplainChecks()
        {
            T.Check(GraphSession.Explain("x", "AADSTS50011: The redirect URI does not match").Contains("http://localhost"), "explain: 50011 names the redirect address");
            T.Check(GraphSession.Explain("x", "AADSTS700016: not found").Contains("client ID"), "explain: 700016 names the client ID");
            foreach (string c in new string[] { "AADSTS65001", "AADSTS65002", "AADSTS90094" })
                T.Check(GraphSession.Explain("x", c + ": consent").Contains("administrator"), "explain: " + c + " asks an administrator");
            T.Check(GraphSession.Explain("x", "AADSTS65001").Contains("DeviceManagementConfiguration.ReadWrite.All"), "explain: consent lists the permissions");
            T.Check(GraphSession.Explain("x", "AADSTS53003: blocked").Contains("Conditional Access"), "explain: 53003 is Conditional Access");
            T.Check(GraphSession.Explain("x", "AADSTS530003: blocked").Contains("Conditional Access"), "explain: 530003 is Conditional Access");
            T.Check(GraphSession.Explain("x", "something else") == null && GraphSession.Explain(null, null) == null, "explain: an unknown error gives null");
            T.Check(BrowserAuth.ErrorText("access_denied", "").Contains("cancelled"), "error text: cancelled in the browser");
            T.Check(BrowserAuth.ErrorText("x", "Plain words. Trace ID: 1234").Equals("Plain words."), "error text: the trace ID is cut");
            T.Check(BrowserAuth.ErrorText("invalid_request", null).Contains("invalid_request") && BrowserAuth.ErrorText(null, null) == "The sign-in failed.", "error text: the code or a plain sentence");
            T.Check(BrowserAuth.ErrorText("x", "AADSTS50011: no").Contains("http://localhost"), "error text: known errors are explained");
        }

        static void PageChecks()
        {
            string ok = BrowserAuth.Page("NotifyVice", true, null);
            T.Check(ok.Contains("You are signed in to NotifyVice. You can close this tab."), "page: the sign-in note");
            string bad = BrowserAuth.Page("NotifyVice", false, "<script>alert(1)</script>");
            T.Check(!bad.Contains("<script>") && bad.Contains("&lt;script&gt;") && bad.Contains("default-src 'none'"), "page: text is encoded and no script can run");
            string http = Encoding.UTF8.GetString(BrowserAuth.HttpAnswer("<p>x</p>", 400));
            T.Check(http.StartsWith("HTTP/1.1 400 Bad Request\r\n", StringComparison.Ordinal) && http.Contains("Cache-Control: no-store") && http.EndsWith("<p>x</p>", StringComparison.Ordinal), "http answer: status, headers and body");
            string all = ok + bad;
            T.Check(all.IndexOf("PolicyVice", StringComparison.Ordinal) < 0, "page: no other product names");
        }

        static void LoopbackChecks()
        {
            using (LoopbackListener l = new LoopbackListener("NotifyVice"))
            {
                T.Check(l.Port > 0 && l.RedirectUri == "http://localhost:" + l.Port + "/", "listener: the redirect address holds the port");
                string answer = null;
                Thread th = new Thread(delegate ()
                {
                    try
                    {
                        using (TcpClient c = new TcpClient("127.0.0.1", l.Port))
                        {
                            byte[] b = Encoding.ASCII.GetBytes("GET /favicon.ico HTTP/1.1\r\n\r\n");
                            c.GetStream().Write(b, 0, b.Length);
                            new StreamReader(c.GetStream()).ReadToEnd();
                        }
                        using (TcpClient c = new TcpClient("127.0.0.1", l.Port))
                        {
                            byte[] b = Encoding.ASCII.GetBytes("GET /?code=thecode&state=thestate HTTP/1.1\r\nHost: localhost\r\n\r\n");
                            c.GetStream().Write(b, 0, b.Length);
                            answer = new StreamReader(c.GetStream()).ReadToEnd();
                        }
                    }
                    catch (Exception ex) { answer = "error " + ex.Message; }
                });
                th.Start();
                BrowserReply r = l.Wait("thestate", new ManualResetEvent(false), 10);
                th.Join(5000);
                T.Check(r.Kind == BrowserReplyKind.Code && r.Code == "thecode", "listener: ignores a favicon request and returns the code");
                T.Check(answer != null && answer.StartsWith("HTTP/1.1 200 OK", StringComparison.Ordinal) && answer.Contains("You are signed in to NotifyVice"), "listener: the browser sees the sign-in page");
            }
            using (LoopbackListener l = new LoopbackListener("NotifyVice"))
            {
                bool timeout = false;
                try { l.Wait("s", null, 0); }
                catch (TimeoutException) { timeout = true; }
                T.Check(timeout, "listener: a timeout ends the wait");
                ManualResetEvent stop = new ManualResetEvent(true);
                bool cancelled = false;
                try { l.Wait("s", stop, 5); }
                catch (OperationCanceledException) { cancelled = true; }
                T.Check(cancelled, "listener: cancel ends the wait");
            }
            GraphSession s = new GraphSession("contoso.onmicrosoft.com", null);
            BrowserSession bs = s.StartBrowser("ann@contoso.com", false);
            try
            {
                T.Check(bs.Url.StartsWith("https://login.microsoftonline.com/contoso.onmicrosoft.com/oauth2/v2.0/authorize?", StringComparison.Ordinal) && bs.Url.Contains("redirect_uri=http%3A%2F%2Flocalhost%3A"), "session: the browser address");
                T.Check(!bs.Url.Contains("code_verifier") && bs.Url.Contains("code_challenge="), "session: only the challenge is in the address");
            }
            finally { bs.Dispose(); }
        }
    }
}
