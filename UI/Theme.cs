using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ZapretUI.UI
{
    public enum UiIcon
    {
        Logo,
        Home,
        Profiles,
        Settings,
        Diagnostics,
        Logs,
        Power,
        Bolt,
        Star,
        StarFilled,
        Search,
        Refresh,
        Check,
        Warn,
        Error,
        Folder,
        Archive,
        Shield,
        Copy,
        Trash,
        ChevronRight,
        Play,
        Stop
    }

    public static class Theme
    {
        // Deep calm obsidian-slate palette
        public static readonly Color BgCanvas = Color.FromArgb(11, 14, 20);       // #0B0E14
        public static readonly Color BgSidebar = Color.FromArgb(15, 19, 27);      // #0F131B
        public static readonly Color BgCard = Color.FromArgb(21, 26, 36);         // #151A24
        public static readonly Color BgCardAlt = Color.FromArgb(25, 31, 43);      // #191F2B
        public static readonly Color BgCardHover = Color.FromArgb(30, 37, 51);    // #1E2533
        public static readonly Color BgInput = Color.FromArgb(14, 18, 25);        // #0E1219
        public static readonly Color BgNavActive = Color.FromArgb(26, 36, 54);    // #1A2436

        public static readonly Color Border = Color.FromArgb(36, 44, 58);         // #242C3A
        public static readonly Color BorderStrong = Color.FromArgb(51, 63, 82);   // #333F52

        public static readonly Color TextPrimary = Color.FromArgb(241, 245, 249); // #F1F5F9
        public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184); // #94A3B8
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);   // #64748B

        public static readonly Color Accent = Color.FromArgb(59, 130, 246);       // #3B82F6
        public static readonly Color AccentHover = Color.FromArgb(37, 99, 235);   // #2563EB
        public static readonly Color AccentSoft = Color.FromArgb(23, 37, 64);

        public static readonly Color Emerald = Color.FromArgb(16, 185, 129);      // #10B981
        public static readonly Color EmeraldBright = Color.FromArgb(34, 197, 94); // #22C55E
        public static readonly Color EmeraldSoft = Color.FromArgb(15, 42, 34);

        public static readonly Color Amber = Color.FromArgb(245, 158, 11);        // #F59E0B
        public static readonly Color AmberSoft = Color.FromArgb(46, 33, 14);

        public static readonly Color Crimson = Color.FromArgb(239, 68, 68);       // #EF4444
        public static readonly Color CrimsonSoft = Color.FromArgb(48, 22, 26);

        public static readonly Font FontBrand = new Font("Segoe UI Semibold", 13.5f, FontStyle.Regular);
        public static readonly Font FontTitle = new Font("Segoe UI Semibold", 18f, FontStyle.Regular);
        public static readonly Font FontHeading = new Font("Segoe UI Semibold", 11.5f, FontStyle.Regular);
        public static readonly Font FontBody = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font FontBodyBold = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular);
        public static readonly Font FontSmall = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font FontSmallBold = new Font("Segoe UI Semibold", 8.5f, FontStyle.Regular);
        public static readonly Font FontBadge = new Font("Segoe UI Semibold", 8f, FontStyle.Regular);
        public static readonly Font FontHeroState = new Font("Segoe UI Semibold", 16f, FontStyle.Regular);
        public static readonly Font FontMetric = new Font("Segoe UI Semibold", 17f, FontStyle.Regular);
        public static readonly Font FontMono = new Font("Consolas", 8.75f, FontStyle.Regular);

        public static float DpiScale = 1.0f;

        public static int S(int px)
        {
            return (int)Math.Round(px * DpiScale);
        }

        public static GraphicsPath CreateRoundRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundRect(Graphics g, Color color, RectangleF rect, float radius)
        {
            using (GraphicsPath p = CreateRoundRect(rect, radius))
            using (var b = new SolidBrush(color))
            {
                g.FillPath(b, p);
            }
        }

        public static void DrawRoundRect(Graphics g, Color color, float width, RectangleF rect, float radius)
        {
            using (GraphicsPath p = CreateRoundRect(rect, radius))
            using (var pen = new Pen(color, width))
            {
                g.DrawPath(pen, p);
            }
        }

        public static void SetupGraphics(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static void DrawIcon(Graphics g, UiIcon icon, RectangleF bounds, Color color, float strokeWidth)
        {
            float x = bounds.X;
            float y = bounds.Y;
            float w = bounds.Width;
            float h = bounds.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            using (var pen = new Pen(color, strokeWidth))
            using (var brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (icon)
                {
                    case UiIcon.Logo:
                    {
                        var pts = new PointF[]
                        {
                            new PointF(cx, y + h * 0.08f),
                            new PointF(x + w * 0.88f, y + h * 0.24f),
                            new PointF(x + w * 0.84f, y + h * 0.62f),
                            new PointF(cx, y + h * 0.94f),
                            new PointF(x + w * 0.16f, y + h * 0.62f),
                            new PointF(x + w * 0.12f, y + h * 0.24f)
                        };
                        using (var lgb = new LinearGradientBrush(bounds, EmeraldBright, Accent, 45f))
                        {
                            g.FillPolygon(lgb, pts);
                        }
                        var bolt = new PointF[]
                        {
                            new PointF(x + w * 0.54f, y + h * 0.24f),
                            new PointF(x + w * 0.34f, y + h * 0.54f),
                            new PointF(x + w * 0.50f, y + h * 0.54f),
                            new PointF(x + w * 0.45f, y + h * 0.78f),
                            new PointF(x + w * 0.67f, y + h * 0.46f),
                            new PointF(x + w * 0.51f, y + h * 0.46f)
                        };
                        using (var wb = new SolidBrush(Color.White))
                        {
                            g.FillPolygon(wb, bolt);
                        }
                        break;
                    }
                    case UiIcon.Home:
                    {
                        var roof = new PointF[]
                        {
                            new PointF(x + w * 0.14f, y + h * 0.48f),
                            new PointF(cx, y + h * 0.14f),
                            new PointF(x + w * 0.86f, y + h * 0.48f)
                        };
                        g.DrawLines(pen, roof);
                        g.DrawLine(pen, x + w * 0.25f, y + h * 0.44f, x + w * 0.25f, y + h * 0.84f);
                        g.DrawLine(pen, x + w * 0.25f, y + h * 0.84f, x + w * 0.75f, y + h * 0.84f);
                        g.DrawLine(pen, x + w * 0.75f, y + h * 0.84f, x + w * 0.75f, y + h * 0.44f);
                        break;
                    }
                    case UiIcon.Profiles:
                    {
                        g.DrawRectangle(pen, x + w * 0.15f, y + h * 0.18f, w * 0.70f, h * 0.24f);
                        g.DrawRectangle(pen, x + w * 0.15f, y + h * 0.56f, w * 0.70f, h * 0.24f);
                        g.FillEllipse(brush, x + w * 0.26f, y + h * 0.26f, w * 0.08f, h * 0.08f);
                        g.FillEllipse(brush, x + w * 0.26f, y + h * 0.64f, w * 0.08f, h * 0.08f);
                        break;
                    }
                    case UiIcon.Settings:
                    {
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.30f, x + w * 0.84f, y + h * 0.30f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.54f, x + w * 0.84f, y + h * 0.54f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.78f, x + w * 0.84f, y + h * 0.78f);
                        using (var bg = new SolidBrush(BgSidebar))
                        {
                            g.FillEllipse(bg, x + w * 0.28f, y + h * 0.20f, w * 0.20f, h * 0.20f);
                            g.DrawEllipse(pen, x + w * 0.28f, y + h * 0.20f, w * 0.20f, h * 0.20f);
                            g.FillEllipse(bg, x + w * 0.56f, y + h * 0.44f, w * 0.20f, h * 0.20f);
                            g.DrawEllipse(pen, x + w * 0.56f, y + h * 0.44f, w * 0.20f, h * 0.20f);
                            g.FillEllipse(bg, x + w * 0.36f, y + h * 0.68f, w * 0.20f, h * 0.20f);
                            g.DrawEllipse(pen, x + w * 0.36f, y + h * 0.68f, w * 0.20f, h * 0.20f);
                        }
                        break;
                    }
                    case UiIcon.Diagnostics:
                    {
                        var pts = new PointF[]
                        {
                            new PointF(x + w * 0.10f, cy),
                            new PointF(x + w * 0.28f, cy),
                            new PointF(x + w * 0.40f, y + h * 0.18f),
                            new PointF(x + w * 0.58f, y + h * 0.82f),
                            new PointF(x + w * 0.70f, cy),
                            new PointF(x + w * 0.90f, cy)
                        };
                        g.DrawLines(pen, pts);
                        break;
                    }
                    case UiIcon.Logs:
                    {
                        g.DrawLine(pen, x + w * 0.18f, y + h * 0.28f, x + w * 0.36f, y + h * 0.44f);
                        g.DrawLine(pen, x + w * 0.36f, y + h * 0.44f, x + w * 0.18f, y + h * 0.60f);
                        g.DrawLine(pen, x + w * 0.46f, y + h * 0.64f, x + w * 0.82f, y + h * 0.64f);
                        break;
                    }
                    case UiIcon.Power:
                    {
                        var arcRect = new RectangleF(x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f);
                        g.DrawArc(pen, arcRect, -55f, 290f);
                        g.DrawLine(pen, cx, y + h * 0.10f, cx, y + h * 0.48f);
                        break;
                    }
                    case UiIcon.Bolt:
                    {
                        var bolt = new PointF[]
                        {
                            new PointF(x + w * 0.56f, y + h * 0.10f),
                            new PointF(x + w * 0.24f, y + h * 0.54f),
                            new PointF(x + w * 0.50f, y + h * 0.54f),
                            new PointF(x + w * 0.44f, y + h * 0.90f),
                            new PointF(x + w * 0.78f, y + h * 0.44f),
                            new PointF(x + w * 0.52f, y + h * 0.44f)
                        };
                        g.FillPolygon(brush, bolt);
                        break;
                    }
                    case UiIcon.Star:
                    case UiIcon.StarFilled:
                    {
                        var star = new PointF[10];
                        double outerR = Math.Min(w, h) * 0.44;
                        double innerR = outerR * 0.44;
                        for (int i = 0; i < 10; i++)
                        {
                            double ang = -Math.PI / 2.0 + i * Math.PI / 5.0;
                            double r = (i % 2 == 0) ? outerR : innerR;
                            star[i] = new PointF(cx + (float)(Math.Cos(ang) * r), cy + (float)(Math.Sin(ang) * r));
                        }
                        if (icon == UiIcon.StarFilled) g.FillPolygon(brush, star);
                        else g.DrawPolygon(pen, star);
                        break;
                    }
                    case UiIcon.Search:
                    {
                        g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.52f, h * 0.52f);
                        g.DrawLine(pen, x + w * 0.60f, y + h * 0.60f, x + w * 0.86f, y + h * 0.86f);
                        break;
                    }
                    case UiIcon.Refresh:
                    {
                        var arc = new RectangleF(x + w * 0.18f, y + h * 0.18f, w * 0.64f, h * 0.64f);
                        g.DrawArc(pen, arc, 35f, 290f);
                        g.DrawLine(pen, x + w * 0.72f, y + h * 0.18f, x + w * 0.78f, y + h * 0.40f);
                        g.DrawLine(pen, x + w * 0.56f, y + h * 0.36f, x + w * 0.78f, y + h * 0.40f);
                        break;
                    }
                    case UiIcon.Check:
                    {
                        var pts = new PointF[]
                        {
                            new PointF(x + w * 0.20f, y + h * 0.52f),
                            new PointF(x + w * 0.42f, y + h * 0.74f),
                            new PointF(x + w * 0.82f, y + h * 0.28f)
                        };
                        g.DrawLines(pen, pts);
                        break;
                    }
                    case UiIcon.Warn:
                    {
                        var tri = new PointF[]
                        {
                            new PointF(cx, y + h * 0.14f),
                            new PointF(x + w * 0.88f, y + h * 0.84f),
                            new PointF(x + w * 0.12f, y + h * 0.84f)
                        };
                        g.DrawPolygon(pen, tri);
                        g.DrawLine(pen, cx, y + h * 0.40f, cx, y + h * 0.62f);
                        g.FillEllipse(brush, cx - strokeWidth * 0.7f, y + h * 0.70f, strokeWidth * 1.4f, strokeWidth * 1.4f);
                        break;
                    }
                    case UiIcon.Error:
                    {
                        g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                        g.DrawLine(pen, x + w * 0.36f, y + h * 0.36f, x + w * 0.64f, y + h * 0.64f);
                        g.DrawLine(pen, x + w * 0.64f, y + h * 0.36f, x + w * 0.36f, y + h * 0.64f);
                        break;
                    }
                    case UiIcon.Folder:
                    {
                        var pts = new PointF[]
                        {
                            new PointF(x + w * 0.14f, y + h * 0.24f),
                            new PointF(x + w * 0.42f, y + h * 0.24f),
                            new PointF(x + w * 0.50f, y + h * 0.36f),
                            new PointF(x + w * 0.86f, y + h * 0.36f),
                            new PointF(x + w * 0.86f, y + h * 0.80f),
                            new PointF(x + w * 0.14f, y + h * 0.80f)
                        };
                        g.DrawPolygon(pen, pts);
                        break;
                    }
                    case UiIcon.Archive:
                    {
                        g.DrawRectangle(pen, x + w * 0.16f, y + h * 0.18f, w * 0.68f, h * 0.64f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.38f, x + w * 0.84f, y + h * 0.38f);
                        g.DrawLine(pen, x + w * 0.40f, y + h * 0.58f, x + w * 0.60f, y + h * 0.58f);
                        break;
                    }
                    case UiIcon.Shield:
                    {
                        var pts = new PointF[]
                        {
                            new PointF(cx, y + h * 0.12f),
                            new PointF(x + w * 0.84f, y + h * 0.26f),
                            new PointF(x + w * 0.80f, y + h * 0.60f),
                            new PointF(cx, y + h * 0.88f),
                            new PointF(x + w * 0.20f, y + h * 0.60f),
                            new PointF(x + w * 0.16f, y + h * 0.26f)
                        };
                        g.DrawPolygon(pen, pts);
                        break;
                    }
                    case UiIcon.Copy:
                    {
                        g.DrawRectangle(pen, x + w * 0.30f, y + h * 0.28f, w * 0.50f, h * 0.56f);
                        g.DrawLine(pen, x + w * 0.20f, y + h * 0.64f, x + w * 0.20f, y + h * 0.16f);
                        g.DrawLine(pen, x + w * 0.20f, y + h * 0.16f, x + w * 0.64f, y + h * 0.16f);
                        break;
                    }
                    case UiIcon.Trash:
                    {
                        g.DrawLine(pen, x + w * 0.18f, y + h * 0.28f, x + w * 0.82f, y + h * 0.28f);
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.16f, x + w * 0.62f, y + h * 0.16f);
                        g.DrawRectangle(pen, x + w * 0.26f, y + h * 0.28f, w * 0.48f, h * 0.54f);
                        break;
                    }
                    case UiIcon.ChevronRight:
                    {
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.24f, x + w * 0.66f, cy);
                        g.DrawLine(pen, x + w * 0.66f, cy, x + w * 0.38f, y + h * 0.76f);
                        break;
                    }
                    case UiIcon.Play:
                    {
                        var tri = new PointF[]
                        {
                            new PointF(x + w * 0.30f, y + h * 0.20f),
                            new PointF(x + w * 0.80f, cy),
                            new PointF(x + w * 0.30f, y + h * 0.80f)
                        };
                        g.FillPolygon(brush, tri);
                        break;
                    }
                    case UiIcon.Stop:
                    {
                        g.FillRectangle(brush, x + w * 0.26f, y + h * 0.26f, w * 0.48f, h * 0.48f);
                        break;
                    }
                }
            }
        }
    }
}
