using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("NotifyVice")]
[assembly: AssemblyDescription("Sends messages to Windows devices in Intune")]
[assembly: AssemblyProduct("NotifyVice")]
[assembly: AssemblyCompany("Daniel L. Baldissera")]
[assembly: AssemblyCopyright("Copyright © 2026 Daniel L. Baldissera")]
[assembly: AssemblyVersion("0.0.2.0")]
[assembly: AssemblyFileVersion("0.0.2.0")]
[assembly: AssemblyInformationalVersion("0.0.2")]
[assembly: ComVisible(false)]
// Load Windows DLLs from System32 only, never from the folder NotifyVice runs from.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.5", FrameworkDisplayName = ".NET Framework 4.5")]
