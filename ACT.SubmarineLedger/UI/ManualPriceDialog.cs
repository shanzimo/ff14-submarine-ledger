using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.UI
{
    public sealed class ManualPriceDialog : Form
    {
        private readonly NumericUpDown _priceInput;
        public long UnitPrice { get; private set; }

        public ManualPriceDialog(DisplayLootRow row)
            : this(row, 96)
        {
        }

        public ManualPriceDialog(DisplayLootRow row, int hostDpi)
        {
            float dpiScale = hostDpi > 0 ? hostDpi / 96F : 1F;
            Text = "设置手动单价";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            Width = Dpi(420, dpiScale);
            Height = Dpi(210, dpiScale);
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = LedgerUiTheme.Surface;
            ForeColor = LedgerUiTheme.Text;

            Label description = new Label();
            description.AutoSize = false;
            description.SetBounds(Dpi(18, dpiScale), Dpi(18, dpiScale), Dpi(360, dpiScale), Dpi(48, dpiScale));
            description.Text = row.ItemName + "\r\n物品 ID：" + row.ItemId + "    品质：" + (row.IsHq ? "HQ" : "NQ");
            description.ForeColor = LedgerUiTheme.Text;

            Label priceLabel = new Label();
            priceLabel.AutoSize = true;
            priceLabel.SetBounds(Dpi(18, dpiScale), Dpi(82, dpiScale), Dpi(90, dpiScale), Dpi(25, dpiScale));
            priceLabel.Text = "单价（Gil）";
            priceLabel.ForeColor = LedgerUiTheme.Muted;

            _priceInput = new NumericUpDown();
            _priceInput.SetBounds(Dpi(116, dpiScale), Dpi(78, dpiScale), Dpi(180, dpiScale), Dpi(25, dpiScale));
            _priceInput.Minimum = 0;
            _priceInput.Maximum = 1000000000000m;
            _priceInput.ThousandsSeparator = true;
            _priceInput.BackColor = LedgerUiTheme.Field;
            _priceInput.ForeColor = LedgerUiTheme.Text;
            _priceInput.BorderStyle = BorderStyle.FixedSingle;
            _priceInput.Value = row.UnitPrice.HasValue && row.UnitPrice.Value >= 0
                ? Math.Min((decimal)row.UnitPrice.Value, _priceInput.Maximum)
                : 0;

            Button okButton = new LedgerButton();
            okButton.Text = "保存";
            ((LedgerButton)okButton).Primary = true;
            okButton.DialogResult = DialogResult.OK;
            okButton.SetBounds(Dpi(190, dpiScale), Dpi(125, dpiScale), Dpi(85, dpiScale), Dpi(30, dpiScale));

            Button cancelButton = new LedgerButton();
            cancelButton.Text = "取消";
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.SetBounds(Dpi(290, dpiScale), Dpi(125, dpiScale), Dpi(85, dpiScale), Dpi(30, dpiScale));

            Controls.Add(description);
            Controls.Add(priceLabel);
            Controls.Add(_priceInput);
            Controls.Add(okButton);
            Controls.Add(cancelButton);
            AcceptButton = okButton;
            CancelButton = cancelButton;
        }

        private static int Dpi(int logicalPixels, float dpiScale)
        {
            return (int)Math.Round(logicalPixels * dpiScale, MidpointRounding.AwayFromZero);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
                UnitPrice = decimal.ToInt64(_priceInput.Value);
            base.OnFormClosing(e);
        }
    }
}
