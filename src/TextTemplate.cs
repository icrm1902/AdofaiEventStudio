using System;
using System.Globalization;
using System.Text;

namespace AdofaiEventStudio
{
    /// <summary>
    /// Expands the first N active [expression] placeholders in a text value.
    /// Backslash escapes are resolved in the same single pass: \[ and \]
    /// produce literal brackets, \\ produces a literal backslash. Any other
    /// backslash sequence is preserved unchanged.
    /// </summary>
    internal static class TextTemplate
    {
        internal static string Expand(string text, int index, int total, int readCount)
        {
            if (readCount <= 0)
                return text;

            string source = text.Trim();
            StringBuilder result = new StringBuilder();
            int position = 0;
            int processed = 0;
            bool scanning = true;

            while (position < source.Length)
            {
                char current = source[position];
                if (current == '\\' && position + 1 < source.Length &&
                    IsEscapable(source[position + 1]))
                {
                    result.Append(source[position + 1]);
                    position += 2;
                    continue;
                }

                if (!scanning || processed >= readCount || current != '[')
                {
                    result.Append(current);
                    position++;
                    continue;
                }

                // Find this placeholder's closing bracket. Escaped brackets
                // are ordinary characters of the expression, not delimiters.
                StringBuilder expressionBuilder = new StringBuilder();
                int close = -1;
                int cursor = position + 1;
                while (cursor < source.Length)
                {
                    char inner = source[cursor];
                    if (inner == '\\' && cursor + 1 < source.Length &&
                        IsEscapable(source[cursor + 1]))
                    {
                        expressionBuilder.Append(source[cursor + 1]);
                        cursor += 2;
                        continue;
                    }
                    if (inner == ']')
                    {
                        close = cursor;
                        break;
                    }
                    expressionBuilder.Append(inner);
                    cursor++;
                }

                if (close < 0 || expressionBuilder.Length == 0)
                {
                    // Preserve the old behaviour: an empty or unterminated
                    // placeholder ends further placeholder processing.
                    scanning = false;
                    result.Append(current);
                    position++;
                    continue;
                }

                string expression = expressionBuilder.ToString();
                int start;
                if (int.TryParse(
                    expression,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out start))
                {
                    result.Append((start + index).ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    double value = NumericExpression.Evaluate(
                        expression,
                        index,
                        total,
                        0);
                    result.Append(FormatNumber(value));
                }

                position = close + 1;
                processed++;
            }

            return result.ToString();
        }

        private static bool IsEscapable(char value)
        {
            return value == '[' || value == ']' || value == '\\';
        }

        private static string FormatNumber(double value)
        {
            double integral = Math.Truncate(value);
            if (Math.Abs(value - integral) < 0.0000001)
                return ((long)integral).ToString(CultureInfo.InvariantCulture);
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }
    }
}
