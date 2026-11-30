using System.Runtime.CompilerServices;

namespace FunctionalTests.Base;

public sealed class SkipOnAppVeyorAttribute : FactAttribute
{
    public SkipOnAppVeyorAttribute([CallerFilePath] string? sourceFilePath = null, [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        if (string.Equals(Environment.GetEnvironmentVariable("Appveyor"), "TRUE", StringComparison.OrdinalIgnoreCase))
        {
            Skip = "This test is skipped on AppVeyor.";
        }
    }
}
