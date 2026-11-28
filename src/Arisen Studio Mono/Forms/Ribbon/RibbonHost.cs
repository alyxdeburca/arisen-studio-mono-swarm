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
        private readonly Dictionary<string, Panel> _tabUnderlines = new Dictionary<string, Panel>();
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
                    // Groups wrap to a second row when the window is narrower than the groups (CI run 10 cut Quick Settings at the edge).
                    WrapContents = true,
                    FlowDirection = FlowDirection.LeftToRight,
                    Padding = new Padding(4, 2, 4, 2),
                    Margin = Padding.Empty,
                    Visible = false
                };
                // Only the selected page is a child of the content panel (SelectTab), so the other page cannot show through.
                _tabPages[tab] = page;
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

            // The header strip (donate and update) has no border line in Windows. The stock renderer draws one along the strip, which
            // showed as a light line from the Tools tab to the right edge in CI run 7, so this strip uses a renderer without it.
            HeaderStrip = new ActionStrip { Dock = DockStyle.Fill, Renderer = new BorderlessRenderer() };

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
        /// Adds a group to a tab page and returns its command strip. The group is a column: the strip (the buttons, each with
        /// its icon above its caption) and the group caption under it. The column is sized by the buttons (AutoSize), so the
        /// buttons are shown at their real size. A thin separator is drawn on the group's right edge. An unknown tab gives null,
        /// and the caller keeps its commands where they were.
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
                Dock = DockStyle.None,
                AutoSize = true,
                GripStyle = ToolStripGripStyle.Hidden,
                ImageScalingSize = new Size(32, 32),
                Font = Font,
                Padding = new Padding(4, 0, 4, 0),
                BackColor = BackColor,
                // Room for a 32 px icon above two caption lines (CI run 13: the strips were 28 px, so the icons had no space). The
                // minimum keeps the auto-sized strip at this height; the group caption sits under it.
                MinimumSize = new Size(0, 32 + Font.Height * 2 + 16)
            };

            Label label = new Label
            {
                Text = caption ?? string.Empty,
                AutoSize = false,
                Height = Font.Height + 4,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false,
                Font = Font,
                BackColor = BackColor
            };

            // The caption is as wide as the commands above it, so it is centred under them.
            strip.SizeChanged += delegate { label.Width = strip.Width; };

            FlowLayoutPanel column = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 1, 0)
            };
            column.Controls.Add(strip);
            column.Controls.Add(label);

            // The separator: a 1 px line on the right edge, in the padding the column keeps for it.
            column.Paint += delegate (object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(OldDarkSkin.Border))
                {
                    int x = column.ClientSize.Width - 1;
                    e.Graphics.DrawLine(pen, x, 0, x, column.ClientSize.Height);
                }
            };

            page.Controls.Add(column);
            return strip;
        }

        /// <summary>Shows one tab page and marks its tab button. An unknown tab leaves the selection as it is.</summary>
        public void SelectTab(string tab)
        {
            if (tab == null || !_tabPages.ContainsKey(tab))
            {
                return;
            }

            // Swap the page in the content panel: the other tab's page is removed, not just hidden (CI run 10 showed controls of the
            // hidden page at the left edge of the visible one).
            FlowLayoutPanel selected = _tabPages[tab];
            _content.SuspendLayout();
            _content.Controls.Clear();
            selected.Visible = true;
            _content.Controls.Add(selected);
            _content.ResumeLayout(true);

            foreach (KeyValuePair<string, Button> button in _tabButtons)
            {
                button.Value.Font = button.Key == tab ? _boldFont : Font;
            }

            // Windows: a thin underline under the active tab only (windows-readme-dashboard.png).
            // The strip is always 2 px tall (a colour change, not a hide), so selecting a tab does not move the tab row.
            foreach (KeyValuePair<string, Panel> underline in _tabUnderlines)
            {
                underline.Value.BackColor = underline.Key == tab ? OldDarkSkin.Text : OldDarkSkin.Window;
            }

            _selectedTab = tab;
        }

        private Control MakeTab(string tab)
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

            // The underline sits under the button and is shown only for the selected tab.
            Panel underline = new Panel { Dock = DockStyle.Bottom, Height = 2, BackColor = OldDarkSkin.Window };
            _tabUnderlines[tab] = underline;

            Panel cell = new Panel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
            cell.Controls.Add(underline);
            cell.Controls.Add(button);
            return cell;
        }

        // A professional renderer without the strip's border line (the header strip only).
        private sealed class BorderlessRenderer : ToolStripProfessionalRenderer
        {
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
            }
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
