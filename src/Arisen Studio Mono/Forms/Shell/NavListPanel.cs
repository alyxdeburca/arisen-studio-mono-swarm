using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArisenStudio.Controls;

namespace ArisenStudio.Shell
{
    /// <summary>
    /// Raised when a page leaf is selected, by a click or by SelectLeaf. Carries the leaf key (a ShellPageKeys value).
    /// </summary>
    internal sealed class NavLeafEventArgs : EventArgs
    {
        public NavLeafEventArgs(string leafKey)
        {
            LeafKey = leafKey;
        }

        public string LeafKey { get; private set; }
    }

    /// <summary>
    /// Left navigation: two groups and the page leaves, in a stock TreeView with owner-drawn rows. This is the design's fallback for the old
    /// accordion (MW1-081 to MW1-094). Leaves show a 16 px icon from NavIcons where one exists (Wave B N2).
    /// Groups can be selected but raise nothing; leaves raise LeafSelected. The tree is rebuilt from the entry list on every change.
    /// SetLeafVisible is the platform-visibility hook (MW1-021). SetLeafCaption and SetGroupCaption are the language hook (MW2-029).
    /// UI thread only.
    /// </summary>
    internal sealed class NavListPanel : Panel
    {
        private sealed class NavEntry
        {
            public bool IsGroup;
            public string Key;
            public string Caption;
            public string Group;
            public bool Visible;
        }

        private readonly List<NavEntry> _entries = new List<NavEntry>();
        private readonly Dictionary<string, TreeNode> _groupNodes = new Dictionary<string, TreeNode>();
        private readonly Dictionary<string, TreeNode> _leafNodes = new Dictionary<string, TreeNode>();
        private readonly TreeView _tree;
        private bool _suppress;
        private readonly Font _groupFont;

        // Nav row metrics (Windows sidebar): the icon slot is 16 px at x 12, captions start at x 34 (with or without an icon),
        // and the selected leaf is a rounded fill inset 6 px from each side, radius 6, #333333.
        private const int NavIconLeft = 12;
        private const int NavIconSize = 16;
        private const int NavTextLeft = 34;
        private const int NavRowInset = 6;
        private const int NavSelectedRadius = 6;
        private static readonly Color NavSelectedFill = Color.FromArgb(51, 51, 51);

        public NavListPanel()
        {
            // The panel colour, the same colour the skin gives the status bar (OldDarkSkin.PaintToolStrip), so the nav column
            // runs unbroken into the status bar (CI run 16: the colour changed at the last row, y 507).
            BackColor = OldDarkSkin.Panel;
            // Windows sidebar (integration/visual-guide/windows-readme-dashboard.png, old AccordionControl): flat rows with a
            // full-row highlight, no plus/minus glyphs, group headers in bold that are not selectable (a click toggles them).
            _tree = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = false,
                ShowRootLines = false,
                ShowPlusMinus = false,
                BorderStyle = BorderStyle.None,
                Font = SystemFonts.MessageBoxFont,
                ItemHeight = SystemFonts.MessageBoxFont.Height + 12,
                Indent = 18,
                BackColor = OldDarkSkin.Panel,
                // Owner-drawn rows, so the selected row can use the skin's dark selection colour (Windows: dark grey with white text).
                DrawMode = TreeViewDrawMode.OwnerDrawText
            };
            _groupFont = AppFonts.Bold(_tree.Font);
            _tree.BeforeSelect += TreeBeforeSelect;
            _tree.NodeMouseClick += TreeNodeMouseClick;
            _tree.AfterSelect += TreeAfterSelect;
            // The rules under Dashboard and Settings (TreePaintSeparators) are no longer subscribed: Wave B N2 asks for no rules
            // under the headers or the selected row. The method stays in the file (no deletes).
            _tree.DrawNode += TreeDrawNode;
            Controls.Add(_tree);
        }

        // Board 181 (Kirchner's sweep): _groupFont was never disposed.
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _groupFont.Dispose();
            }
            base.Dispose(disposing);
        }

        public event EventHandler<NavLeafEventArgs> LeafSelected;

        public void AddGroup(string groupKey, string caption)
        {
            if (groupKey == null)
            {
                throw new ArgumentNullException("groupKey");
            }
            if (FindEntry(groupKey, true) != null)
            {
                throw new ArgumentException("Group already added: " + groupKey, "groupKey");
            }

            _entries.Add(new NavEntry { IsGroup = true, Key = groupKey, Caption = caption == null ? string.Empty : caption, Visible = true });
            Rebuild();
        }

        /// <summary>
        /// Adds a leaf under a group. A null groupKey puts the leaf at the top level (the Dashboard leaf).
        /// </summary>
        public void AddLeaf(string groupKey, string leafKey, string caption)
        {
            if (leafKey == null)
            {
                throw new ArgumentNullException("leafKey");
            }
            if (groupKey != null && FindEntry(groupKey, true) == null)
            {
                throw new ArgumentException("Group not added yet: " + groupKey, "groupKey");
            }
            if (FindEntry(leafKey, false) != null)
            {
                throw new ArgumentException("Leaf already added: " + leafKey, "leafKey");
            }

            _entries.Add(new NavEntry { IsGroup = false, Key = leafKey, Caption = caption == null ? string.Empty : caption, Group = groupKey, Visible = true });
            Rebuild();
        }

        /// <summary>
        /// True if the leaf was added, even when it is hidden.
        /// </summary>
        public bool HasLeaf(string leafKey)
        {
            return FindEntry(leafKey, false) != null;
        }

        /// <summary>
        /// True if the leaf was added and its Visible flag is set (SetLeafVisible). False for an unknown or hidden leaf.
        /// </summary>
        public bool IsLeafVisible(string leafKey)
        {
            NavEntry entry = FindEntry(leafKey, false);
            return entry != null && entry.Visible;
        }

        /// <summary>
        /// Selects a visible leaf and raises LeafSelected once. Returns false for a null, unknown or hidden leaf.
        /// </summary>
        public bool SelectLeaf(string leafKey)
        {
            TreeNode node;
            if (leafKey == null)
            {
                return false;
            }
            if (!_leafNodes.TryGetValue(leafKey, out node))
            {
                return false;
            }

            _suppress = true;
            try
            {
                _tree.SelectedNode = node;
            }
            finally
            {
                _suppress = false;
            }
            RaiseLeafSelected(leafKey);
            return true;
        }

        /// <summary>
        /// Clears the nav selection without raising LeafSelected (used when a page with no nav leaf is shown, such as About).
        /// </summary>
        public void ClearLeafSelection()
        {
            _suppress = true;
            try
            {
                _tree.SelectedNode = null;
            }
            finally
            {
                _suppress = false;
            }
        }

        public bool SetLeafCaption(string leafKey, string caption)
        {
            NavEntry entry = FindEntry(leafKey, false);
            if (entry == null)
            {
                return false;
            }
            entry.Caption = caption == null ? string.Empty : caption;
            Rebuild();
            return true;
        }

        public bool SetGroupCaption(string groupKey, string caption)
        {
            NavEntry entry = FindEntry(groupKey, true);
            if (entry == null)
            {
                return false;
            }
            entry.Caption = caption == null ? string.Empty : caption;
            Rebuild();
            return true;
        }

        public bool SetLeafVisible(string leafKey, bool visible)
        {
            NavEntry entry = FindEntry(leafKey, false);
            if (entry == null)
            {
                return false;
            }
            entry.Visible = visible;
            Rebuild();
            return true;
        }

        private NavEntry FindEntry(string key, bool isGroup)
        {
            if (key == null)
            {
                return null;
            }
            foreach (NavEntry entry in _entries)
            {
                if (entry.IsGroup == isGroup && entry.Key == key)
                {
                    return entry;
                }
            }
            return null;
        }

        private void Rebuild()
        {
            string selectedKey = null;
            TreeNode current = _tree.SelectedNode;
            if (current != null)
            {
                selectedKey = current.Tag as string;
            }

            _suppress = true;
            try
            {
                _tree.Nodes.Clear();
                _groupNodes.Clear();
                _leafNodes.Clear();

                // One pass in add order, so a top-level leaf (Dashboard) stays above the groups.
                foreach (NavEntry entry in _entries)
                {
                    if (entry.IsGroup)
                    {
                        TreeNode groupNode = new TreeNode(entry.Caption) { NodeFont = _groupFont };
                        _groupNodes[entry.Key] = groupNode;
                        _tree.Nodes.Add(groupNode);
                    }
                    else if (entry.Visible)
                    {
                        TreeNode leafNode = new TreeNode(entry.Caption);
                        leafNode.Tag = entry.Key;
                        _leafNodes[entry.Key] = leafNode;
                        if (entry.Group == null)
                        {
                            _tree.Nodes.Add(leafNode);
                        }
                        else
                        {
                            _groupNodes[entry.Group].Nodes.Add(leafNode);
                        }
                    }
                }

                _tree.ExpandAll();

                TreeNode toSelect;
                if (selectedKey != null)
                {
                    if (_leafNodes.TryGetValue(selectedKey, out toSelect))
                    {
                        _tree.SelectedNode = toSelect;
                    }
                }
            }
            finally
            {
                _suppress = false;
            }
        }

        // Group headers are not selectable: a leaf has a page key in Tag, a group has none.
        private void TreeBeforeSelect(object sender, TreeViewCancelEventArgs e)
        {
            if (e.Node != null && e.Node.Tag == null)
            {
                e.Cancel = true;
            }
        }

        // A click on a group header toggles it, as the old accordion header did.
        private void TreeNodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node != null && e.Node.Tag == null)
            {
                e.Node.Toggle();
            }
        }

        private void TreeAfterSelect(object sender, TreeViewEventArgs e)
        {
            if (_suppress || e.Node == null)
            {
                return;
            }
            string key = e.Node.Tag as string;
            if (key != null)
            {
                RaiseLeafSelected(key);
            }
        }

        // Paints each row: the selected row uses the skin's selection colour with the text colour (Windows: a dark full-row
        // highlight with white text). Group headers keep the tree's colours. Without the skin, the system highlight is used.
        private void TreeDrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            bool skin = ArisenStudio.Controls.OldDarkSkin.Enabled;
            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            bool leaf = e.Node.Tag is string;
            Color back = skin ? ArisenStudio.Controls.OldDarkSkin.Panel : _tree.BackColor;
            Color fore = selected
                ? (skin ? ArisenStudio.Controls.OldDarkSkin.Text : SystemColors.HighlightText)
                : (skin && !leaf ? ArisenStudio.Controls.OldDarkSkin.TextMuted : (skin ? ArisenStudio.Controls.OldDarkSkin.Text : _tree.ForeColor));

            int width = _tree.ClientSize.Width;
            Rectangle row = new Rectangle(0, e.Bounds.Top, width, e.Bounds.Height);
            using (SolidBrush brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, row);
            }

            // The selected leaf is a rounded inset fill, with no rule under it. Without the skin, the system highlight fills the row.
            if (selected && leaf)
            {
                if (skin)
                {
                    Rectangle pill = new Rectangle(NavRowInset, e.Bounds.Top + 2, Math.Max(0, width - 2 * NavRowInset), Math.Max(0, e.Bounds.Height - 4));
                    SkinShapes.Fill(e.Graphics, pill, NavSelectedRadius, NavSelectedFill);
                }
                else
                {
                    using (SolidBrush brush = new SolidBrush(SystemColors.Highlight))
                    {
                        e.Graphics.FillRectangle(brush, row);
                    }
                }
            }

            // A leaf has its icon at the left (none for a key without one, from NavIcons); its caption starts after the icon slot
            // either way, so the captions line up. Group headers keep the tree's indent.
            int textLeft = e.Bounds.Left;
            if (leaf)
            {
                Image icon = NavIcons.Load(e.Node.Tag as string);
                if (icon != null)
                {
                    e.Graphics.DrawImage(icon, new Rectangle(NavIconLeft, e.Bounds.Top + (e.Bounds.Height - NavIconSize) / 2, NavIconSize, NavIconSize));
                }
                textLeft = NavTextLeft;
            }

            // The text runs from its indent to the right edge of the row. The node bounds are only as wide as the caption, so a
            // narrow rectangle wrapped "Installed Files" and clipped "Dashboard" (CI run 16). One line, ellipsis if it is still too long.
            Font font = e.Node.NodeFont ?? _tree.Font;
            Rectangle textRect = new Rectangle(textLeft, e.Bounds.Top, Math.Max(0, width - textLeft - 4), e.Bounds.Height);
            TextFormatFlags format = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics, e.Node.Text, font, textRect, fore, format);

            // The group headings (General, Library) are bold in the Windows reference. A TreeView row cannot use the bold label
            // path, and GDI+ bold does not render on this builder (CI run 45), so when the fake bold is in use the text is drawn
            // a second time 1 px to the right. Row heights are unchanged.
            if (!leaf && AppFonts.FakeBoldNeeded)
            {
                Rectangle shifted = new Rectangle(textRect.X + 1, textRect.Y, textRect.Width, textRect.Height);
                TextRenderer.DrawText(e.Graphics, e.Node.Text, font, shifted, fore, format);
            }
        }

        // Old NavigationMenu custom draw (MainWindow.cs:10612-10644): a separator line under the Dashboard and Settings items.
        // The line is placed from the item's text bounds (approximate row edge), so it is checked on the builder.
        private void TreePaintSeparators(object sender, PaintEventArgs e)
        {
            foreach (string key in new[] { ShellPageKeys.Dashboard, ShellPageKeys.Settings })
            {
                TreeNode node;
                if (!_leafNodes.TryGetValue(key, out node) || !node.IsVisible)
                {
                    continue;
                }
                int y = node.Bounds.Bottom + 4;
                using (Pen pen = new Pen(SystemColors.ControlDark))
                {
                    e.Graphics.DrawLine(pen, 0, y, _tree.ClientSize.Width, y);
                }
            }
        }

        private void RaiseLeafSelected(string leafKey)
        {
            EventHandler<NavLeafEventArgs> handler = LeafSelected;
            if (handler != null)
            {
                handler(this, new NavLeafEventArgs(leafKey));
            }
        }
    }
}
