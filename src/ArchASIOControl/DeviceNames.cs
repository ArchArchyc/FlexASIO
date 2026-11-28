using System.Text.RegularExpressions;

namespace ArchASIOControl;

/// <summary>
/// Windows numbers duplicate endpoints into friendly names, e.g. "Speakers (3- USB Audio Device)",
/// and the number changes when a device moves to another USB port. Ported from the original GUI.
/// </summary>
public static class DeviceNames
{
    public static string StripOrdinals(string name)
    {
        name = Regex.Replace(name, @"^\d+ - ", "");
        return Regex.Replace(name, @"\(\d+- ", "(");
    }

    /// <summary>
    /// A pinned name that is no longer present would make the driver refuse to load.
    /// Returns the name unchanged if it is present (or nothing can be checked), the same device
    /// under its new number if that match is unambiguous, otherwise null (follow the Windows default).
    /// </summary>
    public static string? Heal(string? pinned, IReadOnlyList<string> available)
    {
        if (string.IsNullOrEmpty(pinned) || available.Count == 0 || available.Contains(pinned))
            return pinned;

        var stripped = StripOrdinals(pinned);
        var matches = available.Where(name => StripOrdinals(name) == stripped).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }
}
