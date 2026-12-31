using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ZapretUI.Core;

namespace ZapretUI.UI.Views
{
    public sealed class HomeView : UserControl
    {
        private readonly AppSettings _settings;
        private readonly ZapretEngine _engine;
        private readonly AutoSelector _selector;

        private RoundedCard _bannerCard;
        private Label _bannerText;
        private ModernButton _bannerBtn;

        private RoundedCard _heroCard;
        private PowerRingButton _powerBtn;
        private Label _lblStateTitle;
        private Label _lblStateSub;
        private Label _lblActiveProfile;
        private Label _lblModeBadge;
        private DarkSelectBox _profileCombo;
        private ModernButton _btnAutoSelect;
        private ModernButton _btnTestNow;
        private FlatProgressBar _scanBar;
        private Label _scanLabel;
        private ToggleSwitch _autoModeToggle;
        private Label _lblAutoToggle;

        private ServiceTile _tileDiscord;
        private ServiceTile _tileYouTube;
        private ServiceTile _tileGoogle;
        private ServiceTile _tileCloudflare;

        private RoundedCard _statsCard;
        private Label _lblStatPing;
        private Label _lblStatScore;
        private Label _lblStatUptime;
        private Label _lblStatEngine;

        private bool _suppressCombo;
        private bool _suppressToggle;
        private bool _showBanner;
        private bool _lastBannerState;

        public event Action NavigateToSettings;
        public event Action NavigateToProfiles;
        public event Action RequestElevate;
        public event Action RequestImportZip;
        public event Action RequestAnimationTick;

        public HomeView(AppSettings settings, ZapretEngine engine, AutoSelector selector)
        {
            _settings = settings;
            _engine = engine;
            _selector = selector;

            BackColor = Theme.BgCanvas;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            // Header
            var lblTitle = new Label();
            lblTitle.Text = "Главная";
            lblTitle.Font = Theme.FontTitle;
            lblTitle.ForeColor = Theme.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(Theme.S(24), Theme.S(18));
            Controls.Add(lblTitle);

            var lblSub = new Label();
            lblSub.Text = "Управление подключением, автоподбор рабочих профилей и контроль доступности";
            lblSub.Font = Theme.FontSmall;
            lblSub.ForeColor = Theme.TextSecondary;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(Theme.S(26), Theme.S(50));
            Controls.Add(lblSub);

            // Context banner (shown when no Zapret folder or no Admin rights)
            _bannerCard = new RoundedCard();
            _bannerCard.FillColor = Theme.AmberSoft;
            _bannerCard.BorderColor = Color.FromArgb(146, 98, 22);
            _bannerCard.CornerRadius = 10;
            _bannerCard.Visible = false;

            _bannerText = new Label();
            _bannerText.Font = Theme.FontBody;
            _bannerText.ForeColor = Color.FromArgb(254, 240, 199);
            _bannerText.BackColor = Color.Transparent;
            _bannerText.AutoEllipsis = true;
            _bannerCard.Controls.Add(_bannerText);

            _bannerBtn = ModernButton.Secondary("Действие", UiIcon.Shield);
            _bannerBtn.FillColor = Color.FromArgb(66, 48, 18);
            _bannerBtn.HoverColor = Color.FromArgb(88, 64, 24);
            _bannerBtn.BorderColor = Theme.Amber;
            _bannerBtn.TextColor = Color.FromArgb(254, 240, 199);
            _bannerBtn.Click += OnBannerClick;
            _bannerCard.Controls.Add(_bannerBtn);
            Controls.Add(_bannerCard);

            // Hero card
            _heroCard = new RoundedCard();
            _heroCard.CornerRadius = 14;
            Controls.Add(_heroCard);

            _powerBtn = new PowerRingButton();
            _powerBtn.Click += OnPowerClick;
            _powerBtn.InteractionAnimationNeeded += delegate
            {
                Action h = RequestAnimationTick;
                if (h != null) h();
            };
            _heroCard.Controls.Add(_powerBtn);

            _lblModeBadge = new Label();
            _lblModeBadge.Font = Theme.FontBadge;
            _lblModeBadge.ForeColor = Color.FromArgb(147, 197, 253);
            _lblModeBadge.BackColor = Theme.AccentSoft;
            _lblModeBadge.TextAlign = ContentAlignment.MiddleCenter;
            _lblModeBadge.Text = "АВТОВЫБОР";
            _heroCard.Controls.Add(_lblModeBadge);

            _lblStateTitle = new Label();
            _lblStateTitle.Text = "Отключено";
            _lblStateTitle.Font = Theme.FontHeroState;
            _lblStateTitle.ForeColor = Theme.TextPrimary;
            _lblStateTitle.BackColor = Color.Transparent;
            _lblStateTitle.AutoEllipsis = true;
            _heroCard.Controls.Add(_lblStateTitle);

            _lblStateSub = new Label();
            _lblStateSub.Text = "Нажмите кнопку питания для автоматического подбора и подключения";
            _lblStateSub.Font = Theme.FontBody;
            _lblStateSub.ForeColor = Theme.TextSecondary;
            _lblStateSub.BackColor = Color.Transparent;
            _lblStateSub.AutoEllipsis = true;
            _heroCard.Controls.Add(_lblStateSub);

            _lblActiveProfile = new Label();
            _lblActiveProfile.Text = "Выбранный профиль / сервер:";
            _lblActiveProfile.Font = Theme.FontSmallBold;
            _lblActiveProfile.ForeColor = Theme.TextMuted;
            _lblActiveProfile.BackColor = Color.Transparent;
            _lblActiveProfile.AutoSize = true;
            _heroCard.Controls.Add(_lblActiveProfile);

            _profileCombo = new DarkSelectBox();
            _profileCombo.BackColor = Theme.BgCard;
            _profileCombo.Font = Theme.FontBody;
            _profileCombo.SelectedIndexChanged += OnProfileComboChanged;
            _heroCard.Controls.Add(_profileCombo);

            _btnAutoSelect = ModernButton.Primary("Автоподбор лучшего", UiIcon.Bolt);
            _btnAutoSelect.Click += delegate { _selector.SmartAutoConnect(); };
            _heroCard.Controls.Add(_btnAutoSelect);

            _btnTestNow = ModernButton.Secondary("Проверить связь", UiIcon.Refresh);
            _btnTestNow.Click += delegate { _selector.RunCurrentProbeOnly(); };
            _heroCard.Controls.Add(_btnTestNow);

            _autoModeToggle = new ToggleSwitch();
            _autoModeToggle.Checked = _settings.AutoMode;
            _autoModeToggle.CheckedChanged += OnAutoToggleChanged;
            _heroCard.Controls.Add(_autoModeToggle);

            _lblAutoToggle = new Label();
            _lblAutoToggle.Text = "Автоматический выбор и переключение при сбое";
            _lblAutoToggle.Font = Theme.FontSmall;
            _lblAutoToggle.ForeColor = Theme.TextSecondary;
            _lblAutoToggle.BackColor = Color.Transparent;
            _lblAutoToggle.AutoSize = true;
            _lblAutoToggle.Cursor = Cursors.Hand;
            _lblAutoToggle.Click += delegate { _autoModeToggle.Checked = !_autoModeToggle.Checked; };
            _heroCard.Controls.Add(_lblAutoToggle);

            _scanBar = new FlatProgressBar();
            _scanBar.Visible = false;
            _heroCard.Controls.Add(_scanBar);

            _scanLabel = new Label();
            _scanLabel.Font = Theme.FontSmall;
            _scanLabel.ForeColor = Theme.Amber;
            _scanLabel.BackColor = Color.Transparent;
            _scanLabel.Visible = false;
            _scanLabel.AutoEllipsis = true;
            _heroCard.Controls.Add(_scanLabel);

            // Service Tiles section header
            var lblTiles = new Label();
            lblTiles.Name = "lblTiles";
            lblTiles.Text = "Доступность сервисов";
            lblTiles.Font = Theme.FontHeading;
            lblTiles.ForeColor = Theme.TextPrimary;
            lblTiles.AutoSize = true;
            Controls.Add(lblTiles);

            var lblOpenProfiles = new LinkLabel();
            lblOpenProfiles.Name = "lnkAllProfiles";
            lblOpenProfiles.Text = "Все профили и рейтинги →";
            lblOpenProfiles.Font = Theme.FontSmallBold;
            lblOpenProfiles.LinkColor = Theme.Accent;
            lblOpenProfiles.ActiveLinkColor = Color.FromArgb(147, 197, 253);
            lblOpenProfiles.LinkBehavior = LinkBehavior.HoverUnderline;
            lblOpenProfiles.AutoSize = true;
            lblOpenProfiles.Click += delegate
            {
                Action h = NavigateToProfiles;
                if (h != null) h();
            };
            Controls.Add(lblOpenProfiles);

            _tileDiscord = new ServiceTile("Discord");
            _tileYouTube = new ServiceTile("YouTube");
            _tileGoogle = new ServiceTile("Google");
            _tileCloudflare = new ServiceTile("Cloudflare");
            Controls.Add(_tileDiscord);
            Controls.Add(_tileYouTube);
            Controls.Add(_tileGoogle);
            Controls.Add(_tileCloudflare);

            // Stats bar
            _statsCard = new RoundedCard();
            _statsCard.CornerRadius = 12;
            Controls.Add(_statsCard);

            _lblStatPing = AddStatColumn("СРЕДНЯЯ ЗАДЕРЖКА", "— мс");
            _lblStatScore = AddStatColumn("ОЦЕНКА ПРОФИЛЯ", "— %");
            _lblStatUptime = AddStatColumn("ВРЕМЯ РАБОТЫ", "00:00:00");
            _lblStatEngine = AddStatColumn("ЯДРО ZAPRET", "Остановлено");

            LayoutView();
        }

        private Label AddStatColumn(string caption, string initial)
        {
            var cap = new Label();
            cap.Tag = "cap";
            cap.Text = caption;
            cap.Font = Theme.FontBadge;
            cap.ForeColor = Theme.TextMuted;
            cap.BackColor = Color.Transparent;
            cap.AutoSize = false;
            _statsCard.Controls.Add(cap);

            var val = new Label();
            val.Tag = "val";
            val.Text = initial;
            val.Font = Theme.FontMetric;
            val.ForeColor = Theme.TextPrimary;
            val.BackColor = Color.Transparent;
            val.AutoSize = false;
            val.AutoEllipsis = true;
            _statsCard.Controls.Add(val);
            return val;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutView();
        }

        private void LayoutView()
        {
            if (_heroCard == null) return;
            int pad = Theme.S(24);
            int w = Math.Max(Theme.S(520), ClientSize.Width - pad * 2);
            int y = Theme.S(80);

            if (_showBanner)
            {
                _bannerCard.Visible = true;
                _bannerCard.SetBounds(pad, y, w, Theme.S(46));
                int bw = Theme.S(200);
                _bannerBtn.SetBounds(w - bw - Theme.S(10), Theme.S(8), bw, Theme.S(30));
                _bannerText.SetBounds(Theme.S(14), Theme.S(12), w - bw - Theme.S(34), Theme.S(22));
                y += Theme.S(58);
            }
            else
            {
                _bannerCard.Visible = false;
            }

            // Hero Card
            int heroH = Theme.S(242);
            _heroCard.SetBounds(pad, y, w, heroH);

            int pSize = Theme.S(154);
            _powerBtn.SetBounds(Theme.S(24), (heroH - pSize) / 2, pSize, pSize);

            int rx = Theme.S(202);
            int rw = w - rx - Theme.S(26);

            _lblModeBadge.SetBounds(rx, Theme.S(22), Theme.S(104), Theme.S(20));
            _lblStateTitle.SetBounds(rx + Theme.S(114), Theme.S(16), Math.Max(Theme.S(120), rw - Theme.S(114)), Theme.S(32));
            _lblStateSub.SetBounds(rx, Theme.S(52), rw, Theme.S(22));

            _lblActiveProfile.Location = new Point(rx, Theme.S(86));
            _profileCombo.SetBounds(rx, Theme.S(106), Math.Min(rw, Theme.S(440)), Theme.S(28));

            int btnW1 = Theme.S(192);
            int btnW2 = Theme.S(152);
            _btnAutoSelect.SetBounds(rx, Theme.S(148), btnW1, Theme.S(36));
            _btnTestNow.SetBounds(rx + btnW1 + Theme.S(10), Theme.S(148), btnW2, Theme.S(36));

            _autoModeToggle.Location = new Point(rx, Theme.S(198));
            _lblAutoToggle.Location = new Point(rx + _autoModeToggle.Width + Theme.S(10), Theme.S(201));

            _scanBar.SetBounds(rx, Theme.S(222), rw, Theme.S(5));
            _scanLabel.SetBounds(rx, Theme.S(200), rw, Theme.S(18));

            y += heroH + Theme.S(20);

            // Section header
            Control lblTiles = Controls["lblTiles"];
            if (lblTiles != null) lblTiles.Location = new Point(pad, y);
            Control lnk = Controls["lnkAllProfiles"];
            if (lnk != null) lnk.Location = new Point(pad + w - lnk.Width, y + Theme.S(3));
            y += Theme.S(30);

            // 4 Service tiles
            int gap = Theme.S(12);
            int tileW = (w - gap * 3) / 4;
            int tileH = Theme.S(68);
            _tileDiscord.SetBounds(pad, y, tileW, tileH);
            _tileYouTube.SetBounds(pad + (tileW + gap), y, tileW, tileH);
            _tileGoogle.SetBounds(pad + (tileW + gap) * 2, y, tileW, tileH);
            _tileCloudflare.SetBounds(pad + (tileW + gap) * 3, y, w - (tileW + gap) * 3, tileH);
            y += tileH + Theme.S(18);

            // Bottom stats bar
            int statsH = Theme.S(86);
            _statsCard.SetBounds(pad, y, w, statsH);
            int colW = w / 4;
            int colIdx = 0;
            for (int i = 0; i < _statsCard.Controls.Count; i += 2)
            {
                int cx = colIdx * colW + Theme.S(18);
                _statsCard.Controls[i].SetBounds(cx, Theme.S(18), colW - Theme.S(24), Theme.S(16));
                _statsCard.Controls[i + 1].SetBounds(cx, Theme.S(38), colW - Theme.S(24), Theme.S(32));
                colIdx++;
            }
        }

        private string _bannerAction = string.Empty;

        private void OnBannerClick(object sender, EventArgs e)
        {
            if (_bannerAction == "import")
            {
                Action h = RequestImportZip;
                if (h != null) h();
            }
            else if (_bannerAction == "settings")
            {
                Action h = NavigateToSettings;
                if (h != null) h();
            }
            else if (_bannerAction == "elevate")
            {
                Action h = RequestElevate;
                if (h != null) h();
            }
        }

        private void OnPowerClick(object sender, EventArgs e)
        {
            if (_selector.IsBusy)
            {
                _selector.CancelActiveTask();
                return;
            }
            if (_engine.IsRunning)
            {
                _selector.Disconnect();
            }
            else if (_settings.AutoMode)
            {
                _selector.SmartAutoConnect();
            }
            else
            {
                ZapretProfile sel = GetSelectedComboProfile();
                if (sel != null) _selector.ConnectManual(sel);
                else _selector.SmartAutoConnect();
            }
        }

        private void OnProfileComboChanged(object sender, EventArgs e)
        {
            if (_suppressCombo) return;
            ZapretProfile p = GetSelectedComboProfile();
            if (p == null) return;

            _settings.LastProfile = p.FileName;
            _settings.AutoMode = false;
            _settings.Save();
            _suppressToggle = true;
            _autoModeToggle.Checked = false;
            _suppressToggle = false;

            if (_engine.IsRunning || WindowsInterop.IsAdministrator())
            {
                _selector.ConnectManual(p);
            }
            else
            {
                RefreshState();
            }
        }

        private void OnAutoToggleChanged(object sender, EventArgs e)
        {
            if (_suppressToggle) return;
            _settings.AutoMode = _autoModeToggle.Checked;
            _settings.Save();
            RefreshState();
        }

        private ZapretProfile GetSelectedComboProfile()
        {
            int idx = _profileCombo.SelectedIndex;
            if (idx < 0 || idx >= _selector.Profiles.Count) return null;
            return _selector.Profiles[idx];
        }

        public void RefreshProfilesList()
        {
            _suppressCombo = true;
            var names = new string[_selector.Profiles.Count];
            int selectIdx = -1;
            string currentFile = _engine.ActiveProfile != null
                ? _engine.ActiveProfile.FileName
                : _settings.LastProfile;

            for (int i = 0; i < _selector.Profiles.Count; i++)
            {
                ZapretProfile p = _selector.Profiles[i];
                string extra = p.Score >= 0 ? string.Format("  [{0}%]", p.Score) : "";
                names[i] = (p.IsFavorite ? "★ " : "") + p.DisplayName + extra;
                if (!string.IsNullOrEmpty(currentFile) &&
                    string.Equals(p.FileName, currentFile, StringComparison.OrdinalIgnoreCase))
                {
                    selectIdx = i;
                }
            }
            if (selectIdx < 0 && names.Length > 0) selectIdx = 0;
            _profileCombo.SetSelectionSilent(names, selectIdx);
            _suppressCombo = false;
        }

        public void RefreshState()
        {
            // Banner state (use explicit _showBanner flag because Control.Visible is false before parent shows!)
            bool hasZapret = ZapretEngine.IsValidZapretFolder(_settings.ZapretPath);
            bool isAdmin = WindowsInterop.IsAdministrator();
            if (!hasZapret)
            {
                string foundZip = ZapretEngine.FindZapretArchiveInDownloads();
                _showBanner = true;
                if (!string.IsNullOrEmpty(foundZip))
                {
                    _bannerText.Text = "Найден архив: " + System.IO.Path.GetFileName(foundZip);
                    _bannerBtn.Text = "Импортировать Zapret";
                    _bannerBtn.Icon = UiIcon.Archive;
                    _bannerAction = "import";
                }
                else
                {
                    _bannerText.Text = "Каталог Zapret не настроен. Выберите папку или импортируйте zip-архив.";
                    _bannerBtn.Text = "Открыть настройки";
                    _bannerBtn.Icon = UiIcon.Folder;
                    _bannerAction = "settings";
                }
            }
            else if (!isAdmin)
            {
                _showBanner = true;
                _bannerText.Text = "Режим просмотра (без прав администратора). Для запуска winws2/WinDivert требуется повышение прав.";
                _bannerBtn.Text = "От администратора";
                _bannerBtn.Icon = UiIcon.Shield;
                _bannerAction = "elevate";
            }
            else
            {
                _showBanner = false;
            }

            // Hero status
            ConnectionPhase ph = _selector.Phase;
            bool running = _engine.IsRunning;

            Color ringColor;
            Color glowColor;
            string subCaption;

            switch (ph)
            {
                case ConnectionPhase.Connected:
                    ringColor = Theme.EmeraldBright;
                    glowColor = Theme.Emerald;
                    subCaption = "Подключено";
                    _lblStateTitle.Text = "Защита активна";
                    _lblStateTitle.ForeColor = Theme.EmeraldBright;
                    break;
                case ConnectionPhase.Connecting:
                case ConnectionPhase.Scanning:
                    ringColor = Theme.Amber;
                    glowColor = Theme.Amber;
                    subCaption = "Отмена";
                    _lblStateTitle.Text = ph == ConnectionPhase.Scanning ? "Автоподбор..." : "Подключение...";
                    _lblStateTitle.ForeColor = Theme.Amber;
                    break;
                case ConnectionPhase.Warning:
                    ringColor = Theme.Amber;
                    glowColor = Theme.Amber;
                    subCaption = running ? "Нестабильно" : "Подключить";
                    _lblStateTitle.Text = "Внимание";
                    _lblStateTitle.ForeColor = Theme.Amber;
                    break;
                case ConnectionPhase.Error:
                    ringColor = Theme.Crimson;
                    glowColor = Theme.Crimson;
                    subCaption = "Повторить";
                    _lblStateTitle.Text = "Ошибка запуска";
                    _lblStateTitle.ForeColor = Theme.Crimson;
                    break;
                default:
                    ringColor = Theme.TextSecondary;
                    glowColor = Theme.Accent;
                    subCaption = "Подключить";
                    _lblStateTitle.Text = "Отключено";
                    _lblStateTitle.ForeColor = Theme.TextPrimary;
                    break;
            }
            _powerBtn.SetVisualState(ringColor, glowColor, subCaption, _selector.IsBusy);

            _lblStateSub.Text = (ph == ConnectionPhase.Disconnected && _selector.StatusMessage == "Отключено")
                ? "Нажмите кнопку питания, чтобы автоматически подобрать рабочий профиль"
                : _selector.StatusMessage;

            if (_settings.AutoMode)
            {
                _lblModeBadge.Text = "АВТОВЫБОР";
                _lblModeBadge.ForeColor = Color.FromArgb(147, 197, 253);
                _lblModeBadge.BackColor = Theme.AccentSoft;
            }
            else
            {
                _lblModeBadge.Text = "РУЧНОЙ";
                _lblModeBadge.ForeColor = Color.FromArgb(253, 224, 71);
                _lblModeBadge.BackColor = Theme.AmberSoft;
            }

            _suppressToggle = true;
            _autoModeToggle.Checked = _settings.AutoMode;
            _suppressToggle = false;

            bool showScan = _selector.IsBusy;
            _scanBar.Visible = showScan;
            _scanLabel.Visible = showScan;
            _lblAutoToggle.Visible = !showScan;
            _autoModeToggle.Visible = !showScan;
            if (showScan)
            {
                _scanBar.BarColor = Theme.Amber;
                _scanBar.Value = _selector.ScanProgressPercent;
                _scanLabel.Text = _selector.ScanProgressText;
            }

            _btnAutoSelect.Enabled = !_selector.IsBusy && hasZapret;
            _btnTestNow.Enabled = !_selector.IsBusy;

            // Keep combo synchronized with active profile
            ZapretProfile active = _engine.ActiveProfile;
            if (active != null)
            {
                _suppressCombo = true;
                for (int i = 0; i < _selector.Profiles.Count; i++)
                {
                    if (string.Equals(_selector.Profiles[i].FileName, active.FileName, StringComparison.OrdinalIgnoreCase))
                    {
                        _profileCombo.SetIndexSilent(i);
                        break;
                    }
                }
                _suppressCombo = false;
            }

            // Stats
            ProbeBatchResult res = _selector.LastProbeResult;
            if (res != null)
            {
                _lblStatPing.Text = res.AvgPingMs >= 0 ? (res.AvgPingMs + " мс") : "— мс";
                _lblStatScore.Text = res.Score + " %";
                _lblStatScore.ForeColor = res.Score >= 75 ? Theme.EmeraldBright : (res.Score >= 35 ? Theme.Amber : Theme.Crimson);
            }
            else if (active != null && active.Score >= 0)
            {
                _lblStatPing.Text = active.AvgPingMs >= 0 ? (active.AvgPingMs + " мс") : "— мс";
                _lblStatScore.Text = active.Score + " %";
                _lblStatScore.ForeColor = active.Score >= 75 ? Theme.EmeraldBright : (active.Score >= 35 ? Theme.Amber : Theme.Crimson);
            }
            else
            {
                _lblStatPing.Text = "— мс";
                _lblStatScore.Text = "— %";
                _lblStatScore.ForeColor = Theme.TextPrimary;
            }

            _lblStatEngine.Font = Theme.FontHeroState;
            _lblStatEngine.Text = active != null
                ? active.EngineExecutable.Replace(".exe", "") + " · " + _engine.ActiveProcessId
                : "Остановлено";
            _lblStatEngine.ForeColor = active != null ? Theme.EmeraldBright : Theme.TextSecondary;

            UpdateUptimeLabel();
            UpdateServiceTiles(res);
            // Only re-layout when banner presence changes (eliminates stutter/flicker on every scan tick)
            if (_showBanner != _lastBannerState)
            {
                _lastBannerState = _showBanner;
                LayoutView();
            }
            if (NeedsAnimation)
            {
                Action h = RequestAnimationTick;
                if (h != null) h();
            }
        }

        public bool NeedsAnimation
        {
            get { return _powerBtn.NeedsAnimation || _scanBar.NeedsAnimation; }
        }

        public void StepAnimation(float dt)
        {
            if (_powerBtn.NeedsAnimation) _powerBtn.StepAnimation(dt);
            if (_scanBar.NeedsAnimation) _scanBar.StepAnimation(dt);
        }

        public void UpdateUptimeLabel()
        {
            if (_engine.IsRunning)
            {
                TimeSpan up = DateTime.UtcNow - _engine.StartedUtc;
                if (up.TotalSeconds < 0) up = TimeSpan.Zero;
                _lblStatUptime.Text = string.Format("{0:00}:{1:00}:{2:00}", (int)up.TotalHours, up.Minutes, up.Seconds);
            }
            else
            {
                _lblStatUptime.Text = "00:00:00";
            }
        }

        private void UpdateServiceTiles(ProbeBatchResult batch)
        {
            ApplyGroupTile(_tileDiscord, "Discord", batch);
            ApplyGroupTile(_tileYouTube, "YouTube", batch);
            ApplyGroupTile(_tileGoogle, "Google", batch);
            ApplyGroupTile(_tileCloudflare, "Cloudflare", batch);
        }

        private void ApplyGroupTile(ServiceTile tile, string group, ProbeBatchResult batch)
        {
            if (batch == null || batch.Items.Count == 0)
            {
                tile.IsOk = false;
                tile.DotColor = Theme.TextMuted;
                tile.StatusText = "Не проверено";
                tile.Invalidate();
                return;
            }

            int total = 0;
            int ok = 0;
            int pingSum = 0;
            int pingCnt = 0;
            for (int i = 0; i < batch.Items.Count; i++)
            {
                ProbeTargetResult r = batch.Items[i];
                if (!string.Equals(r.Target.Group, group, StringComparison.OrdinalIgnoreCase)) continue;
                total++;
                if (r.Success)
                {
                    ok++;
                    if (r.LatencyMs >= 0) { pingSum += r.LatencyMs; pingCnt++; }
                }
            }

            if (total == 0)
            {
                tile.IsOk = false;
                tile.DotColor = Theme.TextMuted;
                tile.StatusText = "Нет цели";
            }
            else if (ok == total)
            {
                tile.IsOk = true;
                tile.DotColor = Theme.EmeraldBright;
                int avg = pingCnt > 0 ? pingSum / pingCnt : 0;
                tile.StatusText = string.Format("Доступен · {0} мс", avg);
            }
            else if (ok > 0)
            {
                tile.IsOk = false;
                tile.DotColor = Theme.Amber;
                tile.StatusText = string.Format("Частично ({0}/{1})", ok, total);
            }
            else
            {
                tile.IsOk = false;
                tile.DotColor = Theme.Crimson;
                tile.StatusText = "Недоступен";
            }
            tile.Invalidate();
        }
    }
}
