using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ArisenStudio.Controls;
using ArisenStudio.Forms.Dialogs;
using ArisenStudio.Shell;

namespace ArisenStudio.Forms.Pages.Library
{
    /// <summary>
    /// The shared template of the nine library and catalog pages (slice S5; the old PageCustomMods, PageGameMods*, PageHomebrew*,
    /// PageTrainers, PageResources, PagePackages, PageGames, PageGameSaves, PageGameCheats). A command strip, a filter bar and a
    /// <see cref="ListGrid"/>. A page class only says which columns, filters and buttons it has (<see cref="CreateLayout"/> and
    /// the <see cref="LibraryPageConfig"/>); everything else is here.
    ///
    /// Use: set <see cref="DataSource"/> and, for pages that depend on it, <see cref="Platform"/>; subscribe to the events;
    /// register the page under its ShellPageKeys key. The page reloads every time it becomes visible (<see cref="OnPageShown"/>).
    /// The page never opens a dialog of another slice or starts a transfer itself; it raises events and the shell acts.
    /// The filter lists are built from the rows, so there is no separate database dependency.
    /// </summary>
    internal abstract class LibraryPageBase : UserControl, IShellPage
    {
        // The first item of every filter drop-down: "Select..." as in the Windows list (windows-readme-game-mods.png). Selection is by index, not by text.
        private const string AllText = "Select...";
        private const string MissingText = "Missing";
        private const string KeyColumn = "Key";

        private readonly LibraryPageConfig config;
        private ILibraryDataSource dataSource = new StubLibraryDataSource();
        private LibraryPlatform platform = LibraryPlatform.PS3;
        private bool useRelativeTimes = true;
        private bool useFormattedFileSizes = true;
        private Func<string, string> localizer;

        private readonly ActionStrip strip = new ActionStrip();
        // Toolbar box (VISUAL-ASSIGNMENTS L1, plan MODS-01/02): a rounded #252525 strip with no outline, behind the icons, on the
        // window colour. The old frame and ring lines are gone; the strip is inset by its corner radius so the rounding shows.
        private readonly Panel toolbarFrame = new Panel();
        private readonly Panel toolbarFill = new Panel();
        private static readonly Color ToolbarFillColour = Color.FromArgb(37, 37, 37);
        private const int ToolbarRadius = 6;
        // Column captions above the filter editors (VISUAL-ASSIGNMENTS L2): bold, in the label colour of the skin.
        private Font filterLabelFont;
        // A plain panel: the filter boxes are placed on their columns (PositionFilterRow); a flow panel would re-lay them out.
        private readonly Panel filterPanel = new Panel();
        private readonly ListGrid grid = new ListGrid();
        private readonly Label labelCount = new Label();

        private ToolStripButton buttonFavorites;
        private ToolStripButton buttonSort;
        private ToolStripButton buttonAddFavorite;
        private ToolStripButton buttonDownload;
        private ToolStripButton buttonAdd;
        private ToolStripButton buttonEdit;
        private ToolStripButton buttonDelete;
        private ToolStripButton buttonDetails;
        private ToolStripButton buttonInstall;
        private ToolStripButton buttonUninstall;

        // Built from the layout on the first reload and again when the platform changes.
        private LibraryLayout layout;
        private bool layoutDirty = true;
        private readonly List<FilterBox> filterBoxes = new List<FilterBox>();

        // Each filter editor with the field it filters and its own width (0 = the editor keeps this width; the column's width is used otherwise).
        private readonly List<FilterSlot> filterSlots = new List<FilterSlot>();

        private sealed class FilterSlot
        {
            public Control Editor { get; set; }
            public Label Label { get; set; }
            public LibraryField? Field { get; set; }
            public int Width { get; set; }
        }
        private TextBox textFilter;
        private Label labelTextFilter;
        private Button buttonDateMode;
        private DarkDatePicker pickerDate;
        private Label labelDate;
        private CompareMode dateMode = CompareMode.Equal;
        private Button buttonSizeMode;
        private NumericUpDown spinSize;
        private Label labelSize;
        private CompareMode sizeMode = CompareMode.Equal;
        private EventHandler<ItemEventArgs<LibraryRowInfo>> rowClicked;

        private List<LibraryRowInfo> allRows = new List<LibraryRowInfo>();
        private readonly List<LibraryRowInfo> shownRows = new List<LibraryRowInfo>();
        private LibraryField sortField = LibraryField.Name;
        private System.Windows.Forms.SortOrder sortOrder = System.Windows.Forms.SortOrder.Ascending;
        private bool showFavorites;
        private bool suppressFilter;

        // The category the shell asked for with ShowCategory (a favourite game tile, ledger MW1-097). Applied on the next reload, then cleared.
        private string pendingCategoryTitle;

        private sealed class FilterBox
        {
            public LibraryFilterDef Def;
            public ComboBox Combo;
            public Label Caption;
        }

        /// <summary>Show the details of the row: its details dialog (double-click or the details button; ledger MW2-083, MW2-088, MW3-009, MW3-098, MW3-112).</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> DetailsRequested;

        /// <summary>
        /// The row was single-clicked: the shell shows its details (the old Resources GridView RowClick, ledger MW2-130). The grid raises
        /// the click only while this event has a subscriber, so a page nobody subscribes on behaves as before. A double-click still
        /// raises <see cref="DetailsRequested"/>; subscribing here as well makes a double-click ask for details more than once, as the old page did.
        /// </summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> RowClicked
        {
            add
            {
                rowClicked += value;
                grid.RaiseRowClicked = rowClicked != null;
            }
            remove
            {
                rowClicked -= value;
                grid.RaiseRowClicked = rowClicked != null;
            }
        }

        /// <summary>Download the row's last download file through the transfer dialog (ledger MW2-087, MW3-013, MW3-059, MW3-074). Not raised by the pages that have no Download button.</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> DownloadRequested;

        /// <summary>Custom Mods "Add": open the New Custom Mod dialog with an empty item (ledger MW2-067).</summary>
        public event EventHandler AddCustomModRequested;

        /// <summary>Custom Mods "Edit": open the dialog on the row's custom mod; the shell then calls <see cref="Reload"/> (ledger MW2-068).</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> EditCustomModRequested;

        /// <summary>Custom Mods "Install" through the transfer dialog (ledger MW2-071).</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> InstallRequested;

        /// <summary>Custom Mods "Uninstall" through the transfer dialog (ledger MW2-072).</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> UninstallRequested;

        /// <summary>A custom mod was deleted. The page has already told the data source; the shell may save settings (ledger MW2-069).</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> CustomModDeleted;

        /// <summary>A row was added to the favourites. The page has already told the data source; the shell may save settings and refresh the dashboard.</summary>
        public event EventHandler<ItemEventArgs<LibraryRowInfo>> FavoriteAdded;

        /// <summary>A message for the shell's status strip.</summary>
        public event EventHandler<PageStatusEventArgs> StatusMessage;

        protected LibraryPageBase(LibraryPageConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException("config");
            }
            this.config = config;

            SuspendLayout();
            Font = SystemFonts.MessageBoxFont;

            // Same order as the old tiles: favourites, sort, add favourite, download, details; the custom mod page has its own set.
            if (config.CustomModCommands)
            {
                buttonSort = AddToolbarButton("library-sort", "Sort", PageIcons.Sort, ButtonSort_Click);
                buttonAdd = AddToolbarButton("library-add", "Add", PageIcons.Add, ButtonAdd_Click);
                buttonEdit = AddToolbarButton("library-edit", "Edit", PageIcons.Edit, ButtonEdit_Click);
                buttonDelete = AddToolbarButton("library-delete", "Delete", PageIcons.Delete, ButtonDelete_Click);
                buttonDetails = AddToolbarButton("library-details", config.DetailsFallback, PageIcons.Details, ButtonDetails_Click);
                buttonInstall = AddToolbarButton("library-install", "Install", PageIcons.Install, ButtonInstall_Click);
                buttonUninstall = AddToolbarButton("library-uninstall", "Uninstall", PageIcons.Uninstall, ButtonUninstall_Click);
            }
            else
            {
                if (config.FavoritesToggle)
                {
                    buttonFavorites = AddToolbarButton("library-favorites", "Show Favorites", PageIcons.Favorites, ButtonFavorites_Click);
                    buttonFavorites.CheckOnClick = true;
                }
                if (config.SortButton)
                {
                    buttonSort = AddToolbarButton("library-sort", "Sort", PageIcons.Sort, ButtonSort_Click);
                }
                if (config.InstallButton)
                {
                    buttonInstall = AddToolbarButton("library-install", "Install", PageIcons.Install, ButtonInstall_Click);
                }
                if (config.AddFavoriteButton)
                {
                    buttonAddFavorite = AddToolbarButton("library-add-favorite", "Add to Favorites", PageIcons.AddFavorite, ButtonAddFavorite_Click);
                }
                if (config.DownloadButton)
                {
                    buttonDownload = AddToolbarButton("library-download", "Download", PageIcons.Download, ButtonDownload_Click);
                }
                buttonDetails = AddToolbarButton("library-details", config.DetailsFallback, PageIcons.Details, ButtonDetails_Click);
            }

            // Icons: the old toolbar icons are 26 px (MainWindow.Designer.cs:1863), the same size as the Windows game-mods toolbar
            // (windows-readme-game-mods.png, CI run 7 showed them small at 24). 26 px, with the spacing set per button below.
            strip.ImageScalingSize = new Size(26, 26);
            filterPanel.Dock = DockStyle.Top;
            // Filter row: the filter boxes are 30 px tall in the screenshot (293-322 px), about 32 px at native size (round 13).
            // Caption row (18 px) above the editor row: the filter strip is 52 px, and the rows start under it (L2).
            filterPanel.Height = 52;
            filterPanel.BackColor = OldDarkSkin.Panel; // Windows filter strip measures 44,44,44 (windows-readme-game-mods.png)

            labelCount.Dock = DockStyle.Bottom;
            labelCount.AutoSize = false;
            labelCount.Height = 20;
            labelCount.TextAlign = ContentAlignment.MiddleLeft;

            grid.Dock = DockStyle.Fill;
            grid.SelectionChanged += Grid_SelectionChanged;
            grid.RowActivated += Grid_RowActivated;
            grid.RowClicked += Grid_RowClicked;
            grid.ColumnGeometryChanged += Grid_ColumnGeometryChanged;

            // Fill first, edge-docked controls after it (the last control added is laid out first).
            // The "shown / total" count is not in the Windows list pages (CI run 7 showed "0 / 0" under the grid); the label is
            // kept only for its text and is not added to the page. Same rule as Downloads and Installed Files.
            // L2: the Windows list pages show no column header row (ShowColumnHeaders false, old Designer.cs:1377); the bold
            // names above the filters are the filter captions. The header colour (R-4) is then not visible on these pages.
            grid.ShowColumnHeaders = false;
            Controls.Add(grid);
            Controls.Add(filterPanel);
            // L1: rounded #252525 strip, no outline. The window colour behind the corners, the strip inset by the radius.
            strip.Dock = DockStyle.Fill;
            strip.BackColor = ToolbarFillColour;
            // L1 (CI run 18): the stock renderer draws a light 1 px edge on the strip's right and bottom. This page's strip uses the
            // renderer without the border; ActionStrip itself is not changed (Rivera's file).
            // Custom render mode: the strip paints only through this renderer, so no system edge is drawn. CI run 19 still showed a light
            // 1 px line on the strip's right and bottom edges (x 1551, y 238) with the default professional renderer.
            // Assigning Renderer switches RenderMode to Custom by itself; setting RenderMode = Custom first throws NotSupportedException
            // on Mono ("Must set Renderer property before setting RenderMode to Custom": CI run 21, ten ShellForm.ShowPage checks failed).
            strip.Renderer = new NoOutlineToolStripRenderer();
            toolbarFill.Dock = DockStyle.Fill;
            toolbarFill.BackColor = OldDarkSkin.Window;
            toolbarFill.Padding = new Padding(ToolbarRadius);
            toolbarFill.Paint += PaintRoundedToolbar;
            toolbarFill.Controls.Add(strip);
            toolbarFrame.Dock = DockStyle.Top;
            toolbarFrame.Height = 77;
            toolbarFrame.BackColor = OldDarkSkin.Window;
            toolbarFrame.Controls.Add(toolbarFill);
            Controls.Add(toolbarFrame);

            ApplyButtonTexts();
            UpdateButtons();
            ResumeLayout(true);
        }

        /// <summary>The columns and filters of this page on the given platform. Called on each reload after the platform changed; must return a new layout.</summary>
        protected abstract LibraryLayout CreateLayout(LibraryPlatform platform);

        protected LibraryKind Kind
        {
            get { return config.Kind; }
        }

        /// <summary>English page title (the navigation item text).</summary>
        public string Title
        {
            get { return config.Title; }
        }

        /// <summary>Where the rows come from. Null installs the empty <see cref="StubLibraryDataSource"/>. Takes effect on the next reload.</summary>
        public ILibraryDataSource DataSource
        {
            get { return dataSource; }
            set { dataSource = value ?? new StubLibraryDataSource(); }
        }

        /// <summary>
        /// The platform of the connected console profile. Game Mods and Homebrew show different columns and filters per platform.
        /// Takes effect on the next reload (page show, or call <see cref="Reload"/>).
        /// </summary>
        public LibraryPlatform Platform
        {
            get { return platform; }
            set
            {
                if (platform != value)
                {
                    platform = value;
                    layoutDirty = true;
                }
            }
        }

        /// <summary>Settings.UseRelativeTimes. Takes effect on the next reload.</summary>
        public bool UseRelativeTimes
        {
            get { return useRelativeTimes; }
            set { useRelativeTimes = value; }
        }

        /// <summary>Settings.UseFormattedFileSizes. Takes effect on the next reload.</summary>
        public bool UseFormattedFileSizes
        {
            get { return useFormattedFileSizes; }
            set { useFormattedFileSizes = value; }
        }

        /// <summary>Optional text lookup. A null or empty answer falls back to English. Call <see cref="ApplyLanguage"/> after changing it.</summary>
        public Func<string, string> Localizer
        {
            get { return localizer; }
            set { localizer = value; }
        }

        /// <summary>Applies the localizer to the buttons and, by reloading, to the filter captions and the column headers.</summary>
        public void ApplyLanguage()
        {
            ApplyButtonTexts();
            if (layout != null)
            {
                layoutDirty = true;
                Reload();
            }
        }

        public void OnPageShown()
        {
            Reload();
        }

        /// <summary>
        /// Reads the rows again and rebuilds the filter lists and the grid. The page keeps the filter choices that still exist.
        /// Call it after the connection, the platform or the data changed. UI thread only.
        /// </summary>
        public void Reload()
        {
            List<LibraryRowInfo> rows = new List<LibraryRowInfo>();
            try
            {
                // A null answer or a null entry gives no row (LibraryRowsRule.Usable, pure and checked).
                rows = LibraryRowsRule.Usable(dataSource.GetItems(config.Kind, platform));
            }
            catch (Exception ex)
            {
                RaiseStatus("Could not load the " + config.Title + " list: " + ex.Message, true);
            }
            allRows = rows;

            if (layout == null || layoutDirty)
            {
                RebuildLayout();
            }
            FillFilterLists();
            string wanted = pendingCategoryTitle;
            pendingCategoryTitle = null;
            if (wanted != null)
            {
                ApplyCategory(wanted, true);
            }
            ApplyFilters();
        }

        /// <summary>
        /// Shows only the rows of one category: the Game filter on Game Mods, the Category filter on Homebrew (the favourite game
        /// tile, ledger MW1-097). The shell calls it after the shell's ShowPage, which reloads the page, so the filter list is
        /// current and the choice is applied now. If the page has not been laid out yet, the choice waits for the next reload.
        /// When no list item matches, the filter stays on (All) and the status strip says so. UI thread only.
        /// </summary>
        /// <param name="categoryTitle">The category title, as shown in the Game or Category column.</param>
        /// <returns>True when a list item matched and was selected now; false when it waits or nothing matched.</returns>
        public bool ShowCategory(string categoryTitle)
        {
            string title = FavoriteTileRouting.NormalizeTitle(categoryTitle);
            if (layout == null || layoutDirty)
            {
                pendingCategoryTitle = title;
                return false;
            }

            pendingCategoryTitle = null;
            bool applied = ApplyCategory(title, true);
            ApplyFilters();
            return applied;
        }

        // Selects the Category filter item that matches the title, or (All) when none does. Returns true when an item matched.
        // The selection is made with the filter suspended, so the caller runs ApplyFilters once.
        private bool ApplyCategory(string title, bool report)
        {
            FilterBox box = filterBoxes.Find(candidate => candidate.Def.Field == LibraryField.Category);
            if (box == null)
            {
                if (report && title != null)
                {
                    RaiseStatus("This page has no category filter; showing all " + config.Title + ".", false);
                }
                return false;
            }

            List<string> values = new List<string>();
            for (int i = 1; i < box.Combo.Items.Count; i++)
            {
                values.Add(LibraryFilterChoice.ValueOf(box.Combo.Items[i]));
            }
            string match = FavoriteTileRouting.FindFilterValue(values, title);

            suppressFilter = true;
            try
            {
                int index = match == null ? -1 : box.Combo.Items.IndexOf(match);
                box.Combo.SelectedIndex = index < 0 ? 0 : index;
            }
            finally
            {
                suppressFilter = false;
            }

            if (match == null && report && title != null)
            {
                RaiseStatus("No " + config.Title + " listed for " + title + ". Showing all.", false);
            }
            return match != null;
        }

        /// <summary>
        /// Shows a new status in one row, for example Downloading..., Installing..., then Installed (ledger MW3-124 to MW3-131,
        /// the old UpdateModsRowStatus*). Safe to call from any thread. Does nothing when the page has no Status column or the row is not listed.
        /// A row that no longer matches the Status filter stays until the next reload.
        /// </summary>
        /// <summary>
        /// Sets the status of the row whose Tag is this item (GRANT 20 addition, for transfers started outside the page, ledger MW3-136).
        /// Nothing happens when no row carries the item. UI thread only.
        /// </summary>
        public void SetRowStatusByTag(object item, string status)
        {
            if (item == null)
            {
                return;
            }
            foreach (LibraryRowInfo row in allRows)
            {
                if (ReferenceEquals(row.Tag, item))
                {
                    SetRowStatus(row.Key, status);
                    return;
                }
            }
        }

        public void SetRowStatus(string key, string status)
        {
            if (key == null)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, string>(SetRowStatus), key, status);
                return;
            }
            foreach (LibraryRowInfo row in allRows)
            {
                if (row.Key == key)
                {
                    row.Status = status;
                }
            }
            string column = StatusColumnName();
            DataTable table = grid.DataSource;
            if (column == null || table == null || !table.Columns.Contains(column))
            {
                return;
            }
            foreach (DataRow dataRow in table.Rows)
            {
                if (string.Equals(dataRow[KeyColumn] as string, key, StringComparison.Ordinal))
                {
                    dataRow[column] = LibraryStatusText.Display(status ?? string.Empty, T);
                }
            }
        }

        // ---- layout ----

        // A toolbar button as in the Windows list pages (windows-readme-game-mods.png): the old tile icon only (PageIcons, shared and
        // not disposed here). The caption stays as the tooltip and the accessible name (decision 7 reversed on the owner's visual
        // target, goal 2026-11-28). Without the embedded icon the button shows its text.
        // Top of the editor row under the caption row (the caption row is 18 px at the top of the filter strip).
        private const int FilterEditorTop = 20;

        // The toolbar renderer (custom mode): fills the strip with the box colour and draws no edge.
        private sealed class NoOutlineToolStripRenderer : ToolStripProfessionalRenderer
        {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (SolidBrush brush = new SolidBrush(ToolbarFillColour))
                {
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
                }
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
            }
        }

        // L1: paints the rounded toolbar strip, a filled rounded rectangle in ToolbarFillColour on the window colour. No outline.
        private static void PaintRoundedToolbar(object sender, PaintEventArgs e)
        {
            Panel panel = (Panel)sender;
            Rectangle bounds = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
            using (GraphicsPath path = RoundedRectangle(bounds, ToolbarRadius))
            using (SolidBrush brush = new SolidBrush(ToolbarFillColour))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(brush, path);
            }
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private ToolStripButton AddToolbarButton(string id, string text, string iconFile, EventHandler onClick)
        {
            ToolStripButton button = strip.AddAction(id, text, PageIcons.Get(iconFile), onClick, ActionAlign.Left);
            button.ToolTipText = text;
            button.AccessibleName = text;
            if (button.Image != null)
            {
                button.DisplayStyle = ToolStripItemDisplayStyle.Image;
            }
            // L1: 14 to 16 px between the icons (plan): 8 px each side of a 26 px icon, a 16 px gap.
            button.Padding = new Padding(8, 4, 8, 4);
            return button;
        }

        private string T(string key, string fallback)
        {
            return PageUi.Text(localizer, key, fallback);
        }

        private string CaptionOf(LibraryColumnDef column)
        {
            return T(column.CaptionKey, column.CaptionFallback);
        }

        private string StatusColumnName()
        {
            if (layout == null)
            {
                return null;
            }
            foreach (LibraryColumnDef column in layout.Columns)
            {
                if (column.Field == LibraryField.Status)
                {
                    return CaptionOf(column);
                }
            }
            return null;
        }

        private void RebuildLayout()
        {
            layout = CreateLayout(platform);
            layoutDirty = false;
            sortField = layout.DefaultSort;
            sortOrder = System.Windows.Forms.SortOrder.Ascending;

            suppressFilter = true;
            try
            {
                SuspendLayout();
                filterPanel.SuspendLayout();
                foreach (Control old in filterPanel.Controls.Cast<Control>().ToList())
                {
                    filterPanel.Controls.Remove(old);
                    old.Dispose();
                }
                filterBoxes.Clear();
                filterSlots.Clear();
                textFilter = null;
                labelTextFilter = null;
                buttonDateMode = null;
                pickerDate = null;
                labelDate = null;
                buttonSizeMode = null;
                spinSize = null;
                labelSize = null;

                // The old filter bar order: the drop-downs first, the name box among them. Here the name box comes after the first drop-down.
                bool textAdded = layout.TextFilterField == null;
                for (int i = 0; i < layout.Filters.Count; i++)
                {
                    LibraryFilterDef def = layout.Filters[i];
                    FilterBox box = new FilterBox();
                    box.Def = def;
                    // L3: the dark owner-drawn combo (Controls/DarkComboBox.cs), one for one with the stock ComboBox it replaces.
                    box.Combo = new DarkComboBox();
                    box.Combo.DropDownStyle = ComboBoxStyle.DropDownList;
                    box.Combo.SelectedIndexChanged += Filter_Changed;
                    // Bold filter caption (windows-readme-game-mods.png: Game, Name, FW Type ... are bold). BoldLabel draws the heavier copy.
                    box.Caption = new ArisenStudio.Controls.BoldLabel();
                    box.Caption.Text = T(def.CaptionKey, def.CaptionFallback);
                    filterBoxes.Add(box);
                    AddFilterCell(box.Caption, box.Combo, def.Width, def.Field);
                    if (!textAdded)
                    {
                        AddTextFilter();
                        textAdded = true;
                    }
                }
                if (!textAdded)
                {
                    AddTextFilter();
                }

                if (layout.DateFilter)
                {
                    labelDate = new ArisenStudio.Controls.BoldLabel();
                    labelDate.Text = T("MODIFIED_DATE", "Modified Date");
                    buttonDateMode = new Button();
                    buttonDateMode.Width = 36;
                    buttonDateMode.Text = PageUi.ModeText(dateMode);
                    buttonDateMode.Click += ButtonDateMode_Click;
                    pickerDate = new DarkDatePicker();
                    pickerDate.ShowCheckBox = true;
                    pickerDate.Checked = false;
                    pickerDate.Width = 120;
                    pickerDate.ValueChanged += Filter_Changed;
                    FlowLayoutPanel dateBox = new FlowLayoutPanel();
                    dateBox.AutoSize = true;
                    dateBox.WrapContents = false;
                    dateBox.Controls.Add(buttonDateMode);
                    dateBox.Controls.Add(pickerDate);
                    AddFilterCell(labelDate, dateBox, 0, LibraryField.Modified);
                }

                // The old file size filter (ledger MW2-141, MW3-001, MWD-377): an operator picture and a whole-number spin box, "#### B".
                // Inert, as in the old page: nothing below is read by Matches, and the number box has no change handler
                // (the old ImagePackagesFilterFileSizeType_Click only cycled the operator and did not search).
                if (layout.SizeFilter)
                {
                    labelSize = new ArisenStudio.Controls.BoldLabel();
                    labelSize.Text = T("FILE_SIZE", "File Size");
                    buttonSizeMode = new Button();
                    buttonSizeMode.Width = 36;
                    buttonSizeMode.Text = PageUi.ModeText(sizeMode);
                    buttonSizeMode.Click += ButtonSizeMode_Click;
                    spinSize = new NumericUpDown();
                    spinSize.Minimum = 0;
                    spinSize.Maximum = int.MaxValue;
                    spinSize.DecimalPlaces = 0;
                    spinSize.Value = 0;
                    spinSize.Width = 100;
                    Label labelBytes = new Label();
                    labelBytes.Text = "B";
                    labelBytes.AutoSize = true;
                    labelBytes.Margin = new Padding(0, 6, 0, 0);
                    FlowLayoutPanel sizeBox = new FlowLayoutPanel();
                    sizeBox.AutoSize = true;
                    sizeBox.WrapContents = false;
                    sizeBox.Controls.Add(buttonSizeMode);
                    sizeBox.Controls.Add(spinSize);
                    sizeBox.Controls.Add(labelBytes);
                    AddFilterCell(labelSize, sizeBox, 0, LibraryField.Size);
                }
                filterPanel.ResumeLayout(true);
                ResumeLayout(true);
            }
            finally
            {
                suppressFilter = false;
            }
        }

        private void AddTextFilter()
        {
            labelTextFilter = new ArisenStudio.Controls.BoldLabel();
            labelTextFilter.Text = T(layout.TextFilterKey, layout.TextFilterFallback);
            textFilter = new TextBox();
            textFilter.TextChanged += Filter_Changed;
            AddFilterCell(labelTextFilter, textFilter, 150, layout.TextFilterField);
        }

        // The editor goes straight into the filter row. The caption is not shown: the column header of the same field is the
        // caption (Windows list look); the caption is kept as the editor's accessible name. Width 0 keeps the editor's own width
        // (date and size boxes); otherwise the editor takes its column's width when PositionFilterRow places it.
        private void AddFilterCell(Label label, Control editor, int width, LibraryField? field)
        {
            if (label != null && !string.IsNullOrEmpty(label.Text))
            {
                editor.AccessibleName = label.Text;
            }
            if (width > 0)
            {
                editor.Width = width;
            }
            FilterSlot slot = new FilterSlot();
            slot.Editor = editor;
            slot.Field = field;
            slot.Width = width;
            if (label != null)
            {
                // The caption sits above its editor, bold, as the Windows filter labels (LabelGameModsPS3Filter*, Designer.cs:1576-1791).
                label.AutoSize = false;
                label.UseMnemonic = false;
                label.Font = filterLabelFont ?? (filterLabelFont = AppFonts.Bold(Font));
                label.ForeColor = OldDarkSkin.Text;
                label.BackColor = OldDarkSkin.Panel;
                label.Height = 18;
                filterPanel.Controls.Add(label);
                slot.Label = label;
            }
            filterSlots.Add(slot);
            filterPanel.Controls.Add(editor);
        }

        /// <summary>
        /// Places each filter editor above its column (the column of the same field). Editors whose field has no visible column
        /// are placed from the right edge of the row in their order, at their own width. Called after each rebind and when the
        /// grid's columns move, resize or scroll.
        /// </summary>
        private void PositionFilterRow()
        {
            if (layout == null || filterSlots.Count == 0)
            {
                return;
            }

            List<FilterSlot> unplaced = new List<FilterSlot>();
            foreach (FilterSlot slot in filterSlots)
            {
                string column = ColumnNameFor(slot.Field);
                Rectangle rect = column == null ? Rectangle.Empty : grid.GetColumnRectangle(column);
                if (rect.IsEmpty)
                {
                    unplaced.Add(slot);
                    continue;
                }
                slot.Editor.Top = FilterEditorTop;
                slot.Editor.Left = rect.Left + 3;
                if (slot.Width > 0)
                {
                    slot.Editor.Width = Math.Max(40, rect.Width - 6);
                }
                if (slot.Label != null)
                {
                    slot.Label.Top = 2;
                    slot.Label.Left = rect.Left + 3;
                    slot.Label.Width = Math.Max(40, rect.Width - 6);
                }
            }

            int right = filterPanel.ClientSize.Width - 4;
            for (int i = unplaced.Count - 1; i >= 0; i--)
            {
                Control editor = unplaced[i].Editor;
                editor.Top = FilterEditorTop;
                editor.Left = Math.Max(0, right - editor.Width);
                if (unplaced[i].Label != null)
                {
                    unplaced[i].Label.Top = 2;
                    unplaced[i].Label.Left = editor.Left;
                    unplaced[i].Label.Width = editor.Width;
                }
                right = editor.Left - 4;
            }
        }

        // The grid column that shows a field (its caption is the column name), or null when the layout shows no such column.
        private string ColumnNameFor(LibraryField? field)
        {
            if (layout == null || field == null)
            {
                return null;
            }
            foreach (LibraryColumnDef column in layout.Columns)
            {
                if (column.Field == field.Value)
                {
                    return CaptionOf(column);
                }
            }
            return null;
        }

        private void Grid_ColumnGeometryChanged(object sender, EventArgs e)
        {
            PositionFilterRow();
        }

        private void ApplyButtonTexts()
        {
            SetText(buttonFavorites, "SHOW_FAVORITES", "Show Favorites");
            SetText(buttonSort, "SORT", "Sort");
            SetText(buttonInstall, "INSTALL", "Install");
            SetText(buttonAddFavorite, "ADD_TO_FAVORITES", "Add to Favorites");
            SetText(buttonDownload, "DOWNLOAD", "Download");
            SetText(buttonAdd, "ADD", "Add");
            SetText(buttonEdit, "EDIT", "Edit");
            SetText(buttonDelete, "DELETE", "Delete");
            SetText(buttonDetails, config.DetailsKey, config.DetailsFallback);
            SetText(buttonUninstall, "UNINSTALL", "Uninstall");
        }

        private void SetText(ToolStripButton button, string key, string fallback)
        {
            if (button != null)
            {
                button.Text = T(key, fallback);
                button.ToolTipText = button.Text;
            }
        }

        // ---- filters ----

        private void FillFilterLists()
        {
            suppressFilter = true;
            try
            {
                foreach (FilterBox box in filterBoxes)
                {
                    List<string> values;
                    if (box.Def.FixedValues != null)
                    {
                        values = new List<string>(box.Def.FixedValues);
                    }
                    else
                    {
                        values = Distinct(box.Def.Field);
                    }
                    string firstItem = AllText;
                    if (box.Def.Field == LibraryField.Category && layout.UsesAllCategoriesItem)
                    {
                        firstItem = "<" + T("ALL_CATEGORIES", "All Categories") + ">";
                    }
                    FillCombo(box.Combo, values, box.Def.Field == LibraryField.Status ? (Func<string, string>)StatusDisplay : null, firstItem);
                }
            }
            finally
            {
                suppressFilter = false;
            }
        }

        private List<string> Distinct(LibraryField field)
        {
            List<string> values = new List<string>();
            foreach (LibraryRowInfo row in allRows)
            {
                foreach (string token in LibraryFields.Tokens(row, field, layout.SplitRegionAndVersion))
                {
                    if (!values.Contains(token))
                    {
                        values.Add(token);
                    }
                }
            }
            values.Sort(StringComparer.CurrentCultureIgnoreCase);
            return values;
        }

        // Rebuilds the list and keeps the user's choice when it is still there (the old code appended duplicates, ledger MW3-108).
        // display: null shows the value itself; otherwise the item shows display(value) and still matches value.
        private static void FillCombo(ComboBox combo, List<string> values, Func<string, string> display, string firstItem)
        {
            string previous = combo.SelectedIndex > 0 ? LibraryFilterChoice.ValueOf(combo.SelectedItem) : null;
            combo.BeginUpdate();
            combo.Items.Clear();
            combo.Items.Add(firstItem);
            foreach (string value in values)
            {
                combo.Items.Add(display == null ? (object)value : new LibraryFilterChoice(value, display(value)));
            }
            int index = -1;
            if (previous != null)
            {
                for (int i = 1; i < combo.Items.Count; i++)
                {
                    if (LibraryFilterChoice.ValueOf(combo.Items[i]) == previous)
                    {
                        index = i;
                        break;
                    }
                }
            }
            combo.SelectedIndex = index < 0 ? 0 : index;
            combo.EndUpdate();
        }

        private string StatusDisplay(string status)
        {
            return LibraryStatusText.Display(status, T);
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (!suppressFilter)
            {
                ApplyFilters();
            }
        }

        private void ButtonDateMode_Click(object sender, EventArgs e)
        {
            dateMode = PageUi.NextMode(dateMode);
            if (buttonDateMode != null)
            {
                buttonDateMode.Text = PageUi.ModeText(dateMode);
            }
            if (pickerDate != null && pickerDate.Checked)
            {
                ApplyFilters();
            }
        }

        // Cycles equal, at least, at most and shows it. Does not filter and does not reload, as the old picture click did not search.
        private void ButtonSizeMode_Click(object sender, EventArgs e)
        {
            sizeMode = PageUi.NextMode(sizeMode);
            if (buttonSizeMode != null)
            {
                buttonSizeMode.Text = PageUi.ModeText(sizeMode);
            }
        }

        private bool Matches(LibraryRowInfo row, List<KeyValuePair<LibraryField, string>> chosen)
        {
            if (showFavorites && !row.IsFavorite)
            {
                return false;
            }
            foreach (KeyValuePair<LibraryField, string> pair in chosen)
            {
                // Status follows the old filters: "Downloaded" uses the downloaded flag (installed or not), "Not installed" is every
                // item that is not installed (MainWindow.cs:6170-6200). See LibraryStatusFilter.
                if (pair.Key == LibraryField.Status)
                {
                    if (!LibraryStatusFilter.Matches(row.Status, row.Downloaded, pair.Value))
                    {
                        return false;
                    }
                    continue;
                }

                // Category and Status are exact (old: category ID equality, and the status label). The other drop-downs are a
                // case-insensitive substring of the field, as the old database filter did (ModsData.GetGameMods:
                // Database/ModsData.cs:56-72 uses ContainsIgnoreCase for firmware, mod type, region and version), so "1.0" matches "1.0.6".
                if (pair.Key == LibraryField.Status || pair.Key == LibraryField.Category)
                {
                    bool found = false;
                    foreach (string token in LibraryFields.Tokens(row, pair.Key, layout.SplitRegionAndVersion))
                    {
                        if (PageUi.EqualsIgnoreCase(token, pair.Value))
                        {
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        return false;
                    }
                }
                else if (!PageUi.ContainsIgnoreCase(LibraryFields.Text(row, pair.Key), pair.Value))
                {
                    return false;
                }
            }
            if (textFilter != null && layout.TextFilterField.HasValue
                && !PageUi.ContainsIgnoreCase(LibraryFields.Text(row, layout.TextFilterField.Value), textFilter.Text.Trim()))
            {
                return false;
            }
            if (pickerDate != null && pickerDate.Checked)
            {
                // A row without a date cannot match a date filter (old behaviour, ledger MW3-005).
                if (!row.Modified.HasValue || !PageUi.Compare(row.Modified.Value, pickerDate.Value, dateMode))
                {
                    return false;
                }
            }
            return true;
        }

        private sealed class RowComparer : IComparer<LibraryRowInfo>
        {
            private readonly LibraryField field;
            private readonly bool descending;

            public RowComparer(LibraryField field, bool descending)
            {
                this.field = field;
                this.descending = descending;
            }

            public int Compare(LibraryRowInfo a, LibraryRowInfo b)
            {
                int result = LibraryFields.Compare(a, b, field);
                return descending ? -result : result;
            }
        }

        private string DisplayText(LibraryRowInfo row, LibraryField field)
        {
            switch (field)
            {
                case LibraryField.Size:
                    return row.SizeBytes < 0 ? T("MISSING", MissingText) : PageUi.FormatSize(row.SizeBytes, useFormattedFileSizes);
                case LibraryField.Modified:
                    return row.Modified.HasValue ? PageUi.FormatDate(row.Modified.Value, useRelativeTimes) : T("MISSING", MissingText);
                case LibraryField.Count:
                    return row.Count.ToString();
                case LibraryField.Status:
                    return StatusDisplay(row.Status);
                default:
                    return LibraryFields.Text(row, field) ?? string.Empty;
            }
        }

        private void ApplyFilters()
        {
            if (layout == null)
            {
                return;
            }
            List<KeyValuePair<LibraryField, string>> chosen = new List<KeyValuePair<LibraryField, string>>();
            foreach (FilterBox box in filterBoxes)
            {
                if (box.Combo.SelectedIndex > 0)
                {
                    string value = LibraryFilterChoice.ValueOf(box.Combo.SelectedItem);
                    if (value != null)
                    {
                        chosen.Add(new KeyValuePair<LibraryField, string>(box.Def.Field, value));
                    }
                }
            }

            List<LibraryRowInfo> matching = new List<LibraryRowInfo>();
            foreach (LibraryRowInfo row in allRows)
            {
                if (Matches(row, chosen))
                {
                    matching.Add(row);
                }
            }

            // OrderBy is stable, so rows that compare equal keep the order the data source gave them.
            shownRows.Clear();
            shownRows.AddRange(matching.OrderBy(r => r, new RowComparer(sortField, sortOrder == System.Windows.Forms.SortOrder.Descending)));

            DataTable table = new DataTable();
            table.Columns.Add(KeyColumn, typeof(string));
            foreach (LibraryColumnDef column in layout.Columns)
            {
                table.Columns.Add(CaptionOf(column), typeof(string));
            }
            foreach (LibraryRowInfo row in shownRows)
            {
                object[] cells = new object[layout.Columns.Count + 1];
                cells[0] = row.Key ?? string.Empty;
                for (int i = 0; i < layout.Columns.Count; i++)
                {
                    cells[i + 1] = DisplayText(row, layout.Columns[i].Field);
                }
                table.Rows.Add(cells);
            }

            grid.HideColumn(KeyColumn);
            grid.DataSource = table;
            // The old grids pinned widths per column (MainWindow.cs, for example GridViewGameModsPS3.Columns[3].MinWidth = 110).
            grid.ClearColumnWidths();
            foreach (LibraryColumnDef column in layout.Columns)
            {
                if (column.Width > 0)
                {
                    grid.SetColumnWidth(CaptionOf(column), column.Width);
                }
            }
            PositionFilterRow();
            if (grid.RowCount > 0)
            {
                grid.SelectFirstRow();
            }
            labelCount.Text = shownRows.Count + " / " + allRows.Count;
            UpdateButtons();
        }

        // ---- selection and commands ----

        private LibraryRowInfo SelectedRow()
        {
            string key = grid.GetSelectedValue(KeyColumn);
            if (key == null)
            {
                return null;
            }
            foreach (LibraryRowInfo row in shownRows)
            {
                if (row.Key == key)
                {
                    return row;
                }
            }
            return null;
        }

        private void UpdateButtons()
        {
            bool hasRow = SelectedRow() != null;
            SetEnabled(buttonAddFavorite, hasRow);
            SetEnabled(buttonDownload, hasRow);
            SetEnabled(buttonEdit, hasRow);
            SetEnabled(buttonDelete, hasRow);
            SetEnabled(buttonDetails, hasRow);
            SetEnabled(buttonInstall, hasRow);
            SetEnabled(buttonUninstall, hasRow);
        }

        private static void SetEnabled(ToolStripButton button, bool enabled)
        {
            if (button != null)
            {
                button.Enabled = enabled;
            }
        }

        private void Grid_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void Grid_RowActivated(object sender, EventArgs e)
        {
            RaiseForSelected(DetailsRequested);
        }

        private void Grid_RowClicked(object sender, EventArgs e)
        {
            RaiseForSelected(rowClicked);
        }

        private void ButtonFavorites_Click(object sender, EventArgs e)
        {
            showFavorites = buttonFavorites != null && buttonFavorites.Checked;
            ApplyFilters();
        }

        private void ButtonSort_Click(object sender, EventArgs e)
        {
            if (layout == null)
            {
                return;
            }
            // The old dialog offered a "Creator" option that had no column; only the shown columns are offered here.
            string current = null;
            using (SortOptionsDialog dialog = new SortOptionsDialog())
            {
                foreach (LibraryColumnDef column in layout.Columns)
                {
                    if (!layout.IsSortOption(column.Field))
                    {
                        continue;
                    }
                    dialog.SortOptions.Add(CaptionOf(column));
                    if (column.Field == sortField)
                    {
                        current = CaptionOf(column);
                    }
                }
                dialog.SortOption = current;
                dialog.SortOrder = sortOrder;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                foreach (LibraryColumnDef column in layout.Columns)
                {
                    if (CaptionOf(column) == dialog.SortOption)
                    {
                        sortField = column.Field;
                    }
                }
                sortOrder = dialog.SortOrder == System.Windows.Forms.SortOrder.Descending
                    ? System.Windows.Forms.SortOrder.Descending
                    : System.Windows.Forms.SortOrder.Ascending;
            }
            ApplyFilters();
        }

        private void ButtonAddFavorite_Click(object sender, EventArgs e)
        {
            LibraryRowInfo row = SelectedRow();
            if (row == null)
            {
                return;
            }
            bool added;
            try
            {
                added = dataSource.AddFavorite(config.Kind, row);
            }
            catch (Exception ex)
            {
                RaiseStatus("Could not add the favorite: " + ex.Message, true);
                MessageBox.Show(this, ex.Message, T("ADD_TO_FAVORITES", "Add to Favorites"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            row.IsFavorite = true;
            if (added)
            {
                RaiseStatus("Added to favorites: " + row.Name, false);
                EventHandler<ItemEventArgs<LibraryRowInfo>> handler = FavoriteAdded;
                if (handler != null)
                {
                    handler(this, new ItemEventArgs<LibraryRowInfo>(row));
                }
            }
            else
            {
                RaiseStatus("Already in favorites: " + row.Name, false);
            }
        }

        private void ButtonDownload_Click(object sender, EventArgs e)
        {
            RaiseForSelected(DownloadRequested);
        }

        private void ButtonDetails_Click(object sender, EventArgs e)
        {
            RaiseForSelected(DetailsRequested);
        }

        private void ButtonAdd_Click(object sender, EventArgs e)
        {
            EventHandler handler = AddCustomModRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void ButtonEdit_Click(object sender, EventArgs e)
        {
            RaiseForSelected(EditCustomModRequested);
        }

        private void ButtonInstall_Click(object sender, EventArgs e)
        {
            RaiseForSelected(InstallRequested);
        }

        private void ButtonUninstall_Click(object sender, EventArgs e)
        {
            RaiseForSelected(UninstallRequested);
        }

        private void ButtonDelete_Click(object sender, EventArgs e)
        {
            LibraryRowInfo row = SelectedRow();
            if (row == null)
            {
                return;
            }
            // Old TileItemCustomDelete_ItemClick (MainWindow.cs:5544-5558): keyed confirm (CONFIRM_DELETE_ITEM, caption CONFIRM_DELETE).
            DialogResult answer = MessageBox.Show(this,
                T("CONFIRM_DELETE_ITEM", "Do you really want to delete the selected item?"),
                T("CONFIRM_DELETE", "Confirm Delete"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
            {
                return;
            }
            try
            {
                dataSource.DeleteCustomMod(row);
            }
            catch (Exception ex)
            {
                RaiseStatus("Could not delete the custom mod: " + ex.Message, true);
                MessageBox.Show(this, ex.Message, T("DELETE", "Delete"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            // Old success box after the delete (MainWindow.cs:5555-5556): DELETE_ITEM_SUCCESS, caption SUCCESS (MWD-284).
            MessageBox.Show(this, T("DELETE_ITEM_SUCCESS", "Successfully deleted item."), T("SUCCESS", "Success"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            RaiseStatus("Deleted: " + row.Name, false);
            EventHandler<ItemEventArgs<LibraryRowInfo>> handler = CustomModDeleted;
            if (handler != null)
            {
                handler(this, new ItemEventArgs<LibraryRowInfo>(row));
            }
            // The old page did not refresh the grid after a delete (ledger MW2-069); here the row goes away.
            Reload();
        }

        // Q-018, Q-021, Q-037, Q-038 (settled: a double-click must not open two stacked details dialogs). The details dialog is
        // shown modally inside the handler, so a second raise while the first is still running (a nested message loop) is dropped.
        private bool raisingSelected;

        private void RaiseForSelected(EventHandler<ItemEventArgs<LibraryRowInfo>> handler)
        {
            LibraryRowInfo row = SelectedRow();
            if (row == null || handler == null || raisingSelected)
            {
                return;
            }
            raisingSelected = true;
            try
            {
                handler(this, new ItemEventArgs<LibraryRowInfo>(row));
            }
            finally
            {
                raisingSelected = false;
            }
        }

        private void RaiseStatus(string message, bool isError)
        {
            EventHandler<PageStatusEventArgs> handler = StatusMessage;
            if (handler != null)
            {
                handler(this, new PageStatusEventArgs(message, isError));
            }
        }
    }
}
