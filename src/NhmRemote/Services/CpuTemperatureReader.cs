using System.Management;
using System.Runtime.Versioning;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public static class CpuTemperatureReader
{
    /// <summary>
    /// Thu doc nhiet do CPU qua WMI (root\WMI, MSAcpi_ThermalZoneTemperature).
    /// Khong phai may nao cung ho tro; tra ve null neu khong doc duoc, khong nem loi.
    /// </summary>
    public static double? TryRead()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");

            foreach (ManagementObject obj in searcher.Get())
            {
                // Gia tri tra ve theo don vi 0.1 Kelvin
                var raw = obj["CurrentTemperature"];
                if (raw is null) continue;
                double kelvinTenths = Convert.ToDouble(raw);
                double celsius = (kelvinTenths / 10.0) - 273.15;
                if (celsius is > -50 and < 150) return Math.Round(celsius, 1);
            }
        }
        catch
        {
            // Khong co quyen, khong ho tro, hoac dich vu WMI loi -> an o tren UI
        }
        return null;
    }
}
