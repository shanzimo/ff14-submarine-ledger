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
        private readonly Font _bodyFont;
        private readonly Font _smallFont;
        private readonly Font _rankFont;
        private readonly Font _metricFont;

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
            _bodyFont = LedgerFonts.Body(9F, FontStyle.Bold);
            _smallFont = LedgerFonts.Body(8F, FontStyle.Regular);
            _rankFont = LedgerFonts.Body(7.5F, FontStyle.Bold);
            _metricFont = LedgerFonts.Body(8.5F, FontStyle.Bold);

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

            int contentWidth = right - left;
            bool showQuantity = contentWidth >= Dpi(300);
            int qtyReserve = showQuantity ? Dpi(40) : 0;
            int metricWidth = (contentWidth - Dpi(26) - qtyReserve - Dpi(8) - Dpi(100)) / 2;
            if (metricWidth < Dpi(58))
                metricWidth = Dpi(58);
            if (metricWidth > Dpi(96))
                metricWidth = Dpi(96);
            int shopColLeft = right - metricWidth;
            int marketColLeft = shopColLeft - Dpi(4) - metricWidth;

            int titleHeight = Dpi(20);
            string title = "物品收益排行";
            int titleWidth = TextRenderer.MeasureText(title, _titleFont, new Size(2000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            TextRenderer.DrawText(graphics, title, _titleFont,
                new Rectangle(left, top, right - left, titleHeight), LedgerUiTheme.AccentStrong,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            // 右上方两列数值的列标题
            TextRenderer.DrawText(graphics, "市场估值", _rankFont,
                new Rectangle(marketColLeft, top, metricWidth, titleHeight), LedgerUiTheme.AccentStrong,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(graphics, "商店回收", _rankFont,
                new Rectangle(shopColLeft, top, metricWidth, titleHeight), LedgerUiTheme.ShopHeader,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            string tag = "按市场估值排序";
            if (_rankTotalCount > _ranking.Count)
                tag += " · 前 " + _ranking.Count + " / 共 " + _rankTotalCount + " 项";
            else if (_rankTotalCount > 0)
                tag += " · 共 " + _rankTotalCount + " 项";
            int tagLeft = left + titleWidth + Dpi(8);
            int tagRight = marketColLeft - Dpi(8);
            if (tagRight - tagLeft > Dpi(30))
            {
                TextRenderer.DrawText(graphics, tag, _smallFont,
                    new Rectangle(tagLeft, top, tagRight - tagLeft, titleHeight), LedgerUiTheme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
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
                    "该范围内暂无估值物品", "刷新物价或设置手动单价后会出现在这里");
            }
            else
            {
                int rowsHeight = rowsBottom - rowsTop;
                int maxRowsByHeight = rowsHeight / Dpi(18);
                int rowCount = Math.Min(_ranking.Count, Math.Max(0, maxRowsByHeight));
                if (rowCount > 0)
                {
                    int rowHeight = Math.Min(Dpi(32), rowsHeight / rowCount);
                    long maxMarket = 0;
                    long maxShop = 0;
                    for (int index = 0; index < rowCount; index++)
                    {
                        if (_ranking[index].EstimatedGil > maxMarket)
                            maxMarket = _ranking[index].EstimatedGil;
                        if (_ranking[index].ShopGil > maxShop)
                            maxShop = _ranking[index].ShopGil;
                    }
                    for (int index = 0; index < rowCount; index++)
                    {
                        Rectangle rowRect = new Rectangle(left, rowsTop + index * rowHeight, right - left, rowHeight);
                        DrawRankingRow(graphics, rowRect, _ranking[index], index, maxMarket, maxShop,
                            marketColLeft, metricWidth, shopColLeft, qtyReserve);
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

        private void DrawRankingRow(Graphics graphics, Rectangle row, ItemRevenueRank rank, int index,
            long maxMarket, long maxShop, int marketColLeft, int metricWidth, int shopColLeft, int qtyReserve)
        {
            if (row.Width < Dpi(60) || row.Height < Dpi(12))
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            bool drawBars = row.Height >= Dpi(26) && (maxMarket > 0 || maxShop > 0);
            int contentHeight = drawBars ? row.Height - Dpi(8) : row.Height;

            int circleSize = Math.Min(Dpi(18), Math.Max(Dpi(10), contentHeight - Dpi(4)));
            int circleX = row.Left;
            int circleY = row.Top + (contentHeight - circleSize) / 2;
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
            TextRenderer.DrawText(graphics, (index + 1).ToString(CultureInfo.InvariantCulture), _rankFont,
                new Rectangle(circleX, circleY, circleSize, circleSize),
                index == 0 ? LedgerUiTheme.PrimaryText : LedgerUiTheme.AccentStrong,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            int textLeft = circleX + circleSize + Dpi(8);
            int nameRight = marketColLeft - qtyReserve - Dpi(4);
            string name = (rank.ItemName ?? string.Empty) + (rank.IsHq ? "  HQ" : string.Empty);
            if (nameRight > textLeft + Dpi(8))
            {
                Rectangle nameRect = new Rectangle(textLeft, row.Top, nameRight - textLeft, contentHeight);
                TextRenderer.DrawText(graphics, name, _bodyFont, nameRect, LedgerUiTheme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            if (qtyReserve > 0)
            {
                TextRenderer.DrawText(graphics, "×" + rank.Quantity.ToString("N0", CultureInfo.InvariantCulture),
                    _smallFont,
                    new Rectangle(marketColLeft - qtyReserve, row.Top, qtyReserve - Dpi(4), contentHeight),
                    LedgerUiTheme.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            string unitSuffix = metricWidth >= Dpi(80) ? " Gil" : string.Empty;
            TextRenderer.DrawText(graphics, FormatGil(rank.EstimatedGil) + unitSuffix, _metricFont,
                new Rectangle(marketColLeft, row.Top, metricWidth, contentHeight), LedgerUiTheme.AccentStrong,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(graphics, FormatGil(rank.ShopGil) + unitSuffix, _metricFont,
                new Rectangle(shopColLeft, row.Top, metricWidth, contentHeight), LedgerUiTheme.ShopHeader,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (drawBars)
            {
                int barHeight = Math.Max(Dpi(2), Dpi(2.5F));
                int trackLeft = textLeft;
                int trackWidth = Math.Max(0, row.Right - textLeft);
                int shopBarTop = row.Bottom - Dpi(3) - barHeight;
                int marketBarTop = shopBarTop - Dpi(2) - barHeight;
                DrawMetricBar(graphics, new Rectangle(trackLeft, marketBarTop, trackWidth, barHeight),
                    maxMarket > 0 ? (double)rank.EstimatedGil / maxMarket : 0D,
                    LedgerUiTheme.AccentHover, LedgerUiTheme.AccentStrong);
                DrawMetricBar(graphics, new Rectangle(trackLeft, shopBarTop, trackWidth, barHeight),
                    maxShop > 0 ? (double)rank.ShopGil / maxShop : 0D,
                    LedgerUiTheme.Gold, LedgerUiTheme.ShopHeader);
            }
        }

        private void DrawMetricBar(Graphics graphics, Rectangle track, double ratio, Color start, Color end)
        {
            if (track.Width <= track.Height || track.Height <= 0)
                return;
            using (GraphicsPath trackPath = LedgerPaint.Rounded(track, track.Height / 2F))
            using (SolidBrush trackBrush = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Stroke, 95)))
                graphics.FillPath(trackBrush, trackPath);
            if (ratio <= 0.015D)
                return;
            if (ratio > 1D)
                ratio = 1D;
            int fillWidth = Math.Max(track.Height, (int)Math.Round(track.Width * ratio));
            Rectangle fillRect = new Rectangle(track.X, track.Y, Math.Min(track.Width, fillWidth), track.Height);
            using (GraphicsPath fillPath = LedgerPaint.Rounded(fillRect, track.Height / 2F))
            using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                new Rectangle(fillRect.X, fillRect.Y, Math.Max(1, fillRect.Width), fillRect.Height + 1),
                start, end, LinearGradientMode.Horizontal))
                graphics.FillPath(fillBrush, fillPath);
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

            // 右上角图例：市场估价 / 商店回收，两套累计值分列
            string marketLegend = _summary.HasOverflow
                ? "市场 溢出"
                : "市场 " + FormatGil(_summary.TotalEstimatedGil);
            string shopLegend = _summary.HasShopOverflow
                ? "回收 溢出"
                : "回收 " + FormatGil(_summary.TotalShopGil);
            int dotSize = Math.Max(Dpi(5), 5);
            int dotGap = Dpi(3);
            int chipGap = Dpi(10);
            int marketLegendWidth = TextRenderer.MeasureText(marketLegend, _metricFont, new Size(2000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int shopLegendWidth = TextRenderer.MeasureText(shopLegend, _metricFont, new Size(2000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int legendWidth = dotSize + dotGap + marketLegendWidth + chipGap + dotSize + dotGap + shopLegendWidth;
            int legendLeft = right - legendWidth;
            if (legendLeft > left + titleWidth + Dpi(8))
            {
                DrawLegendItem(graphics, ref legendLeft, top, titleHeight, dotSize, dotGap,
                    marketLegend, marketLegendWidth, LedgerUiTheme.AccentStrong);
                legendLeft += chipGap;
                DrawLegendItem(graphics, ref legendLeft, top, titleHeight, dotSize, dotGap,
                    shopLegend, shopLegendWidth, LedgerUiTheme.ShopHeader);
            }

            Rectangle subtitleRect = new Rectangle(left, top + Dpi(18), right - left, Dpi(14));
            if (subtitleRect.Bottom < bounds.Bottom - Dpi(10))
            {
                TextRenderer.DrawText(graphics, _rangeLabel + " · 市场按已估价条目，回收按商店静态价", _smallFont,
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
                DrawCenteredHint(graphics, chartRect, "该范围内暂无估价记录", null);
                return;
            }

            int leftGutter = Math.Min(Dpi(48), Math.Max(Dpi(28), chartRect.Width / 5));
            int rightGutter = leftGutter;
            int plotLeft = chartRect.Left + leftGutter;
            int plotRight = chartRect.Right - rightGutter;
            int plotTop = chartRect.Top + Dpi(6);
            int plotBottom = chartRect.Bottom;
            if (plotRight - plotLeft < Dpi(20) || plotBottom - plotTop < Dpi(12))
                return;

            long marketMax = _trend[_trend.Count - 1].CumulativeGil;
            if (marketMax < 0)
                marketMax = 0;
            long shopMax = _trend[_trend.Count - 1].CumulativeShopGil;
            if (shopMax < 0)
                shopMax = 0;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // 横向网格线与左右双轴刻度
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
            DrawAxisLabel(graphics, FormatGil(marketMax),
                new Rectangle(chartRect.Left, plotTop - labelHeight / 2, leftGutter - Dpi(6), labelHeight),
                LedgerUiTheme.AccentStrong, true);
            DrawAxisLabel(graphics, "0",
                new Rectangle(chartRect.Left, plotBottom - labelHeight / 2, leftGutter - Dpi(6), labelHeight),
                LedgerUiTheme.Muted, true);
            DrawAxisLabel(graphics, FormatGil(shopMax),
                new Rectangle(plotRight + Dpi(4), plotTop - labelHeight / 2, rightGutter - Dpi(6), labelHeight),
                LedgerUiTheme.ShopHeader, false);
            DrawAxisLabel(graphics, "0",
                new Rectangle(plotRight + Dpi(4), plotBottom - labelHeight / 2, rightGutter - Dpi(6), labelHeight),
                LedgerUiTheme.Muted, false);

            List<PointF> marketPoints = new List<PointF>(_trend.Count);
            List<PointF> shopPoints = new List<PointF>(_trend.Count);
            for (int index = 0; index < _trend.Count; index++)
            {
                float x = _trend.Count == 1
                    ? plotLeft + (plotRight - plotLeft) / 2F
                    : plotLeft + (plotRight - plotLeft) * index / (float)(_trend.Count - 1);
                float yMarket = plotBottom - (float)((plotBottom - plotTop) *
                    ScaleRatio(_trend[index].CumulativeGil, marketMax));
                float yShop = plotBottom - (float)((plotBottom - plotTop) *
                    ScaleRatio(_trend[index].CumulativeShopGil, shopMax));
                marketPoints.Add(new PointF(x, yMarket));
                shopPoints.Add(new PointF(x, yShop));
            }

            bool hasMarket = marketMax > 0;
            bool hasShop = shopMax > 0;

            // 市场估价：粉色渐变面积 + 折线
            if (hasMarket)
            {
                using (GraphicsPath area = new GraphicsPath())
                {
                    area.AddLine(marketPoints[0].X, plotBottom, marketPoints[0].X, marketPoints[0].Y);
                    for (int index = 1; index < marketPoints.Count; index++)
                        area.AddLine(marketPoints[index - 1], marketPoints[index]);
                    area.AddLine(marketPoints[marketPoints.Count - 1].X, marketPoints[marketPoints.Count - 1].Y,
                        marketPoints[marketPoints.Count - 1].X, plotBottom);
                    area.CloseFigure();
                    RectangleF gradientBounds = new RectangleF(plotLeft, plotTop,
                        Math.Max(1F, plotRight - plotLeft), Math.Max(1F, plotBottom - plotTop));
                    using (LinearGradientBrush fill = new LinearGradientBrush(gradientBounds,
                        LedgerPaint.Alpha(LedgerUiTheme.Accent, 112),
                        LedgerPaint.Alpha(LedgerUiTheme.Accent, 10), LinearGradientMode.Vertical))
                        graphics.FillPath(fill, area);
                }
                using (Pen line = new Pen(LedgerUiTheme.AccentStrong, Math.Max(1.6F, 2F * _dpiScale)))
                {
                    line.LineJoin = LineJoin.Round;
                    line.StartCap = LineCap.Round;
                    line.EndCap = LineCap.Round;
                    if (marketPoints.Count > 1)
                        graphics.DrawLines(line, marketPoints.ToArray());
                }
            }

            // 商店回收：琥珀色折线（用右侧独立刻度）
            if (hasShop)
            {
                using (Pen shopLine = new Pen(LedgerUiTheme.ShopHeader, Math.Max(1.5F, 1.9F * _dpiScale)))
                {
                    shopLine.LineJoin = LineJoin.Round;
                    shopLine.StartCap = LineCap.Round;
                    shopLine.EndCap = LineCap.Round;
                    if (shopPoints.Count > 1)
                        graphics.DrawLines(shopLine, shopPoints.ToArray());
                }
            }

            // 数据点
            if (marketPoints.Count <= 32 && hasMarket)
            {
                float dotRadius = Math.Max(2.2F, 2.6F * _dpiScale);
                foreach (PointF point in marketPoints)
                {
                    using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Surface))
                        graphics.FillEllipse(fill, point.X - dotRadius, point.Y - dotRadius,
                            dotRadius * 2F, dotRadius * 2F);
                    using (Pen border = new Pen(LedgerUiTheme.AccentStrong, Math.Max(1.2F, 1.5F * _dpiScale)))
                        graphics.DrawEllipse(border, point.X - dotRadius, point.Y - dotRadius,
                            dotRadius * 2F, dotRadius * 2F);
                }
            }
            if (shopPoints.Count <= 32 && hasShop)
            {
                float shopDotRadius = Math.Max(1.8F, 2.1F * _dpiScale);
                foreach (PointF point in shopPoints)
                {
                    using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Surface))
                        graphics.FillEllipse(fill, point.X - shopDotRadius, point.Y - shopDotRadius,
                            shopDotRadius * 2F, shopDotRadius * 2F);
                    using (Pen border = new Pen(LedgerUiTheme.ShopHeader, Math.Max(1.1F, 1.4F * _dpiScale)))
                        graphics.DrawEllipse(border, point.X - shopDotRadius, point.Y - shopDotRadius,
                            shopDotRadius * 2F, shopDotRadius * 2F);
                }
            }

            // 末端高亮圆点（两种估值各自的最末点）
            if (hasMarket)
            {
                PointF lastMarket = marketPoints[marketPoints.Count - 1];
                float lastRadius = Math.Max(3.2F, 4F * _dpiScale);
                using (SolidBrush halo = new SolidBrush(LedgerPaint.Alpha(LedgerUiTheme.Accent, 70)))
                    graphics.FillEllipse(halo, lastMarket.X - lastRadius * 2F, lastMarket.Y - lastRadius * 2F,
                        lastRadius * 4F, lastRadius * 4F);
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.AccentStrong))
                    graphics.FillEllipse(fill, lastMarket.X - lastRadius, lastMarket.Y - lastRadius,
                        lastRadius * 2F, lastRadius * 2F);
                using (Pen ring = new Pen(LedgerUiTheme.Surface, Math.Max(1.4F, 1.8F * _dpiScale)))
                    graphics.DrawEllipse(ring, lastMarket.X - lastRadius, lastMarket.Y - lastRadius,
                        lastRadius * 2F, lastRadius * 2F);
            }
            if (hasShop)
            {
                PointF lastShop = shopPoints[shopPoints.Count - 1];
                float shopRadius = Math.Max(2.4F, 2.9F * _dpiScale);
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.ShopHeader))
                    graphics.FillEllipse(fill, lastShop.X - shopRadius, lastShop.Y - shopRadius,
                        shopRadius * 2F, shopRadius * 2F);
                using (Pen ring = new Pen(LedgerUiTheme.Surface, Math.Max(1.2F, 1.5F * _dpiScale)))
                    graphics.DrawEllipse(ring, lastShop.X - shopRadius, lastShop.Y - shopRadius,
                        shopRadius * 2F, shopRadius * 2F);
            }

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

        private void DrawLegendItem(Graphics graphics, ref int x, int top, int titleHeight,
            int dotSize, int dotGap, string text, int textWidth, Color color)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float dotY = top + (titleHeight - dotSize) / 2F;
            using (SolidBrush dot = new SolidBrush(color))
                graphics.FillEllipse(dot, x, dotY, dotSize, dotSize);
            x += dotSize + dotGap;
            TextRenderer.DrawText(graphics, text, _metricFont,
                new Rectangle(x, top, textWidth + Dpi(2), titleHeight), color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            x += textWidth;
        }

        private void DrawAxisLabel(Graphics graphics, string text, Rectangle bounds, Color color, bool alignRight)
        {
            TextRenderer.DrawText(graphics, text, _smallFont, bounds, color,
                (alignRight ? TextFormatFlags.Right : TextFormatFlags.Left) |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private static double ScaleRatio(long value, long max)
        {
            if (max <= 0 || value <= 0)
                return 0D;
            double ratio = (double)value / max;
            return ratio > 1D ? 1D : ratio;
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
                _bodyFont.Dispose();
                _smallFont.Dispose();
                _rankFont.Dispose();
                _metricFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
