using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ZapretUI.Core;

namespace ZapretUI.UI.Views
{
    public sealed class DiagnosticsView : UserControl
    {
        private readonly AppSettings _settings;
        private readonly ZapretEngine _engine;
        private readonly AutoSelector _selector;
        private readonly RingLog _log;

        private FlowLayoutPanel _itemsHost;
        private Label _lblSummary;
        private ModernButton _btnRerun;
        private ModernButton _btnTcpFix;
        private ModernButton _btnCleanWd;
        private ModernButton _btnAdmin;

        public event Action RequestElevate;

        public DiagnosticsView(AppSettings settings, ZapretEngine engine, AutoSelector selector, RingLog log)
        {
            _settings = settings;
            _engine = engine;
            _selector = selector;
            _log = log;

            BackColor = Theme.BgCanvas;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            int pad = Theme.S(24);
            var lblTitle = new Label();
            lblTitle.Text = "Диагностика";
            lblTitle.Font = Theme.FontTitle;
            lblTitle.ForeColor = Theme.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad, Theme.S(18));
            Controls.Add(lblTitle);

            _lblSummary = new Label();
            _lblSummary.Text = "Проверка окружения, драйвера WinDivert, служб Windows и конфликтов";
            _lblSummary.Font = Theme.FontSmall;
            _lblSummary.ForeColor = Theme.TextSecondary;
            _lblSummary.AutoSize = true;
            _lblSummary.Location = new Point(pad + Theme.S(2), Theme.S(50));
            Controls.Add(_lblSummary);

            _btnRerun = ModernButton.Primary("Повторить проверку", UiIcon.Refresh);
            _btnRerun.SetBounds(pad, Theme.S(82), Theme.S(185), Theme.S(34));
            _btnRerun.Click += delegate { RunChecks(); };
            Controls.Add(_btnRerun);

            _btnTcpFix = ModernButton.Secondary("Включить TCP Timestamps", UiIcon.Bolt);
            _btnTcpFix.SetBounds(pad + Theme.S(195), Theme.S(82), Theme.S(215), Theme.S(34));
            _btnTcpFix.Click += OnEnableTcpTimestamps;
            Controls.Add(_btnTcpFix);

            _btnCleanWd = ModernButton.Secondary("Очистить WinDivert", UiIcon.Trash);
            _btnCleanWd.SetBounds(pad + Theme.S(420), Theme.S(82), Theme.S(172), Theme.S(34));
            _btnCleanWd.Click += OnCleanWinDivert;
            Controls.Add(_btnCleanWd);

            _btnAdmin = ModernButton.Secondary("От администратора", UiIcon.Shield);
            _btnAdmin.SetBounds(pad + Theme.S(602), Theme.S(82), Theme.S(170), Theme.S(34));
            _btnAdmin.Click += delegate
            {
                Action h = RequestElevate;
                if (h != null) h();
            };
            Controls.Add(_btnAdmin);

            _itemsHost = new FlowLayoutPanel();
            _itemsHost.FlowDirection = FlowDirection.TopDown;
            _itemsHost.WrapContents = false;
            _itemsHost.AutoScroll = true;
            _itemsHost.BackColor = Theme.BgCanvas;
            _itemsHost.HandleCreated += delegate { WindowsInterop.ApplyDarkScrollbar(_itemsHost.Handle); };
            Controls.Add(_itemsHost);

            LayoutView();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutView();
        }

        private void LayoutView()
        {
            if (_itemsHost == null) return;
            int pad = Theme.S(24);
            int w = Math.Max(Theme.S(460), ClientSize.Width - pad * 2);
            int y = Theme.S(130);
            _itemsHost.SetBounds(pad, y, w, Math.Max(Theme.S(120), ClientSize.Height - y - Theme.S(18)));
            _btnAdmin.Visible = !WindowsInterop.IsAdministrator();

            int cardW = w - Theme.S(22);
            for (int i = 0; i < _itemsHost.Controls.Count; i++)
            {
                Control c = _itemsHost.Controls[i];
                c.Width = cardW;
                if (c.Controls.Count >= 2)
                {
                    c.Controls[1].Width = cardW - Theme.S(60);
                }
            }
        }

        public void RunChecks()
        {
            _itemsHost.SuspendLayout();
            while (_itemsHost.Controls.Count > 0)
            {
                Control old = _itemsHost.Controls[0];
                _itemsHost.Controls.RemoveAt(0);
                old.Dispose();
            }

            List<DiagItem> items = Diagnostics.RunAll(_settings.ZapretPath, _engine.IsRunning);
            int okCnt = 0, warnCnt = 0, errCnt = 0;
            int cardW = Math.Max(Theme.S(440), _itemsHost.ClientSize.Width - Theme.S(22));

            for (int i = 0; i < items.Count; i++)
            {
                DiagItem item = items[i];
                if (item.Severity == DiagSeverity.Ok) okCnt++;
                else if (item.Severity == DiagSeverity.Warn) warnCnt++;
                else errCnt++;

                var card = new DiagRowCard(item);
                int measuredH = card.MeasureNeededHeight(cardW);
                card.Size = new Size(cardW, measuredH);
                card.Margin = new Padding(0, 0, 0, Theme.S(8));
                _itemsHost.Controls.Add(card);
            }

            _lblSummary.Text = string.Format("Итог проверки: {0} в норме · {1} {2} · {3} {4}",
                okCnt,
                warnCnt, Pluralize(warnCnt, "предупреждение", "предупреждения", "предупреждений"),
                errCnt, Pluralize(errCnt, "ошибка", "ошибки", "ошибок"));
            _itemsHost.ResumeLayout();
            _btnAdmin.Visible = !WindowsInterop.IsAdministrator();
        }

        private void OnEnableTcpTimestamps(object sender, EventArgs e)
        {
            string msg;
            if (!Diagnostics.EnableTcpTimestamps(out msg))
            {
                MessageBox.Show(this, msg, "Zapret UI", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _log.Info("TCP Timestamps: " + msg);
            RunChecks();
        }

        private void OnCleanWinDivert(object sender, EventArgs e)
        {
            string msg;
            if (!Diagnostics.CleanupWinDivert(out msg))
            {
                MessageBox.Show(this, msg, "Zapret UI", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _log.Info(msg);
            RunChecks();
        }

        private sealed class DiagRowCard : Panel
        {
            private readonly DiagItem _item;

            public DiagRowCard(DiagItem item)
            {
                _item = item;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = Theme.BgCanvas;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Theme.SetupGraphics(e.Graphics);
                e.Graphics.Clear(Theme.BgCanvas);

                var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                Color badgeColor = _item.Severity == DiagSeverity.Ok ? Theme.EmeraldBright :
                                   (_item.Severity == DiagSeverity.Warn ? Theme.Amber : Theme.Crimson);
                Color border = _item.Severity == DiagSeverity.Error ? Color.FromArgb(140, 46, 52) : Theme.Border;
                UiIcon icon = _item.Severity == DiagSeverity.Ok ? UiIcon.Check :
                              (_item.Severity == DiagSeverity.Warn ? UiIcon.Warn : UiIcon.Error);

                Theme.FillRoundRect(e.Graphics, Theme.BgCard, rect, Theme.S(10));
                Theme.DrawRoundRect(e.Graphics, border, 1f, rect, Theme.S(10));

                var icRect = new RectangleF(Theme.S(15), Theme.S(19), Theme.S(20), Theme.S(20));
                Theme.DrawIcon(e.Graphics, icon, icRect, badgeColor, 1.8f);

                float tx = Theme.S(48);
                float tw = Width - tx - Theme.S(16);
                using (var tb = new SolidBrush(Theme.TextPrimary))
                using (var db = new SolidBrush(Theme.TextSecondary))
                {
                    var sfWrap = new StringFormat();
                    sfWrap.Trimming = StringTrimming.EllipsisWord;
                    e.Graphics.DrawString(_item.Title, Theme.FontBodyBold, tb, new RectangleF(tx, Theme.S(10), tw, Theme.S(20)), sfWrap);
                    e.Graphics.DrawString(_item.Detail, Theme.FontSmall, db, new RectangleF(tx, Theme.S(31), tw, Height - Theme.S(38)), sfWrap);
                }
            }

            public int MeasureNeededHeight(int cardWidth)
            {
                int textW = Math.Max(Theme.S(200), cardWidth - Theme.S(64));
                Size sz = TextRenderer.MeasureText(_item.Detail, Theme.FontSmall,
                    new Size(textW, 400), TextFormatFlags.WordBreak);
                return Math.Max(Theme.S(60), sz.Height + Theme.S(43));
            }
        }

        private static string Pluralize(int n, string one, string few, string many)
        {
            int mod100 = Math.Abs(n) % 100;
            int mod10 = mod100 % 10;
            if (mod100 >= 11 && mod100 <= 19) return many;
            if (mod10 == 1) return one;
            if (mod10 >= 2 && mod10 <= 4) return few;
            return many;
        }
    }
}
