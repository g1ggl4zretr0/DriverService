using System;
using SharpDX.DirectInput;

static class Devices
{
    public static (int Vid, int Pid) Ids(DeviceInstance d)
    {
        // у HID-устройств первые 4 байта ProductGuid содержат VID и PID
        var b = d.ProductGuid.ToByteArray();
        return (BitConverter.ToUInt16(b, 0), BitConverter.ToUInt16(b, 2));
    }

    public static string Brand(int vid) => vid switch
    {
        0x046D => "Logitech",
        0x044F => "Thrustmaster",
        0x0EB7 => "Fanatec",
        0x346E => "MOZA",
        0x0F0D => "HORI",
        _ => "неизвестен"
    };

    public static bool IsWheel(DeviceInstance d) => d.Type == DeviceType.Driving;

    public static string Title(DeviceInstance d) =>
        (IsWheel(d) ? "[Руль] " : "[Другое] ") + d.ProductName;
}
