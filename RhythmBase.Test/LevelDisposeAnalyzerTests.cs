using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RhythmBase.Generator;
using System.Collections.Immutable;
using System.Linq;

namespace RhythmBase.Test;

[TestClass]
[DoNotParallelize]
public sealed class LevelDisposeAnalyzerTests
{
	private const string AllEntries = "new LevelReadConfig { ZipProcessingMode = ZipProcessingMode.AllEntries }";
	private const string RootEntriesOnly = "new LevelReadConfig { ZipProcessingMode = ZipProcessingMode.RootEntriesOnly }";

	[TestMethod]
	public async Task UsingDeclarationIsAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"using Level level = Level.FromZip(\"a.rdzip\", {AllEntries});");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task UsingStatementIsAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"using (Level level = Level.FromZip(\"a.rdzip\", {AllEntries})) {{ }}");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task ExplicitDisposeIsAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"var level = Level.FromZip(\"a.rdzip\", {AllEntries}); level.Dispose();");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task DefaultSettingsAreAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			"var level = Level.FromZip(\"a.rdzip\");");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task RootEntriesOnlyIsAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"var level = Level.FromZip(\"a.rdzip\", {RootEntriesOnly});");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task DiscardedExtractedLevelIsReported()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"Level.FromZip(\"a.rdzip\", {AllEntries});");

		Assert.AreEqual(1, diagnostics.Length);
		Assert.AreEqual("RB1001", diagnostics[0].Id);
	}

	[TestMethod]
	public async Task UndisposedLocalIsReported()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"var level = Level.FromZip(\"a.rdzip\", {AllEntries});");

		Assert.AreEqual(1, diagnostics.Length);
		Assert.AreEqual("RB1001", diagnostics[0].Id);
	}

	[TestMethod]
	public async Task LocallyInitializedAllEntriesIsReported()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			"LevelReadConfig settings = new() { ZipProcessingMode = ZipProcessingMode.AllEntries }; var level = Level.FromZip(\"a.rdzip\", settings);");

		Assert.AreEqual(1, diagnostics.Length);
		Assert.AreEqual("RB1001", diagnostics[0].Id);
	}

	[TestMethod]
	public async Task UnknownSettingsReportInfo()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			"LevelReadConfig settings = GetSettings(); var level = Level.FromZip(\"a.rdzip\", settings);",
			extraMembers: "public static LevelReadConfig GetSettings() => new();");

		Assert.AreEqual(1, diagnostics.Length);
		Assert.AreEqual("RB1002", diagnostics[0].Id);
	}

	[TestMethod]
	public async Task AsyncUsingIsAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"using Level level = await Level.FromZipAsync(\"a.rdzip\", {AllEntries});",
			isAsync: true);

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task AsyncUndisposedLocalIsReported()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"var level = await Level.FromZipAsync(\"a.rdzip\", {AllEntries});",
			isAsync: true);

		Assert.AreEqual(1, diagnostics.Length);
		Assert.AreEqual("RB1001", diagnostics[0].Id);
	}

	[TestMethod]
	public async Task AsyncExplicitDisposeIsAccepted()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"var level = await Level.FromZipAsync(\"a.rdzip\", {AllEntries}); level.Dispose();",
			isAsync: true);

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task StreamOverloadIsIgnored()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"Level.FromZip(Stream.Null, {AllEntries});");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task FromFileWithZipExtensionIsReported()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"Level.FromFile(\"a.rdzip\", {AllEntries});");

		Assert.AreEqual(1, diagnostics.Length);
		Assert.AreEqual("RB1001", diagnostics[0].Id);
	}

	[TestMethod]
	public async Task FromFileWithoutZipExtensionIsIgnored()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			$"Level.FromFile(\"a.rdlevel\", {AllEntries});");

		Assert.AreEqual(0, diagnostics.Length);
	}

	[TestMethod]
	public async Task EscapingResultsAreIgnored()
	{
		ImmutableArray<Diagnostic> diagnostics = await GetDiagnosticsAsync(
			"",
			extraMembers: $$"""
		public static Level Load() => Level.FromZip("a.rdzip", {{AllEntries}});
		private static readonly Level Field = Level.FromZip("a.rdzip", {{AllEntries}});
		public static void Consume(Level level) { }
		public static void TestArgument() => Consume(Level.FromZip("a.rdzip", {{AllEntries}}));
""");

		Assert.AreEqual(0, diagnostics.Length);
	}

	private static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(string body, string extraMembers = "", bool isAsync = false)
	{
		string source = $$"""
#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor.Components;

namespace AnalyzerTest
{
	public static class Usage
	{
		public static {{(isAsync ? "async Task" : "void")}} Test()
		{
{{body}}
		}
{{extraMembers}}
	}
}

""" + Stubs;

		CSharpParseOptions parseOptions = new(LanguageVersion.Preview);
		CSharpCompilationOptions compilationOptions = new(
			OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		MetadataReference[] references = new[]
		{
			typeof(object).Assembly.Location,
			typeof(Task).Assembly.Location,
			typeof(Enumerable).Assembly.Location,
			typeof(Stream).Assembly.Location,
			typeof(IDisposable).Assembly.Location,
		}
		.Distinct(StringComparer.OrdinalIgnoreCase)
		.Select(path => MetadataReference.CreateFromFile(path))
		.ToArray();

		CSharpCompilation compilation = CSharpCompilation.Create(
			"AnalyzerTest",
			[CSharpSyntaxTree.ParseText(source, parseOptions)],
			references,
			compilationOptions);
		CompilationWithAnalyzers compilationWithAnalyzers = compilation.WithAnalyzers(
			ImmutableArray.Create<DiagnosticAnalyzer>(new LevelDisposeAnalyzer()));
		return await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync();
	}

	private const string Stubs = """
namespace RhythmBase.Global.Serialization
{
	public enum ZipProcessingMode
	{
		RootEntriesOnly,
		AllEntries,
	}

	public sealed class LevelReadConfig
	{
		public ZipProcessingMode ZipProcessingMode { get; set; }
	}
}

namespace RhythmBase.RhythmDoctor.Components
{
	public sealed class Level : System.IDisposable
	{
		public static Level FromZip(string path, RhythmBase.Global.Serialization.LevelReadConfig? settings = null) => new Level();
		public static Level FromZip(System.IO.Stream stream, RhythmBase.Global.Serialization.LevelReadConfig? settings = null) => new Level();
		public static System.Threading.Tasks.Task<Level> FromZipAsync(string path, RhythmBase.Global.Serialization.LevelReadConfig? settings = null) => System.Threading.Tasks.Task.FromResult(new Level());
		public static Level FromFile(string path, RhythmBase.Global.Serialization.LevelReadConfig? settings = null) => new Level();
		public static System.Threading.Tasks.Task<Level> FromFileAsync(string path, RhythmBase.Global.Serialization.LevelReadConfig? settings = null) => System.Threading.Tasks.Task.FromResult(new Level());
		public void Dispose() { }
	}
}
""";
}
