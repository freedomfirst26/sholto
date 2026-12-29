using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>The summary names the computer's parts from the system's own files, and manages without any of them.</summary>
public sealed class LinuxSystemSummaryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("sholto-system").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Summary(Func<string, string?> variable) =>
        string.Join('\n', new LinuxSystemSummary("1.5.0", "Egl, Glx", _root, variable).Lines());

    private void Write(string path, string text)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    [Fact]
    public void It_names_the_system_the_processor_the_memory_the_graphics_and_the_sound()
    {
        Write("etc/os-release", "NAME=\"Ubuntu\"\nPRETTY_NAME=\"Ubuntu 24.04.1 LTS\"\n");
        Write("proc/sys/kernel/osrelease", "6.8.0-49-generic\n");
        Write("proc/cpuinfo", "processor\t: 0\nmodel name\t: AMD Ryzen 7 5800X 8-Core Processor\n");
        Write("proc/meminfo", "MemTotal:       33554432 kB\nMemFree: 1 kB\n");
        Write("proc/asound/cards", " 0 [PCH            ]: HDA-Intel - HDA Intel PCH\n                      HDA Intel PCH at 0xf7 irq 31\n 1 [DDJFLX4        ]: USB-Audio - DDJ-FLX4\n                      at usb-0000:00\n");
        Write("run/pipewire-0", "");
        Directory.CreateDirectory(Path.Combine(_root, "sys/class/drm/card0-HDMI-A-1"));
        Directory.CreateDirectory(Path.Combine(_root, "sys/class/drm/card0/device"));
        Directory.CreateSymbolicLink(Path.Combine(_root, "sys/class/drm/card0/device/driver"), "../../../bus/pci/drivers/amdgpu");

        var summary = Summary(name => name switch
        {
            "XDG_RUNTIME_DIR" => Path.Combine(_root, "run"),
            "XDG_CURRENT_DESKTOP" => "GNOME",
            "XDG_SESSION_TYPE" => "wayland",
            _ => null,
        });

        Assert.Contains("Sholto 1.5.0", summary);
        Assert.Contains("Linux: Ubuntu 24.04.1 LTS, kernel 6.8.0-49-generic", summary);
        Assert.Contains("Desktop: GNOME on wayland", summary);
        Assert.Contains("Processor: AMD Ryzen 7 5800X 8-Core Processor, ", summary);
        Assert.Contains("AVX2 ", summary);
        Assert.Contains("AVX-512 ", summary);
        Assert.Contains("Memory: 32.0 GB", summary);
        Assert.Contains("Graphics: amdgpu; renderers tried in this order: Egl, Glx", summary);
        Assert.Contains("Sound server: PipeWire", summary);
        Assert.Contains("Sound cards: HDA-Intel - HDA Intel PCH; USB-Audio - DDJ-FLX4", summary);
        Assert.Contains(".NET", summary);
    }

    [Fact]
    public void With_nothing_to_read_it_says_so()
    {
        var summary = Summary(_ => null);

        Assert.Contains("Linux: not known, kernel not known", summary);
        Assert.Contains("Sound cards: none found", summary);
    }
}
