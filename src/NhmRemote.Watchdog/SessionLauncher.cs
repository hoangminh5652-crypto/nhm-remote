using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace NhmRemote.Watchdog;

/// <summary>
/// Khởi động lại 1 tiến trình bên trong phiên desktop của người dùng đang đăng nhập,
/// gọi từ một Windows Service (chạy ở Session 0, không có desktop tương tác).
/// </summary>
[SupportedOSPlatform("windows")]
internal static class SessionLauncher
{
    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSQueryUserToken(uint sessionId, out IntPtr phToken);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool DuplicateTokenEx(
        IntPtr hExistingToken, uint dwDesiredAccess, IntPtr lpTokenAttributes,
        int impersonationLevel, int tokenType, out IntPtr phNewToken);

    [DllImport("userenv.dll", SetLastError = true)]
    private static extern bool CreateEnvironmentBlock(out IntPtr lpEnvironment, IntPtr hToken, bool bInherit);

    [DllImport("userenv.dll", SetLastError = true)]
    private static extern bool DestroyEnvironmentBlock(IntPtr lpEnvironment);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcessAsUser(
        IntPtr hToken, string? lpApplicationName, string? lpCommandLine,
        IntPtr lpProcessAttributes, IntPtr lpThreadAttributes, bool bInheritHandles,
        uint dwCreationFlags, IntPtr lpEnvironment, string? lpCurrentDirectory,
        ref StartupInfo lpStartupInfo, out ProcessInformation lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int cb;
        public string? lpReserved;
        public string? lpDesktop;
        public string? lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public IntPtr hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    private const uint TokenAllAccess = 0xF01FF;
    private const int SecurityImpersonation = 2;
    private const int TokenPrimary = 1;
    private const uint CreateUnicodeEnvironment = 0x00000400;

    public static uint? GetActiveSessionId()
    {
        uint id = WTSGetActiveConsoleSessionId();
        return id == 0xFFFFFFFF ? null : id;
    }

    public static bool TryLaunchInSession(uint sessionId, string exePath)
    {
        if (!WTSQueryUserToken(sessionId, out IntPtr userToken))
            return false;

        IntPtr dupToken = IntPtr.Zero;
        IntPtr envBlock = IntPtr.Zero;
        try
        {
            if (!DuplicateTokenEx(userToken, TokenAllAccess, IntPtr.Zero, SecurityImpersonation, TokenPrimary, out dupToken))
                return false;

            CreateEnvironmentBlock(out envBlock, dupToken, false);

            var si = new StartupInfo();
            si.cb = Marshal.SizeOf<StartupInfo>();
            si.lpDesktop = "winsta0\\default";

            string workDir = Path.GetDirectoryName(exePath) ?? "";
            bool ok = CreateProcessAsUser(
                dupToken, exePath, null, IntPtr.Zero, IntPtr.Zero, false,
                CreateUnicodeEnvironment, envBlock, workDir,
                ref si, out var pi);

            if (ok)
            {
                CloseHandle(pi.hProcess);
                CloseHandle(pi.hThread);
            }
            return ok;
        }
        finally
        {
            if (envBlock != IntPtr.Zero) DestroyEnvironmentBlock(envBlock);
            if (dupToken != IntPtr.Zero) CloseHandle(dupToken);
            CloseHandle(userToken);
        }
    }
}
