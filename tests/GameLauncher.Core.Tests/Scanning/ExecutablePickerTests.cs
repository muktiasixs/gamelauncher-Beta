using GameLauncher.Core.Scanning;

namespace GameLauncher.Core.Tests.Scanning;

public sealed class ExecutablePickerTests
{
    [Fact]
    public void Pick_prefers_exe_named_like_folder()
    {
        var chosen = ExecutablePicker.Pick("Hades", new[]
        {
            new ExecutableCandidate("Hades/UnityCrashHandler64.exe", "UnityCrashHandler64.exe", 9_000_000),
            new ExecutableCandidate("Hades/Hades.exe", "Hades.exe", 1_000_000)
        });

        Assert.Equal("Hades.exe", chosen?.FileName);
    }

    [Fact]
    public void Pick_accepts_partial_name_match()
    {
        var chosen = ExecutablePicker.Pick("Hollow Knight", new[]
        {
            new ExecutableCandidate("Hollow Knight/hl.exe", "hl.exe", 8_000_000),
            new ExecutableCandidate("Hollow Knight/hollow_knight_launcher.exe", "hollow_knight_launcher.exe", 2_000_000)
        });

        Assert.Equal("hollow_knight_launcher.exe", chosen?.FileName);
    }

    [Fact]
    public void Pick_uses_size_when_names_are_equal()
    {
        var chosen = ExecutablePicker.Pick("Game", new[]
        {
            new ExecutableCandidate("a/Game.exe", "Game.exe", 1_000_000),
            new ExecutableCandidate("b/Game.exe", "Game.exe", 10_000_000)
        });

        Assert.Equal("b/Game.exe", chosen?.RelativePath);
    }

    [Fact]
    public void Pick_ignores_junk_names()
    {
        var chosen = ExecutablePicker.Pick("Game", new[]
        {
            new ExecutableCandidate("Game/setup.exe", "setup.exe", 5_000_000),
            new ExecutableCandidate("Game/UnityCrashHandler64.exe", "UnityCrashHandler64.exe", 5_000_000),
            new ExecutableCandidate("Game/crashreport.exe", "crashreport.exe", 5_000_000)
        });

        Assert.Null(chosen);
    }

    [Fact]
    public void Pick_penalizes_junk_directories()
    {
        var chosen = ExecutablePicker.Pick("Game", new[]
        {
            new ExecutableCandidate("redist/Game.exe", "Game.exe", 10_000_000),
            new ExecutableCandidate("Game/Game.exe", "Game.exe", 1_000_000)
        });

        Assert.Equal("Game/Game.exe", chosen?.RelativePath);
    }

    [Fact]
    public void Pick_prefers_startup_launcher_over_bigger_engine_exe()
    {
        var candidates = new[]
        {
            new ExecutableCandidate("Hypnosis App 2-1.014/app.exe", "app.exe", 67_058_696),
            new ExecutableCandidate("Hypnosis App 2-1.014/startup.exe", "startup.exe", 6_424_584)
        };

        var chosen = ExecutablePicker.Pick("Hypnosis App 2-1.014", candidates);

        Assert.Equal("Hypnosis App 2-1.014/startup.exe", chosen?.RelativePath);
    }

    [Fact]
    public void Pick_is_deterministic_for_ties()
    {
        var chosen = ExecutablePicker.Pick("Game", new[]
        {
            new ExecutableCandidate("b/Game.exe", "Game.exe", 1_000_000),
            new ExecutableCandidate("a/Game.exe", "Game.exe", 1_000_000)
        });

        Assert.Equal("a/Game.exe", chosen?.RelativePath);
    }
}
