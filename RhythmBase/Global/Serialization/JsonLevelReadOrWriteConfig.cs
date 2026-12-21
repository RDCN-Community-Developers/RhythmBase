using System.Text.Json;

namespace RhythmBase.Global.Serialization;

/// <summary>
/// Level import settings with JSON-specific options.
/// </summary>
public class JsonLevelReadConfig : LevelReadConfig
{
	/// <summary>
	/// Gets or sets the JSON deserialization strictness level.
	/// </summary>
	public JsonStrictness Strictness { get; set; } = JsonStrictness.Strict;
	/// <summary>
	/// Gets or sets whether to automatically upgrade level data to the latest version during deserialization.
	/// </summary>
	public bool UpgradeToLatest { get; set; } = true;

	private readonly object _userHandlersSync = new();
	private readonly List<(Type matchType, string field, Func<object, JsonElement, bool> handler)> _userHandlers = [];

	/// <summary>
	/// Registers a user-level handler for a specific unhandled field on a specific type.
	/// The handler is wrapped at registration time to accept <see cref="object"/>,
	/// enabling interface-based dispatch without runtime reflection.
	/// These handlers are transferred to <see cref="MetadataJsonSerializerOptions"/> at read time.
	/// </summary>
	/// <typeparam name="T">The object type.</typeparam>
	/// <param name="fieldName">The JSON property name to handle.</param>
	/// <param name="handler">The handler to invoke when the field is encountered.</param>
	public void RegisterHandler<T>(string fieldName, UnhandledPropertyHandler<T> handler)
	{
		Func<object, JsonElement, bool> wrapped = (object target, JsonElement value) =>
		{
			if (target is T typed)
				return handler(ref typed, value);
			return false;
		};
		lock (_userHandlersSync)
		{
			_userHandlers.Add((typeof(T), fieldName, wrapped));
		}
	}
	/// <summary>
	/// Registers a user-level handler that silently ignores a specific field on a specific type.
	/// </summary>
	/// <typeparam name="T">The object type.</typeparam>
	/// <param name="fieldName">The JSON property name to ignore.</param>
	public void RegisterIgnore<T>(string fieldName)
	{
		lock (_userHandlersSync)
		{
			_userHandlers.Add((typeof(T), fieldName, (object _, JsonElement __) => true));
		}
	}

	/// <summary>
	/// Copies the registered user handlers into the target list.
	/// </summary>
	internal void CopyToUserHandlers(List<(Type, string, Func<object, JsonElement, bool>)> target)
	{
		lock (_userHandlersSync)
		{
			target.AddRange(_userHandlers);
		}
	}
}

/// <summary>
/// Level export settings with JSON-specific options.
/// </summary>
public class JsonLevelWriteConfig : LevelWriteConfig
{
	/// <summary>
	/// When <c>true</c>, JSON serialization will allow certain characters to remain unescaped (unsafe relaxed escaping).
	/// </summary>
	/// <remarks>
	/// This may improve human readability and compatibility with some consumers but can introduce security risks
	/// (for example XSS) if untrusted data is serialized. Validate and sanitize input when enabling this flag.
	/// </remarks>
	public bool EnableUnsafeRelaxedJsonEscaping { get; set; }
	/// <summary>
	/// When <c>true</c>, JSON is written with human-friendly line breaks and spacing.
	/// </summary>
	/// <remarks>
	/// Improves readability for most structures. Small inline values and very large lists/arrays
	/// may be left compact (no per-item indentation) to avoid excessive whitespace and keep
	/// compact data readable; this option focuses on human-friendly output rather than forcing
	/// uniform indentation for every tiny or very large element.
	/// </remarks>
	public bool WriteIndented { get; set; }
	/// <summary>
	/// When <c>true</c>, property values within arrays/objects are aligned for improved human readability.
	/// </summary>
	/// <remarks>
	/// Alignment attempts to line up numeric and string values across elements (column-style alignment).
	/// The concrete serializer uses a custom no-indent writer (see <see cref="NoIndentScope"/>)
	/// to produce aligned output without losing control of structural formatting. Enabling alignment may increase
	/// output size and complexity of the write operation.
	/// </remarks>
	public bool WriteAligned { get; set; }
}
