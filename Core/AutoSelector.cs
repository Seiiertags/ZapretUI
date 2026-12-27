using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ZapretUI.Core
{
    public enum ConnectionPhase
    {
        Disconnected,
        Connecting,
        Scanning,
        Connected,
        Warning,
        Error
    }

    public sealed class AutoSelector : IDisposable
    {
        private readonly AppSettings _settings;
        private readonly ZapretEngine _engine;
        private readonly RingLog _log;

        private CancellationTokenSource _scanCts;
        private System.Threading.Timer _watchdogTimer;
        private int _consecutiveFailures;
        private int _watchdogBusy;

        public ConnectionPhase Phase;
        public string StatusMessage;
        public string ScanProgressText;
        public int ScanProgressPercent;
        public ProbeBatchResult LastProbeResult;
        public List<ZapretProfile> Profiles;
        public List<ProbeTarget> Targets;
        public ZapretRuntimeOptions RuntimeOptions;
        public bool IsBusy;

        public event Action StateUpdated;
        public event Action ProfilesUpdated;
        public event Action ElevationRequired;

        public AutoSelector(AppSettings settings, ZapretEngine engine, RingLog log)
        {
            _settings = settings;
            _engine = engine;
            _log = log;
            Phase = ConnectionPhase.Disconnected;
            StatusMessage = "Отключено";
            ScanProgressText = string.Empty;
            Profiles = new List<ZapretProfile>();
            Targets = new List<ProbeTarget>();
            RuntimeOptions = new ZapretRuntimeOptions();

            _engine.StateChanged += OnEngineStateChanged;
            _watchdogTimer = new System.Threading.Timer(OnWatchdogTick, null, Timeout.Infinite, Timeout.Infinite);
        }

        public void ReloadWorkspace()
        {
            string resolved = ZapretEngine.AutoDetectZapretFolder(_settings.ZapretPath);
            if (!string.IsNullOrEmpty(resolved) && !string.Equals(resolved, _settings.ZapretPath, StringComparison.OrdinalIgnoreCase))
            {
                _settings.ZapretPath = resolved;
                _settings.Save();
            }

            if (ZapretEngine.IsValidZapretFolder(_settings.ZapretPath))
            {
                RuntimeOptions = ZapretEngine.ReadRuntimeOptions(_settings.ZapretPath);
                Profiles = StrategyParser.LoadProfiles(_settings.ZapretPath, _settings);
                Targets = NetworkProber.LoadTargets(_settings.ZapretPath);
                _log.Info(string.Format("Загружено профилей: {0}, целей проверки: {1}", Profiles.Count, Targets.Count));
            }
            else
            {
                RuntimeOptions = new ZapretRuntimeOptions();
                Profiles = new List<ZapretProfile>();
                Targets = NetworkProber.LoadTargets(string.Empty);
            }

            RaiseProfilesUpdated();
            RaiseStateUpdated();
        }

        public void CancelActiveTask()
        {
            CancellationTokenSource cts = _scanCts;
            if (cts != null)
            {
                try { cts.Cancel(); }
                catch { }
            }
        }

        public void UpdateWatchdog()
        {
            if (_settings.WatchdogIntervalSec > 0 && _engine.IsRunning)
            {
                int ms = _settings.WatchdogIntervalSec * 1000;
                _watchdogTimer.Change(ms, ms);
            }
            else
            {
                _watchdogTimer.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }

        public void Disconnect()
        {
            CancelActiveTask();
            _watchdogTimer.Change(Timeout.Infinite, Timeout.Infinite);
            _consecutiveFailures = 0;
            _engine.Stop();
            Phase = ConnectionPhase.Disconnected;
            StatusMessage = "Отключено пользователем";
            ScanProgressText = string.Empty;
            ScanProgressPercent = 0;
            IsBusy = false;
            RaiseStateUpdated();
        }

        public void ConnectManual(ZapretProfile profile)
        {
            if (profile == null) return;
            if (!EnsureElevated()) return;

            Task.Run(delegate
            {
                CancelActiveTask();
                IsBusy = true;
                _settings.AutoMode = false;
                _settings.LastProfile = profile.FileName;
                _settings.Save();

                Phase = ConnectionPhase.Connecting;
                StatusMessage = "Подключение «" + profile.DisplayName + "»...";
                RaiseStateUpdated();

                string err;
                if (!_engine.StartProfile(_settings.ZapretPath, profile, RuntimeOptions, out err))
                {
                    Phase = ConnectionPhase.Error;
                    StatusMessage = err;
                    IsBusy = false;
                    RaiseStateUpdated();
                    return;
                }

                _consecutiveFailures = 0;
                Phase = ConnectionPhase.Connected;
                StatusMessage = "Подключено (ручной выбор)";
                IsBusy = false;
                UpdateWatchdog();
                RaiseStateUpdated();

                // Verify reachability right after connecting
                RunHealthCheckOnce(profile, true, CancellationToken.None);
            });
        }

        public void SmartAutoConnect()
        {
            if (!EnsureElevated()) return;
            if (IsBusy) return;

            _settings.AutoMode = true;
            _settings.Save();

            if (!ZapretEngine.IsValidZapretFolder(_settings.ZapretPath) || Profiles.Count == 0)
            {
                Phase = ConnectionPhase.Error;
                StatusMessage = "Не указан каталог Zapret. Откройте «Настройки».";
                RaiseStateUpdated();
                return;
            }

            var cts = new CancellationTokenSource();
            _scanCts = cts;
            CancellationToken ct = cts.Token;

            Task.Run(delegate
            {
                IsBusy = true;
                Phase = ConnectionPhase.Connecting;
                ScanProgressPercent = 5;
                ScanProgressText = "Проверка сохранённого профиля...";
                StatusMessage = "Автоподключение...";
                RaiseStateUpdated();

                try
                {
                    // 1. Fast path: try last known good profile first.
                    ZapretProfile preferred = FindPreferredCachedProfile();
                    if (preferred != null)
                    {
                        string err;
                        StatusMessage = "Быстрое подключение «" + preferred.DisplayName + "»...";
                        RaiseStateUpdated();

                        if (_engine.StartProfile(_settings.ZapretPath, preferred, RuntimeOptions, out err))
                        {
                            Thread.Sleep(350);
                            ProbeBatchResult quickRes = RunHealthCheckOnce(preferred, true, ct);
                            if (quickRes != null && quickRes.Score >= Math.Min(75, _settings.EarlyStopScoreThreshold))
                            {
                                _settings.LastProfile = preferred.FileName;
                                _settings.Save();
                                _consecutiveFailures = 0;
                                Phase = ConnectionPhase.Connected;
                                StatusMessage = string.Format("Автовыбор: {0} ({1}%)", preferred.DisplayName, quickRes.Score);
                                ScanProgressText = string.Empty;
                                ScanProgressPercent = 100;
                                UpdateWatchdog();
                                _log.Ok("Быстрое автоподключение выполнено: «" + preferred.DisplayName + "»");
                                return;
                            }
                            _log.Warn(string.Format("Профиль «{0}» набрал только {1}%, запускаю автоподбор...", preferred.DisplayName, quickRes != null ? quickRes.Score : 0));
                        }
                    }

                    // 2. Full / early-stop auto scan across available profiles
                    RunScanInternal(true, _settings.EarlyStopAutoScan, ct);
                }
                catch (OperationCanceledException)
                {
                    _log.Info("Автоподбор отменён.");
                    if (!_engine.IsRunning)
                    {
                        Phase = ConnectionPhase.Disconnected;
                        StatusMessage = "Отменено";
                    }
                }
                finally
                {
                    IsBusy = false;
                    ScanProgressText = string.Empty;
                    if (_scanCts == cts) _scanCts = null;
                    cts.Dispose();
                    RaiseProfilesUpdated();
                    RaiseStateUpdated();
                }
            }, ct);
        }

        public void RunFullScan(bool connectBest)
        {
            if (!EnsureElevated()) return;
            if (IsBusy) return;
            if (Profiles.Count == 0) return;

            var cts = new CancellationTokenSource();
            _scanCts = cts;
            CancellationToken ct = cts.Token;

            Task.Run(delegate
            {
                IsBusy = true;
                try
                {
                    RunScanInternal(connectBest, false, ct);
                }
                catch (OperationCanceledException)
                {
                    _log.Info("Тестирование остановлено пользователем.");
                    if (!_engine.IsRunning)
                    {
                        Phase = ConnectionPhase.Disconnected;
                        StatusMessage = "Тест прерван";
                    }
                }
                finally
                {
                    IsBusy = false;
                    ScanProgressText = string.Empty;
                    if (_scanCts == cts) _scanCts = null;
                    cts.Dispose();
                    RaiseProfilesUpdated();
                    RaiseStateUpdated();
                }
            }, ct);
        }

        public void RunCurrentProbeOnly()
        {
            Task.Run(delegate
            {
                ZapretProfile active = _engine.ActiveProfile;
                ProbeBatchResult res = RunHealthCheckOnce(active, _settings.QuickTestMode, CancellationToken.None);
                if (active == null && res != null)
                {
                    _log.Info(string.Format("Прямой тест сети (без Zapret): {0}/{1} OK, ср. {2} мс",
                        res.OkCount, res.TotalCount, res.AvgPingMs >= 0 ? res.AvgPingMs.ToString() : "—"));
                }
                RaiseStateUpdated();
            });
        }

        private void RunScanInternal(bool connectBest, bool allowEarlyStop, CancellationToken ct)
        {
            Phase = ConnectionPhase.Scanning;
            _watchdogTimer.Change(Timeout.Infinite, Timeout.Infinite);

            List<ZapretProfile> ordered = BuildScanOrder();
            List<ProbeTarget> probeTargets = NetworkProber.FilterTargets(Targets, _settings.QuickTestMode);

            ZapretProfile bestProfile = null;
            int bestScore = -1;
            int bestPing = int.MaxValue;

            _log.Info(string.Format("Начат подбор по {0} профилям ({1} целей на профиль)...", ordered.Count, probeTargets.Count));

            for (int i = 0; i < ordered.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                ZapretProfile p = ordered[i];
                p.State = ProfileTestState.Testing;
                ScanProgressPercent = (int)(((i + 0.2) / ordered.Count) * 100.0);
                ScanProgressText = string.Format("Проверка {0}/{1}: {2}", i + 1, ordered.Count, p.DisplayName);
                StatusMessage = ScanProgressText;
                RaiseProfilesUpdated();
                RaiseStateUpdated();

                string err;
                if (!_engine.StartProfile(_settings.ZapretPath, p, RuntimeOptions, out err))
                {
                    p.State = ProfileTestState.Failed;
                    p.Score = 0;
                    p.LastError = err;
                    continue;
                }

                // Brief stabilization for WinDivert filter activation
                Thread.Sleep(300);
                ct.ThrowIfCancellationRequested();

                ProbeBatchResult res = NetworkProber.RunBatchAsync(
                    probeTargets, _settings.ProbeTimeoutMs, _settings.MaxParallelProbes, ct).GetAwaiter().GetResult();

                ApplyResultToProfile(p, res);
                LastProbeResult = res;
                _log.Info(string.Format("  {0}: {1}% ({2}/{3} OK, {4} мс)",
                    p.DisplayName, res.Score, res.OkCount, res.TotalCount, res.AvgPingMs >= 0 ? res.AvgPingMs.ToString() : "—"));

                bool isBetter = res.Score > bestScore ||
                    (res.Score == bestScore && res.AvgPingMs >= 0 && res.AvgPingMs < bestPing);

                if (isBetter)
                {
                    bestScore = res.Score;
                    bestPing = res.AvgPingMs >= 0 ? res.AvgPingMs : int.MaxValue;
                    bestProfile = p;
                }

                ScanProgressPercent = (int)(((i + 1.0) / ordered.Count) * 100.0);
                RaiseProfilesUpdated();
                RaiseStateUpdated();

                if (allowEarlyStop && res.Score >= _settings.EarlyStopScoreThreshold && res.OkCount >= Math.Max(1, res.TotalCount - 0))
                {
                    _log.Ok(string.Format("Найден отличный профиль «{0}» ({1}%), досрочное подключение!", p.DisplayName, res.Score));
                    break;
                }
            }

            _settings.SaveCache();

            if (connectBest && bestProfile != null && bestScore > 0)
            {
                if (_engine.ActiveProfile != bestProfile)
                {
                    string err;
                    if (!_engine.StartProfile(_settings.ZapretPath, bestProfile, RuntimeOptions, out err))
                    {
                        Phase = ConnectionPhase.Error;
                        StatusMessage = err;
                        return;
                    }
                    Thread.Sleep(300);
                }
                _settings.LastProfile = bestProfile.FileName;
                _settings.AutoMode = true;
                _settings.Save();
                _consecutiveFailures = 0;
                Phase = bestScore >= 70 ? ConnectionPhase.Connected : ConnectionPhase.Warning;
                StatusMessage = string.Format("Лучший профиль: {0} ({1}%)", bestProfile.DisplayName, bestScore);
                ScanProgressPercent = 100;
                UpdateWatchdog();
                _log.Ok(string.Format("Автоматически подключён лучший профиль: «{0}» ({1}%)", bestProfile.DisplayName, bestScore));
            }
            else if (connectBest)
            {
                _engine.Stop();
                Phase = ConnectionPhase.Error;
                StatusMessage = "Не найдено рабочих профилей. Проверьте сеть, DNS (DoH) и диагностику.";
                _log.Error(StatusMessage);
            }
            else
            {
                if (bestProfile != null)
                {
                    StatusMessage = string.Format("Тест завершён. Лидер: {0} ({1}%)", bestProfile.DisplayName, bestScore);
                    Phase = _engine.IsRunning ? ConnectionPhase.Connected : ConnectionPhase.Disconnected;
                }
            }
        }

        private ProbeBatchResult RunHealthCheckOnce(ZapretProfile profile, bool quickMode, CancellationToken ct)
        {
            List<ProbeTarget> list = NetworkProber.FilterTargets(Targets, quickMode);
            ProbeBatchResult res = NetworkProber.RunBatchAsync(
                list, _settings.ProbeTimeoutMs, _settings.MaxParallelProbes, ct).GetAwaiter().GetResult();

            LastProbeResult = res;
            if (profile != null && res != null)
            {
                ApplyResultToProfile(profile, res);
                _settings.SaveCache();
                RaiseProfilesUpdated();
            }
            RaiseStateUpdated();
            return res;
        }

        private void ApplyResultToProfile(ZapretProfile p, ProbeBatchResult res)
        {
            p.Score = res.Score;
            p.AvgPingMs = res.AvgPingMs;
            p.OkCount = res.OkCount;
            p.TotalCount = res.TotalCount;
            p.LastTestedUtc = DateTime.UtcNow;
            p.LastError = string.Empty;

            if (res.Score >= 75) p.State = ProfileTestState.Working;
            else if (res.Score >= 35) p.State = ProfileTestState.Degraded;
            else p.State = ProfileTestState.Failed;

            CachedProfileStat st = _settings.GetOrCreateStat(p.FileName);
            st.Score = p.Score;
            st.AvgPingMs = p.AvgPingMs;
            st.OkCount = p.OkCount;
            st.TotalCount = p.TotalCount;
            st.IsFavorite = p.IsFavorite;
            st.LastTestedTicks = p.LastTestedUtc.Ticks;
        }

        private ZapretProfile FindPreferredCachedProfile()
        {
            if (!string.IsNullOrEmpty(_settings.LastProfile))
            {
                for (int i = 0; i < Profiles.Count; i++)
                {
                    if (string.Equals(Profiles[i].FileName, _settings.LastProfile, StringComparison.OrdinalIgnoreCase))
                    {
                        return Profiles[i];
                    }
                }
            }

            ZapretProfile best = null;
            for (int i = 0; i < Profiles.Count; i++)
            {
                ZapretProfile p = Profiles[i];
                if (p.Score >= 70 && (best == null || p.Score > best.Score)) best = p;
            }
            return best;
        }

        private List<ZapretProfile> BuildScanOrder()
        {
            var copy = new List<ZapretProfile>(Profiles);
            copy.Sort(delegate(ZapretProfile a, ZapretProfile b)
            {
                if (a.IsFavorite != b.IsFavorite) return a.IsFavorite ? -1 : 1;
                if (a.Score >= 0 && b.Score >= 0 && a.Score != b.Score) return b.Score.CompareTo(a.Score);
                if (a.Score >= 70 && b.Score < 70) return -1;
                if (b.Score >= 70 && a.Score < 70) return 1;
                return a.PriorityOrder.CompareTo(b.PriorityOrder);
            });
            return copy;
        }

        private void OnWatchdogTick(object state)
        {
            if (IsBusy || !_engine.IsRunning) return;
            if (Interlocked.Exchange(ref _watchdogBusy, 1) == 1) return;

            try
            {
                ZapretProfile active = _engine.ActiveProfile;
                if (active == null) return;

                List<ProbeTarget> checkTargets = NetworkProber.FilterTargets(Targets, true);
                ProbeBatchResult res = NetworkProber.RunBatchAsync(
                    checkTargets, _settings.ProbeTimeoutMs, 4, CancellationToken.None).GetAwaiter().GetResult();

                LastProbeResult = res;
                if (res.OkCount == 0 || res.Score < 35)
                {
                    _consecutiveFailures++;
                    _log.Warn(string.Format("Контроль связи: провал ({0}/{1} OK, сбой #{2})", res.OkCount, res.TotalCount, _consecutiveFailures));

                    if (_consecutiveFailures >= 2)
                    {
                        if (_settings.AutoMode || _settings.AutoFailoverOnDrop)
                        {
                            _log.Warn("Потеряна связь на «" + active.DisplayName + "» — запускаю автоматическое переключение...");
                            _consecutiveFailures = 0;
                            SmartAutoConnect();
                        }
                        else
                        {
                            Phase = ConnectionPhase.Warning;
                            StatusMessage = "Связь нестабильна на «" + active.DisplayName + "»";
                        }
                    }
                }
                else
                {
                    _consecutiveFailures = 0;
                    ApplyResultToProfile(active, res);
                    if (Phase == ConnectionPhase.Warning) Phase = ConnectionPhase.Connected;
                }
                RaiseStateUpdated();
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _watchdogBusy, 0);
            }
        }

        private void OnEngineStateChanged()
        {
            if (!IsBusy)
            {
                if (!_engine.IsRunning && Phase == ConnectionPhase.Connected)
                {
                    Phase = ConnectionPhase.Disconnected;
                    StatusMessage = "Соединение остановлено";
                    _watchdogTimer.Change(Timeout.Infinite, Timeout.Infinite);
                }
                RaiseStateUpdated();
            }
        }

        private bool EnsureElevated()
        {
            if (WindowsInterop.IsAdministrator()) return true;
            Phase = ConnectionPhase.Warning;
            StatusMessage = "Требуются права администратора для запуска WinDivert.";
            RaiseStateUpdated();
            Action handler = ElevationRequired;
            if (handler != null) handler();
            return false;
        }

        private void RaiseStateUpdated()
        {
            Action handler = StateUpdated;
            if (handler != null) handler();
        }

        private void RaiseProfilesUpdated()
        {
            Action handler = ProfilesUpdated;
            if (handler != null) handler();
        }

        public void Dispose()
        {
            CancelActiveTask();
            if (_watchdogTimer != null) _watchdogTimer.Dispose();
            _engine.StateChanged -= OnEngineStateChanged;
        }
    }
}
