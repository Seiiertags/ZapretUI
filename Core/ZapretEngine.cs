using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;

namespace ZapretUI.Core
{
    public sealed class ZapretEngine : IDisposable
    {
        private readonly object _sync = new object();
        private readonly RingLog _log;
        private Process _process;
        private ZapretProfile _activeProfile;
        private DateTime _startedUtc;

        public event Action StateChanged;

        public ZapretEngine(RingLog log)
        {
            _log = log;
        }

        public bool IsRunning
        {
            get
            {
                lock (_sync)
                {
                    return _process != null && !_process.HasExited;
                }
            }
        }

        public ZapretProfile ActiveProfile
        {
            get
            {
                lock (_sync) { return _activeProfile; }
            }
        }

        public DateTime StartedUtc
        {
            get
            {
                lock (_sync) { return _startedUtc; }
            }
        }

        public int ActiveProcessId
        {
            get
            {
                lock (_sync)
                {
                    try { return (_process != null && !_process.HasExited) ? _process.Id : 0; }
                    catch { return 0; }
                }
            }
        }

        public static string AutoDetectZapretFolder(string configuredPath)
        {
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(configuredPath)) candidates.Add(configuredPath);

            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            candidates.Add(Path.Combine(appDir, "zapret"));
            candidates.Add(appDir);
            candidates.Add(Path.Combine(AppSettings.DataDir, "zapret"));
            candidates.Add(@"C:\zapret");
            candidates.Add(@"C:\zapret-discord-youtube");

            for (int i = 0; i < candidates.Count; i++)
            {
                string dir = candidates[i];
                if (IsValidZapretFolder(dir)) return dir;
            }
            return string.Empty;
        }

        public static string FindZapretArchiveInDownloads()
        {
            try
            {
                string downloads = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads");
                if (!Directory.Exists(downloads)) return string.Empty;

                string[] zips = Directory.GetFiles(downloads, "*zapret*.zip", SearchOption.TopDirectoryOnly);
                if (zips.Length == 0) return string.Empty;

                Array.Sort(zips, delegate(string a, string b)
                {
                    return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
                });
                return zips[0];
            }
            catch
            {
                return string.Empty;
            }
        }

        public static bool IsValidZapretFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return false;
            string binDir = Path.Combine(path, "bin");
            if (!Directory.Exists(binDir)) return false;
            bool hasExe = File.Exists(Path.Combine(binDir, "winws2.exe")) ||
                          File.Exists(Path.Combine(binDir, "winws.exe"));
            if (!hasExe) return false;
            return Directory.GetFiles(path, "*.bat", SearchOption.TopDirectoryOnly).Length > 0;
        }

        public static bool ImportFromZip(string zipPath, string destinationRoot, RingLog log, out string resultFolder, out string error)
        {
            resultFolder = string.Empty;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
            {
                error = "Архив не найден.";
                return false;
            }

            try
            {
                string tempDir = destinationRoot + "_tmp_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                Directory.CreateDirectory(tempDir);

                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    string fullDestRoot = Path.GetFullPath(tempDir);
                    if (!fullDestRoot.EndsWith(Path.DirectorySeparatorChar.ToString()))
                    {
                        fullDestRoot += Path.DirectorySeparatorChar;
                    }

                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string relPath = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        if (string.IsNullOrEmpty(relPath)) continue;

                        string targetPath = Path.GetFullPath(Path.Combine(tempDir, relPath));
                        // Zip-Slip path traversal protection
                        if (!targetPath.StartsWith(fullDestRoot, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidDataException("Обнаружен небезопасный путь в архиве: " + entry.FullName);
                        }

                        if (relPath.EndsWith(Path.DirectorySeparatorChar.ToString()))
                        {
                            Directory.CreateDirectory(targetPath);
                        }
                        else
                        {
                            string parent = Path.GetDirectoryName(targetPath);
                            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                            entry.ExtractToFile(targetPath, true);
                        }
                    }
                }

                // Detect nested single root directory (e.g. zapret-discord-youtube-2.0.0/)
                string sourceToMove = tempDir;
                if (!IsValidZapretFolder(sourceToMove))
                {
                    string[] subDirs = Directory.GetDirectories(tempDir);
                    for (int i = 0; i < subDirs.Length; i++)
                    {
                        if (IsValidZapretFolder(subDirs[i]))
                        {
                            sourceToMove = subDirs[i];
                            break;
                        }
                    }
                }

                if (!IsValidZapretFolder(sourceToMove))
                {
                    TryDeleteDir(tempDir);
                    error = "Внутри архива не найден каталог Zapret (bin\\winws2.exe и стратегии *.bat).";
                    return false;
                }

                if (Directory.Exists(destinationRoot))
                {
                    // Preserve user lists if re-importing over an existing folder
                    PreserveUserLists(destinationRoot, sourceToMove);
                    TryDeleteDir(destinationRoot);
                }

                string destParent = Path.GetDirectoryName(destinationRoot);
                if (!string.IsNullOrEmpty(destParent)) Directory.CreateDirectory(destParent);

                if (string.Equals(sourceToMove, tempDir, StringComparison.OrdinalIgnoreCase))
                {
                    Directory.Move(tempDir, destinationRoot);
                }
                else
                {
                    Directory.Move(sourceToMove, destinationRoot);
                    TryDeleteDir(tempDir);
                }

                EnsureUserLists(destinationRoot);
                resultFolder = destinationRoot;
                if (log != null) log.Ok("Импортирован Zapret в каталог: " + destinationRoot);
                return true;
            }
            catch (Exception ex)
            {
                error = "Ошибка импорта архива: " + ex.Message;
                if (log != null) log.Error(error);
                return false;
            }
        }

        private static void PreserveUserLists(string oldRoot, string newRoot)
        {
            string[] userFiles = new string[]
            {
                "list-general-user.txt",
                "list-exclude-user.txt",
                "ipset-exclude-user.txt"
            };
            string oldLists = Path.Combine(oldRoot, "lists");
            string newLists = Path.Combine(newRoot, "lists");
            if (!Directory.Exists(oldLists)) return;
            Directory.CreateDirectory(newLists);
            for (int i = 0; i < userFiles.Length; i++)
            {
                string src = Path.Combine(oldLists, userFiles[i]);
                string dst = Path.Combine(newLists, userFiles[i]);
                if (File.Exists(src))
                {
                    try { File.Copy(src, dst, true); }
                    catch { }
                }
            }
        }

        private static void TryDeleteDir(string path)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch { }
        }

        public static void EnsureUserLists(string zapretRoot)
        {
            if (string.IsNullOrWhiteSpace(zapretRoot)) return;
            string listsDir = Path.Combine(zapretRoot, "lists");
            if (!Directory.Exists(listsDir)) return;

            string ipsetExcludeUser = Path.Combine(listsDir, "ipset-exclude-user.txt");
            if (!File.Exists(ipsetExcludeUser))
            {
                File.WriteAllText(ipsetExcludeUser, "203.0.113.113/32\r\n", new UTF8Encoding(false));
            }
            string listGeneralUser = Path.Combine(listsDir, "list-general-user.txt");
            if (!File.Exists(listGeneralUser))
            {
                File.WriteAllText(listGeneralUser, "# Добавляйте сюда свои домены\r\ndomain.example.abc\r\n", new UTF8Encoding(false));
            }
            string listExcludeUser = Path.Combine(listsDir, "list-exclude-user.txt");
            if (!File.Exists(listExcludeUser))
            {
                File.WriteAllText(listExcludeUser, "domain.example.abc\r\n", new UTF8Encoding(false));
            }
        }

        public static ZapretRuntimeOptions ReadRuntimeOptions(string zapretRoot)
        {
            var opts = new ZapretRuntimeOptions();
            if (string.IsNullOrWhiteSpace(zapretRoot) || !Directory.Exists(zapretRoot)) return opts;

            // Game filter
            string gfFile = Path.Combine(zapretRoot, "utils", "game_filter.enabled");
            if (File.Exists(gfFile))
            {
                try
                {
                    string[] lines = File.ReadAllLines(gfFile, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.Length == 0) continue;
                        int eq = line.IndexOf('=');
                        if (eq < 0)
                        {
                            if (string.Equals(line, "all", StringComparison.OrdinalIgnoreCase)) opts.GameFilterMode = "all";
                            else if (string.Equals(line, "tcp", StringComparison.OrdinalIgnoreCase)) opts.GameFilterMode = "tcp";
                            else if (string.Equals(line, "udp", StringComparison.OrdinalIgnoreCase)) opts.GameFilterMode = "udp";
                            continue;
                        }
                        string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = line.Substring(eq + 1).Trim();
                        if (k == "mode") opts.GameFilterMode = v.ToLowerInvariant();
                        else if (k == "tcp") opts.GameFilterTcpRange = StrategyParser.ValidatePortRange(v, "1024-65535");
                        else if (k == "udp") opts.GameFilterUdpRange = StrategyParser.ValidatePortRange(v, "1024-65535");
                    }
                }
                catch { }
            }

            // YouTube WS
            string ytFile = Path.Combine(zapretRoot, "utils", "youtube_ws.enabled");
            if (File.Exists(ytFile))
            {
                try
                {
                    string[] lines = File.ReadAllLines(ytFile, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.StartsWith("mode=", StringComparison.OrdinalIgnoreCase))
                        {
                            opts.YoutubeWsMode = line.Substring(5).Trim().ToLowerInvariant();
                            break;
                        }
                    }
                }
                catch { }
            }

            // IPSet status
            string ipsetFile = Path.Combine(zapretRoot, "lists", "ipset-all.txt");
            if (File.Exists(ipsetFile))
            {
                try
                {
                    long len = new FileInfo(ipsetFile).Length;
                    if (len == 0)
                    {
                        opts.IpsetMode = "any";
                    }
                    else
                    {
                        string first = string.Empty;
                        using (var sr = new StreamReader(ipsetFile, Encoding.UTF8))
                        {
                            string l;
                            int nonEmpty = 0;
                            while ((l = sr.ReadLine()) != null && nonEmpty < 3)
                            {
                                string t = l.Trim();
                                if (t.Length > 0)
                                {
                                    if (nonEmpty == 0) first = t;
                                    nonEmpty++;
                                }
                            }
                            if (nonEmpty == 0) opts.IpsetMode = "any";
                            else if (nonEmpty == 1 && first == "203.0.113.113/32") opts.IpsetMode = "none";
                            else opts.IpsetMode = "loaded";
                        }
                    }
                }
                catch { }
            }

            return opts;
        }

        public static bool SaveRuntimeOptions(string zapretRoot, ZapretRuntimeOptions opts, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(zapretRoot) || !Directory.Exists(zapretRoot))
            {
                error = "Не указан каталог Zapret.";
                return false;
            }

            try
            {
                string utilsDir = Path.Combine(zapretRoot, "utils");
                Directory.CreateDirectory(utilsDir);

                // Save game_filter.enabled
                string gfFile = Path.Combine(utilsDir, "game_filter.enabled");
                string tcpRange = StrategyParser.ValidatePortRange(opts.GameFilterTcpRange, "1024-65535");
                string udpRange = StrategyParser.ValidatePortRange(opts.GameFilterUdpRange, "1024-65535");
                if (string.Equals(opts.GameFilterMode, "disabled", StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(gfFile)) File.Delete(gfFile);
                }
                else
                {
                    string content = string.Format("mode={0}\r\ntcp={1}\r\nudp={2}\r\n",
                        opts.GameFilterMode.ToLowerInvariant(), tcpRange, udpRange);
                    File.WriteAllText(gfFile, content, new UTF8Encoding(false));
                }

                // Save youtube_ws.enabled
                string ytFile = Path.Combine(utilsDir, "youtube_ws.enabled");
                File.WriteAllText(ytFile, "mode=" + (opts.YoutubeWsMode ?? "disabled").ToLowerInvariant() + "\r\n", new UTF8Encoding(false));

                // Switch ipset mode (preserving backup cleanly)
                string listsDir = Path.Combine(zapretRoot, "lists");
                string ipsetFile = Path.Combine(listsDir, "ipset-all.txt");
                string backupFile = Path.Combine(listsDir, "ipset-all.txt.backup");
                if (Directory.Exists(listsDir))
                {
                    ZapretRuntimeOptions current = ReadRuntimeOptions(zapretRoot);
                    string targetMode = (opts.IpsetMode ?? "none").ToLowerInvariant();
                    if (targetMode != current.IpsetMode)
                    {
                        if (current.IpsetMode == "loaded" && File.Exists(ipsetFile))
                        {
                            if (File.Exists(backupFile)) File.Delete(backupFile);
                            File.Move(ipsetFile, backupFile);
                        }

                        if (targetMode == "none")
                        {
                            File.WriteAllText(ipsetFile, "203.0.113.113/32\r\n", new UTF8Encoding(false));
                        }
                        else if (targetMode == "any")
                        {
                            File.WriteAllText(ipsetFile, string.Empty, new UTF8Encoding(false));
                        }
                        else if (targetMode == "loaded")
                        {
                            if (File.Exists(backupFile))
                            {
                                if (File.Exists(ipsetFile)) File.Delete(ipsetFile);
                                File.Copy(backupFile, ipsetFile, true);
                            }
                            else
                            {
                                error = "Резервная копия ipset-all.txt.backup не найдена. Оставлен текущий режим.";
                                return false;
                            }
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                error = "Ошибка сохранения параметров Zapret: " + ex.Message;
                return false;
            }
        }

        public bool StartProfile(string zapretRoot, ZapretProfile profile, ZapretRuntimeOptions opts, out string error)
        {
            error = string.Empty;
            if (!WindowsInterop.IsAdministrator())
            {
                error = "Для запуска Zapret (WinDivert) требуются права администратора.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(zapretRoot) || !IsValidZapretFolder(zapretRoot))
            {
                error = "Каталог Zapret не найден или повреждён.";
                return false;
            }
            if (profile == null)
            {
                error = "Не выбран профиль стратегии.";
                return false;
            }

            StopInternal(true);
            EnsureUserLists(zapretRoot);

            string binDir = Path.Combine(zapretRoot, "bin");
            string exePath = Path.Combine(binDir, profile.EngineExecutable);
            if (!File.Exists(exePath))
            {
                error = "Исполняемый файл не найден: " + exePath;
                return false;
            }

            string args = StrategyParser.BuildExpandedArguments(profile, zapretRoot, opts);

            try
            {
                var psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.Arguments = args;
                psi.WorkingDirectory = binDir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                Process proc = Process.Start(psi);
                if (proc == null)
                {
                    error = "Не удалось запустить процесс " + profile.EngineExecutable;
                    return false;
                }

                // Wait briefly to detect immediate configuration/driver crash.
                Thread.Sleep(450);
                if (proc.HasExited)
                {
                    int code = proc.ExitCode;
                    proc.Dispose();
                    error = string.Format("{0} немедленно завершился (код {1}). Проверьте диагностику и права доступа.", profile.EngineExecutable, code);
                    _log.Error(error);
                    return false;
                }

                lock (_sync)
                {
                    _process = proc;
                    _activeProfile = profile;
                    _startedUtc = DateTime.UtcNow;
                }

                proc.EnableRaisingEvents = true;
                proc.Exited += delegate
                {
                    bool wasCurrent = false;
                    lock (_sync)
                    {
                        if (_process == proc)
                        {
                            _process = null;
                            _activeProfile = null;
                            wasCurrent = true;
                        }
                    }
                    if (wasCurrent)
                    {
                        _log.Warn("Процесс " + profile.EngineExecutable + " завершился.");
                        RaiseStateChanged();
                    }
                    try { proc.Dispose(); }
                    catch { }
                };

                _log.Ok(string.Format("Подключён профиль «{0}» ({1}, PID {2})", profile.DisplayName, profile.EngineExecutable, proc.Id));
                RaiseStateChanged();
                return true;
            }
            catch (Exception ex)
            {
                error = "Не удалось запустить Zapret: " + ex.Message;
                _log.Error(error);
                return false;
            }
        }

        public void Stop()
        {
            StopInternal(true);
            RaiseStateChanged();
        }

        private void StopInternal(bool killStrayWinws)
        {
            Process procToKill = null;
            ZapretProfile prev = null;
            lock (_sync)
            {
                procToKill = _process;
                prev = _activeProfile;
                _process = null;
                _activeProfile = null;
            }

            if (procToKill != null)
            {
                try
                {
                    if (!procToKill.HasExited)
                    {
                        procToKill.Kill();
                        procToKill.WaitForExit(1500);
                    }
                }
                catch { }
                try { procToKill.Dispose(); }
                catch { }
                if (prev != null)
                {
                    _log.Info("Остановлен профиль «" + prev.DisplayName + "»");
                }
            }

            if (killStrayWinws)
            {
                KillProcessesByName("winws2");
                KillProcessesByName("winws");
            }
        }

        public static void KillProcessesByName(string name)
        {
            try
            {
                Process[] procs = Process.GetProcessesByName(name);
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        if (!procs[i].HasExited)
                        {
                            procs[i].Kill();
                            procs[i].WaitForExit(1000);
                        }
                    }
                    catch { }
                    finally
                    {
                        try { procs[i].Dispose(); }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private void RaiseStateChanged()
        {
            Action handler = StateChanged;
            if (handler != null) handler();
        }

        public void Dispose()
        {
            StopInternal(false);
        }
    }
}
