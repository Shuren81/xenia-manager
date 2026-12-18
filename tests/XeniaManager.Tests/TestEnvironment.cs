using System.Runtime.CompilerServices;
using XeniaManager.Core.Utilities;

namespace XeniaManager.Tests;

internal static class TestEnvironment
{
    /// <summary>The base directory the app would use on this machine, captured before tests redirect it.</summary>
    public static string DefaultBaseDirectory { get; private set; } = string.Empty;

    // Keep test data next to the test binaries: on Linux the default is the user's real ~/.local/share/XeniaManager
    [ModuleInitializer]
    internal static void Init()
    {
        DefaultBaseDirectory = AppPathResolver.BaseDirectory();
        AppPathResolver.SetBaseDirectory(AppContext.BaseDirectory);
    }
}
