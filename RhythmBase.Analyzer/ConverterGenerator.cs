using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text;

// 这坨写得太史了

namespace RhythmBase.Generator;

[Generator(LanguageNames.CSharp)]
public partial class ConverterGenerator : IIncrementalGenerator
{
	private static readonly DiagnosticDescriptor InvalidConverterRegistrationRule = new(
		"RD0001",
		"Invalid converter registration",
		"Converter '{0}' has invalid RDJsonConverterFor registration: {1}",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 重复注册同一目标类型的转换器
	private static readonly DiagnosticDescriptor DuplicateConverterRegistrationRule = new(
		"RD0002",
		"Duplicate converter registration",
		"Target type '{0}' is registered by multiple converters: {1}",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 类型不是枚举
	private static readonly DiagnosticDescriptor InvalidEnumTypeRule = new(
		"RD0003",
		"Invalid enum type",
		"Type '{0}' is not an enum type",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 表示类型的属性需要初始值
	private static readonly DiagnosticDescriptor MissingEnumInitializerRule = new(
		"RD0004",
		"Missing enum initializer",
		"Property '{0}' in type '{1}' must have an initializer with an enum member value",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 需要一个用于回退的数据模型
	private static readonly DiagnosticDescriptor MissingFallbackModelRule = new(
		"RD0005",
		"Missing fallback model",
		"Converter '{0}' must have a fallback model for unknown types, but no suitable type was found",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 回退数据模型必须具有无参构造函数
	private static readonly DiagnosticDescriptor FallbackModelMissingParameterlessCtorRule = new(
		"RD0006",
		"Fallback model missing parameterless constructor",
		"Fallback model '{0}' for converter '{1}' must have an accessible parameterless constructor",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 回退数据模型只能有 1 个
	private static readonly DiagnosticDescriptor MultipleFallbackModelsRule = new(
		"RD0007",
		"Multiple fallback models",
		"Converter '{0}' has multiple fallback models: {1}",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 需要为合法的命名空间名
	private static readonly DiagnosticDescriptor InvalidNamespaceIdRule = new(
		"RD0008",
		"Invalid namespace ID",
		"Namespace ID '{0}' is invalid. It must be a non-empty string consisting of letters, digits, or underscores.",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 类型没有注册 Attribute
	private static readonly DiagnosticDescriptor MissingTypeRegistrationRule = new(
		"RD0009",
		"Missing type registration",
		"Type '{0}' does not have a valid RhythmBase.JsonObjectSerializableAttribute or RhythmBase.JsonObjectHasSerializerAttribute registration",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 父类型的转换器不是泛型类型
	private static readonly DiagnosticDescriptor NonGenericBaseConverterRule = new(
		"RD0010",
		"Non-generic base converter",
		"Base converter '{0}' for converter '{1}' must be a generic type with one type parameter",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 泛型类必须指定自定义转换器
	private static readonly DiagnosticDescriptor GenericTypeMissingConverterRule = new(
		"RD0011",
		"Generic type missing converter",
		"Generic type '{0}' must specify a custom converter using RhythmBase.JsonObjectHasSerializerAttribute",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	// 泛型成员转换器的基类必须是非泛型
	private static readonly DiagnosticDescriptor GenericConverterBaseMustBeNonGenericRule = new(
		"RD0012",
		"Generic converter base must be non-generic",
		"Base converter '{0}' for generic converter '{1}' must be a non-generic type",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	private static readonly DiagnosticDescriptor ConflictingAdapterIdRule = new(
		"RD0013",
		"Conflicting adapter IDs",
		"AdapterIdAttribute value '{0}' conflicts with JsonConverterIdAttribute value '{1}'",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	private static readonly DiagnosticDescriptor InvalidAdapterRawDataRule = new(
		"RD0014",
		"Invalid adapter raw data registration",
		"AdapterRawDataAttribute is invalid: {0}",
		"RhythmBase.Generator",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);
	private static ISymbol? GetEnumInitializerValue(IPropertySymbol propertySymbol, Compilation compilation)
	{
		var syntaxRefs = propertySymbol.DeclaringSyntaxReferences;
		if (syntaxRefs.Length == 0) return null;
		var syntax = syntaxRefs[0].GetSyntax() as PropertyDeclarationSyntax;
		if (syntax == null) return null;
		var model = compilation.GetSemanticModel(syntax.SyntaxTree);
		MemberAccessExpressionSyntax memSyntax;
		if (syntax.ExpressionBody?.Expression is MemberAccessExpressionSyntax memberAccess)
			memSyntax = memberAccess;
		else if (syntax.Initializer?.Value is MemberAccessExpressionSyntax initAccess)
			memSyntax = initAccess;
		else return null;
		return compilation.GetSemanticModel(memSyntax.SyntaxTree).GetSymbolInfo(memSyntax).Symbol;
	}
	public struct PropertyGenerateConverterInfo
	{
		public IPropertySymbol Property;
	}
	public interface IClassGen
	{
		public INamedTypeSymbol ICGClassType { get; }
	}
	public struct ClassGenCvtrInfo : IClassGen
	{
		public INamedTypeSymbol ClassType;
		public ISymbol ClassTypeEnum;
		public PropertyGenerateConverterInfo[] Properties;
		public INamedTypeSymbol ICGClassType => ClassType;
	}
	public struct ClassRefConverterInfo : IClassGen
	{
		public INamedTypeSymbol ClassType;
		public ISymbol? ClassTypeEnum;
		public INamedTypeSymbol ConverterType;
		public INamedTypeSymbol ICGClassType => ClassType;
	}
	public struct ClassNoInfo : IClassGen
	{
		public INamedTypeSymbol ClassType;
		public INamedTypeSymbol ICGClassType => ClassType;
	}
	public struct ClassGenAttr
	{
		public INamedTypeSymbol RootType;
		public INamedTypeSymbol EnumType;
		public INamedTypeSymbol RootConverterType;
		public string TypePropertyName;
	}
	List<Exception> exceptions = [];
	private static readonly Lazy<Dictionary<string, string>> _embeddedTemplates = new(LoadEmbeddedTemplates);

	private static Dictionary<string, string> LoadEmbeddedTemplates()
	{
		Dictionary<string, string> dict = [with(StringComparer.Ordinal)];
		System.Reflection.Assembly asm = typeof(ConverterGenerator).Assembly;
		foreach (string name in asm.GetManifestResourceNames())
		{
			int idx = name.LastIndexOf("_g_", StringComparison.Ordinal);
			if (idx < 0) continue;
			string file = name.Substring(idx);
			if (!IsTemplateFile(file)) continue;
			using var stream = asm.GetManifestResourceStream(name);
			if (stream == null) continue;
			using var reader = new StreamReader(stream);
			dict[Path.GetFileNameWithoutExtension(file)] = reader.ReadToEnd();
		}
		return dict;
	}

	private static bool IsTemplateFile(string path)
	{
		string name = Path.GetFileName(path);
		return name.StartsWith("_g_", StringComparison.Ordinal) && name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
	}

	private static string RenderTemplate(string template, params (string Key, string? Value)[] replacements)
	{
		StringBuilder sb = new(template);
		foreach (var (key, value) in replacements.OrderByDescending(i => i.Key.Length))
			sb.Replace("_g_" + key + "_", value ?? "");
		return sb.ToString();
	}

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		IncrementalValueProvider<Dictionary<string, string>> templates = context.AdditionalTextsProvider
			.Where(static text => IsTemplateFile(text.Path))
			.Select(static (text, ct) => new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(text.Path), text.GetText(ct)?.ToString() ?? ""))
			.Collect()
			.Select(static (pairs, ct) =>
			{
				Dictionary<string, string> dict = new(_embeddedTemplates.Value, StringComparer.Ordinal);
				foreach (var pair in pairs)
					dict[pair.Key] = pair.Value;
				return dict;
			});
		IncrementalValueProvider<(string?, List<Diagnostic>)> registryInfo = context.CompilationProvider
				.Select((compilation, ct) =>
		{
			List<Diagnostic> diagnostics = [];
			try
			{
				var adapterIdType = compilation.GetTypeByMetadataName(AdapterIdAttrName);
				var legacyIdType = compilation.GetTypeByMetadataName(JsonConverterIdAttrName);
				if (adapterIdType == null && legacyIdType == null) return (default(string?), diagnostics);
				static bool IsValidNamespaceId(string? id)
				{
					return id is { Length: > 0 } value
							&& value[0] is not '.'
							&& !char.IsDigit(value[0])
							&& value.All(c => char.IsLetterOrDigit(c) || c is '_' or '.');
				}
				string? adapterId = null;
				string? legacyId = null;
				Location? adapterLocation = null;
				Location? legacyLocation = null;
				AttributeData? adapterAttr = null;
				AttributeData? legacyAttr = null;
				foreach (var attr in compilation.Assembly.GetAttributes())
				{
					if (adapterIdType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, adapterIdType))
					{
						adapterId = attr.ConstructorArguments[0].Value as string ?? "";
						adapterLocation = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation();
						adapterAttr = attr;
					}
					else if (legacyIdType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, legacyIdType))
					{
						legacyId = attr.ConstructorArguments[0].Value as string ?? "";
						legacyLocation = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation();
						legacyAttr = attr;
					}
				}
				string? namespaceId = adapterId ?? legacyId;
				if (adapterId is not null && legacyId is not null && adapterId != legacyId)
				{
					diagnostics.Add(Diagnostic.Create(ConflictingAdapterIdRule, adapterLocation ?? legacyLocation, adapterId, legacyId));
				}
				if (namespaceId is null) return (default(string?), diagnostics);
				if (!IsValidNamespaceId(namespaceId))
				{
					diagnostics.Add(Diagnostic.Create(InvalidNamespaceIdRule, adapterLocation ?? legacyLocation, namespaceId));
				}
				_ = adapterAttr ?? legacyAttr;
				return (namespaceId, diagnostics);
			}
			catch (Exception ex)
			{
				exceptions.Add(ex);
			}
			return (default(string?), diagnostics);
		});
		var classEnumAttrPairInfo = context.CompilationProvider
			.Select((compilation, ct) =>
			{
				var attrType = compilation.GetTypeByMetadataName(JsonConverterSourceTypeAttrName);
				var nonGenericAttrType = compilation.GetTypeByMetadataName(JsonConverterSourceTypeNonGenericAttrName);
				if (attrType == null && nonGenericAttrType == null) return default;
				var assembly = compilation.Assembly;
				List<ClassGenAttr> types = [];
				List<Diagnostic> diagnostics = [];
				foreach (var attr in assembly.GetAttributes())
				{
					INamedTypeSymbol? type;
					INamedTypeSymbol? enumType;
					INamedTypeSymbol? converterBaseType;
					string? enumPropertyName;
					if (attrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, attrType))
					{
						if (attr.AttributeClass?.TypeArguments is not { Length: 2 } typeArgs) continue;
						var args = attr.ConstructorArguments;
						type = typeArgs[0] as INamedTypeSymbol;
						enumType = typeArgs[1] as INamedTypeSymbol;
						converterBaseType = args[0].Value as INamedTypeSymbol;
						enumPropertyName = args[1].Value as string;
					}
					else if (nonGenericAttrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, nonGenericAttrType))
					{
						var args = attr.ConstructorArguments;
						if (args.Length != 4) continue;
						type = args[0].Value as INamedTypeSymbol;
						enumType = args[1].Value as INamedTypeSymbol;
						converterBaseType = args[2].Value as INamedTypeSymbol;
						enumPropertyName = args[3].Value as string;
					}
					else
					{
						continue;
					}
					if (type is null) continue;
					if (enumType is null || enumType.TypeKind != TypeKind.Enum)
					{
						diagnostics.Add(Diagnostic.Create(InvalidEnumTypeRule, type.Locations.FirstOrDefault(), enumType?.ToString() ?? "null"));
						continue;
					}
					if (converterBaseType is null) continue;
					if (enumPropertyName is null) continue;
					types.Add(new()
					{
						RootType = type,
						EnumType = enumType,
						RootConverterType = converterBaseType,
						TypePropertyName = enumPropertyName,
					});
				}
				return (compilation, types.ToArray(), diagnostics);
			});
		var eventRegistryModelSourceInfo = context.CompilationProvider
			.Select((compilation, ct) =>
			{
				var attrType = compilation.GetTypeByMetadataName(EventTypeRegistryAttrName);
				var nonGenericAttrType = compilation.GetTypeByMetadataName(EventTypeRegistryNonGenericAttrName);
				List<ClassGenAttr> types = [];
				List<Diagnostic> diagnostics = [];
				if (attrType == null && nonGenericAttrType == null)
					return (compilation, types.ToArray(), diagnostics);
				foreach (var attr in compilation.Assembly.GetAttributes())
				{
					INamedTypeSymbol? type;
					INamedTypeSymbol? enumType;
					string? enumPropertyName;
					if (attrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, attrType))
					{
						if (attr.AttributeClass?.TypeArguments is not { Length: 2 } typeArgs) continue;
						type = typeArgs[0] as INamedTypeSymbol;
						enumType = typeArgs[1] as INamedTypeSymbol;
						enumPropertyName = attr.ConstructorArguments[0].Value as string;
					}
					else if (nonGenericAttrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, nonGenericAttrType))
					{
						var args = attr.ConstructorArguments;
						if (args.Length != 3) continue;
						type = args[0].Value as INamedTypeSymbol;
						enumType = args[1].Value as INamedTypeSymbol;
						enumPropertyName = args[2].Value as string;
					}
					else
					{
						continue;
					}
					if (type is null) continue;
					if (enumType is null || enumType.TypeKind != TypeKind.Enum)
					{
						diagnostics.Add(Diagnostic.Create(InvalidEnumTypeRule, type.Locations.FirstOrDefault(), enumType?.ToString() ?? "null"));
						continue;
					}
					if (enumPropertyName is null) continue;
					types.Add(new()
					{
						RootType = type,
						EnumType = enumType,
						RootConverterType = null!,
						TypePropertyName = enumPropertyName,
					});
				}
				return (compilation, types.ToArray(), diagnostics);
			});
		var allEventSourceInfo = eventRegistryModelSourceInfo.Combine(classEnumAttrPairInfo)
			.Select((input, ct) =>
			{
				var (modelSources, legacySources) = input;
				Compilation compilation = modelSources.Item1 ?? legacySources.Item1;
				List<ClassGenAttr> types = [];
				void AddIfMissing(ClassGenAttr candidate)
				{
					if (!types.Any(t =>
						SymbolEqualityComparer.Default.Equals(t.RootType, candidate.RootType) &&
						SymbolEqualityComparer.Default.Equals(t.EnumType, candidate.EnumType)))
						types.Add(candidate);
				}
				foreach (var t in modelSources.Item2 ?? []) AddIfMissing(t);
				foreach (var t in legacySources.Item2 ?? []) AddIfMissing(t);
				List<Diagnostic> diagnostics = [.. (modelSources.Item3 ?? []), .. (legacySources.Item3 ?? [])];
				return (compilation, types.ToArray(), diagnostics);
			});
		var adapterRawDataInfo = context.CompilationProvider
			.Select((compilation, ct) =>
			{
				List<Diagnostic> diagnostics = [];
				try
				{
					var attrType = compilation.GetTypeByMetadataName(AdapterRawDataAttrName);
					var attrType1 = compilation.GetTypeByMetadataName(AdapterRawDataGenericAttrName);
					var attrType2 = compilation.GetTypeByMetadataName(AdapterRawDataGeneric2AttrName);
					if (attrType == null && attrType1 == null && attrType2 == null)
						return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: (string?)null, Diagnostics: diagnostics);
					var defaultConfigBase = compilation.GetTypeByMetadataName("RhythmBase.Global.Serialization.LevelReadConfig");
					var levelReadConfigSymbol = defaultConfigBase;
					int registrationCount = 0;
					foreach (var attr in compilation.Assembly.GetAttributes())
					{
						bool isNonGeneric = attrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, attrType);
						bool isGeneric1 = attrType1 != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, attrType1);
						bool isGeneric2 = attrType2 != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, attrType2);
						if (!isNonGeneric && !isGeneric1 && !isGeneric2)
							continue;
						registrationCount++;
						Location? location = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation();
						if (registrationCount > 1)
						{
							diagnostics.Add(Diagnostic.Create(InvalidAdapterRawDataRule, location, "only one AdapterRawData registration is allowed per assembly"));
							return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: (string?)null, Diagnostics: diagnostics);
						}
						ITypeSymbol? rawType;
						ITypeSymbol? configBaseTypeArg = null;
						string? format = null;
						if (isNonGeneric)
						{
							rawType = attr.ConstructorArguments.Length > 0 ? attr.ConstructorArguments[0].Value as ITypeSymbol : null;
							foreach (var named in attr.NamedArguments)
							{
								if (named.Key == "ConfigBaseType")
									configBaseTypeArg = named.Value.Value as ITypeSymbol;
								else if (named.Key == "Format")
									format = named.Value.Value as string;
							}
						}
						else if (isGeneric1)
						{
							rawType = attr.AttributeClass?.TypeArguments is { Length: 1 } typeArgs1 ? typeArgs1[0] : null;
							foreach (var named in attr.NamedArguments)
								if (named.Key == "Format")
									format = named.Value.Value as string;
						}
						else
						{
							if (attr.AttributeClass?.TypeArguments is { Length: 2 } typeArgs2)
							{
								rawType = typeArgs2[0];
								configBaseTypeArg = typeArgs2[1];
							}
							else
							{
								rawType = null;
							}
							foreach (var named in attr.NamedArguments)
								if (named.Key == "Format")
									format = named.Value.Value as string;
						}
						if (rawType is null || rawType.TypeKind == TypeKind.Error)
						{
							diagnostics.Add(Diagnostic.Create(InvalidAdapterRawDataRule, location, "rawDataType must be a valid type"));
							return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: (string?)null, Diagnostics: diagnostics);
						}
						INamedTypeSymbol? configBase = defaultConfigBase;
						if (configBaseTypeArg is not null)
						{
							if (configBaseTypeArg is not INamedTypeSymbol configBaseNamed)
							{
								diagnostics.Add(Diagnostic.Create(InvalidAdapterRawDataRule, location, "ConfigBaseType must be a named type"));
								return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: format, Diagnostics: diagnostics);
							}
							configBase = configBaseNamed;
							if (levelReadConfigSymbol is not null && !IsDerivedFrom(configBaseNamed, levelReadConfigSymbol))
							{
								diagnostics.Add(Diagnostic.Create(InvalidAdapterRawDataRule, location, $"ConfigBaseType '{configBaseNamed}' must derive from LevelReadConfig"));
								return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: format, Diagnostics: diagnostics);
							}
						}
						if (configBase is null)
						{
							diagnostics.Add(Diagnostic.Create(InvalidAdapterRawDataRule, location, "LevelReadConfig could not be resolved"));
							return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: format, Diagnostics: diagnostics);
						}
						return (RawType: rawType, ConfigBaseType: configBase, Format: format, Diagnostics: diagnostics);
					}
				}
				catch (Exception ex)
				{
					exceptions.Add(ex);
				}
				return (RawType: (ITypeSymbol?)null, ConfigBaseType: (INamedTypeSymbol?)null, Format: (string?)null, Diagnostics: diagnostics);
			});
		var jsonGenerationEnabledInfo = context.CompilationProvider
			.Select((compilation, ct) =>
			{
				var assembly = compilation.Assembly;
				var legacyIdType = compilation.GetTypeByMetadataName(JsonConverterIdAttrName);
				if (legacyIdType != null && assembly.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, legacyIdType)))
					return true;
				var sourceAttrType = compilation.GetTypeByMetadataName(JsonConverterSourceTypeAttrName);
				var nonGenericSourceAttrType = compilation.GetTypeByMetadataName(JsonConverterSourceTypeNonGenericAttrName);
				return assembly.GetAttributes().Any(attr =>
					(sourceAttrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, sourceAttrType)) ||
					(nonGenericSourceAttrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, nonGenericSourceAttrType)));
			});
		IncrementalValueProvider<IAssemblySymbol[]> allasms = context.CompilationProvider.Select((compilation, ct) =>
		{
			return compilation.References.Select(i => compilation.GetAssemblyOrModuleSymbol(i)).OfType<IAssemblySymbol>().Concat([compilation.Assembly]).ToArray();
		});
		var tickTimeGenInfo = context.CompilationProvider.Select((compilation, ct) =>
		{
			var tickTimeAttr = compilation.GetTypeByMetadataName(AdapterTypeAttrName);
			var nonGenericTickTimeAttr = compilation.GetTypeByMetadataName(AdapterTypeNonGenericAttrName);
			if (tickTimeAttr == null && nonGenericTickTimeAttr == null) return default;
			foreach (var attr in compilation.Assembly.GetAttributes())
			{
				INamedTypeSymbol?[] typeArgs;
				if (tickTimeAttr != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, tickTimeAttr) && attr.AttributeClass?.TypeArguments.Length == 6)
				{
					typeArgs = [.. attr.AttributeClass.TypeArguments.Select(i => i as INamedTypeSymbol)];
				}
				else if (nonGenericTickTimeAttr != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, nonGenericTickTimeAttr) && attr.ConstructorArguments.Length == 6)
				{
					typeArgs = [.. attr.ConstructorArguments.Select(i => i.Value as INamedTypeSymbol)];
				}
				else
				{
					continue;
				}
				(
					INamedTypeSymbol? chartType,
					INamedTypeSymbol? levelType,
					INamedTypeSymbol? calculatorType,
					INamedTypeSymbol? tickTimeType,
					INamedTypeSymbol? typeEnumType,
					INamedTypeSymbol? typeInterfaceType
					) result
					= (
						typeArgs[0], // 实现 IChart<>
						typeArgs[1], // 实现 ILevel<>
						typeArgs[2], // 实现 ICalculator
						typeArgs[3],  // 实现 ITickTime
						typeArgs[4], // 枚举类型
						typeArgs[5]  // 类型接口类型
						);
				return result;
			}
			return (null, null, null, null, null, null);
		});
		IncrementalValueProvider<EventTypeRegistryGenerationInfo[]> EventTypeRegistryInfo = allEventSourceInfo
				.Select((input, ct) =>
		{
			(
				Compilation compilation,
				ClassGenAttr[] types,
				var incomingDiagnostics
				) = input;
			List<Diagnostic> diagnostics = [with(incomingDiagnostics)];
			List<EventTypeRegistryGenerationInfo> typesToGenerate = [];
			if (compilation is null || types is null || types.Length == 0)
				return typesToGenerate.ToArray();
			INamedTypeSymbol? eventTypeInterface = compilation.GetTypeByMetadataName(IEventTypeName);
			if (eventTypeInterface is null)
				return typesToGenerate.ToArray();
			var fallbackAttr = compilation.GetTypeByMetadataName(JsonObjectSerializationFallbackAttrName);
			var eventFallbackAttr = compilation.GetTypeByMetadataName(EventTypeFallbackAttrName);
			foreach (var classGen in types)
			{
				INamedTypeSymbol baseType = classGen.RootType;
				INamedTypeSymbol enumType = classGen.EnumType;
				string enumPropertyName = classGen.TypePropertyName;
				Dictionary<INamedTypeSymbol, HashSet<ISymbol>> dict = [with(SymbolEqualityComparer.Default)];
				if (baseType is null || enumType is null)
					continue;
				ISymbol[] enumMembers = enumType?.GetMembers().Where(m => m.Kind == SymbolKind.Field).ToArray() ?? [];
				ISymbol? fallbackEnumMember = null;
				INamedTypeSymbol[] subTypes = [.. GetDerivedTypes(baseType, compilation)];
				INamedTypeSymbol[] subEventClasses = [.. subTypes.Where(t => (t.TypeKind is TypeKind.Class or TypeKind.Struct) && !t.IsAbstract)];
				IEnumerable<INamedTypeSymbol> fallbackTypes = subEventClasses.Where(c => c.GetAttributes().Any(a =>
					(fallbackAttr != null && SymbolEqualityComparer.Default.Equals(a.AttributeClass, fallbackAttr)) ||
					(eventFallbackAttr != null && SymbolEqualityComparer.Default.Equals(a.AttributeClass, eventFallbackAttr))));
				INamedTypeSymbol? fallbackType = null;
				switch (fallbackTypes.Count())
				{
					case 0:
						break;
					case > 1:
						diagnostics.Add(Diagnostic.Create(MultipleFallbackModelsRule, baseType.Locations.FirstOrDefault(), baseType.ToDisplayString(), string.Join(", ", fallbackTypes.Select(i => i.ToDisplayString()))));
						continue;
					default:
						fallbackType = fallbackTypes.FirstOrDefault();
						break;
				}
				subEventClasses = [.. subEventClasses.Where(c =>
								!SymbolEqualityComparer.Default.Equals(c, fallbackType) &&
								!IsDerivedFrom(c, fallbackType))];
				Dictionary<INamedTypeSymbol, ISymbol> EventTypeRegistry = [with(SymbolEqualityComparer.Default)];
				foreach (var subClass in subEventClasses)
				{
					var property = subClass.GetMembers().FirstOrDefault(m => m.Kind == SymbolKind.Property && m.Name == enumPropertyName) as IPropertySymbol;
					ISymbol? enumSymbol = null;
					if (property is not null && SymbolEqualityComparer.Default.Equals((ITypeSymbol?)property.Type, enumType))
					{
						enumSymbol = GetEnumInitializerValue(property, compilation);
					}
					if (enumSymbol != null)
						EventTypeRegistry[subClass] = enumSymbol;
					else diagnostics.Add(Diagnostic.Create(
						MissingEnumInitializerRule,
						property?.Type.Locations.FirstOrDefault() ?? subClass.Locations.FirstOrDefault(),
						property?.Name ?? subClass.Name,
						property?.ContainingType?.ToDisplayString() ?? subClass.ContainingType?.ToDisplayString()));
				}
				if (fallbackType is not null)
				{
					var property = fallbackType.GetMembers().FirstOrDefault(m => m.Kind == SymbolKind.Property && m.Name == enumPropertyName);
					if (property is IPropertySymbol propSymbol)
					{
						var typeOfEnum = propSymbol.Type;
						if (SymbolEqualityComparer.Default.Equals(typeOfEnum, enumType))
						{
							var enumSymbol = GetEnumInitializerValue(propSymbol, compilation);
							if (enumSymbol == null)
								diagnostics.Add(Diagnostic.Create(MissingEnumInitializerRule, propSymbol.Locations.FirstOrDefault(), propSymbol.Name, propSymbol.ContainingType?.ToDisplayString()));
							else
								fallbackEnumMember = enumSymbol;
						}
					}
				}
				foreach (INamedTypeSymbol subType in GetDerivedTypes(eventTypeInterface, compilation, includeReferences: true)
								.Where(i => !i.IsGenericType)
						)
				{
					var subTypeSubEventClasses = subEventClasses
						.Where(c =>
							SymbolEqualityComparer.Default.Equals(c, subType) ||
							(subType.TypeKind == TypeKind.Interface
								? c.AllInterfaces.Contains(subType, SymbolEqualityComparer.Default)
								: IsDerivedFrom(c, subType)));
					if (dict.TryGetValue(subType, out var enumMap))
						enumMap.UnionWith(subTypeSubEventClasses.Where(c => EventTypeRegistry.ContainsKey(c)).Select(c => EventTypeRegistry[c]));
					else
						dict[subType] = new HashSet<ISymbol>(subTypeSubEventClasses.Where(c => EventTypeRegistry.ContainsKey(c)).Select(c => EventTypeRegistry[c]), SymbolEqualityComparer.Default);
				}
				typesToGenerate.Add(new()
				{
					RootClassType = classGen.RootType,
					ClassTypeEnum = enumType!,
					FallbackClassType = fallbackType,
					FallbackClassTypeEnum = fallbackEnumMember,
					Classes = subEventClasses,
					EventTypeRegistry = dict,
					ClassEnumDoubleMap = EventTypeRegistry,
					Diagnostics = diagnostics,
				});
			}
			return typesToGenerate.ToArray();
		});
		IncrementalValueProvider<INamedTypeSymbol?> classConverterBaseInfo = context.CompilationProvider
				.Select((compilation, ct) => compilation.GetTypeByMetadataName(MemberConverterTypeName));
		IncrementalValueProvider<INamedTypeSymbol[]> diffableInfo = context.CompilationProvider.Combine(allasms).Select((input, ct) =>
		{
			try
			{
				(Compilation compilation, IAssemblySymbol[] asms) = input;
				var attrType = compilation.GetTypeByMetadataName(DiffableAttrName);
				if (attrType == null) return Array.Empty<INamedTypeSymbol>();
				List<INamedTypeSymbol> result = [];
				var currentAsm = compilation.Assembly;
				foreach (var asm in asms)
					foreach (INamedTypeSymbol type in GetAllTypes(asm.GlobalNamespace).OfType<INamedTypeSymbol>())
					{
						if (type.IsAbstract || type.IsGenericType) continue;
						if (!SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, currentAsm) && type.DeclaredAccessibility != Accessibility.Public) continue;
						if (type.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attrType)))
							result.Add(type);
					}
				return [.. result.Distinct(SymbolEqualityComparer.Default).Cast<INamedTypeSymbol>()];
			}
			catch (Exception ex)
			{
				exceptions.Add(ex);
			}
			return Array.Empty<INamedTypeSymbol>();
		});

		var enumNeedCvtr = context.CompilationProvider.Combine(allasms).Select((compilationAndAsms, ct) =>
		{
			try
			{
				var (compilation, asms) = compilationAndAsms;
				List<INamedTypeSymbol> enums = [];
				foreach (var asm in asms)
				{
					var types = GetAllTypes(asm.GlobalNamespace)
								.OfType<INamedTypeSymbol>()
								.Where(i => i.TypeKind == TypeKind.Enum && i.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == JsonEnumAttrName));
					enums.AddRange(types);
				}
				return (compilation, enums.ToArray());
			}
			catch (Exception ex)
			{
				exceptions.Add(ex);
			}
			return default;
		});
		var jsonClassExistedConverterInfor = context.SyntaxProvider.ForAttributeWithMetadataName(JsonObjectHasSerializerAttrName,
			static (node, ct) => node is ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax,
			(ctx, ct) =>
			{
				try
				{
					if (ctx.TargetSymbol is not INamedTypeSymbol typeSymbol) return default;
					return typeSymbol;

				}
				catch (Exception ex)
				{
					exceptions.Add(ex);
				}
				return default;
			}).Collect();

		var jsonClassCvtrMapGenInfo = classEnumAttrPairInfo
			.Select((classEnumAttrPairs, ct) =>
			{
				try
				{
					var (compilation, pairs, errors) = classEnumAttrPairs;
					var jsonSlz = compilation.GetTypeByMetadataName(JsonObjectSerializableAttrName);
					var jsonHasSlz = compilation.GetTypeByMetadataName(JsonObjectHasSerializerAttrName);
					List<(IClassGen[], ClassGenAttr)> result = [];
					foreach (var classEnumPair in pairs)
					{
						List<IClassGen> gens = [];
						ClassGenAttr cga = classEnumPair;
						var type = cga.RootType;
						var enumType = cga.EnumType;
						var enumPropertyName = cga.TypePropertyName;
						var subTypes = GetAllTypes(type.ContainingAssembly)
							.Where(
								t => IsDerivedFrom(t, type) &&
								t.TypeKind != TypeKind.Interface);
						foreach (var subType in subTypes)
						{
							var attrs = subType.GetAttributes();
							var jsonSlzSmp = attrs.FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, jsonSlz));
							var jsonHasSlzSmp = attrs.FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, jsonHasSlz));
							if (jsonSlzSmp is not null)
							{
								var classInfo = GetClassGenCvtrInfo(compilation, enumType, enumPropertyName, subType);
								gens.Add(classInfo);
							}
							else if (jsonHasSlzSmp is AttributeData jsonHasSlzAttr)
							{
								var arg0 = jsonHasSlzAttr.ConstructorArguments[0].Value as INamedTypeSymbol;
								if (arg0 is null)
									continue;
								ClassRefConverterInfo classInfo = new()
								{
									ClassType = subType,
									ClassTypeEnum = GetEnumTypeMember(compilation, enumType, enumPropertyName, subType),
									ConverterType = arg0,
								};
								gens.Add(classInfo);
							}
							else
							{
								ClassNoInfo classNoInfo = new()
								{
									ClassType = subType,
								};
								gens.Add(classNoInfo);
							}
						}
						result.Add((gens.ToArray(), cga));
					}
					return result.ToArray();

				}
				catch (Exception ex)
				{
					exceptions.Add(ex);
				}
				return [];
			});

		var jsonObjSlzForInfo = allasms.Combine(context.CompilationProvider).SelectMany((allasmsAndCompilation, ct) =>
		{
			try
			{
				var (allasms, compilation) = allasmsAndCompilation;
				var currentAsm = compilation.Assembly;
				List<(ITypeSymbol, INamedTypeSymbol)> result = [];
				var attrType = compilation.GetTypeByMetadataName(JsonConverterForAttrName);
				static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol namespaceSymbol)
				{
					foreach (var member in namespaceSymbol.GetMembers())
					{
						if (member is INamedTypeSymbol typeSymbol)
						{
							yield return typeSymbol;
						}
						else if (member is INamespaceSymbol nestedNamespace)
						{
							foreach (var nestedType in GetAllTypes(nestedNamespace))
							{
								yield return nestedType;
							}
						}
					}
				}
				foreach (var asm in allasms)
				{
					var types = GetAllTypes(asm.GlobalNamespace)
									.OfType<INamedTypeSymbol>()
									.Select(i => (i, i.GetAttributes().FirstOrDefault(j => SymbolEqualityComparer.Default.Equals(j.AttributeClass, attrType))))
									.Where(pair => pair.Item2 != null);
					foreach (var pair in types)
					{
						if (pair.Item2 is not null && SymbolEqualityComparer.Default.Equals(pair.Item2.AttributeClass, attrType))
						{
							var arg0 = pair.Item2.ConstructorArguments[0].Value as ITypeSymbol;
							if (arg0 is INamedTypeSymbol namedType
								&& (pair.i.DeclaredAccessibility == Accessibility.Public || SymbolEqualityComparer.Default.Equals(pair.i.ContainingAssembly, currentAsm))
								&& (namedType.DeclaredAccessibility == Accessibility.Public || SymbolEqualityComparer.Default.Equals(namedType.ContainingAssembly, currentAsm)))
								result.Add((arg0, pair.i));
						}
					}
				}
				return result.ToArray();

			}
			catch (Exception ex)
			{
				exceptions.Add(ex);
			}
			return [];
		})
		.Collect();

		var jsonObjSlzLnkInfo = context.CompilationProvider.Combine(allasms).Select((compilationAndAsms, ct) =>
		{
			try
			{
				(Compilation compilation, IAssemblySymbol[] assemblies) = compilationAndAsms;
				var currentAsm = compilation.Assembly;
				var attrType = compilation.GetTypeByMetadataName(JsonConverterLinkAttrName);
				var nonGenericAttrType = compilation.GetTypeByMetadataName(JsonConverterLinkNonGenericAttrName);
				if (attrType == null && nonGenericAttrType == null) return default;
				List<(ITypeSymbol, INamedTypeSymbol)> types = [];
				foreach (var attr in assemblies.SelectMany(i => i.GetAttributes()))
				{
					ITypeSymbol? arg0;
					INamedTypeSymbol? arg1;
					if (attrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass?.OriginalDefinition, attrType))
					{
						if (attr.AttributeClass?.TypeArguments is not { Length: 2 } typeArgs) continue;
						arg0 = typeArgs[0] as ITypeSymbol;
						arg1 = typeArgs[1] as INamedTypeSymbol;
					}
					else if (nonGenericAttrType != null && SymbolEqualityComparer.Default.Equals(attr.AttributeClass, nonGenericAttrType))
					{
						var args = attr.ConstructorArguments;
						if (args.Length != 2) continue;
						arg0 = args[0].Value as ITypeSymbol;
						arg1 = args[1].Value as INamedTypeSymbol;
					}
					else
					{
						continue;
					}
					if (arg1 is not null
						&& (arg0 is null || arg0.DeclaredAccessibility == Accessibility.Public || SymbolEqualityComparer.Default.Equals(arg0.ContainingAssembly, currentAsm))
						&& (arg1.DeclaredAccessibility == Accessibility.Public || SymbolEqualityComparer.Default.Equals(arg1.ContainingAssembly, currentAsm)))
						types.Add((arg0!, arg1));
				}
				return types.ToArray();
			}
			catch (Exception ex)
			{
				exceptions.Add(ex);
			}
			return [];
		});
		var jsonObjSlzLnksInfo = jsonObjSlzForInfo.Combine(jsonObjSlzLnkInfo).Select((ctx, ct) =>
		{
			try
			{
				List<(ITypeSymbol, INamedTypeSymbol)> gens = [];
				foreach (var pair in ctx.Left)
					gens.Add((pair.Item1, pair.Item2));
				foreach (var pair in ctx.Right ?? [])
					gens.Add((pair.Item1, pair.Item2));
				return gens.ToArray();

			}
			catch (Exception ex)
			{
				exceptions.Add(ex);
			}
			return [];
		});

		GenerateTypeConverterRegistry(context, registryInfo.Combine(jsonObjSlzLnksInfo).Combine(jsonGenerationEnabledInfo));
		GenerateConverter(context, (registryInfo.Combine(context.CompilationProvider)).Combine((jsonClassCvtrMapGenInfo.Combine(jsonObjSlzLnksInfo))).Combine(jsonGenerationEnabledInfo));
		GenerateDiff(context, (registryInfo.Combine(context.CompilationProvider)).Combine(jsonClassCvtrMapGenInfo.Combine(jsonObjSlzLnksInfo)).Combine(diffableInfo).Combine(jsonGenerationEnabledInfo));
		GenerateEventTypeRegistry(context, registryInfo.Combine(context.CompilationProvider).Combine(EventTypeRegistryInfo).Combine(jsonGenerationEnabledInfo));
		GenerateEnumConverter(context, registryInfo.Combine(jsonGenerationEnabledInfo));
		GenerateOtherFiles(context, registryInfo.Combine(templates).Combine(jsonGenerationEnabledInfo));
		GenerateUpgrater(context, registryInfo.Combine(EventTypeRegistryInfo).Combine(templates).Combine(jsonGenerationEnabledInfo));
		GenerateTickTimeType(context, registryInfo.Combine(tickTimeGenInfo).Combine(EventTypeRegistryInfo).Combine(templates));
		GenerateAdapterRawDataConfig(context, registryInfo.Combine(adapterRawDataInfo).Combine(templates));

	}

	private void GenerateTickTimeType(IncrementalGeneratorInitializationContext context, IncrementalValueProvider<(((
		(string?, List<Diagnostic>) Left, (
			INamedTypeSymbol? chartType,
			INamedTypeSymbol? levelType,
			INamedTypeSymbol? calculatorType,
			INamedTypeSymbol? tickTimeType,
			INamedTypeSymbol? typeEnumType,
			INamedTypeSymbol? typeInterfaceType
		) Right) baseData, EventTypeRegistryGenerationInfo[] registryGenerationInfos), Dictionary<string, string> templates)> incrementalValueProvider)
	{
		context.RegisterSourceOutput(incrementalValueProvider, (context, data) =>
		{
			(var values, Dictionary<string, string> templates) = data;
			(var baseData, EventTypeRegistryGenerationInfo[] registryGenerationInfos) = values;
			((var registryId, var diagnostics), var s) = baseData;
			foreach (var diag in diagnostics)
				context.ReportDiagnostic(diag);
			if (string.IsNullOrEmpty(registryId) || registryId == CoreNs)
				return;
			if (
				s.tickTimeType is not INamedTypeSymbol tickTimeSymbol ||
				s.chartType is not INamedTypeSymbol chartSymbol ||
				s.levelType is not INamedTypeSymbol levelSymbol ||
				s.calculatorType is not INamedTypeSymbol calculatorSymbol ||
				s.typeEnumType is not INamedTypeSymbol typeEnumSymbol ||
				s.typeInterfaceType is not INamedTypeSymbol typeInterfaceSymbol
				)
				return;
			string TickTimeName = tickTimeSymbol.Name;
			string TickTime = tickTimeSymbol.ToDisplayString();
			string Chart = chartSymbol.ToDisplayString();
			string Calculator = calculatorSymbol.ToDisplayString();
			string TickRangeName = $"{tickTimeSymbol.Name}Range";
			string TickTimeRange = $"{tickTimeSymbol.ContainingNamespace.ToDisplayString()}.{TickRangeName}";
			string EventType = typeEnumSymbol.ToDisplayString();
			string IBaseEvent = typeInterfaceSymbol.ToDisplayString();
			string srcTickTime = RenderTemplate(templates["_g_TickTime_"],
				("tickTimeNamespace", tickTimeSymbol.ContainingNamespace.ToDisplayString()),
				("TickTimeName", TickTimeName),
				("Chart", Chart),
				("Calculator", Calculator),
				("chartSymbolName", chartSymbol.Name));
			string srcCalculator = RenderTemplate(templates["_g_Calculator_"],
				("calculatorNamespace", calculatorSymbol.ContainingNamespace.ToDisplayString()),
				("registryId", registryId),
				("calculatorSymbolName", calculatorSymbol.Name),
				("Chart", Chart),
				("TickTime", TickTime),
				("TickTimeRange", TickTimeRange));
			string srcTickRange = RenderTemplate(templates["_g_TickRange_"],
				("tickTimeNamespace", tickTimeSymbol.ContainingNamespace.ToDisplayString()),
				("TickRangeName", TickRangeName),
				("TickTime", TickTime));
			string srcOtherFiles = RenderTemplate(templates["_g_OtherFiles_"],
				("registryId", registryId),
				("IBaseEvent", IBaseEvent),
				("TickTime", TickTime),
				("TickTimeRange", TickTimeRange),
				("EventType", EventType),
				("eventTypeRegistryMethodSuffix", registryGenerationInfos.Length > 1 ? typeEnumSymbol.Name : ""));
			string srcConstants = RenderTemplate(templates["_g_Constants_"],
				("registryId", registryId));
			string srcChartFileNaming = RenderTemplate(templates["_g_ChartFileNaming_"],
				("registryId", registryId));
		string srcParentLevel = RenderTemplate(templates["_g_ParentLevel_"],
			("chartNamespace", chartSymbol.ContainingNamespace.ToDisplayString()),
			("chartSymbolName", chartSymbol.Name),
			("levelSymbolToDisplayString", levelSymbol.ToDisplayString()));
			context.AddSource($"{tickTimeSymbol.Name}.{registryId}.g.cs", srcTickTime);
			context.AddSource($"{calculatorSymbol.Name}.{registryId}.g.cs", srcCalculator);
			context.AddSource($"{TickRangeName}.{registryId}.g.cs", srcTickRange);
			context.AddSource($"OtherFiles.{registryId}.g.cs", srcOtherFiles);
			context.AddSource($"Constants.{registryId}.g.cs", srcConstants);
			context.AddSource($"ChartFileNaming.{registryId}.g.cs", srcChartFileNaming);
			context.AddSource($"ParentLevel.{registryId}.g.cs", srcParentLevel);

		});
	}

	private void GenerateAdapterRawDataConfig(IncrementalGeneratorInitializationContext context, IncrementalValueProvider<(((string?, List<Diagnostic>), (ITypeSymbol? RawType, INamedTypeSymbol? ConfigBaseType, string? Format, List<Diagnostic>)), Dictionary<string, string>)> incrementalValueProvider)
	{
		context.RegisterSourceOutput(incrementalValueProvider, (ctx, data) =>
		{
			var (((registryId, registryDiagnostics), (rawType, configBase, format, rawDiagnostics)), templates) = data;
			foreach (var diag in registryDiagnostics)
				ctx.ReportDiagnostic(diag);
			foreach (var diag in rawDiagnostics)
				ctx.ReportDiagnostic(diag);
			if (string.IsNullOrEmpty(registryId) || registryId == CoreNs)
				return;
			if (rawType is null || configBase is null)
				return;
			string formatLiteral = format is null
				? "null"
				: "\"" + format.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
			string src = RenderTemplate(templates["_g_AdapterRawDataConfig_"],
				("registryId", registryId),
				("rawDataType", rawType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)),
				("configBaseType", configBase.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)),
				("formatLiteral", formatLiteral));
			ctx.AddSource($"AdapterRawDataConfig.{registryId}.g.cs", src);
		});
	}
	private const string CoreNs = "Global";
	private void GenerateOtherFiles(IncrementalGeneratorInitializationContext context, IncrementalValueProvider<(((string?, List<Diagnostic>) registryInfo, Dictionary<string, string> templates), bool jsonEnabled)> incrementalValueProvider)
	{
		context.RegisterSourceOutput(incrementalValueProvider, (context, registryInfoData) =>
		{
			var (((registryId, diagnostics), templates), jsonEnabled) = registryInfoData;
			foreach (var diag in diagnostics)
				context.ReportDiagnostic(diag);
			if (!jsonEnabled || string.IsNullOrEmpty(registryId) || registryId == CoreNs)
				return;
			string src = RenderTemplate(templates["_g_FileMainEntryConverter_"],
				("registryId", registryId));
			context.AddSource($"FileMainEntryConverter.{registryId}.g.cs", src);
		});
	}
	private static void GenerateUpgrater(IncrementalGeneratorInitializationContext cxt, IncrementalValueProvider<((((string?, List<Diagnostic>) Left, EventTypeRegistryGenerationInfo[] Right), Dictionary<string, string> templates), bool jsonEnabled)> incrementalValueProvider)
	{
		cxt.RegisterSourceOutput(incrementalValueProvider, (source, value) =>
		{
			var ((((registryId, diagnostics), gens), templates), jsonEnabled) = value;
			foreach (var diag in diagnostics)
				source.ReportDiagnostic(diag);
			if (!jsonEnabled || string.IsNullOrEmpty(registryId))
				return;
			bool multiple = gens?.Length > 1;
			StringBuilder sb = new();
			sb.AppendLine("// <auto-generated/>");
			sb.AppendLine("#nullable enable");
			sb.AppendLine("using RhythmBase.Global.Serialization;");
			sb.AppendLine("using System.Buffers;");
			sb.AppendLine("using System.Text.Json;");
			sb.AppendLine($"namespace RhythmBase.{registryId}.Serialization;");
			foreach (var info in gens ?? [])
			{
				string mtpName = multiple ? $"{info.RootClassType.Name}" : "";
				string src = RenderTemplate(templates["_g_Upgrader_"],
					("infoRootClassType", info.RootClassType.ToDisplayString()),
					("infoClassTypeEnumToDisplayString", info.ClassTypeEnum.ToDisplayString()),
					("enumSuffix", multiple ? info.ClassTypeEnum.Name : ""),
					("registryId", registryId),
					("mtpName", mtpName));
				sb.AppendLine(src);
			}
			source.AddSource($"Upgrader.{registryId}.g.cs", sb.ToString());
		});
	}

	private static ClassGenCvtrInfo GetClassGenCvtrInfo(Compilation compilation, INamedTypeSymbol? enumType, string enumPropertyName, INamedTypeSymbol symbol)
	{
		ClassGenCvtrInfo info;
		ISymbol? enumValueSymbol = GetEnumTypeMember(compilation, enumType, enumPropertyName, symbol);
		info = new()
		{
			ClassType = symbol,
			ClassTypeEnum = enumValueSymbol!,
			Properties = [.. symbol.GetMembers()
				.Where(m =>
					m.Kind == SymbolKind.Property &&
					!m.IsOverride &&
					m.ContainingType.Equals(symbol, SymbolEqualityComparer.Default))
				.Cast<IPropertySymbol>()
				.Select(p => new PropertyGenerateConverterInfo
				{
						Property = p,
				})],
		};
		return info;
	}

	private static ISymbol? GetEnumTypeMember(Compilation compilation, INamedTypeSymbol? enumType, string enumPropertyName, INamedTypeSymbol? symbol)
	{
		return symbol?.GetMembers()
			.FirstOrDefault(m =>
				m.Name == enumPropertyName
				&& m.Kind == SymbolKind.Property
				&& ((IPropertySymbol)m).Type.Equals(enumType, SymbolEqualityComparer.Default))
			is not IPropertySymbol typeProperty
			? null
			: GetEnumInitializerValue(typeProperty, compilation);
	}
	private static bool IsAttribute(AttributeData attribute, string attributeFullName)
	{
		string attributeFullNameWithoutPostfix = attributeFullName.Remove(attributeFullName.Length - "Attribute".Length);
		string attributeShortName = attributeFullName.Split('.').Last();
		string attributeShortNameWithoutPostfix = attributeShortName.Remove(attributeShortName.Length - "Attribute".Length);
		string name = attribute.AttributeClass?.ToDisplayString() ?? string.Empty;
		return
			name == attributeShortName ||
			name == attributeFullName ||
			name == attributeShortNameWithoutPostfix ||
			name == attributeFullNameWithoutPostfix;
	}
	#region Event Converter 生成
	static string ToLowerCamelCase(string name)
	{
		if (string.IsNullOrEmpty(name) || char.IsLower(name[0]))
			return name;
		if (name.Length == 1)
			return name.ToLower();
		return char.ToLower(name[0]) + name.Substring(1);
	}
	static ITypeSymbol? IsConcreteEnumerable(ITypeSymbol type)
	{
		if (type is IArrayTypeSymbol arrayType)
			return arrayType.ElementType;
		if (type.SpecialType == SpecialType.System_String)
			return null;
		if (type is INamedTypeSymbol namedType)
		{
			var enumerableInterface = namedType.AllInterfaces.FirstOrDefault(i =>
				i.IsGenericType &&
				i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
			if (enumerableInterface != null)
				return enumerableInterface.TypeArguments[0];
		}
		return null;
	}
	static List<string> marks = [];
	#endregion
}
