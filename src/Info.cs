using System.Reflection;
[assembly: AssemblyTitle("Nitido")]
[assembly: AssemblyProduct("Nitido")]
[assembly: AssemblyCompany("Yumebits")]
[assembly: AssemblyCopyright("© 2026 Yumebits. GPL-3.0")]
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Nitido
{
    public static class Info
    {
        // "usuario/repositorio" de GitHub. Vacío = sin página del proyecto: se ocultan los avisos de versión y los reportes solo se copian.
#if TEST
        public static string Repo = System.Environment.GetEnvironmentVariable("NREPO") ?? "";
#else
        public static readonly string Repo = "yumebits/nitido";
#endif
    }
}
