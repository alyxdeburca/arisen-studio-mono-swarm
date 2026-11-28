using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// The one place that picks the UI font family on Linux. The Windows app uses Segoe UI at 9.25 pt (MainWindow.Designer.cs),
    /// and Segoe UI does not exist on Linux, so the first installed name of <see cref="Chain"/> is used. The skin
    /// (OldDarkSkin.ReadableFont and BoldReadable) maps every Segoe UI font to <see cref="Family"/> and keeps the point size.
    /// The choice itself is pure: <see cref="ChooseFamily"/> takes the existence test as a parameter (AppFontChecks).
    /// </summary>
    public static class AppFonts
    {
        /// <summary>The Windows face the old designers name. Never used directly on Linux.</summary>
        public const string WindowsFace = "Segoe UI";

        /// <summary>The generic sans face, the last fallback. Mono maps it through fontconfig.</summary>
        public const string GenericFace = "Sans";

        /// <summary>The Windows control text size in points (the old app's Segoe UI 9.25 pt). The skin never goes below it.</summary>
        public const float WindowsPointSize = 9.25F;

        /// <summary>The fallback order. The first name that is installed wins; the generic face is used when none is.</summary>
        public static readonly string[] Chain = { "Segoe UI", "Noto Sans", "Open Sans", "DejaVu Sans", "Liberation Sans", "Sans" };

        private static readonly object Gate = new object();
        private static string _family;

        /// <summary>The family the Linux build uses for UI text. Chosen once, from the installed families.</summary>
        public static string Family
        {
            get
            {
                lock (Gate)
                {
                    if (_family == null)
                    {
                        _family = ChooseBoldFamily(Chain, FamilyExists, HasBoldFace);
                    }
                    return _family;
                }
            }
        }

        /// <summary>
        /// The first name of the chain for which <paramref name="exists"/> is true, in the chain's own spelling. The generic
        /// face when none exists or when the test or the chain is missing. Names are compared without case.
        /// </summary>
        public static string ChooseFamily(IEnumerable<string> chain, Func<string, bool> exists)
        {
            if (chain == null || exists == null)
            {
                return GenericFace;
            }

            foreach (string name in chain)
            {
                if (!string.IsNullOrEmpty(name) && exists(name))
                {
                    return name;
                }
            }

            return GenericFace;
        }

        /// <summary>
        /// Like <see cref="ChooseFamily"/>, but a name counts only when it also has a bold face (<paramref name="hasBold"/>): Mono
        /// synthesises no bold, so a family without one shows the bold headings in regular weight (CI run 19). Pure.
        /// </summary>
        public static string ChooseBoldFamily(IEnumerable<string> chain, Func<string, bool> exists, Func<string, bool> hasBold)
        {
            if (chain == null || exists == null || hasBold == null)
            {
                return GenericFace;
            }

            foreach (string name in chain)
            {
                if (!string.IsNullOrEmpty(name) && exists(name) && hasBold(name))
                {
                    return name;
                }
            }

            return GenericFace;
        }

        // A family with both the regular and the bold face installed (IsStyleAvailable asks the font system, not the name).
        private static bool HasBoldFace(string name)
        {
            try
            {
                // Asked of GDI+ by name (not through InstalledFontCollection, which may list nothing on Mono): the family must resolve
                // to the same name and have both faces.
                using (FontFamily family = new FontFamily(name))
                {
                    return string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase)
                        && family.IsStyleAvailable(FontStyle.Regular) && family.IsStyleAvailable(FontStyle.Bold);
                }
            }
            catch (Exception)
            {
                // No font list: no name has a bold face, so the generic face is used.
            }

            return false;
        }

        /// <summary>True for the Segoe UI family and its weights (Segoe UI, Segoe UI Semibold, ...).</summary>
        public static bool IsWindowsFace(string name)
        {
            return !string.IsNullOrEmpty(name) && name.StartsWith(WindowsFace, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The family a font of <paramref name="requested"/> uses on Linux: the given family for a Windows face, else the requested name.</summary>
        public static string ResolveFamily(string requested, string family)
        {
            if (string.IsNullOrEmpty(requested))
            {
                return family;
            }

            return IsWindowsFace(requested) ? family : requested;
        }

        /// <summary>The family for a requested name, using the chosen <see cref="Family"/>.</summary>
        public static string Resolve(string requested)
        {
            return ResolveFamily(requested, Family);
        }

        /// <summary>
        /// The bold version of a control's font. The old code used new Font(Font, FontStyle.Bold), which keeps the control's own family
        /// (the system message font), and that family often has no bold face on Mono, so headings stayed regular (CI run 40). This keeps
        /// the requested family when it has a bold face, else uses the chosen family (which is checked for one), at the same point size.
        /// </summary>
        public static Font Bold(Font baseFont)
        {
            float size = baseFont != null ? baseFont.SizeInPoints : WindowsPointSize;
            string requested = baseFont != null ? baseFont.FontFamily.Name : Family;
            string family = ChooseBoldName(requested, Family, BoldFaceAvailable(requested));
            try
            {
                return new Font(family, size, FontStyle.Bold, GraphicsUnit.Point);
            }
            catch (ArgumentException)
            {
                return new Font(Family, size, FontStyle.Bold, GraphicsUnit.Point);
            }
        }

        /// <summary>The family a bold font uses: the requested one when it has a bold face, else the chosen fallback. Pure.</summary>
        public static string ChooseBoldName(string requested, string fallback, bool requestedHasBold)
        {
            return requestedHasBold && !string.IsNullOrEmpty(requested) ? requested : fallback;
        }

        private static readonly Dictionary<string, bool> BoldFaces = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        /// <summary>True when the named family is installed with a bold face (cached per name). Never throws.</summary>
        public static bool BoldFaceAvailable(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            lock (Gate)
            {
                bool known;
                if (!BoldFaces.TryGetValue(name, out known))
                {
                    known = HasBoldFace(name);
                    BoldFaces[name] = known;
                }
                return known;
            }
        }

        /// <summary>True when the name is installed: listed by InstalledFontCollection, or resolved by GDI+ to the same name. Never throws.</summary>
        public static bool FamilyExists(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            if (InstalledFamily(name))
            {
                return true;
            }

            try
            {
                using (FontFamily family = new FontFamily(name))
                {
                    return string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        /// Facts for the CI log (CI run 41: bold headings still regular). One line per fact, printed by PageCaptureRunner and Attach. Never throws.
        /// </summary>
        public static string[] DiagnosticLines()
        {
            try
            {
                string systemName = SystemFonts.MessageBoxFont.FontFamily.Name;
                int installed = 0;
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    installed = fonts.Families.Length;
                }

                return new string[]
                {
                    "FONT-DIAG Family=" + Family + " InstalledListed=" + installed,
                    "FONT-DIAG MessageBoxFont family=" + systemName + " style=" + SystemFonts.MessageBoxFont.Style + " bold-face=" + BoldFaceAvailable(systemName),
                    "FONT-DIAG BoldFace Family=" + BoldFaceAvailable(Family) + " DejaVuSans=" + BoldFaceAvailable("DejaVu Sans")
                        + " OpenSans=" + BoldFaceAvailable("Open Sans") + " NotoSans=" + BoldFaceAvailable("Noto Sans"),
                    "FONT-DIAG Bold(MessageBoxFont) family=" + Bold(SystemFonts.MessageBoxFont).FontFamily.Name + " style=" + Bold(SystemFonts.MessageBoxFont).Style
                };
            }
            catch (Exception ex)
            {
                return new string[] { "FONT-DIAG failed: " + ex.GetType().Name + ": " + ex.Message };
            }
        }

        /// <summary>
        /// Bold test for the CI log (run 43: Font.Bold is set but the headings draw regular). For the current family, 'DejaVu Sans' and
        /// 'Open Sans', the same sample is measured and drawn in regular and bold, through GDI+ (Graphics.DrawString, GenericTypographic)
        /// and through TextRenderer, on a 300x60 white bitmap. The line gives the width and the count of dark pixels for each. If bold is
        /// drawn, its width and dark count are larger than regular. Never throws.
        /// </summary>
        public static string[] BoldMeasureLines()
        {
            const string sample = "Our Favorite Games";
            string[] families = { Family, "DejaVu Sans", "Open Sans" };
            List<string> lines = new List<string>();
            foreach (string family in families)
            {
                try
                {
                    using (Font regular = new Font(family, 11F, FontStyle.Regular, GraphicsUnit.Point))
                    using (Font bold = new Font(family, 11F, FontStyle.Bold, GraphicsUnit.Point))
                    using (Bitmap probe = new Bitmap(300, 60))
                    using (Graphics g = Graphics.FromImage(probe))
                    {
                        float gdiRegularWidth = g.MeasureString(sample, regular, int.MaxValue, StringFormat.GenericTypographic).Width;
                        float gdiBoldWidth = g.MeasureString(sample, bold, int.MaxValue, StringFormat.GenericTypographic).Width;
                        int gdiRegularDark = GdiDarkPixels(sample, regular);
                        int gdiBoldDark = GdiDarkPixels(sample, bold);
                        int textRegularWidth = TextRenderer.MeasureText(sample, regular).Width;
                        int textBoldWidth = TextRenderer.MeasureText(sample, bold).Width;
                        int textRegularDark = TextDarkPixels(sample, regular);
                        int textBoldDark = TextDarkPixels(sample, bold);
                        lines.Add("FONT-BOLD family=" + family
                            + " gdi-width regular=" + gdiRegularWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)
                            + " bold=" + gdiBoldWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)
                            + " gdi-dark regular=" + gdiRegularDark + " bold=" + gdiBoldDark
                            + " text-width regular=" + textRegularWidth + " bold=" + textBoldWidth
                            + " text-dark regular=" + textRegularDark + " bold=" + textBoldDark);
                    }
                }
                catch (Exception ex)
                {
                    lines.Add("FONT-BOLD family=" + family + " failed " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            return lines.ToArray();
        }

        private static int GdiDarkPixels(string text, Font font)
        {
            using (Bitmap probe = new Bitmap(300, 60))
            using (Graphics g = Graphics.FromImage(probe))
            {
                g.Clear(Color.White);
                g.DrawString(text, font, Brushes.Black, new PointF(2F, 10F), StringFormat.GenericTypographic);
                return CountDark(probe);
            }
        }

        private static int TextDarkPixels(string text, Font font)
        {
            using (Bitmap probe = new Bitmap(300, 60))
            using (Graphics g = Graphics.FromImage(probe))
            {
                g.Clear(Color.White);
                TextRenderer.DrawText(g, text, font, new Point(2, 10), Color.Black, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                return CountDark(probe);
            }
        }

        private static int CountDark(Bitmap bitmap)
        {
            int dark = 0;
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    Color c = bitmap.GetPixel(x, y);
                    if (c.R < 128) dark++;
                }
            }
            return dark;
        }

        /// <summary>One line per label under the root: its text, font family, style and size (for the capture log). Never throws.</summary>
        public static void DescribeLabels(Control root, System.Action<string> write)
        {
            if (root == null || write == null)
            {
                return;
            }

            try
            {
                foreach (Control child in root.Controls)
                {
                    Label label = child as Label;
                    if (label != null)
                    {
                        string text = label.Text ?? string.Empty;
                        if (text.Length > 30) text = text.Substring(0, 30);
                        write("FONT-LABEL text=\"" + text + "\" family=" + label.Font.FontFamily.Name + " style=" + label.Font.Style
                            + " size=" + label.Font.SizeInPoints.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    DescribeLabels(child, write);
                }
            }
            catch (Exception)
            {
                // Diagnostics must never break a capture.
            }
        }

        /// <summary>A font in the chosen family at the given point size (never a pixel size).</summary>
        public static Font Create(float pointSize, FontStyle style)
        {
            return new Font(Family, pointSize, style, GraphicsUnit.Point);
        }

        private static bool InstalledFamily(string name)
        {
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    foreach (FontFamily family in fonts.Families)
                    {
                        if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // No font list (no fontconfig): every name is treated as missing, so the generic face is used.
            }

            return false;
        }
    }
}
