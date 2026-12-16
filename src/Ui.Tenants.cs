namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The main window's side of connecting a tenant: the Add tenant window, and taking the result into use.
    public sealed partial class MainForm
    {
        // Opens the Add tenant window (sign in with Microsoft). The tenant that comes back is saved, signed in and used.
        void AddTenant()
        {
            using (AddTenantDialog d = new AddTenantDialog(theme, Tenant.Load()))
            {
                if (d.ShowDialog(this) != DialogResult.OK || d.Added == null) return;
                AdoptTenant(d.Added);
            }
        }

        // Add tenant while there is no tenant yet, else the Tenants window.
        void AddOrManageTenants()
        {
            if (RealTenantCount() == 0) AddTenant();
            else ManageTenants();
        }

        // Saves a tenant that was just connected (unless it was in the list), keeps its session and switches to it.
        void AdoptTenant(TenantAdded a)
        {
            if (a == null || a.Tenant == null) return;
            Tenant demoEntry = null;
            foreach (Tenant x in tenants) if (x.Key == DemoId) demoEntry = x;
            List<Tenant> saved = Tenant.Load();
            Tenant use = TenantLookup.Find(saved, a.Tenant.Id);
            if (use == null)
            {
                saved.Add(a.Tenant);
                Tenant.Save(saved);
                use = a.Tenant;
                Count("tenant_add");
            }
            tenants = saved;
            if (demoEntry != null && !startedDemo) tenants.Add(demoEntry);
            // A tenant added without signing in has no session yet. The first use asks for the sign-in.
            if (a.Api != null)
            {
                sessions[use.Key] = a.Api;
                ScrubNames.AddApi(a.Api);
                CountFact(UsageFacts.SignIn(a.MethodUsed));
            }
            Use(use);
        }
    }
}
