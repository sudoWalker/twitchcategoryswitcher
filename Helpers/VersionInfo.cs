using System.Reflection;

namespace TwitchCategorySwitcher.Helpers;

public static class VersionInfo
{
    public static string DisplayVersion
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is null ? "0.1" : $"{version.Major}.{version.Minor}.{version.Build}";
        }
    }
}
