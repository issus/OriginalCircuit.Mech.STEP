using System.Globalization;
using System.Text;

namespace OriginalCircuit.Mech.STEP.Build;

/// <summary>
/// Encodes arbitrary .NET strings for a Part 21 string literal. Part 21 strings are restricted to
/// printable ASCII: a backslash is doubled and any character outside U+0020–U+007E is written with
/// the <c>\X2\hhhh…\X0\</c> UTF-16 directive (ISO 10303-21 §6.4.3.3). Apostrophes are left
/// alone: <see cref="Core.StepValue.Text"/> doubles them, and <see cref="Literal"/> produces the
/// complete quoted form for hand-written header text.
/// </summary>
internal static class StepText
{
    public static string Encode(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(value.Length);
        int i = 0;
        while (i < value.Length)
        {
            char c = value[i];
            if (c is >= ' ' and <= '~')
            {
                if (c == '\\')
                {
                    sb.Append('\\');
                }

                sb.Append(c);
                i++;
                continue;
            }

            // A run of non-ASCII code units goes into one \X2\ … \X0\ block.
            sb.Append("\\X2\\");
            while (i < value.Length && value[i] is < ' ' or > '~')
            {
                sb.Append(((int)value[i]).ToString("X4", CultureInfo.InvariantCulture));
                i++;
            }

            sb.Append("\\X0\\");
        }

        return sb.ToString();
    }

    /// <summary>The complete quoted Part 21 literal, e.g. <c>'O''Brien'</c>.</summary>
    public static string Literal(string? value) => "'" + Encode(value).Replace("'", "''", StringComparison.Ordinal) + "'";
}
