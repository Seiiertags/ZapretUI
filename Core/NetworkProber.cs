using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ZapretUI.Core
{
    public sealed class ProbeTarget
    {
        public string Name;
        public string Group; // Discord, YouTube, Google, Cloudflare, DNS, Другое
        public string Host;
        public int Port;
        public string Path;
        public bool IsPingOnly;
        public bool IsQuick;
        public int Weight;

        public ProbeTarget()
        {
            Port = 443;
            Path = "/";
            Weight = 1;
        }
    }

    public sealed class ProbeTargetResult
    {
        public ProbeTarget Target;
        public bool Success;
        public int LatencyMs;
        public string StatusText;
        public string ProtocolUsed;

        public ProbeTargetResult(ProbeTarget target)
        {
            Target = target;
            LatencyMs = -1;
            StatusText = "—";
            ProtocolUsed = string.Empty;
        }
    }

    public sealed class ProbeBatchResult
    {
        public List<ProbeTargetResult> Items;
        public int OkCount;
        public int TotalCount;
        public int AvgPingMs;
        public int Score;

        public ProbeBatchResult()
        {
            Items = new List<ProbeTargetResult>();
            AvgPingMs = -1;
        }
    }

    public sealed class NetworkProber
    {
        private const SslProtocols Tls13Flag = (SslProtocols)12288;
        private static readonly Regex TargetLineRegex = new Regex(
            @"^\s*([A-Za-z0-9_]+)\s*=\s*""([^""]+)""",
            RegexOptions.Compiled);

        private static bool _tls13Supported = CheckTls13EnumSupport();

        private static bool CheckTls13EnumSupport()
        {
            try
            {
                return Environment.OSVersion.Version.Major >= 10 &&
                       Environment.OSVersion.Version.Build >= 20348;
            }
            catch
            {
                return false;
            }
        }

        public static List<ProbeTarget> LoadTargets(string zapretRoot)
        {
            var list = new List<ProbeTarget>();
            string filePath = string.IsNullOrWhiteSpace(zapretRoot)
                ? string.Empty
                : Path.Combine(zapretRoot, "utils", "targets.txt");

            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                try
                {
                    string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line[0] == '#') continue;
                        Match m = TargetLineRegex.Match(line);
                        if (!m.Success) continue;
                        ProbeTarget t = ParseTarget(m.Groups[1].Value, m.Groups[2].Value);
                        if (t != null) list.Add(t);
                    }
                }
                catch { }
            }

            if (list.Count == 0)
            {
                list.Add(ParseTarget("DiscordMain", "https://discord.com"));
                list.Add(ParseTarget("DiscordGateway", "https://gateway.discord.gg"));
                list.Add(ParseTarget("DiscordCDN", "https://cdn.discordapp.com"));
                list.Add(ParseTarget("YouTubeWeb", "https://www.youtube.com"));
                list.Add(ParseTarget("YouTubeShort", "https://youtu.be"));
                list.Add(ParseTarget("YouTubeImage", "https://i.ytimg.com"));
                list.Add(ParseTarget("GoogleMain", "https://www.google.com"));
                list.Add(ParseTarget("CloudflareWeb", "https://www.cloudflare.com"));
                list.Add(ParseTarget("CloudflareDNS1111", "PING:1.1.1.1"));
                list.Add(ParseTarget("GoogleDNS8888", "PING:8.8.8.8"));
            }

            return list;
        }

        private static ProbeTarget ParseTarget(string key, string rawValue)
        {
            var t = new ProbeTarget();
            t.Name = FriendlyName(key);
            t.Group = ClassifyGroup(key, rawValue);

            if (rawValue.StartsWith("PING:", StringComparison.OrdinalIgnoreCase))
            {
                t.IsPingOnly = true;
                t.Host = rawValue.Substring(5).Trim();
                t.IsQuick = false;
                t.Weight = 1;
                return t;
            }

            Uri uri;
            if (!Uri.TryCreate(rawValue, UriKind.Absolute, out uri)) return null;
            t.Host = uri.Host;
            t.Port = uri.IsDefaultPort ? (uri.Scheme == "https" ? 443 : 80) : uri.Port;
            t.Path = string.IsNullOrEmpty(uri.PathAndQuery) ? "/" : uri.PathAndQuery;

            string lk = key.ToLowerInvariant();
            if (lk == "discordmain" || lk == "discordcdn" || lk == "youtubeweb" || lk == "youtubeimage" || lk == "cloudflareweb")
            {
                t.IsQuick = true;
            }
            if (t.Group == "Discord" || t.Group == "YouTube")
            {
                t.Weight = 3;
            }
            else if (t.Group == "Google" || t.Group == "Cloudflare")
            {
                t.Weight = 2;
            }
            return t;
        }

        private static string ClassifyGroup(string key, string val)
        {
            string s = (key + " " + val).ToLowerInvariant();
            if (s.Contains("discord")) return "Discord";
            if (s.Contains("youtube") || s.Contains("youtu.be") || s.Contains("ytimg") || s.Contains("googlevideo")) return "YouTube";
            if (s.Contains("dns") || val.StartsWith("PING:", StringComparison.OrdinalIgnoreCase)) return "DNS";
            if (s.Contains("google") || s.Contains("gstatic")) return "Google";
            if (s.Contains("cloudflare") || s.Contains("cdnjs")) return "Cloudflare";
            return "Другое";
        }

        private static string FriendlyName(string key)
        {
            switch (key)
            {
                case "DiscordMain": return "Discord (сайт)";
                case "DiscordGateway": return "Discord Gateway";
                case "DiscordCDN": return "Discord CDN";
                case "DiscordUpdates": return "Discord Updates";
                case "YouTubeWeb": return "YouTube (сайт)";
                case "YouTubeShort": return "YouTube (youtu.be)";
                case "YouTubeImage": return "YouTube превью";
                case "YouTubeVideoRedirect": return "YouTube видео";
                case "GoogleMain": return "Google";
                case "GoogleGstatic": return "Google Static";
                case "CloudflareWeb": return "Cloudflare";
                case "CloudflareCDN": return "Cloudflare CDN";
                case "CloudflareDNS1111": return "DNS 1.1.1.1";
                case "CloudflareDNS1001": return "DNS 1.0.0.1";
                case "GoogleDNS8888": return "DNS 8.8.8.8";
                case "GoogleDNS8844": return "DNS 8.8.4.4";
                default: return key;
            }
        }

        public static List<ProbeTarget> FilterTargets(List<ProbeTarget> all, bool quickOnly)
        {
            if (!quickOnly) return all;
            var quick = new List<ProbeTarget>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsQuick) quick.Add(all[i]);
            }
            return quick.Count > 0 ? quick : all;
        }

        public static Task<ProbeBatchResult> RunBatchAsync(
            List<ProbeTarget> targets,
            int timeoutMs,
            int maxParallel,
            CancellationToken ct)
        {
            return Task.Run(delegate
            {
                var batch = new ProbeBatchResult();
                if (targets == null || targets.Count == 0) return batch;

                var results = new ProbeTargetResult[targets.Count];
                int concurrency = Math.Max(1, Math.Min(maxParallel, 12));
                using (var sem = new SemaphoreSlim(concurrency, concurrency))
                {
                    var tasks = new Task[targets.Count];
                    for (int i = 0; i < targets.Count; i++)
                    {
                        int idx = i;
                        ProbeTarget target = targets[idx];
                        tasks[idx] = Task.Run(delegate
                        {
                            sem.Wait(ct);
                            try
                            {
                                results[idx] = target.IsPingOnly
                                    ? ProbePing(target, timeoutMs)
                                    : ProbeHttps(target, timeoutMs);
                            }
                            catch (OperationCanceledException)
                            {
                                results[idx] = new ProbeTargetResult(target);
                                results[idx].StatusText = "Отменено";
                            }
                            finally
                            {
                                sem.Release();
                            }
                        }, ct);
                    }
                    try { Task.WaitAll(tasks, ct); }
                    catch (OperationCanceledException) { }
                }

                int totalWeight = 0;
                int okWeight = 0;
                int latencySum = 0;
                int latencyCount = 0;

                for (int i = 0; i < results.Length; i++)
                {
                    ProbeTargetResult r = results[i] ?? new ProbeTargetResult(targets[i]);
                    batch.Items.Add(r);
                    batch.TotalCount++;
                    totalWeight += targets[i].Weight;
                    if (r.Success)
                    {
                        batch.OkCount++;
                        okWeight += targets[i].Weight;
                        if (r.LatencyMs >= 0)
                        {
                            latencySum += r.LatencyMs;
                            latencyCount++;
                        }
                    }
                }

                if (latencyCount > 0) batch.AvgPingMs = latencySum / latencyCount;

                // Score: 85% weighted reachability + 15% latency bonus
                if (totalWeight > 0)
                {
                    double reachRatio = (double)okWeight / (double)totalWeight;
                    double speedBonus = 0;
                    if (batch.OkCount > 0 && batch.AvgPingMs >= 0)
                    {
                        speedBonus = Math.Max(0.0, 1.0 - (batch.AvgPingMs / 1800.0)) * 15.0 * reachRatio;
                    }
                    batch.Score = (int)Math.Round(Math.Min(100.0, reachRatio * 85.0 + speedBonus));
                }

                return batch;
            }, ct);
        }

        private static ProbeTargetResult ProbePing(ProbeTarget target, int timeoutMs)
        {
            var r = new ProbeTargetResult(target);
            try
            {
                using (var ping = new Ping())
                {
                    PingReply reply = ping.Send(target.Host, timeoutMs);
                    if (reply != null && reply.Status == IPStatus.Success)
                    {
                        r.Success = true;
                        r.LatencyMs = (int)reply.RoundtripTime;
                        r.StatusText = r.LatencyMs + " мс";
                        r.ProtocolUsed = "ICMP";
                    }
                    else
                    {
                        r.StatusText = reply != null ? reply.Status.ToString() : "Тайм-аут";
                    }
                }
            }
            catch
            {
                r.StatusText = "Недоступно";
            }
            return r;
        }

        private static ProbeTargetResult ProbeHttps(ProbeTarget target, int timeoutMs)
        {
            var r = new ProbeTargetResult(target);
            var sw = Stopwatch.StartNew();
            TcpClient client = null;
            SslStream ssl = null;

            try
            {
                client = new TcpClient();
                client.NoDelay = true;
                client.ReceiveTimeout = timeoutMs;
                client.SendTimeout = timeoutMs;

                IAsyncResult connectAr = client.BeginConnect(target.Host, target.Port, null, null);
                if (!connectAr.AsyncWaitHandle.WaitOne(timeoutMs, false))
                {
                    r.StatusText = "Тайм-аут TCP";
                    return r;
                }
                client.EndConnect(connectAr);

                ssl = new SslStream(client.GetStream(), false, AcceptAnyCertForProbe, null);
                SslProtocols protocols = SslProtocols.Tls12;
                if (_tls13Supported) protocols |= Tls13Flag;

                IAsyncResult authAr = ssl.BeginAuthenticateAsClient(target.Host, null, protocols, false, null, null);
                if (!authAr.AsyncWaitHandle.WaitOne(timeoutMs, false))
                {
                    r.StatusText = "Тайм-аут TLS";
                    return r;
                }
                ssl.EndAuthenticateAsClient(authAr);

                r.ProtocolUsed = ssl.SslProtocol == Tls13Flag ? "TLS 1.3" :
                                 (ssl.SslProtocol == SslProtocols.Tls12 ? "TLS 1.2" : ssl.SslProtocol.ToString());

                // Send lightweight HTTP/1.1 HEAD with Connection: close to avoid pooled sockets
                string req = "HEAD " + target.Path + " HTTP/1.1\r\n" +
                             "Host: " + target.Host + "\r\n" +
                             "User-Agent: Mozilla/5.0 ZapretUI/1.0\r\n" +
                             "Accept: */*\r\n" +
                             "Connection: close\r\n\r\n";
                byte[] reqBytes = Encoding.ASCII.GetBytes(req);
                ssl.Write(reqBytes, 0, reqBytes.Length);
                ssl.Flush();

                byte[] buf = new byte[128];
                int read = ssl.Read(buf, 0, buf.Length);
                sw.Stop();

                if (read > 0)
                {
                    string firstLine = Encoding.ASCII.GetString(buf, 0, read);
                    if (firstLine.StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase))
                    {
                        r.Success = true;
                        r.LatencyMs = (int)sw.ElapsedMilliseconds;
                        string code = ExtractHttpCode(firstLine);
                        r.StatusText = "OK " + code;
                        return r;
                    }
                }

                r.StatusText = "Пустой ответ";
            }
            catch (IOException)
            {
                r.StatusText = "Сброс DPI";
            }
            catch (SocketException ex)
            {
                if (ex.SocketErrorCode == SocketError.TimedOut) r.StatusText = "Тайм-аут";
                else if (ex.SocketErrorCode == SocketError.ConnectionReset) r.StatusText = "Сброс RST";
                else r.StatusText = "Сбой сети";
            }
            catch (AuthenticationException)
            {
                r.StatusText = "Ошибка TLS";
            }
            catch
            {
                r.StatusText = "Ошибка";
            }
            finally
            {
                if (ssl != null) { try { ssl.Dispose(); } catch { } }
                if (client != null) { try { client.Close(); } catch { } }
            }
            return r;
        }

        private static bool AcceptAnyCertForProbe(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors errors)
        {
            // Only checking reachability/DPI response; never sending sensitive data.
            return true;
        }

        private static string ExtractHttpCode(string line)
        {
            int sp = line.IndexOf(' ');
            if (sp < 0 || sp + 4 > line.Length) return string.Empty;
            int end = line.IndexOfAny(new char[] { ' ', '\r', '\n' }, sp + 1);
            if (end < 0) end = Math.Min(line.Length, sp + 4);
            return line.Substring(sp + 1, end - sp - 1);
        }
    }
}
