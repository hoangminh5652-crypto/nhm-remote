using System.Diagnostics;

namespace NhmRemote.Services;

/// <summary>
/// Bat/tat tay cam gan san cua may ROG Xbox Ally, de khong tranh "tay cam so 1"
/// voi tay cam ao cua Moonlight/Sunshine khi stream game.
/// Can quyen Admin (Disable-PnpDevice) nen moi lan bam se hien UAC 1 lan.
/// </summary>
public static class GamepadControlService
{
    private const string FriendlyNamePattern = "*ROG Xbox Ally*Gamepad*";

    public static bool RequestDisable() => RunElevatedPowerShell(
        $"Get-PnpDevice -FriendlyName '{FriendlyNamePattern}' | Disable-PnpDevice -Confirm:$false");

    public static bool RequestEnable() => RunElevatedPowerShell(
        $"Get-PnpDevice -FriendlyName '{FriendlyNamePattern}' | Enable-PnpDevice -Confirm:$false");

    private static bool RunElevatedPowerShell(string command)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -WindowStyle Hidden -Command \"{command}\"",
                UseShellExecute = true,
                Verb = "runas"
            };
            using var p = Process.Start(psi);
            return true; // Da gui yeu cau; nguoi dung co the da tu choi UAC ma ta khong biet chac
        }
        catch
        {
            return false;
        }
    }
}
