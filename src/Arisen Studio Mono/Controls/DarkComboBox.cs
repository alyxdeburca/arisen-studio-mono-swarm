using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// The colours and geometry of the dark combo box. Pure, so Tests/SelfCheck/VisualWaveA1Checks.cs checks it without a window.
    /// </summary>
    public static class DarkComboPalette
    {
        /// <summary>The closed box and the list background (#2b2b2b, the Windows filter box colour).</summary>
        public static readonly Color ComboBack = Color.FromArgb(43, 43, 43);

        /// <summary>The 1 px border of the closed box (#505050).</summary>
        public static readonly Color ComboBorder = Color.FromArgb(80, 80, 80);

        /// <summary>The width of the drop-button area at the right of the box.</summary>
        public const int ButtonWidth = 17;

        /// <summary>The item background: the input colour, or the selection colour for the highlighted item.</summary>
        public static Color ItemBack(bool selected)
        {
            return selected ? OldDarkSkin.Selection : ComboBack;
        }

        /// <summary>The text colour (the skin's text, or the legible disabled colour).</summary>
        public static Color ItemText(bool enabled)
        {
            return OldDarkSkinControls.TextForeColour(enabled);
        }

        /// <summary>
        /// The drop-button area inside the closed box: the right-hand <see cref="ButtonWidth"/> pixels, inset by the 1 px border.
        /// For a box too small for the button it is never larger than the box. Pure.
        /// </summary>
        public static Rectangle ButtonRectangle(Size box)
        {
            int width = Math.Max(0, Math.Min(ButtonWidth, box.Width - 2));
            int height = Math.Max(0, box.Height - 2);
            return new Rectangle(Math.Max(1, box.Width - 1 - width), 1, width, height);
        }

        /// <summary>
        /// Three points of a small down-pointing chevron, centred in the drop-button rectangle. Its half-width is a quarter of the
        /// button width (at least 2 px) and its height half of that, so it stays inside the button.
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
    /// A ComboBox that is painted entirely by the skin: the closed box (#2b2b2b, 1 px #505050 border, the selected text in the skin
    /// text colour, a small chevron at the right) and the list items. It keeps the ComboBox members the pages use (Items, SelectedIndex,
    /// SelectedItem, Text, DropDownStyle, SelectedIndexChanged), so a page swaps the type only.
    /// The closed state is drawn by OnPaint with UserPaint set, so the platform's native drop button is not drawn. Whether Mono honours
    /// UserPaint on a ComboBox is a CI question (the next run's game-mods capture). The fallback, if it does not, is a custom control
    /// that opens a dropdown on click; the members above are kept for that.
    /// </summary>
    public class DarkComboBox : ComboBox
    {
        public DarkComboBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
            BackColor = DarkComboPalette.ComboBack;
            ForeColor = OldDarkSkin.Text;
            SelectedIndexChanged += OnStateChanged;
            EnabledChanged += OnStateChanged;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (e == null || e.Graphics == null)
            {
                return;
            }

            Graphics g = e.Graphics;
            Rectangle client = ClientRectangle;
            if (client.Width <= 0 || client.Height <= 0)
            {
                return;
            }

            using (SolidBrush back = new SolidBrush(DarkComboPalette.ComboBack))
            {
                g.FillRectangle(back, client);
            }

            Rectangle border = new Rectangle(client.X, client.Y, client.Width - 1, client.Height - 1);
            using (Pen pen = new Pen(DarkComboPalette.ComboBorder))
            {
                g.DrawRectangle(pen, border);
            }

            Rectangle button = DarkComboPalette.ButtonRectangle(client.Size);
            Point[] arrow = DarkComboPalette.ArrowPoints(new Rectangle(button.X, button.Y, button.Width, button.Height));
            using (Pen chevron = new Pen(Enabled ? OldDarkSkin.Text : OldDarkSkin.Disabled, 1.5F))
            {
                g.DrawLines(chevron, arrow);
            }

            string text = SelectedItem == null ? string.Empty : GetItemText(SelectedItem);
            Rectangle textArea = new Rectangle(client.X + 4, client.Y, Math.Max(0, button.X - client.X - 6), client.Height);
            TextRenderer.DrawText(g, text, Font, textArea, DarkComboPalette.ItemText(Enabled),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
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

        private void OnStateChanged(object sender, EventArgs e)
        {
            Invalidate();
        }
    }
}
