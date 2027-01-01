using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace EndfieldSilent
{
    internal static class Program
    {
        private const uint CREATE_SUSPENDED = 0x00000004;
        private const uint CREATE_NO_WINDOW = 0x08000000;
        private const uint EXTENDED_STARTUPINFO_PRESENT = 0x00080000;
        private const uint STARTF_USESHOWWINDOW = 0x00000001;
        private const ushort SW_HIDE = 0;
        private const uint INFINITE = 0xFFFFFFFF;
        private const uint PROC_THREAD_ATTRIBUTE_PARENT_PROCESS = 0x00020000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public uint dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public ushort wShowWindow, cbReserved2;
            public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct STARTUPINFOEX
        {
            public STARTUPINFO StartupInfo;
            public IntPtr lpAttributeList;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess, hThread;
            public uint dwProcessId, dwThreadId;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcess(string lpApplicationName, string lpCommandLine,
            IntPtr lpProcessAttributes, IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags,
            IntPtr lpEnvironment, string lpCurrentDirectory, ref STARTUPINFO lpStartupInfo,
            out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcess(string lpApplicationName, string lpCommandLine,
            IntPtr lpProcessAttributes, IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags,
            IntPtr lpEnvironment, string lpCurrentDirectory, ref STARTUPINFOEX lpStartupInfo,
            out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool InitializeProcThreadAttributeList(IntPtr lpAttributeList, int dwAttributeCount,
            int dwFlags, ref IntPtr lpSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool UpdateProcThreadAttribute(IntPtr lpAttributeList, uint dwFlags,
            IntPtr attribute, ref IntPtr lpValue, IntPtr cbSize, IntPtr lpPreviousValue, IntPtr lpReturnSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern void DeleteProcThreadAttributeList(IntPtr lpAttributeList);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint ResumeThread(IntPtr hThread);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        private static string LogPath
        {
            get { return Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".", "run.log"); }
        }

        private static void Log(string message)
        {
            try
            {
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n",
                    new UTF8Encoding(false));
            }
            catch { }
        }

        private static void KillParent(PROCESS_INFORMATION parentInfo)
        {
            TerminateProcess(parentInfo.hProcess, 0);
            CloseHandle(parentInfo.hProcess);
            CloseHandle(parentInfo.hThread);
        }
        private static void Fail(string message)
        {
            string full = message + "\n\n错误码: " + Marshal.GetLastWin32Error();
            Log("FAIL: " + message + " (err=" + Marshal.GetLastWin32Error() + ")");
            MessageBoxW(IntPtr.Zero, full, "终末地静默启动", 0x10);
            Environment.ExitCode = 1;
        }

        private static string Quote(string path) { return "\"" + path + "\""; }

        private static bool ValidGame(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
            return string.Equals(Path.GetFileName(path), "Endfield.exe", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsVersionDirName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string[] parts = name.Split('.');
            if (parts.Length < 2) return false;
            foreach (string part in parts)
            {
                if (part.Length == 0) return false;
                foreach (char c in part)
                    if (c < '0' || c > '9') return false;
            }
            return true;
        }

        private static string ParentExeIn(string dir)
        {
            string games = Path.Combine(dir, "Games.exe");
            if (File.Exists(games)) return games;
            string launcher = Path.Combine(dir, "Launcher.exe");
            if (File.Exists(launcher)) return launcher;
            return null;
        }

        private static string ResolveParent(string requestedParent, string game)
        {
            string root = null;
            if (!string.IsNullOrWhiteSpace(requestedParent))
            {
                try
                {
                    string full = Path.GetFullPath(requestedParent);
                    string dir = Directory.Exists(full) ? full : Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        string dirName = Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                        if (IsVersionDirName(dirName)) root = Path.GetDirectoryName(dir);
                        else if (Directory.Exists(full) || File.Exists(full)) root = dir;
                    }
                }
                catch { }
            }
            if (string.IsNullOrEmpty(root) && !string.IsNullOrEmpty(game))
            {
                try
                {
                    string gameDir = Path.GetDirectoryName(Path.GetFullPath(game));
                    if (!string.IsNullOrEmpty(gameDir))
                    {
                        string gamesDir = Path.GetDirectoryName(gameDir);
                        if (!string.IsNullOrEmpty(gamesDir))
                        {
                            string candidate = Path.GetDirectoryName(gamesDir);
                            if (!string.IsNullOrEmpty(candidate) && Directory.Exists(candidate)) root = candidate;
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            {
                string best = null;
                Version bestVersion = null;
                foreach (string dir in Directory.GetDirectories(root))
                {
                    string name = Path.GetFileName(dir);
                    Version version;
                    if (!IsVersionDirName(name) || !Version.TryParse(name, out version)) continue;
                    string exe = ParentExeIn(dir);
                    if (exe == null) continue;
                    if (bestVersion == null || version > bestVersion)
                    {
                        bestVersion = version;
                        best = exe;
                    }
                }
                if (best != null) return best;
                string direct = ParentExeIn(root);
                if (direct != null) return direct;
            }
            if (!string.IsNullOrWhiteSpace(requestedParent) && (File.Exists(requestedParent) || Directory.Exists(requestedParent)))
            {
                if (Directory.Exists(requestedParent)) return ParentExeIn(Path.GetFullPath(requestedParent));
                return Path.GetFullPath(requestedParent);
            }
            return null;
        }

        private static int Main(string[] args)
        {
            Log("start, args=" + string.Join(" ", args));
            string game = null, parent = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--game" && i + 1 < args.Length) game = args[++i];
                else if (args[i] == "--parent" && i + 1 < args.Length) parent = args[++i];
            }

            if (!ValidGame(game))
            {
                Fail("找不到有效的 Endfield.exe。\n请用 --game 指定游戏路径。");
                return 1;
            }
            string requestedParent = parent;
            parent = ResolveParent(requestedParent, game);
            if (string.IsNullOrWhiteSpace(parent) || !File.Exists(parent))
            {
                Fail("找不到官方启动器作为父进程。\n请用 --parent 指定 Games.exe 或 Launcher.exe。");
                return 1;
            }

            game = Path.GetFullPath(game);
            parent = Path.GetFullPath(parent);
            string gameDir = Path.GetDirectoryName(game);
            string parentDir = Path.GetDirectoryName(parent);
            Log("game=" + game + " parent=" + parent + (requestedParent != null && !string.Equals(requestedParent, parent, StringComparison.OrdinalIgnoreCase) ? " (requested " + requestedParent + ")" : ""));

            STARTUPINFO si = new STARTUPINFO();
            si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
            si.dwFlags = STARTF_USESHOWWINDOW;
            si.wShowWindow = SW_HIDE;
            PROCESS_INFORMATION parentInfo;
            if (!CreateProcess(parent, Quote(parent), IntPtr.Zero, IntPtr.Zero, false,
                    CREATE_SUSPENDED | CREATE_NO_WINDOW, IntPtr.Zero, parentDir, ref si, out parentInfo))
            {
                Fail("创建官方启动器父进程失败。");
                return 1;
            }
            Log("parent process created pid=" + parentInfo.dwProcessId);

            IntPtr attrList = IntPtr.Zero;
            try
            {
                IntPtr size = IntPtr.Zero;
                InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref size);
                if (size == IntPtr.Zero) { KillParent(parentInfo); Fail("准备父进程属性失败。"); return 1; }
                attrList = Marshal.AllocHGlobal(size);
                if (!InitializeProcThreadAttributeList(attrList, 1, 0, ref size))
                {
                    KillParent(parentInfo);
                    Fail("初始化父进程属性失败。");
                    return 1;
                }
                if (!UpdateProcThreadAttribute(attrList, 0, (IntPtr)PROC_THREAD_ATTRIBUTE_PARENT_PROCESS,
                        ref parentInfo.hProcess, (IntPtr)IntPtr.Size, IntPtr.Zero, IntPtr.Zero))
                {
                    KillParent(parentInfo);
                    Fail("设置父进程属性失败。");
                    return 1;
                }
                Log("attributes ready");

                STARTUPINFOEX siex = new STARTUPINFOEX();
                siex.StartupInfo.cb = Marshal.SizeOf(typeof(STARTUPINFOEX));
                siex.lpAttributeList = attrList;
                PROCESS_INFORMATION gameInfo;
                if (!CreateProcess(game, Quote(game), IntPtr.Zero, IntPtr.Zero, false,
                        EXTENDED_STARTUPINFO_PRESENT | CREATE_SUSPENDED | CREATE_NO_WINDOW,
                        IntPtr.Zero, gameDir, ref siex, out gameInfo))
                {
                    KillParent(parentInfo);
                    Fail("创建游戏进程失败。");
                    return 1;
                }
                Log("game process created pid=" + gameInfo.dwProcessId);

                ResumeThread(gameInfo.hThread);
                CloseHandle(gameInfo.hThread);
                CloseHandle(parentInfo.hThread);
                Log("game resumed");

                WaitForSingleObject(gameInfo.hProcess, INFINITE);
                Log("game exited");
                TerminateProcess(parentInfo.hProcess, 0);
                CloseHandle(gameInfo.hProcess);
                CloseHandle(parentInfo.hProcess);
                Log("done");
                return 0;
            }
            finally
            {
                if (attrList != IntPtr.Zero)
                {
                    DeleteProcThreadAttributeList(attrList);
                    Marshal.FreeHGlobal(attrList);
                }
            }
        }
    }
}
