using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;

namespace RhythmBase.Generator;

public partial class ConverterGenerator
{
	/// <summary>Input for the node-based read-property emitter.</summary>
	private sealed class GenerateReadPropertyInfo
	{
		public Compilation Compilation { get; }
		public (ITypeSymbol, INamedTypeSymbol)[] ClassGenMap { get; }
		public int Index { get; }
		public ImmutableArray<AttributeData> Attrs { get; }
		public INamedTypeSymbol? DftCvtrAttrSmp { get; }
		public INamedTypeSymbol? JsonEnumAttrSmp { get; }
		public bool IsNullable { get; }
		public INamedTypeSymbol? JsonCvtr { get; }
		public int? TimeEnum { get; }
		public string ValueAccess { get; }
		public ITypeSymbol Type { get; }
		public INamedTypeSymbol ContainingType { get; }

		public GenerateReadPropertyInfo(Compilation compilation, (ITypeSymbol, INamedTypeSymbol)[] classGenMap, int index,
			ImmutableArray<AttributeData> attrs, INamedTypeSymbol? dftCvtrAttrSmp, INamedTypeSymbol? jsonEnumAttrSmp,
			bool isNullable, INamedTypeSymbol? jsonCvtr, int? timeEnum, string valueAccess, ITypeSymbol type, INamedTypeSymbol containingType)
		{
			Compilation = compilation;
			ClassGenMap = classGenMap;
			Index = index;
			Attrs = attrs;
			DftCvtrAttrSmp = dftCvtrAttrSmp;
			JsonEnumAttrSmp = jsonEnumAttrSmp;
			IsNullable = isNullable;
			JsonCvtr = jsonCvtr;
			TimeEnum = timeEnum;
			ValueAccess = valueAccess;
			Type = type;
			ContainingType = containingType;
		}
	}

	private static StatementSyntax ReadAssign(string target, string expression)
		=> SyntaxFactory.ParseStatement($"{target} = {expression};");

	/// <summary>Builds the read statement for a single property with syntax nodes.</summary>
	private StatementSyntax GenerateReadPropertySyntax(GenerateReadPropertyInfo info)
	{
		var jsonCvtr = info.JsonCvtr;
		var classGenMap = info.ClassGenMap;
		string valueAccess = info.ValueAccess;
		var type = info.Type;
		bool isNullable = info.IsNullable;
		int? timeEnum = info.TimeEnum;
		var compilation = info.Compilation;
		var dftCvtrAttrSmp = info.DftCvtrAttrSmp;
		var jsonEnumAttrSmp = info.JsonEnumAttrSmp;
		var attrs = info.Attrs;
		int index = info.Index;

		// JsonUnit 单位转换
		var jsonUnitAttrSmp = compilation.GetTypeByMetadataName(JsonUnitAttrName);
		AttributeData[] unitAttrs = [.. attrs.Where(i => SymbolEqualityComparer.Default.Equals(i.AttributeClass, jsonUnitAttrSmp))];
		if (unitAttrs.Length > 0 && TryEmitUnitReadSyntax(info, unitAttrs) is StatementSyntax unitStatement)
			return unitStatement;

		// 已注册转换器
		if (jsonCvtr is null && classGenMap.Any(i => i.Item1.Equals(type, SymbolEqualityComparer.Default)))
			return ReadAssign(valueAccess, $"TypeConverterRegistry.Read<{type.ToDisplayString()}>(ref reader, options)");

		// 自定义转换器
		if (jsonCvtr is not null)
		{
			bool metadata = SymbolEqualityComparer.Default.Equals(jsonCvtr.BaseType?.OriginalDefinition, compilation.GetTypeByMetadataName(MetadataJsonConverterTypeName));
			return ReadAssign(valueAccess,
				$"new {jsonCvtr.ToDisplayString()}().Read(ref reader, typeof({type.ToDisplayString()}), {(metadata ? "options" : "options.JsonSerializerOptions")})");
		}

		// 时间
		if (timeEnum is int timeType)
		{
			return timeType switch
			{
				0 => ReadAssign(valueAccess, "TimeSpan.FromMilliseconds(reader.GetDouble())"),
				1 => ReadAssign(valueAccess, "TimeSpan.FromSeconds(reader.GetDouble())"),
				_ => SyntaxFactory.Block(SyntaxFactory.ParseStatement("throw new NotImplementedException();")),
			};
		}

		// 枚举
		if (type.TypeKind == TypeKind.Enum)
		{
			string fieldLabel = valueAccess.Replace("\"", "\\\"");
			string enumDefault = isNullable ? $"default({type.ToDisplayString()})" : valueAccess;
			if (
				!attrs.Any(i => SymbolEqualityComparer.Default.Equals(i.AttributeClass, dftCvtrAttrSmp)) &&
				type.GetAttributes().Any(i => SymbolEqualityComparer.Default.Equals(i.AttributeClass, jsonEnumAttrSmp)))
			{
				return ReadAssign(valueAccess,
					$"global::RhythmBase.Global.Serialization.EnumConverter.ReadEnum(ref reader, options, \"{fieldLabel}\", {enumDefault})");
			}
			return ReadAssign(valueAccess,
				$"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadNumericEnum<{type.ToDisplayString()}>(ref reader, options, \"{fieldLabel}\", {enumDefault})");
		}

		// 默认类型
		if (type.SpecialType is not SpecialType.None)
		{
			string method = GetJsonReadMethod(type);
			string fieldLabel = valueAccess.Replace("\"", "\\\"");
			var rangeAttrType = compilation.GetTypeByMetadataName("RhythmBase.ValueRangeAttribute`1");
			AttributeData? range = attrs.FirstOrDefault(a =>
				rangeAttrType is not null &&
				SymbolEqualityComparer.Default.Equals(a.AttributeClass?.OriginalDefinition, rangeAttrType) &&
				a.ConstructorArguments.Length >= 2 &&
				a.AttributeClass?.TypeArguments.Length == 1 &&
				SymbolEqualityComparer.Default.Equals(a.AttributeClass.TypeArguments[0], type));
			string? min = null, max = null;
			if (range is not null)
			{
				min = FormatNumericConstant(range.ConstructorArguments[0].Value);
				max = FormatNumericConstant(range.ConstructorArguments[1].Value);
			}
			switch (method)
			{
				case "String":
					return ReadAssign(valueAccess, $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadString(ref reader, options, \"{fieldLabel}\")");
				case "Boolean":
					return ReadAssign(valueAccess, $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadBoolean(ref reader, options, \"{fieldLabel}\")");
				case "Int32":
					return ReadAssign(valueAccess, $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadInt32(ref reader, options, \"{fieldLabel}\", 0, {min ?? "int.MinValue"}, {max ?? "int.MaxValue"})");
				case "Int64":
					return ReadAssign(valueAccess, $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadInt64(ref reader, options, \"{fieldLabel}\")");
				case "Single":
					return ReadAssign(valueAccess, $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadSingle(ref reader, options, \"{fieldLabel}\", 0f, {min ?? "float.NegativeInfinity"}, {max ?? "float.PositiveInfinity"})");
				case "Double":
					return ReadAssign(valueAccess, $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadDouble(ref reader, options, \"{fieldLabel}\")");
				default:
					string suffix = method == "String" && !isNullable ? " ?? \"\"" : "";
					return ReadAssign(valueAccess, $"reader.Get{method}(){suffix}");
			}
		}

		// 其他：集合
		if (IsConcreteEnumerable(type) is ITypeSymbol elementType)
		{
			string listType = $"System.Collections.Generic.List<{elementType.ToDisplayString()}>";
			string fieldLabel = valueAccess.Replace("\"", "\\\"");
			bool elementNullable = elementType.NullableAnnotation == NullableAnnotation.Annotated ||
				elementType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
			string elementVar = $"elementValue{index}";
			string elementRead = ReadElementStatement(elementType, elementNullable, jsonEnumAttrSmp, fieldLabel, elementVar);
			string checkpoint = $"checkpoint{index}";
			string completed = $"completed{index}";
			string strictness = "global::RhythmBase.Global.Serialization.JsonStrictness";
			string code = $$"""
				{
					var list = new {{listType}}();
					if (reader.TokenType == JsonTokenType.StartArray)
					{
						bool {{completed}} = false;
						while (reader.Read())
						{
							if (reader.TokenType == JsonTokenType.EndArray)
							{
								{{completed}} = true;
								break;
							}
							var {{checkpoint}} = reader;
							try
							{
								{{elementRead}}
								list.Add({{elementVar}});
							}
							catch (Exception) when (options.Strictness != {{strictness}}.Strict)
							{
								reader = {{checkpoint}};
								global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.SkipValue(ref reader);
								if (options.Strictness == {{strictness}}.Corrective)
									list.Add(default({{elementType.ToDisplayString()}})!);
							}
						}
						if (!{{completed}} && options.Strictness == {{strictness}}.Strict)
							throw new JsonException($"Unexpected end of array for '{{fieldLabel}}'.");
					}
					else if (options.Strictness == {{strictness}}.Strict)
					{
						throw new JsonException($"Expected StartArray token for '{{fieldLabel}}', got {reader.TokenType}.");
					}
					else if (options.Strictness == {{strictness}}.Corrective &&
						reader.TokenType is not (JsonTokenType.StartObject or JsonTokenType.StartArray))
					{
						var {{checkpoint}} = reader;
						try
						{
							{{elementRead}}
							list.Add({{elementVar}});
						}
						catch (Exception)
						{
							reader = {{checkpoint}};
							global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.SkipValue(ref reader);
						}
					}
					else
					{
						global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.SkipValue(ref reader);
					}
					{{valueAccess}} = [.. list];
				}
				""";
			StatementSyntax block = SyntaxFactory.ParseStatement(code);
			if (isNullable)
			{
				return SyntaxFactory.IfStatement(
					SyntaxFactory.ParseExpression("reader.TokenType == JsonTokenType.Null"),
					SyntaxFactory.ParseStatement($"{valueAccess} = null;"),
					SyntaxFactory.ElseClause(block));
			}
			return block;
		}

		return ReadAssign(valueAccess, $"TypeConverterRegistry.Read<{type.ToDisplayString()}>(ref reader, options)");
	}

	private static string FormatNumericConstant(object? value)
	{
		return value switch
		{
			int i => i.ToString(System.Globalization.CultureInfo.InvariantCulture),
			long l => l.ToString(System.Globalization.CultureInfo.InvariantCulture),
			float f when float.IsPositiveInfinity(f) => "float.PositiveInfinity",
			float f when float.IsNegativeInfinity(f) => "float.NegativeInfinity",
			float f when float.IsNaN(f) => "float.NaN",
			float f => FloatLiteral(f),
			double d when double.IsPositiveInfinity(d) => "double.PositiveInfinity",
			double d when double.IsNegativeInfinity(d) => "double.NegativeInfinity",
			double d when double.IsNaN(d) => "double.NaN",
			double d => d.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
			sbyte sb => sb.ToString(System.Globalization.CultureInfo.InvariantCulture),
			byte b => b.ToString(System.Globalization.CultureInfo.InvariantCulture),
			short s => s.ToString(System.Globalization.CultureInfo.InvariantCulture),
			_ => "0",
		};
	}

	private string ReadElementStatement(ITypeSymbol elementType, bool elementNullable, INamedTypeSymbol? jsonEnumAttrSmp, string fieldLabel, string elementVar)
	{
		ITypeSymbol valueType = elementType;
		if (elementType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && elementType is INamedTypeSymbol nullableNamed && nullableNamed.TypeArguments.Length == 1)
			valueType = nullableNamed.TypeArguments[0];

		string expression;
		if (valueType.SpecialType is not SpecialType.None)
		{
			string method = GetJsonReadMethod(valueType);
			string field = fieldLabel.Replace("\"", "\\\"");
			expression = method switch
			{
				"String" => $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadString(ref reader, options, \"{field}\")",
				"Boolean" => $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadBoolean(ref reader, options, \"{field}\")",
				"Int32" => $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadInt32(ref reader, options, \"{field}\")",
				"Int64" => $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadInt64(ref reader, options, \"{field}\")",
				"Single" => $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadSingle(ref reader, options, \"{field}\")",
				"Double" => $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadDouble(ref reader, options, \"{field}\")",
				_ => $"reader.Get{method}()",
			};
		}
		else if (valueType.TypeKind == TypeKind.Enum)
		{
			string field = fieldLabel.Replace("\"", "\\\"");
			if (valueType.GetAttributes().Any(i => SymbolEqualityComparer.Default.Equals(i.AttributeClass, jsonEnumAttrSmp)))
				expression = $"global::RhythmBase.Global.Serialization.EnumConverter.ReadEnum(ref reader, options, \"{field}\", default({valueType.ToDisplayString()}))";
			else
				expression = $"global::RhythmBase.Global.Serialization.JsonStrictnessPolicy.ReadNumericEnum<{valueType.ToDisplayString()}>(ref reader, options, \"{field}\", default)";
		}
		else
		{
			expression = $"TypeConverterRegistry.Read<{valueType.ToDisplayString()}>(ref reader, options)";
		}

		if (elementNullable)
		{
			return $$"""
				{{elementType.ToDisplayString()}} {{elementVar}};
				if (reader.TokenType == JsonTokenType.Null)
					{{elementVar}} = default;
				else
					{{elementVar}} = {{expression}};
				""";
		}
		return $"{elementType.ToDisplayString()} {elementVar} = {expression};";
	}

	/// <summary>Builds the JsonUnit read conversion block with syntax nodes.</summary>
	private StatementSyntax? TryEmitUnitReadSyntax(GenerateReadPropertyInfo info, AttributeData[] unitAttrs)
	{
		var type = info.Type;
		var jsonCvtr = info.JsonCvtr;
		var classGenMap = info.ClassGenMap;
		var compilation = info.Compilation;
		string? raw;
		if (jsonCvtr is not null)
		{
			raw = SymbolEqualityComparer.Default.Equals(jsonCvtr.BaseType?.OriginalDefinition, compilation.GetTypeByMetadataName(MetadataJsonConverterTypeName))
				? $"new {jsonCvtr.ToDisplayString()}().Read(ref reader, typeof({type.ToDisplayString()}), options)"
				: $"new {jsonCvtr.ToDisplayString()}().Read(ref reader, typeof({type.ToDisplayString()}), options.JsonSerializerOptions)";
		}
		else if (classGenMap.Any(i => i.Item1.Equals(type, SymbolEqualityComparer.Default)))
			raw = $"TypeConverterRegistry.Read<{type.ToDisplayString()}>(ref reader, options)";
		else if (type.SpecialType == SpecialType.System_Single)
			raw = "reader.GetSingle()";
		else if (type.SpecialType == SpecialType.System_Double)
			raw = "reader.GetDouble()";
		else if (type.SpecialType == SpecialType.System_Int32)
			raw = "reader.GetInt32()";
		else if (type.SpecialType == SpecialType.System_Int64)
			raw = "reader.GetInt64()";
		else
			return null;

		List<StatementSyntax> body = [];
		AttributeData? fn = unitAttrs.FirstOrDefault(a => a.ConstructorArguments.Length == 2 && a.ConstructorArguments[0].Value is string && a.ConstructorArguments[1].Value is string);
		if (fn is AttributeData f)
		{
			string scaleFn = (string)f.ConstructorArguments[0].Value!;
			body.Add(ReadAssign(info.ValueAccess, $"{info.ContainingType.ToDisplayString()}.{scaleFn}({raw})"));
		}
		else
		{
			AttributeData[] members = [.. unitAttrs.Where(a => a.ConstructorArguments.Length >= 2 && a.ConstructorArguments[0].Value is string)];
			if (members.Length > 0)
			{
				string tmp = $"__unit{info.Index}";
				body.Add(SyntaxFactory.ParseStatement($"var {tmp} = {raw};"));
				foreach (AttributeData a in members)
				{
					string member = (string)a.ConstructorArguments[0].Value!;
					string m = FloatLiteral(a.ConstructorArguments[1].Value);
					string b = a.ConstructorArguments.Length >= 3 ? FloatLiteral(a.ConstructorArguments[2].Value) : "0f";
					body.Add(SyntaxFactory.ParseStatement($"{tmp}.{member} = {tmp}.{member} * {m} + {b};"));
				}
				body.Add(ReadAssign(info.ValueAccess, tmp));
			}
			else
			{
				AttributeData s = unitAttrs[0];
				string sm = FloatLiteral(s.ConstructorArguments[0].Value);
				string sbv = s.ConstructorArguments.Length >= 2 ? FloatLiteral(s.ConstructorArguments[1].Value) : "0f";
				body.Add(SyntaxFactory.ParseStatement($"{info.ValueAccess} = ({type.ToDisplayString()})({raw} * {sm} + {sbv});"));
			}
		}
		return SyntaxFactory.Block(body.ToArray());
	}
}
