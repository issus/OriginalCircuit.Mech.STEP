using System.Reflection;
using System.Text.RegularExpressions;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>
/// Keeps documentation/templates honest: every full-parameter example builds clean with no
/// assumed values, and every document quotes its examples exactly as they are compiled here.
/// </summary>
public sealed partial class DocumentationTests
{
    public static TheoryData<string> Examples =>
        [.. typeof(DocumentationExamples).GetMethods(BindingFlags.Public | BindingFlags.Static).Select(m => m.Name)];

    [Theory]
    [MemberData(nameof(Examples))]
    public void Full_parameter_examples_build_clean_with_nothing_assumed(string example)
    {
        var model = (ComponentModel)typeof(DocumentationExamples).GetMethod(example)!.Invoke(null, null)!;
        Checks.AssertClean(model, export: false);
        Checks.AssertFillsEnvelope(model);
        UsedDimension[] assumed = [.. model.Report.Dimensions.Where(d => d.Value.Source == Provenance.Assumed)];
        Assert.True(assumed.Length == 0, $"{example} assumed: {string.Join(", ", assumed.Select(d => $"{d.Name} = {d.Used}"))}");
        Checks.AssertUnits(model);
    }

    public static TheoryData<string> Snippets =>
        [.. typeof(DocumentationSnippets).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.ReturnType == typeof(ComponentModel)).Select(m => m.Name)];   // a snippet building a bare Part is tested where it is used

    [Theory]
    [MemberData(nameof(Snippets))]
    public void Snippets_build_clean(string snippet)
    {
        var model = (ComponentModel)typeof(DocumentationSnippets).GetMethod(snippet)!.Invoke(null, null)!;
        Checks.AssertClean(model, export: false);
        Checks.AssertUnits(model);
    }

    [Fact]
    public void Documents_quote_the_examples_exactly()
    {
        string root = RepositoryRoot(), tests = Path.Combine(root, "tests", "OriginalCircuit.Mech.STEP.Components.Tests");
        Dictionary<string, string> compiled = new[] { "DocumentationExamples.cs", "DocumentationSnippets.cs" }
            .SelectMany(f => SourceRegion().Matches(File.ReadAllText(Path.Combine(tests, f))))
            .ToDictionary(m => m.Groups[1].Value, m => Dedent(m.Groups[2].Value));

        var quoted = new HashSet<string>(StringComparer.Ordinal);
        foreach (string doc in Directory.GetFiles(Path.Combine(root, "documentation", "templates"), "*.md"))
        {
            foreach (Match m in DocumentRegion().Matches(File.ReadAllText(doc)))
            {
                string name = m.Groups[1].Value;
                Assert.True(compiled.TryGetValue(name, out string? code), $"{Path.GetFileName(doc)} quotes example {name}, which DocumentationExamples does not define");
                Assert.Equal(code, Dedent(m.Groups[2].Value));
                quoted.Add(name);
            }
        }

        Assert.Empty(compiled.Keys.Except(quoted));
    }

    private static string RepositoryRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "OriginalCircuit.Mech.STEP.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("The repository root (OriginalCircuit.Mech.STEP.slnx) was not found above the test binaries.");
    }

    /// <summary>The lines with their common indentation removed, joined with \n, without trailing blank lines.</summary>
    private static string Dedent(string text)
    {
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        int indent = lines.Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
        return string.Join('\n', lines.Select(l => l.Length >= indent ? l[indent..] : l.TrimStart()).Select(l => l.TrimEnd())).Trim('\n');
    }

    [GeneratedRegex(@"// example: (\w+)\r?\n(.*?)\r?\n[ \t]*// end example", RegexOptions.Singleline)]
    private static partial Regex SourceRegion();

    [GeneratedRegex(@"<!-- example: (\w+) -->\r?\n```csharp\r?\n(.*?)\r?\n```", RegexOptions.Singleline)]
    private static partial Regex DocumentRegion();
}
