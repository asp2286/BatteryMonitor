namespace BatteryMonitor.Core;

/// <summary>AirPods models with two earbuds and a charging case, by Bluetooth product ID.</summary>
/// <remarks>AirPods Max and Beats share the packet type, but their field layout has not been checked, so they are left out.</remarks>
public static class AirPodsModels
{
    public static bool IsSupported(ushort modelId) => modelId is
        0x2002 or // AirPods (1st generation)
        0x200F or // AirPods (2nd generation)
        0x2013 or // AirPods (3rd generation)
        0x2019 or // AirPods 4
        0x201B or // AirPods 4 with noise cancellation
        0x200E or // AirPods Pro
        0x2014 or // AirPods Pro 2 (Lightning)
        0x2024 or // AirPods Pro 2 (USB-C)
        0x2027;   // AirPods Pro 3
}
