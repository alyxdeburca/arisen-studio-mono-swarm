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
            _boldFont = AppFonts.Bold(Font);
            Dock = DockStyle.Top;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = OldDarkSkin.Panel;

            // The content is one fixed row (Windows keeps the ribbon one row high): the groups of the selected tab sit side by side,
            // and a page wider than the window scrolls sideways (AutoScroll) instead of wrapping. The row height covers a 32 px icon,
            // two caption lines, the group caption and the horizontal scroll bar.
            // Budget (VISUAL-PLAN R1 d): icon + two caption lines + group caption + the scroll bar, about 13% of the window height.
            int ribbonRow = (32 + Font.Height * 2 + 4) + (Font.Height + 2) + 4 + SystemInformation.HorizontalScrollBarHeight;
            // Dock Top, not Fill: the host is AutoSize, and an AutoSize parent does not count a Fill child's height, so with Fill the
            // host shrank to the tab row and the groups vanished (CI run 16). Top docks add their height to the host.
            _content = new Panel { Dock = DockStyle.Top, AutoSize = false, AutoScroll = true, Height = ribbonRow };
            foreach (string tab in new[] { HomeTab, ToolsTab })
            {
                FlowLayoutPanel page = new FlowLayoutPanel
                {
                    Dock = DockStyle.None,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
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

        /// <summary>
        /// Gives every ToolStrip in the ribbon the borderless renderer again. The skin (OldDarkSkin.Attach) gives each strip its dark
        /// renderer, which draws the outlines and the long line under the tab row (CI run 19). The ribbon is built before Attach runs,
        /// so ShellForm calls this after Attach. UI thread only.
        /// </summary>
        public void UseBorderlessRenderers()
        {
            ApplyBorderlessRenderer(this);
            // A page that is not selected is not a child of this control (SelectTab swaps it out), so its strips are reached here too.
            foreach (FlowLayoutPanel page in _tabPages.Values)
            {
                ApplyBorderlessRenderer(page);
            }
        }

        /// <summary>
        /// Prints each ribbon strip's renderer type and each ribbon panel's border style to stdout (PAGE-CAPTURE lines in the CI log).
        /// Used to find which control draws the outline boxes around the groups (CI run 40).
        /// </summary>
        public void ReportRibbonBorders()
        {
            ReportBorders(this, "ribbon");
            foreach (KeyValuePair<string, FlowLayoutPanel> page in _tabPages)
            {
                ReportBorders(page.Value, "page " + page.Key);
            }
        }

        private static void ReportBorders(Control parent, string path)
        {
            foreach (Control child in parent.Controls)
            {
                string name = child.GetType().Name;
                ToolStrip strip = child as ToolStrip;
                if (strip != null)
                {
                    Console.WriteLine("PAGE-CAPTURE ribbon strip " + path + " renderer=" + (strip.Renderer == null ? "null" : strip.Renderer.GetType().Name) + " size=" + strip.Size + " grip=" + strip.GripStyle + " renderMode=" + strip.RenderMode + " padding=" + strip.Padding + " dock=" + strip.Dock);
                }
                Panel panel = child as Panel;
                if (panel != null)
                {
                    Console.WriteLine("PAGE-CAPTURE ribbon panel " + path + " " + name + " border=" + panel.BorderStyle + " size=" + panel.Size);
                }
                ReportBorders(child, path + "/" + name);
            }
        }

        private static void ApplyBorderlessRenderer(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                ToolStrip strip = child as ToolStrip;
                if (strip != null)
                {
                    strip.Renderer = new BorderlessRenderer();
                }
                ApplyBorderlessRenderer(child);
            }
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

            ToolStrip strip = new BorderlessStrip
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
                MinimumSize = new Size(0, 32 + Font.Height * 2 + 4),
                Renderer = new BorderlessRenderer()
            };

            Label label = new Label
            {
                Text = caption ?? string.Empty,
                AutoSize = false,
                Height = Font.Height + 2,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false,
                Font = Font,
                // The group titles are muted and share one y across groups (the strips have the same minimum height).
                ForeColor = OldDarkSkin.TextMuted,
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
                // The Windows group separator is #383838 (CI run 19 asked for it; the skin border is lighter).
                using (Pen pen = new Pen(Color.FromArgb(0x38, 0x38, 0x38)))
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

            // The selected tab is bold and white; the other is muted (VISUAL-PLAN R2, windows-readme-dashboard.png).
            foreach (KeyValuePair<string, Button> button in _tabButtons)
            {
                bool isSelectedTab = button.Key == tab;
                button.Value.Font = isSelectedTab ? _boldFont : Font;
                button.Value.ForeColor = isSelectedTab ? OldDarkSkin.Text : OldDarkSkin.TextMuted;
            }

            // Windows: a 2 px blue (0,120,215) line under the active tab only. The strip is always 2 px tall (a colour change, not
            // a hide), so selecting a tab does not move the tab row.
            foreach (KeyValuePair<string, Panel> underline in _tabUnderlines)
            {
                underline.Value.BackColor = underline.Key == tab ? Color.FromArgb(0, 120, 215) : OldDarkSkin.Window;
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

        // A plain renderer (the base ToolStripRenderer, not the professional one) with no strip border and no button outline
        // (Windows: flat ribbon buttons). CI run 41 showed every strip's border empty and still a box the size of each strip, so
        // the professional base class was the suspect: this class paints only the background, the active button fill, the
        // item text and the item image, and nothing else. Shared with the status strip (ShellForm).
        /// <summary>
        /// A ToolStrip that paints over the 1 px frame Mono draws around it inside its own paint (CI runs 41 and 43: every strip
        /// reports no border and a renderer that paints none, yet each group still showed a light box; the capture was identical after the
        /// renderer was replaced). After the base paint, the outer 1 px edge is filled with the strip's background.
        /// </summary>
        internal sealed class BorderlessStrip : ToolStrip
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                OverpaintFrame(e.Graphics, ClientRectangle, BackColor);
            }

            internal static void OverpaintFrame(Graphics g, Rectangle r, Color back)
            {
                if (g == null || r.Width < 3 || r.Height < 3)
                {
                    return;
                }

                using (Pen pen = new Pen(back))
                {
                    g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
                }

                // CI run 48: single pixels were left at the bottom-right corner of each strip (about 2 px in from the edge). The
                // corner is filled as a 2x2 block at the bottom, both sides, so no pixel of the frame is left.
                using (SolidBrush brush = new SolidBrush(back))
                {
                    int bottom = r.Bottom - 2;
                    g.FillRectangle(brush, r.Right - 3, bottom, 3, 2);
                    g.FillRectangle(brush, r.X, bottom, 3, 2);
                }
            }
        }

        internal sealed class BorderlessRenderer : ToolStripRenderer
        {
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
            }

            protected override void OnRenderItemBackground(ToolStripItemRenderEventArgs e)
            {
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (string.IsNullOrEmpty(e.Text))
                {
                    return;
                }
                TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, e.TextColor, e.TextFormat);
            }

            protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
            {
                if (e.Image == null)
                {
                    return;
                }
                if (e.Item.Enabled)
                {
                    e.Graphics.DrawImage(e.Image, e.ImageRectangle);
                }
                else
                {
                    ControlPaint.DrawImageDisabled(e.Graphics, e.Image, e.ImageRectangle.X, e.ImageRectangle.Y, e.Item.BackColor);
                }
            }

            // Fills the strip (and its item margins) with the strip's own BackColor. The stock renderer paints its light
            // gradient there, which showed as the cream block at the left of the status bar (CI run 16).
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (SolidBrush brush = new SolidBrush(e.ToolStrip.BackColor))
                {
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
                }
            }

            protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
            {
                ToolStripButton button = e.Item as ToolStripButton;
                bool active = e.Item.Selected || e.Item.Pressed || (button != null && button.Checked);
                if (!active)
                {
                    return;
                }

                using (SolidBrush brush = new SolidBrush(e.Item.Pressed ? OldDarkSkin.Selection : OldDarkSkin.Hover))
                {
                    e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
                }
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
