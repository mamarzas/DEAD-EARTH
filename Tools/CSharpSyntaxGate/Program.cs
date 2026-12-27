using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

string root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
string assets = Path.Combine(root, "Assets");
string tools = Path.Combine(root, "Tools");
if (!Directory.Exists(assets))
{
    Console.Error.WriteLine("C# syntax gate: Assets directory was not found: " + assets);
    return 2;
}

var sourceFiles = Directory.EnumerateFiles(assets, "*.cs", SearchOption.AllDirectories)
    .Concat(Directory.Exists(tools)
        ? Directory.EnumerateFiles(tools, "*.cs", SearchOption.AllDirectories)
        : Enumerable.Empty<string>())
    .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
        StringComparison.OrdinalIgnoreCase))
    .OrderBy(path => path, StringComparer.Ordinal)
    .ToArray();

if (sourceFiles.Length == 0)
{
    Console.Error.WriteLine("C# syntax gate: no C# source files were found.");
    return 2;
}

var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
int errorCount = 0;

foreach (string file in sourceFiles)
{
    string source = File.ReadAllText(file, Encoding.UTF8);
    SyntaxTree tree = CSharpSyntaxTree.ParseText(source, parseOptions, file);
    foreach (Diagnostic diagnostic in tree.GetDiagnostics())
    {
        if (diagnostic.Severity != DiagnosticSeverity.Error)
            continue;

        Console.Error.WriteLine(diagnostic.ToString());
        errorCount++;
    }
}

if (errorCount > 0)
{
    Console.Error.WriteLine($"C# syntax gate: FAILED — {errorCount} syntax error(s) in {sourceFiles.Length} file(s).");
    return 1;
}

Console.WriteLine($"C# syntax gate: PASS — {sourceFiles.Length} C# file(s) parsed with Roslyn.");
Console.WriteLine("This gate checks syntax only; Unity semantic compilation and API compatibility still require the Unity Editor.");
return 0;
