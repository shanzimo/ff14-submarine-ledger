using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ACT.SubmarineLedger.UI
{
    /* ============================================================
       粉白小潜号主题（草莓粉 × 奶油白 × 薄荷）：字体、色板、绘制工具与自绘控件
       ============================================================ */

    internal static class LedgerFonts
    {
        private static readonly PrivateFontCollection DisplayCollection;
        private static readonly FontFamily DisplayFamily;
        private static readonly GCHandle PinnedFontData;
        internal static readonly Font SwitchNormal;
        internal static readonly Font SwitchCompact;

        static LedgerFonts()
        {
            try
            {
                byte[] data = LoadResource("ACT.SubmarineLedger.Resources.ZCOOLKuaiLe-Regular.ttf");
                if (data != null && data.Length > 0)
                {
                    PinnedFontData = GCHandle.Alloc(data, GCHandleType.Pinned);
                    DisplayCollection = new PrivateFontCollection();
                    DisplayCollection.AddMemoryFont(PinnedFontData.AddrOfPinnedObject(), data.Length);
                    if (DisplayCollection.Families.Length > 0)
                        DisplayFamily = DisplayCollection.Families[0];
                }
            }
            catch
            {
                DisplayCollection = null;
                DisplayFamily = null;
            }

            if (DisplayFamily == null)
                DisplayFamily = new FontFamily("Microsoft YaHei UI");

            SwitchNormal = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point);
            SwitchCompact = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
        }

        private static byte[] LoadResource(string name)
        {
            Assembly assembly = typeof(LedgerFonts).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(name))
            {
                if (stream == null)
                    return null;
                byte[] buffer = new byte[stream.Length];
                int offset = 0;
                while (offset < buffer.Length)
                {
                    int read = stream.Read(buffer, offset, buffer.Length - offset);
                    if (read <= 0)
                        break;
                    offset += read;
                }
                return buffer;
            }
        }

        internal static Font Display(float pointSize)
        {
            return new Font(DisplayFamily, pointSize, FontStyle.Regular, GraphicsUnit.Point);
        }

        internal static Font Body(float pointSize, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", pointSize, style, GraphicsUnit.Point);
        }
    }

    internal static class LedgerUiTheme
    {
        // 「粉白小潜号」色板：粉白为主，深梅色文字，薄荷与玫瑰金点缀
        internal static readonly Color Canvas = Color.FromArgb(255, 245, 248);
        internal static readonly Color Surface = Color.FromArgb(255, 255, 255);
        internal static readonly Color SurfaceAlt = Color.FromArgb(255, 247, 250);
        internal static readonly Color HeaderBg = Color.FromArgb(255, 228, 236);
        internal static readonly Color TicketBg = Color.FromArgb(255, 233, 240);
        internal static readonly Color Field = Color.FromArgb(255, 255, 255);
        internal static readonly Color Inset = Color.FromArgb(255, 242, 246);
        internal static readonly Color Stroke = Color.FromArgb(241, 187, 203);
        internal static readonly Color Text = Color.FromArgb(70, 32, 47);
        internal static readonly Color Muted = Color.FromArgb(133, 88, 106);
        internal static readonly Color Accent = Color.FromArgb(232, 87, 127);
        internal static readonly Color AccentHover = Color.FromArgb(245, 122, 156);
        internal static readonly Color AccentPressed = Color.FromArgb(207, 63, 105);
        internal static readonly Color AccentStrong = Color.FromArgb(194, 46, 94);
        internal static readonly Color AccentOutline = Color.FromArgb(168, 40, 80);
        internal static readonly Color PrimaryText = Color.FromArgb(62, 18, 34);
        internal static readonly Color Hover = Color.FromArgb(255, 227, 236);
        internal static readonly Color Selection = Color.FromArgb(255, 211, 224);
        internal static readonly Color Success = Color.FromArgb(13, 127, 109);
        internal static readonly Color Gold = Color.FromArgb(201, 134, 42);
        internal static readonly Color Ink = Color.FromArgb(67, 27, 43);
        internal static readonly Color SwitchBg = Color.FromArgb(255, 248, 250);
        internal static readonly Color StatusBg = Color.FromArgb(255, 230, 238);
        internal static readonly Color MintSoft = Color.FromArgb(20, 111, 97);
        internal static readonly Color ShopHeader = Color.FromArgb(154, 78, 18);
        internal static readonly Color DangerText = Color.FromArgb(179, 36, 63);

        internal static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            return LedgerPaint.Rounded(bounds, radius);
        }

        internal static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control.ClientSize.Width <= 0 || control.ClientSize.Height <= 0)
                return;
            using (GraphicsPath path = LedgerPaint.Rounded(new RectangleF(0, 0,
                control.ClientSize.Width, control.ClientSize.Height), radius))
            {
                Region previous = control.Region;
                control.Region = new Region(path);
                if (previous != null)
                    previous.Dispose();
            }
        }
    }

    internal static class LedgerPaint
    {
        internal static GraphicsPath Rounded(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(Math.Max(0F, radius) * 2F, Math.Min(bounds.Width, bounds.Height));
            if (d <= 1F)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.Left, bounds.Top, d, d, 180F, 90F);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270F, 90F);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0F, 90F);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90F, 90F);
            path.CloseFigure();
            return path;
        }

        internal static Color Alpha(Color color, int alpha)
        {
            int a = Math.Max(0, Math.Min(255, alpha));
            return Color.FromArgb(a, color.R, color.G, color.B);
        }

        internal static Color Mix(Color from, Color to, float amount)
        {
            float t = Math.Max(0F, Math.Min(1F, amount));
            return Color.FromArgb(
                (int)Math.Round(from.R + (to.R - from.R) * t),
                (int)Math.Round(from.G + (to.G - from.G) * t),
                (int)Math.Round(from.B + (to.B - from.B) * t));
        }

        internal static void FillRound(Graphics graphics, RectangleF bounds, float radius, Color color)
        {
            using (GraphicsPath path = Rounded(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
                graphics.FillPath(brush, path);
        }

        internal static void FillRoundGradient(Graphics graphics, RectangleF bounds, float radius,
            Color top, Color bottom)
        {
            using (GraphicsPath path = Rounded(bounds, radius))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new RectangleF(bounds.X, bounds.Y, Math.Max(1F, bounds.Width), Math.Max(2F, bounds.Height + 1F)),
                top, bottom, LinearGradientMode.Vertical))
                graphics.FillPath(brush, path);
        }

        internal static void DrawRound(Graphics graphics, RectangleF bounds, float radius, Color color, float width)
        {
            using (GraphicsPath path = Rounded(bounds, radius))
            using (Pen pen = new Pen(color, width))
            {
                pen.LineJoin = LineJoin.Round;
                graphics.DrawPath(pen, path);
            }
        }

        internal static void FillGlow(Graphics graphics, RectangleF bounds, Color color, int centerAlpha)
        {
            if (bounds.Width <= 2F || bounds.Height <= 2F)
                return;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(bounds);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Alpha(color, centerAlpha);
                    Color[] surround = new Color[path.PointCount];
                    Color edge = Alpha(color, 0);
                    for (int index = 0; index < surround.Length; index++)
                        surround[index] = edge;
                    brush.SurroundColors = surround;
                    brush.CenterPoint = new PointF(bounds.X + bounds.Width / 2F, bounds.Y + bounds.Height / 2F);
                    graphics.FillPath(brush, path);
                }
            }
        }

        internal static void DrawSparkle(Graphics graphics, float centerX, float centerY, float radius, Color color)
        {
            float inner = radius * 0.3F;
            PointF[] points = new PointF[]
            {
                new PointF(centerX, centerY - radius),
                new PointF(centerX + inner, centerY - inner),
                new PointF(centerX + radius, centerY),
                new PointF(centerX + inner, centerY + inner),
                new PointF(centerX, centerY + radius),
                new PointF(centerX - inner, centerY + inner),
                new PointF(centerX - radius, centerY),
                new PointF(centerX - inner, centerY - inner)
            };
            using (SolidBrush brush = new SolidBrush(color))
                graphics.FillPolygon(brush, points);
        }

        internal static void DrawBubble(Graphics graphics, float centerX, float centerY, float radius,
            int strokeAlpha, float strokeWidth)
        {
            RectangleF rect = new RectangleF(centerX - radius, centerY - radius, radius * 2F, radius * 2F);
            using (SolidBrush fill = new SolidBrush(Alpha(LedgerUiTheme.Accent, Math.Max(12, strokeAlpha / 4))))
                graphics.FillEllipse(fill, rect);
            using (Pen pen = new Pen(Alpha(LedgerUiTheme.Accent, strokeAlpha), Math.Max(1F, strokeWidth)))
                graphics.DrawEllipse(pen, rect);
            if (radius > 3F)
            {
                using (SolidBrush glint = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
                    graphics.FillEllipse(glint, centerX - radius * 0.45F, centerY - radius * 0.5F,
                        radius * 0.38F, radius * 0.38F);
            }
        }

        internal static void DrawCoin(Graphics graphics, RectangleF bounds)
        {
            float d = Math.Min(bounds.Width, bounds.Height);
            RectangleF circle = new RectangleF(bounds.Left + (bounds.Width - d) / 2F,
                bounds.Top + (bounds.Height - d) / 2F, d, d);
            using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Gold))
                graphics.FillEllipse(fill, circle);
            using (Pen edge = new Pen(LedgerUiTheme.Ink, Math.Max(1.2F, d * 0.08F)))
                graphics.DrawEllipse(edge, circle);
            using (Pen mark = new Pen(LedgerUiTheme.TicketBg, Math.Max(1.2F, d * 0.10F)))
            {
                mark.StartCap = LineCap.Round;
                mark.EndCap = LineCap.Round;
                float cx = circle.X + circle.Width / 2F;
                graphics.DrawLine(mark, cx, circle.Top + d * 0.24F, cx, circle.Bottom - d * 0.24F);
                graphics.DrawLine(mark, circle.Left + d * 0.30F, circle.Top + d * 0.40F,
                    circle.Right - d * 0.30F, circle.Top + d * 0.40F);
                graphics.DrawLine(mark, circle.Left + d * 0.30F, circle.Top + d * 0.62F,
                    circle.Right - d * 0.30F, circle.Top + d * 0.62F);
            }
        }

        internal static TextFormatFlags AlignmentFlags(ContentAlignment alignment)
        {
            if (alignment == ContentAlignment.MiddleCenter || alignment == ContentAlignment.TopCenter ||
                alignment == ContentAlignment.BottomCenter)
                return TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            if (alignment == ContentAlignment.MiddleRight || alignment == ContentAlignment.TopRight ||
                alignment == ContentAlignment.BottomRight)
                return TextFormatFlags.Right | TextFormatFlags.VerticalCenter;
            return TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
        }

        internal static TextFormatFlags AlignmentFlags(DataGridViewContentAlignment alignment)
        {
            if (alignment == DataGridViewContentAlignment.MiddleCenter ||
                alignment == DataGridViewContentAlignment.TopCenter ||
                alignment == DataGridViewContentAlignment.BottomCenter)
                return TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            if (alignment == DataGridViewContentAlignment.MiddleRight ||
                alignment == DataGridViewContentAlignment.TopRight ||
                alignment == DataGridViewContentAlignment.BottomRight)
                return TextFormatFlags.Right | TextFormatFlags.VerticalCenter;
            return TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
        }
    }

    internal static class LedgerBackdrop
    {
        internal static void Paint(Graphics graphics, Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush background = new LinearGradientBrush(
                new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height + 1),
                Color.FromArgb(255, 249, 251), Color.FromArgb(255, 228, 238), 90F))
                graphics.FillRectangle(background, bounds);

            float width = bounds.Width;
            float height = bounds.Height;
            LedgerPaint.FillGlow(graphics, new RectangleF(bounds.Right - width * 0.55F, bounds.Top - height * 0.30F,
                width * 0.85F, height * 0.95F), Color.FromArgb(255, 150, 182), 82);
            LedgerPaint.FillGlow(graphics, new RectangleF(bounds.Left - width * 0.30F, bounds.Top + height * 0.35F,
                width * 0.75F, height * 0.9F), Color.FromArgb(140, 228, 212), 46);
            LedgerPaint.FillGlow(graphics, new RectangleF(bounds.Left + width * 0.22F, bounds.Top - height * 0.28F,
                width * 0.56F, height * 0.72F), Color.FromArgb(255, 226, 176), 40);

            // 海面气泡：位置按比例，随窗口大小自适应
            DrawBubble(graphics, bounds, 0.035F, 0.22F, 11F);
            DrawBubble(graphics, bounds, 0.975F, 0.34F, 16F);
            DrawBubble(graphics, bounds, 0.965F, 0.60F, 8F);
            DrawBubble(graphics, bounds, 0.045F, 0.72F, 14F);
            DrawBubble(graphics, bounds, 0.985F, 0.86F, 9F);
            LedgerPaint.DrawSparkle(graphics, bounds.Left + width * 0.02F, bounds.Top + height * 0.10F,
                Math.Max(4F, width * 0.006F), LedgerUiTheme.AccentStrong);
            LedgerPaint.DrawSparkle(graphics, bounds.Left + width * 0.975F, bounds.Top + height * 0.12F,
                Math.Max(3F, width * 0.0045F), LedgerUiTheme.Accent);
        }

        private static void DrawBubble(Graphics graphics, Rectangle bounds, float xRatio, float yRatio, float radius)
        {
            float x = bounds.Left + bounds.Width * xRatio;
            float y = bounds.Top + bounds.Height * yRatio;
            if (x < bounds.Left - radius || x > bounds.Right + radius || y < bounds.Top - radius || y > bounds.Bottom + radius)
                return;
            LedgerPaint.DrawBubble(graphics, x, y, radius, 80, 1.8F);
        }
    }

    internal enum LedgerCardVariant
    {
        Panel,
        Header,
        Ticket
    }

    internal sealed class LedgerCardPanel : Panel
    {
        private int _cornerRadius = 16;
        private LedgerCardVariant _variant = LedgerCardVariant.Panel;

        public LedgerCardPanel()
        {
            DoubleBuffered = true;
            BorderStyle = BorderStyle.None;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(1, value); UpdateRegion(); }
        }

        public LedgerCardVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateRegion();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 1 || Height <= 1)
                return;
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = Math.Max(4F, _cornerRadius);
            RectangleF outer = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);

            if (_variant == LedgerCardVariant.Ticket)
            {
                // 收成单两侧的票根缺口
                float notch = Math.Max(7F, Math.Min(11F, Height / 7F));
                using (SolidBrush cut = new SolidBrush(LedgerUiTheme.Surface))
                {
                    graphics.FillEllipse(cut, -notch, Height / 2F - notch, notch * 2F, notch * 2F);
                    graphics.FillEllipse(cut, Width - notch, Height / 2F - notch, notch * 2F, notch * 2F);
                }
                using (Pen pen = new Pen(LedgerPaint.Alpha(LedgerUiTheme.AccentStrong, 150), 1.6F))
                {
                    pen.LineJoin = LineJoin.Round;
                    using (GraphicsPath path = LedgerPaint.Rounded(outer, radius))
                        graphics.DrawPath(pen, path);
                }
                return;
            }

            if (_variant == LedgerCardVariant.Header)
            {
                using (Pen pen = new Pen(LedgerPaint.Alpha(LedgerUiTheme.AccentStrong, 145), 1.6F))
                {
                    pen.LineJoin = LineJoin.Round;
                    using (GraphicsPath path = LedgerPaint.Rounded(outer, radius))
                        graphics.DrawPath(pen, path);
                }
                using (Pen highlight = new Pen(Color.FromArgb(120, 255, 255, 255), 1F))
                using (GraphicsPath inner = LedgerPaint.Rounded(new RectangleF(2.5F, 2.5F, Width - 5F, Height - 5F),
                    Math.Max(2F, radius - 2F)))
                    graphics.DrawPath(highlight, inner);
                return;
            }

            using (Pen pen = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 110), 1.5F))
            {
                pen.LineJoin = LineJoin.Round;
                using (GraphicsPath path = LedgerPaint.Rounded(outer, radius))
                    graphics.DrawPath(pen, path);
            }
        }

        private void UpdateRegion()
        {
            LedgerUiTheme.ApplyRoundedRegion(this, _cornerRadius);
        }
    }

    internal sealed class LedgerTitleLabel : Label
    {
        private const string MarkText = "潜水艇";

        public LedgerTitleLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UseMnemonic = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            string text = Text ?? string.Empty;
            if (text.Length == 0)
                return;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int left = Padding.Left;
            int availableWidth = Math.Max(0, Width - Padding.Horizontal);
            TextFormatFlags measureFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Size fullSize = TextRenderer.MeasureText(text, Font, new Size(4096, 4096), measureFlags);
            int textHeight = fullSize.Height;
            int top = Math.Max(0, (Height - textHeight) / 2);

            int markIndex = text.IndexOf(MarkText, StringComparison.Ordinal);
            if (markIndex >= 0)
            {
                string prefix = text.Substring(0, markIndex);
                int prefixWidth = prefix.Length == 0 ? 0 : TextRenderer.MeasureText(prefix, Font,
                    new Size(4096, 4096), measureFlags).Width;
                int markWidth = TextRenderer.MeasureText(MarkText, Font, new Size(4096, 4096), measureFlags).Width;
                RectangleF highlight = new RectangleF(left + prefixWidth - 2F, top + textHeight * 0.54F,
                    markWidth + 4F, Math.Max(4F, textHeight * 0.40F));
                using (GraphicsPath path = LedgerPaint.Rounded(highlight, Math.Max(3F, textHeight * 0.16F)))
                using (SolidBrush brush = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Accent, 105)))
                    graphics.FillPath(brush, path);
            }

            TextRenderer.DrawText(graphics, text, Font, new Rectangle(left, 0, Math.Max(1, availableWidth), Height),
                ForeColor, measureFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class LedgerPillLabel : Label
    {
        public LedgerPillLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UseMnemonic = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            string text = Text ?? string.Empty;
            if (text.Length == 0)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Size textSize = TextRenderer.MeasureText(text, Font);
            int height = Math.Min(Math.Max(22, Font.Height + 10), Math.Max(20, Height - 4));
            int width = Math.Min(Width - 2, textSize.Width + 34);
            RectangleF pill = new RectangleF(Width - width - 2F, (Height - height) / 2F, width, height);
            using (GraphicsPath path = LedgerPaint.Rounded(pill, height / 2F))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Field))
                    graphics.FillPath(fill, path);
                using (Pen pen = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 135), 1.4F))
                    graphics.DrawPath(pen, path);
            }
            float centerY = pill.Top + pill.Height / 2F;
            using (SolidBrush dot = new SolidBrush(LedgerUiTheme.Success))
                graphics.FillEllipse(dot, pill.Left + 11F, centerY - 3.2F, 6.4F, 6.4F);
            Rectangle textBounds = new Rectangle((int)pill.Left + 23, (int)pill.Top,
                Math.Max(0, (int)pill.Width - 30), (int)pill.Height);
            TextRenderer.DrawText(graphics, text, Font, textBounds, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class LedgerMetricLabel : Label
    {
        private Font _captionFont;
        private Font _valueFont;
        private string _caption = string.Empty;
        private string _value = string.Empty;
        private Color _valueColor = LedgerUiTheme.Text;

        public LedgerMetricLabel()
        {
            DoubleBuffered = true;
            _captionFont = LedgerFonts.Body(7.8F, FontStyle.Bold);
            _valueFont = LedgerFonts.Body(11F, FontStyle.Bold);
        }

        public bool ShowDivider { get; set; }

        public Font ValueFont
        {
            get { return _valueFont; }
            set
            {
                if (value == null || ReferenceEquals(value, _valueFont))
                    return;
                Font previous = _valueFont;
                _valueFont = value;
                if (previous != null)
                    previous.Dispose();
                Invalidate();
            }
        }

        public void SetMetric(string caption, string value, Color valueColor)
        {
            _caption = caption ?? string.Empty;
            _value = value ?? string.Empty;
            _valueColor = valueColor;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (ShowDivider)
            {
                using (Pen divider = new Pen(LedgerPaint.Alpha(LedgerUiTheme.AccentStrong, 95), 1.3F))
                {
                    divider.DashStyle = DashStyle.Dash;
                    divider.DashPattern = new float[] { 3F, 2.6F };
                    float x = Padding.Left - 7F;
                    graphics.DrawLine(divider, x, Padding.Top + 2F, x, Height - Padding.Bottom - 2F);
                }
            }

            int width = Math.Max(0, ClientSize.Width - Padding.Horizontal);
            if (_caption.Length == 0)
            {
                TextRenderer.DrawText(graphics, Text, Font,
                    new Rectangle(Padding.Left, 0, width, ClientSize.Height), ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }

            int captionHeight = Math.Max(15, _captionFont.Height + 1);
            captionHeight = Math.Min(captionHeight, Math.Max(15, ClientSize.Height - Padding.Vertical - 4));
            Rectangle captionBounds = new Rectangle(Padding.Left, Padding.Top, width, captionHeight);
            Rectangle valueBounds = new Rectangle(Padding.Left, captionBounds.Bottom, width,
                Math.Max(0, ClientSize.Height - Padding.Bottom - captionBounds.Bottom));
            TextRenderer.DrawText(graphics, _caption, _captionFont, captionBounds, LedgerUiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(graphics, _value, _valueFont, valueBounds, _valueColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_captionFont != null)
                    _captionFont.Dispose();
                if (_valueFont != null)
                    _valueFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class LedgerEmptyStateLabel : Label
    {
        public LedgerEmptyStateLabel()
        {
            DoubleBuffered = true;
            UseMnemonic = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int art = Math.Min(Width - 24, Math.Max(84, (int)(Height * 0.50F)));
            art = Math.Min(art, 150);
            Rectangle artBounds = new Rectangle((Width - art) / 2, Math.Max(4, (int)(Height * 0.08F)), art, (int)(art * 0.78F));
            LedgerMark.DrawSleepingMascot(graphics, artBounds);

            string title = "海底静悄悄的";
            string description = "还没有收艇记录，收到潜水艇后物品与估值会显示在这里。";
            string full = Text ?? string.Empty;
            int split = full.IndexOf("\r\n", StringComparison.Ordinal);
            if (split > 0)
            {
                title = full.Substring(0, split);
                description = full.Substring(split + 2);
            }
            else if (full.Length > 0)
            {
                title = full;
            }

            int y = artBounds.Bottom + 6;
            int titleHeight = 26;
            if (y + titleHeight < Height)
            {
                using (Font titleFont = LedgerFonts.Display(12F))
                    TextRenderer.DrawText(graphics, title, titleFont,
                        new Rectangle(8, y, Width - 16, titleHeight), LedgerUiTheme.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
            int descTop = y + titleHeight + 2;
            if (descTop < Height)
            {
                using (Font descFont = LedgerFonts.Body(8.5F, FontStyle.Regular))
                    TextRenderer.DrawText(graphics, description, descFont,
                        new Rectangle(14, descTop, Math.Max(0, Width - 28), Math.Max(0, Height - descTop - 4)),
                        LedgerUiTheme.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class LedgerCheckBox : CheckBox
    {
        private bool _hover;

        public LedgerCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UseVisualStyleBackColor = false;
            UseMnemonic = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 2 || Height <= 2)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            bool on = Checked;
            RectangleF card = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);
            float cardRadius = Math.Min(12F, card.Height / 2.4F);

            Color cardFill = on
                ? LedgerPaint.Mix(LedgerUiTheme.Surface, LedgerUiTheme.Accent, 0.13F)
                : LedgerUiTheme.SwitchBg;
            if (_hover && Enabled)
                cardFill = on
                    ? LedgerPaint.Mix(LedgerUiTheme.Surface, LedgerUiTheme.Accent, 0.20F)
                    : LedgerUiTheme.Hover;
            Color cardBorder = on
                ? LedgerPaint.Alpha(LedgerUiTheme.Accent, 165)
                : (_hover && Enabled ? LedgerPaint.Alpha(LedgerUiTheme.Accent, 115) : LedgerUiTheme.Stroke);
            if (!Enabled)
                cardFill = LedgerPaint.Mix(LedgerUiTheme.SwitchBg, LedgerUiTheme.SurfaceAlt, 0.5F);

            using (GraphicsPath path = LedgerPaint.Rounded(card, cardRadius))
            {
                using (SolidBrush fill = new SolidBrush(cardFill))
                    graphics.FillPath(fill, path);
                using (Pen pen = new Pen(cardBorder, 1.5F))
                    graphics.DrawPath(pen, path);
            }

            // 胶囊开关
            float trackHeight = Math.Min(18F, Math.Max(14F, Height - 14F));
            float trackWidth = Math.Max(28F, trackHeight * 1.75F);
            RectangleF track = new RectangleF(9F, (Height - trackHeight) / 2F, trackWidth, trackHeight);
            Color trackFill = on
                ? LedgerUiTheme.Accent
                : Color.FromArgb(244, 213, 223);
            using (GraphicsPath trackPath = LedgerPaint.Rounded(track, trackHeight / 2F))
            {
                using (SolidBrush fill = new SolidBrush(trackFill))
                    graphics.FillPath(fill, trackPath);
                using (Pen pen = new Pen(on ? LedgerUiTheme.AccentPressed : LedgerUiTheme.Stroke, 1.4F))
                    graphics.DrawPath(pen, trackPath);
            }
            float knob = trackHeight - 6F;
            float knobX = on ? track.Right - knob - 3F : track.Left + 3F;
            using (SolidBrush knobBrush = new SolidBrush(LedgerUiTheme.Surface))
                graphics.FillEllipse(knobBrush, knobX, track.Top + 3F, knob, knob);

            int textLeft = (int)Math.Ceiling(track.Right + 8F);
            Rectangle textBounds = new Rectangle(textLeft, 0, Math.Max(0, Width - textLeft - 6), Height);
            Color textColor = Enabled ? ForeColor : LedgerUiTheme.Muted;
            TextRenderer.DrawText(graphics, Text, Font, textBounds, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (Focused && ShowKeyboardCues)
            {
                using (Pen focus = new Pen(LedgerUiTheme.AccentStrong, 1.4F))
                {
                    focus.DashStyle = DashStyle.Dash;
                    focus.DashPattern = new float[] { 2.5F, 2F };
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(
                        new RectangleF(2F, 2F, Width - 4F, Height - 4F), Math.Max(3F, cardRadius - 2F)))
                        graphics.DrawPath(focus, focusPath);
                }
            }
        }
    }

    internal sealed class LedgerButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public LedgerButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
        }

        public bool Primary { get; set; }
        public bool ShowChevron { get; set; }
        public bool ChevronExpanded { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
                _pressed = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 2 || Height <= 2)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            float edge = Math.Max(2F, Math.Min(4F, Height / 9F));
            float pressShift = _pressed && Enabled ? 2F : 0F;
            float edgeHeight = _pressed && Enabled ? Math.Max(1F, edge - 2F) : edge;
            RectangleF outer = new RectangleF(0.6F, 0.6F + pressShift, Width - 1.2F, Height - 1.4F - pressShift);
            float radius = Math.Max(4F, outer.Height / 2F);

            Color bodyTop;
            Color bodyBottom;
            Color edgeColor;
            Color borderColor;
            Color textColor;

            if (Primary)
            {
                bodyTop = LedgerUiTheme.AccentHover;
                bodyBottom = LedgerUiTheme.Accent;
                edgeColor = LedgerUiTheme.AccentOutline;
                borderColor = LedgerUiTheme.Ink;
                textColor = LedgerUiTheme.PrimaryText;
                if (_hover)
                {
                    bodyTop = Color.FromArgb(255, 158, 184);
                    bodyBottom = Color.FromArgb(242, 111, 148);
                }
                if (_pressed)
                {
                    bodyTop = LedgerUiTheme.Accent;
                    bodyBottom = LedgerUiTheme.AccentPressed;
                }
            }
            else
            {
                bodyTop = Color.FromArgb(255, 255, 255);
                bodyBottom = Color.FromArgb(255, 240, 245);
                edgeColor = Color.FromArgb(232, 166, 186);
                borderColor = LedgerUiTheme.Ink;
                textColor = LedgerUiTheme.Text;
                if (_hover)
                {
                    bodyTop = Color.FromArgb(255, 246, 249);
                    bodyBottom = Color.FromArgb(255, 225, 235);
                }
                if (_pressed)
                {
                    bodyTop = Color.FromArgb(255, 225, 235);
                    bodyBottom = Color.FromArgb(255, 211, 224);
                }
            }

            if (!Enabled)
            {
                bodyTop = Color.FromArgb(255, 248, 250);
                bodyBottom = Color.FromArgb(255, 240, 244);
                edgeColor = LedgerUiTheme.Stroke;
                borderColor = LedgerUiTheme.Stroke;
                textColor = LedgerUiTheme.Muted;
            }

            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (SolidBrush edgeBrush = new SolidBrush(edgeColor))
                graphics.FillPath(edgeBrush, fullPath);

            RectangleF body = new RectangleF(outer.X, outer.Y, outer.Width, Math.Max(2F, outer.Height - edgeHeight));
            LedgerPaint.FillRoundGradient(graphics, body, Math.Max(2F, body.Height / 2F), bodyTop, bodyBottom);

            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (Pen border = new Pen(borderColor, 1.6F))
                graphics.DrawPath(border, fullPath);

            Rectangle textBounds = new Rectangle(4, (int)Math.Round(pressShift), Width - 8,
                Math.Max(1, (int)Math.Round(body.Height)));
            if (ShowChevron)
            {
                textBounds = new Rectangle(4, (int)Math.Round(pressShift), Width - 28, Math.Max(1, (int)Math.Round(body.Height)));
            }
            TextRenderer.DrawText(graphics, Text, Font, textBounds, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (ShowChevron)
            {
                float cx = Width - 15F;
                float cy = body.Top + body.Height / 2F;
                float size = Math.Max(3.5F, Math.Min(5F, body.Height * 0.16F));
                PointF[] chevron;
                if (ChevronExpanded)
                    chevron = new PointF[] { new PointF(cx - size, cy + size * 0.55F), new PointF(cx, cy - size * 0.55F), new PointF(cx + size, cy + size * 0.55F) };
                else
                    chevron = new PointF[] { new PointF(cx - size, cy - size * 0.55F), new PointF(cx, cy + size * 0.55F), new PointF(cx + size, cy - size * 0.55F) };
                using (Pen chevronPen = new Pen(textColor, 1.8F))
                {
                    chevronPen.StartCap = LineCap.Round;
                    chevronPen.EndCap = LineCap.Round;
                    chevronPen.LineJoin = LineJoin.Round;
                    graphics.DrawLines(chevronPen, chevron);
                }
            }

            if (Focused && ShowKeyboardCues)
            {
                using (Pen focus = new Pen(LedgerUiTheme.AccentStrong, 1.4F))
                {
                    focus.DashStyle = DashStyle.Dash;
                    focus.DashPattern = new float[] { 2.5F, 2F };
                    RectangleF focusRect = new RectangleF(body.X + 3F, body.Y + 3F,
                        Math.Max(2F, body.Width - 6F), Math.Max(2F, body.Height - 6F));
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(focusRect, Math.Max(2F, focusRect.Height / 2F)))
                        graphics.DrawPath(focus, focusPath);
                }
            }
        }
    }

    /// <summary>粉白胶囊双段切换：明细 / 看板。</summary>
    public sealed class LedgerViewTabs : Control
    {
        private static readonly string[] TabLabels = { "明细", "看板" };
        private int _selectedIndex;
        private int _hoverIndex = -1;

        public LedgerViewTabs()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = LedgerUiTheme.Surface;
            Font = LedgerFonts.Display(9.5F);
            AccessibleRole = AccessibleRole.PageTabList;
            AccessibleName = "视图切换：收艇明细 / 收益看板";
        }

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = value < 0 ? 0 : (value > TabLabels.Length - 1 ? TabLabels.Length - 1 : value);
                if (clamped == _selectedIndex)
                    return;
                _selectedIndex = clamped;
                Invalidate();
                EventHandler handler = SelectedIndexChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        private int IndexAt(int x)
        {
            return x < Width / 2 ? 0 : 1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hover = IndexAt(e.X);
            if (hover != _hoverIndex)
            {
                _hoverIndex = hover;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled)
                return;
            Focus();
            SelectedIndex = IndexAt(e.X);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left)
            {
                SelectedIndex = SelectedIndex - 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                SelectedIndex = SelectedIndex + 1;
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 6 || Height <= 6)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF track = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);
            float radius = Math.Max(4F, track.Height / 2F);
            using (GraphicsPath path = LedgerPaint.Rounded(track, radius))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.SwitchBg))
                    graphics.FillPath(fill, path);
                using (Pen pen = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 140), 1.4F))
                    graphics.DrawPath(pen, path);
            }

            float half = Width / 2F;
            for (int index = 0; index < TabLabels.Length; index++)
            {
                RectangleF segment = new RectangleF(
                    index == 0 ? 2F : half + 1F, 2F, Math.Max(2F, half - 3F), Math.Max(2F, Height - 4F));
                bool selected = index == _selectedIndex;
                bool hovered = Enabled && index == _hoverIndex && !selected;
                float segmentRadius = Math.Max(3F, segment.Height / 2F);
                if (selected)
                {
                    using (GraphicsPath segmentPath = LedgerPaint.Rounded(segment, segmentRadius))
                    {
                        using (LinearGradientBrush fill = new LinearGradientBrush(
                            new RectangleF(segment.X, segment.Y, Math.Max(1F, segment.Width), segment.Height + 1F),
                            LedgerUiTheme.AccentHover, LedgerUiTheme.Accent, LinearGradientMode.Vertical))
                            graphics.FillPath(fill, segmentPath);
                        using (Pen border = new Pen(LedgerUiTheme.Ink, 1.2F))
                            graphics.DrawPath(border, segmentPath);
                    }
                }
                else if (hovered)
                {
                    using (GraphicsPath segmentPath = LedgerPaint.Rounded(segment, segmentRadius))
                    using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Hover))
                        graphics.FillPath(fill, segmentPath);
                }

                Color textColor = !Enabled
                    ? LedgerUiTheme.Muted
                    : (selected ? LedgerUiTheme.PrimaryText : LedgerUiTheme.Text);
                Rectangle textBounds = new Rectangle((int)Math.Floor(segment.X), (int)Math.Floor(segment.Y),
                    (int)Math.Ceiling(segment.Width), (int)Math.Ceiling(segment.Height));
                TextRenderer.DrawText(graphics, TabLabels[index], Font, textBounds, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            if (Focused && ShowKeyboardCues)
            {
                using (Pen focus = new Pen(LedgerUiTheme.AccentStrong, 1.4F))
                {
                    focus.DashStyle = DashStyle.Dash;
                    focus.DashPattern = new float[] { 2.5F, 2F };
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(
                        new RectangleF(2.5F, 2.5F, Math.Max(1F, Width - 5F), Math.Max(1F, Height - 5F)),
                        Math.Max(2F, radius - 2F)))
                        graphics.DrawPath(focus, focusPath);
                }
            }
        }
    }

    internal sealed class LedgerMark : Control
    {
        public LedgerMark()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawMark(e.Graphics, ClientRectangle);
        }

        internal static void DrawMark(Graphics graphics, Rectangle bounds)
        {
            if (bounds.Width <= 6 || bounds.Height <= 6)
                return;
            float size = Math.Max(12F, Math.Min(bounds.Width, bounds.Height));
            RectangleF box = new RectangleF(bounds.Left + (bounds.Width - size) / 2F,
                bounds.Top + (bounds.Height - size) / 2F, size, size);
            DrawMascot(graphics, box);
        }

        internal static void DrawMascot(Graphics graphics, RectangleF box)
        {
            float u = Math.Min(box.Width, box.Height) / 100F;
            if (u <= 0F)
                return;
            float cx = box.Left + box.Width / 2F;
            float cy = box.Top + box.Height / 2F;
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 柔粉光晕
            LedgerPaint.FillGlow(graphics, new RectangleF(cx - 52F * u, cy - 46F * u, 104F * u, 96F * u), LedgerUiTheme.Accent, 38);

            // 气泡
            LedgerPaint.DrawBubble(graphics, cx - 40F * u, cy + 10F * u, 5.2F * u, 170, Math.Max(1.1F, 1.9F * u));
            LedgerPaint.DrawBubble(graphics, cx - 45F * u, cy - 1F * u, 3.2F * u, 150, Math.Max(1F, 1.7F * u));
            LedgerPaint.DrawBubble(graphics, cx + 44F * u, cy - 10F * u, 4.2F * u, 190, Math.Max(1.1F, 1.9F * u));
            LedgerPaint.DrawBubble(graphics, cx + 48F * u, cy - 21F * u, 2.6F * u, 170, Math.Max(1F, 1.6F * u));

            // 尾鳍
            using (SolidBrush coral = new SolidBrush(LedgerUiTheme.Accent))
            using (SolidBrush coralDark = new SolidBrush(LedgerUiTheme.AccentPressed))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.4F, 3.8F * u)))
            {
                ink.LineJoin = LineJoin.Round;
                PointF[] topFin = new PointF[]
                {
                    new PointF(cx - 22F * u, cy - 9F * u),
                    new PointF(cx - 32F * u, cy - 29F * u),
                    new PointF(cx - 10F * u, cy - 13F * u)
                };
                PointF[] bottomFin = new PointF[]
                {
                    new PointF(cx - 22F * u, cy + 10F * u),
                    new PointF(cx - 32F * u, cy + 30F * u),
                    new PointF(cx - 10F * u, cy + 15F * u)
                };
                graphics.FillPolygon(coral, topFin);
                graphics.DrawPolygon(ink, topFin);
                graphics.FillPolygon(coralDark, bottomFin);
                graphics.DrawPolygon(ink, bottomFin);
            }

            // 螺旋桨
            using (SolidBrush gold = new SolidBrush(LedgerUiTheme.Gold))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.2F, 3.2F * u)))
            {
                graphics.FillEllipse(gold, cx - 42F * u, cy - 6F * u, 7F * u, 12F * u);
                graphics.DrawEllipse(ink, cx - 42F * u, cy - 6F * u, 7F * u, 12F * u);
                graphics.FillEllipse(gold, cx - 42F * u, cy + 6F * u, 7F * u, 12F * u);
                graphics.DrawEllipse(ink, cx - 42F * u, cy + 6F * u, 7F * u, 12F * u);
                graphics.FillEllipse(gold, cx - 36F * u, cy - 4F * u, 8F * u, 8F * u);
                graphics.DrawEllipse(ink, cx - 36F * u, cy - 4F * u, 8F * u, 8F * u);
            }

            // 指挥塔
            RectangleF tower = new RectangleF(cx - 6F * u, cy - 19F * u, 20F * u, 12F * u);
            using (GraphicsPath towerPath = LedgerPaint.Rounded(tower, 5F * u))
            using (SolidBrush towerFill = new SolidBrush(Color.FromArgb(255, 248, 250)))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.3F, 3.6F * u)))
            {
                graphics.FillPath(towerFill, towerPath);
                graphics.DrawPath(ink, towerPath);
            }

            // 艇身
            RectangleF hull = new RectangleF(cx - 32F * u, cy - 11F * u, 64F * u, 38F * u);
            using (GraphicsPath hullPath = LedgerPaint.Rounded(hull, 19F * u))
            {
                using (LinearGradientBrush hullFill = new LinearGradientBrush(
                    new RectangleF(hull.X, hull.Y, hull.Width, hull.Height + 1F),
                    Color.FromArgb(255, 253, 254), Color.FromArgb(255, 216, 228), LinearGradientMode.Vertical))
                    graphics.FillPath(hullFill, hullPath);

                GraphicsState clipState = graphics.Save();
                graphics.SetClip(hullPath, CombineMode.Intersect);
                using (SolidBrush nose = new SolidBrush(Color.FromArgb(255, 170, 192)))
                {
                    graphics.FillEllipse(nose, cx + 15F * u, cy - 12F * u, 46F * u, 42F * u);
                }
                using (SolidBrush belly = new SolidBrush(Color.FromArgb(70, 255, 158, 188)))
                {
                    graphics.FillEllipse(belly, cx - 34F * u, cy + 8F * u, 70F * u, 26F * u);
                }
                graphics.Restore(clipState);

                using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.5F, 4.2F * u)))
                    graphics.DrawPath(ink, hullPath);
            }

            // 天线与绒球
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.3F, 3.4F * u)))
            {
                ink.StartCap = LineCap.Round;
                ink.EndCap = LineCap.Round;
                graphics.DrawLine(ink, cx + 2F * u, cy - 18F * u, cx + 1F * u, cy - 27F * u);
            }
            using (SolidBrush gold = new SolidBrush(LedgerUiTheme.AccentStrong))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.1F, 2.6F * u)))
            {
                graphics.FillEllipse(gold, cx - 0.6F * u, cy - 24.6F * u, 5.2F * u, 5.2F * u);
                graphics.DrawEllipse(ink, cx - 0.6F * u, cy - 24.6F * u, 5.2F * u, 5.2F * u);
            }
            using (SolidBrush coral = new SolidBrush(LedgerUiTheme.Accent))
            using (SolidBrush shine = new SolidBrush(Color.FromArgb(255, 205, 219)))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.4F, 3.4F * u)))
            {
                graphics.FillEllipse(coral, cx - 7.5F * u, cy - 41.5F * u, 17F * u, 17F * u);
                graphics.DrawEllipse(ink, cx - 7.5F * u, cy - 41.5F * u, 17F * u, 17F * u);
                graphics.FillEllipse(shine, cx - 3.6F * u, cy - 37.6F * u, 4.8F * u, 4.8F * u);
            }

            // 舷窗
            using (SolidBrush gold = new SolidBrush(LedgerUiTheme.Gold))
            using (SolidBrush mint = new SolidBrush(LedgerUiTheme.Success))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.2F, 3F * u)))
            {
                graphics.FillEllipse(gold, cx - 24.5F * u, cy - 6.5F * u, 17F * u, 17F * u);
                graphics.DrawEllipse(ink, cx - 24.5F * u, cy - 6.5F * u, 17F * u, 17F * u);
                graphics.FillEllipse(mint, cx - 20.5F * u, cy - 2.5F * u, 9F * u, 9F * u);
                graphics.DrawEllipse(ink, cx - 20.5F * u, cy - 2.5F * u, 9F * u, 9F * u);
            }

            // 表情
            using (SolidBrush ink = new SolidBrush(LedgerUiTheme.Ink))
            using (SolidBrush white = new SolidBrush(Color.White))
            using (SolidBrush blush = new SolidBrush(Color.FromArgb(158, 255, 127, 142)))
            {
                graphics.FillEllipse(ink, cx - 3.4F * u, cy - 6.4F * u, 7F * u, 9F * u);
                graphics.FillEllipse(ink, cx + 10.6F * u, cy - 6.4F * u, 7F * u, 9F * u);
                graphics.FillEllipse(white, cx - 1.2F * u, cy - 4.6F * u, 2.9F * u, 2.9F * u);
                graphics.FillEllipse(white, cx + 12.8F * u, cy - 4.6F * u, 2.9F * u, 2.9F * u);
                graphics.FillEllipse(blush, cx - 8.8F * u, cy + 5.2F * u, 7F * u, 4.2F * u);
                graphics.FillEllipse(blush, cx + 17.2F * u, cy + 5.2F * u, 6F * u, 4F * u);
            }
            using (Pen smile = new Pen(LedgerUiTheme.Ink, Math.Max(1.2F, 2.8F * u)))
            {
                smile.StartCap = LineCap.Round;
                smile.EndCap = LineCap.Round;
                graphics.DrawBezier(smile,
                    cx + 2.6F * u, cy + 6.2F * u,
                    cx + 5.6F * u, cy + 9.8F * u,
                    cx + 8.8F * u, cy + 9.8F * u,
                    cx + 11.8F * u, cy + 6.2F * u);
            }

            LedgerPaint.DrawSparkle(graphics, cx - 38F * u, cy - 35F * u, 5.2F * u, LedgerUiTheme.AccentStrong);
            graphics.Restore(state);
        }

        internal static void DrawSleepingMascot(Graphics graphics, RectangleF box)
        {
            if (box.Width <= 20F || box.Height <= 16F)
                return;
            float u = Math.Min(box.Width / 100F, box.Height / 78F);
            float cx = box.Left + box.Width / 2F;
            float cy = box.Top + box.Height / 2F + 4F * u;
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 柔粉光晕
            LedgerPaint.FillGlow(graphics, new RectangleF(cx - 46F * u, cy - 44F * u, 92F * u, 88F * u), LedgerUiTheme.Accent, 36);

            // 海水波纹
            using (Pen wave = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Success, 140), Math.Max(1.3F, 2.4F * u)))
            {
                wave.StartCap = LineCap.Round;
                wave.EndCap = LineCap.Round;
                graphics.DrawBezier(wave,
                    cx - 42F * u, cy + 32F * u,
                    cx - 28F * u, cy + 25F * u,
                    cx - 14F * u, cy + 39F * u,
                    cx, cy + 32F * u);
                graphics.DrawBezier(wave,
                    cx, cy + 32F * u,
                    cx + 14F * u, cy + 25F * u,
                    cx + 28F * u, cy + 39F * u,
                    cx + 42F * u, cy + 32F * u);
            }

            // z z Z
            using (Pen zPen = new Pen(LedgerUiTheme.AccentStrong, Math.Max(1.4F, 2.5F * u)))
            {
                zPen.StartCap = LineCap.Round;
                zPen.EndCap = LineCap.Round;
                zPen.LineJoin = LineJoin.Round;
                DrawZ(graphics, zPen, cx + 22F * u, cy - 31F * u, 6F * u);
                DrawZ(graphics, zPen, cx + 31F * u, cy - 39F * u, 8F * u);
                DrawZ(graphics, zPen, cx + 42F * u, cy - 49F * u, 10.5F * u);
            }

            // 泡泡
            LedgerPaint.DrawBubble(graphics, cx + 40F * u, cy + 2F * u, 4.4F * u, 175, Math.Max(1.1F, 1.8F * u));
            LedgerPaint.DrawBubble(graphics, cx + 47F * u, cy - 10F * u, 2.8F * u, 150, Math.Max(1F, 1.6F * u));

            // 尾鳍
            using (SolidBrush coral = new SolidBrush(LedgerUiTheme.Accent))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.4F, 3.6F * u)))
            {
                ink.LineJoin = LineJoin.Round;
                PointF[] fin = new PointF[]
                {
                    new PointF(cx - 24F * u, cy - 8F * u),
                    new PointF(cx - 35F * u, cy - 26F * u),
                    new PointF(cx - 13F * u, cy - 12F * u)
                };
                graphics.FillPolygon(coral, fin);
                graphics.DrawPolygon(ink, fin);
            }

            // 指挥塔
            RectangleF tower = new RectangleF(cx - 6F * u, cy - 19F * u, 20F * u, 12F * u);
            using (GraphicsPath towerPath = LedgerPaint.Rounded(tower, 5F * u))
            using (SolidBrush towerFill = new SolidBrush(Color.FromArgb(255, 248, 250)))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.3F, 3.4F * u)))
            {
                graphics.FillPath(towerFill, towerPath);
                graphics.DrawPath(ink, towerPath);
            }

            // 垂下来的天线与绒球
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.3F, 3.1F * u)))
            {
                ink.StartCap = LineCap.Round;
                ink.EndCap = LineCap.Round;
                graphics.DrawBezier(ink,
                    cx + 2F * u, cy - 18F * u,
                    cx + 4F * u, cy - 27F * u,
                    cx + 12F * u, cy - 27F * u,
                    cx + 17F * u, cy - 22F * u);
            }
            using (SolidBrush coral = new SolidBrush(LedgerUiTheme.Accent))
            using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.3F, 3.1F * u)))
            {
                graphics.FillEllipse(coral, cx + 14F * u, cy - 29.5F * u, 14F * u, 14F * u);
                graphics.DrawEllipse(ink, cx + 14F * u, cy - 29.5F * u, 14F * u, 14F * u);
            }

            // 艇身
            RectangleF hull = new RectangleF(cx - 34F * u, cy - 9F * u, 64F * u, 36F * u);
            using (GraphicsPath hullPath = LedgerPaint.Rounded(hull, 18F * u))
            {
                using (LinearGradientBrush hullFill = new LinearGradientBrush(
                    new RectangleF(hull.X, hull.Y, hull.Width, hull.Height + 1F),
                    Color.FromArgb(255, 253, 254), Color.FromArgb(255, 216, 228), LinearGradientMode.Vertical))
                    graphics.FillPath(hullFill, hullPath);
                GraphicsState clipState = graphics.Save();
                graphics.SetClip(hullPath, CombineMode.Intersect);
                using (SolidBrush nose = new SolidBrush(Color.FromArgb(255, 170, 192)))
                    graphics.FillEllipse(nose, cx + 15F * u, cy - 10F * u, 46F * u, 40F * u);
                graphics.Restore(clipState);
                using (Pen ink = new Pen(LedgerUiTheme.Ink, Math.Max(1.5F, 4F * u)))
                    graphics.DrawPath(ink, hullPath);
            }

            // 睡脸
            using (Pen eye = new Pen(LedgerUiTheme.Ink, Math.Max(1.3F, 2.6F * u)))
            {
                eye.StartCap = LineCap.Round;
                eye.EndCap = LineCap.Round;
                graphics.DrawArc(eye, cx - 1F * u, cy - 4.5F * u, 9F * u, 6.5F * u, 20F, 140F);
                graphics.DrawArc(eye, cx + 11F * u, cy - 4.5F * u, 9F * u, 6.5F * u, 20F, 140F);
            }
            using (SolidBrush blush = new SolidBrush(Color.FromArgb(150, 255, 127, 142)))
            {
                graphics.FillEllipse(blush, cx - 6F * u, cy + 4F * u, 7F * u, 4F * u);
                graphics.FillEllipse(blush, cx + 17F * u, cy + 4F * u, 6.5F * u, 4F * u);
            }
            using (SolidBrush ink = new SolidBrush(LedgerUiTheme.Ink))
                graphics.FillEllipse(ink, cx + 6.2F * u, cy + 5.2F * u, 3.2F * u, 3.2F * u);

            graphics.Restore(state);
        }

        private static void DrawZ(Graphics graphics, Pen pen, float left, float top, float size)
        {
            graphics.DrawLines(pen, new PointF[]
            {
                new PointF(left, top),
                new PointF(left + size, top),
                new PointF(left, top + size),
                new PointF(left + size, top + size)
            });
        }
    }

    /// <summary>自绘日期选择框：粉白主题的白色输入框，点击弹出月历。</summary>
    public sealed class LedgerDatePicker : Control
    {
        private DateTime _value = DateTime.Today;
        private bool _hover;
        private Form _popup;
        private MonthCalendar _calendar;

        public event EventHandler ValueChanged;

        public LedgerDatePicker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = LedgerUiTheme.Field;
            ForeColor = LedgerUiTheme.Text;
            Font = LedgerFonts.Body(9F, FontStyle.Regular);
            AccessibleRole = AccessibleRole.ComboBox;
        }

        public DateTime Value
        {
            get { return _value; }
            set
            {
                _value = value;
                if (_calendar != null && !_calendar.IsDisposed)
                    _calendar.SetDate(_value.Date);
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            Focus();
            if (_popup != null)
                ClosePopup();
            else
                OpenPopup();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.F4 || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                if (_popup == null)
                    OpenPopup();
            }
            else if (e.KeyCode == Keys.Escape && _popup != null)
            {
                e.Handled = true;
                ClosePopup();
            }
            else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                int delta = e.KeyCode == Keys.Left ? -1 : 1;
                Value = _value.Date.AddDays(delta);
                e.Handled = true;
            }
        }

        internal void ClosePopup()
        {
            if (_popup == null)
                return;
            Form popup = _popup;
            _popup = null;
            _calendar = null;
            try
            {
                popup.Hide();
                popup.Dispose();
            }
            catch
            {
            }
        }

        private void OpenPopup()
        {
            if (_popup != null || !IsHandleCreated)
                return;
            Form popup = new Form();
            popup.FormBorderStyle = FormBorderStyle.None;
            popup.ShowInTaskbar = false;
            popup.StartPosition = FormStartPosition.Manual;
            popup.BackColor = LedgerUiTheme.AccentStrong;
            popup.Padding = new Padding(0);

            MonthCalendar calendar = new MonthCalendar();
            calendar.MaxSelectionCount = 1;
            calendar.BackColor = LedgerUiTheme.Field;
            calendar.ForeColor = LedgerUiTheme.Text;
            calendar.TitleBackColor = LedgerUiTheme.Accent;
            calendar.TitleForeColor = Color.White;
            calendar.TrailingForeColor = LedgerUiTheme.Muted;
            calendar.SetDate(_value.Date);
            calendar.Location = new Point(2, 2);
            calendar.DateSelected += delegate
            {
                DateTime picked = calendar.SelectionStart.Date;
                ClosePopup();
                Value = picked;
            };
            calendar.KeyDown += delegate(object sender, KeyEventArgs args)
            {
                if (args.KeyCode == Keys.Escape)
                {
                    args.Handled = true;
                    ClosePopup();
                }
            };
            popup.Controls.Add(calendar);
            popup.Deactivate += delegate { ClosePopup(); };
            popup.Shown += delegate { calendar.Focus(); };
            Size calendarSize = calendar.PreferredSize;
            popup.ClientSize = new Size(calendarSize.Width + 4, calendarSize.Height + 4);

            Point anchor = PointToScreen(new Point(0, Height + 2));
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int x = Math.Max(area.Left, Math.Min(anchor.X, area.Right - popup.Width));
            int y = anchor.Y;
            if (y + popup.Height > area.Bottom)
                y = PointToScreen(new Point(0, 0)).Y - popup.Height - 2;
            popup.Location = new Point(x, Math.Max(area.Top, y));
            _popup = popup;
            _calendar = calendar;
            popup.Show(this);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 2 || Height <= 2)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);
            float radius = Math.Min(10F, rect.Height / 2F);
            bool focused = Focused;
            using (GraphicsPath path = LedgerPaint.Rounded(rect, radius))
            {
                using (SolidBrush fill = new SolidBrush(Enabled ? LedgerUiTheme.Field : LedgerUiTheme.SurfaceAlt))
                    graphics.FillPath(fill, path);
                Color border = focused
                    ? LedgerUiTheme.AccentStrong
                    : (_hover && Enabled ? LedgerPaint.Mix(LedgerUiTheme.Stroke, LedgerUiTheme.Accent, 0.5F) : LedgerUiTheme.Stroke);
                using (Pen pen = new Pen(border, focused ? 1.8F : 1.5F))
                    graphics.DrawPath(pen, path);
            }

            float iconWidth = 14F;
            float iconHeight = 13F;
            RectangleF icon = new RectangleF(Width - iconWidth - 10F, (Height - iconHeight) / 2F, iconWidth, iconHeight);
            Color iconColor = Enabled ? LedgerUiTheme.Accent : LedgerUiTheme.Muted;
            using (Pen pen = new Pen(iconColor, 1.6F))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                using (GraphicsPath box = LedgerPaint.Rounded(icon, 2.5F))
                    graphics.DrawPath(pen, box);
                graphics.DrawLine(pen, icon.Left + 1F, icon.Top + 4.6F, icon.Right - 1F, icon.Top + 4.6F);
                graphics.DrawLine(pen, icon.Left + 4.4F, icon.Top - 1.6F, icon.Left + 4.4F, icon.Top + 2.4F);
                graphics.DrawLine(pen, icon.Right - 4.4F, icon.Top - 1.6F, icon.Right - 4.4F, icon.Top + 2.4F);
            }

            Rectangle textBounds = new Rectangle(10, 0, Math.Max(0, Width - 10 - (int)iconWidth - 18), Height);
            TextRenderer.DrawText(graphics, _value.ToString("yyyy-MM-dd"), Font, textBounds,
                Enabled ? ForeColor : LedgerUiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (focused && ShowKeyboardCues)
            {
                using (Pen focus = new Pen(LedgerUiTheme.AccentStrong, 1.4F))
                {
                    focus.DashStyle = DashStyle.Dash;
                    focus.DashPattern = new float[] { 2.5F, 2F };
                    RectangleF focusRect = new RectangleF(rect.X + 2.5F, rect.Y + 2.5F, rect.Width - 5F, rect.Height - 5F);
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(focusRect, Math.Max(2F, focusRect.Height / 2F)))
                        graphics.DrawPath(focus, focusPath);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ClosePopup();
            base.Dispose(disposing);
        }
    }

    internal sealed class LedgerStatusLabel : ToolStripStatusLabel
    {
        public LedgerStatusLabel(string text)
            : base(text)
        {
            ForeColor = LedgerUiTheme.Text;
            Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int centerY = Height / 2;
            using (SolidBrush glow = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Success, 62)))
                graphics.FillEllipse(glow, 3F, centerY - 5.5F, 11F, 11F);
            using (SolidBrush dot = new SolidBrush(LedgerUiTheme.Success))
                graphics.FillEllipse(dot, 6F, centerY - 2.6F, 5.2F, 5.2F);
            Rectangle textBounds = new Rectangle(18, 0, Math.Max(0, Width - 20), Height);
            TextRenderer.DrawText(graphics, Text ?? string.Empty, Font, textBounds,
                Enabled ? ForeColor : LedgerUiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class LedgerUpdateButton : ToolStripButton
    {
        public LedgerUpdateButton(string text)
            : base(text)
        {
            Font = LedgerFonts.Display(10F);
            ForeColor = LedgerUiTheme.AccentStrong;
            Padding = new Padding(22, 2, 12, 2);
            Margin = new Padding(6, 0, 4, 3);
            ToolTipText = "从 GitHub 仓库 shanzimo/ff14-submarine-ledger 检查并安装最新版本";
            Overflow = ToolStripItemOverflow.Never;
            AutoSize = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Width <= 4 || Height <= 4)
                return;

            float edge = Math.Max(2F, Math.Min(3.5F, Height / 9F));
            float pressShift = Pressed && Enabled ? 1.5F : 0F;
            float edgeHeight = Pressed && Enabled ? Math.Max(1F, edge - 2F) : edge;
            RectangleF outer = new RectangleF(0.5F, 0.5F + pressShift, Width - 1F, Height - 1.5F - pressShift);
            float radius = Math.Max(4F, outer.Height / 2F);

            Color top = Enabled ? Color.FromArgb(255, 255, 255) : Color.FromArgb(255, 248, 250);
            Color bottom = Enabled ? Color.FromArgb(255, 233, 241) : Color.FromArgb(255, 240, 244);
            Color edgeColor = Enabled ? Color.FromArgb(232, 166, 186) : LedgerUiTheme.Stroke;
            Color borderColor = Enabled ? LedgerUiTheme.Ink : LedgerUiTheme.Stroke;
            Color textColor = Enabled ? LedgerUiTheme.AccentStrong : LedgerUiTheme.Muted;
            if (Enabled && Selected)
            {
                top = Color.FromArgb(255, 246, 249);
                bottom = Color.FromArgb(255, 217, 229);
            }
            if (Enabled && Pressed)
            {
                top = Color.FromArgb(255, 227, 236);
                bottom = Color.FromArgb(255, 208, 222);
            }

            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (SolidBrush edgeBrush = new SolidBrush(edgeColor))
                graphics.FillPath(edgeBrush, fullPath);
            RectangleF body = new RectangleF(outer.X, outer.Y, outer.Width, Math.Max(2F, outer.Height - edgeHeight));
            LedgerPaint.FillRoundGradient(graphics, body, Math.Max(2F, body.Height / 2F), top, bottom);
            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (Pen border = new Pen(borderColor, 1.4F))
                graphics.DrawPath(border, fullPath);

            float centerY = body.Top + body.Height / 2F;
            LedgerPaint.DrawSparkle(graphics, 12.5F, centerY - 0.5F, 5.2F, Enabled ? LedgerUiTheme.Accent : LedgerUiTheme.Muted);
            Rectangle textBounds = new Rectangle(21, 0, Math.Max(0, Width - 25), Height);
            TextRenderer.DrawText(graphics, Text ?? string.Empty, Font, textBounds, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class LedgerStatusStripRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            Graphics graphics = e.Graphics;
            using (SolidBrush background = new SolidBrush(LedgerUiTheme.StatusBg))
                graphics.FillRectangle(background, e.AffectedBounds);
            using (Pen line = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 120), 1.4F))
            {
                line.DashStyle = DashStyle.Dash;
                line.DashPattern = new float[] { 3F, 2.6F };
                graphics.DrawLine(line, 0F, 0.7F, e.ToolStrip.Width, 0.7F);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderStatusStripSizingGrip(ToolStripRenderEventArgs e)
        {
        }
    }

    internal static class LedgerFieldAdornments
    {
        internal static void Attach(Control control)
        {
            ComboBox combo = control as ComboBox;
            if (combo != null)
            {
                LedgerComboArrow arrow = new LedgerComboArrow(combo);
                arrow.Name = "FieldArrow";
                combo.Controls.Add(arrow);
                combo.Resize += delegate { arrow.Place(); };
                combo.Layout += delegate { arrow.Place(); };
                combo.HandleCreated += delegate { arrow.Place(); };
                arrow.Place();
                return;
            }
            NumericUpDown numeric = control as NumericUpDown;
            if (numeric != null)
            {
                LedgerNumericAdornment adornment = new LedgerNumericAdornment(numeric);
                adornment.Name = "FieldStepper";
                numeric.Controls.Add(adornment);
                numeric.Resize += delegate { adornment.Place(); };
                numeric.Layout += delegate { adornment.Place(); };
                numeric.HandleCreated += delegate { adornment.Place(); };
                adornment.Place();
            }
        }
    }

    internal sealed class LedgerComboArrow : Control
    {
        private readonly ComboBox _owner;
        private bool _hover;

        public LedgerComboArrow(ComboBox owner)
        {
            _owner = owner;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            Cursor = Cursors.Hand;
            BackColor = LedgerUiTheme.Field;
        }

        internal void Place()
        {
            if (_owner == null || _owner.IsDisposed)
                return;
            int height = Math.Max(1, _owner.ClientSize.Height);
            int width = Math.Max(24, (int)Math.Round(height * 0.84F));
            if (width > _owner.ClientSize.Width - 10)
                width = Math.Max(16, _owner.ClientSize.Width - 10);
            SetBounds(_owner.ClientSize.Width - width, 0, width, height);
            BringToFront();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _owner == null)
                return;
            _owner.Focus();
            _owner.DroppedDown = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            bool enabled = _owner != null && _owner.Enabled;
            Color fill = !enabled
                ? LedgerUiTheme.SurfaceAlt
                : (_hover ? Color.FromArgb(255, 240, 245) : LedgerUiTheme.Field);
            using (SolidBrush brush = new SolidBrush(fill))
                graphics.FillRectangle(brush, ClientRectangle);

            using (Pen divider = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 62), 1.2F))
                graphics.DrawLine(divider, 1F, 4F, 1F, Height - 4F);

            float radius = Height / 2F;
            using (Pen border = new Pen(_hover && enabled ? LedgerUiTheme.Accent : LedgerUiTheme.Stroke, 1.5F))
            {
                border.LineJoin = LineJoin.Round;
                using (GraphicsPath path = LedgerPaint.Rounded(new RectangleF(-radius, 0.75F, Width + radius - 0.75F, Height - 1.5F), radius))
                    graphics.DrawPath(border, path);
            }

            float cx = Width / 2F + 1F;
            float cy = Height / 2F;
            float size = Math.Max(4F, Math.Min(6.5F, Height * 0.16F));
            using (Pen chevron = new Pen(enabled ? LedgerUiTheme.Accent : LedgerUiTheme.Muted, 2F))
            {
                chevron.StartCap = LineCap.Round;
                chevron.EndCap = LineCap.Round;
                chevron.LineJoin = LineJoin.Round;
                graphics.DrawLines(chevron, new PointF[]
                {
                    new PointF(cx - size, cy - size * 0.45F),
                    new PointF(cx, cy + size * 0.55F),
                    new PointF(cx + size, cy - size * 0.45F)
                });
            }
        }
    }

    internal sealed class LedgerNumericAdornment : Control
    {
        private readonly NumericUpDown _owner;
        private int _hotPart;

        public LedgerNumericAdornment(NumericUpDown owner)
        {
            _owner = owner;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            Cursor = Cursors.Hand;
            BackColor = LedgerUiTheme.Field;
        }

        internal void Place()
        {
            if (_owner == null || _owner.IsDisposed)
                return;
            int height = Math.Max(1, _owner.ClientSize.Height);
            int width = Math.Max(18, (int)Math.Round(height * 0.42F));
            if (width > _owner.ClientSize.Width - 14)
                width = Math.Max(16, _owner.ClientSize.Width - 14);
            SetBounds(_owner.ClientSize.Width - width, 0, width, height);
            BringToFront();
        }

        private int PartAt(int y)
        {
            return y < Height / 2 ? 1 : 2;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int part = PartAt(e.Y);
            if (part != _hotPart)
            {
                _hotPart = part;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hotPart = 0;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _owner == null || !_owner.Enabled)
                return;
            if (PartAt(e.Y) == 1)
                _owner.UpButton();
            else
                _owner.DownButton();
            _owner.Focus();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            bool enabled = _owner != null && _owner.Enabled;
            using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Field))
                graphics.FillRectangle(fill, ClientRectangle);

            if (enabled && _hotPart != 0)
            {
                using (SolidBrush hot = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Accent, 36)))
                    graphics.FillRectangle(hot, 1, _hotPart == 1 ? 1 : Height / 2, Width - 2, Height / 2 - 1);
            }
            using (Pen divider = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 58), 1.2F))
            {
                graphics.DrawLine(divider, 1F, 3F, 1F, Height - 3F);
                graphics.DrawLine(divider, 3F, Height / 2F, Width - 3F, Height / 2F);
            }

            float radius = Height / 2F;
            using (Pen border = new Pen(LedgerUiTheme.Stroke, 1.5F))
            {
                border.LineJoin = LineJoin.Round;
                using (GraphicsPath path = LedgerPaint.Rounded(new RectangleF(-radius, 0.75F, Width + radius - 0.75F, Height - 1.5F), radius))
                    graphics.DrawPath(border, path);
            }

            float cx = Width / 2F + 1F;
            float size = Math.Max(3.2F, Math.Min(5F, Height * 0.12F));
            Color arrowColor = enabled ? LedgerUiTheme.Accent : LedgerUiTheme.Muted;
            using (Pen arrow = new Pen(arrowColor, 1.8F))
            {
                arrow.StartCap = LineCap.Round;
                arrow.EndCap = LineCap.Round;
                arrow.LineJoin = LineJoin.Round;
                float topCenter = Height * 0.28F;
                graphics.DrawLines(arrow, new PointF[]
                {
                    new PointF(cx - size, topCenter + size * 0.5F),
                    new PointF(cx, topCenter - size * 0.5F),
                    new PointF(cx + size, topCenter + size * 0.5F)
                });
                float bottomCenter = Height * 0.72F;
                graphics.DrawLines(arrow, new PointF[]
                {
                    new PointF(cx - size, bottomCenter - size * 0.5F),
                    new PointF(cx, bottomCenter + size * 0.5F),
                    new PointF(cx + size, bottomCenter - size * 0.5F)
                });
            }
        }
    }

    internal sealed class LedgerMenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush background = new SolidBrush(LedgerUiTheme.Field))
                e.Graphics.FillRectangle(background, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen border = new Pen(LedgerUiTheme.Stroke))
                e.Graphics.DrawRectangle(border, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Rectangle bounds = new Rectangle(3, 1, Math.Max(0, e.Item.Width - 6), Math.Max(0, e.Item.Height - 3));
            using (SolidBrush fill = new SolidBrush(e.Item.Selected ? LedgerUiTheme.Hover : LedgerUiTheme.Field))
                e.Graphics.FillRectangle(fill, bounds);
        }
    }
}
