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
       绒球邮局手记主题（草莓牛奶信纸 × 草莓果酱主行动 × 蜂蜜焦糖金额）：
       字体、色板、绘制工具与自绘控件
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
        // 「绒球邮局手记」色板：草莓牛奶底 × 信纸白 × 草莓果酱主行动 × 蜂蜜焦糖金额
        // 对比度红线：正文字色对浅底 ≥ 4.5:1，白字只压在 #C2336B 或更深。
        internal static readonly Color Canvas = Color.FromArgb(255, 241, 245);      // #FFF1F5 草莓牛奶
        internal static readonly Color Surface = Color.FromArgb(255, 253, 254);     // #FFFDFE 信纸白
        internal static readonly Color SurfaceAlt = Color.FromArgb(255, 247, 250);  // #FFF7FA 斑马
        internal static readonly Color HeaderBg = Color.FromArgb(255, 238, 244);    // #FFEEF4
        internal static readonly Color TicketBg = Color.FromArgb(255, 242, 247);    // #FFF2F7 票根
        internal static readonly Color Field = Color.FromArgb(255, 253, 254);       // #FFFDFE
        internal static readonly Color Inset = Color.FromArgb(255, 250, 252);       // #FFFAFC
        internal static readonly Color Stroke = Color.FromArgb(244, 207, 221);      // #F4CFDD 发丝线
        internal static readonly Color Text = Color.FromArgb(59, 34, 48);           // #3B2230
        internal static readonly Color Ink = Color.FromArgb(59, 34, 48);            // #3B2230
        internal static readonly Color Muted = Color.FromArgb(126, 92, 108);        // #7E5C6C
        internal static readonly Color Accent = Color.FromArgb(194, 51, 107);       // #C2336B 草莓果酱
        internal static readonly Color AccentHover = Color.FromArgb(210, 72, 127);  // #D2487F
        internal static readonly Color AccentPressed = Color.FromArgb(168, 42, 93); // #A82A5D
        internal static readonly Color AccentStrong = Color.FromArgb(194, 51, 107); // #C2336B
        internal static readonly Color AccentOutline = Color.FromArgb(168, 42, 93);  // #A82A5D
        internal static readonly Color PrimaryText = Color.FromArgb(255, 253, 254); // #FFFDFE
        internal static readonly Color Hover = Color.FromArgb(255, 231, 239);       // #FFE7EF
        internal static readonly Color Selection = Color.FromArgb(255, 237, 243);   // #FFEDF3
        internal static readonly Color Success = Color.FromArgb(28, 117, 97);       // #1C7561
        internal static readonly Color MintSoft = Color.FromArgb(28, 117, 97);      // #1C7561
        internal static readonly Color Gold = Color.FromArgb(217, 161, 68);         // #D9A144 只画条/图形，不做字
        internal static readonly Color ShopHeader = Color.FromArgb(158, 95, 22);    // #9E5F16
        internal static readonly Color DangerText = Color.FromArgb(184, 58, 54);    // #B83A36
        internal static readonly Color StatusBg = Color.FromArgb(255, 247, 250);    // #FFF7FA
        internal static readonly Color SwitchBg = Color.FromArgb(255, 231, 239);    // #FFE7EF

        // 新增语义常量
        internal static readonly Color Cream = Color.FromArgb(255, 240, 216);       // #FFF0D8 奶油
        internal static readonly Color Plum = Color.FromArgb(123, 74, 147);         // #7B4A93
        internal static readonly Color Coral = Color.FromArgb(184, 58, 54);         // #B83A36
        internal static readonly Color Money = Color.FromArgb(158, 95, 22);         // #9E5F16 蜂蜜焦糖
        internal static readonly Color Edge = Color.FromArgb(251, 225, 234);        // #FBE1EA 厚纸边
        internal static readonly Color Line2 = Color.FromArgb(251, 231, 239);       // #FBE7EF
        internal static readonly Color LineSoft = Color.FromArgb(244, 207, 221);    // #F4CFDD
        internal static readonly Color LogoRose = Color.FromArgb(194, 51, 107);     // #C2336B

        // 组件级辅助色（描边/底纹，不用于小字）
        internal static readonly Color FieldBorder = Color.FromArgb(242, 189, 208);   // #F2BDD0
        internal static readonly Color PillBorder = Color.FromArgb(245, 198, 216);    // #F5C6D8
        internal static readonly Color TabTrack = Color.FromArgb(255, 221, 233);      // #FFDDE9
        internal static readonly Color TabStroke = Color.FromArgb(245, 194, 212);     // #F5C2D4
        internal static readonly Color DeepEdge = Color.FromArgb(142, 36, 80);        // #8E2450
        internal static readonly Color Champagne = Color.FromArgb(230, 192, 138);     // #E6C08A
        internal static readonly Color Sakura = Color.FromArgb(244, 183, 205);        // #F4B7CD
        internal static readonly Color DangerFill = Color.FromArgb(253, 237, 236);    // #FDEDEC
        internal static readonly Color PlumFill = Color.FromArgb(245, 235, 250);      // #F5EBFA
        internal static readonly Color MintFill = Color.FromArgb(230, 245, 240);      // #E6F5F0
        internal static readonly Color DisabledFill = Color.FromArgb(251, 234, 241);   // #FBEAF1
        internal static readonly Color DisabledFill2 = Color.FromArgb(246, 225, 234);  // #F6E1EA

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
            // 草莓牛奶信纸底：极淡粉 → 稍暖粉的斜向渐变
            using (LinearGradientBrush background = new LinearGradientBrush(
                new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height + 1),
                Color.FromArgb(255, 255, 246, 250), Color.FromArgb(255, 255, 231, 240), 78F))
                graphics.FillRectangle(background, bounds);

            float width = bounds.Width;
            float height = bounds.Height;
            // 三团柔光：淡粉、奶油、樱花（只用大椭圆渐变，开销很小）
            LedgerPaint.FillGlow(graphics, new RectangleF(bounds.Right - width * 0.62F, bounds.Top - height * 0.34F,
                width * 0.94F, height * 1.05F), Color.FromArgb(255, 203, 220), 70);
            LedgerPaint.FillGlow(graphics, new RectangleF(bounds.Left - width * 0.24F, bounds.Top + height * 0.42F,
                width * 0.72F, height * 0.86F), Color.FromArgb(255, 233, 201), 42);
            LedgerPaint.FillGlow(graphics, new RectangleF(bounds.Left + width * 0.12F, bounds.Top - height * 0.30F,
                width * 0.56F, height * 0.70F), Color.FromArgb(255, 214, 229), 36);

            // 右下：莫古力邮戳水印（≤ 6% 透明度，只落在画布上，不干扰正文）
            float stampSize = Math.Min(width, height) * 0.58F;
            if (stampSize >= 120F)
            {
                RectangleF stamp = new RectangleF(bounds.Right - stampSize * 0.82F,
                    bounds.Bottom - stampSize * 0.80F, stampSize, stampSize);
                LedgerMark.DrawPostmark(graphics, stamp, LedgerPaint.Alpha(LedgerUiTheme.LogoRose, 15), -13F);
            }

            // 两枚很淡的小星点
            LedgerPaint.DrawSparkle(graphics, bounds.Left + width * 0.022F, bounds.Top + height * 0.11F,
                Math.Max(3.5F, width * 0.0055F), LedgerPaint.Alpha(LedgerUiTheme.Accent, 90));
            LedgerPaint.DrawSparkle(graphics, bounds.Left + width * 0.972F, bounds.Top + height * 0.14F,
                Math.Max(3F, width * 0.004F), LedgerPaint.Alpha(LedgerUiTheme.Accent, 70));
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
        private float _uiScale = 1F;

        public LedgerCardPanel()
        {
            DoubleBuffered = true;
            BorderStyle = BorderStyle.None;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            // 不设 Region：圆角由自绘路径决定，四角透出宿主画布，避免裁掉子控件焦点环
            BackColor = Color.Transparent;
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(1, value); Invalidate(); }
        }

        public LedgerCardVariant Variant
        {
            get { return _variant; }
            set { _variant = value; BackColor = Color.Transparent; Invalidate(); }
        }

        /// <summary>逻辑 px → 设备 px 的比例（由界面按实际宿主 DPI 传入）。</summary>
        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

        private Color FillColor
        {
            get
            {
                if (_variant == LedgerCardVariant.Ticket)
                    return LedgerUiTheme.TicketBg;
                return LedgerUiTheme.Surface;
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 1 || Height <= 1)
                return;
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = _uiScale;
            float radius = Math.Max(4F, _cornerRadius);
            RectangleF outer = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);

            // 圆角卡片底
            LedgerPaint.FillRound(graphics, outer, radius, FillColor);

            // 底部 3 逻辑 px「厚纸边」：内缩绘制，不增加外部尺寸
            float edge = Math.Max(1.5F, 3F * scale);
            if (outer.Height > edge * 2F)
            {
                GraphicsState clipState = graphics.Save();
                using (GraphicsPath clip = LedgerPaint.Rounded(outer, radius))
                {
                    graphics.SetClip(clip, CombineMode.Intersect);
                    using (SolidBrush edgeBrush = new SolidBrush(LedgerUiTheme.Edge))
                        graphics.FillRectangle(edgeBrush, outer.Left - 1F, outer.Bottom - edge, outer.Width + 2F, edge + 2F);
                }
                graphics.Restore(clipState);
            }

            // 1 逻辑 px 发丝描边
            using (Pen pen = new Pen(LedgerUiTheme.Stroke, 1F))
            {
                pen.LineJoin = LineJoin.Round;
                using (GraphicsPath path = LedgerPaint.Rounded(outer, radius))
                    graphics.DrawPath(pen, path);
            }

            if (_variant == LedgerCardVariant.Ticket)
            {
                // 票根左右两侧的半圆撕口（与父卡片底色一致）
                float notch = Math.Max(7F, Math.Min(11F * scale, Height / 7F));
                using (SolidBrush cut = new SolidBrush(LedgerUiTheme.Surface))
                {
                    graphics.FillEllipse(cut, -notch, Height / 2F - notch, notch * 2F, notch * 2F);
                    graphics.FillEllipse(cut, Width - notch, Height / 2F - notch, notch * 2F, notch * 2F);
                }
            }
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
                using (SolidBrush brush = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Accent, 64)))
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
            float centerY = pill.Top + pill.Height / 2F;
            using (GraphicsPath path = LedgerPaint.Rounded(pill, height / 2F))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Surface))
                    graphics.FillPath(fill, path);
                using (Pen pen = new Pen(LedgerUiTheme.PillBorder, 1.4F))
                    graphics.DrawPath(pen, path);
            }
            using (SolidBrush dotGlow = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Success, 58)))
                graphics.FillEllipse(dotGlow, pill.Left + 8.5F, centerY - 5.4F, 10.8F, 10.8F);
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
        private static readonly string[] UnitSuffixes = { "金币", "次", "条" };

        private Font _captionFont;
        private Font _valueFont;
        private Font _unitFont;
        private string _caption = string.Empty;
        private string _value = string.Empty;
        private Color _valueColor = LedgerUiTheme.Text;
        private float _uiScale = 1F;

        public LedgerMetricLabel()
        {
            DoubleBuffered = true;
            _captionFont = LedgerFonts.Body(7.8F, FontStyle.Bold);
            _valueFont = LedgerFonts.Body(11F, FontStyle.Bold);
            _unitFont = LedgerFonts.Body(8.5F, FontStyle.Bold);
        }

        public bool ShowDivider { get; set; }

        /// <summary>金额类指标在说明文字右侧点一枚小金币（纯装饰，不占布局）。</summary>
        public bool ShowCoinAccent { get; set; }

        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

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
                using (Pen divider = new Pen(LedgerUiTheme.LineSoft, 1F))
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
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (ShowCoinAccent && width >= Dpi(96))
            {
                // 金币小图形紧跟说明文字（不与数值抢位置）
                int captionWidth = TextRenderer.MeasureText(_caption, _captionFont, new Size(4096, 4096),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                float coinSize = Dpi(10);
                float coinLeft = captionBounds.Left + captionWidth + Dpi(6);
                if (coinLeft + coinSize <= captionBounds.Right)
                    LedgerPaint.DrawCoin(graphics, new RectangleF(coinLeft,
                        captionBounds.Top + (captionHeight - coinSize) / 2F, coinSize, coinSize));
            }

            DrawValue(graphics, valueBounds);
        }

        /// <summary>数值用 ValueFont，单位（金币/次/条）用小号粗体跟随；宽度不足时只保留数值。</summary>
        private void DrawValue(Graphics graphics, Rectangle valueBounds)
        {
            if (valueBounds.Width <= 0 || valueBounds.Height <= 0)
                return;
            string number;
            string unit;
            if (TrySplitUnit(_value, out number, out unit))
            {
                Size numberSize = TextRenderer.MeasureText(number, _valueFont, new Size(4096, 4096),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                Size unitSize = TextRenderer.MeasureText(unit, _unitFont, new Size(4096, 4096),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int gap = Math.Max(1, Dpi(2));
                if (numberSize.Width + gap + unitSize.Width <= valueBounds.Width)
                {
                    TextRenderer.DrawText(graphics, number, _valueFont, valueBounds, _valueColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    int drop = (int)Math.Round(Math.Max(0F, (_valueFont.Height - _unitFont.Height) * 0.34F));
                    Rectangle unitBounds = new Rectangle(valueBounds.Left + numberSize.Width + gap,
                        valueBounds.Top + drop, Math.Max(1, unitSize.Width + Dpi(3)), valueBounds.Height);
                    TextRenderer.DrawText(graphics, unit, _unitFont, unitBounds, _valueColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    return;
                }
                if (numberSize.Width <= valueBounds.Width)
                {
                    TextRenderer.DrawText(graphics, number, _valueFont, valueBounds, _valueColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    return;
                }
            }
            TextRenderer.DrawText(graphics, _value, _valueFont, valueBounds, _valueColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static bool TrySplitUnit(string value, out string number, out string unit)
        {
            number = value;
            unit = string.Empty;
            if (string.IsNullOrEmpty(value))
                return false;
            int space = value.LastIndexOf(' ');
            if (space <= 0 || space >= value.Length - 1)
                return false;
            string tail = value.Substring(space + 1);
            for (int index = 0; index < UnitSuffixes.Length; index++)
            {
                if (string.Equals(tail, UnitSuffixes[index], StringComparison.Ordinal))
                {
                    number = value.Substring(0, space);
                    unit = tail;
                    return true;
                }
            }
            return false;
        }

        private int Dpi(float logicalPixels)
        {
            return (int)Math.Round(logicalPixels * _uiScale, MidpointRounding.AwayFromZero);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_captionFont != null)
                    _captionFont.Dispose();
                if (_valueFont != null)
                    _valueFont.Dispose();
                if (_unitFont != null)
                    _unitFont.Dispose();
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
            if (Width <= 16 || Height <= 16)
                return;

            // 几何按控件实际尺寸（430×210 逻辑设计稿）等比缩放，字体用点数自动随 DPI 放大
            float scale = Math.Max(0.85F, Math.Min(Width / 430F, Height / 210F));
            int artHeight = (int)Math.Round(96F * scale);
            int artWidth = Math.Min(Width - (int)Math.Round(24F * scale), (int)Math.Round(artHeight / 0.78F));
            int artTop = (int)Math.Round(8F * scale);
            Rectangle artBounds = new Rectangle((Width - artWidth) / 2, artTop, artWidth, artHeight);
            LedgerMark.DrawSleepingMascot(graphics, artBounds);

            string title = "邮袋还是空的，库啵……";
            string description = "还没有收艇记录。潜水艇回港后，物品与商店回收价会装进信封寄到这里。";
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

            int y = artBounds.Bottom + (int)Math.Round(6F * scale);
            int titleHeight = (int)Math.Round(30F * scale);
            if (y + titleHeight < Height)
            {
                using (Font titleFont = LedgerFonts.Display(15F))
                    TextRenderer.DrawText(graphics, title, titleFont,
                        new Rectangle((int)Math.Round(8F * scale), y, Width - (int)Math.Round(16F * scale), titleHeight),
                        LedgerUiTheme.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            int descTop = y + titleHeight + (int)Math.Round(2F * scale);
            if (descTop < Height)
            {
                int pad = (int)Math.Round(6F * scale);
                using (Font descFont = LedgerFonts.Body(8.5F, FontStyle.Regular))
                    TextRenderer.DrawText(graphics, description, descFont,
                        new Rectangle(pad, descTop, Math.Max(0, Width - pad * 2), Math.Max(0, Height - descTop - 4)),
                        LedgerUiTheme.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class LedgerCheckBox : CheckBox
    {
        private bool _hover;
        private float _uiScale = 1F;

        public LedgerCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UseVisualStyleBackColor = false;
            UseMnemonic = false;
        }

        /// <summary>逻辑 px → 设备 px 的比例（由界面按实际宿主 DPI 传入）。</summary>
        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

        private float S(float logicalPixels)
        {
            return logicalPixels * _uiScale;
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
            bool enabled = Enabled;

            // 胶囊开关：滑槽 34×18 逻辑 px 占据左 0–34 逻辑 px，圆钮 14 逻辑 px
            float trackWidth = Math.Min(S(34F), Math.Max(12F, Width - 2F));
            float trackHeight = Math.Min(S(18F), Math.Max(8F, Height - 2F));
            float trackX = 0F;
            float trackY = (Height - trackHeight) / 2F;
            RectangleF track = new RectangleF(trackX, trackY, trackWidth, trackHeight);
            float trackRadius = trackHeight / 2F;

            Color trackTop;
            Color trackBottom;
            Color trackBorder;
            if (on)
            {
                if (!enabled)
                {
                    trackTop = LedgerPaint.Mix(LedgerUiTheme.Accent, LedgerUiTheme.SurfaceAlt, 0.62F);
                    trackBottom = trackTop;
                    trackBorder = LedgerUiTheme.Stroke;
                }
                else if (_hover)
                {
                    trackTop = LedgerUiTheme.AccentHover;
                    trackBottom = LedgerUiTheme.Accent;
                    trackBorder = LedgerUiTheme.AccentPressed;
                }
                else
                {
                    trackTop = LedgerUiTheme.Accent;
                    trackBottom = LedgerUiTheme.AccentPressed;
                    trackBorder = LedgerUiTheme.AccentOutline;
                }
            }
            else
            {
                if (!enabled)
                {
                    trackTop = LedgerUiTheme.Inset;
                    trackBottom = LedgerUiTheme.Inset;
                    trackBorder = LedgerUiTheme.Stroke;
                }
                else if (_hover)
                {
                    trackTop = LedgerPaint.Mix(LedgerUiTheme.Hover, LedgerUiTheme.Accent, 0.12F);
                    trackBottom = trackTop;
                    trackBorder = LedgerPaint.Mix(LedgerUiTheme.Stroke, LedgerUiTheme.Accent, 0.35F);
                }
                else
                {
                    trackTop = LedgerUiTheme.Hover;
                    trackBottom = trackTop;
                    trackBorder = LedgerUiTheme.Stroke;
                }
            }

            using (GraphicsPath trackPath = LedgerPaint.Rounded(track, trackRadius))
            {
                if (trackTop.ToArgb() == trackBottom.ToArgb())
                {
                    using (SolidBrush fill = new SolidBrush(trackTop))
                        graphics.FillPath(fill, trackPath);
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(
                        new RectangleF(track.X, track.Y, Math.Max(1F, track.Width), Math.Max(2F, track.Height + 1F)),
                        trackTop, trackBottom, LinearGradientMode.Vertical))
                        graphics.FillPath(fill, trackPath);
                }
                using (Pen pen = new Pen(trackBorder, Math.Max(1F, S(1F))))
                    graphics.DrawPath(pen, trackPath);
            }

            float inset = Math.Max(1.5F, (trackHeight - S(14F)) / 2F);
            float knob = Math.Max(6F, trackHeight - inset * 2F);
            float knobX = on ? track.Right - knob - inset : track.Left + inset;
            float knobY = track.Top + (trackHeight - knob) / 2F;
            using (SolidBrush knobBrush = new SolidBrush(enabled ? LedgerUiTheme.Surface : LedgerUiTheme.SurfaceAlt))
                graphics.FillEllipse(knobBrush, knobX, knobY, knob, knob);
            using (Pen knobPen = new Pen(enabled ? LedgerUiTheme.Stroke : LedgerUiTheme.Line2, Math.Max(1F, S(1F))))
                graphics.DrawEllipse(knobPen, knobX, knobY, knob, knob);

            // 文字起点距左 ≥ 40 逻辑 px
            int textLeft = (int)Math.Ceiling(S(40F));
            if (textLeft > Width - 8)
                textLeft = Math.Max(2, Width - 8);
            Rectangle textBounds = new Rectangle(textLeft, 0, Math.Max(0, Width - textLeft - 2), Height);
            Color textColor = enabled ? ForeColor : LedgerUiTheme.Muted;
            TextRenderer.DrawText(graphics, Text, Font, textBounds, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (Focused && ShowKeyboardCues)
            {
                float focusInset = S(2F);
                RectangleF focusRect = new RectangleF(focusInset, focusInset,
                    Math.Max(2F, Width - focusInset * 2F), Math.Max(2F, Height - focusInset * 2F));
                using (Pen focus = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 46), Math.Max(1.2F, S(1.4F))))
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(focusRect, focusRect.Height / 2F))
                        graphics.DrawPath(focus, focusPath);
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

        private float _uiScale = 1F;

        /// <summary>逻辑 px → 设备 px 的比例（由界面按实际宿主 DPI 传入）。</summary>
        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

        private float S(float logicalPixels)
        {
            return logicalPixels * _uiScale;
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

            // 圆角 12 逻辑 px，下沿 2 逻辑 px 深色厚边（内缩绘制，不增外框）
            float edge = Math.Max(1.5F, S(2F));
            float pressShift = _pressed && Enabled ? S(2F) : 0F;
            float edgeHeight = _pressed && Enabled ? Math.Max(1F, edge - S(1F) * 0.5F) : edge;
            RectangleF outer = new RectangleF(0.7F, 0.7F + pressShift, Width - 1.4F, Height - 1.4F - pressShift);
            float radius = Math.Min(S(12F), outer.Height / 2F);
            if (radius < 3F)
                radius = 3F;

            Color bodyTop;
            Color bodyBottom;
            Color edgeColor;
            Color borderColor;
            Color textColor;

            if (Primary)
            {
                // 草莓果酱主行动：白字压在 #C2336B 及以上深度
                bodyTop = Color.FromArgb(255, 210, 72, 127);    // #D2487F
                bodyBottom = Color.FromArgb(255, 178, 45, 99);   // #B22D63
                edgeColor = LedgerUiTheme.DeepEdge;              // #8E2450
                borderColor = LedgerUiTheme.DeepEdge;
                textColor = LedgerUiTheme.PrimaryText;
                if (_hover && Enabled)
                {
                    bodyTop = Color.FromArgb(255, 218, 90, 141); // #DA5A8D
                    bodyBottom = Color.FromArgb(255, 186, 51, 105); // #BA3369
                }
                if (_pressed && Enabled)
                {
                    bodyTop = LedgerUiTheme.Accent;
                    bodyBottom = LedgerUiTheme.AccentPressed;
                }
            }
            else
            {
                bodyTop = LedgerUiTheme.Surface;
                bodyBottom = LedgerUiTheme.SurfaceAlt;
                edgeColor = LedgerUiTheme.Edge;
                borderColor = LedgerUiTheme.FieldBorder;
                textColor = LedgerUiTheme.Text;
                if (_hover && Enabled)
                {
                    bodyTop = Color.FromArgb(255, 255, 247, 250);
                    bodyBottom = LedgerUiTheme.Hover;
                }
                if (_pressed && Enabled)
                {
                    bodyTop = LedgerUiTheme.Hover;
                    bodyBottom = Color.FromArgb(255, 255, 220, 233);
                }
            }

            if (!Enabled)
            {
                bodyTop = LedgerUiTheme.DisabledFill;
                bodyBottom = LedgerUiTheme.DisabledFill2;
                edgeColor = Color.FromArgb(244, 230, 237);
                borderColor = LedgerUiTheme.Stroke;
                textColor = LedgerUiTheme.Muted;
            }

            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (SolidBrush edgeBrush = new SolidBrush(edgeColor))
                graphics.FillPath(edgeBrush, fullPath);

            RectangleF body = new RectangleF(outer.X, outer.Y, outer.Width, Math.Max(2F, outer.Height - edgeHeight));
            LedgerPaint.FillRoundGradient(graphics, body, Math.Max(2F, radius), bodyTop, bodyBottom);

            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (Pen border = new Pen(borderColor, Primary ? 1F : 1.2F))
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
                float inset = Math.Max(2.5F, S(3F));
                using (Pen focus = new Pen(Primary ? LedgerUiTheme.PrimaryText : LedgerUiTheme.AccentStrong, 1.4F))
                {
                    focus.DashStyle = DashStyle.Dash;
                    focus.DashPattern = new float[] { 2.5F, 2F };
                    RectangleF focusRect = new RectangleF(body.X + inset, body.Y + inset,
                        Math.Max(2F, body.Width - inset * 2F), Math.Max(2F, body.Height - inset * 2F));
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(focusRect, Math.Max(2F, Math.Min(radius - inset, focusRect.Height / 2F))))
                        graphics.DrawPath(focus, focusPath);
                }
            }
        }
    }

    /// <summary>邮票页签（分段铭牌）：明细 / 看板。</summary>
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

        private float _uiScale = 1F;

        /// <summary>逻辑 px → 设备 px 的比例（由界面按实际宿主 DPI 传入）。</summary>
        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

        private float S(float logicalPixels)
        {
            return logicalPixels * _uiScale;
        }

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
            // 分段铭牌：淡粉槽 + 1 逻辑 px 草莓描边，选中块实心 #C2336B（不用浅端压白字）
            RectangleF track = new RectangleF(0.75F, 0.75F, Width - 1.5F, Height - 1.5F);
            float radius = Math.Min(Math.Max(5F, S(14F)), track.Height / 2F);
            using (GraphicsPath path = LedgerPaint.Rounded(track, radius))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.TabTrack))
                    graphics.FillPath(fill, path);
                using (Pen pen = new Pen(LedgerUiTheme.TabStroke, Math.Max(1F, S(1F))))
                    graphics.DrawPath(pen, path);
            }

            float inset = Math.Max(2F, S(3F));
            float gap = Math.Max(1F, S(1.5F));
            float half = Width / 2F;
            for (int index = 0; index < TabLabels.Length; index++)
            {
                RectangleF segment = new RectangleF(
                    index == 0 ? inset : half + gap / 2F, inset,
                    Math.Max(2F, half - inset - gap / 2F), Math.Max(2F, Height - inset * 2F));
                bool selected = index == _selectedIndex;
                bool hovered = Enabled && index == _hoverIndex && !selected;
                // 与槽体同心圆角：段圆角 = 槽圆角 − 内缩量，保证选中块始终嵌在槽里
                float segmentRadius = Math.Max(3F, Math.Min(segment.Height / 2F, radius - inset));
                if (selected)
                {
                    // 禁用态保留可读文字：淡粉块 + 灰粉字（对比度 ≥ 4.5:1）
                    Color selectedFill = Enabled
                        ? LedgerUiTheme.Accent
                        : LedgerPaint.Mix(LedgerUiTheme.TabTrack, LedgerUiTheme.Surface, 0.45F);
                    using (GraphicsPath segmentPath = LedgerPaint.Rounded(segment, segmentRadius))
                    {
                        using (SolidBrush fill = new SolidBrush(selectedFill))
                            graphics.FillPath(fill, segmentPath);
                        using (Pen border = new Pen(Enabled ? LedgerUiTheme.AccentOutline : LedgerUiTheme.Stroke, Math.Max(1F, S(1F))))
                            graphics.DrawPath(border, segmentPath);
                    }
                }
                else if (hovered)
                {
                    using (GraphicsPath segmentPath = LedgerPaint.Rounded(segment, segmentRadius))
                    using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Hover))
                        graphics.FillPath(fill, segmentPath);
                }

                Color textColor = selected
                    ? (Enabled ? LedgerUiTheme.PrimaryText : LedgerUiTheme.Muted)
                    : (Enabled ? (_hoverIndex == index ? LedgerUiTheme.Text : LedgerUiTheme.Muted) : LedgerUiTheme.Muted);
                Rectangle textBounds = new Rectangle((int)Math.Floor(segment.X), (int)Math.Floor(segment.Y),
                    (int)Math.Ceiling(segment.Width), (int)Math.Ceiling(segment.Height));
                TextRenderer.DrawText(graphics, TabLabels[index], Font, textBounds, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            if (Focused && ShowKeyboardCues)
            {
                float focusInset = Math.Max(1.5F, S(2.5F));
                using (Pen focus = new Pen(LedgerUiTheme.AccentStrong, 1.4F))
                {
                    focus.DashStyle = DashStyle.Dash;
                    focus.DashPattern = new float[] { 2.5F, 2F };
                    using (GraphicsPath focusPath = LedgerPaint.Rounded(
                        new RectangleF(focusInset, focusInset, Math.Max(1F, Width - focusInset * 2F), Math.Max(1F, Height - focusInset * 2F)),
                        Math.Max(2F, Math.Min(radius - focusInset, (Height - focusInset * 2F) / 2F))))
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

        /// <summary>莫古力邮差印章徽标：圆形邮戳＋齿孔边＋莫古力圆脸、长耳、绒球、小翅膀与小信封。</summary>
        internal static void DrawMascot(Graphics graphics, RectangleF box)
        {
            float size = Math.Min(box.Width, box.Height);
            if (size <= 12F)
                return;
            float u = size / 100F;
            float cx = box.Left + box.Width / 2F;
            float cy = box.Top + box.Height / 2F;
            Color rose = LedgerUiTheme.LogoRose;
            Color ink = LedgerUiTheme.Ink;
            Color paper = Color.FromArgb(255, 253, 250);
            Color wingFill = Color.FromArgb(255, 231, 239);
            Color blush = Color.FromArgb(190, 255, 183, 206);
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 柔粉光晕
            LedgerPaint.FillGlow(graphics, new RectangleF(cx - 58F * u, cy - 54F * u, 116F * u, 110F * u),
                Color.FromArgb(255, 208, 226), 46);

            // 邮戳底盘 + 外圈
            using (SolidBrush disc = new SolidBrush(Color.FromArgb(255, 253, 248, 251)))
                graphics.FillEllipse(disc, cx - 44F * u, cy - 44F * u, 88F * u, 88F * u);
            using (Pen ring = new Pen(rose, Math.Max(1.1F, 3.1F * u)))
                graphics.DrawEllipse(ring, cx - 44F * u, cy - 44F * u, 88F * u, 88F * u);

            // 小翅膀
            using (SolidBrush wing = new SolidBrush(wingFill))
            using (Pen wingPen = new Pen(rose, Math.Max(1F, 2.2F * u)))
            {
                graphics.FillEllipse(wing, cx - 34.5F * u, cy + 6F * u, 15F * u, 10F * u);
                graphics.DrawEllipse(wingPen, cx - 34.5F * u, cy + 6F * u, 15F * u, 10F * u);
                graphics.FillEllipse(wing, cx + 19.5F * u, cy + 6F * u, 15F * u, 10F * u);
                graphics.DrawEllipse(wingPen, cx + 19.5F * u, cy + 6F * u, 15F * u, 10F * u);
            }

            // 小信封（在脸下）
            RectangleF envelope = new RectangleF(cx - 13F * u, cy + 21.5F * u, 26F * u, 17F * u);
            using (GraphicsPath envPath = LedgerPaint.Rounded(envelope, 2.8F * u))
            {
                using (SolidBrush envFill = new SolidBrush(paper))
                    graphics.FillPath(envFill, envPath);
                using (Pen envPen = new Pen(rose, Math.Max(1F, 2.2F * u)))
                {
                    envPen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(envPen, envPath);
                }
            }
            using (Pen flap = new Pen(rose, Math.Max(1F, 2F * u)))
            {
                flap.LineJoin = LineJoin.Round;
                flap.StartCap = LineCap.Round;
                flap.EndCap = LineCap.Round;
                graphics.DrawLines(flap, new PointF[]
                {
                    new PointF(cx - 12F * u, cy + 22.6F * u),
                    new PointF(cx, cy + 30.6F * u),
                    new PointF(cx + 12F * u, cy + 22.6F * u)
                });
            }

            // 长耳（左右各一只，略外倾）
            using (GraphicsPath ears = new GraphicsPath())
            {
                AddRotatedEllipse(ears, cx - 15F * u, cy - 26F * u, 12F * u, 25F * u, -32F);
                AddRotatedEllipse(ears, cx + 15F * u, cy - 26F * u, 12F * u, 25F * u, 32F);
                using (SolidBrush earFill = new SolidBrush(paper))
                    graphics.FillPath(earFill, ears);
                using (Pen earPen = new Pen(rose, Math.Max(1F, 2.4F * u)))
                {
                    earPen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(earPen, ears);
                }
                using (SolidBrush inner = new SolidBrush(Color.FromArgb(150, 255, 194, 214)))
                using (GraphicsPath innerEars = new GraphicsPath())
                {
                    AddRotatedEllipse(innerEars, cx - 15F * u, cy - 26.5F * u, 5.6F * u, 16F * u, -32F);
                    AddRotatedEllipse(innerEars, cx + 15F * u, cy - 26.5F * u, 5.6F * u, 16F * u, 32F);
                    graphics.FillPath(inner, innerEars);
                }
            }

            // 圆脸
            RectangleF face = new RectangleF(cx - 21.5F * u, cy - 24.5F * u, 43F * u, 43F * u);
            using (SolidBrush faceFill = new SolidBrush(paper))
                graphics.FillEllipse(faceFill, face);
            using (Pen facePen = new Pen(rose, Math.Max(1.1F, 2.6F * u)))
                graphics.DrawEllipse(facePen, face);

            // 绒球
            using (SolidBrush pom = new SolidBrush(LedgerUiTheme.AccentHover))
                graphics.FillEllipse(pom, cx - 5.2F * u, cy - 41.2F * u, 10.4F * u, 10.4F * u);
            using (Pen pomPen = new Pen(rose, Math.Max(1F, 2.2F * u)))
                graphics.DrawEllipse(pomPen, cx - 5.2F * u, cy - 41.2F * u, 10.4F * u, 10.4F * u);
            using (SolidBrush pomShine = new SolidBrush(Color.FromArgb(190, 255, 226, 235)))
                graphics.FillEllipse(pomShine, cx - 3F * u, cy - 39F * u, 3.6F * u, 3.6F * u);

            // 眼睛、腮红、鼻子
            using (SolidBrush eye = new SolidBrush(ink))
            {
                graphics.FillEllipse(eye, cx - 9.9F * u, cy - 8.4F * u, 4.8F * u, 4.8F * u);
                graphics.FillEllipse(eye, cx + 5.1F * u, cy - 8.4F * u, 4.8F * u, 4.8F * u);
            }
            using (SolidBrush eyeShine = new SolidBrush(Color.White))
            {
                graphics.FillEllipse(eyeShine, cx - 8.6F * u, cy - 7.4F * u, 2.1F * u, 2.1F * u);
                graphics.FillEllipse(eyeShine, cx + 6.4F * u, cy - 7.4F * u, 2.1F * u, 2.1F * u);
            }
            using (SolidBrush cheek = new SolidBrush(blush))
            {
                graphics.FillEllipse(cheek, cx - 18F * u, cy + 1.4F * u, 7F * u, 4F * u);
                graphics.FillEllipse(cheek, cx + 11F * u, cy + 1.4F * u, 7F * u, 4F * u);
            }
            using (SolidBrush nose = new SolidBrush(LedgerUiTheme.Accent))
                graphics.FillEllipse(nose, cx - 2F * u, cy - 2.2F * u, 4F * u, 2.8F * u);

            // 齿孔点（沿外圈，樱花粉）
            using (SolidBrush tooth = new SolidBrush(LedgerUiTheme.Sakura))
            {
                for (int index = 0; index < 16; index++)
                {
                    double angle = Math.PI * 2D * index / 16D;
                    float px = cx + (float)Math.Cos(angle) * 44F * u;
                    float py = cy + (float)Math.Sin(angle) * 44F * u;
                    graphics.FillEllipse(tooth, px - 2.5F * u, py - 2.5F * u, 5F * u, 5F * u);
                }
            }
            graphics.Restore(state);
        }

        private static void AddRotatedEllipse(GraphicsPath path, float centerX, float centerY, float width, float height, float angleDegrees)
        {
            using (GraphicsPath temp = new GraphicsPath())
            {
                temp.AddEllipse(centerX - width / 2F, centerY - height / 2F, width, height);
                using (Matrix matrix = new Matrix())
                {
                    matrix.RotateAt(angleDegrees, new PointF(centerX, centerY));
                    temp.Transform(matrix);
                }
                path.AddPath(temp, false);
            }
        }

        /// <summary>空状态插画：莫古力趴在信封里打盹（含小翅膀、绒球、信使包与两段短浪）。</summary>
        internal static void DrawSleepingMascot(Graphics graphics, RectangleF box)
        {
            if (box.Width <= 30F || box.Height <= 24F)
                return;
            float u = Math.Min(box.Width / 100F, box.Height / 78F);
            float cx = box.Left + box.Width / 2F;
            float cy = box.Top + box.Height / 2F;
            Color rose = LedgerUiTheme.LogoRose;
            Color paper = Color.FromArgb(255, 253, 250);
            Color wingFill = Color.FromArgb(255, 231, 239);
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 柔粉光晕
            LedgerPaint.FillGlow(graphics, new RectangleF(cx - 48F * u, cy - 42F * u, 96F * u, 84F * u),
                Color.FromArgb(255, 205, 223), 42);

            // 底部两段短浪
            using (Pen wave = new Pen(LedgerUiTheme.Sakura, Math.Max(1.2F, 2F * u)))
            {
                wave.StartCap = LineCap.Round;
                wave.EndCap = LineCap.Round;
                graphics.DrawBezier(wave,
                    cx - 38F * u, cy + 33F * u,
                    cx - 32F * u, cy + 28.5F * u,
                    cx - 26F * u, cy + 37.5F * u,
                    cx - 20F * u, cy + 33F * u);
                graphics.DrawBezier(wave,
                    cx + 20F * u, cy + 33F * u,
                    cx + 26F * u, cy + 28.5F * u,
                    cx + 32F * u, cy + 37.5F * u,
                    cx + 38F * u, cy + 33F * u);
            }

            // 小翅膀（露在信封两侧）
            using (SolidBrush wing = new SolidBrush(wingFill))
            using (Pen wingPen = new Pen(rose, Math.Max(1F, 2F * u)))
            {
                graphics.FillEllipse(wing, cx - 37F * u, cy - 12F * u, 14F * u, 9F * u);
                graphics.DrawEllipse(wingPen, cx - 37F * u, cy - 12F * u, 14F * u, 9F * u);
                graphics.FillEllipse(wing, cx + 23F * u, cy - 12F * u, 14F * u, 9F * u);
                graphics.DrawEllipse(wingPen, cx + 23F * u, cy - 12F * u, 14F * u, 9F * u);
            }

            // 长耳
            using (GraphicsPath ears = new GraphicsPath())
            {
                AddRotatedEllipse(ears, cx - 12F * u, cy - 25F * u, 10F * u, 21F * u, -24F);
                AddRotatedEllipse(ears, cx + 12F * u, cy - 25F * u, 10F * u, 21F * u, 24F);
                using (SolidBrush earFill = new SolidBrush(paper))
                    graphics.FillPath(earFill, ears);
                using (Pen earPen = new Pen(rose, Math.Max(1F, 2.2F * u)))
                {
                    earPen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(earPen, ears);
                }
            }

            // 绒球
            using (SolidBrush pom = new SolidBrush(LedgerUiTheme.AccentHover))
                graphics.FillEllipse(pom, cx - 4.4F * u, cy - 36.4F * u, 8.8F * u, 8.8F * u);
            using (Pen pomPen = new Pen(rose, Math.Max(1F, 2F * u)))
                graphics.DrawEllipse(pomPen, cx - 4.4F * u, cy - 36.4F * u, 8.8F * u, 8.8F * u);

            // 圆脸（闭眼打盹）
            RectangleF face = new RectangleF(cx - 15.5F * u, cy - 25.5F * u, 31F * u, 31F * u);
            using (SolidBrush faceFill = new SolidBrush(paper))
                graphics.FillEllipse(faceFill, face);
            using (Pen facePen = new Pen(rose, Math.Max(1F, 2.4F * u)))
                graphics.DrawEllipse(facePen, face);
            using (Pen eye = new Pen(LedgerUiTheme.Ink, Math.Max(1F, 1.9F * u)))
            {
                eye.StartCap = LineCap.Round;
                eye.EndCap = LineCap.Round;
                graphics.DrawArc(eye, cx - 9.4F * u, cy - 13.2F * u, 6.8F * u, 5F * u, 20F, 140F);
                graphics.DrawArc(eye, cx + 2.6F * u, cy - 13.2F * u, 6.8F * u, 5F * u, 20F, 140F);
            }
            using (SolidBrush cheek = new SolidBrush(Color.FromArgb(170, 255, 183, 206)))
            {
                graphics.FillEllipse(cheek, cx - 12F * u, cy - 6.6F * u, 6F * u, 3.6F * u);
                graphics.FillEllipse(cheek, cx + 6F * u, cy - 6.6F * u, 6F * u, 3.6F * u);
            }
            using (SolidBrush nose = new SolidBrush(LedgerUiTheme.Accent))
                graphics.FillEllipse(nose, cx - 1.6F * u, cy - 8.6F * u, 3.2F * u, 2.2F * u);

            // 信封（前沿开口，猫在信封里）
            using (GraphicsPath body = new GraphicsPath())
            {
                body.AddLine(cx - 34F * u, cy - 2F * u, cx, cy + 10F * u);
                body.AddLine(cx, cy + 10F * u, cx + 34F * u, cy - 2F * u);
                body.AddLine(cx + 34F * u, cy - 2F * u, cx + 34F * u, cy + 22F * u);
                body.AddLine(cx + 34F * u, cy + 22F * u, cx - 34F * u, cy + 22F * u);
                body.CloseFigure();
                using (SolidBrush envFill = new SolidBrush(paper))
                    graphics.FillPath(envFill, body);
                using (Pen envPen = new Pen(rose, Math.Max(1.1F, 2.4F * u)))
                {
                    envPen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(envPen, body);
                }
            }
            using (Pen fold = new Pen(LedgerUiTheme.Sakura, Math.Max(1F, 1.8F * u)))
            {
                fold.StartCap = LineCap.Round;
                fold.EndCap = LineCap.Round;
                graphics.DrawLine(fold, cx - 24F * u, cy + 14F * u, cx - 6F * u, cy + 4F * u);
                graphics.DrawLine(fold, cx + 24F * u, cy + 14F * u, cx + 6F * u, cy + 4F * u);
            }

            // 小信使包（右侧）
            RectangleF bag = new RectangleF(cx + 36F * u, cy + 2F * u, 13F * u, 11F * u);
            using (GraphicsPath bagPath = LedgerPaint.Rounded(bag, 2.6F * u))
            {
                using (SolidBrush bagFill = new SolidBrush(LedgerUiTheme.Cream))
                    graphics.FillPath(bagFill, bagPath);
                using (Pen bagPen = new Pen(LedgerUiTheme.Money, Math.Max(1F, 1.8F * u)))
                {
                    bagPen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(bagPen, bagPath);
                }
            }
            using (Pen strap = new Pen(LedgerUiTheme.Money, Math.Max(1F, 1.8F * u)))
            {
                strap.StartCap = LineCap.Round;
                strap.EndCap = LineCap.Round;
                strap.LineJoin = LineJoin.Round;
                graphics.DrawLines(strap, new PointF[]
                {
                    new PointF(cx + 36.6F * u, cy + 5.4F * u),
                    new PointF(cx + 42.5F * u, cy + 8.2F * u),
                    new PointF(cx + 48.4F * u, cy + 5.4F * u)
                });
            }

            // 飘着的小星点
            LedgerPaint.DrawSparkle(graphics, cx + 30F * u, cy - 26F * u, 4.4F * u, LedgerUiTheme.Sakura);
            LedgerPaint.DrawSparkle(graphics, cx - 32F * u, cy - 20F * u, 3.2F * u, LedgerPaint.Alpha(LedgerUiTheme.Accent, 150));

            graphics.Restore(state);
        }

        /// <summary>邮票：齿孔边纸片 + 潜艇剪影（票根与弹窗使用）。</summary>
        internal static void DrawSubmarineStamp(Graphics graphics, RectangleF bounds)
        {
            float size = Math.Min(bounds.Width, bounds.Height);
            if (size <= 10F)
                return;
            float cx = bounds.Left + bounds.Width / 2F;
            float cy = bounds.Top + bounds.Height / 2F;
            float u = size / 100F;
            Color rose = LedgerUiTheme.LogoRose;
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 邮票纸
            RectangleF paper = new RectangleF(cx - 44F * u, cy - 46F * u, 88F * u, 92F * u);
            using (GraphicsPath stamp = PerforatedRect(paper, Math.Max(1.1F, 3.2F * u)))
            {
                using (SolidBrush paperFill = new SolidBrush(Color.FromArgb(255, 253, 250)))
                    graphics.FillPath(paperFill, stamp);
                using (Pen edge = new Pen(LedgerUiTheme.Stroke, Math.Max(1F, 1.6F * u)))
                {
                    edge.LineJoin = LineJoin.Round;
                    graphics.DrawPath(edge, stamp);
                }
            }
            // 纸面淡粉底纹
            LedgerPaint.FillRound(graphics, new RectangleF(cx - 37F * u, cy - 39F * u, 74F * u, 78F * u),
                2.4F * u, Color.FromArgb(110, 255, 231, 239));

            // 潜艇剪影
            using (SolidBrush body = new SolidBrush(rose))
            {
                graphics.FillEllipse(body, cx - 29F * u, cy - 5F * u, 58F * u, 25F * u);
                using (GraphicsPath tower = LedgerPaint.Rounded(new RectangleF(cx - 8F * u, cy - 17F * u, 18F * u, 15F * u), 4.5F * u))
                    graphics.FillPath(body, tower);
                graphics.FillRectangle(body, cx + 2F * u, cy - 27F * u, 4.4F * u, 12F * u);
                graphics.FillPolygon(body, new PointF[]
                {
                    new PointF(cx - 27F * u, cy + 2F * u),
                    new PointF(cx - 38F * u, cy - 8F * u),
                    new PointF(cx - 36F * u, cy + 8F * u),
                    new PointF(cx - 27F * u, cy + 8F * u)
                });
            }
            // 舷窗
            using (SolidBrush porthole = new SolidBrush(LedgerUiTheme.Cream))
            {
                graphics.FillEllipse(porthole, cx - 17F * u, cy + 3F * u, 11F * u, 11F * u);
                graphics.FillEllipse(porthole, cx + 2F * u, cy + 3F * u, 11F * u, 11F * u);
            }
            // 顶部邮票面值线（小装饰）
            using (Pen dash = new Pen(LedgerPaint.Alpha(rose, 120), Math.Max(1F, 2F * u)))
            {
                dash.StartCap = LineCap.Round;
                dash.EndCap = LineCap.Round;
                graphics.DrawLine(dash, cx - 16F * u, cy + 30F * u, cx + 16F * u, cy + 30F * u);
            }
            graphics.Restore(state);
        }

        /// <summary>小邮票方块（标题装饰，不占布局）。</summary>
        internal static void DrawStampChip(Graphics graphics, RectangleF bounds)
        {
            float size = Math.Min(bounds.Width, bounds.Height);
            if (size <= 4F)
                return;
            float x = bounds.Left + (bounds.Width - size) / 2F;
            float y = bounds.Top + (bounds.Height - size) / 2F;
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(x, y, size, size);
            using (GraphicsPath path = PerforatedRect(rect, Math.Max(0.8F, size * 0.10F)))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Cream))
                    graphics.FillPath(fill, path);
                using (Pen pen = new Pen(LedgerUiTheme.Champagne, Math.Max(0.9F, size * 0.07F)))
                {
                    pen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(pen, path);
                }
            }
            float inner = size * 0.36F;
            LedgerPaint.FillRound(graphics,
                new RectangleF(x + (size - inner) / 2F, y + (size - inner) / 2F, inner, inner),
                inner * 0.3F, LedgerUiTheme.Accent);
            graphics.Restore(state);
        }

        /// <summary>利姆萨·罗敏萨灯塔简化剪影（只做水印/装饰，单色）。</summary>
        internal static void DrawLighthouse(Graphics graphics, RectangleF bounds, Color color)
        {
            float w = bounds.Width;
            float h = bounds.Height;
            if (w <= 8F || h <= 8F)
                return;
            float cx = bounds.Left + w / 2F;
            float bottom = bounds.Bottom;
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(color))
            {
                // 礁石基座
                graphics.FillPolygon(brush, new PointF[]
                {
                    new PointF(cx - w * 0.46F, bottom),
                    new PointF(cx - w * 0.30F, bottom - h * 0.10F),
                    new PointF(cx + w * 0.28F, bottom - h * 0.11F),
                    new PointF(cx + w * 0.46F, bottom)
                });
                // 塔身
                graphics.FillPolygon(brush, new PointF[]
                {
                    new PointF(cx - w * 0.17F, bottom - h * 0.09F),
                    new PointF(cx - w * 0.105F, bottom - h * 0.70F),
                    new PointF(cx + w * 0.105F, bottom - h * 0.70F),
                    new PointF(cx + w * 0.17F, bottom - h * 0.09F)
                });
                // 回廊平台
                graphics.FillRectangle(brush, cx - w * 0.21F, bottom - h * 0.77F, w * 0.42F, h * 0.06F);
                // 灯室
                graphics.FillRectangle(brush, cx - w * 0.11F, bottom - h * 0.92F, w * 0.22F, h * 0.14F);
                // 穹顶
                using (GraphicsPath dome = new GraphicsPath())
                {
                    dome.AddArc(cx - w * 0.115F, bottom - h * 0.99F, w * 0.23F, h * 0.14F, 180F, 180F);
                    dome.CloseFigure();
                    graphics.FillPath(brush, dome);
                }
            }
            // 灯光（极淡的射线）
            using (Pen ray = new Pen(LedgerPaint.Alpha(color, 110), Math.Max(0.8F, w * 0.03F)))
            {
                ray.StartCap = LineCap.Round;
                ray.EndCap = LineCap.Round;
                graphics.DrawLine(ray, cx - w * 0.14F, bottom - h * 0.86F, cx - w * 0.42F, bottom - h * 0.93F);
                graphics.DrawLine(ray, cx + w * 0.14F, bottom - h * 0.86F, cx + w * 0.42F, bottom - h * 0.93F);
            }
            graphics.Restore(state);
        }

        /// <summary>圆形邮戳（可旋转）：双环 + 24 段短刻线 + 中央小水晶与取消线。</summary>
        internal static void DrawPostmark(Graphics graphics, RectangleF bounds, Color color)
        {
            DrawPostmark(graphics, bounds, color, -12F);
        }

        internal static void DrawPostmark(Graphics graphics, RectangleF bounds, Color color, float angleDegrees)
        {
            float size = Math.Min(bounds.Width, bounds.Height);
            if (size <= 24F)
                return;
            float cx = bounds.Left + bounds.Width / 2F;
            float cy = bounds.Top + bounds.Height / 2F;
            float r = size / 2F;
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform(cx, cy);
            if (Math.Abs(angleDegrees) > 0.01F)
                graphics.RotateTransform(angleDegrees);

            using (Pen outer = new Pen(color, Math.Max(1.4F, r * 0.055F)))
                graphics.DrawEllipse(outer, -r * 0.94F, -r * 0.94F, r * 1.88F, r * 1.88F);
            using (Pen inner = new Pen(color, Math.Max(1F, r * 0.028F)))
            {
                graphics.DrawEllipse(inner, -r * 0.66F, -r * 0.66F, r * 1.32F, r * 1.32F);
                using (Pen tick = new Pen(color, Math.Max(1F, r * 0.032F)))
                {
                    tick.StartCap = LineCap.Round;
                    tick.EndCap = LineCap.Round;
                    for (int index = 0; index < 24; index++)
                    {
                        double angle = Math.PI * 2D * index / 24D;
                        float cos = (float)Math.Cos(angle);
                        float sin = (float)Math.Sin(angle);
                        graphics.DrawLine(tick, cos * r * 0.72F, sin * r * 0.72F, cos * r * 0.90F, sin * r * 0.90F);
                    }
                }
                // 中央小水晶
                LedgerPaint.DrawSparkle(graphics, 0F, 0F, r * 0.19F, color);
                // 两条取消波浪线
                using (Pen wavy = new Pen(color, Math.Max(1F, r * 0.04F)))
                {
                    wavy.StartCap = LineCap.Round;
                    wavy.EndCap = LineCap.Round;
                    DrawWaveLine(graphics, wavy, -r * 0.44F, r * 0.44F, -r * 0.20F, r * 0.07F);
                    DrawWaveLine(graphics, wavy, -r * 0.44F, r * 0.44F, r * 0.16F, r * 0.05F);
                }
            }
            graphics.Restore(state);
        }

        private static void DrawWaveLine(Graphics graphics, Pen pen, float left, float right, float centerY, float amplitude)
        {
            float span = (right - left) / 2F;
            graphics.DrawBezier(pen,
                left, centerY,
                left + span * 0.5F, centerY - amplitude * 2F,
                left + span * 1.5F, centerY + amplitude * 2F,
                right, centerY);
        }

        /// <summary>邮票齿孔矩形路径：四边各有一圈向内凹的半圆缺口。</summary>
        private static GraphicsPath PerforatedRect(RectangleF rect, float tooth)
        {
            GraphicsPath path = new GraphicsPath();
            if (tooth < 0.35F)
                tooth = 0.35F;
            int columns = Math.Max(2, (int)Math.Round(rect.Width / (tooth * 2.1F)));
            int rows = Math.Max(2, (int)Math.Round(rect.Height / (tooth * 2.1F)));
            float stepX = rect.Width / columns;
            float stepY = rect.Height / rows;
            float tx = Math.Min(tooth, stepX * 0.48F);
            float ty = Math.Min(tooth, stepY * 0.48F);

            path.StartFigure();
            // 上边：左 → 右
            path.AddLine(rect.Left, rect.Top, rect.Left + stepX * 0.5F - tx, rect.Top);
            for (int index = 0; index < columns; index++)
            {
                float x = rect.Left + stepX * (index + 0.5F);
                path.AddArc(x - tx, rect.Top - ty, tx * 2F, ty * 2F, 180F, -180F);
                float nextX = rect.Left + stepX * (index + 1.5F) - tx;
                if (index < columns - 1)
                    path.AddLine(x + tx, rect.Top, nextX, rect.Top);
            }
            path.AddLine(rect.Right - stepX * 0.5F + tx, rect.Top, rect.Right, rect.Top);
            // 右边：上 → 下
            path.AddLine(rect.Right, rect.Top, rect.Right, rect.Top + stepY * 0.5F - ty);
            for (int index = 0; index < rows; index++)
            {
                float y = rect.Top + stepY * (index + 0.5F);
                path.AddArc(rect.Right - tx, y - ty, tx * 2F, ty * 2F, 270F, -180F);
                if (index < rows - 1)
                    path.AddLine(rect.Right, y + ty, rect.Right, y + stepY - ty);
            }
            path.AddLine(rect.Right, rect.Bottom - stepY * 0.5F + ty, rect.Right, rect.Bottom);
            // 下边：右 → 左
            path.AddLine(rect.Right, rect.Bottom, rect.Right - stepX * 0.5F + tx, rect.Bottom);
            for (int index = 0; index < columns; index++)
            {
                float x = rect.Right - stepX * (index + 0.5F);
                path.AddArc(x - tx, rect.Bottom - ty, tx * 2F, ty * 2F, 0F, -180F);
                if (index < columns - 1)
                    path.AddLine(x - tx, rect.Bottom, x - stepX + tx, rect.Bottom);
            }
            path.AddLine(rect.Left + stepX * 0.5F - tx, rect.Bottom, rect.Left, rect.Bottom);
            // 左边：下 → 上
            path.AddLine(rect.Left, rect.Bottom, rect.Left, rect.Bottom - stepY * 0.5F + ty);
            for (int index = 0; index < rows; index++)
            {
                float y = rect.Bottom - stepY * (index + 0.5F);
                path.AddArc(rect.Left - tx, y - ty, tx * 2F, ty * 2F, 90F, -180F);
                if (index < rows - 1)
                    path.AddLine(rect.Left, y - ty, rect.Left, y - stepY + ty);
            }
            path.AddLine(rect.Left, rect.Top + stepY * 0.5F - ty, rect.Left, rect.Top);
            path.CloseFigure();
            return path;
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
            popup.BackColor = LedgerUiTheme.FieldBorder;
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
                using (SolidBrush fill = new SolidBrush(Enabled ? LedgerUiTheme.Field : LedgerUiTheme.Inset))
                    graphics.FillPath(fill, path);
                Color border = focused
                    ? LedgerUiTheme.Accent
                    : (_hover && Enabled ? LedgerUiTheme.FieldBorder : LedgerUiTheme.Stroke);
                using (Pen pen = new Pen(border, focused ? 1.8F : 1.4F))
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
        private Color _dotColor = LedgerUiTheme.Success;

        public LedgerStatusLabel(string text)
            : base(text)
        {
            ForeColor = LedgerUiTheme.Muted;
            Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            TextChanged += delegate { ApplyTone(); };
        }

        /// <summary>状态圆点颜色：成功薄荷、失败珊瑚红、进行中灰粉。</summary>
        public Color DotColor
        {
            get { return _dotColor; }
            set { _dotColor = value; Invalidate(); }
        }

        /// <summary>按现有状态文案前缀自动着色（不改文案本身）。</summary>
        private void ApplyTone()
        {
            string value = Text ?? string.Empty;
            if (value.IndexOf("失败", StringComparison.Ordinal) >= 0 ||
                value.IndexOf("异常", StringComparison.Ordinal) >= 0 ||
                value.IndexOf("无法", StringComparison.Ordinal) >= 0 ||
                value.IndexOf("未完成", StringComparison.Ordinal) >= 0)
            {
                ForeColor = LedgerUiTheme.DangerText;
                _dotColor = LedgerUiTheme.Coral;
            }
            else if (value.IndexOf("已更新", StringComparison.Ordinal) >= 0 ||
                value.IndexOf("就绪", StringComparison.Ordinal) >= 0 ||
                value.IndexOf("最新版本", StringComparison.Ordinal) >= 0)
            {
                ForeColor = LedgerUiTheme.Success;
                _dotColor = LedgerUiTheme.Success;
            }
            else
            {
                ForeColor = LedgerUiTheme.Muted;
                _dotColor = LedgerUiTheme.Muted;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int centerY = Height / 2;
            using (SolidBrush glow = new SolidBrush(LedgerPaint.Alpha(_dotColor, 58)))
                graphics.FillEllipse(glow, 3F, centerY - 5.5F, 11F, 11F);
            using (SolidBrush dot = new SolidBrush(Enabled ? _dotColor : LedgerUiTheme.Stroke))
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

            // 粉白胶囊：纸白底 + 淡粉描边 + 2 逻辑 px 厚纸边
            float edge = 2F;
            float pressShift = Pressed && Enabled ? 1.5F : 0F;
            float edgeHeight = Pressed && Enabled ? 1F : edge;
            RectangleF outer = new RectangleF(0.5F, 0.5F + pressShift, Width - 1F, Height - 1.5F - pressShift);
            float radius = Math.Max(4F, outer.Height / 2F);

            Color top = Enabled ? LedgerUiTheme.Surface : LedgerUiTheme.DisabledFill;
            Color bottom = Enabled ? LedgerUiTheme.SurfaceAlt : LedgerUiTheme.DisabledFill2;
            Color edgeColor = Enabled ? LedgerUiTheme.Edge : Color.FromArgb(244, 230, 237);
            Color borderColor = Enabled ? LedgerUiTheme.PillBorder : LedgerUiTheme.Stroke;
            Color textColor = Enabled ? LedgerUiTheme.AccentStrong : LedgerUiTheme.Muted;
            if (Enabled && Selected)
            {
                top = Color.FromArgb(255, 255, 249, 252);
                bottom = LedgerUiTheme.Hover;
            }
            if (Enabled && Pressed)
            {
                top = LedgerUiTheme.Hover;
                bottom = Color.FromArgb(255, 255, 220, 233);
            }

            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (SolidBrush edgeBrush = new SolidBrush(edgeColor))
                graphics.FillPath(edgeBrush, fullPath);
            RectangleF body = new RectangleF(outer.X, outer.Y, outer.Width, Math.Max(2F, outer.Height - edgeHeight));
            LedgerPaint.FillRoundGradient(graphics, body, Math.Max(2F, body.Height / 2F), top, bottom);
            using (GraphicsPath fullPath = LedgerPaint.Rounded(outer, radius))
            using (Pen border = new Pen(borderColor, 1.3F))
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
            using (Pen line = new Pen(LedgerUiTheme.LineSoft, 1.4F))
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
                ? LedgerUiTheme.Inset
                : (_hover ? Color.FromArgb(255, 255, 244, 248) : LedgerUiTheme.Field);
            using (SolidBrush brush = new SolidBrush(fill))
                graphics.FillRectangle(brush, ClientRectangle);

            using (Pen divider = new Pen(LedgerUiTheme.Stroke, 1.1F))
                graphics.DrawLine(divider, 1F, 4F, 1F, Height - 4F);

            float radius = Height / 2F;
            using (Pen border = new Pen(_hover && enabled ? LedgerUiTheme.FieldBorder : LedgerUiTheme.Stroke, 1.4F))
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
                using (SolidBrush hot = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Accent, 34)))
                    graphics.FillRectangle(hot, 1, _hotPart == 1 ? 1 : Height / 2, Width - 2, Height / 2 - 1);
            }
            using (Pen divider = new Pen(LedgerUiTheme.Stroke, 1.1F))
            {
                graphics.DrawLine(divider, 1F, 3F, 1F, Height - 3F);
                graphics.DrawLine(divider, 3F, Height / 2F, Width - 3F, Height / 2F);
            }

            float radius = Height / 2F;
            using (Pen border = new Pen(LedgerUiTheme.Stroke, 1.4F))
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
            using (SolidBrush fill = new SolidBrush(e.Item.Selected ? LedgerUiTheme.Selection : LedgerUiTheme.Field))
                e.Graphics.FillRectangle(fill, bounds);
        }
    }

    /// <summary>设置区标题：标题前一枚小邮票方块（纯装饰，不改列宽与文字）。</summary>
    internal sealed class LedgerSectionTitle : Label
    {
        private float _uiScale = 1F;

        public LedgerSectionTitle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UseMnemonic = false;
        }

        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 6 || Height <= 6)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float size = 11F * _uiScale;
            RectangleF chip = new RectangleF(Padding.Left, (Height - size) / 2F, size, size);
            LedgerMark.DrawStampChip(graphics, chip);
            int left = Padding.Left + (int)Math.Ceiling(size) + (int)Math.Round(6F * _uiScale);
            Rectangle bounds = new Rectangle(left, 0, Math.Max(1, Width - left - Padding.Right), Height);
            TextRenderer.DrawText(graphics, Text ?? string.Empty, Font, bounds, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>票根右端的「海底邮包」邮票标签：宽度门控显示（逻辑宽 ≥ 1000 才出现）。</summary>
    internal sealed class LedgerStampLabel : Control
    {
        private float _uiScale = 1F;

        public LedgerStampLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = LedgerUiTheme.TicketBg;
            TabStop = false;
            Font = LedgerFonts.Display(8F);   // 约 10.7px 快乐体
            Text = "海底邮包";
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = "海底邮包";
        }

        public float UiScale
        {
            get { return _uiScale; }
            set { _uiScale = value <= 0F ? 1F : value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 6 || Height <= 6)
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            string text = Text ?? string.Empty;
            Size textSize = TextRenderer.MeasureText(text, Font, new Size(4096, 4096),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int textHeight = Math.Min(Height - 1, textSize.Height + 1);
            float textGap = Math.Max(1F, 2F * _uiScale);
            float stampSize = Math.Min(32F * _uiScale, Math.Max(0F, Height - textHeight - textGap));
            if (stampSize >= 10F)
            {
                RectangleF stamp = new RectangleF((Width - stampSize) / 2F, 0F, stampSize, stampSize);
                LedgerMark.DrawSubmarineStamp(graphics, stamp);
            }
            Rectangle textBounds = new Rectangle(0, Height - textHeight, Width, textHeight);
            TextRenderer.DrawText(graphics, text, Font, textBounds, LedgerUiTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
