namespace ArchASIOControl;

/// <summary>
/// "-defaults" writes a default FlexASIO.toml if none exists, then exits without opening a window.
/// The installer runs it so a working configuration exists right after installing.
/// </summary>
public static class CommandLine
{
    /// <summary>Returns the exit code if the arguments asked for a headless action, or null to open the window.</summary>
    public static int? TryRun(string[] args)
    {
        if (args is not ["-defaults"]) return null;

        FlexAsioConfig.SeedDefaultsIfMissing();
        return 0;
    }
}
