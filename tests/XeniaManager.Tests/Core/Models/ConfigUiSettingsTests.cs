using XeniaManager.Core.Models.Files.Config;
using XeniaManager.Files.Models.Config;

namespace XeniaManager.Tests.Core.Models;

[TestFixture]
public class ConfigUiSettingsTests
{
    [Test, Platform("Linux")]
    public void AllSettings_OnLinux_HasNoD3D12Options()
    {
        ConfigUiDefinition settings = ConfigUiSettings.AllSettings;

        Assert.That(settings.Sections.Select(s => s.SectionName), Does.Not.Contain("D3D12"));
        ConfigSectionDefinition gpu = settings.Sections.Single(s => s.SectionName == "GPU");
        Assert.That(gpu.Options.Select(o => o.OptionName), Does.Not.Contain("render_target_path_d3d12"));
        Assert.That(gpu.Options.Single(o => o.OptionName == "gpu").ComboBoxOptions!.Keys, Does.Not.Contain("d3d12").And.Contain("vulkan"));
    }
}
