namespace NotifyVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class TenantLookupTests
    {
        const string Id = "72f988bf-86f1-41af-91ab-2d7cd011db47";

        public static void Run()
        {
            DomainChecks();
            IssuerChecks();
            DefaultDomainChecks();
            NameChecks();
            FindChecks();
        }

        static void DomainChecks()
        {
            T.Equal("fabrikam.com", TenantLookup.DomainOf("anna@fabrikam.com"), "domain: from an address");
            T.Equal("fabrikam.com", TenantLookup.DomainOf("  Anna@Fabrikam.COM  "), "domain: trimmed and lower case");
            T.Equal("fabrikam.com", TenantLookup.DomainOf("fabrikam.com"), "domain: a plain domain");
            T.Equal("fabrikam.onmicrosoft.com", TenantLookup.DomainOf("fabrikam.onmicrosoft.com"), "domain: onmicrosoft");
            T.Equal(Id, TenantLookup.DomainOf(Id.ToUpperInvariant()), "domain: a tenant ID passes");
            T.Check(TenantLookup.DomainOf(null) == null && TenantLookup.DomainOf("") == null && TenantLookup.DomainOf("   ") == null, "domain: empty is refused");
            T.Check(TenantLookup.DomainOf("anna@") == null, "domain: nothing after the @ is refused");
            T.Check(TenantLookup.DomainOf("fabrikam") == null, "domain: no dot is refused");
            T.Check(TenantLookup.DomainOf("fabrikam.com/path") == null && TenantLookup.DomainOf("https://fabrikam.com") == null, "domain: paths are refused");
            T.Check(TenantLookup.DomainOf("fabri kam.com") == null && TenantLookup.DomainOf("anna@fabri kam.com") == null, "domain: spaces are refused");
            T.Check(TenantLookup.DomainOf("fabrikam.com:443") == null && TenantLookup.DomainOf("a..b.com") == null && TenantLookup.DomainOf(".fabrikam.com") == null, "domain: ports and dots are refused");
            T.Check(TenantLookup.DomainOf("fabrikam.com?x=1") == null && TenantLookup.DomainOf("fabrikam.com\\x") == null, "domain: query and backslash are refused");
            T.Check(TenantLookup.IsEmail("anna@fabrikam.com") && !TenantLookup.IsEmail("fabrikam.com") && !TenantLookup.IsEmail("@fabrikam.com"), "domain: IsEmail");
            T.Equal("fabrikam.com", TenantLookup.DomainOfAccount("anna@fabrikam.com"), "domain: of an account");
            T.Check(TenantLookup.DomainOfAccount("anna") == null, "domain: an account without a domain");
        }

        static void IssuerChecks()
        {
            T.Equal(Id, TenantLookup.TenantIdFromIssuer("https://login.microsoftonline.com/" + Id + "/v2.0"), "issuer: login form");
            T.Equal(Id, TenantLookup.TenantIdFromIssuer("https://sts.windows.net/" + Id.ToUpperInvariant() + "/"), "issuer: sts form");
            T.Check(TenantLookup.TenantIdFromIssuer("https://evil.example.com/" + Id + "/v2.0") == null, "issuer: another host is refused");
            T.Check(TenantLookup.TenantIdFromIssuer("http://login.microsoftonline.com/" + Id + "/v2.0") == null, "issuer: http is refused");
            T.Check(TenantLookup.TenantIdFromIssuer("https://login.microsoftonline.com/common/v2.0") == null, "issuer: no GUID");
            T.Check(TenantLookup.TenantIdFromIssuer(null) == null && TenantLookup.TenantIdFromIssuer("nonsense") == null, "issuer: junk");
            T.Equal(Id, TenantLookup.TenantIdFromDiscovery("{\"issuer\":\"https://login.microsoftonline.com/" + Id + "/v2.0\",\"x\":1}"), "discovery: the issuer");
            T.Check(TenantLookup.TenantIdFromDiscovery("not json") == null && TenantLookup.TenantIdFromDiscovery("{}") == null, "discovery: bad answers");
        }

        static void DefaultDomainChecks()
        {
            string both = "[{\"name\":\"fabrikam.onmicrosoft.com\",\"isDefault\":false,\"isInitial\":true},{\"name\":\"Fabrikam.com\",\"isDefault\":true,\"isInitial\":false}]";
            T.Equal("fabrikam.com", TenantLookup.DefaultDomain(both), "default domain: isDefault wins");
            string none = "[{\"name\":\"fabrikam.com\",\"isDefault\":false},{\"name\":\"fabrikam.onmicrosoft.com\",\"isDefault\":false,\"isInitial\":true}]";
            T.Equal("fabrikam.onmicrosoft.com", TenantLookup.DefaultDomain(none), "default domain: the initial domain");
            string guess = "[{\"name\":\"fabrikam.mail.onmicrosoft.com\"},{\"name\":\"fabrikam.onmicrosoft.com\"}]";
            T.Equal("fabrikam.onmicrosoft.com", TenantLookup.DefaultDomain(guess), "default domain: onmicrosoft without the mail domain");
            T.Check(TenantLookup.DefaultDomain("[]") == null && TenantLookup.DefaultDomain("{}") == null && TenantLookup.DefaultDomain(null) == null && TenantLookup.DefaultDomain("x") == null, "default domain: nothing");
            T.Check(TenantLookup.DefaultDomain("[{\"name\":\"fabrikam.com\"}]") == null, "default domain: no default and no initial");
        }

        static void NameChecks()
        {
            T.Equal("Fabrikam Inc", TenantLookup.SuggestName(" Fabrikam Inc ", "fabrikam.com"), "name: the organization");
            T.Equal("fabrikam.com", TenantLookup.SuggestName(null, "fabrikam.com"), "name: the domain when no organization was read");
            T.Equal("fabrikam.com", TenantLookup.SuggestName("  ", " fabrikam.com "), "name: blank organization");
            T.Equal("", TenantLookup.SuggestName(null, null), "name: nothing");
        }

        static void FindChecks()
        {
            Tenant a = new Tenant(); a.Id = Id; a.Name = "Fabrikam";
            Tenant b = new Tenant(); b.Id = "Contoso.onmicrosoft.com"; b.Name = "Contoso";
            List<Tenant> l = new List<Tenant> { a, b };
            T.Check(TenantLookup.Find(l, Id.ToUpperInvariant()) == a, "find: by tenant ID");
            T.Check(TenantLookup.Find(l, "11111111-2222-3333-4444-555555555555") == null, "find: not in the list");
            T.Check(TenantLookup.Find(l, "contoso.onmicrosoft.com") == b, "find: a tenant saved by domain, by that exact text");
            T.Check(TenantLookup.Find(null, Id) == null && TenantLookup.Find(l, "") == null, "find: empty input");
            FindExistingChecks();
            DomainNameChecks();
        }

        static void FindExistingChecks()
        {
            string tid = "11111111-2222-3333-4444-555555555555";
            string other = "99999999-8888-7777-6666-555555555555";
            Tenant byId = new Tenant(); byId.Id = Id; byId.Name = "Fabrikam";
            Tenant byDomain = new Tenant(); byDomain.Id = "Contoso.onmicrosoft.com"; byDomain.Name = "Contoso";
            Tenant woodgrove = new Tenant(); woodgrove.Id = "woodgrove.com"; woodgrove.Name = "Woodgrove";
            List<Tenant> l = new List<Tenant> { byId, byDomain, woodgrove };
            List<string> asked = new List<string>();
            Func<string, string> resolve = delegate (string d)
            {
                asked.Add(d);
                if (d == "contoso.onmicrosoft.com") return other;
                if (d == "woodgrove.com") return tid;
                throw new GraphException(TenantLookup.NoTenantText);
            };
            T.Check(TenantLookup.FindExisting(l, Id.ToUpperInvariant(), null, resolve) == byId && asked.Count == 0, "existing: by tenant ID, without a network call");
            T.Check(TenantLookup.FindExisting(l, tid, new List<string> { "woodgrove.com", "fabrikam.com" }, resolve) == woodgrove, "existing: a saved domain that resolves to the same tenant ID");
            T.Check(asked.Count == 1 && asked[0] == "woodgrove.com", "existing: only the saved domains that are verified domains are asked");
            asked.Clear();
            T.Check(TenantLookup.FindExisting(l, tid, new List<string> { "contoso.onmicrosoft.com" }, resolve) == null, "existing: a verified domain of another tenant is not the same tenant");
            T.Check(TenantLookup.FindExisting(new List<Tenant> { byDomain }, tid, new List<string> { "contoso.onmicrosoft.com" }, resolve) == null, "existing: a guest sign-in cannot match a saved tenant by the account's domain");
            asked.Clear();
            T.Check(TenantLookup.FindExisting(l, tid, null, resolve) == woodgrove && asked.Count == 2, "existing: without verified domains every saved domain is asked");
            T.Check(TenantLookup.FindExisting(l, tid, new List<string>(), delegate (string d) { throw new InvalidOperationException("offline"); }) == null, "existing: a failed lookup is no match");
            T.Check(TenantLookup.FindExisting(l, tid, null, null) == null, "existing: no lookup, no match for a domain");
            T.Check(TenantLookup.FindExisting(l, "contoso.onmicrosoft.com", null, resolve) == null && TenantLookup.FindExisting(l, "", null, resolve) == null && TenantLookup.FindExisting(null, tid, null, resolve) == null, "existing: only a tenant ID is looked for");
        }

        static void DomainNameChecks()
        {
            List<string> n = TenantLookup.DomainNames("[{\"name\":\"Fabrikam.com\",\"isDefault\":true},{\"name\":\"fabrikam.onmicrosoft.com\"},{\"name\":\"fabrikam.com\"},{}]");
            T.Equal(2, n.Count, "domain names: two different names");
            T.Check(n.Contains("fabrikam.com") && n.Contains("fabrikam.onmicrosoft.com"), "domain names: lower case");
            T.Equal(0, TenantLookup.DomainNames("nonsense").Count, "domain names: not a list");
            T.Equal(0, TenantLookup.DomainNames(null).Count, "domain names: null");
        }
    }
}
