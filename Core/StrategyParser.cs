using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ZapretUI.Core
{
    public enum ProfileTestState
    {
        Untested,
        Testing,
        Working,
        Degraded,
        Failed
    }

    public sealed class ZapretProfile
    {
        public string FileName;
        public string FullPath;
        public string DisplayName;
        public string Category;
        public string Description;
        public string EngineExecutable; // winws2.exe or winws.exe
        public bool IsV2;
        public string RawArgumentsTemplate;
        public int PriorityOrder;

        // Runtime / cached metrics
        public ProfileTestState State;
        public int Score;
        public int AvgPingMs;
        public int OkCount;
        public int TotalCount;
        public bool IsFavorite;
        public DateTime LastTestedUtc;
        public string LastError;

        public ZapretProfile()
        {
            Score = -1;
            AvgPingMs = -1;
            State = ProfileTestState.Untested;
            LastError = string.Empty;
        }
    }

    public sealed class ZapretRuntimeOptions
    {
        public string GameFilterMode; // disabled, all, tcp, udp
        public string GameFilterTcpRange;
        public string GameFilterUdpRange;
        public string IpsetMode; // none, loaded, any
        public string YoutubeWsMode; // disabled, ws-disorder, ws-disorder2, ws-fake

        public ZapretRuntimeOptions()
        {
            GameFilterMode = "disabled";
            GameFilterTcpRange = "1024-65535";
            GameFilterUdpRange = "1024-65535";
            IpsetMode = "none";
            YoutubeWsMode = "ws-disorder";
        }
    }

    public static class StrategyParser
    {
        private static readonly Regex ExeRegex = new Regex(
            @"(?:""[^""]*?(winws2?\.exe)""|([^\s""]*?winws2?\.exe))\s+(.*)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NumberRegex = new Regex(
            @"(\d+)", RegexOptions.Compiled);

        public static List<ZapretProfile> LoadProfiles(string zapretRoot, AppSettings settings)
        {
            var result = new List<ZapretProfile>();
            if (string.IsNullOrEmpty(zapretRoot) || !Directory.Exists(zapretRoot))
            {
                return result;
            }

            string[] files = Directory.GetFiles(zapretRoot, "*.bat", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string name = Path.GetFileName(file);
                if (string.Equals(name, "service.bat", StringComparison.OrdinalIgnoreCase)) continue;
                if (name.StartsWith("uninstall", StringComparison.OrdinalIgnoreCase)) continue;
                if (name.StartsWith("install", StringComparison.OrdinalIgnoreCase)) continue;

                ZapretProfile p = ParseBatFile(file);
                if (p == null) continue;

                CachedProfileStat stat;
                if (settings != null && settings.ProfileStats.TryGetValue(p.FileName, out stat))
                {
                    p.Score = stat.Score;
                    p.AvgPingMs = stat.AvgPingMs;
                    p.OkCount = stat.OkCount;
                    p.TotalCount = stat.TotalCount;
                    p.IsFavorite = stat.IsFavorite;
                    if (stat.LastTestedTicks > 0)
                    {
                        p.LastTestedUtc = new DateTime(stat.LastTestedTicks, DateTimeKind.Utc);
                    }
                    if (p.Score >= 75) p.State = ProfileTestState.Working;
                    else if (p.Score >= 35) p.State = ProfileTestState.Degraded;
                    else if (p.Score >= 0) p.State = ProfileTestState.Failed;
                }

                result.Add(p);
            }

            result.Sort(CompareProfiles);
            return result;
        }

        private static int CompareProfiles(ZapretProfile a, ZapretProfile b)
        {
            if (a.PriorityOrder != b.PriorityOrder)
                return a.PriorityOrder.CompareTo(b.PriorityOrder);
            return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
        }

        public static ZapretProfile ParseBatFile(string filePath)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(filePath, Encoding.UTF8);
            }
            catch
            {
                return null;
            }

            int startIdx = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.StartsWith("::") || trimmed.StartsWith("rem ", StringComparison.OrdinalIgnoreCase)) continue;
                if (trimmed.IndexOf("winws2.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    trimmed.IndexOf("winws.exe", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    startIdx = i;
                    break;
                }
            }

            if (startIdx < 0) return null;

            // Join continuation lines terminated with '^', tolerating blank lines used by Zapret 2.0.0.
            var sb = new StringBuilder(2048);
            bool expectContinuation = false;
            for (int i = startIdx; i < lines.Length; i++)
            {
                string raw = lines[i];
                string trimmed = raw.Trim();

                if (trimmed.Length == 0)
                {
                    if (expectContinuation) continue;
                    break;
                }

                if (trimmed.EndsWith("^"))
                {
                    string withoutCaret = trimmed.Substring(0, trimmed.Length - 1).TrimEnd();
                    if (sb.Length > 0) sb.Append(' ');
                    sb.Append(withoutCaret);
                    expectContinuation = true;
                }
                else
                {
                    if (sb.Length > 0) sb.Append(' ');
                    sb.Append(trimmed);
                    expectContinuation = false;
                    break;
                }
            }

            string fullLine = sb.ToString();
            Match m = ExeRegex.Match(fullLine);
            if (!m.Success) return null;

            string exeName = m.Groups[1].Success ? m.Groups[1].Value : Path.GetFileName(m.Groups[2].Value);
            string argsTemplate = m.Groups[3].Value.Trim();

            var profile = new ZapretProfile();
            profile.FullPath = filePath;
            profile.FileName = Path.GetFileName(filePath);
            profile.EngineExecutable = string.IsNullOrEmpty(exeName) ? "winws2.exe" : exeName;
            profile.IsV2 = profile.EngineExecutable.IndexOf("winws2", StringComparison.OrdinalIgnoreCase) >= 0;
            profile.RawArgumentsTemplate = argsTemplate;
            PopulateMetadata(profile);
            return profile;
        }

        private static void PopulateMetadata(ZapretProfile p)
        {
            string baseName = Path.GetFileNameWithoutExtension(p.FileName);
            string upper = baseName.ToUpperInvariant();

            if (string.Equals(baseName, "general", StringComparison.OrdinalIgnoreCase))
            {
                p.DisplayName = "Основной";
                p.Category = "Базовые";
                p.Description = "Базовая сбалансированная конфигурация Zapret";
                p.PriorityOrder = 1;
            }
            else if (upper.StartsWith("GENERAL (ALT"))
            {
                int num = ExtractNumber(baseName, 1);
                p.DisplayName = num == 1 && baseName.IndexOf("ALT)", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "ALT 1"
                    : "ALT " + num;
                p.Category = "ALT";
                p.Description = "Альтернативный профиль обхода #" + (baseName.IndexOf("ALT)", StringComparison.OrdinalIgnoreCase) >= 0 ? "1" : num.ToString());
                p.PriorityOrder = 10 + (baseName.IndexOf("ALT)", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : num);
            }
            else if (upper.StartsWith("GENERAL (FAKE TLS AUTO"))
            {
                bool hasAlt = upper.Contains("ALT)");
                int num = ExtractNumber(baseName, hasAlt ? 1 : 0);
                if (hasAlt)
                {
                    p.DisplayName = "Fake TLS Auto ALT 1";
                    p.PriorityOrder = 41;
                }
                else if (num > 0)
                {
                    p.DisplayName = "Fake TLS Auto ALT " + num;
                    p.PriorityOrder = 40 + num;
                }
                else
                {
                    p.DisplayName = "Fake TLS Auto";
                    p.PriorityOrder = 40;
                }
                p.Category = "Fake TLS";
                p.Description = "Автоматическая подмена TLS ClientHello" + (hasAlt || num > 0 ? " (вариант ALT " + (hasAlt ? 1 : num) + ")" : "");
            }
            else if (upper.StartsWith("GENERAL (SIMPLE FAKE"))
            {
                bool hasAlt = upper.Contains("ALT)");
                int num = ExtractNumber(baseName, hasAlt ? 1 : 0);
                if (hasAlt)
                {
                    p.DisplayName = "Simple Fake ALT 1";
                    p.PriorityOrder = 61;
                }
                else if (num > 0)
                {
                    p.DisplayName = "Simple Fake ALT " + num;
                    p.PriorityOrder = 60 + num;
                }
                else
                {
                    p.DisplayName = "Simple Fake";
                    p.PriorityOrder = 60;
                }
                p.Category = "Simple Fake";
                p.Description = "Упрощённый профиль с базовыми фейк-пакетами" + (hasAlt || num > 0 ? " (вариант ALT " + (hasAlt ? 1 : num) + ")" : "");
            }
            else if (upper.Contains("EXP"))
            {
                p.DisplayName = "Экспериментальный";
                p.Category = "Эксперимент";
                p.Description = "Расширенная экспериментальная стратегия";
                p.PriorityOrder = 80;
            }
            else
            {
                p.DisplayName = baseName;
                p.Category = "Другие";
                p.Description = "Пользовательская стратегия (" + p.FileName + ")";
                p.PriorityOrder = 100;
            }
        }

        private static int ExtractNumber(string text, int defaultValue)
        {
            Match m = NumberRegex.Match(text);
            int val;
            if (m.Success && int.TryParse(m.Groups[1].Value, out val)) return val;
            return defaultValue;
        }

        public static string BuildExpandedArguments(ZapretProfile profile, string zapretRoot, ZapretRuntimeOptions opts)
        {
            if (profile == null) return string.Empty;
            string root = zapretRoot.TrimEnd('\\', '/');
            string binDir = root + "\\bin\\";
            string listsDir = root + "\\lists\\";
            string luaDir = root + "\\lua\\";

            string gfMode = (opts != null ? opts.GameFilterMode : "disabled") ?? "disabled";
            string gfTcpRange = ValidatePortRange(opts != null ? opts.GameFilterTcpRange : null, "1024-65535");
            string gfUdpRange = ValidatePortRange(opts != null ? opts.GameFilterUdpRange : null, "1024-65535");

            string gameFilterTcp = "12";
            string gameFilterUdp = "12";
            string gameFilterBoth = "12";

            if (string.Equals(gfMode, "all", StringComparison.OrdinalIgnoreCase))
            {
                gameFilterTcp = gfTcpRange;
                gameFilterUdp = gfUdpRange;
                gameFilterBoth = gfTcpRange;
            }
            else if (string.Equals(gfMode, "tcp", StringComparison.OrdinalIgnoreCase))
            {
                gameFilterTcp = gfTcpRange;
                gameFilterBoth = gfTcpRange;
            }
            else if (string.Equals(gfMode, "udp", StringComparison.OrdinalIgnoreCase))
            {
                gameFilterUdp = gfUdpRange;
                gameFilterBoth = gfUdpRange;
            }

            string ytOptions = string.Empty;
            string ytProfile = string.Empty;
            if (profile.IsV2)
            {
                string ytMode = (opts != null ? opts.YoutubeWsMode : "disabled") ?? "disabled";
                string compensateLua = Path.Combine(luaDir, "wssize-compensate.lua");
                string retryLua = Path.Combine(luaDir, "wssize-retry.lua");
                bool hasCompensate = File.Exists(compensateLua);
                bool hasRetry = File.Exists(retryLua);

                string ytActions = string.Empty;
                string ytExtra = string.Empty;

                if (string.Equals(ytMode, "ws-fake", StringComparison.OrdinalIgnoreCase))
                {
                    ytActions = "--lua-desync=fake:blob=gz:tcp_seq=-10000:tcp_ack=-66000:ip_id=zero:repeats=5 --lua-desync=multidisorder:pos=1,midsld:ip_id=zero";
                    ytExtra = " --blob=gz:0x00000000";
                }
                else if (string.Equals(ytMode, "ws-disorder2", StringComparison.OrdinalIgnoreCase))
                {
                    ytActions = "--lua-desync=multidisorder:pos=1,sld+2,midsld+2,endhost-3:ip_id=zero";
                }
                else if (string.Equals(ytMode, "ws-disorder", StringComparison.OrdinalIgnoreCase))
                {
                    ytActions = "--lua-desync=multidisorder:pos=1,midsld-1:ip_id=zero";
                }

                if (ytActions.Length > 0 && hasRetry)
                {
                    var optSb = new StringBuilder(256);
                    optSb.Append("--wf-tcp-empty=1 --ipcache-hostname=1");
                    if (hasCompensate)
                    {
                        optSb.Append(" --lua-init=@\"").Append(compensateLua).Append("\"");
                    }
                    optSb.Append(" --lua-init=@\"").Append(retryLua).Append("\"");
                    optSb.Append(ytExtra);
                    ytOptions = optSb.ToString();

                    var profSb = new StringBuilder(384);
                    profSb.Append("--name=GooglevideoWS --filter-tcp=443 --hostlist-domains=googlevideo.com ");
                    profSb.Append("--payload=all --in-range=-s1 --lua-desync=wssize_first_retry ");
                    if (hasCompensate)
                    {
                        profSb.Append("--lua-desync=wssize_compensate ");
                    }
                    profSb.Append("--in-range=x --lua-desync=wssize:wsize=1:scale=1 ");
                    profSb.Append("--payload=tls_client_hello ");
                    profSb.Append(ytActions);
                    profSb.Append(" --new");
                    ytProfile = profSb.ToString();
                }
            }

            string args = profile.RawArgumentsTemplate;
            args = ReplaceIgnoreCase(args, "%BIN%", binDir);
            args = ReplaceIgnoreCase(args, "%LISTS%", listsDir);
            args = ReplaceIgnoreCase(args, "%LUA%", luaDir);
            args = ReplaceIgnoreCase(args, "%~dp0", root + "\\");
            args = ReplaceIgnoreCase(args, "%GameFilterTCP%", gameFilterTcp);
            args = ReplaceIgnoreCase(args, "%GameFilterUDP%", gameFilterUdp);
            args = ReplaceIgnoreCase(args, "%GameFilter%", gameFilterBoth);
            args = ReplaceIgnoreCase(args, "%YoutubeWSOptions%", ytOptions);
            args = ReplaceIgnoreCase(args, "%YoutubeWSProfile%", ytProfile);

            // Collapse duplicate whitespace safely outside quotes
            return NormalizeSpaces(args);
        }

        public static string ValidatePortRange(string range, string fallback)
        {
            if (string.IsNullOrWhiteSpace(range)) return fallback;
            string cleaned = range.Trim();
            if (Regex.IsMatch(cleaned, @"^\d+(-\d+)?(,\d+(-\d+)?)*$"))
            {
                return cleaned;
            }
            return fallback;
        }

        private static string ReplaceIgnoreCase(string input, string token, string replacement)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            int idx = input.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return input;
            var sb = new StringBuilder(input.Length + 64);
            int pos = 0;
            while (idx >= 0)
            {
                sb.Append(input, pos, idx - pos);
                sb.Append(replacement);
                pos = idx + token.Length;
                idx = input.IndexOf(token, pos, StringComparison.OrdinalIgnoreCase);
            }
            sb.Append(input, pos, input.Length - pos);
            return sb.ToString();
        }

        private static string NormalizeSpaces(string input)
        {
            var sb = new StringBuilder(input.Length);
            bool inQuotes = false;
            bool lastWasSpace = false;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    sb.Append(c);
                    lastWasSpace = false;
                }
                else if (!inQuotes && char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace && sb.Length > 0)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                }
                else
                {
                    sb.Append(c);
                    lastWasSpace = false;
                }
            }
            return sb.ToString().Trim();
        }
    }
}
