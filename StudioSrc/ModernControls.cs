using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public static class UiTheme
    {
        public static readonly Color AppBg = Color.FromArgb(238, 243, 250);
        public static readonly Color SidebarBg = Color.FromArgb(245, 248, 253);
        public static readonly Color CardBg = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(224, 232, 244);
        public static readonly Color Hairline = Color.FromArgb(236, 241, 248);

        public static readonly Color Primary = Color.FromArgb(37, 118, 245);
        public static readonly Color PrimaryHover = Color.FromArgb(26, 98, 220);
        public static readonly Color PrimarySoftBg = Color.FromArgb(225, 238, 255);
        public static readonly Color PrimarySoftFg = Color.FromArgb(29, 92, 212);

        public static readonly Color SoftBg = Color.FromArgb(241, 245, 251);
        public static readonly Color SoftHover = Color.FromArgb(228, 235, 246);
        public static readonly Color SoftBorder = Color.FromArgb(212, 222, 236);

        public static readonly Color DangerSoftBg = Color.FromArgb(254, 226, 226);
        public static readonly Color DangerSoftHover = Color.FromArgb(254, 202, 202);
        public static readonly Color DangerSoftFg = Color.FromArgb(220, 38, 38);
        public static readonly Color DangerSoftBorder = Color.FromArgb(252, 165, 165);

        public static readonly Color SuccessBg = Color.FromArgb(22, 163, 74);
        public static readonly Color SuccessHover = Color.FromArgb(21, 128, 61);
        public static readonly Color SuccessSoftBg = Color.FromArgb(220, 252, 231);
        public static readonly Color SuccessSoftFg = Color.FromArgb(21, 128, 61);

        public static readonly Color WarnSoftBg = Color.FromArgb(254, 243, 199);
        public static readonly Color WarnSoftHover = Color.FromArgb(253, 230, 138);
        public static readonly Color WarnSoftFg = Color.FromArgb(180, 83, 9);

        public static readonly Color DarkBtnBg = Color.FromArgb(15, 23, 42);
        public static readonly Color DarkBtnHover = Color.FromArgb(30, 41, 59);

        public static readonly Color TextMain = Color.FromArgb(15, 23, 42);
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        public static readonly Color TextSubtle = Color.FromArgb(148, 163, 184);

        public static readonly Color PreviewNavy = Color.FromArgb(22, 32, 51);
        public static readonly Color LiveGreen = Color.FromArgb(34, 197, 94);

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath gp = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                gp.AddRectangle(r);
                return gp;
            }
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }
    }

    public class CardPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }

        public CardPanel()
        {
            CornerRadius = 14;
            FillColor = UiTheme.CardBg;
            BorderColor = UiTheme.CardBorder;
            DoubleBuffered = true;
            BackColor = UiTheme.AppBg;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = (Parent != null) ? Parent.BackColor : UiTheme.AppBg;
            using (SolidBrush bg = new SolidBrush(parentBg))
            {
                e.Graphics.FillRectangle(bg, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF shadowRect = new RectangleF(1f, 2f, Width - 3f, Height - 3f);
            using (GraphicsPath sp = UiTheme.RoundedRect(shadowRect, CornerRadius))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(14, 15, 23, 42)))
            {
                g.FillPath(sb, sp);
            }

            RectangleF cardRect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 3f);
            using (GraphicsPath gp = UiTheme.RoundedRect(cardRect, CornerRadius))
            using (SolidBrush fb = new SolidBrush(FillColor))
            using (Pen bp = new Pen(BorderColor, 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }
            base.OnPaint(e);
        }
    }

    public enum ModernButtonKind
    {
        Primary,
        Soft,
        DangerSoft,
        Success,
        WarnSoft,
        Dark
    }

    public enum GlyphKind
    {
        None,
        Rocket,
        Folder,
        Image,
        Fit,
        Fill,
        Reset,
        Save,
        Restore,
        Plus,
        Play,
        Stop,
        Boost,
        GitHub,
        Copy,
        Grid
    }

    public class ModernButton : Control
    {
        private bool _hover = false;
        private bool _pressed = false;
        public ModernButtonKind Kind { get; set; }
        public GlyphKind Glyph { get; set; }
        public int CornerRadius { get; set; }

        public ModernButton()
        {
            Kind = ModernButtonKind.Soft;
            Glyph = GlyphKind.None;
            CornerRadius = 9;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

        private void GetColors(out Color bg, out Color fg, out Color border)
        {
            if (!Enabled)
            {
                bg = Color.FromArgb(241, 245, 249);
                fg = Color.FromArgb(160, 174, 192);
                border = Color.FromArgb(226, 232, 240);
                return;
            }
            switch (Kind)
            {
                case ModernButtonKind.Primary:
                    bg = _pressed ? Color.FromArgb(22, 82, 195) : (_hover ? UiTheme.PrimaryHover : UiTheme.Primary);
                    fg = Color.White;
                    border = bg;
                    break;
                case ModernButtonKind.DangerSoft:
                    bg = _pressed ? Color.FromArgb(252, 185, 185) : (_hover ? UiTheme.DangerSoftHover : UiTheme.DangerSoftBg);
                    fg = UiTheme.DangerSoftFg;
                    border = UiTheme.DangerSoftBorder;
                    break;
                case ModernButtonKind.Success:
                    bg = _pressed ? Color.FromArgb(16, 112, 52) : (_hover ? UiTheme.SuccessHover : UiTheme.SuccessBg);
                    fg = Color.White;
                    border = bg;
                    break;
                case ModernButtonKind.WarnSoft:
                    bg = _pressed ? Color.FromArgb(252, 211, 77) : (_hover ? UiTheme.WarnSoftHover : UiTheme.WarnSoftBg);
                    fg = UiTheme.WarnSoftFg;
                    border = Color.FromArgb(252, 211, 77);
                    break;
                case ModernButtonKind.Dark:
                    bg = _pressed ? Color.FromArgb(8, 12, 24) : (_hover ? UiTheme.DarkBtnHover : UiTheme.DarkBtnBg);
                    fg = Color.White;
                    border = bg;
                    break;
                default:
                    bg = _pressed ? Color.FromArgb(215, 224, 238) : (_hover ? UiTheme.SoftHover : UiTheme.SoftBg);
                    fg = UiTheme.TextMain;
                    border = UiTheme.SoftBorder;
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color bg, fg, border;
            GetColors(out bg, out fg, out border);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = UiTheme.RoundedRect(rect, CornerRadius))
            using (SolidBrush br = new SolidBrush(bg))
            using (Pen pn = new Pen(border, 1f))
            {
                g.FillPath(br, gp);
                g.DrawPath(pn, gp);
            }

            bool hasText = !string.IsNullOrEmpty(Text);
            bool hasGlyph = (Glyph != GlyphKind.None);
            float glyphSize = 14f;
            float gap = (hasText && hasGlyph) ? 6f : 0f;
            SizeF ts = hasText ? g.MeasureString(Text, Font) : SizeF.Empty;
            float totalW = (hasGlyph ? glyphSize : 0f) + gap + ts.Width;
            float startX = (Width - totalW) / 2f;
            float midY = Height / 2f;

            if (hasGlyph)
            {
                DrawGlyph(g, Glyph, new RectangleF(startX, midY - glyphSize / 2f, glyphSize, glyphSize), fg);
            }
            if (hasText)
            {
                using (SolidBrush tb = new SolidBrush(fg))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(Text, Font, tb, new RectangleF(startX + (hasGlyph ? glyphSize + gap : 0f), 0f, ts.Width + 6f, Height), sf);
                }
            }
        }

        public static void DrawGlyph(Graphics g, GlyphKind kind, RectangleF r, Color c)
        {
            using (Pen p = new Pen(c, 1.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (SolidBrush b = new SolidBrush(c))
            {
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                switch (kind)
                {
                    case GlyphKind.Rocket:
                        g.DrawPolygon(p, new PointF[] { new PointF(x + w * 0.5f, y + 1f), new PointF(x + w - 2f, y + h * 0.65f), new PointF(x + w * 0.5f, y + h - 2f), new PointF(x + 2f, y + h * 0.65f) });
                        g.FillEllipse(b, x + w * 0.38f, y + h * 0.38f, w * 0.24f, h * 0.24f);
                        break;
                    case GlyphKind.Folder:
                        g.DrawRectangle(p, x + 1f, y + h * 0.28f, w - 2f, h * 0.62f);
                        g.DrawLine(p, x + 1f, y + h * 0.28f, x + w * 0.42f, y + h * 0.14f);
                        g.DrawLine(p, x + w * 0.42f, y + h * 0.14f, x + w * 0.55f, y + h * 0.28f);
                        break;
                    case GlyphKind.Image:
                        g.DrawRectangle(p, x + 1f, y + 2f, w - 2f, h - 4f);
                        g.FillEllipse(b, x + w * 0.26f, y + h * 0.28f, 2.6f, 2.6f);
                        g.DrawLines(p, new PointF[] { new PointF(x + 2f, y + h - 3f), new PointF(x + w * 0.45f, y + h * 0.52f), new PointF(x + w * 0.68f, y + h * 0.72f), new PointF(x + w - 2f, y + h * 0.45f) });
                        break;
                    case GlyphKind.Fit:
                        g.DrawLines(p, new PointF[] { new PointF(x + 1f, y + 4.5f), new PointF(x + 1f, y + 1f), new PointF(x + 4.5f, y + 1f) });
                        g.DrawLines(p, new PointF[] { new PointF(x + w - 4.5f, y + 1f), new PointF(x + w - 1f, y + 1f), new PointF(x + w - 1f, y + 4.5f) });
                        g.DrawLines(p, new PointF[] { new PointF(x + 1f, y + h - 4.5f), new PointF(x + 1f, y + h - 1f), new PointF(x + 4.5f, y + h - 1f) });
                        g.DrawLines(p, new PointF[] { new PointF(x + w - 4.5f, y + h - 1f), new PointF(x + w - 1f, y + h - 1f), new PointF(x + w - 1f, y + h - 4.5f) });
                        break;
                    case GlyphKind.Fill:
                        g.DrawRectangle(p, x + 2f, y + 2f, w - 4f, h - 4f);
                        g.FillRectangle(b, x + 4.5f, y + 4.5f, w - 9f, h - 9f);
                        break;
                    case GlyphKind.Reset:
                    case GlyphKind.Restore:
                        g.DrawArc(p, x + 2f, y + 2f, w - 4f, h - 4f, 35, 290);
                        g.DrawLines(p, new PointF[] { new PointF(x + w - 4.5f, y + 2f), new PointF(x + w - 1.5f, y + 5.5f), new PointF(x + w - 5.5f, y + 6.5f) });
                        break;
                    case GlyphKind.Save:
                        g.DrawLine(p, x + w * 0.5f, y + 1.5f, x + w * 0.5f, y + h * 0.72f);
                        g.DrawLines(p, new PointF[] { new PointF(x + w * 0.25f, y + h * 0.48f), new PointF(x + w * 0.5f, y + h * 0.75f), new PointF(x + w * 0.75f, y + h * 0.48f) });
                        g.DrawLine(p, x + 2f, y + h - 2f, x + w - 2f, y + h - 2f);
                        break;
                    case GlyphKind.Plus:
                        g.DrawLine(p, x + w * 0.5f, y + 2f, x + w * 0.5f, y + h - 2f);
                        g.DrawLine(p, x + 2f, y + h * 0.5f, x + w - 2f, y + h * 0.5f);
                        break;
                    case GlyphKind.Play:
                        g.FillPolygon(b, new PointF[] { new PointF(x + 3f, y + 2f), new PointF(x + w - 2f, y + h * 0.5f), new PointF(x + 3f, y + h - 2f) });
                        break;
                    case GlyphKind.Stop:
                        g.FillRectangle(b, x + 3f, y + 3f, w - 6f, h - 6f);
                        break;
                    case GlyphKind.Boost:
                        g.FillPolygon(b, new PointF[] { new PointF(x + w * 0.58f, y + 1f), new PointF(x + 2f, y + h * 0.58f), new PointF(x + w * 0.5f, y + h * 0.58f), new PointF(x + w * 0.42f, y + h - 1f), new PointF(x + w - 2f, y + h * 0.42f), new PointF(x + w * 0.5f, y + h * 0.42f) });
                        break;
                    case GlyphKind.GitHub:
                        g.DrawEllipse(p, x + 1.5f, y + 1.5f, w - 3f, h - 3f);
                        g.DrawLines(p, new PointF[] { new PointF(x + w * 0.35f, y + h * 0.65f), new PointF(x + w * 0.5f, y + h * 0.38f), new PointF(x + w * 0.65f, y + h * 0.65f) });
                        break;
                    case GlyphKind.Copy:
                        g.DrawRectangle(p, x + 4f, y + 4f, w - 6f, h - 6f);
                        g.DrawLines(p, new PointF[] { new PointF(x + 2f, y + h - 5f), new PointF(x + 2f, y + 2f), new PointF(x + w - 5f, y + 2f) });
                        break;
                    case GlyphKind.Grid:
                        g.DrawRectangle(p, x + 1.5f, y + 1.5f, w - 3f, h - 3f);
                        g.DrawLine(p, x + w * 0.5f, y + 1.5f, x + w * 0.5f, y + h - 1.5f);
                        g.DrawLine(p, x + 1.5f, y + h * 0.5f, x + w - 1.5f, y + h * 0.5f);
                        break;
                }
            }
        }
    }

    public enum SidebarIconKind
    {
        Assets,
        Audio,
        Lookup,
        BuildLog,
        Info
    }

    public class SidebarNavButton : Control
    {
        private bool _hover = false;
        private bool _active = false;
        private bool _showBadge = false;
        public SidebarIconKind IconKind { get; set; }
        public bool Active
        {
            get { return _active; }
            set { if (_active != value) { _active = value; Invalidate(); } }
        }
        public bool ShowBadge
        {
            get { return _showBadge; }
            set { if (_showBadge != value) { _showBadge = value; Invalidate(); } }
        }

        public SidebarNavButton()
        {
            Size = new Size(72, 62);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            if (_active || _hover)
            {
                Color bg = _active ? UiTheme.PrimarySoftBg : Color.FromArgb(234, 240, 250);
                using (GraphicsPath gp = UiTheme.RoundedRect(new RectangleF(4f, 2f, Width - 8f, Height - 4f), 12f))
                using (SolidBrush br = new SolidBrush(bg))
                {
                    g.FillPath(br, gp);
                }
            }
            if (_active)
            {
                using (GraphicsPath bar = UiTheme.RoundedRect(new RectangleF(0f, 14f, 3.5f, Height - 28f), 2f))
                using (SolidBrush br = new SolidBrush(UiTheme.Primary))
                {
                    g.FillPath(br, bar);
                }
            }

            Color fg = _active ? UiTheme.Primary : UiTheme.TextMuted;
            DrawSidebarIcon(g, IconKind, new RectangleF((Width - 22f) / 2f, 10f, 22f, 22f), fg, _active);

            if (_showBadge)
            {
                using (SolidBrush wb = new SolidBrush(Color.White))
                using (SolidBrush gb = new SolidBrush(UiTheme.LiveGreen))
                {
                    g.FillEllipse(wb, Width - 22f, 7f, 11f, 11f);
                    g.FillEllipse(gb, Width - 20.5f, 8.5f, 8f, 8f);
                }
            }

            using (Font f = new Font("Segoe UI", 8.25f, _active ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush tb = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Text, f, tb, new RectangleF(0f, 36f, Width, 20f), sf);
            }
        }

        private static void DrawSidebarIcon(Graphics g, SidebarIconKind kind, RectangleF r, Color c, bool filled)
        {
            using (Pen p = new Pen(c, 1.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (SolidBrush b = new SolidBrush(c))
            {
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                if (kind == SidebarIconKind.Assets)
                {
                    float s = 7.5f;
                    if (filled)
                    {
                        g.FillRectangle(b, x + 2f, y + 2f, s, s);
                        g.FillRectangle(b, x + w - s - 2f, y + 2f, s, s);
                        g.FillRectangle(b, x + 2f, y + h - s - 2f, s, s);
                        g.FillRectangle(b, x + w - s - 2f, y + h - s - 2f, s, s);
                    }
                    else
                    {
                        g.DrawRectangle(p, x + 2.5f, y + 2.5f, s, s);
                        g.DrawRectangle(p, x + w - s - 2.5f, y + 2.5f, s, s);
                        g.DrawRectangle(p, x + 2.5f, y + h - s - 2.5f, s, s);
                        g.DrawRectangle(p, x + w - s - 2.5f, y + h - s - 2.5f, s, s);
                    }
                }
                else if (kind == SidebarIconKind.Audio)
                {
                    g.DrawLine(p, x + 8f, y + 16f, x + 8f, y + 5f);
                    g.DrawLine(p, x + 8f, y + 5f, x + 18f, y + 3f);
                    g.DrawLine(p, x + 18f, y + 3f, x + 18f, y + 14f);
                    g.FillEllipse(b, x + 4.5f, y + 13.5f, 5.5f, 4.5f);
                    g.FillEllipse(b, x + 14.5f, y + 11.5f, 5.5f, 4.5f);
                }
                else if (kind == SidebarIconKind.Lookup)
                {
                    g.DrawEllipse(p, x + 3f, y + 3f, 12.5f, 12.5f);
                    g.DrawLine(p, x + 13.8f, y + 13.8f, x + 19f, y + 19f);
                    if (filled)
                    {
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(45, c)))
                        {
                            g.FillEllipse(sb, x + 4f, y + 4f, 10.5f, 10.5f);
                        }
                    }
                }
                else if (kind == SidebarIconKind.BuildLog)
                {
                    g.DrawRectangle(p, x + 2.5f, y + 3f, w - 5f, h - 6f);
                    g.DrawLines(p, new PointF[] { new PointF(x + 6f, y + 8.5f), new PointF(x + 9.5f, y + 11f), new PointF(x + 6f, y + 13.5f) });
                    g.DrawLine(p, x + 11.5f, y + 13.5f, x + 16f, y + 13.5f);
                }
                else if (kind == SidebarIconKind.Info)
                {
                    if (filled)
                    {
                        g.FillEllipse(b, x + 2f, y + 2f, w - 4f, h - 4f);
                        using (SolidBrush wb = new SolidBrush(Color.White))
                        using (Pen wp = new Pen(Color.White, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            g.FillEllipse(wb, x + w * 0.5f - 1.3f, y + 6f, 2.6f, 2.6f);
                            g.DrawLine(wp, x + w * 0.5f, y + 10.5f, x + w * 0.5f, y + 16f);
                        }
                    }
                    else
                    {
                        g.DrawEllipse(p, x + 2.5f, y + 2.5f, w - 5f, h - 5f);
                        g.FillEllipse(b, x + w * 0.5f - 1.2f, y + 6.2f, 2.4f, 2.4f);
                        g.DrawLine(p, x + w * 0.5f, y + 10.5f, x + w * 0.5f, y + 15.8f);
                    }
                }
            }
        }
    }

    public class ModernSlider : Control
    {
        private int _min = 0;
        private int _max = 100;
        private int _value = 50;
        private bool _dragging = false;

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return _min; }
            set { _min = value; if (_value < _min) _value = _min; Invalidate(); }
        }

        public int Maximum
        {
            get { return _max; }
            set { _max = value; if (_value > _max) _value = _max; Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(_min, Math.Min(_max, value));
                if (_value != v)
                {
                    _value = v;
                    Invalidate();
                }
            }
        }

        public ModernSlider()
        {
            Height = 24;
            Width = 140;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        private void UpdateFromX(int mouseX)
        {
            float pad = 8f;
            float trackW = Math.Max(1f, Width - pad * 2f);
            float t = Math.Max(0f, Math.Min(1f, (mouseX - pad) / trackW));
            int nv = _min + (int)Math.Round(t * (_max - _min));
            if (nv != _value)
            {
                _value = nv;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                UpdateFromX(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) UpdateFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float pad = 8f;
            float trackW = Math.Max(4f, Width - pad * 2f);
            float midY = Height / 2f;
            float t = (_max > _min) ? (float)(_value - _min) / (_max - _min) : 0f;
            float thumbX = pad + t * trackW;

            using (GraphicsPath bg = UiTheme.RoundedRect(new RectangleF(pad, midY - 2.5f, trackW, 5f), 2.5f))
            using (SolidBrush br = new SolidBrush(Color.FromArgb(203, 213, 225)))
            {
                g.FillPath(br, bg);
            }

            if (thumbX > pad + 1f)
            {
                using (GraphicsPath fg = UiTheme.RoundedRect(new RectangleF(pad, midY - 2.5f, thumbX - pad, 5f), 2.5f))
                using (SolidBrush br = new SolidBrush(UiTheme.Primary))
                {
                    g.FillPath(br, fg);
                }
            }

            float r = 7f;
            using (SolidBrush ob = new SolidBrush(Color.White))
            using (SolidBrush ib = new SolidBrush(UiTheme.Primary))
            using (Pen rp = new Pen(UiTheme.Primary, 2f))
            {
                g.FillEllipse(ob, thumbX - r, midY - r, r * 2f, r * 2f);
                g.DrawEllipse(rp, thumbX - r, midY - r, r * 2f, r * 2f);
                g.FillEllipse(ib, thumbX - 3.5f, midY - 3.5f, 7f, 7f);
            }
        }
    }

    public class StudioLogoBadge : Control
    {
        public Image LogoImage { get; set; }

        public StudioLogoBadge()
        {
            Size = new Size(42, 42);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            if (LogoImage != null)
            {
                g.DrawImage(LogoImage, r);
                return;
            }
            using (GraphicsPath gp = UiTheme.RoundedRect(r, 11f))
            using (LinearGradientBrush gb = new LinearGradientBrush(r, Color.FromArgb(56, 152, 255), Color.FromArgb(79, 70, 229), 45f))
            {
                g.FillPath(gb, gp);
            }
            PointF[] mPts = new PointF[]
            {
                new PointF(Width * 0.22f, Height * 0.74f),
                new PointF(Width * 0.22f, Height * 0.28f),
                new PointF(Width * 0.50f, Height * 0.56f),
                new PointF(Width * 0.78f, Height * 0.28f),
                new PointF(Width * 0.78f, Height * 0.74f)
            };
            using (Pen mp = new Pen(Color.White, 3.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLines(mp, mPts);
            }
        }
    }
}
