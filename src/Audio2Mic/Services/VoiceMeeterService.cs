using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Audio2Mic.Services;

internal sealed class VoiceMeeterService : IDisposable
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int LoginDelegate();
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int LogoutDelegate();
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetFloatDelegate([MarshalAs(UnmanagedType.LPStr)] string name, float value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetStringDelegate(
        [MarshalAs(UnmanagedType.LPStr)] string name,
        [MarshalAs(UnmanagedType.LPStr)] string value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetFloatDelegate([MarshalAs(UnmanagedType.LPStr)] string name, out float value);

    private readonly LogService log;
    private readonly object gate = new();
    private IntPtr library;
    private LoginDelegate? login;
    private LogoutDelegate? logout;
    private SetFloatDelegate? setFloat;
    private SetStringDelegate? setString;
    private GetFloatDelegate? getFloat;
    private bool disposed;

    internal VoiceMeeterService(LogService log) => this.log = log;

    internal bool IsInstalled => GetRemoteDllPath() is not null && GetExecutablePath() is not null;

    internal VoiceMeeterResult Configure()
    {
        lock (gate)
        {
            if (disposed)
                return VoiceMeeterResult.Fail("VoiceMeeter 服务已经关闭。");
            try
            {
                var executable = GetExecutablePath();
                var remoteDll = GetRemoteDllPath();
                if (executable is null || remoteDll is null)
                    return VoiceMeeterResult.Fail("未安装 VoiceMeeter Banana；↓ 试听仍可使用。");

                EnsureRunning(executable);
                LoadApi(remoteDll);
                var connected = false;
                for (var attempt = 0; attempt < 20; attempt++)
                {
                    if (login!() == 0)
                    {
                        connected = true;
                        break;
                    }
                    Thread.Sleep(250);
                }
                if (!connected)
                    return VoiceMeeterResult.Fail("VoiceMeeter 启动超时；↓ 试听仍可使用。");

                try
                {
                    foreach (var command in VoiceMeeterRouting.Build())
                    {
                        var result = command.FloatValue.HasValue
                            ? setFloat!(command.Name, command.FloatValue.Value)
                            : setString!(command.Name, command.StringValue!);
                        if (result < 0)
                            throw new InvalidOperationException($"{command.Name} 被 VoiceMeeter 拒绝：{result}");
                    }

                    if (getFloat!("Strip[3].B1", out var soundboardRoute) < 0 || soundboardRoute < 0.5F)
                        throw new InvalidOperationException("B1 路由校验失败。");
                }
                finally
                {
                    logout!();
                }

                log.Write("VOICEMEETER READY");
                return VoiceMeeterResult.Ok("VoiceMeeter B1 路由已就绪。");
            }
            catch (Exception exception)
            {
                log.Write("VOICEMEETER ERROR " + exception);
                return VoiceMeeterResult.Fail("VoiceMeeter 配置失败；↓ 试听仍可使用。");
            }
        }
    }

    internal void OpenControlPanel()
    {
        var executable = GetExecutablePath();
        if (executable is not null)
            Process.Start(new ProcessStartInfo(executable) { UseShellExecute = true });
    }

    internal void Shutdown()
    {
        lock (gate)
        {
            if (disposed)
                return;
            try
            {
                var remoteDll = GetRemoteDllPath();
                if (remoteDll is not null)
                {
                    LoadApi(remoteDll);
                    if (login!() == 0)
                    {
                        try { setFloat!("Command.Shutdown", 1F); }
                        finally { logout!(); }
                    }
                }

                Thread.Sleep(750);
                foreach (var processName in new[] { "voicemeeterpro_x64", "voicemeeterpro" })
                {
                    foreach (var process in Process.GetProcessesByName(processName))
                    {
                        using (process)
                        {
                            if (!process.HasExited && !process.WaitForExit(750))
                                process.Kill(entireProcessTree: true);
                        }
                    }
                }
                log.Write("VOICEMEETER SHUTDOWN");
            }
            catch (Exception exception)
            {
                log.Write("VOICEMEETER SHUTDOWN ERROR " + exception);
            }
        }
    }

    private static void EnsureRunning(string executable)
    {
        if (Process.GetProcessesByName("voicemeeterpro_x64").Length > 0 ||
            Process.GetProcessesByName("voicemeeterpro").Length > 0)
            return;
        Process.Start(new ProcessStartInfo(executable)
        {
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = Path.GetDirectoryName(executable)
        });
        Thread.Sleep(750);
    }

    private void LoadApi(string remoteDll)
    {
        if (library != IntPtr.Zero)
            return;
        library = NativeLibrary.Load(remoteDll);
        login = GetDelegate<LoginDelegate>("VBVMR_Login");
        logout = GetDelegate<LogoutDelegate>("VBVMR_Logout");
        setFloat = GetDelegate<SetFloatDelegate>("VBVMR_SetParameterFloat");
        setString = GetDelegate<SetStringDelegate>("VBVMR_SetParameterStringA");
        getFloat = GetDelegate<GetFloatDelegate>("VBVMR_GetParameterFloat");
    }

    private T GetDelegate<T>(string export) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, export));

    private static string? GetRemoteDllPath() => CandidateInstallDirectories()
        .Select(path => Path.Combine(path, "VoicemeeterRemote64.dll"))
        .FirstOrDefault(File.Exists);

    private static string? GetExecutablePath() => CandidateInstallDirectories()
        .SelectMany(path => new[]
        {
            Path.Combine(path, "voicemeeterpro_x64.exe"),
            Path.Combine(path, "voicemeeterpro.exe")
        })
        .FirstOrDefault(File.Exists);

    private static IEnumerable<string> CandidateInstallDirectories()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
        })
        {
            if (string.IsNullOrWhiteSpace(root))
                continue;
            var candidate = Path.Combine(root, "VB", "Voicemeeter");
            if (seen.Add(candidate))
                yield return candidate;
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
                return;
            disposed = true;
            if (library != IntPtr.Zero)
            {
                NativeLibrary.Free(library);
                library = IntPtr.Zero;
            }
        }
    }
}

internal sealed record VoiceMeeterResult(bool Success, string Message)
{
    internal static VoiceMeeterResult Ok(string message) => new(true, message);
    internal static VoiceMeeterResult Fail(string message) => new(false, message);
}
