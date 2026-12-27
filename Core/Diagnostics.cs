using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using Microsoft.Win32;

namespace ZapretUI.Core
{
    public enum DiagSeverity
    {
        Ok,
        Warn,
        Error
    }

    public sealed class DiagItem
    {
        public string Title;
        public string Detail;
        public DiagSeverity Severity;

        public DiagItem(string title, string detail, DiagSeverity severity)
        {
            Title = title;
            Detail = detail;
            Severity = severity;
        }
    }

    public static class Diagnostics
    {
        public static List<DiagItem> RunAll(string zapretRoot, bool isEngineRunning)
        {
            var items = new List<DiagItem>();

            // 1. Admin rights
            bool isAdmin = WindowsInterop.IsAdministrator();
            items.Add(new DiagItem(
                "Права администратора",
                isAdmin ? "Запущено с правами администратора — запуск winws2/WinDivert доступен."
                        : "Без прав администратора. Для запуска стратегий нажмите «Перезапустить от администратора».",
                isAdmin ? DiagSeverity.Ok : DiagSeverity.Warn));

            // 2. Zapret folder & core files
            if (ZapretEngine.IsValidZapretFolder(zapretRoot))
            {
                bool hasV2 = File.Exists(Path.Combine(zapretRoot, "bin", "winws2.exe"));
                bool hasSys = Directory.GetFiles(Path.Combine(zapretRoot, "bin"), "*.sys").Length > 0;
                items.Add(new DiagItem(
                    "Файлы ядра Zapret",
                    string.Format("Ядро: {0} | Драйвер WinDivert: {1} | Каталог: {2}",
                        hasV2 ? "winws2.exe (v2)" : "winws.exe (v1)",
                        hasSys ? "найден" : "ОТСУТСТВУЕТ",
                        zapretRoot),
                    hasSys ? DiagSeverity.Ok : DiagSeverity.Error));

                // Cyrillic / OneDrive path warning
                if (HasNonAscii(zapretRoot) || zapretRoot.IndexOf("OneDrive", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    items.Add(new DiagItem(
                        "Путь установки Zapret",
                        "Путь содержит кириллицу или OneDrive — это может мешать запуску драйвера WinDivert. Рекомендуется простой путь вроде C:\\Zapret.",
                        DiagSeverity.Warn));
                }
            }
            else
            {
                items.Add(new DiagItem(
                    "Файлы ядра Zapret",
                    "Каталог Zapret не настроен. Откройте «Настройки» и выберите папку или импортируйте архив zapret-discord-youtube-*.zip.",
                    DiagSeverity.Error));
            }

            // 3. Base Filtering Engine (BFE)
            items.Add(CheckService("Базовая служба фильтрации (BFE)", "BFE", true));

            // 4. Conflicting Windows zapret service
            ServiceControllerStatus? zapretSvc = GetServiceStatus("zapret");
            if (zapretSvc.HasValue)
            {
                items.Add(new DiagItem(
                    "Системная служба «zapret»",
                    "Обнаружена установленная служба Windows «zapret» (" + zapretSvc.Value + "). Она может конфликтовать с переключением профилей в Zapret UI.",
                    DiagSeverity.Warn));
            }
            else
            {
                items.Add(new DiagItem(
                    "Конфликт службы «zapret»",
                    "Сторонней службы Windows «zapret» не обнаружено — переключение профилей свободно.",
                    DiagSeverity.Ok));
            }

            // 5. Orphaned WinDivert
            ServiceControllerStatus? wdSvc = GetServiceStatus("WinDivert");
            if (wdSvc.HasValue && wdSvc.Value == ServiceControllerStatus.Running && !isEngineRunning)
            {
                items.Add(new DiagItem(
                    "Драйвер WinDivert",
                    "Служба WinDivert запущена, хотя Zapret UI сейчас отключён (возможен остаток от другого процесса). Можно нажать «Очистить WinDivert».",
                    DiagSeverity.Warn));
            }
            else
            {
                items.Add(new DiagItem(
                    "Драйвер WinDivert",
                    wdSvc.HasValue ? ("Статус драйвера: " + wdSvc.Value) : "Конфликтующих остатков WinDivert не обнаружено.",
                    DiagSeverity.Ok));
            }

            // 6. Conflicting processes
            string[] conflictProcs = new string[] { "AdguardSvc", "goodbyedpi", "TracSrvWrapper", "EPWD", "HappService" };
            var foundProcs = new List<string>();
            for (int i = 0; i < conflictProcs.Length; i++)
            {
                try
                {
                    Process[] ps = Process.GetProcessesByName(conflictProcs[i]);
                    if (ps.Length > 0) foundProcs.Add(conflictProcs[i]);
                    for (int j = 0; j < ps.Length; j++) ps[j].Dispose();
                }
                catch { }
            }
            items.Add(new DiagItem(
                "Конфликтующее ПО / VPN",
                foundProcs.Count == 0
                    ? "Активных конфликтующих процессов (AdGuard, GoodbyeDPI, CheckPoint, Happ) не найдено."
                    : "Найдены потенциально конфликтующие процессы: " + string.Join(", ", foundProcs.ToArray()),
                foundProcs.Count == 0 ? DiagSeverity.Ok : DiagSeverity.Warn));

            // 7. System Proxy
            CheckSystemProxy(items);

            // 8. TCP Timestamps
            CheckTcpTimestamps(items);

            // 9. Windows 11 DoH
            CheckEncryptedDns(items);

            // 10. Hosts file
            CheckHostsFile(items);

            return items;
        }

        private static DiagItem CheckService(string title, string serviceName, bool mustRun)
        {
            ServiceControllerStatus? st = GetServiceStatus(serviceName);
            if (!st.HasValue)
            {
                return new DiagItem(title, "Служба не найдена.", mustRun ? DiagSeverity.Error : DiagSeverity.Ok);
            }
            bool ok = !mustRun || st.Value == ServiceControllerStatus.Running;
            return new DiagItem(title, "Статус: " + st.Value, ok ? DiagSeverity.Ok : DiagSeverity.Error);
        }

        private static ServiceControllerStatus? GetServiceStatus(string serviceName)
        {
            try
            {
                using (var sc = new ServiceController(serviceName))
                {
                    return sc.Status;
                }
            }
            catch
            {
                return null;
            }
        }

        private static void CheckSystemProxy(List<DiagItem> items)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", false))
                {
                    if (key == null) return;
                    object en = key.GetValue("ProxyEnable");
                    object srv = key.GetValue("ProxyServer");
                    bool enabled = en != null && Convert.ToInt32(en) == 1;
                    if (enabled)
                    {
                        items.Add(new DiagItem(
                            "Системный прокси",
                            "Включён системный прокси: " + (srv != null ? srv.ToString() : "не указан") + ". Он может мешать проверкам и работе Zapret.",
                            DiagSeverity.Warn));
                    }
                    else
                    {
                        items.Add(new DiagItem(
                            "Системный прокси",
                            "Выключен (оптимально для прямой работы WinDivert).",
                            DiagSeverity.Ok));
                    }
                }
            }
            catch { }
        }

        private static void CheckTcpTimestamps(List<DiagItem> items)
        {
            try
            {
                string output = RunQuickProcess("netsh.exe", "interface tcp show global");
                bool enabled = output.IndexOf("timestamps", StringComparison.OrdinalIgnoreCase) >= 0 &&
                               output.IndexOf("enabled", StringComparison.OrdinalIgnoreCase) >= 0;
                // Parse exact line for reliability across locales
                string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].IndexOf("Timestamps", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        lines[i].IndexOf("метки времени", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        enabled = lines[i].IndexOf("enabled", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  lines[i].IndexOf("включен", StringComparison.OrdinalIgnoreCase) >= 0;
                        break;
                    }
                }
                items.Add(new DiagItem(
                    "TCP Timestamps",
                    enabled ? "Включены — стратегии с tcp_ts работают корректно."
                            : "Отключены. Некоторые ALT-стратегии работают лучше при включённых TCP Timestamps.",
                    enabled ? DiagSeverity.Ok : DiagSeverity.Warn));
            }
            catch
            {
                items.Add(new DiagItem("TCP Timestamps", "Не удалось проверить статус через netsh.", DiagSeverity.Warn));
            }
        }

        private static void CheckEncryptedDns(List<DiagItem> items)
        {
            try
            {
                bool dohFound = false;
                using (RegistryKey root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Dnscache\InterfaceSpecificParameters", false))
                {
                    if (root != null)
                    {
                        string[] subKeys = root.GetSubKeyNames();
                        for (int i = 0; i < subKeys.Length && !dohFound; i++)
                        {
                            using (RegistryKey iface = root.OpenSubKey(subKeys[i] + @"\DohInterfaceSettings\Doh", false))
                            {
                                if (iface == null) continue;
                                string[] servers = iface.GetSubKeyNames();
                                for (int j = 0; j < servers.Length; j++)
                                {
                                    using (RegistryKey srv = iface.OpenSubKey(servers[j], false))
                                    {
                                        if (srv == null) continue;
                                        object flags = srv.GetValue("DohFlags");
                                        if (flags != null && Convert.ToInt64(flags) > 0)
                                        {
                                            dohFound = true;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                items.Add(new DiagItem(
                    "Зашифрованный DNS (DoH)",
                    dohFound ? "Обнаружен активный DNS-over-HTTPS в Windows."
                             : "Системный DoH не обнаружен. Убедитесь, что Secure DNS включён в браузере (Cloudflare/Google) или Windows 11.",
                    dohFound ? DiagSeverity.Ok : DiagSeverity.Warn));
            }
            catch { }
        }

        private static void CheckHostsFile(List<DiagItem> items)
        {
            try
            {
                string hosts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (!File.Exists(hosts)) return;
                string[] lines = File.ReadAllLines(hosts);
                bool hasYt = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = lines[i].Trim();
                    if (t.Length == 0 || t[0] == '#') continue;
                    if (t.IndexOf("youtube.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.IndexOf("youtu.be", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hasYt = true;
                        break;
                    }
                }
                items.Add(new DiagItem(
                    "Файл hosts",
                    hasYt ? "В hosts есть записи для youtube.com/youtu.be — проверьте, что они не конфликтуют с Zapret."
                          : "Конфликтующих записей для YouTube в hosts не найдено.",
                    hasYt ? DiagSeverity.Warn : DiagSeverity.Ok));
            }
            catch { }
        }

        public static bool EnableTcpTimestamps(out string message)
        {
            if (!WindowsInterop.IsAdministrator())
            {
                message = "Требуются права администратора.";
                return false;
            }
            string outp = RunQuickProcess("netsh.exe", "interface tcp set global timestamps=enabled");
            message = string.IsNullOrWhiteSpace(outp) ? "TCP Timestamps включены." : outp.Trim();
            return true;
        }

        public static bool CleanupWinDivert(out string message)
        {
            if (!WindowsInterop.IsAdministrator())
            {
                message = "Требуются права администратора.";
                return false;
            }
            ZapretEngine.KillProcessesByName("winws2");
            ZapretEngine.KillProcessesByName("winws");
            RunQuickProcess("sc.exe", "stop WinDivert");
            RunQuickProcess("sc.exe", "delete WinDivert");
            RunQuickProcess("sc.exe", "stop WinDivert14");
            RunQuickProcess("sc.exe", "delete WinDivert14");
            message = "Команда очистки остатков WinDivert выполнена.";
            return true;
        }

        private static bool HasNonAscii(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] > 127) return true;
            }
            return false;
        }

        private static string RunQuickProcess(string exe, string args)
        {
            try
            {
                var psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return string.Empty;
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3000);
                    return output;
                }
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
