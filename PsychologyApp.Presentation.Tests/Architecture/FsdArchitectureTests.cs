using System.Xml.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace PsychologyApp.Presentation.Tests.Architecture;

public sealed class FsdArchitectureTests
{
    private static readonly string PresentationRoot = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "PsychologyApp.Presentation"));

    private static IEnumerable<string> ReadPresentationReferences(string path) =>
        FindPresentationReferences(File.ReadAllText(path));

    private static IEnumerable<string> FindPresentationReferences(string source) =>
        new string[][] { [], ["ANDROID"], ["IOS"], ["MACCATALYST"] }
            .SelectMany(symbols => CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(preprocessorSymbols: symbols))
                .GetRoot().DescendantNodes()
                .Where(node => node is QualifiedNameSyntax or MemberAccessExpressionSyntax)
                .Where(node => node.Parent is not QualifiedNameSyntax and not MemberAccessExpressionSyntax)
                .Where(node => !node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Any(declaration => declaration.Name.Span.Contains(node.Span)))
                .Select(node => QualifyPresentationReference(node))
                .Where(name => name.StartsWith("PsychologyApp.Presentation.", StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal);

    private static string QualifyPresentationReference(Microsoft.CodeAnalysis.SyntaxNode node)
    {
        string name = string.Concat(node.DescendantTokens().Select(token => token.ValueText));
        if (name.StartsWith("global::", StringComparison.Ordinal))
        {
            return name["global::".Length..];
        }

        int separator = name.IndexOf('.');
        if (separator <= 0 || name[..separator] is not ("App" or "Entities" or "Features" or "Pages" or "Shared" or "Widgets"))
        {
            return name;
        }

        string containingNamespace = string.Join('.', node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse().Select(declaration => string.Concat(declaration.Name.DescendantTokens().Select(token => token.ValueText))));
        return containingNamespace == "PsychologyApp.Presentation" || containingNamespace.StartsWith("PsychologyApp.Presentation.", StringComparison.Ordinal)
            ? "PsychologyApp.Presentation." + name
            : name;
    }

    [Theory]
    [InlineData("global using PsychologyApp.Presentation.Features.Chat;")]
    [InlineData("using Alias = global::PsychologyApp.Presentation.Features.Chat;")]
    [InlineData("private global::PsychologyApp.Presentation.Features.Chat.Controller? _controller;")]
    [InlineData("using Alias = PsychologyApp .\n Presentation . Features . Chat;")]
    [InlineData("#if ANDROID\nusing PsychologyApp.Presentation.Features.Chat;\n#endif")]
    [InlineData("namespace PsychologyApp.Presentation.Shared; using Features.Chat;")]
    [InlineData("namespace PsychologyApp.Presentation { namespace Shared { using Alias = Features.Chat.Controller; } }")]
    public void FsdChecksSeeQualifiedFeatureReferences(string source)
    {
        Assert.Contains(FindPresentationReferences(source), name =>
            name.StartsWith("PsychologyApp.Presentation.Features.Chat", StringComparison.Ordinal));
    }

    [Fact]
    public void FsdChecksIgnoreCommentsStringsAndNamespaceDeclarations()
    {
        Assert.Empty(FindPresentationReferences("""
            namespace PsychologyApp.Presentation.Features.Chat;
            class Example
            {
                // PsychologyApp.Presentation.Features.Chat
                string text = "PsychologyApp.Presentation.Features.Chat";
            }
            """));
    }

    private static readonly string[] ForbiddenSharedImports =
    [
        ".Pages.",
        ".Widgets.",
        ".Features.",
        ".Entities.",
        ".App."
    ];

    private static readonly Dictionary<string, string[]> AllowedFeatureCrossImports = new(StringComparer.Ordinal)
    {
        ["ManageProfile"] = ["ManageJournal", "ManageQuotes", "RunTechniqueSession"],
        ["RunTests"] = ["RunTechniqueSession"],
        ["Chat"] = ["RunTechniqueSession"],
        ["RunTechniqueSession"] = ["Chat"],
    };

    private static readonly Dictionary<string, string[]> AllowedPageCrossImports = new(StringComparer.Ordinal)
    {
        ["ManageProfile"] = ["ManageJournal", "ManageQuotes", "RunTechniqueSession"],
        ["RunTests"] = ["RunTechniqueSession"],
        ["Chat"] = ["RunTechniqueSession"],
    };
    private static readonly string[] CanonicalPageSlices =
    [
        "RunTests",
        "RunTechniqueSession",
        "ManageProfile",
        "ManageJournal",
        "ClinicalCare",
        "ManageQuotes",
        "ReadArticles",
        "SendReviewForm",
        "Onboarding",
        "PlayMusic",
        "Chat"
    ];

    [Fact]
    public void SharedLayer_ShouldNotImportUpperLayers()
    {
        IEnumerable<string> violations = ScanCsFilesUnder("Shared")
            .SelectMany(file => ReadViolations(file, ForbiddenSharedImports, excludeLibNavigationPort: true));

        Assert.True(
            !violations.Any(),
            "Shared layer must not import pages/widgets/features/entities/app slices:\n"
            + string.Join("\n", violations.Take(30)));
    }

    [Fact]
    public void SharedXaml_ShouldNotImportUpperLayers()
    {
        const string clrPrefix = "clr-namespace:";
        var violations = Directory.EnumerateFiles(Path.Combine(PresentationRoot, "Shared"), "*.xaml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Descendants().Attributes()
                .Where(attribute => attribute.IsNamespaceDeclaration && attribute.Value.StartsWith(clrPrefix, StringComparison.Ordinal))
                .Select(attribute => attribute.Value[clrPrefix.Length..].Split(';')[0])
                .Where(ns => ns.StartsWith("PsychologyApp.Presentation.", StringComparison.Ordinal)
                    && ForbiddenSharedImports.Any(marker => (ns + ".").Contains(marker, StringComparison.Ordinal)))
                .Select(ns => $"{Path.GetRelativePath(PresentationRoot, file)}: {ns}"))
            .ToArray();

        Assert.True(violations.Length == 0, "Shared XAML must not import upper layers:" + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void SharedLayer_ShouldNotContainFeatureSpecificFolders()
    {
        string[] forbidden = ["Practice"];
        List<string> found = [];
        foreach (string folder in forbidden)
        {
            string path = Path.Combine(PresentationRoot, "Shared", folder);
            if (Directory.Exists(path))
            {
                found.Add(path);
            }
        }

        Assert.True(found.Count == 0, "Remove feature-specific folders from Shared: " + string.Join(", ", found));
    }

    [Fact]
    public void FeatureSlices_ShouldNotImportOtherFeatureSlices()
    {
        Dictionary<string, string> featureFiles = ScanCsFilesUnder("Features")
            .ToDictionary(path => path, GetFeatureSliceName);

        List<string> violations = [];
        foreach ((string file, string slice) in featureFiles)
        {
            foreach (string ns in ReadPresentationReferences(file))
            {
                if (!ns.StartsWith("PsychologyApp.Presentation.Features.", StringComparison.Ordinal))
                {
                    continue;
                }

                string importedSlice = ns.Split('.')[3];
                if (string.Equals(importedSlice, slice, StringComparison.Ordinal))
                {
                    continue;
                }

                if (IsAllowedCrossImport(AllowedFeatureCrossImports, slice, importedSlice))
                {
                    continue;
                }

                violations.Add($"{file}: {ns}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Cross-feature imports are forbidden:\n" + string.Join("\n", violations.Take(30)));
    }

    [Fact]
    public void PageFolders_ShouldLiveUnderCanonicalFeatureSlices()
    {
        string pagesRoot = Path.Combine(PresentationRoot, "Pages");
        List<string> violations = [];

        foreach (string directory in Directory.GetDirectories(pagesRoot))
        {
            string slice = Path.GetFileName(directory);
            if (!CanonicalPageSlices.Contains(slice, StringComparer.Ordinal))
            {
                violations.Add($"Unexpected top-level Pages folder: {slice}");
                continue;
            }

            if (string.Equals(slice, "Onboarding", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string pageFolder in Directory.GetDirectories(directory))
            {
                foreach (string nested in Directory.GetDirectories(pageFolder))
                {
                    string nestedName = Path.GetFileName(nested);
                    if (!string.Equals(nestedName, "Index", StringComparison.Ordinal)
                        && !string.Equals(nestedName, "SubViewModels", StringComparison.Ordinal))
                    {
                        violations.Add($"Page folder may only contain an Index subfolder: {slice}/{Path.GetFileName(pageFolder)}/{nestedName}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }

    [Fact]
    public void PageSlices_ShouldNotImportOtherFeatureSlices()
    {
        List<string> violations = [];
        foreach (string file in ScanCsFilesUnder("Pages"))
        {
            string slice = GetPageSliceName(file);
            if (string.IsNullOrWhiteSpace(slice))
            {
                continue;
            }

            foreach (string ns in ReadPresentationReferences(file))
            {
                if (!ns.StartsWith("PsychologyApp.Presentation.Features.", StringComparison.Ordinal))
                {
                    continue;
                }

                string importedSlice = ns.Split('.')[3];
                if (string.Equals(importedSlice, slice, StringComparison.Ordinal))
                {
                    continue;
                }

                if (IsAllowedCrossImport(AllowedPageCrossImports, slice, importedSlice))
                {
                    continue;
                }

                violations.Add($"{file}: {ns}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Pages must not import other feature slices:\n" + string.Join("\n", violations.Take(30)));
    }

    [Fact]
    public void CanonicalSliceFolders_ShouldExist()
    {
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "Pages")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "Widgets")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "Entities")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "Features")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "Shared", "Lib")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "App", "Routes")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "App", "Providers")));
        Assert.True(Directory.Exists(Path.Combine(PresentationRoot, "App", "DependencyInjection")));
    }

    [Fact]
    public void FeatureSlices_ShouldExposePublicApiEntryPoint()
    {
        string[] activeSlices = Directory.GetDirectories(Path.Combine(PresentationRoot, "Features"))
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToArray();

        List<string> missing = [];
        foreach (string slice in activeSlices)
        {
            string publicApi = Path.Combine(PresentationRoot, "Features", slice, "Index", $"{slice}PublicApi.cs");
            if (!File.Exists(publicApi))
            {
                missing.Add(slice);
            }
        }

        Assert.True(missing.Count == 0, "Each feature slice needs Index/{Slice}PublicApi.cs: " + string.Join(", ", missing));
    }

    [Fact]
    public void AppProviders_ShouldNotUseLegacyNames()
    {
        IEnumerable<string> legacyFiles = Directory
            .EnumerateFiles(Path.Combine(PresentationRoot, "App", "Providers"), "*.cs", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => name.StartsWith("Legacy", StringComparison.Ordinal));

        Assert.True(!legacyFiles.Any(), "Remove legacy provider files: " + string.Join(", ", legacyFiles));
    }

    [Fact]
    public void GlobalUsings_ShouldNotImportFeatureSlices()
    {
        string globalUsingsPath = Path.Combine(PresentationRoot, "GlobalUsings.cs");
        Assert.True(File.Exists(globalUsingsPath), "GlobalUsings.cs is missing.");

        string[] violations = ReadPresentationReferences(globalUsingsPath)
            .Where(name => name.StartsWith("PsychologyApp.Presentation.Features.", StringComparison.Ordinal)
                || string.Equals(name, "PsychologyApp.Presentation.App", StringComparison.Ordinal))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "GlobalUsings must not import feature slices or App root namespace:\n"
            + string.Join("\n", violations));
    }

    [Fact]
    public void SharedLayer_ShouldNotReferenceAppNamespace()
    {
        List<string> violations = [];
        foreach (string file in ScanCsFilesUnder("Shared"))
        {
            foreach (string ns in ReadPresentationReferences(file))
            {
                if (ns.StartsWith("PsychologyApp.Presentation.App", StringComparison.Ordinal)
                    && !ns.StartsWith("PsychologyApp.Presentation.App.Routes", StringComparison.Ordinal))
                {
                    violations.Add($"{file}: {ns}");
                }
            }

            string content = File.ReadAllText(file);
            if (content.Contains("AppShell", StringComparison.Ordinal))
            {
                violations.Add($"{file}: references AppShell");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Shared must not reference App namespace or AppShell:\n" + string.Join("\n", violations.Take(30)));
    }

    [Fact]
    public void Presentation_ShouldNotReferenceInfrastructure()
    {
        List<string> violations = [];
        foreach (string file in Directory.EnumerateFiles(PresentationRoot, "*.cs", SearchOption.AllDirectories)
                     .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                     .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
        {
            foreach (string line in File.ReadLines(file))
            {
                if (line.Contains("PsychologyApp.Infrastructure", StringComparison.Ordinal))
                {
                    violations.Add($"{file}: {line.Trim()}");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "Presentation must not reference Infrastructure:\n" + string.Join("\n", violations.Take(30)));
    }

    private static IEnumerable<string> ScanCsFilesUnder(string relativeFolder) =>
        Directory.EnumerateFiles(Path.Combine(PresentationRoot, relativeFolder), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static string GetFeatureSliceName(string filePath)
    {
        string relative = Path.GetRelativePath(Path.Combine(PresentationRoot, "Features"), filePath);
        return relative.Split(Path.DirectorySeparatorChar)[0];
    }

    private static string GetPageSliceName(string filePath)
    {
        string relative = Path.GetRelativePath(Path.Combine(PresentationRoot, "Pages"), filePath);
        string[] parts = relative.Split(Path.DirectorySeparatorChar);
        if (parts.Length < 2)
        {
            return parts[0];
        }

        return parts[0];
    }

    private static bool IsAllowedCrossImport(
        Dictionary<string, string[]> allowlist,
        string sourceSlice,
        string importedSlice) =>
        allowlist.TryGetValue(sourceSlice, out string[]? allowed)
        && allowed.Contains(importedSlice, StringComparer.Ordinal);

    private static IEnumerable<string> ReadViolations(
        string filePath,
        string[] forbiddenMarkers,
        bool excludeLibNavigationPort)
    {
        foreach (string ns in ReadPresentationReferences(filePath))
        {
            if (!ns.StartsWith("PsychologyApp.Presentation.", StringComparison.Ordinal))
            {
                continue;
            }

            if (excludeLibNavigationPort
                && ns.StartsWith("PsychologyApp.Presentation.Shared.Lib.", StringComparison.Ordinal))
            {
                continue;
            }

            if (forbiddenMarkers.Any(marker => (ns + ".").Contains(marker, StringComparison.Ordinal)))
            {
                yield return $"{filePath}: {ns}";
            }
        }
    }
}
