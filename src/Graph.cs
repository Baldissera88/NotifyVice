namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Text;
    using System.Threading;

    public sealed class DeviceCode
    {
        public string Code;
        public string UserCode;
        public string VerificationUri;
        public string Message;
        public int Interval = 5;
        public int ExpiresIn = 900;
    }

    public sealed class GraphException : Exception
    {
        public readonly int Status;

        public GraphException(string message) : base(message) { }

        public GraphException(string message, int status) : base(message)
        {
            Status = status;
        }
    }

    // A signed-in Microsoft Graph session for one tenant. Tokens are kept in memory and never saved.
    public sealed class GraphSession
    {
        // Microsoft Graph Command Line Tools, the app Microsoft Graph PowerShell signs in with.
        public const string DefaultClientId = "14d82eec-204b-4c2f-b7e8-296a70dab67e";

        public static readonly string[] Permissions =
        {
            "DeviceManagementConfiguration.ReadWrite.All",
            "DeviceManagementManagedDevices.Read.All",
            "DeviceManagementManagedDevices.PrivilegedOperations.All",
            "GroupMember.Read.All",
            "User.Read"
        };

        public const string Root = "https://graph.microsoft.com/beta/";

        public readonly string Tenant;
        public readonly string ClientId;
        string access, refresh;
        DateTime expiresUtc;
        public string Account = "";
        public string TenantId = "";
        public string TenantName = "";
        // The default domain of the organization, such as fabrikam.com. Empty until the organization has been read.
        public string DefaultDomain = "";
        // The verified domains of the organization, in lower case. Empty until the organization has been read.
        public List<string> VerifiedDomains = new List<string>();

        public GraphSession(string tenant, string clientId)
        {
            Tenant = (tenant ?? "").Trim();
            ClientId = ResolveClientId(NotifyPolicy.ClientId(NotifyPolicy.Live), clientId);
        }

        // The client ID of a sign-in: the policy first, then the one set for the tenant, then Microsoft Graph Command Line Tools.
        public static string ResolveClientId(string policy, string tenantValue)
        {
            if (IsGuid(policy)) return policy.Trim().Trim('{', '}').ToLowerInvariant();
            if (IsGuid(tenantValue)) return tenantValue.Trim().Trim('{', '}').ToLowerInvariant();
            return DefaultClientId;
        }

        // The address of the sign-in service for a tenant ID or domain, ending in oauth2/v2.0/.
        public static string AuthorityFor(string tenant)
        {
            string t = (tenant ?? "").Trim();
            return "https://login.microsoftonline.com/" + Uri.EscapeDataString(t.Length > 0 ? t : "organizations") + "/oauth2/v2.0/";
        }

        // Says what a refusal from the sign-in service means, or null for an error without a known cause.
        public static string Explain(string error, string description)
        {
            string d = description ?? "";
            if (Has(d, "AADSTS50011"))
                return "The app has no redirect address http://localhost. Add it under Mobile and desktop applications in the app registration, or sign in with a code.";
            if (Has(d, "AADSTS700016"))
                return "The app (client ID) was not found in this tenant. Check the client ID for the tenant, or ask an administrator.";
            if (Has(d, "AADSTS65001") || Has(d, "AADSTS65002") || Has(d, "AADSTS90094"))
                return "The tenant has not given this app permission yet. Ask an administrator: a Global Administrator has to consent to " + string.Join(", ", Permissions) + ", or you can set your own app for the tenant.";
            if (Has(d, "AADSTS53003") || Has(d, "AADSTS530003"))
                return "A Conditional Access policy blocked the sign-in from this device.";
            if (Has(d, "AADSTS7000218"))
                return "The app needs public client flows turned on (Allow public client flows) for the code sign-in.";
            return null;
        }

        static bool Has(string text, string code)
        {
            return text.IndexOf(code, StringComparison.Ordinal) >= 0;
        }

        public static string Scopes
        {
            get
            {
                StringBuilder b = new StringBuilder();
                foreach (string p in Permissions) b.Append("https://graph.microsoft.com/").Append(p).Append(' ');
                return b.Append("offline_access").ToString();
            }
        }

        static bool IsGuid(string s)
        {
            Guid g;
            return !string.IsNullOrEmpty(s) && Guid.TryParse(s.Trim(), out g);
        }

        string Authority
        {
            get { return AuthorityFor(Tenant); }
        }

        public DeviceCode Start()
        {
            Dictionary<string, object> r = Post(Authority + "devicecode", "client_id=" + Uri.EscapeDataString(ClientId) + "&scope=" + Uri.EscapeDataString(Scopes));
            string err = Json.Str(r, "error_description") ?? Json.Str(r, "error");
            if (err != null) throw new GraphException(Explain(Json.Str(r, "error"), err) ?? FirstLine(err));
            DeviceCode d = new DeviceCode();
            d.Code = Json.Str(r, "device_code");
            d.UserCode = Json.Str(r, "user_code");
            d.VerificationUri = Json.Str(r, "verification_uri") ?? "https://microsoft.com/devicelogin";
            d.Message = Json.Str(r, "message");
            long? i = Json.Long(Json.Get(r, "interval"));
            long? e = Json.Long(Json.Get(r, "expires_in"));
            if (i.HasValue && i.Value > 0) d.Interval = (int)i.Value;
            if (e.HasValue && e.Value > 0) d.ExpiresIn = (int)e.Value;
            if (string.IsNullOrEmpty(d.Code) || string.IsNullOrEmpty(d.UserCode)) throw new GraphException("The sign-in service did not return a code.");
            return d;
        }

        // Waits until the user has signed in with the code.
        public void Wait(DeviceCode d, WaitHandle cancel)
        {
            DateTime until = DateTime.UtcNow.AddSeconds(d.ExpiresIn);
            int interval = d.Interval;
            while (DateTime.UtcNow < until)
            {
                if (cancel.WaitOne(TimeSpan.FromSeconds(interval))) throw new OperationCanceledException();
                Dictionary<string, object> r = Post(Authority + "token",
                    "grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Adevice_code&client_id=" + Uri.EscapeDataString(ClientId) + "&device_code=" + Uri.EscapeDataString(d.Code));
                if (Take(r)) return;
                string err = Json.Str(r, "error");
                if (err == "authorization_pending") continue;
                if (err == "slow_down") { interval += 5; continue; }
                if (err == "expired_token") throw new GraphException("The code expired. Start again.");
                string known = Explain(err, Json.Str(r, "error_description"));
                if (known != null) throw new GraphException(known);
                if (err == "authorization_declined" || err == "access_denied") throw new GraphException("The sign-in was declined.");
                throw new GraphException(FirstLine(Json.Str(r, "error_description") ?? err ?? "The sign-in failed."));
            }
            throw new GraphException("The code expired. Start again.");
        }

        // Opens the loopback listener and builds the address for the browser. The caller opens Url and then calls
        // WaitBrowser. loginHint is a user name that is already known, or null. selectAccount asks for another account.
        // Throws SignInFallbackException when the listener cannot be opened.
        public BrowserSession StartBrowser(string loginHint, bool selectAccount)
        {
            BrowserSession s = new BrowserSession();
            try
            {
                s.Listener = new LoopbackListener("NotifyVice");
            }
            catch (Exception ex)
            {
                throw new SignInFallbackException("NotifyVice could not listen on this PC for the browser (" + ex.Message + ").");
            }
            s.RedirectUri = s.Listener.RedirectUri;
            s.Verifier = Pkce.NewVerifier();
            s.State = Pkce.Random(32);
            s.Nonce = null;
            s.Url = BrowserAuth.AuthorizeUrl(Tenant, ClientId, s.RedirectUri, Scopes, s.State, s.Nonce, Pkce.Challenge(s.Verifier), loginHint, selectAccount);
            return s;
        }

        // Waits until the browser comes back, then trades the code for the tokens. The listener is closed on the way out.
        // Throws OperationCanceledException on cancel and GraphException with plain words on any other end.
        public void WaitBrowser(BrowserSession s, WaitHandle cancel, int timeoutSeconds)
        {
            BrowserReply r;
            try { r = s.Listener.Wait(s.State, cancel, timeoutSeconds); }
            catch (TimeoutException)
            {
                throw new GraphException("No answer came from the browser. If the page there shows AADSTS50011, the app needs the redirect address http://localhost. Otherwise try again or sign in with a code.");
            }
            finally { s.Dispose(); }
            if (r.Kind == BrowserReplyKind.StateMismatch) throw new GraphException("The answer did not belong to this sign-in. Start again.");
            if (r.Kind == BrowserReplyKind.Error) throw new GraphException(BrowserAuth.ErrorText(r.Error, r.Description));
            Redeem(r.Code, s);
        }

        // Trades the code for the tokens. The code and the verifier are not kept or written anywhere.
        void Redeem(string code, BrowserSession s)
        {
            Dictionary<string, object> t = Post(Authority + "token",
                "grant_type=authorization_code&client_id=" + Uri.EscapeDataString(ClientId) + "&code=" + Uri.EscapeDataString(code) +
                "&redirect_uri=" + Uri.EscapeDataString(s.RedirectUri) + "&code_verifier=" + Uri.EscapeDataString(s.Verifier) +
                "&scope=" + Uri.EscapeDataString(Scopes));
            if (!Take(t))
            {
                string err = Json.Str(t, "error");
                string desc = Json.Str(t, "error_description");
                throw new GraphException(Explain(err, desc) ?? (err == "access_denied" ? "The sign-in was declined." : null) ?? BrowserAuth.ErrorText(err, desc));
            }
        }

        bool Take(Dictionary<string, object> r)
        {
            string token = Json.Str(r, "access_token");
            if (string.IsNullOrEmpty(token)) return false;
            access = token;
            string rt = Json.Str(r, "refresh_token");
            if (!string.IsNullOrEmpty(rt)) refresh = rt;
            long? exp = Json.Long(Json.Get(r, "expires_in"));
            expiresUtc = DateTime.UtcNow.AddSeconds((exp ?? 3600) - 120);
            Dictionary<string, object> claims = Claims(token);
            Account = Json.Str(claims, "upn") ?? Json.Str(claims, "unique_name") ?? Json.Str(claims, "preferred_username") ?? Account;
            TenantId = Json.Str(claims, "tid") ?? TenantId;
            return true;
        }

        public bool SignedIn
        {
            get { return access != null; }
        }

        public void SignOut()
        {
            access = null;
            refresh = null;
        }

        // The claims in the middle part of a JWT. Only used to show who is signed in, not to trust anything.
        public static Dictionary<string, object> Claims(string jwt)
        {
            try
            {
                string[] p = jwt.Split('.');
                if (p.Length < 2) return null;
                string s = p[1].Replace('-', '+').Replace('_', '/');
                while (s.Length % 4 != 0) s += "=";
                return Json.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(s))) as Dictionary<string, object>;
            }
            catch (Exception) { return null; }
        }

        string Token()
        {
            if (access == null) throw new GraphException("Sign in first.");
            if (DateTime.UtcNow < expiresUtc || refresh == null) return access;
            Dictionary<string, object> r = Post(Authority + "token",
                "grant_type=refresh_token&client_id=" + Uri.EscapeDataString(ClientId) + "&refresh_token=" + Uri.EscapeDataString(refresh) + "&scope=" + Uri.EscapeDataString(Scopes));
            if (!Take(r))
            {
                access = null;
                throw new GraphException("The sign-in expired. Sign in again.");
            }
            return access;
        }

        // ---------- requests ----------

        public Dictionary<string, object> Get(string path)
        {
            return Call("GET", path, null);
        }

        public Dictionary<string, object> Call(string method, string path, object body)
        {
            string url = path.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? path : Root + path;
            for (int attempt = 0; ; attempt++)
            {
                HttpWebRequest req = Request(url);
                req.Method = method;
                req.Accept = "application/json";
                req.Headers[HttpRequestHeader.Authorization] = "Bearer " + Token();
                if (path.Contains("$search")) req.Headers["ConsistencyLevel"] = "eventual";
                if (body != null)
                {
                    byte[] b = Encoding.UTF8.GetBytes(Json.Serialize(body));
                    req.ContentType = "application/json";
                    req.ContentLength = b.Length;
                    using (Stream s = req.GetRequestStream()) s.Write(b, 0, b.Length);
                }
                int status;
                string retryAfter;
                Dictionary<string, object> r = Send(req, out status, out retryAfter);
                if ((status == 429 || status == 503 || status == 504) && attempt < 4)
                {
                    Thread.Sleep(Backoff(retryAfter, attempt));
                    continue;
                }
                if (status >= 400) throw new GraphException(Error(r, status), status);
                return r ?? new Dictionary<string, object>();
            }
        }

        // Every item of a list, following @odata.nextLink.
        public List<Dictionary<string, object>> All(string path, WaitHandle cancel)
        {
            List<Dictionary<string, object>> items = new List<Dictionary<string, object>>();
            string url = path;
            int pages = 0;
            while (!string.IsNullOrEmpty(url) && pages++ < 500)
            {
                if (cancel != null && cancel.WaitOne(0)) throw new OperationCanceledException();
                Dictionary<string, object> r = Get(url);
                items.AddRange(Json.Items(r, "value"));
                url = Json.Str(r, "@odata.nextLink");
            }
            return items;
        }

        public sealed class BatchItem
        {
            public string Id;
            public string Method;
            public string Url;
            public object Body;
            public int Status;
            public string Error;
        }

        // Sends up to 20 requests in one JSON batch, and retries the ones that were throttled.
        public void Batch(List<BatchItem> items)
        {
            List<BatchItem> left = new List<BatchItem>(items);
            for (int attempt = 0; left.Count > 0; attempt++)
            {
                List<object> reqs = new List<object>();
                foreach (BatchItem i in left)
                {
                    Dictionary<string, object> q = Json.Obj("id", i.Id, "method", i.Method, "url", "/" + i.Url.TrimStart('/'));
                    if (i.Body != null)
                    {
                        q["body"] = i.Body;
                        q["headers"] = Json.Obj("Content-Type", "application/json");
                    }
                    reqs.Add(q);
                }
                Dictionary<string, object> r = Call("POST", "$batch", Json.Obj("requests", reqs));
                Dictionary<string, BatchItem> byId = new Dictionary<string, BatchItem>();
                foreach (BatchItem i in left) byId[i.Id] = i;
                List<BatchItem> again = new List<BatchItem>();
                string retryAfter = null;
                foreach (Dictionary<string, object> resp in Json.Items(r, "responses"))
                {
                    BatchItem i;
                    if (!byId.TryGetValue(Json.Str(resp, "id") ?? "", out i)) continue;
                    long? st = Json.Long(Json.Get(resp, "status"));
                    i.Status = (int)(st ?? 0);
                    if (i.Status == 429 || i.Status == 503)
                    {
                        Dictionary<string, object> h = Json.Get(resp, "headers") as Dictionary<string, object>;
                        retryAfter = Json.Str(h, "Retry-After") ?? retryAfter;
                        again.Add(i);
                    }
                    else if (i.Status >= 400) i.Error = Error(Json.Get(resp, "body") as Dictionary<string, object>, i.Status);
                    else i.Error = null;
                }
                foreach (BatchItem i in left) if (i.Status == 0) { i.Status = 500; i.Error = "No answer in the batch."; }
                if (again.Count == 0 || attempt >= 4)
                {
                    foreach (BatchItem i in again) i.Error = "Throttled by Microsoft Graph. Try again later.";
                    return;
                }
                Thread.Sleep(Backoff(retryAfter, attempt));
                left = again;
            }
        }

        static int Backoff(string retryAfter, int attempt)
        {
            int s;
            if (int.TryParse(retryAfter, out s) && s > 0) return Math.Min(s, 60) * 1000;
            return (int)Math.Min(30000, 2000 * Math.Pow(2, attempt));
        }

        static string Error(Dictionary<string, object> r, int status)
        {
            Dictionary<string, object> e = r == null ? null : Json.Get(r, "error") as Dictionary<string, object>;
            string code = Json.Str(e, "code"), msg = Json.Str(e, "message");
            if (status == 403 || code == "Forbidden" || code == "Authorization_RequestDenied")
                return "Access denied" + (string.IsNullOrEmpty(msg) ? "" : " (" + FirstLine(msg) + ")") + ". The account needs an Intune role that can create, assign and run remediations, and the app needs consent for " + string.Join(", ", Permissions) + ".";
            if (status == 401) return "The sign-in is no longer valid. Sign in again.";
            if (!string.IsNullOrEmpty(msg)) return FirstLine(msg);
            return (code ?? "HTTP " + status) + ".";
        }

        // Intune puts JSON with diagnostics after the first line of some messages.
        static string FirstLine(string s)
        {
            s = (s ?? "").Trim();
            int i = s.IndexOfAny(new char[] { '\r', '\n' });
            if (i > 0) s = s.Substring(0, i);
            i = s.IndexOf(" - Operation ID", StringComparison.Ordinal);
            if (i > 0) s = s.Substring(0, i);
            return s;
        }

        // A request with the proxy, TLS and user agent settings of every call in NotifyVice.
        public static HttpWebRequest NewRequest(string url)
        {
            return Request(url);
        }

        static HttpWebRequest Request(string url)
        {
            // .NET Framework 4.5 does not offer TLS 1.2 by default.
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (Exception) { }
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = 100000;
            req.ReadWriteTimeout = 100000;
            req.UserAgent = "NotifyVice/" + Cli.Version;
            try
            {
                req.Proxy = WebRequest.GetSystemWebProxy();
                req.Proxy.Credentials = CredentialCache.DefaultCredentials;
            }
            catch (Exception) { }
            return req;
        }

        static Dictionary<string, object> Post(string url, string form)
        {
            HttpWebRequest req = Request(url);
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded";
            byte[] body = Encoding.UTF8.GetBytes(form);
            req.ContentLength = body.Length;
            using (Stream s = req.GetRequestStream()) s.Write(body, 0, body.Length);
            int status;
            string retryAfter;
            Dictionary<string, object> r = Send(req, out status, out retryAfter);
            if (r == null) throw new GraphException("Unexpected answer from " + req.RequestUri.Host + " (HTTP " + status + ").");
            return r;
        }

        // Returns the JSON body also for error responses, which carry the error code. Null for an empty body.
        static Dictionary<string, object> Send(HttpWebRequest req, out int status, out string retryAfter)
        {
            HttpWebResponse resp;
            try { resp = (HttpWebResponse)req.GetResponse(); }
            catch (WebException ex)
            {
                resp = ex.Response as HttpWebResponse;
                if (resp == null) throw new GraphException("Could not reach " + req.RequestUri.Host + ": " + ex.Message);
            }
            using (resp)
            using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                status = (int)resp.StatusCode;
                retryAfter = resp.Headers["Retry-After"];
                string text = r.ReadToEnd();
                if (text.Trim().Length == 0) return null;
                Dictionary<string, object> d = Json.Parse(text) as Dictionary<string, object>;
                if (d == null && status < 400) throw new GraphException("Unexpected answer from " + req.RequestUri.Host + " (HTTP " + status + ").");
                return d;
            }
        }
    }
}
