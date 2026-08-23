using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace CodeAtlas.Web.Services;

public sealed class OutputDirectoryOpener {
    public void Open(string directoryPath) {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath)) throw new DirectoryNotFoundException("出力先フォルダーがまだ存在しません。");

        var fullPath = Path.GetFullPath(directoryPath);
        if (!OperatingSystem.IsWindows() || Environment.UserInteractive) {
            OpenInCurrentSession(fullPath);
            return;
        }

        WindowsInteractiveSessionLauncher.OpenDirectory(fullPath);
    }

    private static void OpenInCurrentSession(string directoryPath) {
        var startInfo = new ProcessStartInfo { FileName = "explorer.exe", UseShellExecute = true };
        startInfo.ArgumentList.Add(directoryPath);
        Process.Start(startInfo);
    }
}

internal static class WindowsInteractiveSessionLauncher {
    private const uint CreateUnicodeEnvironment = 0x00000400;
    private const int WtsActive = 0;
    private const uint InvalidSessionId = 0xFFFFFFFF;

    public static void OpenDirectory(string directoryPath) {
        var sessionId = FindActiveSessionId();
        if (sessionId < 0) throw new InvalidOperationException("サインイン中のWindowsユーザーセッションが見つかりません。");
        if (!WTSQueryUserToken((uint)sessionId, out var userToken)) ThrowWindowsError("対話ユーザーのアクセストークンを取得できませんでした。");

        using (userToken) {
            LaunchExplorer(userToken, directoryPath);
        }
    }

    private static int FindActiveSessionId() {
        if (WTSEnumerateSessions(IntPtr.Zero, 0, 1, out var sessionBuffer, out var sessionCount)) {
            try {
                var itemSize = Marshal.SizeOf<WtsSessionInfo>();
                for (var index = 0; index < sessionCount; index++) {
                    var session = Marshal.PtrToStructure<WtsSessionInfo>(IntPtr.Add(sessionBuffer, index * itemSize));
                    if (session.State == WtsActive) return session.SessionId;
                }
            } finally {
                WTSFreeMemory(sessionBuffer);
            }
        }

        var consoleSessionId = WTSGetActiveConsoleSessionId();
        return consoleSessionId == InvalidSessionId ? -1 : (int)consoleSessionId;
    }

    private static void LaunchExplorer(SafeAccessTokenHandle userToken, string directoryPath) {
        var explorerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        var commandLine = new StringBuilder($"\"{explorerPath}\" \"{directoryPath}\"");
        var startupInfo = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Desktop = @"winsta0\default" };
        var environment = IntPtr.Zero;

        try {
            var creationFlags = CreateEnvironmentBlock(out environment, userToken, false) ? CreateUnicodeEnvironment : 0;
            if (!CreateProcessAsUser(userToken, explorerPath, commandLine, IntPtr.Zero, IntPtr.Zero, false, creationFlags, environment, directoryPath, ref startupInfo, out var processInfo)) {
                ThrowWindowsError("対話ユーザーのセッションで出力フォルダーを開けませんでした。");
            }

            CloseHandle(processInfo.Process);
            CloseHandle(processInfo.Thread);
        } finally {
            if (environment != IntPtr.Zero) DestroyEnvironmentBlock(environment);
        }
    }

    private static void ThrowWindowsError(string message) {
        var errorCode = Marshal.GetLastWin32Error();
        throw new InvalidOperationException($"{message} Windowsエラー: {errorCode} ({new Win32Exception(errorCode).Message})");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WtsSessionInfo {
        public int SessionId;
        public IntPtr WindowStationName;
        public int State;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo {
        public int Size;
        public string? Reserved;
        public string? Desktop;
        public string? Title;
        public int X;
        public int Y;
        public int XSize;
        public int YSize;
        public int XCountChars;
        public int YCountChars;
        public int FillAttribute;
        public int Flags;
        public short ShowWindow;
        public short Reserved2Size;
        public IntPtr Reserved2;
        public IntPtr StandardInput;
        public IntPtr StandardOutput;
        public IntPtr StandardError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation {
        public IntPtr Process;
        public IntPtr Thread;
        public int ProcessId;
        public int ThreadId;
    }

    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSEnumerateSessions(IntPtr server, int reserved, int version, out IntPtr sessionInfo, out int count);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr memory);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSQueryUserToken(uint sessionId, out SafeAccessTokenHandle token);

    [DllImport("userenv.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateEnvironmentBlock(out IntPtr environment, SafeAccessTokenHandle token, [MarshalAs(UnmanagedType.Bool)] bool inherit);

    [DllImport("userenv.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyEnvironmentBlock(IntPtr environment);

    [DllImport("advapi32.dll", EntryPoint = "CreateProcessAsUserW", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessAsUser(SafeAccessTokenHandle token, string applicationName, StringBuilder commandLine, IntPtr processAttributes,
        IntPtr threadAttributes, [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint creationFlags, IntPtr environment, string currentDirectory,
        ref StartupInfo startupInfo, out ProcessInformation processInformation);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
