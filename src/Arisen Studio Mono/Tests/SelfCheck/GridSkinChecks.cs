#if SELFCHECK
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArisenStudio.Controls;

namespace ArisenStudio.Tests.SelfCheck
{
    /// <summary>
    /// Self-checks for the DataGridView skin (Controls/Theme/DarkGridRules.cs and the grid part of OldDarkSkin): rows, lines,
    /// inset, focus cue, the old designer colours, and the revert. Registration: add <c>GridSkinChecks.AddTo(cases);</c> to
    /// SelfCheckRunner.Run, and add <c>Tests\SelfCheck\GridSkinChecks.cs</c> to the csproj.
    /// </summary>
    internal static class GridSkinChecks
    {
        public static void AddTo(List<SelfCheckCase> cases)
        {
            cases.Add(new SelfCheckCase("GridSkin.Rows.AllRowsOneColour", AllRowsOneColour));
            cases.Add(new SelfCheckCase("GridSkin.Rows.ColoursMatchOldDesigner", ColoursMatchOldDesigner));
            cases.Add(new SelfCheckCase("GridSkin.Lines.NoCellLines", NoCellLines));
            cases.Add(new SelfCheckCase("GridSkin.Header.BandIsTheWindowColour", HeaderBandIsTheWindowColour));
            cases.Add(new SelfCheckCase("GridSkin.Inset.LeftInsetOnly", LeftInsetOnly));
            cases.Add(new SelfCheckCase("GridSkin.Focus.FocusCueLeavesThePaintParts", FocusCueLeavesThePaintParts));
            cases.Add(new SelfCheckCase("GridSkin.Revert.LinesAndInsetRestored", LinesAndInsetRestored));
        }

        private static void AllRowsOneColour()
        {
            SelfCheckAssert.Equal(DarkGridRules.RowBack(false).ToArgb(), DarkGridRules.RowBack(true).ToArgb(), "alternate rows match the plain rows (no stripes)");
            SelfCheckAssert.Equal(Color.FromArgb(32, 32, 32).ToArgb(), DarkGridRules.RowBack(false).ToArgb(), "the row colour is the Windows grid Row colour 32");
        }

        private static void ColoursMatchOldDesigner()
        {
            SelfCheckAssert.Equal(Color.FromArgb(53, 55, 58).ToArgb(), OldDarkSkin.Selection.ToArgb(), "selected row (MainWindow.Designer.cs:1357)");
            SelfCheckAssert.Equal(Color.FromArgb(32, 32, 32).ToArgb(), OldDarkSkin.Window.ToArgb(), "row colour (MainWindow.Designer.cs:1353)");
        }

        private static void NoCellLines()
        {
            SelfCheckAssert.Equal(DataGridViewCellBorderStyle.None, DarkGridRules.CellBorder, "the Windows grid shows no horizontal or vertical lines (MainWindow.Designer.cs:1379, :1381)");
        }

        private static void HeaderBandIsTheWindowColour()
        {
            // The Windows captures: the header row and the caption rows are RGB 32,32,32 (windows-readme-game-mods.png (800,262),
            // windows-readme-dashboard.png captions). The header is therefore not a band.
            SelfCheckAssert.Equal(Color.FromArgb(32, 32, 32).ToArgb(), OldDarkSkin.HeaderBack.ToArgb(), "header colour from the Windows captures");
        }

        private static void LeftInsetOnly()
        {
            Padding inset = DarkGridRules.CellPadding();
            SelfCheckAssert.Equal(4, inset.Left, "the cell text starts 4 px in");
            SelfCheckAssert.Equal(0, inset.Top, "no top inset");
            SelfCheckAssert.Equal(0, inset.Right, "no right inset");
            SelfCheckAssert.Equal(0, inset.Bottom, "no bottom inset");
        }

        private static void FocusCueLeavesThePaintParts()
        {
            DataGridViewPaintParts withoutFocus = DarkGridRules.WithoutFocus(DataGridViewPaintParts.All);
            SelfCheckAssert.True((withoutFocus & DataGridViewPaintParts.Focus) == 0, "the focus cue is removed");
            SelfCheckAssert.True((withoutFocus & DataGridViewPaintParts.Background) != 0, "the background is still painted");
            SelfCheckAssert.True((withoutFocus & DataGridViewPaintParts.ContentForeground) != 0, "the cell text is still painted");
            SelfCheckAssert.Equal(DataGridViewPaintParts.None, DarkGridRules.WithoutFocus(DataGridViewPaintParts.None), "nothing in, nothing out");
        }

        private static void LinesAndInsetRestored()
        {
            using (DataGridView grid = new DataGridView())
            {
                DataGridViewCellBorderStyle stockBorder = grid.CellBorderStyle;
                Padding stockPadding = grid.DefaultCellStyle.Padding;

                OldDarkSkin.Apply(grid);
                SelfCheckAssert.Equal(DataGridViewCellBorderStyle.None, grid.CellBorderStyle, "a themed grid has no lines");
                SelfCheckAssert.Equal(4, grid.DefaultCellStyle.Padding.Left, "a themed grid has the 4 px inset");

                OldDarkSkin.Enabled = false;
                try
                {
                    OldDarkSkin.Revert(grid);
                }
                finally
                {
                    OldDarkSkin.Enabled = true;
                }

                SelfCheckAssert.Equal(stockBorder, grid.CellBorderStyle, "revert restores the stock lines");
                SelfCheckAssert.Equal(stockPadding, grid.DefaultCellStyle.Padding, "revert restores the stock padding");
            }
        }
    }
}
#endif
