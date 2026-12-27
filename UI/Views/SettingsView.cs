using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ZapretUI.Core;

namespace ZapretUI.UI.Views
{
    public sealed class SettingsView : UserControl
    {
        private readonly AppSettings _settings;
        private readonly ZapretEngine _engine;
        private readonly AutoSelector _selector;
        private readonly RingLog _log;

        private TextBox _txtPath;
        private ToggleSwitch _tgAutoStartConnect;
        private ToggleSwitch _tgFailover;
        private ToggleSwitch _tgEarlyStop;
        private ToggleSwitch _tgQuickTest;
        private ToggleSwitch _tgTray;
        private ToggleSwitch _tgStartMin;
        private ToggleSwitch _tgAutostartWin;

        private DarkSelectBox _cbWatchdog;
        private DarkSelectBox _cbTimeout;
        private DarkSelectBox _cbGameFilter;
        private TextBox _txtGfTcp;
        private TextBox _txtGfUdp;
        private DarkSelectBox _cbIpset;
        private DarkSelectBox _cbYoutubeWs;
        private Label _lblSaveInfo;
        private bool _loading;

        public event Action WorkspaceChanged;

        public SettingsView(AppSettings settings, ZapretEngine engine, AutoSelector selector, RingLog log)
        {
            _settings = settings;
            _engine = engine;
            _selector = selector;
            _log = log;

            BackColor = Theme.BgCanvas;
            AutoScroll = true;
            DoubleBuffered = true;
            HandleCreated += delegate { WindowsInterop.ApplyDarkScrollbar(Handle); };
            BuildUi();
        }

        private void BuildUi()
        {
            int pad = Theme.S(24);
            int y = Theme.S(18);
            int w = Theme.S(690);

            var lblTitle = new Label();
            lblTitle.Text = "Настройки";
            lblTitle.Font = Theme.FontTitle;
            lblTitle.ForeColor = Theme.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad, y);
            Controls.Add(lblTitle);

            var lblSub = new Label();
            lblSub.Text = "Каталог Zapret, автоматизация, параметры фильтрации и автозапуск Windows";
            lblSub.Font = Theme.FontSmall;
            lblSub.ForeColor = Theme.TextSecondary;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(pad + Theme.S(2), y + Theme.S(32));
            Controls.Add(lblSub);
            y += Theme.S(66);

            // Card 1: Zapret Directory
            var cPath = CreateCard(pad, y, w, Theme.S(126), "Расположение ядра Zapret");
            _txtPath = CreateTextBox(cPath, Theme.S(16), Theme.S(46), w - Theme.S(32), _settings.ZapretPath);
            _txtPath.ReadOnly = true;

            var btnBrowse = ModernButton.Secondary("Выбрать папку", UiIcon.Folder);
            btnBrowse.SetBounds(Theme.S(16), Theme.S(82), Theme.S(155), Theme.S(32));
            btnBrowse.Click += OnBrowseFolder;
            cPath.Controls.Add(btnBrowse);

            var btnImport = ModernButton.Primary("Импорт из ZIP-архива", UiIcon.Archive);
            btnImport.SetBounds(Theme.S(180), Theme.S(82), Theme.S(195), Theme.S(32));
            btnImport.Click += delegate { TriggerZipImport(string.Empty); };
            cPath.Controls.Add(btnImport);

            var btnOpenDir = ModernButton.Secondary("Открыть каталог", UiIcon.ChevronRight);
            btnOpenDir.SetBounds(Theme.S(384), Theme.S(82), Theme.S(165), Theme.S(32));
            btnOpenDir.Click += OnOpenFolder;
            cPath.Controls.Add(btnOpenDir);
            y += Theme.S(142);

            // Card 2: Automation
            var cAuto = CreateCard(pad, y, w, Theme.S(268), "Автоподбор и отказоустойчивость");
            int ry = Theme.S(44);
            _tgAutoStartConnect = AddToggleRow(cAuto, ry, w, "Автоматически подключаться при запуске Zapret UI"); ry += Theme.S(34);
            _tgFailover = AddToggleRow(cAuto, ry, w, "Автопереключение на другой профиль при потере связи"); ry += Theme.S(34);
            _tgEarlyStop = AddToggleRow(cAuto, ry, w, "Досрочная остановка скана при первом рабочем профиле (100% OK)"); ry += Theme.S(34);
            _tgQuickTest = AddToggleRow(cAuto, ry, w, "Быстрая проверка (ключевые цели Discord/YouTube/Cloudflare)"); ry += Theme.S(42);

            AddInlineLabel(cAuto, Theme.S(16), ry + Theme.S(4), "Интервал контроля связи:");
            _cbWatchdog = CreateCombo(cAuto, Theme.S(210), ry, Theme.S(150),
                new string[] { "Отключено", "30 сек", "60 сек", "120 сек", "300 сек" });

            AddInlineLabel(cAuto, Theme.S(390), ry + Theme.S(4), "Тайм-аут проверки:");
            _cbTimeout = CreateCombo(cAuto, Theme.S(540), ry, Theme.S(130),
                new string[] { "2000 мс", "3500 мс", "5000 мс", "7000 мс" });
            y += Theme.S(284);

            // Card 3: Zapret 2.0.0 runtime options
            var cCore = CreateCard(pad, y, w, Theme.S(198), "Параметры Zapret (Game Filter, IPSet, YouTube WS)");
            int cy = Theme.S(46);

            AddInlineLabel(cCore, Theme.S(16), cy + Theme.S(4), "Game Filter:");
            _cbGameFilter = CreateCombo(cCore, Theme.S(165), cy, Theme.S(170),
                new string[] { "disabled — Отключён", "all — TCP и UDP", "tcp — Только TCP", "udp — Только UDP" });
            AddInlineLabel(cCore, Theme.S(355), cy + Theme.S(4), "TCP:");
            _txtGfTcp = CreateTextBox(cCore, Theme.S(392), cy, Theme.S(115), "1024-65535");
            AddInlineLabel(cCore, Theme.S(518), cy + Theme.S(4), "UDP:");
            _txtGfUdp = CreateTextBox(cCore, Theme.S(556), cy, Theme.S(115), "1024-65535");
            cy += Theme.S(44);

            AddInlineLabel(cCore, Theme.S(16), cy + Theme.S(4), "Режим IPSet:");
            _cbIpset = CreateCombo(cCore, Theme.S(165), cy, Theme.S(260),
                new string[] { "none — Выключен (только списки)", "loaded — Загруженный ipset", "any — Все IP (осторожно)" });
            cy += Theme.S(44);

            AddInlineLabel(cCore, Theme.S(16), cy + Theme.S(4), "YouTube WS (v2):");
            _cbYoutubeWs = CreateCombo(cCore, Theme.S(165), cy, Theme.S(260),
                new string[] { "ws-disorder — Рекомендуемый", "ws-disorder2 — Усиленный", "ws-fake — С фейк-пакетом", "disabled — Отключён" });
            y += Theme.S(214);

            // Card 4: Application & Windows
            var cApp = CreateCard(pad, y, w, Theme.S(148), "Приложение и Windows");
            int ay = Theme.S(44);
            _tgTray = AddToggleRow(cApp, ay, w, "Сворачивать в системный трей при закрытии окна"); ay += Theme.S(34);
            _tgStartMin = AddToggleRow(cApp, ay, w, "Запускать свёрнутым в трей"); ay += Theme.S(34);
            _tgAutostartWin = AddToggleRow(cApp, ay, w, "Запускать Zapret UI вместе с Windows (текущий пользователь)");
            y += Theme.S(164);

            // Save button bar
            var btnSave = ModernButton.Success("Сохранить и применить", UiIcon.Check);
            btnSave.SetBounds(pad, y, Theme.S(220), Theme.S(38));
            btnSave.Click += OnSaveClick;
            Controls.Add(btnSave);

            _lblSaveInfo = new Label();
            _lblSaveInfo.Font = Theme.FontSmallBold;
            _lblSaveInfo.ForeColor = Theme.EmeraldBright;
            _lblSaveInfo.AutoSize = true;
            _lblSaveInfo.Location = new Point(pad + Theme.S(236), y + Theme.S(11));
            Controls.Add(_lblSaveInfo);

            // Spacer for bottom scroll margin
            var spacer = new Label();
            spacer.Location = new Point(0, y + Theme.S(60));
            spacer.Size = new Size(10, 10);
            Controls.Add(spacer);

            LoadValues();
        }

        private RoundedCard CreateCard(int x, int y, int w, int h, string heading)
        {
            var card = new RoundedCard();
            card.SetBounds(x, y, w, h);
            card.CornerRadius = 12;
            var lbl = new Label();
            lbl.Text = heading;
            lbl.Font = Theme.FontHeading;
            lbl.ForeColor = Theme.TextPrimary;
            lbl.BackColor = Color.Transparent;
            lbl.AutoSize = true;
            lbl.Location = new Point(Theme.S(16), Theme.S(13));
            card.Controls.Add(lbl);
            Controls.Add(card);
            return card;
        }

        private ToggleSwitch AddToggleRow(Control parent, int y, int w, string text)
        {
            var lbl = new Label();
            lbl.Text = text;
            lbl.Font = Theme.FontBody;
            lbl.ForeColor = Theme.TextSecondary;
            lbl.BackColor = Color.Transparent;
            lbl.AutoSize = true;
            lbl.Location = new Point(Theme.S(16), y + Theme.S(3));
            parent.Controls.Add(lbl);

            var tg = new ToggleSwitch();
            tg.Location = new Point(w - tg.Width - Theme.S(18), y);
            lbl.Cursor = Cursors.Hand;
            lbl.Click += delegate { tg.Checked = !tg.Checked; };
            parent.Controls.Add(tg);
            return tg;
        }

        private void AddInlineLabel(Control parent, int x, int y, string text)
        {
            var lbl = new Label();
            lbl.Text = text;
            lbl.Font = Theme.FontSmallBold;
            lbl.ForeColor = Theme.TextSecondary;
            lbl.BackColor = Color.Transparent;
            lbl.AutoSize = true;
            lbl.Location = new Point(x, y);
            parent.Controls.Add(lbl);
        }

        private TextBox CreateTextBox(Control parent, int x, int y, int w, string text)
        {
            var tb = new TextBox();
            tb.Text = text ?? string.Empty;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = Theme.BgInput;
            tb.ForeColor = Theme.TextPrimary;
            tb.Font = Theme.FontBody;
            tb.SetBounds(x, y, w, Theme.S(26));
            parent.Controls.Add(tb);
            return tb;
        }

        private DarkSelectBox CreateCombo(Control parent, int x, int y, int w, string[] items)
        {
            var cb = new DarkSelectBox();
            cb.BackColor = Theme.BgCard;
            cb.Font = Theme.FontSmall;
            cb.Items = items;
            cb.SetBounds(x, y, w, Theme.S(28));
            parent.Controls.Add(cb);
            return cb;
        }

        public void LoadValues()
        {
            _loading = true;
            _txtPath.Text = _settings.ZapretPath ?? string.Empty;
            _tgAutoStartConnect.Checked = _settings.AutoConnectOnStart;
            _tgFailover.Checked = _settings.AutoFailoverOnDrop;
            _tgEarlyStop.Checked = _settings.EarlyStopAutoScan;
            _tgQuickTest.Checked = _settings.QuickTestMode;
            _tgTray.Checked = _settings.MinimizeToTray;
            _tgStartMin.Checked = _settings.StartMinimized;
            _tgAutostartWin.Checked = WindowsInterop.IsAutostartEnabled();

            int wd = _settings.WatchdogIntervalSec;
            if (wd <= 0) _cbWatchdog.SelectedIndex = 0;
            else if (wd <= 30) _cbWatchdog.SelectedIndex = 1;
            else if (wd <= 60) _cbWatchdog.SelectedIndex = 2;
            else if (wd <= 120) _cbWatchdog.SelectedIndex = 3;
            else _cbWatchdog.SelectedIndex = 4;

            int to = _settings.ProbeTimeoutMs;
            if (to <= 2200) _cbTimeout.SelectedIndex = 0;
            else if (to <= 3800) _cbTimeout.SelectedIndex = 1;
            else if (to <= 5500) _cbTimeout.SelectedIndex = 2;
            else _cbTimeout.SelectedIndex = 3;

            ZapretRuntimeOptions opts = _selector.RuntimeOptions ?? new ZapretRuntimeOptions();
            _cbGameFilter.SelectedIndex = opts.GameFilterMode == "all" ? 1 : (opts.GameFilterMode == "tcp" ? 2 : (opts.GameFilterMode == "udp" ? 3 : 0));
            _txtGfTcp.Text = opts.GameFilterTcpRange;
            _txtGfUdp.Text = opts.GameFilterUdpRange;
            _cbIpset.SelectedIndex = opts.IpsetMode == "loaded" ? 1 : (opts.IpsetMode == "any" ? 2 : 0);
            _cbYoutubeWs.SelectedIndex = opts.YoutubeWsMode == "ws-disorder2" ? 1 : (opts.YoutubeWsMode == "ws-fake" ? 2 : (opts.YoutubeWsMode == "disabled" ? 3 : 0));
            _loading = false;
        }

        private void OnBrowseFolder(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку Zapret (содержащую bin\\winws2.exe и файлы стратегий *.bat)";
                if (!string.IsNullOrEmpty(_settings.ZapretPath) && Directory.Exists(_settings.ZapretPath))
                {
                    dlg.SelectedPath = _settings.ZapretPath;
                }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                if (!ZapretEngine.IsValidZapretFolder(dlg.SelectedPath))
                {
                    MessageBox.Show(this,
                        "В выбранной папке не найден исполняемый файл bin\\winws2.exe (или winws.exe) и файлы стратегий *.bat.",
                        "Zapret UI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _settings.ZapretPath = dlg.SelectedPath;
                _settings.Save();
                _txtPath.Text = dlg.SelectedPath;
                _selector.ReloadWorkspace();
                LoadValues();
                Action h = WorkspaceChanged;
                if (h != null) h();
            }
        }

        public void TriggerZipImport(string preselectedZip)
        {
            string zipPath = preselectedZip;
            if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath))
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Title = "Выберите архив zapret-discord-youtube-*.zip";
                    dlg.Filter = "ZIP-архивы (*.zip)|*.zip|Все файлы (*.*)|*.*";
                    string found = ZapretEngine.FindZapretArchiveInDownloads();
                    if (!string.IsNullOrEmpty(found))
                    {
                        dlg.InitialDirectory = Path.GetDirectoryName(found);
                        dlg.FileName = Path.GetFileName(found);
                    }
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    zipPath = dlg.FileName;
                }
            }

            string targetDir = Path.Combine(AppSettings.DataDir, "zapret");
            string resultFolder, err;
            if (!ZapretEngine.ImportFromZip(zipPath, targetDir, _log, out resultFolder, out err))
            {
                MessageBox.Show(this, err, "Zapret UI", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _settings.ZapretPath = resultFolder;
            _settings.Save();
            _txtPath.Text = resultFolder;
            _selector.ReloadWorkspace();
            LoadValues();
            _lblSaveInfo.ForeColor = Theme.EmeraldBright;
            _lblSaveInfo.Text = "Импортировано успешно (" + _selector.Profiles.Count + " профилей)";
            Action h = WorkspaceChanged;
            if (h != null) h();
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_settings.ZapretPath) && Directory.Exists(_settings.ZapretPath))
            {
                try { System.Diagnostics.Process.Start("explorer.exe", _settings.ZapretPath); }
                catch { }
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (_loading) return;

            _settings.AutoConnectOnStart = _tgAutoStartConnect.Checked;
            _settings.AutoFailoverOnDrop = _tgFailover.Checked;
            _settings.EarlyStopAutoScan = _tgEarlyStop.Checked;
            _settings.QuickTestMode = _tgQuickTest.Checked;
            _settings.MinimizeToTray = _tgTray.Checked;
            _settings.StartMinimized = _tgStartMin.Checked;

            int[] wdValues = new int[] { 0, 30, 60, 120, 300 };
            _settings.WatchdogIntervalSec = wdValues[Math.Max(0, _cbWatchdog.SelectedIndex)];

            int[] toValues = new int[] { 2000, 3500, 5000, 7000 };
            _settings.ProbeTimeoutMs = toValues[Math.Max(0, _cbTimeout.SelectedIndex)];

            _settings.Save();
            WindowsInterop.SetAutostart(_tgAutostartWin.Checked, _tgStartMin.Checked);
            _selector.UpdateWatchdog();

            if (ZapretEngine.IsValidZapretFolder(_settings.ZapretPath))
            {
                string[] gfModes = new string[] { "disabled", "all", "tcp", "udp" };
                string[] ipModes = new string[] { "none", "loaded", "any" };
                string[] ytModes = new string[] { "ws-disorder", "ws-disorder2", "ws-fake", "disabled" };

                var opts = new ZapretRuntimeOptions();
                opts.GameFilterMode = gfModes[Math.Max(0, _cbGameFilter.SelectedIndex)];
                opts.GameFilterTcpRange = StrategyParser.ValidatePortRange(_txtGfTcp.Text, "1024-65535");
                opts.GameFilterUdpRange = StrategyParser.ValidatePortRange(_txtGfUdp.Text, "1024-65535");
                opts.IpsetMode = ipModes[Math.Max(0, _cbIpset.SelectedIndex)];
                opts.YoutubeWsMode = ytModes[Math.Max(0, _cbYoutubeWs.SelectedIndex)];

                string err;
                if (ZapretEngine.SaveRuntimeOptions(_settings.ZapretPath, opts, out err))
                {
                    _selector.RuntimeOptions = opts;
                    _lblSaveInfo.ForeColor = Theme.EmeraldBright;
                    _lblSaveInfo.Text = _engine.IsRunning
                        ? "Сохранено. Переподключите профиль для применения."
                        : "Настройки сохранены";
                    _log.Ok("Настройки сохранены.");
                }
                else
                {
                    _lblSaveInfo.ForeColor = Theme.Amber;
                    _lblSaveInfo.Text = err;
                    _log.Warn(err);
                }
            }
            else
            {
                _lblSaveInfo.ForeColor = Theme.EmeraldBright;
                _lblSaveInfo.Text = "Настройки приложения сохранены";
            }
        }
    }
}
