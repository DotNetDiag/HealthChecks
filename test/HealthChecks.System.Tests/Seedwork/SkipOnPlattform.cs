using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HealthChecks.System.Tests.Seedwork;

public static class Platform
{
    public const string WINDOWS = "WINDOWS";
    public const string LINUX = "LINUX";
    public const string OSX = "OSX";
}

public sealed class SkipOnPlatformAttribute : FactAttribute
{
    public SkipOnPlatformAttribute(string[] platforms, [CallerFilePath] string? sourceFilePath = null, [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        foreach (var platform in platforms)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Create(platform)))
            {
                Skip = $"This test is skipped on {platform}.";
                break;
            }
        }
    }
}
