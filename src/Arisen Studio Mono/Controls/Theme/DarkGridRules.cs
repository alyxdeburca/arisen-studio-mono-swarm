using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// The DataGridView look of the Windows grids (the game-mods grid, MainWindow.Designer.cs:1351-1381): every row the same colour
    /// (no stripes), no horizontal or vertical lines, a 4 px text inset in the cells and the header, and no focus rectangle.
    /// The decisions are pure (DarkGridRules.RowBack, CellBorder, CellPadding, WithoutFocus), so Tests/SelfCheck/GridSkinChecks.cs
    /// checks them without a window. OldDarkSkin applies them and reverts them.
    /// </summary>
    public static class DarkGridRules
    {
        /// <summary>The text inset of cells and column headers, in pixels (the Windows grid's cell text starts 4 px in).</summary>
        public const int CellInset = 4;

        /// <summary>The border style of the cells: none. The Windows grids draw no lines between rows or columns.</summary>
        public const DataGridViewCellBorderStyle CellBorder = DataGridViewCellBorderStyle.None;

        /// <summary>The row background. The same for every row: the Windows grid paints all rows the old Row colour (32,32,32).</summary>
        public static Color RowBack(bool alternate)
        {
            return OldDarkSkin.Window;
        }

        /// <summary>The padding of a cell or a header: the inset on the left only.</summary>
        public static Padding CellPadding()
        {
            return new Padding(CellInset, 0, 0, 0);
        }

        /// <summary>The paint parts without the focus rectangle. A cell is painted without the focus cue.</summary>
        public static DataGridViewPaintParts WithoutFocus(DataGridViewPaintParts parts)
        {
            return parts & ~DataGridViewPaintParts.Focus;
        }

        /// <summary>Hooks the cell painting that leaves the focus rectangle out. Safe to call twice (the handler is added once).</summary>
        public static void Hook(DataGridView grid)
        {
            if (grid == null) return;
            grid.CellPainting -= OnCellPainting;
            grid.CellPainting += OnCellPainting;
        }

        /// <summary>Removes the hook added by <see cref="Hook" />.</summary>
        public static void Unhook(DataGridView grid)
        {
            if (grid == null) return;
            grid.CellPainting -= OnCellPainting;
        }

        private static void OnCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            // Header cells (RowIndex -1) and row headers keep the stock paint. Only data cells lose the focus cue.
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            e.Paint(e.ClipBounds, WithoutFocus(e.PaintParts));
            e.Handled = true;
        }
    }
}
