using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// A Label whose text is bold on every builder. Where GDI+ applies a real bold face (AppFonts.BoldPath), it draws like a Label with the
    /// bold font. Where it does not (CI run 45: no bold was drawn for either family), it draws the text twice, the second copy 1 px to the
    /// right, which makes the strokes heavier. Same members as Label, so a page swaps the type and keeps its Font assignments.
    /// </summary>
    public class BoldLabel : Label
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!AppFonts.FakeBoldNeeded || e == null || e.Graphics == null || string.IsNullOrEmpty(Text))
            {
                return;
            }

            // Second copy 1 px right, same flags as the first (Left, top-aligned, no prefix, wrapped to the width like Label).
            Rectangle area = ClientRectangle;
            area.Offset(1, 0);
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
            TextRenderer.DrawText(e.Graphics, Text, Font, area, ForeColor, flags);
        }
    }
}
