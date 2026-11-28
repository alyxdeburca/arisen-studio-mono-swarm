#if SELFCHECK
using System.Collections.Generic;
using System.Drawing;
using ArisenStudio.Controls;

namespace ArisenStudio.Tests.SelfCheck
{
    /// <summary>
    /// Pure and small-window checks for the visual plan's Wave A1 items (Balthus): the legible disabled colour (S2, WCAG ratio), the rounded
    /// shape clamp (S3), the dark combo palette (S1), the details separator (G2), the tab selection and accent agreement (G1, DIAG-11).
    /// Registration: <c>VisualWaveA1Checks.AddTo(cases);</c> in SelfCheckRunner.Run, and <c>Tests\SelfCheck\VisualWaveA1Checks.cs</c> in the csproj.
    /// </summary>
    internal static class VisualWaveA1Checks
    {
        public static void AddTo(List<SelfCheckCase> cases)
        {
            cases.Add(new SelfCheckCase("VisualA1.Disabled.LegibleOnInputAndPanel", DisabledLegibleOnInputAndPanel));
            cases.Add(new SelfCheckCase("VisualA1.Disabled.DimmerThanText", DisabledDimmerThanText));
            cases.Add(new SelfCheckCase("VisualA1.Contrast.BlackOnWhiteIs21", ContrastBlackOnWhite));
            cases.Add(new SelfCheckCase("VisualA1.Shape.RadiusClamp", ShapeRadiusClamp));
            cases.Add(new SelfCheckCase("VisualA1.Combo.ItemColours", ComboItemColours));
            cases.Add(new SelfCheckCase("VisualA1.Combo.ArrowInsideSeventeenPixels", ComboArrowInside));
            cases.Add(new SelfCheckCase("VisualA1.Details.SeparatorIsGainsboro", DetailsSeparatorIsGainsboro));
            cases.Add(new SelfCheckCase("VisualA1.Box.DisabledBorderIsNotBrighter", BoxDisabledBorder));
            cases.Add(new SelfCheckCase("VisualA1.Tabs.SelectionAndAccentAgree", TabsSelectionAndAccentAgree));
            cases.Add(new SelfCheckCase("VisualA1.Tabs.HeaderCountFollowsVisiblePages", TabsHeaderCount));
            cases.Add(new SelfCheckCase("VisualA1.Combo.ButtonInsideTheBox", ComboButtonInsideTheBox));
            cases.Add(new SelfCheckCase("VisualA1.Button.DisabledCaptionAndFaces", ButtonDisabledCaptionAndFaces));
            cases.Add(new SelfCheckCase("VisualA1.Font.BoldFamilyNeedsBoldFace", BoldFamilyNeedsBoldFace));
            cases.Add(new SelfCheckCase("VisualA1.Menu.StripColoursArePanel", MenuStripColoursArePanel));
        }

        private static void BoldFamilyNeedsBoldFace()
        {
            System.Func<string, bool> exists = name => name == "Noto Sans" || name == "DejaVu Sans";
            System.Func<string, bool> bold = name => name == "DejaVu Sans";
            SelfCheckAssert.Equal("DejaVu Sans", AppFonts.ChooseBoldFamily(AppFonts.Chain, exists, bold), "a family without a bold face is skipped, the next bold one is used");
            SelfCheckAssert.Equal(AppFonts.GenericFace, AppFonts.ChooseBoldFamily(AppFonts.Chain, exists, name => false), "no bold face anywhere gives the generic face");
            SelfCheckAssert.Equal(AppFonts.GenericFace, AppFonts.ChooseBoldFamily(null, exists, bold), "no chain gives the generic face");
        }

        private static void MenuStripColoursArePanel()
        {
            OldDarkSkinControls.DarkMenuColors table = new OldDarkSkinControls.DarkMenuColors();
            SelfCheckAssert.Equal(OldDarkSkin.Panel.ToArgb(), table.MenuStripGradientBegin.ToArgb(), "the menu strip background is the panel colour (not the stock cream)");
            SelfCheckAssert.Equal(OldDarkSkin.Panel.ToArgb(), table.ToolStripPanelGradientBegin.ToArgb(), "the tool strip panel background is the panel colour");
            SelfCheckAssert.Equal(OldDarkSkin.Panel.ToArgb(), table.OverflowButtonGradientBegin.ToArgb(), "the overflow button background is the panel colour");
        }

        private static void ComboButtonInsideTheBox()
        {
            Rectangle wide = DarkComboPalette.ButtonRectangle(new Size(120, 23));
            SelfCheckAssert.Equal(DarkComboPalette.ButtonWidth, wide.Width, "the drop button is 17 px wide on a normal box");
            SelfCheckAssert.True(wide.Right <= 120 && wide.Bottom <= 23 && wide.X >= 1 && wide.Y >= 1, "the drop button sits inside the 1 px border");
            Rectangle tiny = DarkComboPalette.ButtonRectangle(new Size(10, 5));
            SelfCheckAssert.True(tiny.Width <= 8 && tiny.Right <= 10 && tiny.Bottom <= 5, "a tiny box never gets a button larger than the box");
        }

        private static void ButtonDisabledCaptionAndFaces()
        {
            SelfCheckAssert.Equal(OldDarkSkin.Disabled.ToArgb(), DarkButtonPalette.Caption(false).ToArgb(), "a disabled button's caption is the legible disabled colour");
            SelfCheckAssert.Equal(OldDarkSkin.Text.ToArgb(), DarkButtonPalette.Caption(true).ToArgb(), "an enabled button's caption is the skin text");
            SelfCheckAssert.Equal(OldDarkSkin.Panel.ToArgb(), DarkButtonPalette.Face(false, true, true).ToArgb(), "a disabled button keeps the panel face, whatever the pointer does");
            SelfCheckAssert.Equal(OldDarkSkin.Selection.ToArgb(), DarkButtonPalette.Face(true, false, true).ToArgb(), "a pressed button uses the selection face");
            SelfCheckAssert.Equal(OldDarkSkin.Hover.ToArgb(), DarkButtonPalette.Face(true, true, false).ToArgb(), "a hovered button uses the hover face");
        }

        private static void DisabledLegibleOnInputAndPanel()
        {
            SelfCheckAssert.True(ColourContrast.Ratio(OldDarkSkin.Disabled, OldDarkSkin.Input) >= 4.0, "disabled text reaches 4:1 on the input colour (WCAG AA)");
            SelfCheckAssert.True(ColourContrast.Ratio(OldDarkSkin.Disabled, OldDarkSkin.Panel) >= 4.0, "disabled text reaches 4:1 on the panel colour");
            SelfCheckAssert.True(ColourContrast.Ratio(OldDarkSkin.Disabled, OldDarkSkin.Window) >= 4.0, "disabled text reaches 4:1 on the window colour");
        }

        private static void DisabledDimmerThanText()
        {
            // The disabled ribbon item must stay dimmer than the enabled text on the same surface.
            SelfCheckAssert.True(ColourContrast.Ratio(OldDarkSkin.Text, OldDarkSkin.Input) > ColourContrast.Ratio(OldDarkSkin.Disabled, OldDarkSkin.Input),
                "the disabled colour has less contrast than the enabled text");
        }

        private static void ContrastBlackOnWhite()
        {
            double ratio = ColourContrast.Ratio(Color.Black, Color.White);
            SelfCheckAssert.True(ratio > 20.9 && ratio < 21.1, "black on white is the WCAG maximum, 21:1");
        }

        private static void ShapeRadiusClamp()
        {
            SelfCheckAssert.Equal(8, SkinShapes.ClampRadius(8, 100, 20), "a radius inside the limit is kept");
            SelfCheckAssert.Equal(10, SkinShapes.ClampRadius(20, 100, 20), "a radius above half the short side is clamped (a pill)");
            SelfCheckAssert.Equal(0, SkinShapes.ClampRadius(-3, 100, 20), "a negative radius is 0");
            SelfCheckAssert.Equal(0, SkinShapes.ClampRadius(6, 0, 0), "an empty shape has radius 0");
            SelfCheckAssert.Equal(0, SkinShapes.ClampRadius(6, 1, 1), "a 1 px shape has radius 0");
        }

        private static void ComboItemColours()
        {
            SelfCheckAssert.Equal(OldDarkSkin.Selection.ToArgb(), DarkComboPalette.ItemBack(true).ToArgb(), "the highlighted item uses the selection colour");
            SelfCheckAssert.Equal(DarkComboPalette.ComboBack.ToArgb(), DarkComboPalette.ItemBack(false).ToArgb(), "other items use the combo back colour");
            SelfCheckAssert.Equal(Color.FromArgb(43, 43, 43).ToArgb(), DarkComboPalette.ComboBack.ToArgb(), "the closed box is #2b2b2b");
            SelfCheckAssert.Equal(Color.FromArgb(80, 80, 80).ToArgb(), DarkComboPalette.ComboBorder.ToArgb(), "the closed box border is #505050");
            SelfCheckAssert.Equal(OldDarkSkin.Disabled.ToArgb(), DarkComboPalette.ItemText(false).ToArgb(), "a disabled combo's text is the disabled colour");
        }

        private static void ComboArrowInside()
        {
            Rectangle button = new Rectangle(0, 0, 17, 17);
            Point[] points = DarkComboPalette.ArrowPoints(button);
            SelfCheckAssert.Equal(3, points.Length, "the chevron has three points");
            foreach (Point p in points)
            {
                SelfCheckAssert.True(p.X >= button.X && p.X < button.Right && p.Y >= button.Y && p.Y < button.Bottom, "every chevron point is inside the 17 px drop button");
            }
            SelfCheckAssert.True(points[1].Y > points[0].Y, "the chevron points down (its tip is below its arms)");
        }

        private static void DetailsSeparatorIsGainsboro()
        {
            // The Windows details capture has #DCDCDC on the separator row (windows-readme-mods-details.png, pixel 700,203).
            SelfCheckAssert.Equal(Color.FromArgb(220, 220, 220).ToArgb(), DetailLayout.SeparatorColour.ToArgb(), "the header separator is Gainsboro (#DCDCDC)");
        }

        private static void BoxDisabledBorder()
        {
            SelfCheckAssert.Equal(OldDarkSkin.Border.ToArgb(), DarkControlPalette.BoxBorder(false).ToArgb(), "a disabled check box keeps the enabled border");
            SelfCheckAssert.Equal(OldDarkSkin.Border.ToArgb(), DarkControlPalette.BoxBorder(true).ToArgb(), "an enabled check box has the same border");
        }

        private static void TabsSelectionAndAccentAgree()
        {
            using (PageTabs tabs = new PageTabs())
            {
                tabs.AddPage("first", "First", new System.Windows.Forms.Panel());
                tabs.AddPage("second", "Second", new System.Windows.Forms.Panel());
                SelfCheckAssert.Equal("first", tabs.SelectedId, "the first page is selected when pages are added");
                SelfCheckAssert.Equal(0, tabs.AccentIndex, "the accent is under the first header");

                tabs.SetPageVisible("first", false);
                SelfCheckAssert.Equal("second", tabs.SelectedId, "hiding the selected page selects the first visible page");
                SelfCheckAssert.Equal(0, tabs.SelectedIndex, "the selected index is the first visible page");
                SelfCheckAssert.Equal(tabs.SelectedIndex, tabs.AccentIndex, "the accent follows the selected page after a hide");

                tabs.SetPageVisible("first", true);
                SelfCheckAssert.Equal("second", tabs.SelectedId, "showing a page keeps the selection on the same page");
                SelfCheckAssert.Equal(tabs.SelectedIndex, tabs.AccentIndex, "the accent follows the selection after a show");

                tabs.SelectedIndex = 0;
                SelfCheckAssert.Equal(0, tabs.AccentIndex, "selecting by index moves the accent");
                SelfCheckAssert.Equal("first", tabs.SelectedId, "the selected id matches the index");
            }
        }

        private static void TabsHeaderCount()
        {
            using (PageTabs tabs = new PageTabs())
            {
                tabs.AddPage("a", "A", new System.Windows.Forms.Panel());
                tabs.AddPage("b", "B", new System.Windows.Forms.Panel());
                tabs.AddPage("c", "C", new System.Windows.Forms.Panel());
                SelfCheckAssert.Equal(3, tabs.HeaderCount, "one header per visible page");
                tabs.SetPageVisible("b", false);
                SelfCheckAssert.Equal(2, tabs.HeaderCount, "a hidden page has no header");
                SelfCheckAssert.Equal(tabs.PageCount, tabs.HeaderCount, "headers and visible pages agree");
                tabs.SetTitle("c", "Changed");
                SelfCheckAssert.Equal(2, tabs.HeaderCount, "a caption change keeps one header per page");
            }
        }
    }
}
#endif
