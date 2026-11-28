using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// The colours of <see cref="DarkButton"/>. Pure, checked by Tests/SelfCheck/VisualWaveA1Checks.cs.
    /// </summary>
    public static class DarkButtonPalette
    {
        /// <summary>The face colour by state: the panel colour, the hover colour, or the pressed colour.</summary>
        public static Color Face(bool enabled, bool hovered, bool pressed)
        {
            if (!enabled)
            {
                return OldDarkSkin.Panel;
            }
            if (pressed)
            {
                return OldDarkSkin.Selection;
            }
            return hovered ? OldDarkSkin.Hover : OldDarkSkin.Panel;
        }

        /// <summary>The caption colour: the skin text when enabled, the legible disabled colour when not (the framework's disabled look is not used).</summary>
        public static Color Caption(bool enabled)
        {
            return enabled ? OldDarkSkin.Text : OldDarkSkin.Disabled;
        }
    }

    /// <summary>
    /// A button drawn by the skin: a flat face with a 1 px border, hover and pressed faces, and the caption in the skin text colour or,
    /// when the button is disabled, in <see cref="OldDarkSkin.Disabled"/>. The framework's disabled caption (an embossed grey) is not used,
    /// so the disabled text is legible on the dark surfaces. Click, Enabled, Text and Font behave as a Button.
    /// </summary>
    public class DarkButton : Button
    {
        private bool _hovered;
        private bool _pressed;
        private int _radius;

        /// <summary>Corner radius in px. 0 (default) draws the square outlined button; above 0 a rounded fill with no outline.</summary>
        public int Radius
        {
            get { return _radius; }
            set
            {
                _radius = value < 0 ? 0 : value;
                Invalidate();
            }
        }

        public DarkButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseMnemonic = false;
            BackColor = OldDarkSkin.Panel;
            ForeColor = OldDarkSkin.Text;
        }

        private string DisplayCaption()
        {
            return System.Text.RegularExpressions.Regex.Replace((Text ?? string.Empty).Replace("&&", "\u0001"), "&(?=\\S)", string.Empty)
                .Replace("\u0001", "&");
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            // The caption and the icon that OnPaint draws before it, measured here (CI run 37: the base measure left out the icon and the
            // last footer button was cut; run 38: adding to the base measure over-stretched the buttons). Absolute, not relative to the base.
            if (Image == null)
            {
                return base.GetPreferredSize(proposedSize);
            }

            Size text = TextRenderer.MeasureText(DisplayCaption(), Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            int pad = Font.Height / 2 + 2;
            return new Size(Image.Width + 6 + text.Width + pad * 2, Math.Max(text.Height, Image.Height) + 12);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _pressed = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (e == null || e.Graphics == null)
            {
                return;
            }

            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            if (Radius > 0)
            {
                // Capsule / rounded button (G5): corners show the parent colour, the face is a rounded fill, no outline.
                using (SolidBrush behind = new SolidBrush(Parent != null ? Parent.BackColor : OldDarkSkin.Panel))
                {
                    g.FillRectangle(behind, bounds);
                }

                // The panel-coloured face would vanish on a panel-coloured dialog (CI run 35): a capsule is lighter than the surface
                // when enabled and darker when disabled.
                Color capsule = !Enabled ? OldDarkSkin.Window
                    : (_pressed || _hovered) ? DarkButtonPalette.Face(true, _hovered, _pressed)
                    : Color.FromArgb(62, 62, 62);
                SkinShapes.Fill(g, bounds, Radius, capsule);
            }
            else
            {
                using (SolidBrush face = new SolidBrush(DarkButtonPalette.Face(Enabled, _hovered, _pressed)))
                {
                    g.FillRectangle(face, bounds);
                }

                using (Pen border = new Pen(OldDarkSkin.Border))
                {
                    g.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
                }
            }

            // UseMnemonic is false, so a mnemonic text ("Help &amp;&amp; Support", "&amp;Save") is shown as the old Button would: && is one &, a lone & is dropped.
            // A lone & followed by a space is a literal ampersand ("Help & Support"); one followed by a character is a mnemonic marker.
            string caption = DisplayCaption();
            if (Image != null)
            {
                // The Details footers set an icon (SetFooterIcon): drawn left of the caption, the pair centred.
                int gap = 6;
                int textW = TextRenderer.MeasureText(g, caption, Font, new Size(int.MaxValue, bounds.Height),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
                int total = Image.Width + gap + textW;
                int x = bounds.X + Math.Max(4, (bounds.Width - total) / 2);
                g.DrawImage(Image, x, bounds.Y + (bounds.Height - Image.Height) / 2, Image.Width, Image.Height);
                bounds = new Rectangle(x + Image.Width + gap, bounds.Y, Math.Max(1, bounds.Right - (x + Image.Width + gap)), bounds.Height);
                TextRenderer.DrawText(g, caption, Font, bounds, DarkButtonPalette.Caption(Enabled),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                return;
            }

            TextRenderer.DrawText(g, caption, Font, bounds, DarkButtonPalette.Caption(Enabled),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
