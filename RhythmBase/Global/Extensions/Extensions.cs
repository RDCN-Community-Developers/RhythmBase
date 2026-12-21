using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace RhythmBase.Global.Extensions;

/// <summary>
/// Provides extension methods and utility methods for RhythmBase types.
/// </summary>
public static class Extensions
{
	extension(JsonException)
	{
		/// <summary>
		/// Throws a <see cref="JsonException"/> if the reader's current token type does not match any of the expected types.
		/// </summary>
		/// <param name="reader">The JSON reader to check.</param>
		/// <param name="expectedTokenType">The acceptable token types.</param>
		/// <returns>The current token type if it matches.</returns>
		[Conditional("DEBUG")]
		[DebuggerHidden]
		[StackTraceHidden]
		public static void ThrowIfNotMatch(ref Utf8JsonReader reader, params ReadOnlySpan<JsonTokenType> expectedTokenType)
		{
			ReadOnlyEnumCollection<JsonTokenType> types = new(expectedTokenType);
			if (types.Contains(reader.TokenType))
				return;
			byte[] result = reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan.ToArray();
			string message = $"Expected token {string.Join(", ", types)} but got {reader.TokenType} {Encoding.UTF8.GetString(result)}, at byte position {reader.TokenStartIndex}.";
			throw new JsonException(message);
		}
	}
	/// <summary>
	/// Gets the read-only enum collection of event types for the specified event and target types.
	/// </summary>
	/// <typeparam name="TEvent">The event type. Must implement <see cref="IEvent{TType, TBeat}"/>.</typeparam>
	/// <typeparam name="TTarget">The target event type. Must implement <see cref="IEvent{TType, TBeat}"/>.</typeparam>
	/// <typeparam name="TType">The event type enum. Must be a struct and an enum.</typeparam>
	/// <typeparam name="TBeat">The beat type. Must be a struct and implement <see cref="ITickTime{TBeat}"/>.</typeparam>
	/// <returns>A <see cref="ReadOnlyEnumCollection{TType}"/> containing the event types.</returns>
	public static ReadOnlyEnumCollection<TType> TypesOf<TEvent, TTarget, TType, TBeat>()
			where TEvent : IEvent<TType, TBeat>
			where TTarget : IEvent<TType, TBeat>
			where TType : unmanaged, Enum
			where TBeat : struct, ITickTime<TBeat>
	{
		//if (typeof(TType) == typeof(RhythmDoctor.EventType))
		//    return RhythmDoctor.Utils.EventTypeUtils.ToEnums(typeof(TType)) as ReadOnlyEnumCollection<TType>? ?? [];
		//else if (typeof(TType) == typeof(Adofai.EventType))
		//    return Adofai.Utils.EventTypeUtils.ToEnums(typeof(TType)) as ReadOnlyEnumCollection<TType>? ?? [];
		//else if (typeof(TType) == typeof(BeatBlock.EventType))
		//    //return BeatBlock.Utils.EventTypeUtils.ToEnums(typeof(TType)) as ReadOnlyEnumCollection<TType>? ?? [];
		//    throw new NotImplementedException();
		//else
		throw new NotSupportedException($"Unsupported event type enum: {typeof(TType)}");
	}

	extension(float? e)
	{
		/// <summary>
		/// Null or equal.
		/// </summary>
		/// <param name="obj">another item.</param>
		/// <returns>
		/// <list type="table">
		/// <item>When neither item is empty,<br />Returns true only if both are equal</item>
		/// <item>when one of the two is empty,<br />Returns true.</item>
		/// <item>when both are empty,<br />Returns false.</item>
		/// </list>
		/// </returns>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool NullableEquals(float? obj) => (e != null && obj != null && e.Value == obj.Value) || (e == null && obj == null);
	}
	private static volatile string _cacheDirectoryPrefix = "RhythmBaseTemp_Zip_";
	private static volatile string _cachePath = Path.GetTempPath();
	private static readonly ConcurrentDictionary<string, byte> _activeTempDirectories = new(StringComparer.Ordinal);
	extension(Config)
	{
		/// <summary>
		/// Gets or sets the prefix used for naming temporary cache directories created by the application.
		/// </summary>
		/// <remarks>Customize this value to avoid naming conflicts with other applications that may use similar
		/// directory naming conventions.</remarks>
		public static string CacheDirectoryPrefix
		{
			get => _cacheDirectoryPrefix; set
			{
				if (string.IsNullOrWhiteSpace(value))
					throw new ArgumentException("CacheDirectoryPrefix cannot be null, empty, or whitespace.", nameof(value));
				if (Path.GetInvalidFileNameChars().Any(value.Contains))
					throw new ArgumentException("CacheDirectoryPrefix cannot contain invalid path characters.", nameof(value));
				_cacheDirectoryPrefix = value;
			}
		} 
		/// <summary>
		/// Gets or sets the path to the directory used for caching temporary files.
		/// </summary>
		/// <remarks>
		/// Defaults to the operating system's temporary directory as returned by <see cref="Path.GetTempPath"/>.
		/// Consumers may override this path to direct cache files to a specific location; ensure the
		/// configured directory exists and the application has appropriate read/write permissions.
		/// </remarks>
		/// <value>
		/// A string representing an absolute or relative filesystem path used for temporary cache files.
		/// </value>
		public static string CachePath { get => _cachePath; set => _cachePath = value; } 
		internal static DirectoryInfo GetTempDirectory() => new(Path.Combine(_cachePath, _cacheDirectoryPrefix + Guid.NewGuid().ToString("N")));
		/// <summary>
		/// Creates a uniquely named temporary directory under the configured cache path and tracks it as active.
		/// </summary>
		/// <returns>The created temporary directory.</returns>
		public static DirectoryInfo CreateTempDirectory()
		{
			string cachePath = _cachePath;
			string prefix = _cacheDirectoryPrefix;
			DirectoryInfo directory = new(Path.Combine(cachePath, prefix + Guid.NewGuid().ToString("N")));
			directory.Create();
			_activeTempDirectories[directory.FullName] = 0;
			return directory;
		}
		/// <summary>
		/// Marks a temporary directory as no longer active so <see cref="ClearCache"/> may remove it.
		/// </summary>
		/// <param name="path">The temporary directory path to release.</param>
		public static void ReleaseTempDirectory(string? path)
		{
			if (string.IsNullOrEmpty(path))
				return;
			try
			{
				_activeTempDirectories.TryRemove(Path.GetFullPath(path), out _);
			}
			catch
			{
				_activeTempDirectories.TryRemove(path!, out _);
			}
		}
		/// <summary>
		/// Deletes all cached directories that match the current prefix within the cache path.
		/// Active temporary directories created by <see cref="CreateTempDirectory"/> are skipped.
		/// </summary>
		public static void ClearCache()
		{
			string cachePath = _cachePath;
			string prefix = _cacheDirectoryPrefix;
			try
			{
				foreach (string dir in Directory.GetDirectories(cachePath, prefix))
				{
					string fullPath;
					try
					{
						fullPath = Path.GetFullPath(dir);
					}
					catch
					{
						continue;
					}
					if (_activeTempDirectories.ContainsKey(fullPath))
						continue;
					try
					{
						Directory.Delete(dir, true);
					}
					catch { }
				}
			}
			catch { }
		}
	}
}
