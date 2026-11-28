using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// The dark look of the old app, in one place. The old app ran DevExpress skins (MainWindow.cs:65 CommonSkins.GetSkin,
    /// Program.cs:37 EnableFormSkins; Office 2019 Black is the skin named on the old navigation frame,
    /// MainWindow.Designer.cs:3221). The colours below are the ones the old designer files hard-code.
    ///
    /// OWNER DECISION: dark skin default ON. To go back to the stock light look, set <see cref="Enabled" /> to false and call
    /// <see cref="Revert" /> on the open forms. Every colour that is not cited to an old file is a choice made to match the
    /// old tones and needs a screenshot compare on the builder (see the notes).
    ///
    /// Controls that carry an explicit custom colour are left alone: a dialog that sets its own palette calls
    /// <see cref="MarkCustomColours" />, and any other control whose colour is not a stock colour and was not set here is skipped.
    /// Apply never throws, and calling it again changes nothing.
    /// </summary>
    public static class OldDarkSkin
    {
        // ---- Palette (old designer citations are file:line in the old tree, Arisen Studio/Forms/...) ----

        /// <summary>Window and dialog background. TransferDialog.Designer.cs:142; the same RGB 32 is the tile panel in Controls/ToolItem.Designer.cs.</summary>
        public static readonly Color Window = Color.FromArgb(32, 32, 32);

        /// <summary>Panel, group and button background. MainWindow.Designer.cs:1795 (PanelGameModsActions) and :1816 (TileControlGameMods).</summary>
        public static readonly Color Panel = Color.FromArgb(44, 44, 44);

        /// <summary>Text box, combo box and list background. MainWindow.Designer.cs:1520 (ComboBox AppearanceFocused).</summary>
        public static readonly Color Input = Color.FromArgb(43, 45, 47);

        /// <summary>Selected row and pressed button. MainWindow.Designer.cs:1357 (GridViewGameModsPS3 SelectedRow).</summary>
        public static readonly Color Selection = Color.FromArgb(53, 55, 58);

        /// <summary>Hovered tile and button. MainWindow.Designer.cs:1814 (TileControlGameMods HoveredMaskColor).</summary>
        public static readonly Color Hover = Color.FromArgb(65, 67, 70);

        /// <summary>Main text. GameCheatsDialog.Designer.cs:271 (ButtonApplyCheat ForeColor); StatItem.Designer.cs:42 uses the same.</summary>
        public static readonly Color Text = Color.FromArgb(241, 241, 241);

        /// <summary>Secondary text and column headers. PackagesFaqDialog.Designer.cs:116 (Appearance.ForeColor Gainsboro).</summary>
        public static readonly Color TextMuted = Color.Gainsboro;

        /// <summary>
        /// Column and field header colour of the item controls. The old headers set no colour of their own
        /// (DownloadFileItem.Designer.cs:124-130), so they show the skin's normal text colour. Off: the stock gray.
        /// </summary>
        public static Color MutedText
        {
            get { return Enabled ? Text : SystemColors.GrayText; }
        }

        /// <summary>Rich text and web view background. ReportIssueDialog.Designer.cs:53.</summary>
        public static readonly Color DocumentBack = Color.FromArgb(38, 38, 38);

        /// <summary>
        /// Disabled text and glyphs on the dark surfaces. The old designer's disabled tile text is SystemColors.ControlDarkDark
        /// (MainWindow.Designer.cs:1848), which resolves to about #454545 on Mono and is unreadable on the #2b2b2b buttons. This
        /// colour (#8f8f8f) is about 4.3:1 on the input and panel colours (checked, VisualWaveA1Checks) and stays dimmer than Text.
        /// Deviation from the designer, recorded in the changelog.
        /// </summary>
        public static readonly Color Disabled = Color.FromArgb(143, 143, 143);

        /// <summary>Button and grid borders. NOT in the old code: chosen to sit between Panel and Hover. Screenshot compare needed.</summary>
        public static readonly Color Border = Color.FromArgb(70, 70, 70);

        /// <summary>Grid lines. NOT in the old code: same tone as Border. Screenshot compare needed.</summary>
        public static readonly Color GridLine = Color.FromArgb(70, 70, 70);

        /// <summary>Link text. NOT in the old code (the old app used the DevExpress link colour). Screenshot compare needed.</summary>
        public static readonly Color Link = Color.FromArgb(100, 170, 240);

        /// <summary>
        /// Switch for the whole module. True (default) themes the controls passed to <see cref="Apply" /> and any control added to them later.
        /// Set it to false and call <see cref="Revert" /> to return to the stock look.
        /// </summary>
        public static bool Enabled { get; set; } = true;

        private static readonly ConditionalWeakTable<Control, Record> Themed = new ConditionalWeakTable<Control, Record>();
        private static readonly ConditionalWeakTable<Control, object> CustomMarked = new ConditionalWeakTable<Control, object>();
        private static readonly ConditionalWeakTable<Form, object> Rooted = new ConditionalWeakTable<Form, object>();
        private static readonly object Marker = new object();
        private static bool _idleHooked;

        /// <summary>
        /// The smallest text size the skin uses. Font sizes below it are raised to it (the Mono build showed the text tiny).
        /// The old app's control text is Segoe UI 9.25 pt (MainWindow.Designer.cs, for example the Font of TileItem texts) and
        /// 9.75 pt for body text (the same file, most common). Larger sizes are left as they are.
        /// </summary>
        public const float MinimumFontSize = 9.25F;

        /// <summary>
        /// Extra height added to the font height for one list, tree or grid row. The Windows game-mods list has rows about 30 px
        /// apart (windows-readme-game-mods.png, the Game column rows at y 349, 379, 409) with a 9.25 pt font of about 18 px.
        /// </summary>
        public const int RowPadding = 12;

        /// <summary>
        /// Extra height added to the font height for a button. The old buttons have a MinimumSize of 0, 24 (for example
        /// BackupFilesManager.Designer.cs:64, :84, :99) and the Windows buttons in windows-readme-mods-details.png are about 24 px high.
        /// </summary>
        public const int ButtonPadding = 10;

        /// <summary>
        /// Row height of the old grids in pixels: GridViewGameModsPS3.RowHeight = 33 (MainWindow.Designer.cs:1382), the same
        /// value on the Downloads, Installed Files and Game Saves grids (3843, 4573, 7990). Lists, trees and grids are at least this tall.
        /// </summary>
        public const int GridRowHeight = 33;

        /// <summary>The WinForms defaults of the heights the skin may raise: TreeView.ItemHeight, DataGridView row and column header.
        /// A page that sets a different value keeps it.</summary>
        public const int DefaultTreeItemHeight = 16;
        public const int DefaultGridRowHeight = 22;
        public const int DefaultGridHeaderHeight = 23;

        /// <summary>
        /// Grid column header background: the window colour, so a header is not a band. Pixel evidence from the Windows captures
        /// (windows-readme-dashboard.png, windows-readme-game-mods.png, read with swarm-tree-notes/Balthus/png-sample.py): the header row
        /// (800,262) and every caption row ("Latest News", "Statistics", "Announcements", "Current Poll") are RGB 32,32,32, the same as
        /// the panels and the gaps. The designer's HeaderPanel 45,45,48 (MainWindow.Designer.cs:5523, file manager grid) appears in no
        /// Windows capture we have, so it is unverified and is not used. Decision and reasoning: README-Balthus-header-and-scrollbars.md.
        /// </summary>
        public static readonly Color HeaderBack = Color.FromArgb(32, 32, 32);

        /// <summary>Favourite-mod tile blue. MainWindow.Designer.cs:3158 (TileItemFavoriteMods AppearanceItem.Normal.BackColor 0,120,215).</summary>
        public static readonly Color TileBlue = Color.FromArgb(0, 120, 215);

        /// <summary>
        /// Scrollbar thumb. NOT in the old code (the old bars are DevExpress): chosen to match the thin grey thumb on the dark
        /// track in windows-readme-game-mods.png (right edge). Screenshot compare needed.
        /// </summary>
        public static readonly Color ScrollThumb = Color.FromArgb(110, 110, 110);

        private static readonly Dictionary<string, Font> ReadableFonts = new Dictionary<string, Font>(StringComparer.Ordinal);
        private static readonly Dictionary<int, ImageList> RowSpacers = new Dictionary<int, ImageList>();

        private sealed class Record
        {
            public Color OriginalBack;
            public Color OriginalFore;
            public bool HasFlatStyle;
            public FlatStyle OriginalFlatStyle;
            public Color AppliedBack;
            public Color AppliedFore;
            public bool Hooked;

            // Layout (font, border, row and button sizes). Each flag says the original value was captured and may be restored.
            public Font OriginalFont;
            public bool FontChanged;
            public bool HasBorder;
            public BorderStyle OriginalBorder;
            public bool HasItemHeight;
            public int OriginalItemHeight;
            public bool SetImageList;
            public bool HasMinimumSize;
            public Size OriginalMinimumSize;
            public bool HasRowHeight;
            public int OriginalRowHeight;
            public int OriginalHeaderHeight;
            public bool HasGridRules;
            public DataGridViewCellBorderStyle OriginalCellBorder;
            public Padding OriginalCellPadding;
            public Padding OriginalHeaderPadding;
            public bool HasRenderer;
            public ToolStripRenderer OriginalRenderer;
            public bool HasDrawMode;
            public TabDrawMode OriginalDrawMode;
            public bool ToolTipsDone;
        }

        /// <summary>
        /// Marks a control as carrying its own colours. It is skipped by <see cref="Apply" />, but its children are still themed.
        /// </summary>
        public static void MarkCustomColours(Control control)
        {
            if (control == null)
            {
                return;
            }

            CustomMarked.Remove(control);
            CustomMarked.Add(control, Marker);
        }

        /// <summary>
        /// Themes <paramref name="root" /> and every control under it, and hooks ControlAdded so controls added later are themed too.
        /// Does nothing when <see cref="Enabled" /> is false. Never throws.
        /// </summary>
        public static void Apply(Control root)
        {
            try
            {
                if (!Enabled || root == null || root.IsDisposed)
                {
                    return;
                }

                ApplyTree(root);
                OldDarkSkinControls.ApplyGlobalRenderer();
            }
            catch (Exception)
            {
                // Theming must never break a form. A failed control keeps its stock colours.
            }
        }

        /// <summary>
        /// Called once by the shell after its layout is built. Themes the shell and every other open form (the dialogs and
        /// tools) through the application idle loop, so no call site of the dialogs needs to change.
        /// </summary>
        public static void Attach(Form shell)
        {
            Apply(shell);

            if (!_idleHooked)
            {
                _idleHooked = true;
                Application.Idle += OnApplicationIdle;
            }
        }

        /// <summary>
        /// Restores the stock colours of every control this module has themed under <paramref name="root" />. Call it after setting
        /// <see cref="Enabled" /> to false. Toolstrip items and grid styles are reset to the default colour.
        /// </summary>
        public static void Revert(Control root)
        {
            try
            {
                if (root == null)
                {
                    return;
                }

                RevertTree(root);
                if (!Enabled)
                {
                    OldDarkSkinControls.RevertGlobalRenderer();
                }
            }
            catch (Exception)
            {
                // Same rule as Apply: never throw.
            }
        }

        private static void OnApplicationIdle(object sender, EventArgs e)
        {
            try
            {
                if (!Enabled)
                {
                    return;
                }

                foreach (Form form in Application.OpenForms)
                {
                    if (form.IsDisposed)
                    {
                        continue;
                    }

                    object seen;
                    if (!Rooted.TryGetValue(form, out seen))
                    {
                        Rooted.Add(form, Marker);
                        Apply(form);
                    }
                }
            }
            catch (Exception)
            {
                // The idle loop must never throw.
            }
        }

        // Themes one control and then its children. Everything that touches the control runs inside one try, so a failure
        // (a throwing getter, a disposed control) ends that control's work only: the siblings are visited by the caller's loop.
        private static void ApplyTree(Control control)
        {
            if (control == null)
            {
                return;
            }

            try
            {
                ApplyControl(control);
            }
            catch (Exception ex)
            {
                LogThemingFailure(control, ex);
            }

            Control[] children = SafeChildren(control);
            foreach (Control child in children)
            {
                ApplyTree(child);
            }
        }

        private static void ApplyControl(Control control)
        {
            if (control.IsDisposed)
            {
                return;
            }

            Record record;
            Themed.TryGetValue(control, out record);

            if (!IsCustomMarked(control) && !HasCustomColour(control, record))
            {
                try
                {
                    if (record == null)
                    {
                        record = NewRecord(control);
                        Themed.Add(control, record);
                    }

                    Paint(control);
                    ApplyLayout(control, record);

                    // Tooltips held in the fields of forms and of the app's own controls are themed once, so no page has to call
                    // ThemeToolTip. Stock controls are skipped (their fields are not the app's tooltips).
                    if (!record.ToolTipsDone && (control is Form || (control.GetType().Namespace ?? string.Empty).StartsWith("ArisenStudio", StringComparison.Ordinal)))
                    {
                        record.ToolTipsDone = true;
                        OldDarkSkinControls.ThemeToolTipsOn(control);
                    }
                    record.AppliedBack = control.BackColor;
                    record.AppliedFore = control.ForeColor;
                }
                catch (Exception ex)
                {
                    // A control the palette cannot take keeps its stock colours (the first failure is traced, see LogThemingFailure).
                    LogThemingFailure(control, ex);
                }
            }

            HookAdded(control);
        }

        // The children of a control, copied so that a child added during the walk is not visited twice. A control whose Controls
        // cannot be read contributes no children (logged once).
        private static Control[] SafeChildren(Control control)
        {
            try
            {
                Control[] children = new Control[control.Controls.Count];
                control.Controls.CopyTo(children, 0);
                return children;
            }
            catch (Exception ex)
            {
                LogThemingFailure(control, ex);
                return new Control[0];
            }
        }

        private static bool _themingFailureLogged;

        // Theming must never break a form: a failing control keeps its stock look. The first failure is written to the trace, once,
        // so a control that fails on every paint does not flood the log. Controls does not depend on Runtime, so Trace is used here.
        private static void LogThemingFailure(Control control, Exception ex)
        {
            if (_themingFailureLogged)
            {
                return;
            }

            _themingFailureLogged = true;
            try
            {
                string name = control == null ? "a control" : control.GetType().FullName;
                string reason = ex == null ? string.Empty : ex.GetType().Name;
                System.Diagnostics.Trace.WriteLine("OldDarkSkin: theming of " + name + " failed and was skipped (" + reason + "). Further failures are not logged.");
            }
            catch (Exception)
            {
                // Logging must never throw either.
            }
        }

        private static void HookAdded(Control control)
        {
            Record record;
            if (Themed.TryGetValue(control, out record) && record.Hooked)
            {
                return;
            }

            // Every container gets the handler once; the record flag keeps it from being added twice.
            control.ControlAdded -= OnControlAdded;
            control.ControlAdded += OnControlAdded;

            if (record != null)
            {
                record.Hooked = true;
            }
        }

        private static void OnControlAdded(object sender, ControlEventArgs e)
        {
            if (Enabled)
            {
                Apply(e.Control);
            }
        }

        private static bool IsCustomMarked(Control control)
        {
            object marker;
            return CustomMarked.TryGetValue(control, out marker);
        }

        private static bool HasCustomColour(Control control, Record record)
        {
            if (record == null)
            {
                return IsOwnCustomBack(control) || IsOwnCustomFore(control);
            }

            // Our own colours are not custom. Anything else that is not a stock colour is.
            return (control.BackColor != record.AppliedBack && IsOwnCustomBack(control))
                || (control.ForeColor != record.AppliedFore && IsOwnCustomFore(control));
        }

        // A control with no colour of its own reports its parent's colour (WinForms returns the parent's BackColor and ForeColor
        // when none is set). A colour equal to the parent's is therefore inherited, not a custom colour of this control.
        // Without this test an unpainted child of a dark form looked custom and was skipped (self-check run on the builder:
        // OldDarkSkin.Apply.ThemesSyntheticTree and IsIdempotent read the window colour on the panel and the button).
        private static bool IsOwnCustomBack(Control control)
        {
            return IsCustomColour(control.BackColor)
                && (control.Parent == null || control.BackColor != control.Parent.BackColor);
        }

        private static bool IsOwnCustomFore(Control control)
        {
            return IsCustomColour(control.ForeColor)
                && (control.Parent == null || control.ForeColor != control.Parent.ForeColor);
        }

        // A disabled editor's text is the skin's own disabled colour, so it is not a custom colour either.
        private static void OnEditorEnabledChanged(object sender, EventArgs e)
        {
            Control editor = sender as Control;
            if (editor != null && Enabled)
            {
                editor.ForeColor = OldDarkSkinControls.TextForeColour(editor.Enabled);
            }
        }

        private static bool IsCustomColour(Color colour)
        {
            return colour != Color.Empty
                && colour != Color.Transparent
                && colour != Disabled
                && colour != SystemColors.Control
                && colour != SystemColors.Window
                && colour != SystemColors.WindowText
                && colour != SystemColors.ControlText;
        }

        // A control that takes its colour from its parent (BackColor or ForeColor equal to the parent's) has no colour of its own.
        private static bool IsInheritedBack(Control control)
        {
            return control.Parent != null && control.BackColor == control.Parent.BackColor;
        }

        private static bool IsInheritedFore(Control control)
        {
            return control.Parent != null && control.ForeColor == control.Parent.ForeColor;
        }

        private static Record NewRecord(Control control)
        {
            // An inherited colour is stored as Color.Empty ("no colour of its own"), not as the value read now. The parent may
            // already be painted when this control is first seen (Apply paints the parent first), so the value read now would
            // be the dark colour, and Revert would restore the dark colour instead of the stock one. Revert then sets Empty and
            // the control takes its restored parent's colour again.
            Record record = new Record
            {
                OriginalBack = IsInheritedBack(control) ? Color.Empty : control.BackColor,
                OriginalFore = IsInheritedFore(control) ? Color.Empty : control.ForeColor
            };

            if (control is ButtonBase)
            {
                record.HasFlatStyle = true;
                record.OriginalFlatStyle = ((ButtonBase)control).FlatStyle;
            }
            else if (control is ComboBox)
            {
                record.HasFlatStyle = true;
                record.OriginalFlatStyle = ((ComboBox)control).FlatStyle;
            }

            CaptureLayout(control, record);
            return record;
        }

        // Records the layout values before this module changes them, so Revert can put them back.
        private static void CaptureLayout(Control control, Record record)
        {
            record.OriginalFont = control.Font;

            BorderStyle border;
            if (TryGetBorder(control, out border))
            {
                record.HasBorder = true;
                record.OriginalBorder = border;
            }

            TreeView tree = control as TreeView;
            if (tree != null)
            {
                record.HasItemHeight = true;
                record.OriginalItemHeight = tree.ItemHeight;
            }

            Button button = control as Button;
            if (button != null)
            {
                record.HasMinimumSize = true;
                record.OriginalMinimumSize = button.MinimumSize;
            }

            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                record.HasRowHeight = true;
                record.OriginalRowHeight = grid.RowTemplate.Height;
                record.OriginalHeaderHeight = grid.ColumnHeadersHeight;
                record.HasGridRules = true;
                record.OriginalCellBorder = grid.CellBorderStyle;
                record.OriginalCellPadding = grid.DefaultCellStyle.Padding;
                record.OriginalHeaderPadding = grid.ColumnHeadersDefaultCellStyle.Padding;
            }

            ToolStrip strip = control as ToolStrip;
            if (strip != null)
            {
                record.HasRenderer = true;
                record.OriginalRenderer = strip.Renderer;
            }

            TabControl tabs = control as TabControl;
            if (tabs != null)
            {
                record.HasDrawMode = true;
                record.OriginalDrawMode = tabs.DrawMode;
            }
        }

        // Text boxes, lists, trees and grids have a border style. Other controls do not.
        private static bool TryGetBorder(Control control, out BorderStyle border)
        {
            TextBoxBase text = control as TextBoxBase;
            if (text != null)
            {
                border = text.BorderStyle;
                return true;
            }

            ListView list = control as ListView;
            if (list != null)
            {
                border = list.BorderStyle;
                return true;
            }

            TreeView tree = control as TreeView;
            if (tree != null)
            {
                border = tree.BorderStyle;
                return true;
            }

            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                border = grid.BorderStyle;
                return true;
            }

            border = BorderStyle.None;
            return false;
        }

        private static void SetBorder(Control control, BorderStyle border)
        {
            TextBoxBase text = control as TextBoxBase;
            if (text != null)
            {
                text.BorderStyle = border;
                return;
            }

            ListView list = control as ListView;
            if (list != null)
            {
                list.BorderStyle = border;
                return;
            }

            TreeView tree = control as TreeView;
            if (tree != null)
            {
                tree.BorderStyle = border;
                return;
            }

            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                grid.BorderStyle = border;
            }
        }

        /// <summary>
        /// The layout of the Windows look: a readable font, a flat single border on inputs, lists, trees and grids, rows tall
        /// enough for the text, and buttons at least as tall as the font allows. Only raises sizes; never shrinks a control.
        /// </summary>
        private static void ApplyLayout(Control control, Record record)
        {
            Font readable = ReadableFont(control.Font);
            if (!ReferenceEquals(readable, control.Font))
            {
                control.Font = readable;
                record.FontChanged = true;
            }

            int rowHeight = Math.Max(control.Font.Height + RowPadding, GridRowHeight);

            BorderStyle border;
            if (TryGetBorder(control, out border))
            {
                SetBorder(control, BorderStyle.FixedSingle);
            }

            ListView list = control as ListView;
            if (list != null && list.SmallImageList == null)
            {
                // A list's Details rows are as tall as its small image list. A blank list of the right height sets the row height.
                list.SmallImageList = RowSpacer(rowHeight);
                record.SetImageList = true;
            }

            if (list != null || control is TreeView)
            {
                // Option 1 for the light native bars (NativeScrollBarSkin). Unverified on Mono; a no-op when no field is found.
                NativeScrollBarSkin.TryRecolour(control);
            }

            // A height the page set itself is left alone: the skin never overrides an explicit row or header height (settled row
            // metrics, board addendum). A tree whose ItemHeight is not set reports the WinForms default, which is 16 or lower on the
            // builders (Mono returned a value other than 16 for an unset tree, CI run 2), so "not set" means at most DefaultTreeItemHeight.
            // RowTemplate.Height 22 and ColumnHeadersHeight 23 stay exact-match, as they are read from real grid defaults.
            TreeView tree = control as TreeView;
            if (tree != null && ShouldRaiseTreeItemHeight(tree.ItemHeight, rowHeight, control.Font.Height))
            {
                tree.ItemHeight = rowHeight;
            }

            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                if (grid.RowTemplate.Height == DefaultGridRowHeight && grid.RowTemplate.Height < rowHeight)
                {
                    grid.RowTemplate.Height = rowHeight;
                }

                if (grid.ColumnHeadersHeight == DefaultGridHeaderHeight && grid.ColumnHeadersHeight < rowHeight)
                {
                    grid.ColumnHeadersHeight = rowHeight;
                }
            }

            Button button = control as Button;
            if (button != null)
            {
                int minimumHeight = control.Font.Height + ButtonPadding;
                if (button.MinimumSize.Height < minimumHeight)
                {
                    button.MinimumSize = new Size(button.MinimumSize.Width, minimumHeight);
                }
            }
        }

        /// <summary>
        /// Whether the skin raises a tree's ItemHeight to the row height: only when the page has not set a real height (any value
        /// at or below <see cref="DefaultTreeItemHeight"/>, which covers an unset tree on every builder) and the row height is larger.
        /// A page's own height (for example NavListPanel's font + 12) is never lowered or replaced. Pure.
        /// </summary>
        public static bool ShouldRaiseTreeItemHeight(int itemHeight, int rowHeight, int fontHeight)
        {
            // "Not set" = the WinForms default (16) or, on Mono, a height derived from the font (CI run 4: 18 for a 15 px font).
            // A page's own height (NavListPanel: font + 12) is above that and is kept.
            return itemHeight < rowHeight && (itemHeight <= DefaultTreeItemHeight || itemHeight <= fontHeight + 4);
        }

        // The font to use for a control: the same font when it is large enough, else a font of the same family and style at
        // MinimumFontSize. Fonts are cached per family and style; they are shared and not disposed.
        // The family is AppFonts.Resolve (Segoe UI becomes the Linux face at the same point size).
        private static Font ReadableFont(Font current)
        {
            if (current == null)
            {
                return null;
            }

            string family = AppFonts.Resolve(current.FontFamily.Name);
            bool sameFamily = string.Equals(family, current.FontFamily.Name, StringComparison.Ordinal);
            if (sameFamily && current.Size >= MinimumFontSize)
            {
                return current;
            }

            float size = Math.Max(current.Size, MinimumFontSize);
            string key = family + "|" + current.Style.ToString() + "|" + size.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Font font;
            if (!ReadableFonts.TryGetValue(key, out font))
            {
                try
                {
                    font = new Font(family, size, current.Style, GraphicsUnit.Point);
                }
                catch (ArgumentException)
                {
                    // The family cannot be created: keep the control's own font rather than fail the theme.
                    return current;
                }
                ReadableFonts.Add(key, font);
            }

            return font;
        }

        // The bold header font of a grid: the readable size of the control's font in bold (MainWindow.Designer.cs:5524, Segoe UI 9.25 Bold).
        private static Font BoldReadable(Font current)
        {
            if (current == null)
            {
                return null;
            }

            // A grid's bold header uses the family only when it has a bold face (Mono synthesises none); else the checked family.
            string requested = AppFonts.Resolve(current.FontFamily.Name);
            string family = AppFonts.ChooseBoldName(requested, AppFonts.Family, AppFonts.BoldFaceAvailable(requested));
            string key = family + "|bold|" + current.Size.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Font font;
            if (!ReadableFonts.TryGetValue(key, out font))
            {
                try
                {
                    // The measured bold path (AppFonts.Bold); a fake-bold result is the regular face for a grid header (no label to double-draw).
                    font = AppFonts.Bold(current);
                }
                catch (ArgumentException)
                {
                    return current;
                }
                ReadableFonts.Add(key, font);
            }

            return font;
        }

        // A blank image list whose image height sets the row height of a list's Details view. One per height, shared.
        private static ImageList RowSpacer(int height)
        {
            ImageList spacer;
            if (!RowSpacers.TryGetValue(height, out spacer))
            {
                spacer = new ImageList { ImageSize = new Size(1, height) };
                RowSpacers.Add(height, spacer);
            }

            return spacer;
        }

        private static void Paint(Control c)
        {
            ToolStrip strip = c as ToolStrip;
            if (strip != null)
            {
                PaintToolStrip(strip);
                return;
            }

            DataGridView grid = c as DataGridView;
            if (grid != null)
            {
                PaintGrid(grid);
                return;
            }

            ListView list = c as ListView;
            if (list != null)
            {
                Colours(list, Input, Text);
                return;
            }

            TreeView tree = c as TreeView;
            if (tree != null)
            {
                Colours(tree, Input, Text);
                return;
            }

            RichTextBox rich = c as RichTextBox;
            if (rich != null)
            {
                Colours(rich, DocumentBack, Text);
                return;
            }

            TextBoxBase text = c as TextBoxBase;
            if (text != null)
            {
                Colours(text, Input, OldDarkSkinControls.TextForeColour(text.Enabled));
                text.EnabledChanged -= OnEditorEnabledChanged;
                text.EnabledChanged += OnEditorEnabledChanged;
                return;
            }

            ComboBox combo = c as ComboBox;
            if (combo != null)
            {
                combo.FlatStyle = FlatStyle.Flat;
                Colours(combo, Input, OldDarkSkinControls.TextForeColour(combo.Enabled));
                combo.EnabledChanged -= OnEditorEnabledChanged;
                combo.EnabledChanged += OnEditorEnabledChanged;
                return;
            }

            NumericUpDown spin = c as NumericUpDown;
            if (spin != null)
            {
                Colours(spin, Input, Text);
                return;
            }

            CheckBox check = c as CheckBox;
            if (check != null)
            {
                Colours(check, Window, Text);
                return;
            }

            RadioButton radio = c as RadioButton;
            if (radio != null)
            {
                Colours(radio, Window, Text);
                return;
            }

            Button button = c as Button;
            if (button != null)
            {
                PaintButton(button);
                return;
            }

            LinkLabel link = c as LinkLabel;
            if (link != null)
            {
                Colours(link, Window, Text);
                link.LinkColor = Link;
                link.ActiveLinkColor = Hover;
                link.DisabledLinkColor = Disabled;
                link.VisitedLinkColor = Link;
                return;
            }

            Label label = c as Label;
            if (label != null)
            {
                label.BackColor = Color.Transparent;
                label.ForeColor = Text;
                return;
            }

            GroupBox group = c as GroupBox;
            if (group != null)
            {
                Colours(group, Panel, Text);
                return;
            }

            TabControl tabs = c as TabControl;
            if (tabs != null)
            {
                Colours(tabs, Window, Text);
                OldDarkSkinControls.ThemeTabControl(tabs);
                return;
            }

            Form form = c as Form;
            if (form != null)
            {
                Colours(form, Window, Text);
                ApplyAppIcon(form);
                return;
            }

            if (c is PictureBox || c is ProgressBar)
            {
                // Pictures keep their own pixels; progress bars keep the system look.
                return;
            }

            if (c is System.Windows.Forms.Panel)
            {
                Colours(c, Panel, Text);
                return;
            }

            Colours(c, Window, Text);
        }

        /// <summary>
        /// Gives a form the application icon (Forms/Pages/PageIcons.cs, AppIcons.Load: the shared icon, not to be disposed).
        /// Only a form that has no icon of its own is set, and nothing happens when the resource is missing. ShowIcon is left as the form has it.
        /// Borderless forms ignore the icon.
        /// </summary>
        private static void ApplyAppIcon(Form form)
        {
            if (form.Icon != null)
            {
                return;
            }

            Icon icon = ArisenStudio.Forms.Pages.AppIcons.Load();
            if (icon != null)
            {
                form.Icon = icon;
            }
        }

        private static void Colours(Control c, Color back, Color fore)
        {
            c.BackColor = back;
            c.ForeColor = fore;
        }

        private static void PaintButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            Colours(button, Panel, Text);
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = Hover;
            button.FlatAppearance.MouseDownBackColor = Selection;
        }

        private static void PaintToolStrip(ToolStrip strip)
        {
            // Menus and context menus get the dark renderer (hover, drop-down and border colours; OldDarkSkinControls.DarkMenuColors).
            if (Enabled)
            {
                strip.Renderer = OldDarkSkinControls.DarkRenderer();
            }

            strip.BackColor = Panel;
            strip.ForeColor = Text;

            foreach (ToolStripItem item in strip.Items)
            {
                item.ForeColor = Text;
                item.BackColor = Panel;

                ToolStripDropDownItem dropDownItem = item as ToolStripDropDownItem;
                if (dropDownItem != null)
                {
                    dropDownItem.DropDown.BackColor = Panel;
                    dropDownItem.DropDown.ForeColor = Text;
                }
            }
        }

        private static void PaintGrid(DataGridView grid)
        {
            grid.BackColor = Window;
            grid.ForeColor = Text;
            grid.BackgroundColor = Window;
            grid.GridColor = GridLine;
            grid.EnableHeadersVisualStyles = false;

            // The header colours and font are filled only where the page set nothing (or where they already are the skin's own),
            // so an explicit page header is kept (settled row metrics, board addendum).
            DataGridViewCellStyle header = grid.ColumnHeadersDefaultCellStyle;
            if (header.BackColor.IsEmpty || header.BackColor == HeaderBack)
            {
                header.BackColor = HeaderBack;
            }

            if (header.ForeColor.IsEmpty || header.ForeColor == Text)
            {
                header.ForeColor = Text;
            }

            if (header.Font == null)
            {
                header.Font = BoldReadable(grid.Font);
            }
            grid.RowHeadersDefaultCellStyle.BackColor = Panel;
            grid.RowHeadersDefaultCellStyle.ForeColor = Text;

            // The Windows grid paints every row the same colour (no stripes), with no lines and a 4 px text inset
            // (game-mods grid, MainWindow.Designer.cs:1353 Row BackColor 32, :1379-1381 no lines). DarkGridRules holds the rules.
            grid.DefaultCellStyle.BackColor = DarkGridRules.RowBack(false);
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = Selection;
            grid.DefaultCellStyle.SelectionForeColor = Text;

            grid.AlternatingRowsDefaultCellStyle.BackColor = DarkGridRules.RowBack(true);
            grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;

            grid.CellBorderStyle = DarkGridRules.CellBorder;
            // No light bevel or separator on the header row (CI run 23: the File Manager header had light column lines).
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            if (grid.DefaultCellStyle.Padding == Padding.Empty)
            {
                grid.DefaultCellStyle.Padding = DarkGridRules.CellPadding();
            }

            if (grid.ColumnHeadersDefaultCellStyle.Padding == Padding.Empty)
            {
                grid.ColumnHeadersDefaultCellStyle.Padding = DarkGridRules.CellPadding();
            }

            // Picture columns (the list pages' Icon column) keep their own cell and header styles on Mono and stayed white: give each
            // one the skin's row and header colours explicitly. Only the back and fore colours are set (the page's column width is kept).
            foreach (DataGridViewColumn column in grid.Columns)
            {
                DarkGridRules.StyleColumn(column, Text, Selection, HeaderBack);
            }

            // No focus rectangle on the cells (the Windows grid shows none in the selected row). The hook also styles picture
            // columns that are added later (a page binds its data after the skin has run).
            DarkGridRules.Hook(grid, Text, Selection, HeaderBack);
        }

        private static void RevertTree(Control control)
        {
            Record record;
            if (Themed.TryGetValue(control, out record))
            {
                try
                {
                    RevertControl(control, record);
                }
                catch (Exception ex)
                {
                    // One control that cannot be put back does not stop the others from being reverted.
                    LogThemingFailure(control, ex);
                }

                Themed.Remove(control);
            }

            Control[] children = SafeChildren(control);
            foreach (Control child in children)
            {
                // Each child is reverted on its own, so one failing control does not leave its siblings themed.
                try
                {
                    RevertTree(child);
                }
                catch (Exception ex)
                {
                    LogThemingFailure(child, ex);
                }
            }
        }

        private static void RevertControl(Control control, Record record)
        {
            control.BackColor = record.OriginalBack;
            control.ForeColor = record.OriginalFore;

            if (record.HasFlatStyle)
            {
                ButtonBase button = control as ButtonBase;
                if (button != null)
                {
                    button.FlatStyle = record.OriginalFlatStyle;
                }

                ComboBox combo = control as ComboBox;
                if (combo != null)
                {
                    combo.FlatStyle = record.OriginalFlatStyle;
                }
            }

            ToolStrip strip = control as ToolStrip;
            if (strip != null)
            {
                foreach (ToolStripItem item in strip.Items)
                {
                    item.ForeColor = Color.Empty;
                    item.BackColor = Color.Empty;
                }
            }

            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                grid.EnableHeadersVisualStyles = true;
                grid.BackColor = record.OriginalBack;
                grid.ForeColor = record.OriginalFore;
                grid.DefaultCellStyle.BackColor = Color.Empty;
                grid.DefaultCellStyle.ForeColor = Color.Empty;
                grid.DefaultCellStyle.SelectionBackColor = Color.Empty;
                grid.DefaultCellStyle.SelectionForeColor = Color.Empty;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Color.Empty;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Empty;
                grid.ColumnHeadersDefaultCellStyle.Font = null;
                grid.RowHeadersDefaultCellStyle.BackColor = Color.Empty;
                grid.RowHeadersDefaultCellStyle.ForeColor = Color.Empty;
                grid.AlternatingRowsDefaultCellStyle.BackColor = Color.Empty;
                grid.AlternatingRowsDefaultCellStyle.ForeColor = Color.Empty;

                if (record.HasGridRules)
                {
                    grid.CellBorderStyle = record.OriginalCellBorder;
                    grid.DefaultCellStyle.Padding = record.OriginalCellPadding;
                    grid.ColumnHeadersDefaultCellStyle.Padding = record.OriginalHeaderPadding;
                }

                DarkGridRules.Unhook(grid);
            }

            RestoreLayout(control, record);
        }

        // Puts back only the layout values this module changed (see ApplyLayout and CaptureLayout).
        private static void RestoreLayout(Control control, Record record)
        {
            if (record.FontChanged && record.OriginalFont != null)
            {
                control.Font = record.OriginalFont;
            }

            if (record.HasBorder)
            {
                SetBorder(control, record.OriginalBorder);
            }

            TreeView tree = control as TreeView;
            if (tree != null && record.HasItemHeight)
            {
                tree.ItemHeight = record.OriginalItemHeight;
            }

            ListView list = control as ListView;
            if (list != null && record.SetImageList)
            {
                list.SmallImageList = null;
            }

            Button button = control as Button;
            if (button != null && record.HasMinimumSize)
            {
                button.MinimumSize = record.OriginalMinimumSize;
            }

            DataGridView grid = control as DataGridView;
            if (grid != null && record.HasRowHeight)
            {
                grid.RowTemplate.Height = record.OriginalRowHeight;
                grid.ColumnHeadersHeight = record.OriginalHeaderHeight;
            }

            ToolStrip strip = control as ToolStrip;
            if (strip != null && record.HasRenderer && record.OriginalRenderer != null)
            {
                strip.Renderer = record.OriginalRenderer;
            }

            TabControl tabs = control as TabControl;
            if (tabs != null && record.HasDrawMode)
            {
                tabs.DrawMode = record.OriginalDrawMode;
            }

            if (record.ToolTipsDone)
            {
                record.ToolTipsDone = false;
                OldDarkSkinControls.RevertToolTipsOn(control);
            }
        }
    }
}
