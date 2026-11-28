using System.IO;
using System.Globalization;

namespace ArchASIOControl;

/// <summary>
/// The settings the FlexASIO driver reads from FlexASIO.toml in the user profile folder.
/// A null device means "follow the Windows default".
/// </summary>
public sealed record FlexAsioConfig(
    int BufferSizeSamples,
    bool InputEnabled,
    string? InputDevice,
    string? OutputDevice,
    bool ExclusiveMode)
{
    public const int MinBufferSize = 128;
    public const int MaxBufferSize = 32768;
    public static readonly int[] ValidBufferSizes = { 128, 256, 512, 1024, 2048, 4096, 8192, 16384, 32768 };

    public static string FilePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "FlexASIO.toml");

    // Shared mode, minimum buffer size, and Windows default devices.
    public static FlexAsioConfig Defaults => new(MinBufferSize, true, null, null, false);

    /// <summary>
    /// Without a FlexASIO.toml the driver falls back to its own defaults, which would not match what the
    /// window shows. Writing ours first keeps the window and the driver in agreement.
    /// </summary>
    public static void SeedDefaultsIfMissing()
    {
        if (!File.Exists(FilePath)) Defaults.Save();
    }

    public static int NormalizeBufferSize(int bufferSize) =>
        ValidBufferSizes.Contains(bufferSize)
            ? bufferSize
            : ValidBufferSizes.MinBy(size => Math.Abs((long)size - bufferSize));

    /// <summary>Returns Defaults if the file does not exist. Throws FormatException on anything unparseable.</summary>
    public static FlexAsioConfig Load()
    {
        if (!File.Exists(FilePath)) return Defaults;

        var buffer = MinBufferSize;
        var inputEnabled = true;
        string? inputDevice = null;
        string? outputDevice = null;
        var exclusive = false;
        var section = "";

        foreach (var raw in File.ReadAllLines(FilePath))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;

            if (line[0] == '[' && line[^1] == ']')
            {
                section = line[1..^1].Trim();
                continue;
            }

            var eq = line.IndexOf('=');
            if (eq < 0) throw new FormatException($"Cannot parse line in {FilePath}: {raw}");
            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim();

            switch (section, key)
            {
                case ("", "bufferSizeSamples"):
                    buffer = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case ("input", "device"):
                    var inDev = ParseString(value);
                    inputEnabled = inDev.Length > 0; // empty string is the driver's "input off"
                    inputDevice = inDev.Length > 0 ? inDev : null;
                    break;
                case ("output", "device"):
                    outputDevice = ParseString(value);
                    break;
                case ("input", "wasapiExclusiveMode"):
                case ("output", "wasapiExclusiveMode"):
                    exclusive = ParseBool(value);
                    break;
                // other keys (backend, suggestedLatencySeconds) are rewritten from a fixed template on Save()
            }
        }

        return new FlexAsioConfig(buffer, inputEnabled, inputDevice, outputDevice, exclusive);
    }

    /// <summary>Writes the same fixed template the original GUI writes, atomically (temp file + rename).</summary>
    public void Save()
    {
        if (!ValidBufferSizes.Contains(BufferSizeSamples))
            throw new ArgumentException($"Buffer size must be one of: {string.Join(", ", ValidBufferSizes)}");

        var excl = ExclusiveMode ? "true" : "false";
        var lines = new List<string>
        {
            "backend = \"Windows WASAPI\"",
            $"bufferSizeSamples = {BufferSizeSamples}",
            "",
            "[input]",
        };
        if (!InputEnabled) lines.Add("device = \"\"");
        else if (InputDevice is not null) lines.Add($"device = \"{InputDevice}\"");
        lines.Add("suggestedLatencySeconds = 0.0");
        lines.Add($"wasapiExclusiveMode = {excl}");
        lines.Add("");
        lines.Add("[output]");
        if (OutputDevice is not null) lines.Add($"device = \"{OutputDevice}\"");
        lines.Add("suggestedLatencySeconds = 0.0");
        lines.Add($"wasapiExclusiveMode = {excl}");

        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, string.Join("\r\n", lines) + "\r\n");
        File.Move(tmp, FilePath, overwrite: true);
    }

    private static string ParseString(string value)
    {
        if (value.Length < 2 || value[0] != '"' || value[^1] != '"')
            throw new FormatException($"Expected a quoted string, got: {value}");
        return value[1..^1];
    }

    private static bool ParseBool(string value) => value switch
    {
        "true" => true,
        "false" => false,
        _ => throw new FormatException($"Expected true or false, got: {value}"),
    };
}
