using System.Text;

namespace OriginalCircuit.Mech.STEP.Core.Tests;

/// <summary>
/// The golden round-trip test: parse → write → compare must be byte-for-byte identical
/// for every committed fixture. This is the project's defining test and must stay green.
/// </summary>
public sealed class RoundTripTests
{
    [Theory]
    [InlineData("bga-micron-96ball.step")]
    [InlineData("connector-molex-734150963.step")]
    [InlineData("dfn-assembly-ad-dfn12.step")]
    [InlineData("bspline-rational-mallory.step")]
    [InlineData("bspline-simple-keystone.step")]
    [InlineData("connector-sma-amphenol-901-10510-2.step")]
    public void Roundtrip_is_byte_exact(string fixture)
    {
        byte[] original = Fixtures.Bytes(fixture);

        StepFile file = StepFile.ParseBytes(original);
        byte[] written = file.ToBytes();

        AssertBytesEqual(original, written, fixture);
    }

    [Theory]
    [InlineData("bga-micron-96ball.step")]
    [InlineData("connector-molex-734150963.step")]
    [InlineData("dfn-assembly-ad-dfn12.step")]
    public void Parsed_file_has_a_data_section_and_schema(string fixture)
    {
        StepFile file = StepFile.ParseBytes(Fixtures.Bytes(fixture));

        Assert.NotEmpty(file.Entities);
        Assert.NotEmpty(file.Header.SchemaIdentifiers);
        Assert.Contains(file.Header.SchemaIdentifiers, s => s.Contains("AUTOMOTIVE_DESIGN", StringComparison.Ordinal));

        // Every parsed instance is reachable by its id, in O(1).
        StepEntity first = file.Entities[0];
        Assert.Same(first, file.GetEntity(first.Id));
    }

    [Theory]
    [InlineData("bga-micron-96ball.step")]
    [InlineData("connector-molex-734150963.step")]
    [InlineData("dfn-assembly-ad-dfn12.step")]
    public void Roundtrip_via_streams_is_byte_exact(string fixture)
    {
        byte[] original = Fixtures.Bytes(fixture);

        StepFile file;
        using (var input = new MemoryStream(original, writable: false))
        {
            // Exercise the byte path end to end.
            file = StepFile.ParseBytes(input.ToArray());
        }

        using var output = new MemoryStream();
        file.Write(output);
        AssertBytesEqual(original, output.ToArray(), fixture);
    }

    private static void AssertBytesEqual(byte[] expected, byte[] actual, string fixture)
    {
        if (expected.AsSpan().SequenceEqual(actual))
        {
            return;
        }

        int min = Math.Min(expected.Length, actual.Length);
        int diff = 0;
        while (diff < min && expected[diff] == actual[diff])
        {
            diff++;
        }

        string context = DescribeDifference(expected, actual, diff);
        Assert.Fail(
            $"Round-trip mismatch for '{fixture}'. " +
            $"Lengths: expected {expected.Length}, actual {actual.Length}. " +
            $"First difference at byte {diff}.\n{context}");
    }

    private static string DescribeDifference(byte[] expected, byte[] actual, int at)
    {
        const int window = 40;
        int start = Math.Max(0, at - window);
        var sb = new StringBuilder();
        sb.Append("expected: ").AppendLine(Excerpt(expected, start, at, window));
        sb.Append("actual:   ").AppendLine(Excerpt(actual, start, at, window));
        return sb.ToString();
    }

    private static string Excerpt(byte[] data, int start, int at, int window)
    {
        int end = Math.Min(data.Length, at + window);
        var sb = new StringBuilder();
        for (int i = start; i < end; i++)
        {
            if (i == at)
            {
                sb.Append("[>>]");
            }

            byte b = data[i];
            sb.Append(b switch
            {
                (byte)'\r' => "\\r",
                (byte)'\n' => "\\n",
                (byte)'\t' => "\\t",
                >= 0x20 and < 0x7f => ((char)b).ToString(),
                _ => $"\\x{b:x2}",
            });
        }

        return sb.ToString();
    }
}
