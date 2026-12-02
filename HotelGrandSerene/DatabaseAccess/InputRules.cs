// Small reusable rules for text boxes, so every form behaves the same way.
// Right now: PhoneOnly  (digits only, one optional "+" at the very start).

using Guna.UI2.WinForms;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GrandSereneHotel.Common
{
    public static class InputRules
    {
        // Phone / contact number boxes.
        //   * only the digits 0-9 can be typed
        //   * a single "+" is allowed, but only as the FIRST character (+639171234567)
        //   * pasted text is cleaned too (letters, spaces and dashes are removed)
        //   * at most 13 characters: 09171234567 (11) or +639171234567 (13)
        public static void PhoneOnly(Guna2TextBox box)
        {
            box.MaxLength = 13;

            box.KeyPress += (s, e) =>
            {
                char c = e.KeyChar;
                if (char.IsControl(c)) return;                       // Backspace, Ctrl+C, Ctrl+V ...
                if (c >= '0' && c <= '9') return;                    // digits
                if (c == '+' && box.SelectionStart == 0 && !box.Text.StartsWith("+")) return;
                e.Handled = true;                                    // anything else is ignored
            };

            box.TextChanged += (s, e) =>
            {
                string clean = CleanPhone(box.Text);
                if (clean == box.Text) return;
                int caret = box.SelectionStart;
                box.Text = clean;                                    // raises TextChanged once more, then stops
                box.SelectionStart = Math.Min(caret, clean.Length);
            };
        }

        public static string CleanPhone(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '0' && c <= '9') sb.Append(c);
                else if (c == '+' && sb.Length == 0 && i == 0) sb.Append(c);
            }
            return sb.ToString();
        }
    }
}