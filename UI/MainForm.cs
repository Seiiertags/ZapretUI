using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZapretUI.Core;
using ZapretUI.UI.Views;

namespace ZapretUI.UI
{
    public sealed class MainForm : Form
    {
        private readonly AppSettings _settings;
        private readonly RingLog _log;
        private readonly ZapretEngine _engine;
        private readonly AutoSelector _selector;
        private readonly bool _startMinimized;
        private readonly bool _autoConnectArg;

        private Panel _sidebar;
        private Panel _contentHost;
        private NavButton[] _navButtons;
        private Label _lblPrivBadge;
        private Label _lblMemInfo;

        private HomeView _homeView;
        private ProfilesView _profilesView;
        private SettingsView _settingsView;
        private DiagnosticsView _diagView;
        private LogsView _logsView;
        private int _activeTab;

        private NotifyIcon _trayIcon;
        private Icon _trayCurrentIcon;
        private Icon _appIcon;
        private Timer _animTimer;
        private Timer _uptimeTimer;
        private System.Diagnostics.Stopwatch _animClock;
        private double _lastAnimSec;
        private bool _forceExit;
        private bool _logDirty;
        private bool _stateDirty;
        private bool _profilesDirty;
        private DateTime _lastMemUpdate;

        public MainForm(bool startMinimized, bool autoConnectArg)
        {
            _startMinimized = startMinimized;
            _autoConnectArg = autoConnectArg;

            _settings = AppSettings.Load();
            _log = new RingLog(500);
            _engine = new ZapretEngine(_log);
            _selector = new AutoSelector(_settings, _engine, _log);

            UpdateDpiScale();
            Text = "Zapret UI";
            BackColor = Theme.BgCanvas;
            ForeColor = Theme.TextPrimary;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Theme.S(980), Theme.S(640));
            MinimumSize = new Size(Theme.S(880), Theme.S(560));
            DoubleBuffered = true;

            try { _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { _appIcon = null; }
            if (_appIcon == null) _appIcon = CreateStatusIcon(Theme.Accent, false);
            Icon = _appIcon;

            BuildShell();
            SetupTray();
            SetupTimers();

            _log.EntryAdded += delegate { _logDirty = true; ScheduleUiFlush(); };
            _selector.StateUpdated += delegate { _stateDirty = true; ScheduleUiFlush(); };
            _selector.ProfilesUpdated += delegate { _profilesDirty = true; ScheduleUiFlush(); };
            _selector.ElevationRequired += OnElevationRequired;

            _log.Info("Zapret UI запущен" + (WindowsInterop.IsAdministrator() ? " (режим администратора)." : " (без прав администратора)."));
            _selector.ReloadWorkspace();
            _homeView.RefreshProfilesList();
            _homeView.RefreshState();
            _profilesView.RefreshData();
            _logsView.RefreshLog();
            UpdateTrayVisual();
            UpdateFooterStatus();
        }

        private void UpdateDpiScale()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Theme.DpiScale = Math.Max(1.0f, g.DpiX / 96f);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowsInterop.ApplyDarkTitleBar(
                Handle,
                WindowsInterop.ToColorRef(Theme.BgSidebar),
                WindowsInterop.ToColorRef(Theme.BorderStrong));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_startMinimized || _settings.StartMinimized)
            {
                HideToTray();
            }

            if ((_autoConnectArg || (_settings.AutoConnectOnStart && WindowsInterop.IsAdministrator()))
                && ZapretEngine.IsValidZapretFolder(_settings.ZapretPath))
            {
                if (_settings.AutoMode) _selector.SmartAutoConnect();
                else if (!string.IsNullOrEmpty(_settings.LastProfile))
                {
                    for (int i = 0; i < _selector.Profiles.Count; i++)
                    {
                        if (string.Equals(_selector.Profiles[i].FileName, _settings.LastProfile, StringComparison.OrdinalIgnoreCase))
                        {
                            _selector.ConnectManual(_selector.Profiles[i]);
                            break;
                        }
                    }
                }
            }
        }

        private void BuildShell()
        {
            int sideW = Theme.S(214);
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = sideW;
            _sidebar.BackColor = Theme.BgSidebar;
            _sidebar.Paint += OnSidebarPaint;
            Controls.Add(_sidebar);

            // Navigation items
            _navButtons = new NavButton[]
            {
                new NavButton("Главная", UiIcon.Home),
                new NavButton("Профили", UiIcon.Profiles),
                new NavButton("Настройки", UiIcon.Settings),
                new NavButton("Диагностика", UiIcon.Diagnostics),
                new NavButton("Журнал", UiIcon.Logs)
            };

            int ny = Theme.S(76);
            for (int i = 0; i < _navButtons.Length; i++)
            {
                int tabIdx = i;
                NavButton btn = _navButtons[i];
                btn.SetBounds(0, ny, sideW, Theme.S(42));
                btn.Click += delegate { SwitchTab(tabIdx); };
                _sidebar.Controls.Add(btn);
                ny += Theme.S(44);
            }

            // Bottom sidebar status pill
            _lblPrivBadge = new Label();
            _lblPrivBadge.Font = Theme.FontSmallBold;
            _lblPrivBadge.TextAlign = ContentAlignment.MiddleCenter;
            _lblPrivBadge.Cursor = Cursors.Hand;
            _lblPrivBadge.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _lblPrivBadge.SetBounds(Theme.S(14), _sidebar.Height - Theme.S(68), sideW - Theme.S(28), Theme.S(28));
            _lblPrivBadge.Click += delegate
            {
                if (!WindowsInterop.IsAdministrator()) RequestElevate();
            };
            _sidebar.Controls.Add(_lblPrivBadge);

            _lblMemInfo = new Label();
            _lblMemInfo.Font = Theme.FontBadge;
            _lblMemInfo.ForeColor = Theme.TextMuted;
            _lblMemInfo.BackColor = Color.Transparent;
            _lblMemInfo.TextAlign = ContentAlignment.MiddleCenter;
            _lblMemInfo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _lblMemInfo.SetBounds(Theme.S(14), _sidebar.Height - Theme.S(34), sideW - Theme.S(28), Theme.S(20));
            _sidebar.Controls.Add(_lblMemInfo);

            // Content host
            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Theme.BgCanvas;
            Controls.Add(_contentHost);
            _contentHost.BringToFront();

            _homeView = new HomeView(_settings, _engine, _selector);
            _profilesView = new ProfilesView(_settings, _engine, _selector);
            _settingsView = new SettingsView(_settings, _engine, _selector, _log);
            _diagView = new DiagnosticsView(_settings, _engine, _selector, _log);
            _logsView = new LogsView(_log);

            _homeView.NavigateToProfiles += delegate { SwitchTab(1); };
            _homeView.NavigateToSettings += delegate { SwitchTab(2); };
            _homeView.RequestElevate += RequestElevate;
            _homeView.RequestAnimationTick += EnsureAnimTimerRunning;
            _homeView.RequestImportZip += delegate
            {
                string found = ZapretEngine.FindZapretArchiveInDownloads();
                SwitchTab(2);
                _settingsView.TriggerZipImport(found);
            };
            _settingsView.WorkspaceChanged += delegate
            {
                _homeView.RefreshProfilesList();
                _homeView.RefreshState();
                _profilesView.RefreshData();
            };
            _diagView.RequestElevate += RequestElevate;

            Control[] allViews = new Control[] { _homeView, _profilesView, _settingsView, _diagView, _logsView };
            for (int i = 0; i < allViews.Length; i++)
            {
                allViews[i].Dock = DockStyle.Fill;
                allViews[i].Visible = (i == 0);
                _contentHost.Controls.Add(allViews[i]);
            }

            _navButtons[0].Active = true;
        }

        private void OnSidebarPaint(object sender, PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            // Brand emblem + title
            var logoRect = new RectangleF(Theme.S(18), Theme.S(20), Theme.S(30), Theme.S(30));
            Theme.DrawIcon(e.Graphics, UiIcon.Logo, logoRect, Color.White, 1.5f);
            using (var tb = new SolidBrush(Theme.TextPrimary))
            using (var sb = new SolidBrush(Theme.TextMuted))
            {
                e.Graphics.DrawString("Zapret UI", Theme.FontBrand, tb, Theme.S(55), Theme.S(17));
                e.Graphics.DrawString("v1.0 · C# Native", Theme.FontBadge, sb, Theme.S(56), Theme.S(39));
            }
            // Crisp right border
            using (var p = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(p, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            }
        }

        private void SwitchTab(int idx)
        {
            if (idx == _activeTab) return;
            _activeTab = idx;
            for (int i = 0; i < _navButtons.Length; i++)
            {
                _navButtons[i].Active = (i == idx);
                _navButtons[i].Invalidate();
            }

            _homeView.Visible = (idx == 0);
            _profilesView.Visible = (idx == 1);
            _settingsView.Visible = (idx == 2);
            _diagView.Visible = (idx == 3);
            _logsView.Visible = (idx == 4);

            if (idx == 0)
            {
                _homeView.RefreshState();
                EnsureAnimTimerRunning();
            }
            else if (idx == 1) _profilesView.RefreshData();
            else if (idx == 2) _settingsView.LoadValues();
            else if (idx == 3) _diagView.RunChecks();
            else if (idx == 4) _logsView.RefreshLog();
        }

        private void SetupTray()
        {
            var menu = new ContextMenuStrip();
            var mOpen = new ToolStripMenuItem("Открыть Zapret UI");
            mOpen.Click += delegate { RestoreFromTray(); };
            var mAuto = new ToolStripMenuItem("Автоподбор лучшего");
            mAuto.Click += delegate { _selector.SmartAutoConnect(); };
            var mStop = new ToolStripMenuItem("Отключить");
            mStop.Click += delegate { _selector.Disconnect(); };
            var mExit = new ToolStripMenuItem("Выход");
            mExit.Click += delegate { ExitCompletely(); };

            menu.Items.Add(mOpen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(mAuto);
            menu.Items.Add(mStop);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(mExit);

            _trayIcon = new NotifyIcon();
            _trayIcon.Text = "Zapret UI — Отключено";
            _trayCurrentIcon = CreateStatusIcon(Theme.TextMuted, true);
            _trayIcon.Icon = _trayCurrentIcon;
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void SetupTimers()
        {
            // Runs at ~60 FPS ONLY while spinner/hover/progress animations are active (0% idle CPU!)
            _animClock = new System.Diagnostics.Stopwatch();
            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += delegate
            {
                if (Visible && _activeTab == 0 && (_selector.IsBusy || _homeView.NeedsAnimation))
                {
                    double now = _animClock.Elapsed.TotalSeconds;
                    float dt = (float)(now - _lastAnimSec);
                    _lastAnimSec = now;
                    _homeView.StepAnimation(dt);
                }
                else
                {
                    _animTimer.Stop();
                }
            };

            // Runs at 1 Hz only while connected & visible
            _uptimeTimer = new Timer();
            _uptimeTimer.Interval = 1000;
            _uptimeTimer.Tick += delegate
            {
                if (Visible && _activeTab == 0) _homeView.UpdateUptimeLabel();
                if ((DateTime.UtcNow - _lastMemUpdate).TotalSeconds >= 5) UpdateFooterStatus();
                if (!_engine.IsRunning && !_selector.IsBusy) _uptimeTimer.Stop();
            };
        }

        private void EnsureAnimTimerRunning()
        {
            if (IsDisposed || !Visible || _activeTab != 0) return;
            if (!_selector.IsBusy && !_homeView.NeedsAnimation) return;
            if (!_animTimer.Enabled)
            {
                _animClock.Restart();
                _lastAnimSec = 0;
                _animTimer.Start();
            }
        }

        private void ScheduleUiFlush()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(new Action(FlushUiUpdates)); }
            catch { }
        }

        private void FlushUiUpdates()
        {
            if (_profilesDirty)
            {
                _profilesDirty = false;
                _homeView.RefreshProfilesList();
                if (_activeTab == 1) _profilesView.RefreshData();
            }
            if (_stateDirty)
            {
                _stateDirty = false;
                _homeView.RefreshState();
                if (_activeTab == 1) _profilesView.RefreshData();
                UpdateTrayVisual();
                UpdateFooterStatus();
                EnsureAnimTimerRunning();
                if (_engine.IsRunning && Visible) _uptimeTimer.Start();
            }
            if (_logDirty)
            {
                _logDirty = false;
                if (_activeTab == 4) _logsView.RefreshLog();
            }
        }

        private void UpdateFooterStatus()
        {
            bool isAdmin = WindowsInterop.IsAdministrator();
            _lblPrivBadge.Text = isAdmin ? "● Администратор" : "▲ Без прав адм.";
            _lblPrivBadge.ForeColor = isAdmin ? Theme.EmeraldBright : Theme.Amber;
            _lblPrivBadge.BackColor = isAdmin ? Theme.EmeraldSoft : Theme.AmberSoft;

            try
            {
                using (var p = System.Diagnostics.Process.GetCurrentProcess())
                {
                    double mb = p.WorkingSet64 / (1024.0 * 1024.0);
                    _lblMemInfo.Text = string.Format("ОЗУ UI: {0:0.0} МБ", mb);
                }
            }
            catch { }
            _lastMemUpdate = DateTime.UtcNow;
        }

        private void UpdateTrayVisual()
        {
            Color c = Theme.TextMuted;
            string status = "Отключено";
            switch (_selector.Phase)
            {
                case ConnectionPhase.Connected:
                    c = Theme.EmeraldBright;
                    status = _engine.ActiveProfile != null ? _engine.ActiveProfile.DisplayName : "Подключено";
                    break;
                case ConnectionPhase.Connecting:
                case ConnectionPhase.Scanning:
                case ConnectionPhase.Warning:
                    c = Theme.Amber;
                    status = _selector.Phase == ConnectionPhase.Scanning ? "Автоподбор..." : "Подключение...";
                    break;
                case ConnectionPhase.Error:
                    c = Theme.Crimson;
                    status = "Ошибка";
                    break;
            }

            string tip = "Zapret UI — " + status;
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;

            Icon old = _trayCurrentIcon;
            _trayCurrentIcon = CreateStatusIcon(c, true);
            _trayIcon.Icon = _trayCurrentIcon;
            if (old != null) old.Dispose();
        }

        private static Icon CreateStatusIcon(Color accentColor, bool isSmallDot)
        {
            int size = isSmallDot ? 16 : 32;
            using (var bmp = new Bitmap(size, size))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Theme.SetupGraphics(g);
                g.Clear(Color.Transparent);
                Theme.DrawIcon(g, UiIcon.Logo, new RectangleF(1, 1, size - 2, size - 2), Color.White, 1.5f);
                if (isSmallDot)
                {
                    float d = 7f;
                    using (var border = new SolidBrush(Theme.BgSidebar))
                    using (var dot = new SolidBrush(accentColor))
                    {
                        g.FillEllipse(border, size - d - 1, size - d - 1, d + 1, d + 1);
                        g.FillEllipse(dot, size - d, size - d, d - 1, d - 1);
                    }
                }
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    WindowsInterop.ReleaseIconHandle(hIcon);
                }
            }
        }

        private void OnElevationRequired()
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new Action(delegate
            {
                DialogResult dr = MessageBox.Show(this,
                    "Для запуска Zapret (драйвера WinDivert) требуются права администратора.\n\nПерезапустить Zapret UI от имени администратора?",
                    "Zapret UI",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (dr == DialogResult.Yes) RequestElevate();
            }));
        }

        private void RequestElevate()
        {
            if (WindowsInterop.RestartElevated("--auto-connect"))
            {
                ExitCompletely();
            }
        }

        public void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            if (_engine.IsRunning) _uptimeTimer.Start();
            EnsureAnimTimerRunning();
        }

        private void HideToTray()
        {
            _animTimer.Stop();
            _uptimeTimer.Stop();
            Hide();
        }

        private void ExitCompletely()
        {
            _forceExit = true;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && _settings.MinimizeToTray && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            _animTimer.Stop();
            _uptimeTimer.Stop();
            _selector.Dispose();
            _engine.Dispose();
            _settings.Save();

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_trayCurrentIcon != null) _trayCurrentIcon.Dispose();
            if (_appIcon != null) _appIcon.Dispose();

            base.OnFormClosing(e);
        }
    }
}
