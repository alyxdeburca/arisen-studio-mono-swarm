using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// The colours and chevron geometry of the dark combo box. Pure, so Tests/SelfCheck/VisualWaveA1Checks.cs checks it without a window.
    /// </summary>
    public static class DarkComboPalette
    {
        /// <summary>The item background: the skin's input colour, or the selection colour for the highlighted item.</summary>
        public static Color ItemBack(bool selected)
        {
            return selected ? OldDarkSkin.Selection : OldDarkSkin.Input;
        }

        /// <summary>The item text colour (the skin's text, or the legible disabled colour).</summary>
        public static Color ItemText(bool enabled)
        {
            return OldDarkSkinControls.TextForeColour(enabled);
        }

        /// <summary>
        /// Three points of a small down-pointing chevron, centred in the drop-button rectangle. Its half-width is a quarter of the
        /// button width (at least 2 px) and its height half of that, so it stays inside a 17 px button.
        /// </summary>
        public static Point[] ArrowPoints(Rectangle button)
        {
            int cx = button.X + button.Width / 2;
            int cy = button.Y + button.Height / 2;
            int half = Math.Max(2, button.Width / 4);
            int rise = Math.Max(1, half / 2);
            return new Point[]
            {
                new Point(cx - half, cy - rise),
                new Point(cx, cy + rise),
                new Point(cx + half, cy - rise)
            };
        }
    }

    /// <summary>
    /// A combo box with dark list items. It is a DropDownList with owner-drawn items; the closed box and its drop button are still drawn
    /// by the platform (on Mono the drop button keeps the system look), so the full dark box needs an overlay that is not part of this
    /// class. Pages that use it do so in code (GRANT 13 style swap); the stock combos are not changed by this class.
    /// </summary>
    public class DarkComboBox : ComboBox
    {
        public DarkComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
            BackColor = OldDarkSkin.Input;
            ForeColor = OldDarkSkin.Text;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e == null)
            {
                return;
            }

            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush back = new SolidBrush(DarkComboPalette.ItemBack(selected)))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }

            string text = e.Index >= 0 && e.Index < Items.Count ? GetItemText(Items[e.Index]) : string.Empty;
            TextRenderer.DrawText(e.Graphics, text, Font, e.Bounds, DarkComboPalette.ItemText(Enabled),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
