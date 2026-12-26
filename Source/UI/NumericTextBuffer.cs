using System;

namespace Dizzlow.ImpactCue
{
    internal sealed class NumericTextBuffer
    {
        internal string Text = string.Empty;
        internal int Cursor;
        internal int Anchor;
        internal int Start => Math.Min(Cursor, Anchor);
        internal int End => Math.Max(Cursor, Anchor);

        internal void Reset(string text)
        {
            Text = text ?? string.Empty;
            Cursor = Anchor = Text.Length;
        }

        internal void Move(int index, bool extend)
        {
            Cursor = Math.Max(0, Math.Min(Text.Length, index));
            if (!extend) Anchor = Cursor;
        }

        internal void SelectAll() { Anchor = 0; Cursor = Text.Length; }
        internal string Selected => Text.Substring(Start, End - Start);

        internal void Delete(bool backwards)
        {
            if (Cursor != Anchor) { Replace(string.Empty); return; }
            if (backwards && Cursor > 0) Anchor = Cursor - 1;
            else if (!backwards && Cursor < Text.Length) Anchor = Cursor + 1;
            Replace(string.Empty);
        }

        internal bool Insert(string value, bool integer)
        {
            if (string.IsNullOrEmpty(value)) return false;
            value = value.Trim().Replace(',', '.');
            if (value.Length == 0 || Text.Length - (End - Start) + value.Length > 64) return false;
            foreach (var c in value)
            {
                if (c >= '0' && c <= '9') continue;
                if (c == '+' || c == '-') continue;
                if (!integer && (c == '.' || c == 'e' || c == 'E')) continue;
                return false;
            }
            Replace(value);
            return true;
        }

        private void Replace(string value)
        {
            var start = Start;
            Text = Text.Substring(0, start) + value + Text.Substring(End);
            Cursor = Anchor = start + value.Length;
        }
    }
}
