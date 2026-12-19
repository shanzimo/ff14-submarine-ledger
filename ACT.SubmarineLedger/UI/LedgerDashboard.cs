using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using ACT.SubmarineLedger.Models;
using ACT.SubmarineLedger.Services;

namespace ACT.SubmarineLedger.UI
{
    /// <summary>
    /// 收益看板：左侧物品收益排行（按市场估值 Top 5，带占比条），右侧累计收益趋势（按日累计面积图）。
    /// 纯 GDI+ 自绘，沿用粉白小潜号色板；窄窗口自动上下堆叠并可滚动。
    /// </summary>
    public sealed class LedgerDashboardView : Panel
    {
        private const int MaxRankRows = 5;
        private const int MaxTrendPoints = 180;
        private const float StackBreakpointLogical = 720F;

        private readonly float _dpiScale;
        private readonly Font _titleFont;
        private readonly Font _valueFont;
        private readonly Font _bodyFont;
        private readonly Font _smallFont;
        private readonly Font _rankFont;

        private List<ItemRevenueRank> _ranking = new List<ItemRevenueRank>();
        private int _rankTotalCount;
        private List<DailyRevenuePoint> _trend = new List<DailyRevenuePoint>();
        private LedgerSummary _summary = new LedgerSummary();
        private string _rangeLabel = "全部时间";
        private bool _adjustingScroll;

        public LedgerDashboardView(int hostDpi)
        {
            _dpiScale = hostDpi > 0 ? hostDpi / 96F : 1F;
            _titleFont = LedgerFonts.Display(10.5F);
            _valueFont = LedgerFonts.Display(9.5F);
            _bodyFont = LedgerFonts.Body(9F, FontStyle.Bold);
            _smallFont = LedgerFonts.Body(8F, FontStyle.Regular);
            _rankFont = LedgerFonts.Body(7.5F, FontStyle.Bold);

            DoubleBuffered = true;
            ResizeRedraw = true;
            AutoScroll = true;
            BackColor = LedgerUiTheme.SurfaceAlt;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
        }

        public IList<ItemRevenueRank> Ranking
        {
            get { return _ranking; }
        }

        public IList<DailyRevenuePoint> Trend
        {
            get { return _trend; }
        }

        /// <summary>由界面在每次筛选后调用：重新计算排行与趋势并刷新绘制。</summary>
        public void SetData(IEnumerable<DisplayLootRow> rows, LedgerSummary summary, string rangeLabel)
        {
            List<DisplayLootRow> materialized = rows == null
                ? new List<DisplayLootRow>()
                : new List<DisplayLootRow>(rows);
            List<ItemRevenueRank> allRanks = LedgerAnalytics.BuildItemRanking(materialized, 0);
            _rankTotalCount = allRanks.Count;
            _ranking = allRanks.Count > MaxRankRows ? allRanks.GetRange(0, MaxRankRows) : allRanks;
            _trend = LedgerAnalytics.BuildCumulativeTrend(materialized, MaxTrendPoints);
            _summary = summary ?? new LedgerSummary();
            _rangeLabel = string.IsNullOrWhiteSpace(rangeLabel) ? "全部时间" : rangeLabel;
            UpdateContentSize();
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateContentSize();
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateContentSize();
        }

        private void UpdateContentSize()
        {
            if (_adjustingScroll || IsDisposed)
                return;
            _adjustingScroll = true;
            try
            {
                int outer = Dpi(1);
                int gap = Dpi(10);
                int minTotal;
                if (ClientSize.Width / _dpiScale < StackBreakpointLogical)
                {
                    int rankingHeight = Dpi(188);
                    int trendHeight = Dpi(168);
                    minTotal = outer * 2 + rankingHeight + gap + trendHeight;
                }
                else
                {
                    minTotal = outer * 2 + Dpi(124);
                }
                int requiredHeight = ClientSize.Height >= minTotal ? 0 : minTotal;
                Size target = new Size(0, requiredHeight);
                if (AutoScrollMinSize != target)
                    AutoScrollMinSize = target;
            }
            finally
            {
                _adjustingScroll = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            if (Width <= 10 || Height <= 10)
                return;

            Point scroll = AutoScrollPosition;
            graphics.TranslateTransform(scroll.X, scroll.Y);
            Rectangle rankingRect;
            Rectangle trendRect;
            ComputeLayout(ClientSize.Width, out rankingRect, out trendRect);
            DrawRankingCard(graphics, rankingRect);
            DrawTrendCard(graphics, trendRect);
        }

        private void ComputeLayout(int availableWidth, out Rectangle rankingRect, out Rectangle trendRect)
        {
            int outer = Dpi(1);
            int gap = Dpi(10);
            int contentWidth = Math.Max(0, availableWidth - outer * 2);
            if (availableWidth / _dpiScale < StackBreakpointLogical)
            {
                int rankingHeight = Dpi(188);
                int trendHeight = Math.Max(Dpi(168),
                    ClientSize.Height - outer * 2 - rankingHeight - gap);
                rankingRect = new Rectangle(outer, outer, contentWidth, rankingHeight);
                trendRect = new Rectangle(outer, rankingRect.Bottom + gap, contentWidth, trendHeight);
                return;
            }

            int cardHeight = Math.Max(ClientSize.Height - outer * 2, Dpi(124));
            int cardsWidth = Math.Max(0, contentWidth - gap);
            int rankingWidth = (int)Math.Round(cardsWidth * 0.42F);
            rankingRect = new Rectangle(outer, outer, rankingWidth, cardHeight);
            trendRect = new Rectangle(rankingRect.Right + gap, outer,
                Math.Max(0, cardsWidth - rankingWidth), cardHeight);
        }

        private void DrawCard(Graphics graphics, Rectangle bounds)
        {
            if (bounds.Width <= Dpi(12) || bounds.Height <= Dpi(12))
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = LedgerPaint.Rounded(bounds, Dpi(12)))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Surface))
                    graphics.FillPath(fill, path);
                using (Pen border = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, 110),
                    Math.Max(1.2F, 1.5F * _dpiScale)))
                    graphics.DrawPath(border, path);
            }
        }

        private void DrawRankingCard(Graphics graphics, Rectangle bounds)
        {
            DrawCard(graphics, bounds);
            int pad = Dpi(12);
            int left = bounds.Left + pad;
            int right = bounds.Right - pad;
            int top = bounds.Top + Dpi(8);
            if (right - left < Dpi(30) || bounds.Height < Dpi(36))
                return;

            string title = "物品收益排行";
            int titleHeight = Dpi(20);
            int titleWidth = TextRenderer.MeasureText(title, _titleFont, new Size(2000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            TextRenderer.DrawText(graphics, title, _titleFont,
                new Rectangle(left, top, right - left, titleHeight), LedgerUiTheme.AccentStrong,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            string tag;
            if (_rankTotalCount > _ranking.Count)
                tag = "前 " + _ranking.Count + " / 共 " + _rankTotalCount + " 项";
            else if (_rankTotalCount > 0)
                tag = "共 " + _rankTotalCount + " 项 · 按市场估值";
            else
                tag = "按市场估值";
            int tagLeft = left + titleWidth + Dpi(10);
            if (right - tagLeft > Dpi(24))
            {
                TextRenderer.DrawText(graphics, tag, _smallFont,
                    new Rectangle(tagLeft, top, right - tagLeft, titleHeight), LedgerUiTheme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            int headerBottom = bounds.Top + Dpi(33);
            using (Pen divider = new Pen(LedgerPaint.Alpha(LedgerUiTheme.AccentStrong, 85), 1.2F))
            {
                divider.DashStyle = DashStyle.Dash;
                divider.DashPattern = new float[] { 3F, 2.6F };
                graphics.DrawLine(divider, left, headerBottom, right, headerBottom);
            }

            int rowsTop = headerBottom + Dpi(6);
            bool showNote = _summary.UnpricedRowCount > 0 && bounds.Height >= Dpi(118);
            int noteHeight = showNote ? Dpi(16) : 0;
            int rowsBottom = bounds.Bottom - Dpi(8) - noteHeight;

            if (_ranking.Count == 0)
            {
                DrawCenteredHint(graphics, new Rectangle(left, rowsTop, right - left, rowsBottom - rowsTop),
                    "该范围内暂无已估价物品", "刷新物价或设置手动单价后会出现在这里");
            }
            else
            {
                int rowsHeight = rowsBottom - rowsTop;
                int maxRowsByHeight = rowsHeight / Dpi(17);
                int rowCount = Math.Min(_ranking.Count, Math.Max(0, maxRowsByHeight));
                if (rowCount > 0)
                {
                    int rowHeight = Math.Min(Dpi(32), rowsHeight / rowCount);
                    long maxGil = _ranking[0].EstimatedGil;
                    for (int index = 0; index < rowCount; index++)
                    {
                        Rectangle rowRect = new Rectangle(left, rowsTop + index * rowHeight, right - left, rowHeight);
                        DrawRankingRow(graphics, rowRect, _ranking[index], index, maxGil);
                    }
                }
            }

            if (showNote)
            {
                TextRenderer.DrawText(graphics, "另有 " + _summary.UnpricedRowCount + " 条待估价，未计入排行",
                    _smallFont, new Rectangle(left, bounds.Bottom - Dpi(20), right - left, Dpi(14)),
                    LedgerUiTheme.DangerText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        private void DrawRankingRow(Graphics graphics, Rectangle row, ItemRevenueRank rank, int index, long maxGil)
        {
            if (row.Width < Dpi(60) || row.Height < Dpi(12))
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int circleSize = Math.Min(Dpi(18), Math.Max(Dpi(10), row.Height - Dpi(10)));
            int circleX = row.Left;
            int circleY = row.Top + (row.Height - circleSize) / 2;
            Color circleFill = index == 0
                ? LedgerUiTheme.Gold
                : (index == 1 ? LedgerPaint.Mix(LedgerUiTheme.AccentHover, LedgerUiTheme.Gold, 0.35F) : LedgerUiTheme.Selection);
            Color circleBorder = index == 0
                ? LedgerUiTheme.Ink
                : LedgerPaint.Alpha(LedgerUiTheme.Accent, 140);
            using (SolidBrush fill = new SolidBrush(circleFill))
                graphics.FillEllipse(fill, circleX, circleY, circleSize, circleSize);
            using (Pen border = new Pen(circleBorder, Math.Max(1F, 1.2F * _dpiScale)))
                graphics.DrawEllipse(border, circleX, circleY, circleSize, circleSize);
            using (Font numberFont = LedgerFonts.Body(7.5F, FontStyle.Bold))
                TextRenderer.DrawText(graphics, (index + 1).ToString(CultureInfo.InvariantCulture), numberFont,
                    new Rectangle(circleX, circleY, circleSize, circleSize),
                    index == 0 ? LedgerUiTheme.PrimaryText : LedgerUiTheme.AccentStrong,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            int textLeft = circleX + circleSize + Dpi(8);
            int gilReserve = Math.Min(Dpi(104), Math.Max(Dpi(56), row.Width / 3));
            int gilLeft = row.Right - gilReserve;
            bool showQuantity = row.Width >= Dpi(250);
            int quantityReserve = showQuantity ? Dpi(42) : 0;

            string name = (rank.ItemName ?? string.Empty) + (rank.IsHq ? "  HQ" : string.Empty);
            int nameRight = gilLeft - quantityReserve - Dpi(4);
            if (nameRight > textLeft + Dpi(8))
            {
                Rectangle nameRect = new Rectangle(textLeft, row.Top, nameRight - textLeft,
                    Math.Max(Dpi(12), row.Height - Dpi(4)));
                TextRenderer.DrawText(graphics, name, _bodyFont, nameRect, LedgerUiTheme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            if (showQuantity)
            {
                TextRenderer.DrawText(graphics, "×" + rank.Quantity.ToString("N0", CultureInfo.InvariantCulture),
                    _smallFont,
                    new Rectangle(gilLeft - quantityReserve, row.Top, quantityReserve - Dpi(4),
                        Math.Max(Dpi(12), row.Height - Dpi(4))),
                    LedgerUiTheme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            TextRenderer.DrawText(graphics, FormatGil(rank.EstimatedGil) + " Gil", _valueFont,
                new Rectangle(gilLeft, row.Top, gilReserve, Math.Max(Dpi(12), row.Height - Dpi(4))),
                LedgerUiTheme.AccentStrong,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (row.Height >= Dpi(21) && maxGil > 0)
            {
                int barHeight = Math.Max(Dpi(2), Dpi(3));
                int barTop = row.Bottom - Dpi(4);
                Rectangle track = new Rectangle(textLeft, barTop, Math.Max(0, row.Right - textLeft), barHeight);
                if (track.Width > barHeight)
                {
                    using (GraphicsPath trackPath = LedgerPaint.Rounded(track, barHeight / 2F))
                    using (SolidBrush trackBrush = new SolidBrush(LedgerUiTheme.Inset))
                        graphics.FillPath(trackBrush, trackPath);
                    double ratio = (double)rank.EstimatedGil / maxGil;
                    if (ratio > 0.015D)
                    {
                        if (ratio > 1D)
                            ratio = 1D;
                        int fillWidth = Math.Max(barHeight, (int)Math.Round(track.Width * ratio));
                        Rectangle fillRect = new Rectangle(track.X, track.Y, Math.Min(track.Width, fillWidth), barHeight);
                        using (GraphicsPath fillPath = LedgerPaint.Rounded(fillRect, barHeight / 2F))
                        using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                            new Rectangle(fillRect.X, fillRect.Y, Math.Max(1, fillRect.Width), fillRect.Height + 1),
                            LedgerUiTheme.AccentHover, LedgerUiTheme.AccentStrong, LinearGradientMode.Horizontal))
                            graphics.FillPath(fillBrush, fillPath);
                    }
                }
            }
        }

        private void DrawTrendCard(Graphics graphics, Rectangle bounds)
        {
            DrawCard(graphics, bounds);
            int pad = Dpi(12);
            int left = bounds.Left + pad;
            int right = bounds.Right - pad;
            int top = bounds.Top + Dpi(8);
            if (right - left < Dpi(30) || bounds.Height < Dpi(44))
                return;

            int titleHeight = Dpi(20);
            string title = "累计收益趋势";
            int titleWidth = TextRenderer.MeasureText(title, _titleFont, new Size(2000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            TextRenderer.DrawText(graphics, title, _titleFont,
                new Rectangle(left, top, right - left, titleHeight), LedgerUiTheme.AccentStrong,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            string totalText = _summary.HasOverflow
                ? "金额超出显示范围"
                : "累计 " + FormatGil(_summary.TotalEstimatedGil) + " Gil";
            int totalWidth = TextRenderer.MeasureText(totalText, _valueFont, new Size(2000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int totalLeft = right - totalWidth - Dpi(2);
            if (totalLeft > left + titleWidth + Dpi(8))
            {
                TextRenderer.DrawText(graphics, totalText, _valueFont,
                    new Rectangle(totalLeft, top, totalWidth + Dpi(2), titleHeight), LedgerUiTheme.AccentStrong,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            Rectangle subtitleRect = new Rectangle(left, top + Dpi(18), right - left, Dpi(14));
            if (subtitleRect.Bottom < bounds.Bottom - Dpi(10))
            {
                TextRenderer.DrawText(graphics, _rangeLabel + " · 仅统计已估价条目", _smallFont,
                    subtitleRect, LedgerUiTheme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            int chartTop = top + Dpi(38);
            int axisHeight = Dpi(16);
            int chartBottom = bounds.Bottom - Dpi(6) - axisHeight;
            Rectangle chartRect = new Rectangle(left, chartTop, right - left, chartBottom - chartTop);
            if (chartRect.Height < Dpi(20))
                return;

            if (_trend.Count == 0)
            {
                DrawCenteredHint(graphics, chartRect, "该范围内暂无已估价记录", null);
                return;
            }

            int gutter = Math.Min(Dpi(48), Math.Max(Dpi(28), chartRect.Width / 5));
            int plotLeft = chartRect.Left + gutter;
            int plotRight = chartRect.Right - Dpi(6);
            int plotTop = chartRect.Top + Dpi(6);
            int plotBottom = chartRect.Bottom;
            if (plotRight - plotLeft < Dpi(20) || plotBottom - plotTop < Dpi(12))
                return;

            long maxValue = _trend[_trend.Count - 1].CumulativeGil;
            if (maxValue < 0)
                maxValue = 0;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // 横向网格线与 Y 轴刻度
            for (int step = 0; step <= 2; step++)
            {
                float level = step / 2F;
                int y = (int)Math.Round(plotBottom - (plotBottom - plotTop) * level);
                using (Pen grid = new Pen(LedgerPaint.Alpha(LedgerUiTheme.Accent, step == 0 ? 85 : 43),
                    step == 0 ? 1.2F : 1F))
                {
                    if (step != 0)
                    {
                        grid.DashStyle = DashStyle.Dash;
                        grid.DashPattern = new float[] { 2.5F, 3F };
                    }
                    graphics.DrawLine(grid, plotLeft, y, plotRight, y);
                }
            }

            int labelHeight = Dpi(13);
            TextRenderer.DrawText(graphics, FormatGil(maxValue), _smallFont,
                new Rectangle(chartRect.Left, plotTop - labelHeight / 2, gutter - Dpi(6), labelHeight),
                LedgerUiTheme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(graphics, "0", _smallFont,
                new Rectangle(chartRect.Left, plotBottom - labelHeight / 2, gutter - Dpi(6), labelHeight),
                LedgerUiTheme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            List<PointF> points = new List<PointF>(_trend.Count);
            for (int index = 0; index < _trend.Count; index++)
            {
                float x = _trend.Count == 1
                    ? plotLeft + (plotRight - plotLeft) / 2F
                    : plotLeft + (plotRight - plotLeft) * index / (float)(_trend.Count - 1);
                double ratio = maxValue <= 0 ? 0D : (double)_trend[index].CumulativeGil / maxValue;
                if (ratio < 0D)
                    ratio = 0D;
                if (ratio > 1D)
                    ratio = 1D;
                float y = plotBottom - (float)((plotBottom - plotTop) * ratio);
                points.Add(new PointF(x, y));
            }

            // 渐变面积
            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddLine(points[0].X, plotBottom, points[0].X, points[0].Y);
                for (int index = 1; index < points.Count; index++)
                    area.AddLine(points[index - 1], points[index]);
                area.AddLine(points[points.Count - 1].X, points[points.Count - 1].Y,
                    points[points.Count - 1].X, plotBottom);
                area.CloseFigure();
                RectangleF gradientBounds = new RectangleF(plotLeft, plotTop,
                    Math.Max(1F, plotRight - plotLeft), Math.Max(1F, plotBottom - plotTop));
                using (LinearGradientBrush fill = new LinearGradientBrush(gradientBounds,
                    LedgerPaint.Alpha(LedgerUiTheme.Accent, 112), LedgerPaint.Alpha(LedgerUiTheme.Accent, 10),
                    LinearGradientMode.Vertical))
                    graphics.FillPath(fill, area);
            }

            // 折线
            using (Pen line = new Pen(LedgerUiTheme.AccentStrong, Math.Max(1.6F, 2F * _dpiScale)))
            {
                line.LineJoin = LineJoin.Round;
                line.StartCap = LineCap.Round;
                line.EndCap = LineCap.Round;
                if (points.Count > 1)
                    graphics.DrawLines(line, points.ToArray());
            }

            // 数据点
            if (points.Count <= 32)
            {
                float dotRadius = Math.Max(2.2F, 2.6F * _dpiScale);
                foreach (PointF point in points)
                {
                    using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Surface))
                        graphics.FillEllipse(fill, point.X - dotRadius, point.Y - dotRadius,
                            dotRadius * 2F, dotRadius * 2F);
                    using (Pen border = new Pen(LedgerUiTheme.AccentStrong, Math.Max(1.2F, 1.5F * _dpiScale)))
                        graphics.DrawEllipse(border, point.X - dotRadius, point.Y - dotRadius,
                            dotRadius * 2F, dotRadius * 2F);
                }
            }

            // 末端高亮圆点
            PointF lastPoint = points[points.Count - 1];
            float lastRadius = Math.Max(3.2F, 4F * _dpiScale);
            using (SolidBrush halo = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Accent, 70)))
                graphics.FillEllipse(halo, lastPoint.X - lastRadius * 2F, lastPoint.Y - lastRadius * 2F,
                    lastRadius * 4F, lastRadius * 4F);
            using (SolidBrush fill = new SolidBrush(LedgerUiTheme.AccentStrong))
                graphics.FillEllipse(fill, lastPoint.X - lastRadius, lastPoint.Y - lastRadius,
                    lastRadius * 2F, lastRadius * 2F);
            using (Pen ring = new Pen(LedgerUiTheme.Surface, Math.Max(1.4F, 1.8F * _dpiScale)))
                graphics.DrawEllipse(ring, lastPoint.X - lastRadius, lastPoint.Y - lastRadius,
                    lastRadius * 2F, lastRadius * 2F);

            // X 轴日期
            string firstDate = _trend[0].Date.ToString("MM-dd", CultureInfo.InvariantCulture);
            string lastDate = _trend[_trend.Count - 1].Date.ToString("MM-dd", CultureInfo.InvariantCulture);
            int axisTop = plotBottom + Dpi(3);
            TextRenderer.DrawText(graphics, firstDate, _smallFont,
                new Rectangle(plotLeft, axisTop, Dpi(60), axisHeight), LedgerUiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(graphics, lastDate, _smallFont,
                new Rectangle(plotRight - Dpi(60), axisTop, Dpi(60), axisHeight), LedgerUiTheme.Muted,
                TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private void DrawCenteredHint(Graphics graphics, Rectangle bounds, string title, string description)
        {
            if (bounds.Width < Dpi(60) || bounds.Height < Dpi(22))
                return;
            int titleHeight = Dpi(20);
            int totalHeight = titleHeight + (string.IsNullOrEmpty(description) ? 0 : Dpi(16));
            int top = bounds.Top + Math.Max(0, (bounds.Height - totalHeight) / 2);
            TextRenderer.DrawText(graphics, title, _bodyFont,
                new Rectangle(bounds.Left, top, bounds.Width, titleHeight), LedgerUiTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(description) && top + titleHeight + Dpi(16) <= bounds.Bottom)
            {
                TextRenderer.DrawText(graphics, description, _smallFont,
                    new Rectangle(bounds.Left, top + titleHeight, bounds.Width, Dpi(16)), LedgerUiTheme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        internal static string FormatGil(long value)
        {
            if (value < 0)
                value = 0;
            if (value >= 100000000L)
                return (value / 100000000D).ToString("0.##", CultureInfo.InvariantCulture) + "亿";
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private int Dpi(float logicalPixels)
        {
            return (int)Math.Round(logicalPixels * _dpiScale, MidpointRounding.AwayFromZero);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _valueFont.Dispose();
                _bodyFont.Dispose();
                _smallFont.Dispose();
                _rankFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
