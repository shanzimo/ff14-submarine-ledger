using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.UI
{
    public sealed class ManualPriceDialog : Form
    {
        private readonly NumericUpDown _priceInput;
        private readonly float _dpiScale;

        public long UnitPrice { get; private set; }

        public ManualPriceDialog(DisplayLootRow row)
            : this(row, 96)
        {
        }

        public ManualPriceDialog(DisplayLootRow row, int hostDpi)
        {
            _dpiScale = hostDpi > 0 ? hostDpi / 96F : 1F;
            float scale = _dpiScale;
            Text = "设置手动单价";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Width = Dpi(420, scale);
            Height = Dpi(210, scale);
            Font = LedgerFonts.Body(9F, FontStyle.Regular);
            BackColor = LedgerUiTheme.TicketBg;
            ForeColor = LedgerUiTheme.Text;
            DoubleBuffered = true;
            KeyPreview = true;

            Label titleLabel = CreateDialogLabel("设置手动单价", LedgerFonts.Display(15F), LedgerUiTheme.Text,
                ContentAlignment.MiddleLeft);
            SetScaledBounds(titleLabel, 62, 13, 300, 26, scale);

            Label subtitleLabel = CreateDialogLabel("填写后，这件物品都改用这里的手动单价。",
                LedgerFonts.Body(8F, FontStyle.Regular), LedgerUiTheme.Muted, ContentAlignment.MiddleLeft);
            SetScaledBounds(subtitleLabel, 62, 40, 340, 18, scale);

            Label itemNameLabel = CreateDialogLabel(row.ItemName ?? string.Empty,
                LedgerFonts.Body(10F, FontStyle.Bold), LedgerUiTheme.Text, ContentAlignment.MiddleLeft);
            SetScaledBounds(itemNameLabel, 32, 66, 230, 20, scale);

            Label itemMetaLabel = CreateDialogLabel(
                "编号 " + row.ItemId + "  ·  " + (row.IsHq ? "优质" : "普通") + "  ·  数量 " + row.Quantity,
                LedgerFonts.Body(8F, FontStyle.Regular), LedgerUiTheme.Muted, ContentAlignment.MiddleLeft);
            SetScaledBounds(itemMetaLabel, 32, 86, 230, 16, scale);

            Label refCaptionLabel = CreateDialogLabel("当前市场单价", LedgerFonts.Body(7.5F, FontStyle.Bold),
                LedgerUiTheme.Muted, ContentAlignment.MiddleRight);
            SetScaledBounds(refCaptionLabel, 262, 66, 126, 15, scale);

            string refText = row.UnitPrice.HasValue
                ? row.UnitPrice.Value.ToString("N0", CultureInfo.InvariantCulture) + " 金币"
                : "暂无市场价";
            Label refValueLabel = CreateDialogLabel(refText, LedgerFonts.Body(9F, FontStyle.Bold),
                row.UnitPrice.HasValue ? LedgerUiTheme.Money : LedgerUiTheme.Plum, ContentAlignment.MiddleRight);
            SetScaledBounds(refValueLabel, 262, 82, 126, 20, scale);

            Label priceLabel = CreateDialogLabel("手动单价（金币）", LedgerFonts.Body(8F, FontStyle.Bold),
                LedgerUiTheme.Accent, ContentAlignment.MiddleLeft);
            SetScaledBounds(priceLabel, 22, 114, 200, 16, scale);

            _priceInput = new NumericUpDown();
            _priceInput.Minimum = 0;
            _priceInput.Maximum = 1000000000000M;
            _priceInput.ThousandsSeparator = true;
            _priceInput.BackColor = LedgerUiTheme.Field;
            _priceInput.ForeColor = LedgerUiTheme.Money;
            _priceInput.BorderStyle = BorderStyle.FixedSingle;
            _priceInput.Font = LedgerFonts.Body(10F, FontStyle.Bold);
            _priceInput.TextAlign = HorizontalAlignment.Right;
            _priceInput.Value = row.UnitPrice.HasValue && row.UnitPrice.Value >= 0
                ? Math.Min((decimal)row.UnitPrice.Value, _priceInput.Maximum)
                : 0;
            SetScaledBounds(_priceInput, 20, 132, 380, 30, scale);
            _priceInput.Name = "ManualPriceInput";
            LedgerFieldAdornments.Attach(_priceInput);

            LedgerButton okButton = new LedgerButton();
            okButton.Name = "ManualPriceOkButton";
            okButton.Text = "保存手动价";
            okButton.Primary = true;
            okButton.Font = LedgerFonts.Display(10.5F);
            okButton.DialogResult = DialogResult.OK;
            okButton.UiScale = _dpiScale;
            SetScaledBounds(okButton, 287, 170, 113, 32, scale);

            LedgerButton cancelButton = new LedgerButton();
            cancelButton.Name = "ManualPriceCancelButton";
            cancelButton.Text = "先不改";
            cancelButton.Font = LedgerFonts.Display(10F);
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.UiScale = _dpiScale;
            SetScaledBounds(cancelButton, 187, 170, 92, 32, scale);

            Controls.Add(titleLabel);
            Controls.Add(subtitleLabel);
            Controls.Add(itemNameLabel);
            Controls.Add(itemMetaLabel);
            Controls.Add(refCaptionLabel);
            Controls.Add(refValueLabel);
            Controls.Add(priceLabel);
            Controls.Add(_priceInput);
            Controls.Add(okButton);
            Controls.Add(cancelButton);
            AcceptButton = okButton;
            CancelButton = cancelButton;
            Resize += delegate { LedgerUiTheme.ApplyRoundedRegion(this, Dpi(18, scale)); };
        }

        private static Label CreateDialogLabel(string text, Font font, Color color, ContentAlignment alignment)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = LedgerUiTheme.TicketBg;
            label.TextAlign = alignment;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            return label;
        }

        private void SetScaledBounds(Control control, int x, int y, int width, int height, float scale)
        {
            control.SetBounds(Dpi(x, scale), Dpi(y, scale), Dpi(width, scale), Dpi(height, scale));
        }

        private static int Dpi(int logicalPixels, float dpiScale)
        {
            return (int)Math.Round(logicalPixels * dpiScale, MidpointRounding.AwayFromZero);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = _dpiScale;

            // 极淡粉底 + #F4CFDD 发丝描边 + 底部 3 逻辑 px 厚纸边
            RectangleF outer = new RectangleF(1F, 1F, Width - 2F, Height - 2F);
            float radius = Dpi(17, scale);
            using (GraphicsPath border = LedgerPaint.Rounded(outer, radius))
            {
                GraphicsState clipState = graphics.Save();
                graphics.SetClip(border, CombineMode.Intersect);
                float edge = Math.Max(2F, 3F * scale);
                using (SolidBrush edgeBrush = new SolidBrush(LedgerUiTheme.Edge))
                    graphics.FillRectangle(edgeBrush, outer.Left, outer.Bottom - edge, outer.Width, edge + 1F);
                graphics.Restore(clipState);
                using (Pen pen = new Pen(LedgerUiTheme.Stroke, Math.Max(1.5F, 1.4F * scale)))
                {
                    pen.LineJoin = LineJoin.Round;
                    graphics.DrawPath(pen, border);
                }
            }

            // 顶部「潜艇邮票」徽章（位置不变）
            RectangleF stamp = new RectangleF(Dpi(20, scale), Dpi(15, scale), Dpi(34, scale), Dpi(34, scale));
            LedgerMark.DrawSubmarineStamp(graphics, stamp);
            LedgerPaint.DrawSparkle(graphics, stamp.Right - Dpi(1, scale), stamp.Top + Dpi(3, scale),
                Math.Max(3F, 3.6F * scale), LedgerUiTheme.Accent);

            // 物品信息框：纸白底 + 虚线描边
            RectangleF itemBox = new RectangleF(Dpi(20, scale), Dpi(62, scale), Dpi(380, scale), Dpi(46, scale));
            using (GraphicsPath itemPath = LedgerPaint.Rounded(itemBox, Dpi(13, scale)))
            {
                using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Field))
                    graphics.FillPath(fill, itemPath);
                using (Pen dashed = new Pen(LedgerUiTheme.Stroke, Math.Max(1.2F, 1.3F * scale)))
                {
                    dashed.DashStyle = DashStyle.Dash;
                    dashed.DashPattern = new float[] { 2.6F, 2.2F };
                    graphics.DrawPath(dashed, itemPath);
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
                UnitPrice = decimal.ToInt64(_priceInput.Value);
            base.OnFormClosing(e);
        }
    }
}
