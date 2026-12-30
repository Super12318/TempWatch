using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TempWatch
{
    internal sealed class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private readonly SensorService service = new SensorService();
        private readonly AppSettings settings = AppSettings.Load();
        private readonly CsvLogger logger = new CsvLogger();
        private readonly Dictionary<string, Panel> pages = new Dictionary<string, Panel>();
        private readonly Dictionary<string, NavButton> navButtons = new Dictionary<string, NavButton>();
        private readonly Dictionary<string, SummaryCard> summaryCards = new Dictionary<string, SummaryCard>();
        private readonly Dictionary<string, SensorGroupView> sensorGroupViews =
            new Dictionary<string, SensorGroupView>();

        private readonly Timer uiTimer = new Timer();
        private Snapshot latest;
        private string currentPage = "overview";
        private string bannerAction = "";
        private bool pendingRebootAfterDriverInstall;
        private bool isAdministrator;
        private bool pawnIoInstalled;

        private Panel sidebar;
        private Panel headerPanel;
        private Panel contentHost;
        private Label lblPageTitle;
        private Label lblPageSubtitle;
        private PillButton btnPause;
        private PillButton btnInterval;
        private PillButton btnExport;
        private StatusBanner banner;
        private Label lblSensorSummary;
        private FlowLayoutPanel sensorFlow;
        private Label lblNoSensors;
        private HistoryChart historyChart;
        private StatsTable statsTable;
        private SegmentedControl rangeControl;
        private FlowLayoutPanel settingsFlow;
        private SegmentedControl segRefresh;
        private ToggleSwitch toggleLog;
        private Label lblPermission;
        private Label lblDriverState;
        private Label lblDataPath;
        private Label lblLastSaved;
        private Label lblAccess;
        private Label lblDriver;
        private PillButton btnSetup;

        public MainForm()
        {
            isAdministrator = IsAdministrator();
            pawnIoInstalled = DetectPawnIo();
            service.IntervalMs = settings.IntervalMs;

            Text = "温巡 · TempWatch";
            ClientSize = new Size(1280, 820);
            MinimumSize = new Size(1140, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            ForeColor = Theme.TextPrimary;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.Sizable;
            KeyPreview = true;

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            BuildLayout();
            ApplySettingsToControls();
            logger.Enabled = settings.AutoLog;
            ShowPage("overview");

            uiTimer.Interval = 850;
            uiTimer.Tick += UiTimerTick;
            Shown += MainFormShown;
            FormClosing += MainFormClosing;
            Resize += MainFormResize;
            KeyDown += MainFormKeyDown;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int enabled = 1;
                DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int));
                int corner = 2;
                DwmSetWindowAttribute(Handle, 33, ref corner, sizeof(int));
                int color = 0x00130D0A;
                DwmSetWindowAttribute(Handle, 35, ref color, sizeof(int));
            }
            catch { }
        }

        private void BuildLayout()
        {
            SuspendLayout();
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Theme.Background;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            sidebar = BuildSidebar();
            sidebar.Dock = DockStyle.Fill;
            sidebar.Margin = new Padding(0);

            Panel mainArea = new Panel();
            mainArea.Dock = DockStyle.Fill;
            mainArea.Margin = new Padding(0);
            mainArea.BackColor = Theme.Background;

            headerPanel = BuildHeader();
            contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = Theme.Background;

            mainArea.Controls.Add(contentHost);
            mainArea.Controls.Add(headerPanel);
            root.Controls.Add(sidebar, 0, 0);
            root.Controls.Add(mainArea, 1, 0);
            Controls.Add(root);

            BuildPages();
            LayoutHeaderButtons();
            ResumeLayout(true);
        }

        private Panel BuildSidebar()
        {
            Panel panel = new Panel();
            panel.BackColor = Theme.Sidebar;
            panel.Paint += SidebarPaint;

            PictureBox logo = new PictureBox();
            logo.Left = 20;
            logo.Top = 22;
            logo.Width = 42;
            logo.Height = 42;
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            logo.BackColor = Color.Transparent;
            try
            {
                using (Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                {
                    if (icon != null) logo.Image = icon.ToBitmap();
                }
            }
            catch { }
            panel.Controls.Add(logo);

            Label brand = new Label();
            brand.Text = "温巡";
            brand.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            brand.ForeColor = Theme.TextPrimary;
            brand.BackColor = Color.Transparent;
            brand.AutoSize = true;
            brand.Left = 74;
            brand.Top = 18;
            panel.Controls.Add(brand);

            Label brandEn = new Label();
            brandEn.Text = "TEMPWATCH";
            brandEn.Font = new Font("Bahnschrift", 7.5F, FontStyle.Bold);
            brandEn.ForeColor = Theme.Accent;
            brandEn.BackColor = Color.Transparent;
            brandEn.AutoSize = true;
            brandEn.Left = 75;
            brandEn.Top = 62;
            panel.Controls.Add(brandEn);

            Label section = new Label();
            section.Text = "工作台";
            section.Font = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Bold);
            section.ForeColor = Theme.TextMuted;
            section.BackColor = Color.Transparent;
            section.AutoSize = true;
            section.Left = 22;
            section.Top = 94;
            panel.Controls.Add(section);

            AddNav(panel, "overview", "总览", "\uE80F", 118);
            AddNav(panel, "sensors", "全部传感器", "\uE9D9", 170);
            AddNav(panel, "history", "趋势统计", "\uE81C", 222);
            AddNav(panel, "settings", "设置", "\uE713", 274);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 160;
            footer.BackColor = Theme.Sidebar;
            footer.Paint += SidebarFooterPaint;

            lblAccess = new Label();
            lblAccess.Left = 20;
            lblAccess.Top = 18;
            lblAccess.Width = 196;
            lblAccess.Height = 20;
            lblAccess.Font = Theme.SmallFont;
            lblAccess.BackColor = Color.Transparent;
            footer.Controls.Add(lblAccess);

            lblDriver = new Label();
            lblDriver.Left = 20;
            lblDriver.Top = 41;
            lblDriver.Width = 196;
            lblDriver.Height = 20;
            lblDriver.Font = Theme.SmallFont;
            lblDriver.BackColor = Color.Transparent;
            footer.Controls.Add(lblDriver);

            btnSetup = new PillButton();
            btnSetup.Text = "启用完整监测";
            btnSetup.Kind = PillKind.Soft;
            btnSetup.Left = 18;
            btnSetup.Top = 70;
            btnSetup.Width = 196;
            btnSetup.Height = 34;
            btnSetup.Click += delegate { EnableFullMonitoring(); };
            footer.Controls.Add(btnSetup);

            Label version = new Label();
            version.Text = "v1.0  ·  Windows 桌面版";
            version.Left = 20;
            version.Top = 122;
            version.Width = 196;
            version.Height = 18;
            version.Font = Theme.SmallFont;
            version.ForeColor = Theme.TextMuted;
            version.BackColor = Color.Transparent;
            footer.Controls.Add(version);

            panel.Controls.Add(footer);
            UpdateSidebarStatus();
            return panel;
        }

        private void AddNav(Panel parent, string key, string text, string glyph, int top)
        {
            NavButton button = new NavButton(text, glyph);
            button.Left = 12;
            button.Top = top;
            button.Width = 208;
            button.Tag = key;
            button.Click += delegate { ShowPage(key); };
            parent.Controls.Add(button);
            navButtons[key] = button;
        }

        private Panel BuildHeader()
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Top;
            panel.Height = 100;
            panel.BackColor = Theme.Background;
            panel.Paint += HeaderPaint;

            lblPageTitle = new Label();
            lblPageTitle.Left = 28;
            lblPageTitle.Top = 10;
            lblPageTitle.AutoSize = true;
            lblPageTitle.Font = Theme.TitleFont;
            lblPageTitle.ForeColor = Theme.TextPrimary;
            lblPageTitle.BackColor = Color.Transparent;
            panel.Controls.Add(lblPageTitle);

            lblPageSubtitle = new Label();
            lblPageSubtitle.Left = 30;
            lblPageSubtitle.Top = 64;
            lblPageSubtitle.AutoSize = true;
            lblPageSubtitle.Font = Theme.SubtitleFont;
            lblPageSubtitle.ForeColor = Theme.TextSecondary;
            lblPageSubtitle.BackColor = Color.Transparent;
            panel.Controls.Add(lblPageSubtitle);

            btnExport = new PillButton();
            btnExport.Text = "导出快照";
            btnExport.IconText = "\uE74E";
            btnExport.Width = 106;
            btnExport.Click += delegate { ExportSnapshot(); };
            panel.Controls.Add(btnExport);

            btnInterval = new PillButton();
            btnInterval.Text = "2 秒";
            btnInterval.IconText = "\uE895";
            btnInterval.Width = 86;
            btnInterval.Click += delegate { CycleInterval(); };
            panel.Controls.Add(btnInterval);

            btnPause = new PillButton();
            btnPause.Text = "暂停";
            btnPause.Width = 76;
            btnPause.Click += delegate { TogglePause(); };
            panel.Controls.Add(btnPause);

            return panel;
        }

        private void LayoutHeaderButtons()
        {
            if (headerPanel == null) return;
            int right = headerPanel.ClientSize.Width - 28;
            int top = 29;
            if (btnExport != null)
            {
                btnExport.Top = top;
                btnExport.Left = right - btnExport.Width;
                right -= btnExport.Width + 8;
            }
            if (btnInterval != null)
            {
                btnInterval.Top = top;
                btnInterval.Left = right - btnInterval.Width;
                right -= btnInterval.Width + 8;
            }
            if (btnPause != null)
            {
                btnPause.Top = top;
                btnPause.Left = right - btnPause.Width;
            }
        }

        private void BuildPages()
        {
            pages["overview"] = BuildOverviewPage();
            pages["sensors"] = BuildSensorsPage();
            pages["history"] = BuildHistoryPage();
            pages["settings"] = BuildSettingsPage();
            foreach (Panel page in pages.Values)
            {
                page.Visible = false;
                contentHost.Controls.Add(page);
            }
        }

        private Panel CreatePage()
        {
            Panel page = new Panel();
            page.Dock = DockStyle.Fill;
            page.BackColor = Theme.Background;
            page.Padding = new Padding(28, 10, 28, 26);
            return page;
        }

        private Panel BuildOverviewPage()
        {
            Panel page = CreatePage();
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Theme.Background;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);

            banner = new StatusBanner();
            banner.Dock = DockStyle.Fill;
            banner.Margin = new Padding(0);
            banner.ActionClick += delegate { HandleBannerAction(); };
            root.Controls.Add(banner, 0, 0);

            TableLayoutPanel cards = new TableLayoutPanel();
            cards.Dock = DockStyle.Fill;
            cards.BackColor = Theme.Background;
            cards.Margin = new Padding(0, 14, 0, 0);
            cards.Padding = new Padding(0);
            cards.ColumnCount = 3;
            cards.RowCount = 2;
            for (int i = 0; i < 3; i++)
                cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            foreach (string key in Categories.Ordered)
            {
                SummaryCard card = new SummaryCard();
                card.Dock = DockStyle.Fill;
                card.Margin = new Padding(7);
                cards.Controls.Add(card);
                summaryCards[key] = card;
            }
            root.Controls.Add(cards, 0, 1);
            page.Controls.Add(root);
            return page;
        }

        private Panel BuildSensorsPage()
        {
            Panel page = CreatePage();
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Theme.Background;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);

            lblSensorSummary = new Label();
            lblSensorSummary.Dock = DockStyle.Fill;
            lblSensorSummary.Font = Theme.BodyFont;
            lblSensorSummary.ForeColor = Theme.TextSecondary;
            lblSensorSummary.TextAlign = ContentAlignment.MiddleLeft;
            lblSensorSummary.BackColor = Theme.Background;
            lblSensorSummary.Text = "正在扫描温度传感器…";
            root.Controls.Add(lblSensorSummary, 0, 0);

            sensorFlow = new FlowLayoutPanel();
            sensorFlow.Dock = DockStyle.Fill;
            sensorFlow.AutoScroll = true;
            sensorFlow.FlowDirection = FlowDirection.TopDown;
            sensorFlow.WrapContents = false;
            sensorFlow.BackColor = Theme.Background;
            sensorFlow.Padding = new Padding(0, 0, 8, 0);
            sensorFlow.Resize += delegate { LayoutSensorGroups(); };
            root.Controls.Add(sensorFlow, 0, 1);

            lblNoSensors = new Label();
            lblNoSensors.Width = 500;
            lblNoSensors.Height = 120;
            lblNoSensors.Text = "尚未发现温度传感器\r\n请以管理员身份运行，并安装 PawnIO 传感器驱动。";
            lblNoSensors.TextAlign = ContentAlignment.MiddleCenter;
            lblNoSensors.ForeColor = Theme.TextMuted;
            lblNoSensors.BackColor = Theme.Background;
            lblNoSensors.Font = Theme.BodyFont;

            page.Controls.Add(root);
            return page;
        }

        private Panel BuildHistoryPage()
        {
            Panel page = CreatePage();
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Theme.Background;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Margin = new Padding(0);

            Panel rangeBar = new Panel();
            rangeBar.Dock = DockStyle.Fill;
            rangeBar.BackColor = Theme.Background;
            Label rangeLabel = new Label();
            rangeLabel.Text = "显示范围";
            rangeLabel.AutoSize = true;
            rangeLabel.Left = 2;
            rangeLabel.Top = 12;
            rangeLabel.ForeColor = Theme.TextMuted;
            rangeLabel.BackColor = Theme.Background;
            rangeLabel.Font = Theme.SmallFont;
            rangeBar.Controls.Add(rangeLabel);

            rangeControl = new SegmentedControl();
            rangeControl.Items = new string[] { "1 分", "5 分", "15 分", "30 分" };
            rangeControl.SelectedIndex = 2;
            rangeControl.Width = 300;
            rangeControl.Height = 34;
            rangeControl.Left = 82;
            rangeControl.Top = 2;
            rangeControl.SelectedIndexChanged += delegate
            {
                int[] values = new int[] { 1, 5, 15, 30 };
                if (historyChart != null) historyChart.RangeMinutes = values[rangeControl.SelectedIndex];
            };
            rangeBar.Controls.Add(rangeControl);
            root.Controls.Add(rangeBar, 0, 0);

            TableLayoutPanel split = new TableLayoutPanel();
            split.Dock = DockStyle.Fill;
            split.BackColor = Theme.Background;
            split.ColumnCount = 1;
            split.RowCount = 2;
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));
            split.Margin = new Padding(0);

            historyChart = new HistoryChart();
            historyChart.Dock = DockStyle.Fill;
            historyChart.Margin = new Padding(0, 0, 0, 8);
            split.Controls.Add(historyChart, 0, 0);

            statsTable = new StatsTable();
            statsTable.Dock = DockStyle.Fill;
            statsTable.Margin = new Padding(0, 8, 0, 0);
            split.Controls.Add(statsTable, 0, 1);
            root.Controls.Add(split, 0, 1);
            page.Controls.Add(root);
            return page;
        }

        private Panel BuildSettingsPage()
        {
            Panel page = CreatePage();
            settingsFlow = new FlowLayoutPanel();
            settingsFlow.Dock = DockStyle.Fill;
            settingsFlow.AutoScroll = true;
            settingsFlow.FlowDirection = FlowDirection.TopDown;
            settingsFlow.WrapContents = false;
            settingsFlow.BackColor = Theme.Background;
            settingsFlow.Padding = new Padding(0, 0, 8, 0);
            settingsFlow.Resize += delegate { LayoutSettingsCards(); };

            // Monitoring card
            RoundedPanel card1 = NewSettingsCard(196);
            AddCardTitle(card1, "监测设置", "调整采样频率与本地记录方式");
            AddText(card1, "刷新间隔", 20, 84, Theme.TextPrimary, Theme.BodyFont);
            segRefresh = new SegmentedControl();
            segRefresh.Items = new string[] { "1 秒", "2 秒", "5 秒", "10 秒" };
            segRefresh.Width = 280;
            segRefresh.Left = 150;
            segRefresh.Top = 78;
            segRefresh.SelectedIndexChanged += delegate { ApplyRefreshInterval(); };
            card1.Controls.Add(segRefresh);

            AddText(card1, "自动记录温度数据", 20, 133, Theme.TextPrimary, Theme.BodyFont);
            Label logHint = AddText(card1, "按天保存为 CSV，只写入本机", 20, 155, Theme.TextMuted, Theme.SmallFont);
            toggleLog = new ToggleSwitch();
            toggleLog.Left = 470;
            toggleLog.Top = 128;
            toggleLog.CheckedChanged += delegate
            {
                settings.AutoLog = toggleLog.Checked;
                settings.Save();
                logger.Enabled = settings.AutoLog;
                UpdateSettingsStatus();
            };
            card1.Controls.Add(toggleLog);
            settingsFlow.Controls.Add(card1);

            // Permission card
            RoundedPanel card2 = NewSettingsCard(218);
            AddCardTitle(card2, "传感器权限", "CPU 与主板温度通常需要管理员权限和 PawnIO 驱动");
            lblPermission = AddText(card2, "权限状态：检测中", 20, 82, Theme.TextSecondary, Theme.BodyFont);
            lblDriverState = AddText(card2, "驱动状态：检测中", 20, 108, Theme.TextSecondary, Theme.BodyFont);
            PillButton btnElevate = NewSettingButton("以管理员身份重启", 20, 152, 174, PillKind.Accent);
            btnElevate.Click += delegate { RelaunchElevated(false); };
            card2.Controls.Add(btnElevate);
            PillButton btnInstall = NewSettingButton("安装 PawnIO 驱动", 204, 152, 166, PillKind.Soft);
            btnInstall.Click += delegate { InstallPawnIo(); };
            card2.Controls.Add(btnInstall);
            settingsFlow.Controls.Add(card2);

            // Data card
            RoundedPanel card3 = NewSettingsCard(208);
            AddCardTitle(card3, "数据与关于", "所有温度数据只保存在本机，不会上传");
            lblDataPath = AddText(card3, "数据目录：" + AppSettings.LogFolder, 20, 80,
                Theme.TextMuted, Theme.SmallFont);
            lblDataPath.AutoEllipsis = true;
            lblDataPath.Width = 600;
            lblLastSaved = AddText(card3, "自动记录已启用", 20, 108, Theme.TextMuted, Theme.SmallFont);
            PillButton btnOpen = NewSettingButton("打开数据目录", 20, 140, 136, PillKind.Normal);
            btnOpen.Click += delegate { OpenDataFolder(); };
            card3.Controls.Add(btnOpen);
            PillButton btnExportData = NewSettingButton("导出快照", 166, 140, 112, PillKind.Normal);
            btnExportData.Click += delegate { ExportSnapshot(); };
            card3.Controls.Add(btnExportData);
            PillButton btnClear = NewSettingButton("清空本次统计", 288, 140, 132, PillKind.Normal);
            btnClear.Click += delegate { ClearStatistics(); };
            card3.Controls.Add(btnClear);
            AddText(card3, "温巡 TempWatch v1.0  ·  LibreHardwareMonitor 0.9.6  ·  .NET Framework 4.8",
                20, 180, Theme.TextMuted, Theme.SmallFont).Width = 720;
            settingsFlow.Controls.Add(card3);

            page.Controls.Add(settingsFlow);
            return page;
        }

        private static RoundedPanel NewSettingsCard(int height)
        {
            RoundedPanel card = new RoundedPanel();
            card.Height = height;
            card.Width = 880;
            card.Margin = new Padding(0, 0, 0, 14);
            card.FillColor = Theme.Surface;
            card.BorderColor = Theme.BorderSoft;
            return card;
        }

        private static void AddCardTitle(RoundedPanel card, string title, string subtitle)
        {
            AddText(card, title, 20, 16, Theme.TextPrimary,
                new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold));
            AddText(card, subtitle, 20, 42, Theme.TextMuted, Theme.SmallFont);
        }

        private static Label AddText(Control parent, string text, int left, int top, Color color, Font font)
        {
            Label label = new Label();
            label.Text = text;
            label.Left = left;
            label.Top = top;
            label.AutoSize = true;
            label.ForeColor = color;
            label.Font = font;
            label.BackColor = parent is RoundedPanel ? Theme.Surface : Theme.Background;
            parent.Controls.Add(label);
            return label;
        }

        private static PillButton NewSettingButton(string text, int left, int top, int width, PillKind kind)
        {
            PillButton button = new PillButton();
            button.Text = text;
            button.Left = left;
            button.Top = top;
            button.Width = width;
            button.Height = 34;
            button.Kind = kind;
            return button;
        }

        private void ApplySettingsToControls()
        {
            int[] values = new int[] { 1000, 2000, 5000, 10000 };
            int index = 1;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == settings.IntervalMs) { index = i; break; }
            }
            if (segRefresh != null) segRefresh.SelectedIndex = index;
            if (toggleLog != null) toggleLog.Checked = settings.AutoLog;
            UpdateIntervalButton();
            UpdateSettingsStatus();
        }

        private void MainFormShown(object sender, EventArgs e)
        {
            service.Start();
            uiTimer.Start();
            UpdateSidebarStatus();
            UpdateSettingsStatus();
            if (Program.AutoInstallDriver && isAdministrator && !pawnIoInstalled)
            {
                BeginInvoke(new MethodInvoker(delegate { InstallPawnIo(); }));
            }
        }

        private void MainFormClosing(object sender, FormClosingEventArgs e)
        {
            uiTimer.Stop();
            service.Dispose();
            settings.Save();
        }

        private void MainFormResize(object sender, EventArgs e)
        {
            LayoutHeaderButtons();
            LayoutSensorGroups();
            LayoutSettingsCards();
        }

        private void MainFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                service.RefreshNow();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.E)
            {
                ExportSnapshot();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.D1) { ShowPage("overview"); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D2) { ShowPage("sensors"); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D3) { ShowPage("history"); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D4) { ShowPage("settings"); e.Handled = true; }
        }

        private void ShowPage(string key)
        {
            Panel page;
            if (!pages.TryGetValue(key, out page)) return;
            currentPage = key;
            foreach (KeyValuePair<string, Panel> item in pages)
            {
                item.Value.Visible = item.Key == key;
            }
            foreach (KeyValuePair<string, NavButton> item in navButtons)
            {
                item.Value.Active = item.Key == key;
            }
            page.BringToFront();
            switch (key)
            {
                case "overview":
                    lblPageTitle.Text = "温度总览";
                    lblPageSubtitle.Text = "实时掌握处理器、显卡、主板、硬盘等部件的温度变化";
                    break;
                case "sensors":
                    lblPageTitle.Text = "全部传感器";
                    lblPageSubtitle.Text = "按硬件分组查看每一路温度读数与健康状态";
                    break;
                case "history":
                    lblPageTitle.Text = "趋势统计";
                    lblPageSubtitle.Text = "观察温度曲线与本次运行统计";
                    break;
                case "settings":
                    lblPageTitle.Text = "设置";
                    lblPageSubtitle.Text = "管理采样频率、数据记录和传感器访问权限";
                    UpdateSettingsStatus();
                    break;
            }
        }

        private void UiTimerTick(object sender, EventArgs e)
        {
            Snapshot snapshot = service.GetSnapshot();
            if (snapshot == null) return;
            latest = snapshot;
            UpdateDashboard(snapshot);
            if (settings.AutoLog) logger.Write(snapshot);
        }

        private void UpdateDashboard(Snapshot snapshot)
        {
            foreach (string key in Categories.Ordered)
            {
                SummaryCard card;
                if (summaryCards.TryGetValue(key, out card))
                {
                    card.SetReading(snapshot.GetCategory(key));
                }
            }
            UpdateBanner(snapshot);
            UpdateSensorPage(snapshot);
            if (historyChart != null) historyChart.SetSnapshot(snapshot);
            if (statsTable != null) statsTable.SetSnapshot(snapshot);
            if (lblSensorSummary != null)
            {
                int total = snapshot.Sensors.Count;
                lblSensorSummary.Text = string.Format("已发现 {0} 个温度传感器  ·  {1} 个正在读取  ·  最后刷新 {2:HH:mm:ss}",
                    total, snapshot.ValidSensorCount, snapshot.Timestamp);
            }
            if (lblLastSaved != null)
            {
                if (!settings.AutoLog) lblLastSaved.Text = "自动记录已关闭";
                else if (!string.IsNullOrEmpty(logger.LastError)) lblLastSaved.Text = "记录失败：" + logger.LastError;
                else if (!string.IsNullOrEmpty(logger.ActiveFile)) lblLastSaved.Text = "正在记录：" + Path.GetFileName(logger.ActiveFile);
                else lblLastSaved.Text = "自动记录已启用，等待首个采样";
            }
            UpdateSidebarStatus();
        }

        private void UpdateBanner(Snapshot snapshot)
        {
            if (snapshot != null && !string.IsNullOrEmpty(snapshot.Error))
            {
                banner.Tone = BannerTone.Error;
                banner.TitleText = "传感器读取异常";
                string error = snapshot.Error;
                if (error.Length > 95) error = error.Substring(0, 94) + "…";
                banner.DetailText = error;
                banner.ActionText = "立即重试";
                bannerAction = "retry";
                banner.Invalidate();
                return;
            }
            if (snapshot == null || !snapshot.Initialized)
            {
                banner.Tone = BannerTone.Normal;
                banner.TitleText = "正在初始化硬件传感器";
                banner.DetailText = "首次打开可能需要几秒钟，请稍候…";
                banner.ActionText = "";
                bannerAction = "";
                banner.Invalidate();
                return;
            }
            if (service.Paused)
            {
                banner.Tone = BannerTone.Normal;
                banner.TitleText = "监测已暂停";
                banner.DetailText = "曲线与统计数据保持不变，点击右上角「继续」恢复采样";
                banner.ActionText = "";
                bannerAction = "";
                banner.Invalidate();
                return;
            }

            bool cpu = snapshot.GetCategory(Categories.Cpu) != null &&
                       snapshot.GetCategory(Categories.Cpu).HasValue;
            if (!isAdministrator && !cpu)
            {
                banner.Tone = BannerTone.Warning;
                banner.TitleText = "部分温度暂时无法读取";
                banner.DetailText = "当前为标准权限。CPU 与主板温度通常需要管理员权限及 PawnIO 驱动。";
                banner.ActionText = "启用完整监测";
                bannerAction = "elevate";
            }
            else if (isAdministrator && !pawnIoInstalled && !cpu)
            {
                banner.Tone = BannerTone.Warning;
                banner.TitleText = "需要安装传感器驱动";
                banner.DetailText = "PawnIO 是 LibreHardwareMonitor 的底层访问组件，安装后即可读取 CPU 温度。";
                banner.ActionText = "安装驱动";
                bannerAction = "install";
            }
            else if (!cpu)
            {
                banner.Tone = BannerTone.Warning;
                banner.TitleText = "CPU 温度不可用";
                banner.DetailText = "驱动与权限已就绪，但此设备未暴露 CPU 温度传感器。可继续查看其他部件。";
                banner.ActionText = "重新检测";
                bannerAction = "retry";
            }
            else
            {
                banner.Tone = BannerTone.Normal;
                banner.TitleText = "监测运行正常";
                banner.DetailText = string.Format("已读取 {0} 个温度数据 · 每 {1:0.#} 秒刷新一次 · 数据仅保存在本机",
                    snapshot.ValidSensorCount, settings.IntervalMs / 1000.0);
                banner.ActionText = "";
                bannerAction = "";
            }
            banner.Invalidate();
        }

        private void HandleBannerAction()
        {
            switch (bannerAction)
            {
                case "retry":
                    service.RefreshNow();
                    break;
                case "install":
                    InstallPawnIo();
                    break;
                case "elevate":
                    EnableFullMonitoring();
                    break;
                default:
                    EnableFullMonitoring();
                    break;
            }
        }

        private void UpdateSensorPage(Snapshot snapshot)
        {
            Dictionary<string, List<SensorReading>> grouped = new Dictionary<string, List<SensorReading>>();
            List<string> order = new List<string>();
            foreach (SensorReading reading in snapshot.Sensors)
            {
                string key = reading.Info.GroupName + "|" + reading.Info.HardwareType;
                List<SensorReading> list;
                if (!grouped.TryGetValue(key, out list))
                {
                    list = new List<SensorReading>();
                    grouped[key] = list;
                    order.Add(key);
                }
                list.Add(reading);
            }

            order.Sort(delegate(string a, string b)
            {
                string[] pa = a.Split('|');
                string[] pb = b.Split('|');
                int ca = CategoryRank(pa.Length > 1 ? pa[1] : "");
                int cb = CategoryRank(pb.Length > 1 ? pb[1] : "");
                if (ca != cb) return ca.CompareTo(cb);
                return string.Compare(pa[0], pb[0], StringComparison.CurrentCultureIgnoreCase);
            });

            if (order.Count == 0)
            {
                List<string> stale = new List<string>(sensorGroupViews.Keys);
                foreach (string key in stale)
                {
                    SensorGroupView old = sensorGroupViews[key];
                    sensorFlow.Controls.Remove(old);
                    old.Dispose();
                    sensorGroupViews.Remove(key);
                }
                if (!sensorFlow.Controls.Contains(lblNoSensors))
                {
                    sensorFlow.Controls.Add(lblNoSensors);
                }
                lblNoSensors.Width = Math.Max(300, sensorFlow.ClientSize.Width - 24);
                return;
            }
            if (sensorFlow.Controls.Contains(lblNoSensors)) sensorFlow.Controls.Remove(lblNoSensors);

            HashSet<string> alive = new HashSet<string>();
            foreach (string key in order)
            {
                alive.Add(key);
                List<SensorReading> list = grouped[key];
                list.Sort(delegate(SensorReading a, SensorReading b)
                {
                    int pa = SensorPriority(a.Info.Name);
                    int pb = SensorPriority(b.Info.Name);
                    if (pa != pb) return pa.CompareTo(pb);
                    return string.Compare(a.Info.Name, b.Info.Name, StringComparison.CurrentCultureIgnoreCase);
                });
                SensorGroupView view;
                if (!sensorGroupViews.TryGetValue(key, out view))
                {
                    view = new SensorGroupView();
                    view.Margin = new Padding(0, 0, 0, 12);
                    sensorGroupViews[key] = view;
                    sensorFlow.Controls.Add(view);
                }
                string[] parts = key.Split('|');
                view.SetReadings(parts[0], parts.Length > 1 ? parts[1] : "", list);
                view.Width = Math.Max(420, sensorFlow.ClientSize.Width - 26);
            }

            List<string> remove = new List<string>();
            foreach (string key in sensorGroupViews.Keys)
            {
                if (!alive.Contains(key)) remove.Add(key);
            }
            foreach (string key in remove)
            {
                SensorGroupView view = sensorGroupViews[key];
                sensorFlow.Controls.Remove(view);
                view.Dispose();
                sensorGroupViews.Remove(key);
            }

            for (int i = 0; i < order.Count; i++)
            {
                SensorGroupView view = sensorGroupViews[order[i]];
                sensorFlow.Controls.SetChildIndex(view, i);
            }
        }

        private static int CategoryRank(string hardwareType)
        {
            string type = hardwareType.ToLowerInvariant();
            if (type.Contains("cpu")) return 0;
            if (type.Contains("gpu")) return 1;
            if (type.Contains("superio") || type.Contains("motherboard") || type.Contains("embedded")) return 2;
            if (type.Contains("storage")) return 3;
            if (type.Contains("memory")) return 4;
            if (type.Contains("battery")) return 5;
            return 6;
        }

        private static int SensorPriority(string name)
        {
            string[] priority = new string[]
            {
                "CPU Package", "Core Max", "Core Average", "GPU Core", "GPU Hot Spot",
                "GPU Memory Junction", "Temperature", "Temperature #1"
            };
            for (int i = 0; i < priority.Length; i++)
            {
                if (string.Equals(name, priority[i], StringComparison.OrdinalIgnoreCase)) return i;
            }
            if (name.StartsWith("CPU Core #", StringComparison.OrdinalIgnoreCase)) return 20;
            if (name.StartsWith("P-Core", StringComparison.OrdinalIgnoreCase)) return 21;
            if (name.StartsWith("E-Core", StringComparison.OrdinalIgnoreCase)) return 22;
            return 30;
        }

        private void LayoutSensorGroups()
        {
            if (sensorFlow == null) return;
            foreach (SensorGroupView view in sensorGroupViews.Values)
            {
                view.Width = Math.Max(420, sensorFlow.ClientSize.Width - 26);
            }
            if (lblNoSensors != null && sensorFlow.Controls.Contains(lblNoSensors))
            {
                lblNoSensors.Width = Math.Max(300, sensorFlow.ClientSize.Width - 24);
            }
        }

        private void LayoutSettingsCards()
        {
            if (settingsFlow == null) return;
            int width = Math.Max(720, settingsFlow.ClientSize.Width - 24);
            foreach (Control control in settingsFlow.Controls)
            {
                control.Width = width;
            }
        }

        private void UpdateSidebarStatus()
        {
            if (lblAccess == null) return;
            lblAccess.Text = isAdministrator ? "● 管理员权限" : "● 标准权限";
            lblAccess.ForeColor = isAdministrator ? Theme.Green : Theme.Amber;
            bool cpuReady = latest != null && latest.GetCategory(Categories.Cpu) != null &&
                            latest.GetCategory(Categories.Cpu).HasValue;
            btnSetup.Text = (isAdministrator && (pawnIoInstalled || cpuReady)) ? "重新检测传感器" : "启用完整监测";
            if (pawnIoInstalled || cpuReady)
            {
                lblDriver.Text = "● 传感器驱动已就绪";
                lblDriver.ForeColor = Theme.Green;
            }
            else
            {
                lblDriver.Text = "● 传感器驱动未安装";
                lblDriver.ForeColor = Theme.Amber;
            }
        }

        private void UpdateSettingsStatus()
        {
            if (lblPermission == null) return;
            lblPermission.Text = isAdministrator ? "权限状态：管理员（可访问底层传感器）" :
                "权限状态：标准用户（部分传感器不可用）";
            lblPermission.ForeColor = isAdministrator ? Theme.Green : Theme.Amber;
            bool cpuReady = latest != null && latest.GetCategory(Categories.Cpu) != null &&
                            latest.GetCategory(Categories.Cpu).HasValue;
            if (pawnIoInstalled || cpuReady)
            {
                lblDriverState.Text = pawnIoInstalled ? "驱动状态：PawnIO 已安装" : "驱动状态：底层传感器已就绪";
                lblDriverState.ForeColor = Theme.Green;
            }
            else
            {
                lblDriverState.Text = "驱动状态：PawnIO 未安装";
                lblDriverState.ForeColor = Theme.Amber;
            }
            if (lblDataPath != null)
            {
                lblDataPath.Text = "数据目录：" + AppSettings.LogFolder;
            }
        }

        private void TogglePause()
        {
            service.Paused = !service.Paused;
            btnPause.Text = service.Paused ? "继续" : "暂停";
            if (latest != null) UpdateBanner(latest);
        }

        private void CycleInterval()
        {
            int[] values = new int[] { 1000, 2000, 5000, 10000 };
            int index = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == settings.IntervalMs) { index = i; break; }
            }
            index = (index + 1) % values.Length;
            settings.IntervalMs = values[index];
            settings.Save();
            service.IntervalMs = settings.IntervalMs;
            if (segRefresh != null) segRefresh.SelectedIndex = index;
            UpdateIntervalButton();
        }

        private void ApplyRefreshInterval()
        {
            int[] values = new int[] { 1000, 2000, 5000, 10000 };
            int index = segRefresh.SelectedIndex;
            if (index < 0 || index >= values.Length) return;
            settings.IntervalMs = values[index];
            settings.Save();
            service.IntervalMs = settings.IntervalMs;
            UpdateIntervalButton();
        }

        private void UpdateIntervalButton()
        {
            if (btnInterval != null)
            {
                btnInterval.Text = (settings.IntervalMs / 1000) + " 秒";
            }
        }

        private void EnableFullMonitoring()
        {
            if (!isAdministrator)
            {
                DialogResult result = MessageBox.Show(this,
                    "读取 CPU 和主板温度需要管理员权限。\r\n\r\n现在以管理员身份重新启动「温巡」吗？",
                    "启用完整温度监测", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (result == DialogResult.Yes) RelaunchElevated(!pawnIoInstalled);
                return;
            }

            if (!pawnIoInstalled)
            {
                InstallPawnIo();
                return;
            }

            MessageBox.Show(this,
                "权限和驱动均已就绪。部分笔记本或受安全策略限制的设备不会暴露 CPU 温度，\r\n" +
                "但显卡、硬盘等其他可用传感器仍会正常显示。",
                "传感器检测", MessageBoxButtons.OK, MessageBoxIcon.Information);
            service.RefreshNow();
        }

        private void RelaunchElevated(bool continueInstall)
        {
            try
            {
                settings.Save();
                ProcessStartInfo start = new ProcessStartInfo();
                start.FileName = Application.ExecutablePath;
                start.Arguments = continueInstall ? "--restart --install-driver" : "--restart";
                start.WorkingDirectory = Application.StartupPath;
                start.UseShellExecute = true;
                start.Verb = "runas";
                Process.Start(start);
                Close();
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode != 1223)
                {
                    MessageBox.Show(this, "无法提升权限：" + ex.Message, "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法重新启动：" + ex.Message, "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void InstallPawnIo()
        {
            if (!isAdministrator)
            {
                DialogResult elevate = MessageBox.Show(this,
                    "安装传感器驱动需要管理员权限。现在以管理员身份重新启动并继续吗？",
                    "安装 PawnIO", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (elevate == DialogResult.Yes) RelaunchElevated(true);
                return;
            }

            string installer = Path.Combine(Application.StartupPath, "deps", "PawnIO_setup.exe");
            if (!File.Exists(installer))
            {
                MessageBox.Show(this,
                    "未找到驱动安装包：\r\n" + installer + "\r\n\r\n请重新解压完整程序包。",
                    "缺少文件", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show(this,
                "将安装 PawnIO 2.2.0 传感器驱动（来自 LibreHardwareMonitor 官方依赖）。\r\n\r\n" +
                "安装完成后「温巡」会自动重启，以加载驱动。继续吗？",
                "安装 PawnIO", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (result != DialogResult.Yes) return;

            try
            {
                UseWaitCursor = true;
                ProcessStartInfo start = new ProcessStartInfo();
                start.FileName = installer;
                start.Arguments = "-install -silent";
                start.UseShellExecute = false;
                start.CreateNoWindow = true;
                using (Process process = Process.Start(start))
                {
                    if (process == null)
                    {
                        MessageBox.Show(this, "无法启动驱动安装程序。", "安装失败",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    process.WaitForExit(180000);
                    if (!process.HasExited)
                    {
                        MessageBox.Show(this, "驱动安装超时，请稍后手动运行 deps\\PawnIO_setup.exe。",
                            "安装超时", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    int exitCode = process.ExitCode;
                    if (exitCode != 0 && exitCode != 3010)
                    {
                        MessageBox.Show(this, "驱动安装程序返回代码 " + exitCode +
                            "。请手动运行 deps\\PawnIO_setup.exe 后重试。", "安装未完成",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (exitCode == 3010)
                    {
                        pendingRebootAfterDriverInstall = true;
                    }
                }
                pawnIoInstalled = DetectPawnIo();
                UpdateSidebarStatus();
                UpdateSettingsStatus();
                MessageBox.Show(this, pendingRebootAfterDriverInstall
                        ? "PawnIO 驱动安装完成，Windows 提示需要重启电脑才能完全生效。应用将重新启动。"
                        : "PawnIO 驱动安装完成，应用将重新启动。", "安装成功",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                RestartSelf();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "驱动安装失败：" + ex.Message, "安装失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        private void RestartSelf()
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo();
                start.FileName = Application.ExecutablePath;
                start.Arguments = "--restart";
                start.WorkingDirectory = Application.StartupPath;
                start.UseShellExecute = true;
                Process.Start(start);
            }
            catch { }
            Close();
        }

        private void ClearStatistics()
        {
            if (MessageBox.Show(this, "清空本次运行的曲线、最低 / 平均 / 最高统计？\r\n已写入的 CSV 文件不会删除。",
                "清空统计", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            service.ResetStatistics();
            if (historyChart != null) historyChart.SetSnapshot(service.GetSnapshot());
            if (statsTable != null) statsTable.SetSnapshot(service.GetSnapshot());
        }

        private void OpenDataFolder()
        {
            try { Process.Start("explorer.exe", AppSettings.LogFolder); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "无法打开目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ExportSnapshot()
        {
            if (latest == null)
            {
                MessageBox.Show(this, "还没有可导出的温度数据。", "导出快照",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Title = "导出温度快照";
            dialog.Filter = "CSV 文件 (*.csv)|*.csv";
            dialog.FileName = "TempWatch_" + latest.Timestamp.ToString("yyyyMMdd_HHmmss") + ".csv";
            dialog.InitialDirectory = AppSettings.DataFolder;
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                StringBuilder text = new StringBuilder();
                text.AppendLine("温巡 · TempWatch 温度快照");
                text.AppendLine("导出时间," + Csv(latest.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")));
                text.AppendLine("有效传感器," + latest.ValidSensorCount);
                text.AppendLine();
                text.AppendLine("部件,当前 (°C),最低 (°C),平均 (°C),最高 (°C)");
                foreach (string key in Categories.Ordered)
                {
                    CategoryReading reading = latest.GetCategory(key);
                    text.AppendLine(string.Join(",",
                        Csv(reading == null ? Categories.Title(key) : reading.Title),
                        Csv(reading != null && reading.Value.HasValue ? reading.Value.Value.ToString("0.0", CultureInfo.InvariantCulture) : ""),
                        Csv(reading != null && reading.Min.HasValue ? reading.Min.Value.ToString("0.0", CultureInfo.InvariantCulture) : ""),
                        Csv(reading != null && reading.SampleCount > 0 ? reading.Average.ToString("0.0", CultureInfo.InvariantCulture) : ""),
                        Csv(reading != null && reading.Max.HasValue ? reading.Max.Value.ToString("0.0", CultureInfo.InvariantCulture) : "")));
                }
                text.AppendLine();
                text.AppendLine("硬件类型,硬件,传感器,当前温度 (°C)");
                foreach (SensorReading reading in latest.Sensors)
                {
                    text.AppendLine(string.Join(",",
                        Csv(reading.Info.HardwareType),
                        Csv(reading.Info.GroupName),
                        Csv(reading.Info.Name),
                        Csv(reading.Value.HasValue ? reading.Value.Value.ToString("0.0", CultureInfo.InvariantCulture) : "")));
                }
                File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
                MessageBox.Show(this, "已导出：\r\n" + dialog.FileName, "导出成功",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "导出失败：" + ex.Message, "导出失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string Csv(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        private static bool DetectPawnIo()
        {
            try
            {
                using (RegistryKey services = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                {
                    if (services != null)
                    {
                        foreach (string name in services.GetSubKeyNames())
                        {
                            if (name.IndexOf("PawnIO", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                        }
                    }
                }
                string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (Directory.Exists(Path.Combine(programFiles, "PawnIO"))) return true;
            }
            catch { }
            return false;
        }

        private void SidebarPaint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
            {
                e.Graphics.DrawLine(pen, sidebar.ClientSize.Width - 1, 0,
                    sidebar.ClientSize.Width - 1, sidebar.ClientSize.Height);
            }
        }

        private void SidebarFooterPaint(object sender, PaintEventArgs e)
        {
            Control footer = (Control)sender;
            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
            {
                e.Graphics.DrawLine(pen, 18, 0, footer.ClientSize.Width - 18, 0);
            }
        }

        private void HeaderPaint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
            {
                e.Graphics.DrawLine(pen, 0, headerPanel.ClientSize.Height - 1,
                    headerPanel.ClientSize.Width, headerPanel.ClientSize.Height - 1);
            }
        }
    }
}
