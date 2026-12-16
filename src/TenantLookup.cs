namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Net;

    // Finds a tenant from an email address or a domain, and picks the details NotifyVice shows. No window code in here.
    public static class TenantLookup
    {
        public const string NoTenantText = "No Microsoft 365 tenant uses that domain.";
        const string LoginHost = "login.microsoftonline.com";

        // The domain of an email address or a domain, in lower case, or null when the text is not one.
        // A tenant ID (GUID) is returned as it is. Spaces, paths, ports and other characters are refused.
        public static string DomainOf(string emailOrDomain)
        {
            string s = (emailOrDomain ?? "").Trim();
            int at = s.LastIndexOf('@');
            if (at >= 0) s = s.Substring(at + 1);
            s = s.Trim().ToLowerInvariant();
            if (s.Length == 0 || !Tenant.IsValidId(s)) return null;
            Guid g;
            if (Guid.TryParse(s, out g)) return g.ToString("D");
            if (s.StartsWith(".", StringComparison.Ordinal) || s.EndsWith(".", StringComparison.Ordinal) || s.Contains("..") || s.StartsWith("-", StringComparison.Ordinal)) return null;
            foreach (char c in s) if (c > 127) return null;
            return s;
        }

        // True when the text is an email address (something before the @ and a valid domain after it).
        public static bool IsEmail(string text)
        {
            string s = (text ?? "").Trim();
            int at = s.LastIndexOf('@');
            return at > 0 && s.IndexOf(' ') < 0 && DomainOf(s) != null;
        }

        // The tenant ID in an issuer such as https://login.microsoftonline.com/GUID/v2.0 or https://sts.windows.net/GUID/, or null.
        public static string TenantIdFromIssuer(string issuer)
        {
            Uri u;
            if (string.IsNullOrEmpty(issuer) || !Uri.TryCreate(issuer.Trim(), UriKind.Absolute, out u)) return null;
            if (u.Scheme != "https") return null;
            string host = u.Host.ToLowerInvariant();
            if (host != LoginHost && host != "sts.windows.net" && host != "login.windows.net") return null;
            string[] parts = u.AbsolutePath.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            Guid g;
            if (parts.Length == 0 || !Guid.TryParse(parts[0], out g) || g == Guid.Empty) return null;
            return g.ToString("D");
        }

        // The tenant ID in the answer of the OpenID Connect discovery document, or null.
        public static string TenantIdFromDiscovery(string json)
        {
            Dictionary<string, object> d;
            try { d = Json.Parse(json ?? "") as Dictionary<string, object>; }
            catch (Exception) { return null; }
            return d == null ? null : TenantIdFromIssuer(Json.Str(d, "issuer"));
        }

        // The default domain in the verifiedDomains of the organization (a JSON array): the one marked isDefault, else the
        // initial .onmicrosoft.com domain. Null when there is none.
        public static string DefaultDomain(string verifiedDomainsJson)
        {
            List<object> l;
            try { l = Json.Parse(verifiedDomainsJson ?? "") as List<object>; }
            catch (Exception) { return null; }
            if (l == null) return null;
            string initial = null, anyOnMicrosoft = null;
            foreach (object o in l)
            {
                Dictionary<string, object> d = o as Dictionary<string, object>;
                if (d == null) continue;
                string name = (Json.Str(d, "name") ?? "").Trim();
                if (name.Length == 0) continue;
                if (Json.Get(d, "isDefault") is bool && (bool)Json.Get(d, "isDefault")) return name.ToLowerInvariant();
                bool isInitial = Json.Get(d, "isInitial") is bool && (bool)Json.Get(d, "isInitial");
                string lower = name.ToLowerInvariant();
                if (isInitial && initial == null) initial = lower;
                if (lower.EndsWith(".onmicrosoft.com", StringComparison.Ordinal) && !lower.EndsWith(".mail.onmicrosoft.com", StringComparison.Ordinal) && anyOnMicrosoft == null) anyOnMicrosoft = lower;
            }
            return initial ?? anyOnMicrosoft;
        }

        // What to call the tenant: the organization name, else the domain, else empty.
        public static string SuggestName(string orgName, string domain)
        {
            string n = (orgName ?? "").Trim();
            if (n.Length > 0) return n;
            return (domain ?? "").Trim();
        }

        // The tenant in the list whose Id is this tenant ID. Null when there is none. A tenant that is saved by domain is not found here.
        public static Tenant Find(List<Tenant> list, string tenantId)
        {
            if (list == null) return null;
            string id = (tenantId ?? "").Trim().ToLowerInvariant();
            if (id.Length == 0) return null;
            foreach (Tenant t in list) if (t.Key == id) return t;
            return null;
        }

        // The domain names in the verifiedDomains of the organization (a JSON array), in lower case.
        public static List<string> DomainNames(string verifiedDomainsJson)
        {
            List<string> r = new List<string>();
            List<object> l;
            try { l = Json.Parse(verifiedDomainsJson ?? "") as List<object>; }
            catch (Exception) { return r; }
            if (l == null) return r;
            foreach (object o in l)
            {
                Dictionary<string, object> d = o as Dictionary<string, object>;
                string name = d == null ? "" : (Json.Str(d, "name") ?? "").Trim().ToLowerInvariant();
                if (name.Length > 0 && !r.Contains(name)) r.Add(name);
            }
            return r;
        }

        // The saved tenant that is the tenant that was signed in to, or null. The sign-in account's own domain is never used:
        // a guest account has the domain of another tenant. A tenant saved by ID matches on the tenant ID. A tenant saved by
        // domain matches only when the sign-in service says that the domain belongs to the same tenant ID (resolve), and when the
        // organization's verified domains are known, only the saved domains in that list are asked. Call this off the window thread.
        public static Tenant FindExisting(List<Tenant> list, string tenantId, ICollection<string> verifiedDomains, Func<string, string> resolve)
        {
            if (list == null) return null;
            Guid want;
            if (!Guid.TryParse((tenantId ?? "").Trim(), out want) || want == Guid.Empty) return null;
            foreach (Tenant t in list)
            {
                Guid have;
                if (Guid.TryParse(t.Key, out have) && have == want) return t;
            }
            if (resolve == null) return null;
            foreach (Tenant t in list)
            {
                Guid have;
                if (t.Key.Length == 0 || Guid.TryParse(t.Key, out have)) continue;
                if (verifiedDomains != null && verifiedDomains.Count > 0 && !verifiedDomains.Contains(t.Key)) continue;
                string id;
                try { id = resolve(t.Key); }
                catch (Exception) { continue; }
                Guid got;
                if (id != null && Guid.TryParse(id.Trim(), out got) && got == want) return t;
            }
            return null;
        }

        // The domain of a user name such as anna@fabrikam.com, or null.
        public static string DomainOfAccount(string account)
        {
            string s = (account ?? "").Trim();
            return s.IndexOf('@') > 0 ? DomainOf(s) : null;
        }

        // Asks the sign-in service which tenant uses the domain. Needs no sign-in. Throws GraphException with plain words.
        public static string Resolve(string domain)
        {
            string d = DomainOf(domain);
            if (d == null) throw new GraphException("Enter an email address such as anna@fabrikam.com, or a domain such as fabrikam.com.");
            Guid g;
            if (Guid.TryParse(d, out g)) return g.ToString("D");
            string url = "https://" + LoginHost + "/" + Uri.EscapeDataString(d) + "/v2.0/.well-known/openid-configuration";
            HttpWebRequest req = GraphSession.NewRequest(url);
            req.Method = "GET";
            req.Accept = "application/json";
            req.AllowAutoRedirect = false;
            if (!string.Equals(req.RequestUri.Host, LoginHost, StringComparison.OrdinalIgnoreCase)) throw new GraphException("Unexpected address.");
            string text;
            int status;
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    status = (int)resp.StatusCode;
                    if (resp.ResponseUri == null || !string.Equals(resp.ResponseUri.Host, LoginHost, StringComparison.OrdinalIgnoreCase)) throw new GraphException("Unexpected address.");
                    using (System.IO.StreamReader r = new System.IO.StreamReader(resp.GetResponseStream(), System.Text.Encoding.UTF8)) text = r.ReadToEnd();
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                if (resp == null) throw new GraphException("Could not reach " + LoginHost + ": " + ex.Message);
                status = (int)resp.StatusCode;
                resp.Close();
                if (status == 400 || status == 404) throw new GraphException(NoTenantText);
                throw new GraphException("The sign-in service answered HTTP " + status + ". Try again.");
            }
            string id = status == 200 ? TenantIdFromDiscovery(text) : null;
            if (id == null) throw new GraphException(NoTenantText);
            return id;
        }
    }
}
