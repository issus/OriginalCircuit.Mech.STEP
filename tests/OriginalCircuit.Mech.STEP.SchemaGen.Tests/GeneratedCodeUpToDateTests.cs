using OriginalCircuit.Mech.STEP.SchemaGen.Emit;
using OriginalCircuit.Mech.STEP.SchemaGen.Express;

namespace OriginalCircuit.Mech.STEP.SchemaGen.Tests;

/// <summary>
/// Guards that the committed generated Schema code is in sync with the EXPRESS schema and the
/// generator. If this fails, regenerate with:
/// <c>dotnet run --project tools/OriginalCircuit.Mech.STEP.SchemaGen -- schemas/AP214E3_2010.exp --emit src/OriginalCircuit.Mech.STEP.Schema/Generated</c>
/// </summary>
public sealed class GeneratedCodeUpToDateTests
{
    [Theory]
    [InlineData("Enums.g.cs")]
    [InlineData("Entities.g.cs")]
    [InlineData("SchemaRegistry.g.cs")]
    public void Committed_generated_file_matches_a_fresh_generation(string fileName)
    {
        string repoRoot = FindRepoRoot();
        string schemaPath = Path.Combine(repoRoot, "schemas", "AP214E3_2010.exp");
        string committedPath = Path.Combine(repoRoot, "src", "OriginalCircuit.Mech.STEP.Schema", "Generated", fileName);

        ExpressSchema schema = new ExpressParser(File.ReadAllText(schemaPath)).Parse();

        string tempDir = Path.Combine(Path.GetTempPath(), "ocmstep-schemagen-" + Guid.NewGuid().ToString("N"));
        try
        {
            new CSharpEmitter(schema).Emit(tempDir);
            string regenerated = File.ReadAllText(Path.Combine(tempDir, fileName));
            string committed = File.ReadAllText(committedPath);

            Assert.Equal(Normalize(committed), Normalize(regenerated));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static string Normalize(string s) => s.Replace("\r\n", "\n");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "schemas", "AP214E3_2010.exp")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root (schemas/AP214E3_2010.exp).");
    }
}
