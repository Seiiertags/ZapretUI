using System;
using System.Drawing;
using System.Windows.Forms;
using ZapretUI.Core;

namespace ZapretUI.UI.Views
{
    public sealed class LogsView : UserControl
    {
        private readonly RingLog _log;
        private TextBox _txtLog;
        private FilterChip _chipAll;
        private FilterChip _chipOk;
        private FilterChip _chipWarn;
        private FilterChip _chipErr;
        private LogLevel? _filter;

        public LogsView(RingLog log)
        {
            _log = log;
            BackColor = Theme.BgCanvas;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            int pad = Theme.S(24);
            var lblTitle = new Label();
            lblTitle.Text = "Журнал событий";
            lblTitle.Font = Theme.FontTitle;
            lblTitle.ForeColor = Theme.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad, Theme.S(18));
            Controls.Add(lblTitle);

            var lblSub = new Label();
            lblSub.Text = "Ограниченный кольцевой буфер (до 500 записей) — нулевой рост памяти при долгой работе";
            lblSub.Font = Theme.FontSmall;
            lblSub.ForeColor = Theme.TextSecondary;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(pad + Theme.S(2), Theme.S(50));
            Controls.Add(lblSub);

            _chipAll = new FilterChip("Все"); _chipAll.Active = true;
            _chipAll.Click += delegate { SetFilter(null); };
            Controls.Add(_chipAll);

            _chipOk = new FilterChip("Успех");
            _chipOk.Click += delegate { SetFilter(LogLevel.Ok); };
            Controls.Add(_chipOk);

            _chipWarn = new FilterChip("Внимание");
            _chipWarn.Click += delegate { SetFilter(LogLevel.Warn); };
            Controls.Add(_chipWarn);

            _chipErr = new FilterChip("Ошибки");
            _chipErr.Click += delegate { SetFilter(LogLevel.Error); };
            Controls.Add(_chipErr);

            var btnCopy = ModernButton.Secondary("Копировать", UiIcon.Copy);
            btnCopy.Name = "btnCopy";
            btnCopy.Click += delegate
            {
                try { if (_txtLog.Text.Length > 0) Clipboard.SetText(_txtLog.Text); }
                catch { }
            };
            Controls.Add(btnCopy);

            var btnClear = ModernButton.Secondary("Очистить", UiIcon.Trash);
            btnClear.Name = "btnClear";
            btnClear.Click += delegate { _log.Clear(); RefreshLog(); };
            Controls.Add(btnClear);

            var card = new RoundedCard();
            card.Name = "logCard";
            card.FillColor = Theme.BgInput;
            card.CornerRadius = 12;
            Controls.Add(card);

            _txtLog = new TextBox();
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.BorderStyle = BorderStyle.None;
            _txtLog.BackColor = Theme.BgInput;
            _txtLog.ForeColor = Color.FromArgb(203, 213, 225);
            _txtLog.Font = Theme.FontMono;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.WordWrap = false;
            _txtLog.HandleCreated += delegate { WindowsInterop.ApplyDarkScrollbar(_txtLog.Handle); };
            card.Controls.Add(_txtLog);

            LayoutView();
        }

        private void SetFilter(LogLevel? lvl)
        {
            _filter = lvl;
            _chipAll.Active = !lvl.HasValue;
            _chipOk.Active = lvl == LogLevel.Ok;
            _chipWarn.Active = lvl == LogLevel.Warn;
            _chipErr.Active = lvl == LogLevel.Error;
            _chipAll.Invalidate(); _chipOk.Invalidate(); _chipWarn.Invalidate(); _chipErr.Invalidate();
            RefreshLog();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutView();
        }

        private void LayoutView()
        {
            if (_txtLog == null) return;
            int pad = Theme.S(24);
            int w = Math.Max(Theme.S(460), ClientSize.Width - pad * 2);
            int barY = Theme.S(82);

            _chipAll.SetBounds(pad, barY, Theme.S(60), Theme.S(28));
            _chipOk.SetBounds(pad + Theme.S(68), barY, Theme.S(76), Theme.S(28));
            _chipWarn.SetBounds(pad + Theme.S(152), barY, Theme.S(94), Theme.S(28));
            _chipErr.SetBounds(pad + Theme.S(254), barY, Theme.S(82), Theme.S(28));

            Control btnClear = Controls["btnClear"];
            Control btnCopy = Controls["btnCopy"];
            if (btnClear != null) btnClear.SetBounds(pad + w - Theme.S(112), barY - Theme.S(2), Theme.S(112), Theme.S(32));
            if (btnCopy != null) btnCopy.SetBounds(pad + w - Theme.S(242), barY - Theme.S(2), Theme.S(120), Theme.S(32));

            Control card = Controls["logCard"];
            int top = barY + Theme.S(42);
            int h = Math.Max(Theme.S(160), ClientSize.Height - top - Theme.S(22));
            if (card != null)
            {
                card.SetBounds(pad, top, w, h);
                _txtLog.SetBounds(Theme.S(14), Theme.S(12), w - Theme.S(28), h - Theme.S(24));
            }
        }

        public void RefreshLog()
        {
            string text = _log.FormatAll(_filter);
            if (text.Length == 0) text = "Записей пока нет.";
            _txtLog.Text = text;
            _txtLog.SelectionStart = _txtLog.Text.Length;
            _txtLog.ScrollToCaret();
        }
    }
}
