using System.Runtime.Versioning;
using XeniaManager.Core.Manage;
using XeniaManager.Core.Models.Game;

namespace XeniaManager.Tests.Core.Manage;

[TestFixture]
public class ShortcutManagerTests
{
    [Test, Platform("Linux")]
    [UnsupportedOSPlatform("windows")]
    public void CreateDesktopEntry_QuotesTitleAndDisc()
    {
        string directory = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Game game = new Game { Title = "Say \"Hi\": 100% $5" };
            game.Artwork.Icon = "Icon.ico";

            string path = ShortcutManager.CreateDesktopEntry(game, directory, 2);

            string exec = File.ReadAllLines(path).Single(l => l.StartsWith("Exec="));
            Assert.That(exec, Does.EndWith(@" ""Say \\""Hi\\"": 100%% \\$5"" ""--disc"" ""2"""));
            Assert.That(File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserExecute), Is.True);
            // No icon file for this game: falls back to the theme icon
            Assert.That(File.ReadAllLines(path), Does.Contain("Icon=applications-games"));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
