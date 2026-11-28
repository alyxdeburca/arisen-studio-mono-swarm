using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArisenStudio.Controls;

namespace ArisenStudio.Shell
{
    /// <summary>
    /// The ribbon area of the main window (Windows: integration/visual-guide/windows-readme-dashboard.png): a row of tabs
    /// (Home, Tools), a page of groups per tab, and a header strip on the right of the tab row for the donate and update
    /// buttons. Each group is a ToolStrip (large icons over captions) with a caption under it and a thin dark separator on
    /// its right. The commands live in the ToolStrips; <see cref="RibbonBar" /> decides which group each command goes in.
    /// </summary>
    internal sealed class RibbonHost : Panel
    {
        public const string HomeTab = "Home";
        public const string ToolsTab = "Tools";

        private readonly TableLayoutPanel _tabRow;
        private readonly Panel _content;
        private readonly Dictionary<string, Button> _tabButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, FlowLayoutPanel> _tabPages = new Dictionary<string, FlowLayoutPanel>();
        private readonly Font _boldFont;
        private readonly Label _profileName;
        private string _selectedTab;

        /// <summary>Shows the console profile name at the top left (old application button text). Null or empty shows nothing. UI thread only.</summary>
        public void SetProfileName(string name)
        {
            _profileName.Text = name ?? string.Empty;
        }

        public RibbonHost()
        {
            Font = SystemFonts.MessageBoxFont;
            _boldFont = new Font(Font, FontStyle.Bold);
            Dock = DockStyle.Top;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = OldDarkSkin.Panel;

            // The content is added first so the docked tab row (added last) takes the top edge.
            _content = new Panel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            foreach (string tab in new[] { HomeTab, ToolsTab })
            {
                FlowLayoutPanel page = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    FlowDirection = FlowDirection.LeftToRight,
                    Padding = new Padding(4, 2, 4, 2),
                    Margin = Padding.Empty,
                    Visible = false
                };
                _tabPages[tab] = page;
                _content.Controls.Add(page);
            }
            Controls.Add(_content);

            FlowLayoutPanel tabs = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
            tabs.Controls.Add(MakeTab(HomeTab));
            tabs.Controls.Add(MakeTab(ToolsTab));

            // Old RibbonControlMain.ApplicationButtonText (MainWindow.cs:10378-10383): the console profile name sits top left,
            // above the tab headers (windows-readme-dashboard.png). Two rows: the name, then the tabs. Both AutoSize, so the
            // row grows to fit the name and nothing is clipped.
            // The text is empty until a profile is chosen, and an empty AutoSize label is 0 px wide. The minimum keeps its cell a
            // real size (CI page capture: 0x24 label), so the name is laid out and shows as soon as it has text.
            _profileName = new Label { AutoSize = true, Font = _boldFont, Margin = new Padding(8, 4, 8, 0), Text = string.Empty, MinimumSize = new Size(1, Font.Height + 6) };
            TableLayoutPanel left = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            _ = left.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _ = left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _ = left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.Controls.Add(_profileName, 0, 0);
            left.Controls.Add(tabs, 0, 1);

            HeaderStrip = new ActionStrip { Dock = DockStyle.Fill };

            _tabRow = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            _ = _tabRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _ = _tabRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _ = _tabRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _tabRow.Controls.Add(left, 0, 0);
            _tabRow.Controls.Add(HeaderStrip, 1, 0);
            Controls.Add(_tabRow);

            SelectTab(HomeTab);
        }

        /// <summary>The strip on the right of the tab row (donate and update buttons).</summary>
        public ActionStrip HeaderStrip { get; private set; }

        /// <summary>The tab that is shown now (HomeTab or ToolsTab).</summary>
        public string SelectedTab
        {
            get { return _selectedTab; }
        }

        /// <summary>
        /// Adds a group box to a tab page and returns its strip. The caption is shown under the group's commands. An unknown
        /// tab gives null, and the caller keeps its commands where they were.
        /// </summary>
        public ToolStrip AddGroup(string tab, string caption)
        {
            FlowLayoutPanel page;
            if (tab == null || !_tabPages.TryGetValue(tab, out page))
            {
                return null;
            }

            ToolStrip strip = new ToolStrip
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                GripStyle = ToolStripGripStyle.Hidden,
                ImageScalingSize = new Size(32, 32),
                Font = Font,
                Padding = new Padding(4, 0, 4, 0)
            };

            Label label = new Label
            {
                Text = caption ?? string.Empty,
                Dock = DockStyle.Bottom,
                AutoSize = false,
                Height = Font.Height + 4,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false,
                Font = Font
            };

            // The group is a two-column table: the commands and caption in an auto-sized column, and a 1 px separator column whose
            // cell fills the full row height. (CI page capture: a docked-right panel gave the separator 1x0 and it was invisible.)
            Panel body = new Panel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
            body.Controls.Add(label);
            body.Controls.Add(strip);

            Panel separator = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = OldDarkSkin.Border };

            TableLayoutPanel group = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _ = group.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _ = group.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 1F));
            _ = group.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            group.Controls.Add(body, 0, 0);
            group.Controls.Add(separator, 1, 0);
            page.Controls.Add(group);
            return strip;
        }

        /// <summary>Shows one tab page and marks its tab button. An unknown tab leaves the selection as it is.</summary>
        public void SelectTab(string tab)
        {
            if (tab == null || !_tabPages.ContainsKey(tab))
            {
                return;
            }

            foreach (KeyValuePair<string, FlowLayoutPanel> page in _tabPages)
            {
                page.Value.Visible = page.Key == tab;
            }

            foreach (KeyValuePair<string, Button> button in _tabButtons)
            {
                button.Value.Font = button.Key == tab ? _boldFont : Font;
            }

            _selectedTab = tab;
        }

        private Button MakeTab(string tab)
        {
            Button button = new Button
            {
                Text = tab,
                FlatStyle = FlatStyle.Flat,
                AutoSize = true,
                Margin = Padding.Empty,
                TabStop = false,
                UseMnemonic = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => SelectTab(tab);
            _tabButtons[tab] = button;
            return button;
        }

        protected override void Dispose(bool disposing)
        {
            // The base disposes the child controls first; they use _boldFont, so the font goes last.
            base.Dispose(disposing);

            if (disposing)
            {
                _boldFont.Dispose();
            }
        }
    }
}
