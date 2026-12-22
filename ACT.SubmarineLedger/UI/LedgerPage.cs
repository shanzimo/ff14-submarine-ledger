using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ACT.SubmarineLedger.Models;
using ACT.SubmarineLedger.Services;

namespace ACT.SubmarineLedger.UI
{
    public sealed class LedgerPage : UserControl
    {
        private readonly LedgerController _controller;
        private readonly float _dpiScale;
        private readonly DataGridView _grid;
        private readonly ComboBox _dataCenterInput;
        private readonly TextBox _resultOpcodeInput;
        private readonly TextBox _statusOpcodeInput;
        private readonly NumericUpDown _entriesInput;
        private readonly CheckBox _autoPriceInput;
        private readonly CheckBox _diagnosticsInput;
        private readonly CheckBox _autoIdentityInput;
        private readonly ComboBox _rangeInput;
        private readonly LedgerDatePicker _specificDateInput;
        private readonly TableLayoutPanel _rootLayout;
        private readonly TableLayoutPanel _headerRow;
        private readonly TableLayoutPanel _settingsLayout;
        private readonly TableLayoutPanel _settingsPrimary;
        private readonly TableLayoutPanel _settingsAdvanced;
        private readonly TableLayoutPanel _advancedPrimary;
        private readonly TableLayoutPanel _summaryLayout;
        private readonly Label _headerHint;
        private readonly Label _settingsHint;
        private readonly Label _shopPriceHint;
        private readonly Label _specificDateHint;
        private readonly Button _advancedSettingsButton;
        private readonly TableLayoutPanel _toolbar;
        private readonly TableLayoutPanel _specificDateRow;
        private readonly TableLayoutPanel _ledgerLayout;
        private readonly LedgerViewTabs _viewTabs;
        private readonly LedgerDashboardView _dashboard;
        private readonly Button _exportButton;
        private readonly int _hostDpi;
        private bool _advancedVisible;
        private bool _settingsCompact;
        private bool _toolbarCompact;
        private bool _dashboardVisible;
        private string _currentRangeLabel = "全部时间";
        private readonly TextBox _keywordInput;
        private readonly Label _voyageSummary;
        private readonly Label _lootSummary;
        private readonly Label _gilSummary;
        private readonly Label _shopSummary;
        private readonly Label _unpricedSummary;
        private readonly Label _emptyState;
        private readonly Label _subtitleLabel;
        private readonly LedgerStampLabel _postStamp;
        private readonly LedgerStatusLabel _statusLabel;
        private bool _showPostStamp;
        private bool _updateInProgress;
        private List<DisplayLootRow> _currentRows = new List<DisplayLootRow>();
        private LedgerSummary _currentSummary = new LedgerSummary();

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr windowHandle);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr windowHandle, int message, IntPtr wParam, string lParam);

        private const int EmSetCueBanner = 0x1501;


        public static int ResolveHostDpi(Control hostControl)
        {
            int fallbackDpi = hostControl != null && hostControl.DeviceDpi > 0 ? hostControl.DeviceDpi : 96;
            if (hostControl == null)
                return fallbackDpi;
            try
            {
                uint windowDpi = GetDpiForWindow(hostControl.Handle);
                return windowDpi > 0 ? (int)windowDpi : fallbackDpi;
            }
            catch (EntryPointNotFoundException)
            {
                return fallbackDpi;
            }
        }

        public LedgerPage(LedgerController controller)
            : this(controller, 96)
        {
        }

        public LedgerPage(LedgerController controller, int hostDpi)
        {
            _controller = controller;
            _hostDpi = hostDpi > 0 ? hostDpi : 96;
            _dpiScale = _hostDpi / 96F;
            Dock = DockStyle.Fill;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Font = LedgerFonts.Body(9F, FontStyle.Regular);
            BackColor = LedgerUiTheme.Canvas;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Name = "RootLayout";
            root.Dock = DockStyle.Fill;
            root.Margin = Padding.Empty;
            root.Padding = new Padding(14);
            root.BackColor = Color.Transparent;
            _rootLayout = root;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

            Panel headerCard = CreateCard("HeaderCard", new Padding(14, 6, 14, 6),
                LedgerCardVariant.Header, 22);
            headerCard.Margin = new Padding(0, 0, 0, 12);
            TableLayoutPanel headerRow = new TableLayoutPanel();
            headerRow.Name = "HeaderRow";
            headerRow.BackColor = LedgerUiTheme.Surface;
            _headerRow = headerRow;
            headerRow.Dock = DockStyle.Fill;
            headerRow.Margin = Padding.Empty;
            headerRow.ColumnCount = 5;
            headerRow.RowCount = 1;
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132F));
            headerRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            LedgerMark mark = new LedgerMark();
            mark.Name = "BrandMark";
            mark.Dock = DockStyle.Fill;
            mark.Margin = new Padding(0, 2, 10, 2);
            TableLayoutPanel wordmark = new TableLayoutPanel();
            wordmark.Dock = DockStyle.Fill;
            wordmark.Margin = Padding.Empty;
            wordmark.ColumnCount = 1;
            wordmark.RowCount = 2;
            wordmark.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            wordmark.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            wordmark.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            LedgerTitleLabel title = new LedgerTitleLabel();
            title.Name = "TitleLabel";
            title.Text = "山末的潜水艇收益计算器";
            title.Dock = DockStyle.Fill;
            title.Margin = Padding.Empty;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.Font = LedgerFonts.Display(16F);
            title.ForeColor = LedgerUiTheme.Text;
            title.BackColor = LedgerUiTheme.Surface;
            Label subtitle = CreateLabel("海底邮差手记 · 每一封都替你记着金币",
                "SubtitleLabel", ContentAlignment.MiddleLeft, true);
            subtitle.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            _subtitleLabel = subtitle;
            wordmark.Controls.Add(title, 0, 0);
            wordmark.Controls.Add(subtitle, 0, 1);

            LedgerPillLabel headerHint = new LedgerPillLabel();
            headerHint.Name = "HeaderHint";
            headerHint.Text = "本地账本  ·  自动采集";
            headerHint.Dock = DockStyle.Fill;
            headerHint.Margin = new Padding(0, 0, 8, 0);
            headerHint.Font = LedgerFonts.Body(8.5F, FontStyle.Bold);
            headerHint.ForeColor = LedgerUiTheme.MintSoft;
            headerHint.BackColor = LedgerUiTheme.Surface;
            headerHint.TextAlign = ContentAlignment.MiddleRight;
            _headerHint = headerHint;

            Button saveSettingsButton = CreateButton("保存设置", "SaveSettingsButton", true);
            saveSettingsButton.Margin = new Padding(8, 4, 8, 4);
            saveSettingsButton.Click += SaveSettings;
            Button openDataButton = CreateButton("打开数据目录", "OpenDataButton", false);
            openDataButton.Font = LedgerFonts.Display(11F);
            openDataButton.Margin = new Padding(0, 4, 0, 4);
            openDataButton.Click += delegate { Process.Start("explorer.exe", _controller.DataDirectory); };
            headerRow.Controls.Add(mark, 0, 0);
            headerRow.Controls.Add(wordmark, 1, 0);
            headerRow.Controls.Add(_headerHint, 2, 0);
            headerRow.Controls.Add(saveSettingsButton, 3, 0);
            headerRow.Controls.Add(openDataButton, 4, 0);
            headerCard.Controls.Add(headerRow);

            Panel settingsCard = CreateCard("SettingsCard", new Padding(14, 10, 14, 8),
                LedgerCardVariant.Panel, 18);
            settingsCard.Margin = new Padding(0, 0, 0, 12);
            TableLayoutPanel settingsLayout = new TableLayoutPanel();
            settingsLayout.Name = "SettingsLayout";
            settingsLayout.BackColor = LedgerUiTheme.Surface;
            _settingsLayout = settingsLayout;
            settingsLayout.Dock = DockStyle.Fill;
            settingsLayout.Margin = Padding.Empty;
            settingsLayout.ColumnCount = 1;
            settingsLayout.RowCount = 4;
            settingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            TableLayoutPanel settingsHeader = new TableLayoutPanel();
            settingsHeader.Dock = DockStyle.Fill;
            settingsHeader.Margin = Padding.Empty;
            settingsHeader.ColumnCount = 3;
            settingsHeader.RowCount = 1;
            settingsHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            settingsHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230F));
            settingsHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116F));
            settingsHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            LedgerSectionTitle settingsTitle = new LedgerSectionTitle();
            settingsTitle.Name = "SettingsTitle";
            settingsTitle.Text = "采集与估价";
            settingsTitle.Dock = DockStyle.Fill;
            settingsTitle.Margin = Padding.Empty;
            settingsTitle.AutoEllipsis = true;
            settingsTitle.TextAlign = ContentAlignment.MiddleLeft;
            settingsTitle.ForeColor = LedgerUiTheme.Text;
            settingsTitle.UiScale = _dpiScale;
            settingsTitle.Font = LedgerFonts.Display(12.5F);
            settingsHeader.Controls.Add(settingsTitle, 0, 0);
            Label saveHint = CreateLabel("改完参数，记得点右上角「保存设置」", "SaveHint", ContentAlignment.MiddleRight, true);
            saveHint.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            settingsHeader.Controls.Add(saveHint, 1, 0);
            _advancedSettingsButton = CreateButton("高级设置", "AdvancedSettingsButton", false);
            _advancedSettingsButton.Font = LedgerFonts.Display(9.5F);
            _advancedSettingsButton.Margin = new Padding(0, 0, 0, 2);
            _advancedSettingsButton.AccessibleName = "展开或收起高级设置";
            _advancedSettingsButton.Click += ToggleAdvancedSettings;
            settingsHeader.Controls.Add(_advancedSettingsButton, 2, 0);

            TableLayoutPanel settingsPrimary = new TableLayoutPanel();
            settingsPrimary.Name = "SettingsPrimary";
            _settingsPrimary = settingsPrimary;
            settingsPrimary.Dock = DockStyle.Fill;
            settingsPrimary.Margin = Padding.Empty;
            settingsPrimary.ColumnCount = 7;
            settingsPrimary.RowCount = 1;
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42F));
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68F));
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74F));
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            settingsPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            settingsPrimary.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _dataCenterInput = new ComboBox();
            _dataCenterInput.Name = "DataCenterInput";
            _dataCenterInput.AccessibleName = "Universalis 大区";
            _dataCenterInput.DropDownStyle = ComboBoxStyle.DropDownList;
            _dataCenterInput.Items.AddRange(new object[] { "陆行鸟", "莫古力", "猫小胖", "豆豆柴" });
            ConfigureInput(_dataCenterInput);
            _entriesInput = new NumericUpDown { Name = "EntriesInput", Minimum = 5, Maximum = 100, Value = 20, AccessibleName = "成交样本数量" };
            ConfigureInput(_entriesInput);
            _autoPriceInput = CreateOption("收艇后自动估价", "AutoPriceInput");
            _autoIdentityInput = CreateOption("自动识别艇名", "AutoIdentityInput");
            _autoIdentityInput.AccessibleName = "自动识别潜水艇名称，仅在返航时间唯一匹配时填写";

            settingsPrimary.Controls.Add(CreateFieldLabel("大区", "DataCenterLabel", ContentAlignment.MiddleLeft), 0, 0);
            settingsPrimary.Controls.Add(_dataCenterInput, 1, 0);
            settingsPrimary.Controls.Add(CreateFieldLabel("成交样本", "EntriesLabel", ContentAlignment.MiddleLeft), 2, 0);
            settingsPrimary.Controls.Add(_entriesInput, 3, 0);
            settingsPrimary.Controls.Add(_autoPriceInput, 4, 0);
            settingsPrimary.Controls.Add(_autoIdentityInput, 5, 0);

            TableLayoutPanel settingsAdvanced = new TableLayoutPanel();
            settingsAdvanced.Name = "AdvancedSettingsPanel";
            _settingsAdvanced = settingsAdvanced;
            settingsAdvanced.Dock = DockStyle.Fill;
            settingsAdvanced.Margin = Padding.Empty;
            settingsAdvanced.ColumnCount = 1;
            settingsAdvanced.RowCount = 2;
            settingsAdvanced.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            settingsAdvanced.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            settingsAdvanced.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            TableLayoutPanel advancedPrimary = new TableLayoutPanel();
            advancedPrimary.Name = "AdvancedPrimary";
            _advancedPrimary = advancedPrimary;
            advancedPrimary.Dock = DockStyle.Fill;
            advancedPrimary.Margin = Padding.Empty;
            advancedPrimary.ColumnCount = 7;
            advancedPrimary.RowCount = 1;
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68F));
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68F));
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            advancedPrimary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200F));
            advancedPrimary.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _resultOpcodeInput = new TextBox { Name = "ResultOpcodeInput", Text = "02C3", AccessibleName = "探索结果 Opcode" };
            _statusOpcodeInput = new TextBox { Name = "StatusOpcodeInput", Text = "0150", AccessibleName = "状态列表 Opcode" };
            ConfigureInput(_resultOpcodeInput);
            ConfigureInput(_statusOpcodeInput);
            _diagnosticsInput = CreateOption("保存诊断样本", "DiagnosticsInput");
            advancedPrimary.Controls.Add(CreateFieldLabel("结果 Opcode", "ResultOpcodeLabel", ContentAlignment.MiddleLeft), 0, 0);
            advancedPrimary.Controls.Add(_resultOpcodeInput, 1, 0);
            advancedPrimary.Controls.Add(CreateFieldLabel("状态 Opcode", "StatusOpcodeLabel", ContentAlignment.MiddleLeft), 2, 0);
            advancedPrimary.Controls.Add(_statusOpcodeInput, 3, 0);
            advancedPrimary.Controls.Add(_diagnosticsInput, 4, 0);
            _shopPriceHint = CreateLabel("商店静态价 · 优质与普通同价", "ShopPriceHint", ContentAlignment.MiddleRight, true);
            _shopPriceHint.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            advancedPrimary.Controls.Add(_shopPriceHint, 6, 0);
            settingsAdvanced.Controls.Add(advancedPrimary, 0, 0);
            Label advancedHint = CreateLabel("Opcode 为四位十六进制码；诊断样本仅保存在本地", "AdvancedHint", ContentAlignment.MiddleLeft, true);
            advancedHint.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            settingsAdvanced.Controls.Add(advancedHint, 0, 1);
            settingsAdvanced.Visible = false;

            _settingsHint = CreateLabel(
                "市场：近期玩家成交均价，优质与普通分开估价，手动单价优先  ·  商店：本地静态价  ·  金额单位：金币",
                "SettingsHint", ContentAlignment.MiddleLeft, true);
            _settingsHint.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            settingsLayout.Controls.Add(settingsHeader, 0, 0);
            settingsLayout.Controls.Add(settingsPrimary, 0, 1);
            settingsLayout.Controls.Add(settingsAdvanced, 0, 2);
            settingsLayout.Controls.Add(_settingsHint, 0, 3);
            settingsCard.Controls.Add(settingsLayout);

            TableLayoutPanel toolbar = new TableLayoutPanel();
            toolbar.Name = "Toolbar";
            toolbar.Dock = DockStyle.Fill;
            toolbar.Margin = new Padding(0, 0, 0, 8);
            toolbar.ColumnCount = 8;
            toolbar.RowCount = 2;
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            toolbar.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            _toolbar = toolbar;

            _rangeInput = new ComboBox { Name = "RangeInput", DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "时间范围" };
            _rangeInput.Items.AddRange(LedgerRangeOptions.Labels);
            ConfigureInput(_rangeInput);
            _rangeInput.SelectedIndex = LedgerRangeOptions.All;
            _rangeInput.SelectedIndexChanged += delegate { UpdateSpecificDateVisibility(); RefreshGrid(); };

            _keywordInput = new TextBox { Name = "KeywordInput", AccessibleName = "按艇名、物品 ID 或物品名称筛选" };
            ConfigureInput(_keywordInput);
            _keywordInput.TextChanged += delegate { RefreshGrid(); };
            ApplyCueBanner(_keywordInput, "搜索物品名或艇名");

            Button refreshPricesButton = CreateButton("刷新物价", "RefreshPricesButton", false);
            refreshPricesButton.Click += delegate { _controller.QueuePriceRefresh(true); };
            Button manualPriceButton = CreateButton("设置手动单价", "ManualPriceButton", false);
            manualPriceButton.Click += delegate { EditSelectedManualPrice(); };
            _exportButton = CreateButton("导出当前明细", "ExportButton", false);
            _exportButton.Margin = new Padding(0, 3, 0, 3);
            _exportButton.Click += ExportCsv;

            _viewTabs = new LedgerViewTabs();
            _viewTabs.Name = "ViewTabs";
            _viewTabs.Dock = DockStyle.Fill;
            _viewTabs.Margin = new Padding(0, 3, 8, 3);
            _viewTabs.UiScale = _dpiScale;
            _viewTabs.SelectedIndexChanged += delegate { SetDashboardVisible(_viewTabs.SelectedIndex == 1); };
            Label rangeLabel = CreateLabel("范围", "RangeLabel", ContentAlignment.MiddleLeft, true);
            rangeLabel.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            Label keywordLabel = CreateLabel("关键词", "KeywordLabel", ContentAlignment.MiddleLeft, true);
            keywordLabel.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            toolbar.Controls.Add(_viewTabs, 0, 0);
            toolbar.Controls.Add(rangeLabel, 1, 0);
            toolbar.Controls.Add(_rangeInput, 2, 0);
            toolbar.Controls.Add(keywordLabel, 3, 0);
            toolbar.Controls.Add(_keywordInput, 4, 0);
            toolbar.Controls.Add(refreshPricesButton, 5, 0);
            toolbar.Controls.Add(manualPriceButton, 6, 0);
            toolbar.Controls.Add(_exportButton, 7, 0);

            _specificDateRow = new TableLayoutPanel();
            _specificDateRow.Name = "SpecificDateRow";
            _specificDateRow.Dock = DockStyle.Fill;
            _specificDateRow.Margin = Padding.Empty;
            _specificDateRow.ColumnCount = 3;
            _specificDateRow.RowCount = 1;
            _specificDateRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142F));
            _specificDateRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            _specificDateRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _specificDateRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _specificDateRow.Controls.Add(CreateFieldLabel("指定日期", "SpecificDateLabel", ContentAlignment.MiddleRight), 0, 0);
            _specificDateInput = new LedgerDatePicker();
            _specificDateInput.Name = "SpecificDateInput";
            _specificDateInput.AccessibleName = "指定收艇日期";
            _specificDateInput.Value = DateTime.Today;
            _specificDateInput.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _specificDateInput.Margin = new Padding(0, 1, 8, 3);
            _specificDateInput.ValueChanged += delegate
            {
                if (_rangeInput.SelectedIndex == LedgerRangeOptions.SpecificDate)
                    RefreshGrid();
            };
            _specificDateRow.Controls.Add(_specificDateInput, 1, 0);
            _specificDateHint = CreateLabel("按本地自然日统计", "SpecificDateHint", ContentAlignment.MiddleLeft, true);
            _specificDateHint.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            _specificDateRow.Controls.Add(_specificDateHint, 2, 0);
            _specificDateRow.Visible = false;
            toolbar.Controls.Add(_specificDateRow, 0, 1);
            toolbar.SetColumnSpan(_specificDateRow, 8);

            Panel summaryCard = CreateCard("SummaryPanel", new Padding(16, 3, 16, 3),
                LedgerCardVariant.Ticket, 18);
            summaryCard.Margin = new Padding(0, 0, 0, 8);
            TableLayoutPanel summaryLayout = new TableLayoutPanel();
            _summaryLayout = summaryLayout;
            summaryLayout.Dock = DockStyle.Fill;
            summaryLayout.Margin = Padding.Empty;
            summaryLayout.BackColor = LedgerUiTheme.TicketBg;
            summaryLayout.ColumnCount = 6;
            summaryLayout.RowCount = 1;
            summaryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            for (int index = 0; index < 5; index++)
                summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            // 第 6 列：票根右端「海底邮包」邮票位（逻辑宽 ≥ 1000 才给宽度，否则为 0）
            summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0F));
            _voyageSummary = CreateSummaryLabel(summaryLayout, "收艇 0 次", "VoyageSummary", false);
            _lootSummary = CreateSummaryLabel(summaryLayout, "物品明细 0 条", "LootSummary", false);
            ((LedgerMetricLabel)_lootSummary).ShowDivider = true;
            _gilSummary = CreateSummaryLabel(summaryLayout, "市场估值 0 金币", "GilSummary", true);
            ((LedgerMetricLabel)_gilSummary).ValueFont = LedgerFonts.Display(14.5F);
            ((LedgerMetricLabel)_gilSummary).ShowDivider = true;
            _gilSummary.Padding = new Padding(14, 3, 6, 2);
            _shopSummary = CreateSummaryLabel(summaryLayout, "商店回收 0 金币", "ShopSummary", true);
            ((LedgerMetricLabel)_shopSummary).ShowDivider = true;
            ((LedgerMetricLabel)_shopSummary).ShowCoinAccent = true;
            _unpricedSummary = CreateSummaryLabel(summaryLayout, "待估价 0 条", "UnpricedSummary", false);
            ((LedgerMetricLabel)_unpricedSummary).ShowDivider = true;
            LedgerStampLabel postStamp = new LedgerStampLabel();
            postStamp.Name = "PostStampLabel";
            postStamp.Dock = DockStyle.Fill;
            postStamp.Margin = Padding.Empty;
            postStamp.UiScale = _dpiScale;
            postStamp.Visible = false;
            postStamp.TabStop = false;
            _postStamp = postStamp;
            summaryLayout.Controls.Add(postStamp, 5, 0);
            summaryCard.Controls.Add(summaryLayout);

            _grid = new DataGridView();
            _grid.Name = "LedgerGrid";
            _grid.AccessibleName = "收艇物品明细";
            _grid.Dock = DockStyle.Fill;
            _grid.Margin = Padding.Empty;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.AllowUserToOrderColumns = false;
            _grid.AutoGenerateColumns = false;
            _grid.ReadOnly = true;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            _grid.ScrollBars = ScrollBars.Both;
            _grid.ShowCellToolTips = true;
            _grid.BackgroundColor = LedgerUiTheme.Surface;
            _grid.GridColor = LedgerUiTheme.Line2;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.BorderStyle = BorderStyle.None;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersHeight = 36;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = LedgerUiTheme.HeaderBg;
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = LedgerUiTheme.Text;
            _grid.ColumnHeadersDefaultCellStyle.Font = LedgerFonts.Body(8.5F, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(7, 0, 7, 0);
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = LedgerUiTheme.HeaderBg;
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = LedgerUiTheme.Text;
            _grid.DefaultCellStyle.BackColor = LedgerUiTheme.Surface;
            _grid.DefaultCellStyle.ForeColor = LedgerUiTheme.Text;
            _grid.DefaultCellStyle.SelectionBackColor = LedgerUiTheme.Selection;
            _grid.DefaultCellStyle.SelectionForeColor = LedgerUiTheme.Text;
            _grid.DefaultCellStyle.Font = LedgerFonts.Body(9F, FontStyle.Regular);
            _grid.DefaultCellStyle.Padding = new Padding(7, 0, 7, 0);
            _grid.AlternatingRowsDefaultCellStyle.BackColor = LedgerUiTheme.SurfaceAlt;
            _grid.RowTemplate.Height = 30;
            _grid.CellDoubleClick += delegate { EditSelectedManualPrice(); };
            _grid.CellPainting += GridCellPainting;
            _grid.CellToolTipTextNeeded += GridCellToolTipTextNeeded;
            AddGridColumns();
            _grid.Columns["colTotalPrice"].DefaultCellStyle.Font = LedgerFonts.Body(9F, FontStyle.Bold);
            _grid.Columns["colItemName"].DefaultCellStyle.Font = LedgerFonts.Body(9F, FontStyle.Bold);

            _emptyState = new LedgerEmptyStateLabel();
            _emptyState.Name = "EmptyState";
            _emptyState.Text = "邮袋还是空的，库啵……\r\n还没有收艇记录。潜水艇回港后，物品与商店回收价会装进信封寄到这里。";
            _emptyState.TextAlign = ContentAlignment.MiddleCenter;
            _emptyState.ForeColor = LedgerUiTheme.Text;
            _emptyState.BackColor = LedgerUiTheme.Surface;
            _emptyState.Visible = false;
            _grid.Controls.Add(_emptyState);
            _grid.Resize += delegate { CenterEmptyState(); };

            ContextMenuStrip contextMenu = new ContextMenuStrip();
            contextMenu.BackColor = LedgerUiTheme.Field;
            contextMenu.ForeColor = LedgerUiTheme.Text;
            contextMenu.Renderer = new LedgerMenuRenderer();
            contextMenu.ShowImageMargin = false;
            ToolStripMenuItem editPriceItem = new ToolStripMenuItem("设置手动单价");
            editPriceItem.Click += delegate { EditSelectedManualPrice(); };
            ToolStripMenuItem clearPriceItem = new ToolStripMenuItem("清除手动单价");
            clearPriceItem.Click += delegate { ClearSelectedManualPrice(); };
            contextMenu.Items.Add(editPriceItem);
            contextMenu.Items.Add(clearPriceItem);
            foreach (ToolStripItem item in contextMenu.Items)
            {
                item.BackColor = LedgerUiTheme.Field;
                item.ForeColor = LedgerUiTheme.Text;
            }
            _grid.ContextMenuStrip = contextMenu;

            StatusStrip statusStrip = new StatusStrip();
            statusStrip.Name = "StatusStrip";
            statusStrip.Dock = DockStyle.Fill;
            statusStrip.Margin = Padding.Empty;
            statusStrip.BackColor = LedgerUiTheme.StatusBg;
            statusStrip.ForeColor = LedgerUiTheme.Muted;
            statusStrip.GripStyle = ToolStripGripStyle.Hidden;
            statusStrip.SizingGrip = false;
            statusStrip.Renderer = new LedgerStatusStripRenderer();
            statusStrip.Font = LedgerFonts.Body(8.5F, FontStyle.Regular);
            statusStrip.Padding = new Padding(4, 0, 4, 0);
            LedgerStatusLabel statusLabel = new LedgerStatusLabel("插件已初始化，等待收艇数据");
            statusLabel.Name = "StatusLabel";
            statusLabel.Spring = true;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.ForeColor = LedgerUiTheme.Muted;
            statusLabel.DotColor = LedgerUiTheme.Muted;
            statusLabel.Margin = new Padding(0, 0, 0, 0);
            _statusLabel = statusLabel;
            statusStrip.Items.Add(_statusLabel);

            ToolStripStatusLabel versionLabel = new ToolStripStatusLabel("v" + FormatVersion(_controller.CurrentVersion));
            versionLabel.Name = "VersionLabel";
            versionLabel.AccessibleName = "当前插件版本";
            versionLabel.ToolTipText = "当前插件版本";
            versionLabel.ForeColor = LedgerUiTheme.AccentStrong;
            versionLabel.Font = LedgerFonts.Body(8.5F, FontStyle.Bold);
            versionLabel.Margin = new Padding(6, 0, 2, 3);
            statusStrip.Items.Add(versionLabel);

            LedgerUpdateButton updateButton = new LedgerUpdateButton("检查更新");
            updateButton.Name = "CheckUpdateButton";
            updateButton.AccessibleName = "从 GitHub 检查并更新插件到最新版本";
            updateButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            updateButton.Click += CheckForUpdates;
            statusStrip.Items.Add(updateButton);

            LedgerDashboardView dashboard = new LedgerDashboardView(_hostDpi);
            dashboard.Name = "DashboardView";
            dashboard.Dock = DockStyle.Fill;
            dashboard.Margin = Padding.Empty;
            dashboard.Visible = false;
            _dashboard = dashboard;

            Panel ledgerCard = CreateCard("LedgerCard", new Padding(12),
                LedgerCardVariant.Panel, 18);
            ledgerCard.Margin = new Padding(0, 0, 0, 8);
            TableLayoutPanel ledgerLayout = new TableLayoutPanel();
            ledgerLayout.Name = "LedgerLayout";
            ledgerLayout.BackColor = LedgerUiTheme.Surface;
            _ledgerLayout = ledgerLayout;
            ledgerLayout.Dock = DockStyle.Fill;
            ledgerLayout.Margin = Padding.Empty;
            ledgerLayout.ColumnCount = 1;
            ledgerLayout.RowCount = 3;
            ledgerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            ledgerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            ledgerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            ledgerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            ledgerLayout.Controls.Add(toolbar, 0, 0);
            ledgerLayout.Controls.Add(summaryCard, 0, 1);
            ledgerLayout.Controls.Add(_grid, 0, 2);
            ledgerLayout.Controls.Add(_dashboard, 0, 2);
            ledgerCard.Controls.Add(ledgerLayout);

            root.Controls.Add(headerCard, 0, 0);
            root.Controls.Add(settingsCard, 0, 1);
            root.Controls.Add(ledgerCard, 0, 2);
            root.Controls.Add(statusStrip, 0, 3);
            Controls.Add(root);
            Resize += delegate
            {
                UpdateResponsiveLayout();
                UpdateAdvancedVisibility();
                UpdateSpecificDateVisibility();
            };

            ApplyDpiLayout(root);
            UpdateResponsiveLayout();
            UpdateAdvancedVisibility();
            UpdateSpecificDateVisibility();
            LoadSettings();
            RefreshGrid();
            _controller.Changed += ControllerChanged;
            _controller.PricesChanged += ControllerChanged;
            _controller.StatusChanged += ControllerStatusChanged;
        }

        public void SetExternalStatus(string text)
        {
            ControllerStatusChanged(text);
        }

        private void LoadSettings()
        {
            PluginSettings settings = _controller.GetSettings();
            _dataCenterInput.SelectedItem = settings.DataCenter;
            if (_dataCenterInput.SelectedIndex < 0)
                _dataCenterInput.SelectedIndex = 0;
            _resultOpcodeInput.Text = settings.ExplorationResultOpcode;
            _statusOpcodeInput.Text = settings.StatusListOpcode;
            _entriesInput.Value = Math.Max(_entriesInput.Minimum, Math.Min(_entriesInput.Maximum, settings.PriceEntries));
            _autoPriceInput.Checked = settings.AutoPriceEnabled;
            _diagnosticsInput.Checked = settings.DiagnosticsEnabled;
            _autoIdentityInput.Checked = settings.AutoAssociateIdentity;
        }

        private void SaveSettings(object sender, EventArgs e)
        {
            try
            {
                PluginSettings settings = new PluginSettings();
                settings.DataCenter = _dataCenterInput.Text;
                settings.ExplorationResultOpcode = _resultOpcodeInput.Text;
                settings.StatusListOpcode = _statusOpcodeInput.Text;
                settings.PriceEntries = decimal.ToInt32(_entriesInput.Value);
                settings.AutoPriceEnabled = _autoPriceInput.Checked;
                settings.DiagnosticsEnabled = _diagnosticsInput.Checked;
                settings.AutoAssociateIdentity = _autoIdentityInput.Checked;
                _controller.SaveSettings(settings);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, "设置未保存", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateResponsiveLayout()
        {
            float logicalWidth = ClientSize.Width / _dpiScale;
            bool headerCompact = logicalWidth < 900F;
            bool settingsCompact = logicalWidth < 680F;
            _settingsCompact = settingsCompact;
            _toolbarCompact = logicalWidth < 820F;
            _showPostStamp = logicalWidth >= 1000F;

            if (_subtitleLabel != null)
                _subtitleLabel.Text = headerCompact ? "海底邮差手记" : "海底邮差手记 · 每一封都替你记着金币";

            _headerRow.SuspendLayout();
            SetColumnWidth(_headerRow, 0, headerCompact ? 46 : 62);
            SetColumnWidth(_headerRow, 2, headerCompact ? 0 : 190);
            SetColumnWidth(_headerRow, 3, headerCompact ? 104 : 108);
            SetColumnWidth(_headerRow, 4, headerCompact ? 128 : 132);
            _headerHint.Visible = !headerCompact;
            _headerRow.ResumeLayout();

            _settingsPrimary.SuspendLayout();
            SetColumnWidth(_settingsPrimary, 0, settingsCompact ? 36 : 42);
            SetColumnWidth(_settingsPrimary, 1, settingsCompact ? 90 : 112);
            SetColumnWidth(_settingsPrimary, 2, settingsCompact ? 60 : 68);
            SetColumnWidth(_settingsPrimary, 3, settingsCompact ? 54 : 74);
            SetColumnWidth(_settingsPrimary, 4, settingsCompact ? 130 : 160);
            SetColumnWidth(_settingsPrimary, 5, settingsCompact ? 120 : 150);
            _settingsPrimary.ResumeLayout();
            _autoPriceInput.Font = settingsCompact ? LedgerFonts.SwitchCompact : LedgerFonts.SwitchNormal;
            _autoIdentityInput.Font = settingsCompact ? LedgerFonts.SwitchCompact : LedgerFonts.SwitchNormal;
            _diagnosticsInput.Font = settingsCompact ? LedgerFonts.SwitchCompact : LedgerFonts.SwitchNormal;
            _settingsHint.AutoSize = false;
            _settingsHint.AutoEllipsis = !settingsCompact;
            _settingsHint.Text = settingsCompact
                ? "市场：近期玩家成交均价，优质与普通分开估价，手动单价优先\r\n商店：本地静态价 · 金额单位：金币"
                : "市场：近期玩家成交均价，优质与普通分开估价，手动单价优先  ·  商店：本地静态价  ·  金额单位：金币";

            SetColumnWidth(_advancedPrimary, 6, settingsCompact ? 0 : 200);
            _shopPriceHint.Visible = !settingsCompact;
            UpdateSummaryColumns();
        }

        private void SetColumnWidth(TableLayoutPanel layout, int index, int logicalWidth)
        {
            layout.ColumnStyles[index].SizeType = SizeType.Absolute;
            layout.ColumnStyles[index].Width = Dpi(logicalWidth);
        }

        private void SetRowHeight(TableLayoutPanel layout, int index, int logicalHeight)
        {
            layout.RowStyles[index].SizeType = SizeType.Absolute;
            layout.RowStyles[index].Height = Dpi(logicalHeight);
        }

        private void UpdateAdvancedVisibility()
        {
            _settingsAdvanced.Visible = _advancedVisible;
            _settingsHint.Visible = !(_settingsCompact && _advancedVisible);
            _settingsLayout.RowStyles[2].Height = Dpi(_advancedVisible ? 64 : 0);
            _rootLayout.RowStyles[1].Height = Dpi(_advancedVisible
                ? (_settingsCompact ? 168 : 184)
                : (_settingsCompact ? 136 : 120));
            _advancedSettingsButton.Text = _advancedVisible ? "收起高级" : "高级设置";
            ((LedgerButton)_advancedSettingsButton).ChevronExpanded = _advancedVisible;
            _settingsAdvanced.PerformLayout();
            _settingsLayout.PerformLayout();
            _rootLayout.PerformLayout();
        }

        private void ToggleAdvancedSettings(object sender, EventArgs e)
        {
            _advancedVisible = !_advancedVisible;
            UpdateAdvancedVisibility();
        }

        private void UpdateSpecificDateVisibility()
        {
            bool showSpecificDate = _rangeInput.SelectedIndex == LedgerRangeOptions.SpecificDate;
            _toolbar.SuspendLayout();
            _specificDateRow.SuspendLayout();
            if (_toolbarCompact)
            {
                SetColumnWidth(_toolbar, 0, 70);
                SetColumnWidth(_toolbar, 1, 32);
                SetColumnWidth(_toolbar, 2, 104);
                SetColumnWidth(_toolbar, 3, 0);
                SetColumnWidth(_toolbar, 5, 75);
                SetColumnWidth(_toolbar, 6, 107);
                SetColumnWidth(_toolbar, 7, 96);
                MoveNamedControl(_toolbar, "ViewTabs", 0, 0, 1);
                MoveNamedControl(_toolbar, "RangeLabel", 1, 0, 1);
                MoveNamedControl(_toolbar, "RangeInput", 2, 0, 1);
                MoveNamedControl(_toolbar, "KeywordLabel", 0, 1, 1);
                MoveNamedControl(_toolbar, "KeywordInput", 1, 1, 4);
                MoveNamedControl(_toolbar, "RefreshPricesButton", 5, 1, 1);
                MoveNamedControl(_toolbar, "ManualPriceButton", 6, 1, 1);
                MoveNamedControl(_toolbar, "ExportButton", 7, 1, 1);
                MoveNamedControl(_toolbar, "SpecificDateRow", 3, 0, 5);
                SetColumnWidth(_specificDateRow, 0, 60);
                SetColumnWidth(_specificDateRow, 1, 120);
                SetRowHeight(_toolbar, 0, 46);
                SetRowHeight(_toolbar, 1, 42);
                SetRowHeight(_ledgerLayout, 0, 88);
            }
            else
            {
                SetColumnWidth(_toolbar, 0, 110);
                SetColumnWidth(_toolbar, 1, 42);
                SetColumnWidth(_toolbar, 2, 104);
                SetColumnWidth(_toolbar, 3, 58);
                SetColumnWidth(_toolbar, 5, 104);
                SetColumnWidth(_toolbar, 6, 124);
                SetColumnWidth(_toolbar, 7, 124);
                MoveNamedControl(_toolbar, "ViewTabs", 0, 0, 1);
                MoveNamedControl(_toolbar, "RangeLabel", 1, 0, 1);
                MoveNamedControl(_toolbar, "RangeInput", 2, 0, 1);
                MoveNamedControl(_toolbar, "KeywordLabel", 3, 0, 1);
                MoveNamedControl(_toolbar, "KeywordInput", 4, 0, 1);
                MoveNamedControl(_toolbar, "RefreshPricesButton", 5, 0, 1);
                MoveNamedControl(_toolbar, "ManualPriceButton", 6, 0, 1);
                MoveNamedControl(_toolbar, "ExportButton", 7, 0, 1);
                MoveNamedControl(_toolbar, "SpecificDateRow", 0, 1, 8);
                SetColumnWidth(_specificDateRow, 0, 142);
                SetColumnWidth(_specificDateRow, 1, 150);
                SetRowHeight(_toolbar, 0, 46);
                SetRowHeight(_toolbar, 1, showSpecificDate ? 36 : 0);
                SetRowHeight(_ledgerLayout, 0, showSpecificDate ? 82 : 46);
            }
            _specificDateRow.Visible = showSpecificDate;
            _specificDateHint.Visible = !_toolbarCompact || ClientSize.Width / _dpiScale >= 600F;
            _specificDateRow.ResumeLayout();
            _toolbar.ResumeLayout();
            _specificDateRow.PerformLayout();
            _toolbar.PerformLayout();
            _ledgerLayout.PerformLayout();
        }

        private static void MoveNamedControl(TableLayoutPanel panel, string name,
            int column, int row, int columnSpan)
        {
            foreach (Control control in panel.Controls)
            {
                if (control.Name != name)
                    continue;
                panel.SetCellPosition(control, new TableLayoutPanelCellPosition(column, row));
                panel.SetColumnSpan(control, columnSpan);
                return;
            }
        }

        private void RefreshGrid()
        {
            if (_rangeInput.SelectedIndex < 0 || IsDisposed)
                return;

            DateTime? from;
            DateTime? to;
            string rangeLabel;
            LedgerRangeOptions.Resolve(_rangeInput.SelectedIndex, DateTime.Today,
                _specificDateInput.Value.Date, out from, out to, out rangeLabel);
            _currentRangeLabel = rangeLabel;

            _currentRows = _controller.GetDisplayRows(from, to, _keywordInput.Text);
            _grid.SuspendLayout();
            _grid.Rows.Clear();
            foreach (DisplayLootRow row in _currentRows)
            {
                int index = _grid.Rows.Add(
                    row.CollectedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                    row.SubmarineSlot == 0 ? row.SubmarineName : row.SubmarineName + "（" + row.SubmarineSlot + "号）",
                    row.SectorId,
                    row.ItemId,
                    row.ItemName,
                    row.Quantity,
                    row.IsHq ? "优质" : "普通",
                    FormatNullableGil(row.ShopUnitPrice),
                    FormatNullableGil(row.ShopTotalPrice),
                    FormatNullableGil(row.UnitPrice),
                    FormatNullableGil(row.TotalPrice),
                    row.PriceSource,
                    row.PriceUpdatedAt.HasValue ? row.PriceUpdatedAt.Value.ToString("yyyy-MM-dd HH:mm") : string.Empty);
                _grid.Rows[index].Tag = row;
            }
            _grid.ResumeLayout();
            _emptyState.Visible = _currentRows.Count == 0;
            CenterEmptyState();

            LedgerSummary summary = _controller.Summarize(_currentRows);
            _currentSummary = summary;
            SetSummaryMetric(_voyageSummary, "收艇 " + summary.VoyageCount + " 次",
                "收艇次数", summary.VoyageCount + " 次", LedgerUiTheme.Text);
            SetSummaryMetric(_lootSummary, "物品明细 " + summary.LootRowCount + " 条",
                "物品明细", summary.LootRowCount + " 条", LedgerUiTheme.Text);
            SetSummaryMetric(_gilSummary,
                summary.HasOverflow ? "市场估值 金额超出显示范围" : "市场估值 " + summary.TotalEstimatedGil.ToString("N0") + " 金币",
                "市场估值", summary.HasOverflow ? "金额超出显示范围" : summary.TotalEstimatedGil.ToString("N0") + " 金币",
                summary.HasOverflow ? LedgerUiTheme.DangerText : LedgerUiTheme.Money);
            SetSummaryMetric(_shopSummary,
                summary.HasShopOverflow ? "商店回收 金额超出显示范围" : "商店回收 " + summary.TotalShopGil.ToString("N0") + " 金币",
                "商店回收", summary.HasShopOverflow ? "金额超出显示范围" : summary.TotalShopGil.ToString("N0") + " 金币",
                summary.HasShopOverflow ? LedgerUiTheme.DangerText : LedgerUiTheme.Money);
            ApplySummaryForView();
            if (_dashboard != null)
                _dashboard.SetData(_currentRows, summary, rangeLabel);
        }

        private void ApplySummaryForView()
        {
            LedgerSummary summary = _currentSummary ?? new LedgerSummary();
            // 看板视图通过把市场估值所在列压到 0 宽来隐藏，保持 Visible 以免表格布局自动重排后面的汇总项
            _gilSummary.Visible = true;
            if (_unpricedSummary != null)
            {
                if (_dashboardVisible)
                {
                    SetSummaryMetric(_unpricedSummary, "无回收价 " + summary.ShopUnpricedRowCount + " 条",
                        "无回收价", summary.ShopUnpricedRowCount + " 条",
                        summary.ShopUnpricedRowCount > 0 ? LedgerUiTheme.DangerText : LedgerUiTheme.Text);
                }
                else
                {
                    SetSummaryMetric(_unpricedSummary, "待估价 " + summary.UnpricedRowCount + " 条",
                        "待估价", summary.UnpricedRowCount + " 条",
                        summary.UnpricedRowCount > 0 ? LedgerUiTheme.DangerText : LedgerUiTheme.Text);
                }
            }
            UpdateSummaryColumns();
        }

        private void UpdateSummaryColumns()
        {
            if (_summaryLayout == null)
                return;
            float[] compact = _dashboardVisible
                ? new float[] { 22F, 22F, 0F, 34F, 22F }
                : new float[] { 18F, 18F, 24F, 20F, 20F };
            float[] normal = _dashboardVisible
                ? new float[] { 22F, 22F, 0F, 36F, 20F }
                : new float[] { 17F, 16F, 27F, 22F, 18F };
            for (int index = 0; index < 5; index++)
            {
                _summaryLayout.ColumnStyles[index].SizeType = SizeType.Percent;
                _summaryLayout.ColumnStyles[index].Width = _toolbarCompact ? compact[index] : normal[index];
            }
            // 第 6 列（海底邮包邮票位）：逻辑宽 ≥ 1000 显示，否则整列压到 0，保持前 5 列压缩/百分比逻辑不变
            _summaryLayout.ColumnStyles[5].SizeType = SizeType.Absolute;
            _summaryLayout.ColumnStyles[5].Width = _showPostStamp ? Dpi(62) : 0;
            if (_postStamp != null)
                _postStamp.Visible = _showPostStamp;
            _summaryLayout.PerformLayout();
        }

        private void AddGridColumns()
        {
            AddColumn("colTime", "收取时间", 158, 150F, DataGridViewContentAlignment.MiddleLeft, true);
            AddColumn("colSubmarine", "潜水艇", 124, 125F, DataGridViewContentAlignment.MiddleLeft, false);
            AddColumn("colSector", "航点", 54, 52F, DataGridViewContentAlignment.MiddleCenter, true);
            AddColumn("colItemId", "物品 ID", 72, 74F, DataGridViewContentAlignment.MiddleRight, true);
            AddColumn("colItemName", "物品名称", 98, 160F, DataGridViewContentAlignment.MiddleLeft, false);
            AddColumn("colQuantity", "数量", 54, 52F, DataGridViewContentAlignment.MiddleRight, true);
            AddColumn("colQuality", "品质", 54, 52F, DataGridViewContentAlignment.MiddleCenter, false);
            AddColumn("colShopUnitPrice", "商店单价", 80, 90F, DataGridViewContentAlignment.MiddleRight, true);
            AddColumn("colShopTotalPrice", "商店总价", 80, 105F, DataGridViewContentAlignment.MiddleRight, true);
            AddColumn("colUnitPrice", "市场单价", 80, 95F, DataGridViewContentAlignment.MiddleRight, true);
            AddColumn("colTotalPrice", "市场总价", 82, 110F, DataGridViewContentAlignment.MiddleRight, true);
            AddColumn("colPriceSource", "价格来源", 96, 140F, DataGridViewContentAlignment.MiddleLeft, false);
            AddColumn("colPriceTime", "价格更新时间", 144, 135F, DataGridViewContentAlignment.MiddleLeft, true);
        }

        private void AddColumn(string name, string header, int minimumWidth, float fillWeight,
            DataGridViewContentAlignment alignment, bool monospace)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = header;
            column.MinimumWidth = minimumWidth;
            column.Width = minimumWidth;
            column.FillWeight = fillWeight;
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            column.DefaultCellStyle.Alignment = alignment;
            column.HeaderCell.Style.Alignment = alignment;
            if (monospace)
                column.DefaultCellStyle.Font = new Font("Consolas", 9F);
            _grid.Columns.Add(column);
        }

        private Panel CreateCard(string name, Padding padding, LedgerCardVariant variant, int cornerRadius)
        {
            LedgerCardPanel panel = new LedgerCardPanel();
            panel.Name = name;
            panel.Dock = DockStyle.Fill;
            panel.Margin = Padding.Empty;
            panel.Padding = padding;
            panel.CornerRadius = Dpi(cornerRadius);
            panel.UiScale = _dpiScale;
            panel.Variant = variant;
            return panel;
        }

        private static Label CreateLabel(string text, string name, ContentAlignment alignment, bool muted)
        {
            Label label = new Label();
            label.Name = name;
            label.Text = text;
            label.Dock = DockStyle.Fill;
            label.Margin = Padding.Empty;
            label.AutoEllipsis = true;
            label.TextAlign = alignment;
            label.ForeColor = muted ? LedgerUiTheme.Muted : LedgerUiTheme.Text;
            return label;
        }

        private static Label CreateFieldLabel(string text, string name, ContentAlignment alignment)
        {
            Label label = CreateLabel(text, name, alignment, false);
            label.ForeColor = LedgerUiTheme.Success;
            label.Font = LedgerFonts.Body(8.5F, FontStyle.Bold);
            return label;
        }

        private CheckBox CreateOption(string text, string name)
        {
            LedgerCheckBox checkBox = new LedgerCheckBox();
            checkBox.Name = name;
            checkBox.Text = text;
            checkBox.Dock = DockStyle.Fill;
            checkBox.Margin = new Padding(0, 2, 8, 2);
            checkBox.Padding = Padding.Empty;
            checkBox.AutoSize = false;
            checkBox.TextAlign = ContentAlignment.MiddleLeft;
            checkBox.CheckAlign = ContentAlignment.MiddleLeft;
            checkBox.FlatStyle = FlatStyle.Flat;
            checkBox.ForeColor = LedgerUiTheme.Text;
            checkBox.Font = LedgerFonts.SwitchNormal;
            checkBox.UiScale = _dpiScale;
            return checkBox;
        }

        private Button CreateButton(string text, string name, bool primary)
        {
            LedgerButton button = new LedgerButton();
            button.Name = name;
            button.Text = text;
            button.Primary = primary;
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(0, 3, 8, 3);
            button.Height = 32;
            button.Cursor = Cursors.Hand;
            button.Font = LedgerFonts.Display(primary ? 11F : 9.5F);
            button.UiScale = _dpiScale;
            if (name == "AdvancedSettingsButton")
                button.ShowChevron = true;
            return button;
        }

        private static void ConfigureInput(Control control)
        {
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            control.Margin = new Padding(0, 5, 8, 5);
            TextBox textBox = control as TextBox;
            if (textBox != null)
            {
                textBox.BackColor = LedgerUiTheme.Field;
                textBox.ForeColor = LedgerUiTheme.Text;
                textBox.BorderStyle = BorderStyle.FixedSingle;
            }
            ComboBox comboBox = control as ComboBox;
            if (comboBox != null)
            {
                comboBox.BackColor = LedgerUiTheme.Field;
                comboBox.ForeColor = LedgerUiTheme.Text;
                comboBox.FlatStyle = FlatStyle.Flat;
                comboBox.DrawMode = DrawMode.OwnerDrawFixed;
                comboBox.ItemHeight = 20;
                comboBox.DrawItem += ComboBoxDrawItem;
            }
            NumericUpDown numeric = control as NumericUpDown;
            if (numeric != null)
            {
                numeric.BackColor = LedgerUiTheme.Field;
                numeric.ForeColor = LedgerUiTheme.Text;
                numeric.BorderStyle = BorderStyle.FixedSingle;
            }
            LedgerFieldAdornments.Attach(control);
        }

        private static void ComboBoxDrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox comboBox = (ComboBox)sender;
            if (e.Index < 0)
                return;
            bool inDropDown = (e.State & DrawItemState.ComboBoxEdit) == 0;
            bool selected = inDropDown && (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush background = new SolidBrush(selected ? LedgerUiTheme.Selection : LedgerUiTheme.Field))
                e.Graphics.FillRectangle(background, e.Bounds);
            Rectangle textBounds = new Rectangle(e.Bounds.Left + 7, e.Bounds.Top,
                Math.Max(0, e.Bounds.Width - 12), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, comboBox.GetItemText(comboBox.Items[e.Index]), comboBox.Font,
                textBounds, comboBox.Enabled ? LedgerUiTheme.Text : LedgerUiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if ((e.State & DrawItemState.Focus) != 0)
                e.DrawFocusRectangle();
        }

        private Label CreateSummaryLabel(Control parent, string text, string name, bool accent)
        {
            LedgerMetricLabel label = new LedgerMetricLabel();
            label.Name = name;
            label.Text = text;
            label.Dock = DockStyle.Fill;
            label.Margin = Padding.Empty;
            label.Padding = new Padding(11, 3, 6, 2);
            label.ForeColor = accent ? LedgerUiTheme.AccentStrong : LedgerUiTheme.Text;
            label.UiScale = _dpiScale;
            parent.Controls.Add(label);
            return label;
        }

        /// <summary>给输入框加原生灰色占位提示（EM_SETCUEBANNER，.NET 4.8 无 PlaceholderText）。</summary>
        private static void ApplyCueBanner(TextBox textBox, string cue)
        {
            if (textBox == null || string.IsNullOrEmpty(cue))
                return;
            try
            {
                textBox.HandleCreated += delegate
                {
                    if (!textBox.IsDisposed && textBox.IsHandleCreated)
                        SendMessage(textBox.Handle, EmSetCueBanner, new IntPtr(1), cue);
                };
                if (textBox.IsHandleCreated)
                    SendMessage(textBox.Handle, EmSetCueBanner, new IntPtr(1), cue);
            }
            catch
            {
            }
        }

        private static void SetSummaryMetric(Label label, string text, string caption, string value, Color valueColor)
        {
            label.Text = text;
            LedgerMetricLabel metric = label as LedgerMetricLabel;
            if (metric != null)
                metric.SetMetric(caption, value, valueColor);
        }

        private void GridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.ColumnIndex < 0)
                return;
            if (e.RowIndex == -1)
            {
                PaintHeaderCell(e);
                e.Handled = true;
                return;
            }
            if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count)
                return;

            Graphics graphics = e.Graphics;
            DataGridViewRow row = _grid.Rows[e.RowIndex];
            bool selected = row.Selected;
            Color background = selected
                ? LedgerUiTheme.Selection
                : (e.RowIndex % 2 == 1 ? LedgerUiTheme.SurfaceAlt : LedgerUiTheme.Surface);
            using (SolidBrush brush = new SolidBrush(background))
                graphics.FillRectangle(brush, e.CellBounds);

            if (selected && e.ColumnIndex == 0)
            {
                int bar = Math.Max(3, Dpi(3));
                using (SolidBrush accent = new SolidBrush(LedgerUiTheme.Accent))
                    graphics.FillRectangle(accent, e.CellBounds.Left, e.CellBounds.Top, bar, e.CellBounds.Height);
            }

            // 行分隔：1 逻辑 px 实线淡粉（#FBE7EF），去掉虚线
            using (Pen separator = new Pen(LedgerUiTheme.Line2, 1F))
                graphics.DrawLine(separator, e.CellBounds.Left, e.CellBounds.Bottom - 1,
                    e.CellBounds.Right, e.CellBounds.Bottom - 1);

            string columnName = _grid.Columns[e.ColumnIndex].Name;
            string text = Convert.ToString(e.FormattedValue) ?? string.Empty;
            if (columnName == "colQuality")
            {
                PaintQualityBadge(graphics, e.CellBounds, text);
                e.Handled = true;
                return;
            }
            if (columnName == "colPriceSource")
            {
                PaintSourceBadge(graphics, e.CellBounds, text);
                e.Handled = true;
                return;
            }
            if (text.Length == 0)
            {
                e.Handled = true;
                return;
            }

            Font cellFont = e.CellStyle.Font ?? _grid.DefaultCellStyle.Font ?? _grid.Font;
            Color foreground = GetCellForeColor(columnName);
            Rectangle textBounds = new Rectangle(e.CellBounds.Left + 7, e.CellBounds.Top,
                Math.Max(0, e.CellBounds.Width - 14), e.CellBounds.Height);
            TextFormatFlags flags = LedgerPaint.AlignmentFlags(e.CellStyle.Alignment) |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(graphics, text, cellFont, textBounds, foreground, flags);
            e.Handled = true;
        }

        private void PaintHeaderCell(DataGridViewCellPaintingEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rectangle bounds = e.CellBounds;
            // 表头：竖向淡粉渐变 + 底 1 逻辑 px 发丝线 + 2 逻辑 px 压边
            using (LinearGradientBrush background = new LinearGradientBrush(
                new Rectangle(bounds.X, bounds.Y, Math.Max(1, bounds.Width), Math.Max(2, bounds.Height + 1)),
                Color.FromArgb(255, 255, 238, 244), Color.FromArgb(255, 255, 226, 236), LinearGradientMode.Vertical))
                graphics.FillRectangle(background, bounds);
            int pressEdge = Math.Max(2, Dpi(2));
            using (SolidBrush edge = new SolidBrush(LedgerUiTheme.Hover))
                graphics.FillRectangle(edge, bounds.Left, bounds.Bottom - pressEdge, bounds.Width, pressEdge);
            using (Pen line = new Pen(LedgerUiTheme.Stroke, 1F))
                graphics.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);

            string columnName = _grid.Columns[e.ColumnIndex].Name;
            string text = Convert.ToString(e.FormattedValue) ?? string.Empty;
            Color foreground = LedgerUiTheme.Text;
            if (columnName.StartsWith("colShop", StringComparison.Ordinal) ||
                columnName == "colUnitPrice" || columnName == "colTotalPrice")
                foreground = LedgerUiTheme.Money;
            else if (columnName == "colPriceTime")
                foreground = LedgerUiTheme.Muted;

            Font font = _grid.ColumnHeadersDefaultCellStyle.Font ?? _grid.Font;
            Rectangle textBounds = new Rectangle(bounds.Left + 7, bounds.Top, Math.Max(0, bounds.Width - 14), bounds.Height);
            TextFormatFlags flags = LedgerPaint.AlignmentFlags(_grid.Columns[e.ColumnIndex].HeaderCell.Style.Alignment) |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(graphics, text, font, textBounds, foreground, flags);
        }

        private static Color GetCellForeColor(string columnName)
        {
            if (columnName == "colShopUnitPrice" || columnName == "colShopTotalPrice" ||
                columnName == "colUnitPrice" || columnName == "colTotalPrice")
                return LedgerUiTheme.Money;
            if (columnName == "colPriceTime" || columnName == "colItemId")
                return LedgerUiTheme.Muted;
            return LedgerUiTheme.Text;
        }

        private void PaintQualityBadge(Graphics graphics, Rectangle cellBounds, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            // 兼容旧文案（HQ/NQ），界面显示改为「优质/普通」
            bool isHq = text == "优质" || text == "HQ";
            string label = isHq ? "优质" : "普通";
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int badgeHeight = Math.Min(Dpi(20), Math.Max(Dpi(16), cellBounds.Height - Dpi(8)));
            using (Font badgeFont = LedgerFonts.Body(7.5F, FontStyle.Bold))
            {
                int textWidth = TextRenderer.MeasureText(label, badgeFont, new Size(240, 80),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int badgeWidth = isHq ? textWidth + Dpi(26) : textWidth + Dpi(18);
                badgeWidth = Math.Min(badgeWidth, Math.Max(Dpi(18), cellBounds.Width - Dpi(8)));
                Rectangle badge = new Rectangle(
                    cellBounds.Left + (cellBounds.Width - badgeWidth) / 2,
                    cellBounds.Top + (cellBounds.Height - badgeHeight) / 2,
                    badgeWidth, badgeHeight);
                float radius = badgeHeight / 2F;

                if (isHq)
                {
                    // 优质：实心草莓 #C2336B 胶囊 + 白字（对比度 ≥ 5:1），不再用浅粉渐变压白字
                    using (GraphicsPath path = LedgerPaint.Rounded(badge, radius))
                    {
                        using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Accent))
                            graphics.FillPath(fill, path);
                        using (Pen border = new Pen(LedgerUiTheme.AccentOutline, Math.Max(1F, Dpi(1))))
                            graphics.DrawPath(border, path);
                    }
                    bool drawSparkle = badge.Width >= textWidth + Dpi(24);
                    float centerY = badge.Top + badge.Height / 2F;
                    int textLeft = badge.Left + (drawSparkle ? Dpi(15) : 0);
                    int textRightPad = drawSparkle ? Dpi(4) : 0;
                    if (drawSparkle)
                    {
                        LedgerPaint.DrawSparkle(graphics, badge.Left + Dpi(9), centerY,
                            Math.Max(2.4F, badgeHeight * 0.19F), LedgerUiTheme.PrimaryText);
                    }
                    Rectangle textBounds = new Rectangle(textLeft, badge.Top,
                        Math.Max(0, badge.Right - textRightPad - textLeft), badge.Height);
                    TextRenderer.DrawText(graphics, label, badgeFont, textBounds, LedgerUiTheme.PrimaryText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    // 普通：纸白底 + 淡粉描边 + 灰粉字
                    using (GraphicsPath path = LedgerPaint.Rounded(badge, radius))
                    {
                        using (SolidBrush fill = new SolidBrush(LedgerUiTheme.Surface))
                            graphics.FillPath(fill, path);
                        using (Pen border = new Pen(Color.FromArgb(240, 194, 210), Math.Max(1F, Dpi(1))))
                        {
                            border.DashStyle = DashStyle.Dash;
                            border.DashPattern = new float[] { 2.4F, 1.8F };
                            graphics.DrawPath(border, path);
                        }
                    }
                    TextRenderer.DrawText(graphics, label, badgeFont, badge, LedgerUiTheme.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
                        TextFormatFlags.EndEllipsis);
                }
            }
        }

        private void PaintSourceBadge(Graphics graphics, Rectangle cellBounds, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font badgeFont = LedgerFonts.Body(8F, FontStyle.Regular))
            {
                int textWidth = TextRenderer.MeasureText(text, badgeFont, new Size(600, 100),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int badgeHeight = Math.Min(Dpi(20), Math.Max(Dpi(16), cellBounds.Height - Dpi(10)));
                int badgeWidth = Math.Min(textWidth + Dpi(24), Math.Max(Dpi(24), cellBounds.Width - Dpi(12)));
                Rectangle badge = new Rectangle(cellBounds.Left + Dpi(7),
                    cellBounds.Top + (cellBounds.Height - badgeHeight) / 2, badgeWidth, badgeHeight);

                // 四类语义配色：手动价（奶油/焦糖）、金额溢出（浅红/珊瑚）、暂无（浅紫/李紫）、市场（薄荷/墨绿）
                Color fill;
                Color border;
                Color dot;
                Color foreground;
                if (text.IndexOf("手动", StringComparison.Ordinal) >= 0)
                {
                    fill = LedgerUiTheme.Cream;
                    border = Color.FromArgb(238, 216, 170);
                    dot = LedgerUiTheme.Gold;
                    foreground = LedgerUiTheme.Money;
                }
                else if (text.IndexOf("溢出", StringComparison.Ordinal) >= 0)
                {
                    fill = LedgerUiTheme.DangerFill;
                    border = Color.FromArgb(243, 201, 198);
                    dot = LedgerUiTheme.Coral;
                    foreground = LedgerUiTheme.DangerText;
                }
                else if (text.IndexOf("暂无", StringComparison.Ordinal) >= 0 || text.IndexOf("无", StringComparison.Ordinal) >= 0)
                {
                    fill = LedgerUiTheme.PlumFill;
                    border = Color.FromArgb(226, 210, 239);
                    dot = LedgerUiTheme.Plum;
                    foreground = LedgerUiTheme.Plum;
                }
                else
                {
                    fill = LedgerUiTheme.MintFill;
                    border = Color.FromArgb(198, 228, 218);
                    dot = LedgerUiTheme.Success;
                    foreground = LedgerUiTheme.Success;
                }

                using (GraphicsPath path = LedgerPaint.Rounded(badge, badgeHeight / 2F))
                {
                    using (SolidBrush brush = new SolidBrush(fill))
                        graphics.FillPath(brush, path);
                    using (Pen pen = new Pen(border, 1.2F))
                        graphics.DrawPath(pen, path);
                }
                float centerY = badge.Top + badge.Height / 2F;
                using (SolidBrush dotBrush = new SolidBrush(dot))
                    graphics.FillEllipse(dotBrush, badge.Left + Dpi(7), centerY - 2.5F * _dpiScale, Dpi(5), Dpi(5));
                Rectangle textBounds = new Rectangle(badge.Left + Dpi(16), badge.Top,
                    Math.Max(0, badge.Width - Dpi(21)), badge.Height);
                TextRenderer.DrawText(graphics, text, badgeFont, textBounds, foreground,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        private void GridCellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex >= _grid.Rows.Count)
                return;
            object value = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].FormattedValue;
            if (value != null)
                e.ToolTipText = value.ToString();
        }

        private void CenterEmptyState()
        {
            if (_emptyState == null || _grid == null)
                return;
            int width = Math.Min(Dpi(430), Math.Max(Dpi(220), _grid.ClientSize.Width - Dpi(40)));
            int availableHeight = Math.Max(0, _grid.ClientSize.Height - _grid.ColumnHeadersHeight);
            int height = Math.Min(Dpi(210), Math.Max(Dpi(120), availableHeight - Dpi(16)));
            int x = Math.Max(0, (_grid.ClientSize.Width - width) / 2);
            int y = _grid.ColumnHeadersHeight + Math.Max(Dpi(8), (availableHeight - height) / 2);
            _emptyState.SetBounds(x, y, width, height);
            if (_emptyState.Visible)
                _emptyState.BringToFront();
        }

        private int Dpi(int logicalPixels)
        {
            return (int)Math.Round(logicalPixels * _dpiScale, MidpointRounding.AwayFromZero);
        }

        private Padding Dpi(Padding logicalPadding)
        {
            return new Padding(Dpi(logicalPadding.Left), Dpi(logicalPadding.Top),
                Dpi(logicalPadding.Right), Dpi(logicalPadding.Bottom));
        }

        private void ApplyDpiLayout(Control control)
        {
            if (_dpiScale == 1F)
                return;

            control.Margin = Dpi(control.Margin);
            control.Padding = Dpi(control.Padding);
            TableLayoutPanel table = control as TableLayoutPanel;
            if (table != null)
            {
                foreach (ColumnStyle style in table.ColumnStyles)
                {
                    if (style.SizeType == SizeType.Absolute)
                        style.Width = Dpi((int)Math.Round(style.Width));
                }
                foreach (RowStyle style in table.RowStyles)
                {
                    if (style.SizeType == SizeType.Absolute)
                        style.Height = Dpi((int)Math.Round(style.Height));
                }
            }

            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                grid.ColumnHeadersHeight = Dpi(grid.ColumnHeadersHeight);
                grid.RowTemplate.Height = Dpi(grid.RowTemplate.Height);
                grid.ColumnHeadersDefaultCellStyle.Padding = Dpi(grid.ColumnHeadersDefaultCellStyle.Padding);
                grid.DefaultCellStyle.Padding = Dpi(grid.DefaultCellStyle.Padding);
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    column.MinimumWidth = Dpi(column.MinimumWidth);
                    column.Width = Dpi(column.Width);
                }
            }

            if (control is TextBox || control is ComboBox || control is NumericUpDown ||
                control is DateTimePicker || control is LedgerDatePicker)
                control.Height = Dpi(26);
            ComboBox comboBox = control as ComboBox;
            if (comboBox != null)
                comboBox.ItemHeight = Dpi(20);

            foreach (Control child in control.Controls)
                ApplyDpiLayout(child);
        }

        private static string FormatNullableGil(long? value)
        {
            return value.HasValue ? value.Value.ToString("N0") : "—";
        }

        private DisplayLootRow SelectedRow()
        {
            if (_grid.SelectedRows.Count == 0)
                return null;
            return _grid.SelectedRows[0].Tag as DisplayLootRow;
        }

        private void EditSelectedManualPrice()
        {
            DisplayLootRow row = SelectedRow();
            if (row == null)
            {
                MessageBox.Show(this, "请先在明细中选择一条物品记录。", "未选择记录", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (ManualPriceDialog dialog = new ManualPriceDialog(row, _hostDpi))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    _controller.SetManualPrice(row.ItemId, row.IsHq, dialog.UnitPrice);
            }
        }

        private void ClearSelectedManualPrice()
        {
            DisplayLootRow row = SelectedRow();
            if (row == null)
                return;

            if (MessageBox.Show(this, "清除该物品优质/普通对应的手动单价？原始收艇记录不会删除。", "确认清除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                _controller.ClearManualPrice(row.ItemId, row.IsHq);
        }

        private void SetDashboardVisible(bool showDashboard)
        {
            if (_dashboardVisible == showDashboard || _dashboard == null || _grid == null)
                return;
            _dashboardVisible = showDashboard;
            _dashboard.Visible = showDashboard;
            _grid.Visible = !showDashboard;
            if (showDashboard)
                _dashboard.BringToFront();
            else
                _grid.BringToFront();
            if (_exportButton != null)
                _exportButton.Text = showDashboard ? "导出收益报表" : "导出当前明细";
            ApplySummaryForView();
            _ledgerLayout.PerformLayout();
            if (showDashboard)
                _dashboard.Refresh();
        }

        private void ExportCsv(object sender, EventArgs e)
        {
            bool report = _dashboardVisible;
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV 文件|*.csv";
                dialog.FileName = "山末潜水艇收益" + (report ? "报表_" : "_") +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
                dialog.OverwritePrompt = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (report)
                        _controller.ExportReportCsv(dialog.FileName, _currentRows, _currentRangeLabel);
                    else
                        _controller.ExportCsv(dialog.FileName, _currentRows);
                }
            }
        }

        private void ControllerChanged(object sender, EventArgs e)
        {
            RunOnUi(RefreshGrid);
        }

        private void ControllerStatusChanged(string text)
        {
            RunOnUi(delegate { ApplyStatusText(text); });
        }

        /// <summary>状态文案原样显示；颜色由 LedgerStatusLabel 按前缀自动判定（失败/成功/进行中）。</summary>
        private void ApplyStatusText(string text)
        {
            if (_statusLabel == null)
                return;
            _statusLabel.Text = text ?? string.Empty;
        }

        private async void CheckForUpdates(object sender, EventArgs e)
        {
            if (_updateInProgress)
                return;

            _updateInProgress = true;
            ToolStripButton button = sender as ToolStripButton;
            string originalText = button != null ? button.Text : "检查更新";
            try
            {
                if (button != null)
                {
                    button.Enabled = false;
                    button.Text = "检查中...";
                }

                _statusLabel.Text = "正在从 GitHub 检查最新版本...";
                UpdateCheckResult check = await _controller.CheckForUpdatesAsync();
                if (IsDisposed)
                    return;

                if (!check.Success)
                {
                    _statusLabel.Text = "检查更新失败：" + check.Error.Replace("\r\n", " ").Replace("\n", " ");
                    MessageBox.Show(this, "检查更新失败：\r\n" + check.Error, "检查更新",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!check.IsUpdateAvailable)
                {
                    string upToDate = "当前版本 v" + FormatVersion(check.CurrentVersion) + " 已是最新版本。";
                    _statusLabel.Text = upToDate;
                    MessageBox.Show(this, upToDate, "检查更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string notes = check.Manifest != null && !string.IsNullOrWhiteSpace(check.Manifest.Notes)
                    ? check.Manifest.Notes.Trim()
                    : "（该版本未附带更新说明）";
                string prompt = "发现新版本 v" + FormatVersion(check.LatestVersion) +
                                "（当前 v" + FormatVersion(check.CurrentVersion) + "）。\r\n\r\n更新内容：\r\n" + notes +
                                "\r\n\r\n是否下载并更新？更新完成后需要重启 ACT 生效。";
                if (MessageBox.Show(this, prompt, "发现新版本", MessageBoxButtons.YesNo, MessageBoxIcon.Question) !=
                    DialogResult.Yes)
                {
                    _statusLabel.Text = "已取消更新";
                    return;
                }

                if (button != null)
                    button.Text = "下载中...";
                _statusLabel.Text = "正在下载新版本 v" + FormatVersion(check.LatestVersion) + "...";
                UpdateDownloadResult download = await _controller.DownloadUpdateAsync(check.Manifest);
                if (IsDisposed)
                    return;

                if (!download.Success)
                {
                    _statusLabel.Text = "下载更新失败：" + download.Error.Replace("\r\n", " ").Replace("\n", " ");
                    MessageBox.Show(this, "下载更新失败：\r\n" + download.Error +
                        "\r\n\r\n可稍后重试，或前往 GitHub Releases 页面手动下载安装包。", "更新未完成",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                UpdateApplyResult apply = _controller.InstallUpdate(download);
                if (IsDisposed)
                    return;

                if (apply.Success)
                {
                    string installed = "已更新到 v" + FormatVersion(check.LatestVersion) + "，请重启 ACT 后生效。";
                    _statusLabel.Text = installed;
                    MessageBox.Show(this, installed, "更新完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (apply.NeedsProcessExit)
                {
                    DialogResult answer = MessageBox.Show(this,
                        "插件文件正在被 ACT 占用。\r\n\r\n点击“确定”后请关闭 ACT，更新会在 ACT 退出后自动完成，并重新启动 ACT。\r\n账本数据保存在本地数据目录，不会受影响。",
                        "需要重启 ACT", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
                    if (answer != DialogResult.OK)
                    {
                        _statusLabel.Text = "已下载更新，尚未安装；可稍后重新检查更新";
                        return;
                    }

                    string executablePath = string.Empty;
                    int processId = Process.GetCurrentProcess().Id;
                    try
                    {
                        Process current = Process.GetCurrentProcess();
                        if (current.MainModule != null)
                            executablePath = current.MainModule.FileName ?? string.Empty;
                    }
                    catch
                    {
                    }

                    string script = PluginUpdateService.BuildDeferredApplyScript(
                        download, _controller.PluginDirectory, processId, executablePath);
                    string startError;
                    if (PluginUpdateService.TryStartDeferredApply(script, out startError))
                    {
                        _statusLabel.Text = "更新已就绪，关闭 ACT 后自动完成更新";
                        MessageBox.Show(this,
                            "更新助手已启动。\r\n现在可以关闭 ACT，更新会自动完成并重新启动 ACT。",
                            "等待关闭 ACT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        _statusLabel.Text = "无法启动更新助手：" + startError;
                        MessageBox.Show(this,
                            "无法启动更新助手：" + startError +
                            "\r\n\r\n可手动关闭 ACT 后，将以下暂存文件复制到插件目录：\r\n" +
                            _controller.PluginDirectory + "\r\n" + download.DllPath + "\r\n" + download.CatalogPath,
                            "更新未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    return;
                }

                _statusLabel.Text = "更新未完成：" + apply.Error;
                MessageBox.Show(this, "更新未完成：\r\n" + apply.Error, "更新未完成",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception exception)
            {
                if (!IsDisposed)
                {
                    _statusLabel.Text = "检查更新异常：" + exception.Message;
                    MessageBox.Show(this, "检查更新异常：\r\n" + exception.Message, "检查更新",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                _updateInProgress = false;
                if (button != null && !button.IsDisposed)
                {
                    button.Text = originalText;
                    button.Enabled = true;
                }
            }
        }

        private static string FormatVersion(Version version)
        {
            if (version == null)
                return "未知";
            int build = version.Build < 0 ? 0 : version.Build;
            if (version.Revision > 0)
                return version.Major + "." + version.Minor + "." + build + "." + version.Revision;
            return version.Major + "." + version.Minor + "." + build;
        }

        private void RunOnUi(Action action)
        {
            if (IsDisposed || Disposing)
                return;
            try
            {
                if (InvokeRequired)
                    BeginInvoke(action);
                else
                    action();
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            LedgerBackdrop.Paint(e.Graphics, ClientRectangle);
        }
    }
}
