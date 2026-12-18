using XeniaManager.Core.Manage;

namespace XeniaManager.Tests.Core.Manage;

[TestFixture]
public class ConfigManagerTests
{
    [Test]
    public void GetCustomEmulatorConfigPath_UsesExecutableNameThenOnlyConfig()
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string exe = Path.Combine(folder, "xenia_canary.exe");
            string appImage = Path.Combine(folder, "xenia_canary_linux.AppImage");

            // Nothing on disk yet: the name derived from the executable
            Assert.That(ConfigManager.GetCustomEmulatorConfigPath(exe), Is.EqualTo(Path.Combine(folder, "xenia-canary.config.toml")));

            // The AppImage's name doesn't match its config, which is the only one in the folder
            string config = Path.Combine(folder, "xenia-canary.config.toml");
            File.WriteAllText(config, "");
            Assert.That(ConfigManager.GetCustomEmulatorConfigPath(appImage), Is.EqualTo(config));

            // Two candidates: no guessing
            File.WriteAllText(Path.Combine(folder, "other.config.toml"), "");
            Assert.That(ConfigManager.GetCustomEmulatorConfigPath(appImage), Is.EqualTo(Path.Combine(folder, "xenia-canary-linux.config.toml")));

            Assert.That(ConfigManager.GetCustomEmulatorConfigPath(null), Is.Empty);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
