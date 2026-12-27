using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZapretUI.Core;

namespace ZapretUI.UI.Views
{
    public sealed class ProfilesView : UserControl
    {
        private readonly AppSettings _settings;
        private readonly ZapretEngine _engine;
        private readonly AutoSelector _selector;

        private TextBox _searchBox;
        private FilterChip _chipAll;
        private FilterChip _chipWorking;
        private FilterChip _chipFav;
        private ModernButton _btnScanAll;
        private ModernButton _btnAutoPick;
        private VirtualProfileList _list;
        private RoundedCard _detailCard;
        private Label _detailTitle;
        private TextBox _detailArgs;

        private string _filterMode = "all"; // all, working, fav
        private ZapretProfile _selectedProfile;

        public ProfilesView(AppSettings settings, ZapretEngine engine, AutoSelector selector)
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
            var lblTitle = new Label();
            lblTitle.Text = "Профили и серверы";
            lblTitle.Font = Theme.FontTitle;
            lblTitle.ForeColor = Theme.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(Theme.S(24), Theme.S(18));
            Controls.Add(lblTitle);

            var lblSub = new Label();
            lblSub.Text = "Ручной выбор стратегии, рейтинг и избранное";
            lblSub.Font = Theme.FontSmall;
            lblSub.ForeColor = Theme.TextSecondary;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(Theme.S(26), Theme.S(50));
            Controls.Add(lblSub);

            _btnScanAll = ModernButton.Secondary("Тестировать все", UiIcon.Refresh);
            _btnScanAll.Click += delegate { _selector.RunFullScan(false); };
            Controls.Add(_btnScanAll);

            _btnAutoPick = ModernButton.Primary("Подобрать и подключить", UiIcon.Bolt);
            _btnAutoPick.Click += delegate { _selector.RunFullScan(true); };
            Controls.Add(_btnAutoPick);

            // Search wrapper
            var searchWrap = new RoundedCard();
            searchWrap.Name = "searchWrap";
            searchWrap.FillColor = Theme.BgInput;
            searchWrap.BorderColor = Theme.BorderStrong;
            searchWrap.CornerRadius = 8;
            Controls.Add(searchWrap);

            _searchBox = new TextBox();
            _searchBox.BorderStyle = BorderStyle.None;
            _searchBox.BackColor = Theme.BgInput;
            _searchBox.ForeColor = Theme.TextPrimary;
            _searchBox.Font = Theme.FontBody;
            _searchBox.HandleCreated += delegate { WindowsInterop.SetCueBanner(_searchBox.Handle, "Поиск профиля..."); };
            _searchBox.TextChanged += delegate { ApplyFilter(); };
            searchWrap.Controls.Add(_searchBox);

            _chipAll = new FilterChip("Все");
            _chipAll.Active = true;
            _chipAll.Click += delegate { SetFilter("all"); };
            Controls.Add(_chipAll);

            _chipWorking = new FilterChip("Рабочие");
            _chipWorking.Click += delegate { SetFilter("working"); };
            Controls.Add(_chipWorking);

            _chipFav = new FilterChip("Избранное");
            _chipFav.Click += delegate { SetFilter("fav"); };
            Controls.Add(_chipFav);

            // Custom virtualized zero-lag list
            _list = new VirtualProfileList();
            _list.ProfileSelected += OnProfileSelected;
            _list.ProfileConnectRequested += delegate(ZapretProfile p) { _selector.ConnectManual(p); };
            _list.ProfileFavoriteToggled += OnFavoriteToggled;
            Controls.Add(_list);

            // Compact bottom details strip showing parsed args
            _detailCard = new RoundedCard();
            _detailCard.CornerRadius = 10;
            Controls.Add(_detailCard);

            _detailTitle = new Label();
            _detailTitle.Font = Theme.FontSmallBold;
            _detailTitle.ForeColor = Theme.TextSecondary;
            _detailTitle.BackColor = Color.Transparent;
            _detailTitle.Text = "Выберите профиль для просмотра параметров запуска";
            _detailTitle.AutoEllipsis = true;
            _detailCard.Controls.Add(_detailTitle);

            _detailArgs = new TextBox();
            _detailArgs.ReadOnly = true;
            _detailArgs.Multiline = true;
            _detailArgs.BorderStyle = BorderStyle.None;
            _detailArgs.BackColor = Theme.BgCard;
            _detailArgs.ForeColor = Theme.TextMuted;
            _detailArgs.Font = Theme.FontMono;
            _detailArgs.ScrollBars = ScrollBars.Vertical;
            _detailArgs.HandleCreated += delegate { WindowsInterop.ApplyDarkScrollbar(_detailArgs.Handle); };
            _detailCard.Controls.Add(_detailArgs);

            LayoutView();
        }

        private void SetFilter(string mode)
        {
            _filterMode = mode;
            _chipAll.Active = mode == "all";
            _chipWorking.Active = mode == "working";
            _chipFav.Active = mode == "fav";
            _chipAll.Invalidate();
            _chipWorking.Invalidate();
            _chipFav.Invalidate();
            ApplyFilter();
        }

        private void OnProfileSelected(ZapretProfile p)
        {
            _selectedProfile = p;
            if (p != null)
            {
                _detailTitle.Text = string.Format("Параметры: {0}  ({1} → {2})", p.DisplayName, p.FileName, p.EngineExecutable);
                _detailArgs.Text = StrategyParser.BuildExpandedArguments(p, _settings.ZapretPath, _selector.RuntimeOptions);
            }
            else
            {
                _detailTitle.Text = "Выберите профиль для просмотра параметров запуска";
                _detailArgs.Text = string.Empty;
            }
        }

        private void OnFavoriteToggled(ZapretProfile p)
        {
            p.IsFavorite = !p.IsFavorite;
            CachedProfileStat st = _settings.GetOrCreateStat(p.FileName);
            st.IsFavorite = p.IsFavorite;
            _settings.SaveCache();
            ApplyFilter();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutView();
        }

        private void LayoutView()
        {
            if (_list == null) return;
            int pad = Theme.S(24);
            int w = Math.Max(Theme.S(520), ClientSize.Width - pad * 2);

            int btnAutoW = Theme.S(210);
            int btnScanW = Theme.S(155);
            _btnAutoPick.SetBounds(pad + w - btnAutoW, Theme.S(20), btnAutoW, Theme.S(34));
            _btnScanAll.SetBounds(pad + w - btnAutoW - btnScanW - Theme.S(10), Theme.S(20), btnScanW, Theme.S(34));

            int toolY = Theme.S(82);
            Control sw = Controls["searchWrap"];
            int searchW = Math.Max(Theme.S(180), Math.Min(Theme.S(280), w - Theme.S(290)));
            if (sw != null)
            {
                sw.SetBounds(pad, toolY, searchW, Theme.S(32));
                _searchBox.SetBounds(Theme.S(12), Theme.S(7), searchW - Theme.S(24), Theme.S(18));
            }

            int cx = pad + searchW + Theme.S(12);
            _chipAll.SetBounds(cx, toolY + Theme.S(2), Theme.S(64), Theme.S(28));
            _chipWorking.SetBounds(cx + Theme.S(72), toolY + Theme.S(2), Theme.S(88), Theme.S(28));
            _chipFav.SetBounds(cx + Theme.S(168), toolY + Theme.S(2), Theme.S(96), Theme.S(28));

            int detailH = Theme.S(90);
            int listY = toolY + Theme.S(44);
            int listH = Math.Max(Theme.S(160), ClientSize.Height - listY - detailH - Theme.S(28));

            _list.SetBounds(pad, listY, w, listH);

            int detailY = listY + listH + Theme.S(12);
            _detailCard.SetBounds(pad, detailY, w, detailH);
            _detailTitle.SetBounds(Theme.S(14), Theme.S(9), w - Theme.S(28), Theme.S(18));
            _detailArgs.SetBounds(Theme.S(14), Theme.S(30), w - Theme.S(28), detailH - Theme.S(38));
        }

        public void RefreshData()
        {
            _btnScanAll.Enabled = !_selector.IsBusy && _selector.Profiles.Count > 0;
            _btnAutoPick.Enabled = !_selector.IsBusy && _selector.Profiles.Count > 0;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string query = (_searchBox.Text ?? string.Empty).Trim().ToLowerInvariant();
            var filtered = new List<ZapretProfile>(_selector.Profiles.Count);
            for (int i = 0; i < _selector.Profiles.Count; i++)
            {
                ZapretProfile p = _selector.Profiles[i];
                if (_filterMode == "working" && p.Score < 70) continue;
                if (_filterMode == "fav" && !p.IsFavorite) continue;
                if (query.Length > 0)
                {
                    string hay = (p.DisplayName + " " + p.FileName + " " + p.Category).ToLowerInvariant();
                    if (!hay.Contains(query)) continue;
                }
                filtered.Add(p);
            }

            _list.SetItems(filtered, _engine.ActiveProfile, _selectedProfile);
        }
    }

    public sealed class VirtualProfileList : UserControl
    {
        private List<ZapretProfile> _items = new List<ZapretProfile>();
        private ZapretProfile _active;
        private ZapretProfile _selected;
        private int _hoverIdx = -1;
        private int _hoverPart; // 0=row, 1=star, 2=connectBtn
        private int _scrollOffset;
        private int _rowH;

        public event Action<ZapretProfile> ProfileSelected;
        public event Action<ZapretProfile> ProfileConnectRequested;
        public event Action<ZapretProfile> ProfileFavoriteToggled;

        public VirtualProfileList()
        {
            _rowH = Theme.S(58);
            BackColor = Theme.BgCard;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetItems(List<ZapretProfile> items, ZapretProfile active, ZapretProfile selected)
        {
            _items = items ?? new List<ZapretProfile>();
            _active = active;
            _selected = selected;
            ClampScroll();
            Invalidate();
        }

        private int MaxScroll()
        {
            int content = _items.Count * _rowH + Theme.S(8);
            return Math.Max(0, content - ClientSize.Height);
        }

        private void ClampScroll()
        {
            int max = MaxScroll();
            if (_scrollOffset < 0) _scrollOffset = 0;
            if (_scrollOffset > max) _scrollOffset = max;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            _scrollOffset -= Math.Sign(e.Delta) * _rowH;
            ClampScroll();
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIdx = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = (e.Y + _scrollOffset - Theme.S(4)) / _rowH;
            int part = 0;
            if (idx >= 0 && idx < _items.Count)
            {
                RectangleF starRect = GetStarRect(idx);
                RectangleF btnRect = GetActionBtnRect(idx);
                if (starRect.Contains(e.X, e.Y)) part = 1;
                else if (btnRect.Contains(e.X, e.Y)) part = 2;
                Cursor = part > 0 ? Cursors.Hand : Cursors.Default;
            }
            else
            {
                idx = -1;
                Cursor = Cursors.Default;
            }

            if (idx != _hoverIdx || part != _hoverPart)
            {
                _hoverIdx = idx;
                _hoverPart = part;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int idx = (e.Y + _scrollOffset - Theme.S(4)) / _rowH;
            if (idx < 0 || idx >= _items.Count) return;

            ZapretProfile p = _items[idx];
            if (GetStarRect(idx).Contains(e.X, e.Y))
            {
                Action<ZapretProfile> h = ProfileFavoriteToggled;
                if (h != null) h(p);
                return;
            }
            if (GetActionBtnRect(idx).Contains(e.X, e.Y))
            {
                Action<ZapretProfile> h = ProfileConnectRequested;
                if (h != null) h(p);
                return;
            }

            _selected = p;
            Action<ZapretProfile> sel = ProfileSelected;
            if (sel != null) sel(p);
            Invalidate();
        }

        private RectangleF GetStarRect(int idx)
        {
            int y = Theme.S(4) + idx * _rowH - _scrollOffset;
            return new RectangleF(Theme.S(12), y + (_rowH - Theme.S(26)) * 0.5f, Theme.S(26), Theme.S(26));
        }

        private RectangleF GetActionBtnRect(int idx)
        {
            int y = Theme.S(4) + idx * _rowH - _scrollOffset;
            int bw = Theme.S(108);
            int bh = Theme.S(30);
            int scrollReserve = MaxScroll() > 0 ? Theme.S(14) : Theme.S(6);
            return new RectangleF(ClientSize.Width - bw - Theme.S(12) - scrollReserve, y + (_rowH - bh) * 0.5f, bw, bh);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            Graphics g = e.Graphics;
            g.Clear(Theme.BgCanvas);

            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRoundRect(g, Theme.BgCard, outer, Theme.S(12));

            if (_items.Count == 0)
            {
                using (var b = new SolidBrush(Theme.TextMuted))
                {
                    var sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("Профили не найдены. Укажите каталог Zapret в «Настройках» или измените фильтр.", Theme.FontBody, b, outer, sf);
                }
                Theme.DrawRoundRect(g, Theme.Border, 1f, outer, Theme.S(12));
                return;
            }

            using (GraphicsPath clipPath = Theme.CreateRoundRect(outer, Theme.S(12)))
            {
                g.SetClip(clipPath);
                int first = Math.Max(0, (_scrollOffset - Theme.S(4)) / _rowH);
                int last = Math.Min(_items.Count - 1, (_scrollOffset + Height) / _rowH + 1);

                for (int i = first; i <= last; i++)
                {
                    DrawRow(g, i, _items[i]);
                }

                // Slim custom scrollbar
                int maxScroll = MaxScroll();
                if (maxScroll > 0)
                {
                    float trackH = Height - Theme.S(16);
                    float thumbH = Math.Max(Theme.S(30), trackH * ((float)Height / (Height + maxScroll)));
                    float thumbY = Theme.S(8) + (trackH - thumbH) * ((float)_scrollOffset / maxScroll);
                    Theme.FillRoundRect(g, Color.FromArgb(62, 74, 96),
                        new RectangleF(Width - Theme.S(9), thumbY, Theme.S(4), thumbH), 2f);
                }
                g.ResetClip();
            }

            Theme.DrawRoundRect(g, Theme.Border, 1f, outer, Theme.S(12));
        }

        private void DrawRow(Graphics g, int idx, ZapretProfile p)
        {
            int y = Theme.S(4) + idx * _rowH - _scrollOffset;
            bool isActive = _active != null && string.Equals(_active.FileName, p.FileName, StringComparison.OrdinalIgnoreCase);
            bool isSel = _selected != null && string.Equals(_selected.FileName, p.FileName, StringComparison.OrdinalIgnoreCase);
            bool isHover = idx == _hoverIdx;

            int scrollReserve = MaxScroll() > 0 ? Theme.S(14) : Theme.S(6);
            var rowRect = new RectangleF(Theme.S(6), y + Theme.S(2), Width - Theme.S(12) - scrollReserve, _rowH - Theme.S(4));

            if (isActive)
            {
                Theme.FillRoundRect(g, Theme.EmeraldSoft, rowRect, Theme.S(8));
                Theme.DrawRoundRect(g, Color.FromArgb(30, 128, 92), 1f, rowRect, Theme.S(8));
            }
            else if (isSel)
            {
                Theme.FillRoundRect(g, Theme.BgNavActive, rowRect, Theme.S(8));
                Theme.DrawRoundRect(g, Theme.Accent, 1f, rowRect, Theme.S(8));
            }
            else if (isHover)
            {
                Theme.FillRoundRect(g, Theme.BgCardHover, rowRect, Theme.S(8));
            }

            // Star
            RectangleF starRect = GetStarRect(idx);
            var iconRect = new RectangleF(starRect.X + Theme.S(5), starRect.Y + Theme.S(5), Theme.S(16), Theme.S(16));
            Theme.DrawIcon(g, p.IsFavorite ? UiIcon.StarFilled : UiIcon.Star, iconRect,
                p.IsFavorite ? Theme.Amber : Theme.TextMuted, 1.4f);

            // Title & subtitle
            RectangleF btnRect = GetActionBtnRect(idx);
            float scoreAreaW = Theme.S(175);
            float textX = starRect.Right + Theme.S(8);
            float textMaxW = Math.Max(Theme.S(100), btnRect.Left - scoreAreaW - textX - Theme.S(12));

            using (var tb = new SolidBrush(Theme.TextPrimary))
            using (var sb = new SolidBrush(Theme.TextMuted))
            {
                var sf = new StringFormat();
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(p.DisplayName, Theme.FontBodyBold, tb, new RectangleF(textX, y + Theme.S(10), textMaxW, Theme.S(20)), sf);
                g.DrawString(p.FileName + " · " + p.Category, Theme.FontSmall, sb, new RectangleF(textX, y + Theme.S(31), textMaxW, Theme.S(18)), sf);
            }

            // Score / ping column
            float sx = btnRect.Left - scoreAreaW - Theme.S(6);
            string scoreText = p.State == ProfileTestState.Testing ? "Проверка..." :
                               (p.Score >= 0 ? string.Format("{0}% · {1} мс", p.Score, p.AvgPingMs >= 0 ? p.AvgPingMs.ToString() : "—") : "Не проверен");
            Color scColor = p.State == ProfileTestState.Testing ? Theme.Amber :
                            (p.Score >= 75 ? Theme.EmeraldBright : (p.Score >= 35 ? Theme.Amber : (p.Score >= 0 ? Theme.Crimson : Theme.TextMuted)));

            using (var scb = new SolidBrush(scColor))
            {
                g.DrawString(scoreText, Theme.FontSmallBold, scb, sx, y + Theme.S(12));
            }

            // Mini score bar
            var barBg = new RectangleF(sx, y + Theme.S(34), Theme.S(130), Theme.S(5));
            Theme.FillRoundRect(g, Color.FromArgb(30, 38, 52), barBg, 2.5f);
            if (p.Score > 0)
            {
                float fw = Math.Max(Theme.S(6), barBg.Width * (p.Score / 100f));
                Theme.FillRoundRect(g, scColor, new RectangleF(barBg.X, barBg.Y, fw, barBg.Height), 2.5f);
            }

            // Connect button
            bool hoverBtn = isHover && _hoverPart == 2;
            Color bf = isActive ? Theme.Emerald : (hoverBtn ? Theme.AccentHover : Theme.BgCardAlt);
            Color bb = isActive ? Theme.EmeraldBright : (hoverBtn ? Theme.Accent : Theme.BorderStrong);
            Color bt = isActive ? Color.White : Theme.TextPrimary;
            Theme.FillRoundRect(g, bf, btnRect, Theme.S(7));
            Theme.DrawRoundRect(g, bb, 1f, btnRect, Theme.S(7));
            using (var btb = new SolidBrush(bt))
            {
                var sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(isActive ? "Активен" : "Выбрать", Theme.FontSmallBold, btb, btnRect, sf);
            }
        }
    }
}
