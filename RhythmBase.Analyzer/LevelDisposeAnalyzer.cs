using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace RhythmBase.Generator;

/// <summary>
/// Reports ZIP-extracted Rhythm Doctor levels that are not disposed. Extracted levels keep a
/// temporary directory alive until <see cref="IDisposable.Dispose"/> is called.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LevelDisposeAnalyzer : DiagnosticAnalyzer
{
	private const string Category = "RhythmBase.Usage";
	private const string LevelMetadataName = "RhythmBase.RhythmDoctor.Components.Level";
	private const string ConfigMetadataName = "RhythmBase.Global.Serialization.LevelReadConfig";
	private const string ZipModeMetadataName = "RhythmBase.Global.Serialization.ZipProcessingMode";
	private const string AllEntriesName = "AllEntries";
	private const string RootEntriesOnlyName = "RootEntriesOnly";
	private const string SettingsParameterName = "settings";
	private const string ZipModePropertyName = "ZipProcessingMode";

	/// <summary>Definite extraction and no disposal.</summary>
	public static readonly DiagnosticDescriptor ExtractedLevelNotDisposed = new(
		"RB1001",
		"Extracted level is not disposed",
		"Level loaded via '{0}' with ZipProcessingMode.AllEntries is not disposed and extracted files remain in the cache; use 'using' or call Dispose()",
		Category,
		DiagnosticSeverity.Warning,
		isEnabledByDefault: true,
		description: "Level.FromZip/FromZipAsync with ZipProcessingMode.AllEntries extracts files into a temporary cache directory. Dispose the returned Level (preferably with 'using') to delete that directory.");

	/// <summary>The extraction mode cannot be determined at compile time and no disposal was found.</summary>
	public static readonly DiagnosticDescriptor PossibleExtractionNotDisposed = new(
		"RB1002",
		"This Level load may extract files",
		"Level loaded via '{0}' may extract files and should be disposed with 'using' or Dispose()",
		Category,
		DiagnosticSeverity.Info,
		isEnabledByDefault: true,
		description: "The ZIP processing mode is not statically known. If the runtime settings use ZipProcessingMode.AllEntries, the returned Level owns a temporary extraction directory.");

	/// <inheritdoc/>
	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
		ImmutableArray.Create(ExtractedLevelNotDisposed, PossibleExtractionNotDisposed);

	/// <inheritdoc/>
	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
	}

	private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
	{
		InvocationExpressionSyntax invocation = (InvocationExpressionSyntax)context.Node;
		if (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol is not IMethodSymbol method)
			return;
		if (method.ContainingType?.ToDisplayString() != LevelMetadataName)
			return;
		if (method.Parameters.Length == 0 || method.Parameters[0].Type.SpecialType != SpecialType.System_String)
			return;

		bool isZip = method.Name is "FromZip" or "FromZipAsync";
		bool isFile = method.Name is "FromFile" or "FromFileAsync";
		if (!isZip && !isFile)
			return;

		if (isFile)
		{
			string? extension = GetConstantFileExtension(invocation, context.SemanticModel);
			if (extension is null)
				return;
			if (!extension.Equals(".zip", StringComparison.OrdinalIgnoreCase)
				&& !extension.Equals(".rdzip", StringComparison.OrdinalIgnoreCase))
				return;
		}

		ExtractionLikelihood likelihood = GetExtractionLikelihood(GetConfigArgument(invocation, method), context.SemanticModel);
		if (likelihood == ExtractionLikelihood.None)
			return;

		bool isAsync = method.Name.EndsWith("Async", StringComparison.Ordinal);
		SyntaxNode valueExpression = invocation;
		if (isAsync)
		{
			SyntaxNode current = invocation;
			while (current.Parent is ParenthesizedExpressionSyntax parentheses)
				current = parentheses;
			if (current.Parent is not AwaitExpressionSyntax awaitExpression)
				return;
			valueExpression = awaitExpression;
		}

		if (IsInsideUsing(valueExpression))
			return;

		ILocalSymbol? local = GetAssignedLocal(valueExpression, context.SemanticModel);
		if (local is not null)
		{
			SyntaxNode? scope = GetScope(local);
			if (scope is null)
				return;
			if (Escapes(local, scope, context.SemanticModel))
				return;
			if (IsDisposed(local, scope, context.SemanticModel))
				return;
			Report(context, local.Locations.FirstOrDefault() ?? invocation.GetLocation(), method, likelihood);
			return;
		}

		if (IsDisposedReceiver(valueExpression))
			return;
		if (EscapesExpression(valueExpression))
			return;
		Report(context, invocation.GetLocation(), method, likelihood);
	}

	private static void Report(SyntaxNodeAnalysisContext context, Location location, IMethodSymbol method, ExtractionLikelihood likelihood)
	{
		DiagnosticDescriptor descriptor = likelihood == ExtractionLikelihood.AllEntries
			? ExtractedLevelNotDisposed
			: PossibleExtractionNotDisposed;
		context.ReportDiagnostic(Diagnostic.Create(descriptor, location, method.Name));
	}

	private static ExpressionSyntax? GetConfigArgument(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments;
		foreach (ArgumentSyntax argument in arguments)
		{
			if (argument.NameColon?.Name.Identifier.ValueText == SettingsParameterName)
				return argument.Expression;
		}

		int settingsIndex = -1;
		for (int i = 0; i < method.Parameters.Length; i++)
		{
			if (method.Parameters[i].Name == SettingsParameterName)
			{
				settingsIndex = i;
				break;
			}
		}

		return settingsIndex >= 0 && arguments.Count > settingsIndex
			? arguments[settingsIndex].Expression
			: null;
	}

	private static string? GetConstantFileExtension(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
	{
		if (invocation.ArgumentList.Arguments.Count == 0)
			return null;
		Optional<object?> constant = semanticModel.GetConstantValue(invocation.ArgumentList.Arguments[0].Expression);
		return constant.HasValue && constant.Value is string path ? Path.GetExtension(path) : null;
	}

	private static ExtractionLikelihood GetExtractionLikelihood(ExpressionSyntax? configExpression, SemanticModel semanticModel)
	{
		if (configExpression is null)
			return ExtractionLikelihood.None;
		configExpression = Unwrap(configExpression);
		if (configExpression.IsKind(SyntaxKind.NullLiteralExpression))
			return ExtractionLikelihood.None;

		if (configExpression is ObjectCreationExpressionSyntax objectCreation)
			return GetExtractionLikelihood(objectCreation.Initializer, semanticModel);
		if (configExpression is ImplicitObjectCreationExpressionSyntax implicitCreation)
			return GetExtractionLikelihood(implicitCreation.Initializer, semanticModel);
		if (configExpression is IdentifierNameSyntax identifier
			&& semanticModel.GetSymbolInfo(identifier).Symbol is ILocalSymbol local
			&& !IsReassigned(local, semanticModel)
			&& local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is VariableDeclaratorSyntax declarator
			&& declarator.Initializer?.Value is ExpressionSyntax initializer
			&& initializer is not IdentifierNameSyntax)
		{
			return GetExtractionLikelihood(initializer, semanticModel);
		}
		return ExtractionLikelihood.Unknown;
	}

	private static ExtractionLikelihood GetExtractionLikelihood(InitializerExpressionSyntax? initializer, SemanticModel semanticModel)
	{
		if (initializer is null)
			return ExtractionLikelihood.None;

		foreach (ExpressionSyntax expression in initializer.Expressions)
		{
			if (expression is AssignmentExpressionSyntax assignment
				&& assignment.Left is IdentifierNameSyntax name
				&& name.Identifier.ValueText == ZipModePropertyName)
			{
				return GetEnumLikelihood(assignment.Right, semanticModel);
			}
		}

		return ExtractionLikelihood.None;
	}

	private static ExtractionLikelihood GetEnumLikelihood(ExpressionSyntax expression, SemanticModel semanticModel)
	{
		ExpressionSyntax original = expression;
		ExpressionSyntax unwrapped = Unwrap(expression);

		if (unwrapped is MemberAccessExpressionSyntax memberAccess
			&& semanticModel.GetTypeInfo(memberAccess.Expression).Type?.ToDisplayString() == ZipModeMetadataName)
		{
			string name = memberAccess.Name.Identifier.ValueText;
			if (name == AllEntriesName)
				return ExtractionLikelihood.AllEntries;
			if (name == RootEntriesOnlyName)
				return ExtractionLikelihood.None;
		}

		Optional<object?> constant = semanticModel.GetConstantValue(original);
		if (!constant.HasValue || constant.Value is null)
			return ExtractionLikelihood.Unknown;

		if (semanticModel.GetTypeInfo(original).Type is not INamedTypeSymbol enumType
			|| enumType.TypeKind != TypeKind.Enum
			|| enumType.ToDisplayString() != ZipModeMetadataName)
			return ExtractionLikelihood.Unknown;

		foreach (ISymbol member in enumType.GetMembers())
		{
			if (member is not IFieldSymbol field || field.ConstantValue is null)
				continue;
			if (!Equals(field.ConstantValue, constant.Value))
				continue;
			if (field.Name == AllEntriesName)
				return ExtractionLikelihood.AllEntries;
			if (field.Name == RootEntriesOnlyName)
				return ExtractionLikelihood.None;
		}

		return ExtractionLikelihood.Unknown;
	}

	private static bool IsReassigned(ILocalSymbol local, SemanticModel semanticModel)
	{
		SyntaxNode? declaration = local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();
		if (declaration is null)
			return true;

		SyntaxNode scope = declaration.FirstAncestorOrSelf<BlockSyntax>() ?? declaration.SyntaxTree.GetRoot();
		foreach (IdentifierNameSyntax identifier in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
		{
			if (!SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(identifier).Symbol, local))
				continue;
			if (identifier.Parent is AssignmentExpressionSyntax assignment && assignment.Left.Span.Contains(identifier.Span))
				return true;
		}

		return false;
	}

	private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
	{
		while (true)
		{
			if (expression is ParenthesizedExpressionSyntax parentheses)
			{
				expression = parentheses.Expression;
				continue;
			}
			if (expression is CastExpressionSyntax cast)
			{
				expression = cast.Expression;
				continue;
			}
			return expression;
		}
	}

	private static bool IsInsideUsing(SyntaxNode valueExpression)
	{
		for (SyntaxNode? current = valueExpression; current is not null; current = current.Parent)
		{
			if (current is UsingStatementSyntax usingStatement)
			{
				if (usingStatement.Expression is not null && usingStatement.Expression.Span.Contains(valueExpression.Span))
					return true;
				if (usingStatement.Declaration is not null && usingStatement.Declaration.Span.Contains(valueExpression.Span))
					return true;
			}

			if (current is LocalDeclarationStatementSyntax local
				&& local.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)
				&& local.Declaration.Span.Contains(valueExpression.Span))
			{
				return true;
			}
		}

		return false;
	}

	private static ILocalSymbol? GetAssignedLocal(SyntaxNode valueExpression, SemanticModel semanticModel)
	{
		SyntaxNode current = valueExpression;
		while (true)
		{
			if (current.Parent is ParenthesizedExpressionSyntax parentheses)
			{
				current = parentheses;
				continue;
			}
			if (current.Parent is CastExpressionSyntax cast)
			{
				current = cast;
				continue;
			}
			break;
		}

		if (current.Parent is EqualsValueClauseSyntax equals
			&& equals.Parent is VariableDeclaratorSyntax declarator)
		{
			return semanticModel.GetDeclaredSymbol(declarator) as ILocalSymbol;
		}

		if (current.Parent is AssignmentExpressionSyntax assignment && assignment.Right == current)
			return semanticModel.GetSymbolInfo(assignment.Left).Symbol as ILocalSymbol;

		return null;
	}

	private static SyntaxNode? GetScope(ILocalSymbol local)
	{
		SyntaxNode? syntax = local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();
		if (syntax is null)
			return null;

		BlockSyntax? block = syntax.FirstAncestorOrSelf<BlockSyntax>();
		if (block is not null)
			return block;

		ArrowExpressionClauseSyntax? arrow = syntax.FirstAncestorOrSelf<ArrowExpressionClauseSyntax>();
		if (arrow is not null)
			return arrow;

		return syntax.SyntaxTree.GetRoot();
	}

	private static bool Escapes(ILocalSymbol local, SyntaxNode scope, SemanticModel semanticModel)
	{
		foreach (IdentifierNameSyntax identifier in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
		{
			if (!SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(identifier).Symbol, local))
				continue;

			if (identifier.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().Any())
				return true;
			if (identifier.Ancestors().OfType<LocalFunctionStatementSyntax>().Any())
				return true;
			if (identifier.Ancestors().OfType<ReturnStatementSyntax>().Any())
				return true;
			if (identifier.Parent is ArgumentSyntax)
				return true;
			if (identifier.Parent is AssignmentExpressionSyntax assignment && assignment.Right.Span.Contains(identifier.Span))
				return true;
			if (identifier.Ancestors().TakeWhile(node => node != scope).Any(node => node is InitializerExpressionSyntax or CollectionExpressionSyntax))
				return true;
		}

		return false;
	}

	private static bool IsDisposed(ILocalSymbol local, SyntaxNode scope, SemanticModel semanticModel)
	{
		foreach (IdentifierNameSyntax identifier in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
		{
			if (!SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(identifier).Symbol, local))
				continue;

			SyntaxNode current = identifier;
			while (true)
			{
				if (current.Parent is ParenthesizedExpressionSyntax parentheses)
				{
					current = parentheses;
					continue;
				}
				if (current.Parent is PostfixUnaryExpressionSyntax postfix
					&& postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression))
				{
					current = postfix;
					continue;
				}
				break;
			}

			if (current.Parent is MemberAccessExpressionSyntax memberAccess
				&& memberAccess.Expression == current
				&& memberAccess.Name.Identifier.ValueText == "Dispose"
				&& memberAccess.Parent is InvocationExpressionSyntax)
			{
				return true;
			}

			if (current.Parent is ConditionalAccessExpressionSyntax conditionalAccess
				&& conditionalAccess.Expression == current
				&& conditionalAccess.WhenNotNull is InvocationExpressionSyntax invocation
				&& invocation.Expression is MemberBindingExpressionSyntax binding
				&& binding.Name.Identifier.ValueText == "Dispose")
			{
				return true;
			}
		}

		return false;
	}

	private static bool IsDisposedReceiver(SyntaxNode valueExpression)
	{
		SyntaxNode current = valueExpression;
		while (true)
		{
			if (current.Parent is ParenthesizedExpressionSyntax parentheses)
			{
				current = parentheses;
				continue;
			}
			if (current.Parent is CastExpressionSyntax cast)
			{
				current = cast;
				continue;
			}
			break;
		}

		if (current.Parent is MemberAccessExpressionSyntax memberAccess
			&& memberAccess.Expression == current
			&& memberAccess.Name.Identifier.ValueText == "Dispose"
			&& memberAccess.Parent is InvocationExpressionSyntax)
		{
			return true;
		}

		return current.Parent is ConditionalAccessExpressionSyntax conditionalAccess
			&& conditionalAccess.Expression == current
			&& conditionalAccess.WhenNotNull is InvocationExpressionSyntax invocation
			&& invocation.Expression is MemberBindingExpressionSyntax binding
			&& binding.Name.Identifier.ValueText == "Dispose";
	}

	private static bool EscapesExpression(SyntaxNode expression)
	{
		if (expression.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().Any())
			return true;
		if (expression.Ancestors().OfType<LocalFunctionStatementSyntax>().Any())
			return true;

		SyntaxNode current = expression;
		while (true)
		{
			if (current.Parent is ParenthesizedExpressionSyntax parentheses)
			{
				current = parentheses;
				continue;
			}
			if (current.Parent is CastExpressionSyntax cast)
			{
				current = cast;
				continue;
			}
			break;
		}

		if (current.Parent is ReturnStatementSyntax or ArrowExpressionClauseSyntax or ArgumentSyntax)
			return true;
		if (current.Parent is AssignmentExpressionSyntax assignment && assignment.Right.Span.Contains(current.Span))
			return true;
		if (current.Parent is InitializerExpressionSyntax or CollectionExpressionSyntax)
			return true;
		if (current.Parent is EqualsValueClauseSyntax equals
			&& equals.Parent is VariableDeclaratorSyntax
			&& equals.Parent.Parent is VariableDeclarationSyntax declaration
			&& declaration.Parent is FieldDeclarationSyntax or PropertyDeclarationSyntax)
		{
			return true;
		}

		return false;
	}

	private enum ExtractionLikelihood
	{
		None,
		AllEntries,
		Unknown,
	}
}
