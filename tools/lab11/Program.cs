using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

if (args.Length != 1 || !Directory.Exists(args[0]))
{
    Console.Error.WriteLine("Usage: ForestDefenders.Lint <C# source directory>");
    return 2;
}

var directory = Path.GetFullPath(args[0]);
var files = Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
    .OrderBy(path => path, StringComparer.Ordinal)
    .ToArray();
if (files.Length == 0)
{
    Console.Error.WriteLine("No C# files found.");
    return 2;
}

var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
foreach (var file in files)
{
    string name = Path.GetRelativePath(directory, file).Replace('\\', '/');
    var source = SourceText.From(File.ReadAllText(file));
    var runtime = CSharpSyntaxTree.ParseText(source);
    var editor = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(
        preprocessorSymbols: new[] { "UNITY_EDITOR" }));
    var syntaxErrors = runtime.GetDiagnostics().Concat(editor.GetDiagnostics())
        .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
        .DistinctBy(diagnostic => (diagnostic.Id, diagnostic.Location.SourceSpan, diagnostic.GetMessage()));
    foreach (var diagnostic in syntaxErrors)
        Report(name, diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1,
            diagnostic.Id, diagnostic.GetMessage());

    bool previousBlank = false;
    for (int index = 0; index < source.Lines.Count; index++)
    {
        var line = source.Lines[index];
        var content = line.ToString();
        if (content.EndsWith(' ') || content.EndsWith('\t'))
            Report(name, index + 1, "FD001", "Remove trailing whitespace.");
        // The empty sentinel after a final line terminator is not a physical blank line.
        if (line.Start == source.Length)
            continue;
        bool blank = string.IsNullOrWhiteSpace(content);
        if (blank && previousBlank)
            Report(name, index + 1, "FD002", "Use one blank line between code sections.");
        previousBlank = blank;
    }

    if (source.Length > 0 && source[source.Length - 1] != '\n')
        Report(name, source.Lines.Count, "FD003", "End the file with a newline.");
}

int violations = counts.Values.Sum();
Console.WriteLine($"Scanned {files.Length} C# files. Findings: {violations}.");
foreach (var (rule, count) in counts)
    Console.WriteLine($"{rule}: {count}");
return violations == 0 ? 0 : 1;

void Report(string file, int line, string rule, string message)
{
    counts[rule] = counts.GetValueOrDefault(rule) + 1;
    Console.WriteLine($"{file}:{line}: {rule}: {message}");
}
