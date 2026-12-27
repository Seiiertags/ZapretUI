using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ZapretUI.Core
{
    public sealed class CachedProfileStat
    {
        public string FileName;
        public int Score;
        public int AvgPingMs;
        public int OkCount;
        public int TotalCount;
        public bool IsFavorite;
        public long LastTestedTicks;

        public CachedProfileStat()
        {
            Score = -1;
            AvgPingMs = -1;
        }
    }

    public sealed class AppSettings
    {
        public string ZapretPath;
        public string LastProfile;
        public bool AutoMode;
        public bool AutoConnectOnStart;
        public bool AutoFailoverOnDrop;
        public bool EarlyStopAutoScan;
        public bool QuickTestMode;
        public int WatchdogIntervalSec;
        public int ProbeTimeoutMs;
        public int MaxParallelProbes;
        public bool MinimizeToTray;
        public bool StartMinimized;
        public bool CheckDirectBaseline;
        public int EarlyStopScoreThreshold;
        public string WindowBounds;
        public Dictionary<string, CachedProfileStat> ProfileStats;

        public static string DataDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ZapretUI");
            }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(DataDir, "settings.cfg"); }
        }

        public static string CachePath
        {
            get { return Path.Combine(DataDir, "profiles.cache"); }
        }

        public AppSettings()
        {
            ZapretPath = string.Empty;
            LastProfile = string.Empty;
            AutoMode = true;
            AutoConnectOnStart = true;
            AutoFailoverOnDrop = true;
            EarlyStopAutoScan = true;
            QuickTestMode = true;
            WatchdogIntervalSec = 60;
            ProbeTimeoutMs = 3500;
            MaxParallelProbes = 6;
            MinimizeToTray = true;
            StartMinimized = false;
            CheckDirectBaseline = false;
            EarlyStopScoreThreshold = 88;
            WindowBounds = string.Empty;
            ProfileStats = new Dictionary<string, CachedProfileStat>(StringComparer.OrdinalIgnoreCase);
        }

        public CachedProfileStat GetOrCreateStat(string fileName)
        {
            CachedProfileStat stat;
            if (!ProfileStats.TryGetValue(fileName, out stat))
            {
                stat = new CachedProfileStat();
                stat.FileName = fileName;
                ProfileStats[fileName] = stat;
            }
            return stat;
        }

        public static AppSettings Load()
        {
            var s = new AppSettings();
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string[] lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line[0] == '#') continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        ApplySetting(s, key, val);
                    }
                }
            }
            catch { }

            try
            {
                if (File.Exists(CachePath))
                {
                    string[] lines = File.ReadAllLines(CachePath, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
                        string[] parts = line.Split('\t');
                        if (parts.Length < 7) continue;
                        var st = new CachedProfileStat();
                        st.FileName = parts[0];
                        int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out st.Score);
                        int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out st.AvgPingMs);
                        int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out st.OkCount);
                        int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out st.TotalCount);
                        st.IsFavorite = parts[5] == "1";
                        long.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out st.LastTestedTicks);
                        s.ProfileStats[st.FileName] = st;
                    }
                }
            }
            catch { }

            return s;
        }

        private static void ApplySetting(AppSettings s, string key, string val)
        {
            int iv;
            switch (key)
            {
                case "ZapretPath": s.ZapretPath = val; break;
                case "LastProfile": s.LastProfile = val; break;
                case "AutoMode": s.AutoMode = ParseBool(val, s.AutoMode); break;
                case "AutoConnectOnStart": s.AutoConnectOnStart = ParseBool(val, s.AutoConnectOnStart); break;
                case "AutoFailoverOnDrop": s.AutoFailoverOnDrop = ParseBool(val, s.AutoFailoverOnDrop); break;
                case "EarlyStopAutoScan": s.EarlyStopAutoScan = ParseBool(val, s.EarlyStopAutoScan); break;
                case "QuickTestMode": s.QuickTestMode = ParseBool(val, s.QuickTestMode); break;
                case "MinimizeToTray": s.MinimizeToTray = ParseBool(val, s.MinimizeToTray); break;
                case "StartMinimized": s.StartMinimized = ParseBool(val, s.StartMinimized); break;
                case "CheckDirectBaseline": s.CheckDirectBaseline = ParseBool(val, s.CheckDirectBaseline); break;
                case "WindowBounds": s.WindowBounds = val; break;
                case "WatchdogIntervalSec":
                    if (int.TryParse(val, out iv) && iv >= 0 && iv <= 3600) s.WatchdogIntervalSec = iv;
                    break;
                case "ProbeTimeoutMs":
                    if (int.TryParse(val, out iv) && iv >= 1000 && iv <= 15000) s.ProbeTimeoutMs = iv;
                    break;
                case "MaxParallelProbes":
                    if (int.TryParse(val, out iv) && iv >= 1 && iv <= 16) s.MaxParallelProbes = iv;
                    break;
                case "EarlyStopScoreThreshold":
                    if (int.TryParse(val, out iv) && iv >= 50 && iv <= 100) s.EarlyStopScoreThreshold = iv;
                    break;
            }
        }

        private static bool ParseBool(string val, bool fallback)
        {
            if (val == "1" || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (val == "0" || string.Equals(val, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder(1024);
                sb.AppendLine("# Zapret UI - настройки");
                sb.AppendLine("ZapretPath=" + (ZapretPath ?? string.Empty));
                sb.AppendLine("LastProfile=" + (LastProfile ?? string.Empty));
                sb.AppendLine("AutoMode=" + (AutoMode ? "1" : "0"));
                sb.AppendLine("AutoConnectOnStart=" + (AutoConnectOnStart ? "1" : "0"));
                sb.AppendLine("AutoFailoverOnDrop=" + (AutoFailoverOnDrop ? "1" : "0"));
                sb.AppendLine("EarlyStopAutoScan=" + (EarlyStopAutoScan ? "1" : "0"));
                sb.AppendLine("QuickTestMode=" + (QuickTestMode ? "1" : "0"));
                sb.AppendLine("WatchdogIntervalSec=" + WatchdogIntervalSec.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("ProbeTimeoutMs=" + ProbeTimeoutMs.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("MaxParallelProbes=" + MaxParallelProbes.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("MinimizeToTray=" + (MinimizeToTray ? "1" : "0"));
                sb.AppendLine("StartMinimized=" + (StartMinimized ? "1" : "0"));
                sb.AppendLine("CheckDirectBaseline=" + (CheckDirectBaseline ? "1" : "0"));
                sb.AppendLine("EarlyStopScoreThreshold=" + EarlyStopScoreThreshold.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("WindowBounds=" + (WindowBounds ?? string.Empty));

                WriteAtomic(SettingsPath, sb.ToString());
                SaveCache();
            }
            catch { }
        }

        public void SaveCache()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder(ProfileStats.Count * 64 + 64);
                sb.AppendLine("# FileName\tScore\tAvgPingMs\tOkCount\tTotalCount\tFavorite\tLastTestedTicks");
                foreach (KeyValuePair<string, CachedProfileStat> kv in ProfileStats)
                {
                    CachedProfileStat st = kv.Value;
                    sb.Append(st.FileName); sb.Append('\t');
                    sb.Append(st.Score.ToString(CultureInfo.InvariantCulture)); sb.Append('\t');
                    sb.Append(st.AvgPingMs.ToString(CultureInfo.InvariantCulture)); sb.Append('\t');
                    sb.Append(st.OkCount.ToString(CultureInfo.InvariantCulture)); sb.Append('\t');
                    sb.Append(st.TotalCount.ToString(CultureInfo.InvariantCulture)); sb.Append('\t');
                    sb.Append(st.IsFavorite ? "1" : "0"); sb.Append('\t');
                    sb.AppendLine(st.LastTestedTicks.ToString(CultureInfo.InvariantCulture));
                }
                WriteAtomic(CachePath, sb.ToString());
            }
            catch { }
        }

        private static void WriteAtomic(string path, string content)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, content, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Replace(tmp, path, null);
            }
            else
            {
                File.Move(tmp, path);
            }
        }
    }
}
