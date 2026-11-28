using System;
using System.Reflection;
using System.Windows.Forms;

namespace ArisenStudio.Controls
{
    /// <summary>
    /// Option 1 for the light native scrollbars of ListView and TreeView: the inner ScrollBar controls are private fields of the
    /// control, so this finds every ScrollBar-typed field (walking the base classes, declared fields only) and recolours the bar.
    /// UNVERIFIED on Mono 6.12: the field names are not known offline. When no field is found, or the theme engine ignores the
    /// colours, nothing changes and the stock bar stays. Never throws. Returns how many bars were found.
    /// </summary>
    internal static class NativeScrollBarSkin
    {
        public static int TryRecolour(Control control)
        {
            if (control == null)
            {
                return 0;
            }

            int found = 0;

            try
            {
                for (Type type = control.GetType(); type != null && type != typeof(Control); type = type.BaseType)
                {
                    FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    foreach (FieldInfo field in fields)
                    {
                        if (!typeof(ScrollBar).IsAssignableFrom(field.FieldType))
                        {
                            continue;
                        }

                        ScrollBar bar = field.GetValue(control) as ScrollBar;
                        if (bar == null)
                        {
                            continue;
                        }

                        bar.BackColor = OldDarkSkin.Window;
                        bar.ForeColor = OldDarkSkin.ScrollThumb;
                        found++;
                    }
                }
            }
            catch (Exception)
            {
                // A control that hides its fields from reflection keeps the stock bars.
            }

            return found;
        }
    }
}
