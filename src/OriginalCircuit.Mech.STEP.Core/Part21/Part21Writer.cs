using System.Globalization;
using System.Text;

namespace OriginalCircuit.Mech.STEP.Core.Part21;

/// <summary>
/// Serializes entities and values back to Part 21 text. Used for entities that were created or
/// modified through the API; unmodified entities are emitted from their preserved raw text, so
/// only touched entities are reformatted.
/// </summary>
internal static class Part21Writer
{
    /// <summary>Writes <c>#id=KEYWORD(params);</c> (or the complex form) for an entity.</summary>
    public static string WriteEntity(StepEntity entity)
    {
        var sb = new StringBuilder();
        sb.Append('#').Append(entity.Id.ToString(CultureInfo.InvariantCulture)).Append('=');

        if (entity.IsComplex)
        {
            sb.Append('(');
            foreach (StepSimpleRecord record in entity.Records)
            {
                WriteRecord(sb, record);
            }

            sb.Append(')');
        }
        else if (entity.Records.Count > 0)
        {
            WriteRecord(sb, entity.Records[0]);
        }

        sb.Append(';');
        return sb.ToString();
    }

    private static void WriteRecord(StringBuilder sb, StepSimpleRecord record)
    {
        sb.Append(record.Keyword).Append('(');
        WriteValues(sb, record.Parameters);
        sb.Append(')');
    }

    private static void WriteValues(StringBuilder sb, IReadOnlyList<StepValue> values)
    {
        for (int i = 0; i < values.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            WriteValue(sb, values[i]);
        }
    }

    /// <summary>Writes a single value.</summary>
    public static void WriteValue(StringBuilder sb, StepValue value)
    {
        switch (value)
        {
            case StepReference r:
                sb.Append('#').Append(r.Id.ToString(CultureInfo.InvariantCulture));
                break;
            case StepString s:
                sb.Append('\'').Append(s.Raw).Append('\'');
                break;
            case StepInteger n:
                sb.Append(n.Raw);
                break;
            case StepReal d:
                sb.Append(d.Raw);
                break;
            case StepEnumeration e:
                sb.Append('.').Append(e.Name).Append('.');
                break;
            case StepBinary b:
                sb.Append('"').Append(b.Raw).Append('"');
                break;
            case StepList list:
                sb.Append('(');
                WriteValues(sb, list.Items);
                sb.Append(')');
                break;
            case StepTypedValue typed:
                sb.Append(typed.Keyword).Append('(');
                WriteValues(sb, typed.Parameters);
                sb.Append(')');
                break;
            case StepUnset:
                sb.Append('$');
                break;
            case StepRedeclared:
                sb.Append('*');
                break;
        }
    }
}
