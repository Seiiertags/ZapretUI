using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZapretUI.UI
{
    public class RoundedCard : Panel
    {
        public Color FillColor;
        public Color BorderColor;
        public int CornerRadius;

        public RoundedCard()
        {
            FillColor = Theme.BgCard;
            BorderColor = Theme.Border;
            CornerRadius = 12;
            BackColor = Theme.BgCanvas;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.BgCanvas);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float r = Theme.S(CornerRadius);
            Theme.FillRoundRect(e.Graphics, FillColor, rect, r);
            Theme.DrawRoundRect(e.Graphics, BorderColor, 1f, rect, r);
        }
    }

    public class ModernButton : Control
    {
        public Color FillColor;
        public Color HoverColor;
        public Color BorderColor;
        public Color TextColor;
        public UiIcon? Icon;
        public int CornerRadius;
        private bool _hover;
        private bool _press;

        public ModernButton()
        {
            FillColor = Theme.BgCardAlt;
            HoverColor = Theme.BgCardHover;
            BorderColor = Theme.BorderStrong;
            TextColor = Theme.TextPrimary;
            CornerRadius = 8;
            Cursor = Cursors.Hand;
            Font = Theme.FontBodyBold;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public static ModernButton Primary(string text, UiIcon? icon)
        {
            var b = new ModernButton();
            b.Text = text;
            b.Icon = icon;
            b.FillColor = Theme.Accent;
            b.HoverColor = Theme.AccentHover;
            b.BorderColor = Color.FromArgb(80, 148, 255);
            b.TextColor = Color.White;
            return b;
        }

        public static ModernButton Success(string text, UiIcon? icon)
        {
            var b = new ModernButton();
            b.Text = text;
            b.Icon = icon;
            b.FillColor = Theme.Emerald;
            b.HoverColor = Color.FromArgb(14, 159, 110);
            b.BorderColor = Theme.EmeraldBright;
            b.TextColor = Color.White;
            return b;
        }

        public static ModernButton Danger(string text, UiIcon? icon)
        {
            var b = new ModernButton();
            b.Text = text;
            b.Icon = icon;
            b.FillColor = Theme.CrimsonSoft;
            b.HoverColor = Color.FromArgb(72, 26, 32);
            b.BorderColor = Color.FromArgb(160, 52, 58);
            b.TextColor = Color.FromArgb(255, 160, 160);
            return b;
        }

        public static ModernButton Secondary(string text, UiIcon? icon)
        {
            var b = new ModernButton();
            b.Text = text;
            b.Icon = icon;
            b.FillColor = Theme.BgCardAlt;
            b.HoverColor = Theme.BgCardHover;
            b.BorderColor = Theme.BorderStrong;
            b.TextColor = Theme.TextPrimary;
            return b;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float r = Theme.S(CornerRadius);

            Color fill = !Enabled ? Theme.BgCard : (_press ? ControlPaint.Dark(HoverColor, 0.08f) : (_hover ? HoverColor : FillColor));
            Color border = !Enabled ? Theme.Border : (_hover ? ControlPaint.Light(BorderColor, 0.1f) : BorderColor);
            Color fg = !Enabled ? Theme.TextMuted : TextColor;

            Theme.FillRoundRect(e.Graphics, fill, rect, r);
            Theme.DrawRoundRect(e.Graphics, border, 1f, rect, r);

            int iconSize = Theme.S(15);
            int gap = Theme.S(7);
            SizeF textSize = e.Graphics.MeasureString(Text, Font);
            float totalW = textSize.Width + (Icon.HasValue ? iconSize + gap : 0);
            float startX = (Width - totalW) * 0.5f;

            if (Icon.HasValue)
            {
                var iconRect = new RectangleF(startX, (Height - iconSize) * 0.5f, iconSize, iconSize);
                Theme.DrawIcon(e.Graphics, Icon.Value, iconRect, fg, Math.Max(1.4f, 1.6f * Theme.DpiScale));
                startX += iconSize + gap;
            }

            using (var b = new SolidBrush(fg))
            {
                var sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = StringAlignment.Near;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                e.Graphics.DrawString(Text, Font, b, new RectangleF(startX, 0, Width - startX, Height), sf);
            }
        }
    }

    public class NavButton : Control
    {
        public UiIcon Icon;
        public bool Active;
        private bool _hover;

        public NavButton(string text, UiIcon icon)
        {
            Text = text;
            Icon = icon;
            Cursor = Cursors.Hand;
            Font = Theme.FontBodyBold;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgSidebar;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            e.Graphics.Clear(Theme.BgSidebar);

            var rect = new RectangleF(Theme.S(8), Theme.S(2), Width - Theme.S(16), Height - Theme.S(4));
            if (Active)
            {
                Theme.FillRoundRect(e.Graphics, Theme.BgNavActive, rect, Theme.S(8));
                Theme.DrawRoundRect(e.Graphics, Color.FromArgb(46, 68, 102), 1f, rect, Theme.S(8));
                Theme.FillRoundRect(e.Graphics, Theme.Accent,
                    new RectangleF(rect.X, rect.Y + Theme.S(9), Theme.S(3), rect.Height - Theme.S(18)), 2f);
            }
            else if (_hover)
            {
                Theme.FillRoundRect(e.Graphics, Color.FromArgb(22, 28, 39), rect, Theme.S(8));
            }

            Color fg = Active ? Theme.TextPrimary : (_hover ? Theme.TextPrimary : Theme.TextSecondary);
            Color ic = Active ? Theme.Accent : fg;

            int iconSize = Theme.S(16);
            var iconRect = new RectangleF(rect.X + Theme.S(12), (Height - iconSize) * 0.5f, iconSize, iconSize);
            Theme.DrawIcon(e.Graphics, Icon, iconRect, ic, Math.Max(1.4f, 1.6f * Theme.DpiScale));

            using (var b = new SolidBrush(fg))
            {
                var sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                e.Graphics.DrawString(Text, Font, b,
                    new RectangleF(iconRect.Right + Theme.S(11), 0, Width - iconRect.Right - Theme.S(16), Height), sf);
            }
        }
    }

    public class ToggleSwitch : Control
    {
        private bool _checked;
        private bool _hover;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    EventHandler h = CheckedChanged;
                    if (h != null) h(this, EventArgs.Empty);
                }
            }
        }

        public ToggleSwitch()
        {
            Cursor = Cursors.Hand;
            Size = new Size(Theme.S(42), Theme.S(23));
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            if (Enabled) Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            var track = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            float r = track.Height * 0.5f;

            Color bg = _checked ? (_hover ? Theme.EmeraldBright : Theme.Emerald)
                                : (_hover ? Color.FromArgb(49, 60, 78) : Color.FromArgb(37, 45, 60));
            Theme.FillRoundRect(e.Graphics, bg, track, r);
            Theme.DrawRoundRect(e.Graphics, _checked ? Theme.EmeraldBright : Theme.BorderStrong, 1f, track, r);

            float pad = Theme.S(3);
            float d = track.Height - pad * 2f;
            float knobX = _checked ? (track.Right - pad - d) : (track.X + pad);
            using (var kb = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(kb, knobX, track.Y + pad, d, d);
            }
        }
    }

    public class PowerRingButton : Control
    {
        public Color RingColor;
        public Color GlowColor;
        public string SubCaption;
        public bool IsSpinning;
        private float _angle;
        private bool _hover;
        private bool _press;

        public PowerRingButton()
        {
            RingColor = Theme.TextMuted;
            GlowColor = Theme.BorderStrong;
            SubCaption = "Подключить";
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void StepSpinner()
        {
            _angle = (_angle + 18f) % 360f;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            float size = Math.Min(Width, Height) - Theme.S(6);
            float x = (Width - size) * 0.5f;
            float y = (Height - size) * 0.5f;

            // Soft outer halo rings
            using (var p1 = new SolidBrush(Color.FromArgb(_hover ? 40 : 22, GlowColor)))
            {
                e.Graphics.FillEllipse(p1, x, y, size, size);
            }

            float innerPad = Theme.S(11);
            var ringRect = new RectangleF(x + innerPad, y + innerPad, size - innerPad * 2, size - innerPad * 2);

            Color coreFill = _press ? Theme.BgInput : (_hover ? Theme.BgCardHover : Theme.BgCardAlt);
            using (var cb = new SolidBrush(coreFill))
            {
                e.Graphics.FillEllipse(cb, ringRect);
            }

            using (var borderPen = new Pen(Color.FromArgb(90, RingColor), Theme.S(2)))
            {
                e.Graphics.DrawEllipse(borderPen, ringRect);
            }

            if (IsSpinning)
            {
                using (var arcPen = new Pen(RingColor, Math.Max(3f, Theme.S(3))))
                {
                    arcPen.StartCap = LineCap.Round;
                    arcPen.EndCap = LineCap.Round;
                    e.Graphics.DrawArc(arcPen, ringRect, _angle, 95f);
                }
            }
            else if (_hover)
            {
                using (var glowPen = new Pen(RingColor, Math.Max(2f, Theme.S(2))))
                {
                    e.Graphics.DrawEllipse(glowPen, ringRect);
                }
            }

            float iconSize = Theme.S(34);
            var iconRect = new RectangleF((Width - iconSize) * 0.5f, (Height - iconSize) * 0.5f - Theme.S(8), iconSize, iconSize);
            Theme.DrawIcon(e.Graphics, UiIcon.Power, iconRect, RingColor, Math.Max(2.6f, 2.8f * Theme.DpiScale));

            using (var b = new SolidBrush(Theme.TextPrimary))
            {
                var sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Near;
                e.Graphics.DrawString(SubCaption, Theme.FontSmallBold, b,
                    new RectangleF(0, iconRect.Bottom + Theme.S(4), Width, Theme.S(22)), sf);
            }
        }
    }

    public class ServiceTile : Control
    {
        public string ServiceName;
        public string StatusText;
        public Color DotColor;
        public bool IsOk;

        public ServiceTile(string name)
        {
            ServiceName = name;
            StatusText = "Не проверено";
            DotColor = Theme.TextMuted;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgCanvas;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.BgCanvas);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRoundRect(e.Graphics, Theme.BgCard, rect, Theme.S(10));
            Theme.DrawRoundRect(e.Graphics, IsOk ? Color.FromArgb(26, 78, 60) : Theme.Border, 1f, rect, Theme.S(10));

            float dot = Theme.S(9);
            using (var halo = new SolidBrush(Color.FromArgb(45, DotColor)))
            {
                e.Graphics.FillEllipse(halo, Theme.S(12), Theme.S(14), dot + Theme.S(6), dot + Theme.S(6));
            }
            using (var db = new SolidBrush(DotColor))
            {
                e.Graphics.FillEllipse(db, Theme.S(15), Theme.S(17), dot, dot);
            }

            using (var tb = new SolidBrush(Theme.TextPrimary))
            using (var sb = new SolidBrush(Theme.TextSecondary))
            {
                e.Graphics.DrawString(ServiceName, Theme.FontBodyBold, tb, Theme.S(34), Theme.S(11));
                e.Graphics.DrawString(StatusText, Theme.FontSmall, sb, Theme.S(15), Theme.S(36));
            }
        }
    }

    public class FlatProgressBar : Control
    {
        private int _value;
        public Color BarColor;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(0, Math.Min(100, value));
                if (_value != v) { _value = v; Invalidate(); }
            }
        }

        public FlatProgressBar()
        {
            BarColor = Theme.Accent;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);
            float r = Height * 0.5f;
            Theme.FillRoundRect(e.Graphics, Color.FromArgb(30, 37, 50), new RectangleF(0, 0, Width, Height), r);
            if (_value > 0)
            {
                float w = Math.Max(Height, Width * (_value / 100f));
                Theme.FillRoundRect(e.Graphics, BarColor, new RectangleF(0, 0, w, Height), r);
            }
        }
    }

    public class FilterChip : Control
    {
        public bool Active;
        private bool _hover;

        public FilterChip(string text)
        {
            Text = text;
            Cursor = Cursors.Hand;
            Font = Theme.FontSmallBold;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = Active ? Theme.AccentSoft : (_hover ? Theme.BgCardHover : Theme.BgCard);
            Color border = Active ? Theme.Accent : Theme.Border;
            Color fg = Active ? Color.FromArgb(147, 197, 253) : Theme.TextSecondary;
            Theme.FillRoundRect(e.Graphics, fill, rect, rect.Height * 0.5f);
            Theme.DrawRoundRect(e.Graphics, border, 1f, rect, rect.Height * 0.5f);
            using (var b = new SolidBrush(fg))
            {
                var sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                e.Graphics.DrawString(Text, Font, b, rect, sf);
            }
        }
    }

    public class DarkSelectBox : Control
    {
        private string[] _items = new string[0];
        private int _selectedIndex = -1;
        private bool _hover;
        private ContextMenuStrip _menu;

        public event EventHandler SelectedIndexChanged;

        public DarkSelectBox()
        {
            Cursor = Cursors.Hand;
            Font = Theme.FontBody;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgCard;
        }

        public string[] Items
        {
            get { return _items; }
            set
            {
                _items = value ?? new string[0];
                if (_selectedIndex >= _items.Length) _selectedIndex = _items.Length > 0 ? 0 : -1;
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = value;
                if (_items.Length == 0) clamped = -1;
                else if (clamped < -1) clamped = -1;
                else if (clamped >= _items.Length) clamped = _items.Length - 1;
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    Invalidate();
                    EventHandler h = SelectedIndexChanged;
                    if (h != null) h(this, EventArgs.Empty);
                }
            }
        }

        public void SetSelectionSilent(string[] items, int index)
        {
            _items = items ?? new string[0];
            if (_items.Length == 0) _selectedIndex = -1;
            else _selectedIndex = Math.Max(0, Math.Min(_items.Length - 1, index));
            Invalidate();
        }

        public void SetIndexSilent(int index)
        {
            if (_items.Length == 0) _selectedIndex = -1;
            else _selectedIndex = Math.Max(0, Math.Min(_items.Length - 1, index));
            Invalidate();
        }

        public string SelectedText
        {
            get
            {
                return (_selectedIndex >= 0 && _selectedIndex < _items.Length) ? _items[_selectedIndex] : string.Empty;
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled || _items.Length == 0) return;

            if (_menu != null) { _menu.Dispose(); _menu = null; }
            _menu = new ContextMenuStrip();
            _menu.Renderer = new DarkMenuRenderer();
            _menu.BackColor = Theme.BgCardAlt;
            _menu.ForeColor = Theme.TextPrimary;
            _menu.ShowImageMargin = false;
            _menu.Font = Font;
            _menu.AutoSize = true;
            _menu.MaximumSize = new Size(Math.Max(Width, Theme.S(260)), Theme.S(340));

            for (int i = 0; i < _items.Length; i++)
            {
                int idx = i;
                var mi = new ToolStripMenuItem(_items[i]);
                mi.ForeColor = (i == _selectedIndex) ? Theme.EmeraldBright : Theme.TextPrimary;
                mi.BackColor = (i == _selectedIndex) ? Theme.BgNavActive : Theme.BgCardAlt;
                mi.Padding = new Padding(Theme.S(8), Theme.S(3), Theme.S(12), Theme.S(3));
                mi.Click += delegate { SelectedIndex = idx; };
                _menu.Items.Add(mi);
            }

            _menu.MinimumSize = new Size(Width, 0);
            _menu.Show(this, new Point(0, Height + Theme.S(2)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.SetupGraphics(e.Graphics);
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float r = Theme.S(7);
            Color fill = !Enabled ? Theme.BgCard : (_hover ? Theme.BgCardHover : Theme.BgInput);
            Color border = _hover ? Theme.Accent : Theme.BorderStrong;
            Theme.FillRoundRect(e.Graphics, fill, rect, r);
            Theme.DrawRoundRect(e.Graphics, border, 1f, rect, r);

            string display = _selectedIndex >= 0 && _selectedIndex < _items.Length
                ? _items[_selectedIndex]
                : "Не выбрано";
            Color fg = (_selectedIndex >= 0 && Enabled) ? Theme.TextPrimary : Theme.TextMuted;

            using (var b = new SolidBrush(fg))
            {
                var sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                e.Graphics.DrawString(display, Font, b,
                    new RectangleF(Theme.S(11), 0, Width - Theme.S(34), Height), sf);
            }

            // Crisp chevron down arrow
            float ax = Width - Theme.S(18);
            float ay = Height * 0.5f - Theme.S(2);
            using (var p = new Pen(Theme.TextSecondary, Math.Max(1.4f, 1.5f * Theme.DpiScale)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                e.Graphics.DrawLines(p, new PointF[]
                {
                    new PointF(ax - Theme.S(4), ay),
                    new PointF(ax, ay + Theme.S(4)),
                    new PointF(ax + Theme.S(4), ay)
                });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _menu != null) { _menu.Dispose(); _menu = null; }
            base.Dispose(disposing);
        }
    }

    public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.White : e.Item.ForeColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var r = new Rectangle(Theme.S(3), 1, e.Item.Width - Theme.S(6), e.Item.Height - 2);
            if (e.Item.Selected)
            {
                Theme.FillRoundRect(e.Graphics, Theme.AccentSoft, r, Theme.S(5));
            }
            else
            {
                using (var b = new SolidBrush(e.Item.BackColor))
                {
                    e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size));
                }
            }
        }
    }

    public sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.BgCardAlt; } }
        public override Color MenuBorder { get { return Theme.BorderStrong; } }
        public override Color MenuItemBorder { get { return Theme.Accent; } }
        public override Color MenuItemSelected { get { return Theme.AccentSoft; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
        public override Color ImageMarginGradientBegin { get { return Theme.BgCardAlt; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.BgCardAlt; } }
        public override Color ImageMarginGradientEnd { get { return Theme.BgCardAlt; } }
    }
}
