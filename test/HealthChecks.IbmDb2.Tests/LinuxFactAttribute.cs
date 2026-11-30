using System.Runtime.CompilerServices;

namespace HealthChecks.IbmDb2.Tests;

public sealed class LinuxFactAttribute : FactAttribute
{
    public LinuxFactAttribute([CallerFilePath] string? sourceFilePath = null, [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip = "IBM Db2 container tests require the Linux IBM Db2 provider package.";
        }
    }
}
