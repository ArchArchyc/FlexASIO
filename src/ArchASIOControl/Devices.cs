using NAudio.CoreAudioApi;

namespace ArchASIOControl;

/// <summary>Active Windows audio endpoints, by friendly name.</summary>
public static class Devices
{
    public static List<string> Outputs() => Enumerate(DataFlow.Render);

    public static List<string> Inputs() => Enumerate(DataFlow.Capture);

    private static List<string> Enumerate(DataFlow flow)
    {
        using var enumerator = new MMDeviceEnumerator();
        var names = new List<string>();
        foreach (var device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
        {
            names.Add(device.FriendlyName);
            device.Dispose();
        }
        return names;
    }
}
