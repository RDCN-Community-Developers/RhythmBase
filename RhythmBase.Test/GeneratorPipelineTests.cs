using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RhythmBase.Generator;

namespace RhythmBase.Test;

[TestClass]
public sealed class GeneratorPipelineTests
{
	private const string Stubs = """
		using System;

		namespace RhythmBase
		{
			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
			public sealed class AdapterIdAttribute(string namespaceId) : Attribute { }

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
			public sealed class AdapterRawDataAttribute(Type rawDataType) : Attribute
			{
				public Type? ConfigBaseType { get; set; }
			}

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
			public sealed class AdapterRawDataAttribute<TRawDataType> : Attribute { }

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
			public sealed class AdapterRawDataAttribute<TRawDataType, TConfigBaseType> : Attribute { }

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
			public sealed class JsonConverterIdAttribute(string namespaceId) : Attribute { }

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
			public sealed class EventTypeRegistryAttribute<TInterface, TEnum>(string typeEnumPropertyName) : Attribute
				where TInterface : class
				where TEnum : struct, Enum { }

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
			public sealed class JsonConverterSourceTypeAttribute<TInterface, TEnum>(Type converterBaseType, string typeEnumPropertyName) : Attribute
				where TInterface : class
				where TEnum : struct, Enum { }

			[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
			public sealed class AdapterTypeAttribute<TChart, TLevel, TCalculator, TTickTime, TEnum, TInterface> : Attribute
				where TEnum : struct, Enum { }

			[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
			public sealed class JsonObjectSerializationFallbackAttribute : Attribute { }

			[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
			public sealed class EventTypeFallbackAttribute : Attribute { }
		}

		namespace RhythmBase.Global.Events
		{
			public interface IEvent { }
		}

		namespace RhythmBase.Global.Components
		{
			public interface ILevel { }
		}

		namespace RhythmBase.Global.Serialization
		{
			public class LevelReadConfig { }
		}

		namespace TestAdapter
		{
			public enum EventType { Foo }

			public interface IBaseEvent : RhythmBase.Global.Events.IEvent
			{
				EventType Type { get; }
			}

			public sealed class FooEvent : IBaseEvent
			{
				public EventType Type => EventType.Foo;
			}

			public sealed class Chart { }
			public sealed class Level { }
			public sealed class Calculator { }
			public struct TickTime { }
		}

		""";

	[TestMethod]
	public void ModelOnlyAttributesGenerateModelWithoutJsonArtifacts()
	{
		string attributes = """
			[assembly: RhythmBase.AdapterId("TestAdapter")]
			[assembly: RhythmBase.AdapterRawData(typeof(string))]
			[assembly: RhythmBase.AdapterType<TestAdapter.Chart, TestAdapter.Level, TestAdapter.Calculator, TestAdapter.TickTime, TestAdapter.EventType, TestAdapter.IBaseEvent>]
			[assembly: RhythmBase.EventTypeRegistry<TestAdapter.IBaseEvent, TestAdapter.EventType>("Type")]
			""";
		string[] hintNames = RunGenerator(Stubs, attributes, out string[] sources);

		CollectionAssert.Contains(hintNames, "OtherFiles.TestAdapter.g.cs");
		CollectionAssert.Contains(hintNames, "EventTypeRegistry.TestAdapter.g.cs");
		CollectionAssert.Contains(hintNames, "AdapterRawDataConfig.TestAdapter.g.cs");
		Assert.IsFalse(hintNames.Any(n => n.Contains("FileMainEntryConverter", StringComparison.Ordinal)), "JSON main entry converter should not be generated");
		Assert.IsFalse(hintNames.Any(n => n.Contains("TypeConverterRegistry", StringComparison.Ordinal)), "JSON type converter registry should not be generated");
		Assert.IsFalse(hintNames.Any(n => n.Contains("Upgrader", StringComparison.Ordinal)), "JSON upgrader should not be generated");
		Assert.IsFalse(hintNames.Any(n => n.Contains("EnumConverters", StringComparison.Ordinal)), "JSON enum converters should not be generated");
		Assert.IsFalse(hintNames.Any(n => n.Contains("Differs", StringComparison.Ordinal)), "JSON differs should not be generated");
		string registrySource = sources[Array.IndexOf(hintNames, "EventTypeRegistry.TestAdapter.g.cs")];
		Assert.IsFalse(registrySource.Contains("UnhandledFieldHelper", StringComparison.Ordinal), "JSON unhandled field helper should not be generated");
		string rawConfigSource = sources[Array.IndexOf(hintNames, "AdapterRawDataConfig.TestAdapter.g.cs")];
		Assert.IsTrue(rawConfigSource.Contains("public readonly struct TestAdapterRawData", StringComparison.Ordinal));
		Assert.IsTrue(rawConfigSource.Contains("public string Value { get; }", StringComparison.Ordinal));
		Assert.IsTrue(rawConfigSource.Contains("public class TestAdapterReadConfig : global::RhythmBase.Global.Serialization.LevelReadConfig", StringComparison.Ordinal));
		Assert.IsFalse(rawConfigSource.Contains("object?", StringComparison.Ordinal));
		Assert.IsFalse(rawConfigSource.Contains("RawData<", StringComparison.Ordinal));
	}

	[TestMethod]
	public void GenericAdapterRawDataAttributesAreRecognized()
	{
		string attributes = """
			[assembly: RhythmBase.AdapterId("TestAdapter")]
			[assembly: RhythmBase.AdapterRawData<string, RhythmBase.Global.Serialization.LevelReadConfig>]
			[assembly: RhythmBase.AdapterType<TestAdapter.Chart, TestAdapter.Level, TestAdapter.Calculator, TestAdapter.TickTime, TestAdapter.EventType, TestAdapter.IBaseEvent>]
			[assembly: RhythmBase.EventTypeRegistry<TestAdapter.IBaseEvent, TestAdapter.EventType>("Type")]
			""";
		string[] hintNames = RunGenerator(Stubs, attributes, out string[] sources);

		CollectionAssert.Contains(hintNames, "AdapterRawDataConfig.TestAdapter.g.cs");
		string rawConfigSource = sources[Array.IndexOf(hintNames, "AdapterRawDataConfig.TestAdapter.g.cs")];
		Assert.IsTrue(rawConfigSource.Contains("public string Value { get; }", StringComparison.Ordinal));
		Assert.IsTrue(rawConfigSource.Contains("public class TestAdapterReadConfig : global::RhythmBase.Global.Serialization.LevelReadConfig", StringComparison.Ordinal));
	}

	[TestMethod]
	public void SingleTypeArgumentGenericAdapterRawDataUsesDefaultConfigBase()
	{
		string attributes = """
			[assembly: RhythmBase.AdapterId("TestAdapter")]
			[assembly: RhythmBase.AdapterRawData<string>]
			[assembly: RhythmBase.AdapterType<TestAdapter.Chart, TestAdapter.Level, TestAdapter.Calculator, TestAdapter.TickTime, TestAdapter.EventType, TestAdapter.IBaseEvent>]
			[assembly: RhythmBase.EventTypeRegistry<TestAdapter.IBaseEvent, TestAdapter.EventType>("Type")]
			""";
		string[] hintNames = RunGenerator(Stubs, attributes, out string[] sources);

		CollectionAssert.Contains(hintNames, "AdapterRawDataConfig.TestAdapter.g.cs");
		string rawConfigSource = sources[Array.IndexOf(hintNames, "AdapterRawDataConfig.TestAdapter.g.cs")];
		Assert.IsTrue(rawConfigSource.Contains("public string Value { get; }", StringComparison.Ordinal));
		Assert.IsTrue(rawConfigSource.Contains("public class TestAdapterReadConfig : global::RhythmBase.Global.Serialization.LevelReadConfig", StringComparison.Ordinal));
	}

	[TestMethod]
	public void LegacyJsonConverterIdStillEnablesJsonPipeline()
	{
		string attributes = """
			[assembly: RhythmBase.JsonConverterId("TestLegacy")]
			""";
		string[] hintNames = RunGenerator(Stubs, attributes, out _);

		CollectionAssert.Contains(hintNames, "FileMainEntryConverter.TestLegacy.g.cs");
		CollectionAssert.Contains(hintNames, "TypeConverterRegistry.TestLegacy.g.cs");
		CollectionAssert.Contains(hintNames, "Upgrader.TestLegacy.g.cs");
		CollectionAssert.Contains(hintNames, "EnumConverters.TestLegacy.g.cs");
	}

	private static string[] RunGenerator(string stubs, string attributes, out string[] sources)
	{
		CSharpParseOptions parseOptions = new(LanguageVersion.Preview);
		SyntaxTree stubsTree = CSharpSyntaxTree.ParseText(stubs, parseOptions);
		SyntaxTree attributesTree = CSharpSyntaxTree.ParseText(attributes, parseOptions);
		MetadataReference[] references = new[]
		{
			typeof(object).Assembly.Location,
			typeof(Enumerable).Assembly.Location,
			typeof(Attribute).Assembly.Location,
			typeof(Task).Assembly.Location,
		}.Distinct(StringComparer.OrdinalIgnoreCase)
			.Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
			.ToArray();
		CSharpCompilation compilation = CSharpCompilation.Create(
			"GeneratorTest",
			[stubsTree, attributesTree],
			references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
		GeneratorDriver driver = CSharpGeneratorDriver.Create(new ConverterGenerator());
		driver = driver.RunGenerators(compilation);
		GeneratorDriverRunResult runResult = driver.GetRunResult();
		GeneratorRunResult result = runResult.Results.Single();
		Assert.AreEqual(0, result.Diagnostics.Length, string.Join(Environment.NewLine, result.Diagnostics));
		string[] hintNames = result.GeneratedSources.Select(s => s.HintName).ToArray();
		sources = result.GeneratedSources.Select(s => s.SourceText.ToString()).ToArray();
		return hintNames;
	}
}
