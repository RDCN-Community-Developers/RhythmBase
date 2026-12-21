// Normalize source/doc text files to UTF-8 (no BOM) with LF line endings.
// Usage:
//   dotnet run normalize-utf8-lf.cs                 # normalize current directory
//   dotnet run normalize-utf8-lf.cs -- --dry-run    # preview only
//   dotnet run normalize-utf8-lf.cs -- --check      # preview, exit 1 if changes needed
//   dotnet run normalize-utf8-lf.cs -- --root <dir> # normalize another directory

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

bool dryRun = false;
bool checkOnly = false;
string root = Directory.GetCurrentDirectory();

for (int i = 0; i < args.Length; i++)
{
	string arg = args[i];
	if (arg is "--dry-run" or "-n")
	{
		dryRun = true;
	}
	else if (arg is "--check" or "-c")
	{
		dryRun = true;
		checkOnly = true;
	}
	else if (arg is "--root" or "-r")
	{
		if (i + 1 >= args.Length)
		{
			Console.Error.WriteLine("Missing value for --root.");
			return 1;
		}
		root = args[++i];
	}
	else if (arg is "--help" or "-h" or "/?")
	{
		Console.WriteLine("Usage: dotnet run normalize-utf8-lf.cs -- [--dry-run|--check] [--root <dir>]");
		return 0;
	}
	else
	{
		Console.Error.WriteLine($"Unknown argument: {arg}");
		return 1;
	}
}

if (!Directory.Exists(root))
{
	Console.Error.WriteLine($"Directory not found: {root}");
	return 1;
}

root = Path.GetFullPath(root);

HashSet<string> extensions = new(StringComparer.OrdinalIgnoreCase)
{
	".cs", ".csx", ".csproj", ".props", ".targets", ".slnx", ".sln",
	".json", ".md", ".txt", ".yml", ".yaml", ".xml", ".config",
	".ps1", ".sh", ".cmd", ".bat", ".editorconfig", ".gitattributes", ".gitignore"
};

HashSet<string> exactNames = new(StringComparer.OrdinalIgnoreCase)
{
	".editorconfig", ".gitattributes", ".gitignore", "global.json",
	"nuget.config", "Directory.Build.props", "Directory.Build.targets",
	"Directory.Build.local.props"
};

HashSet<string> excludedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
{
	".git", ".vs", ".idea", ".kilo", "bin", "obj", "node_modules", "temp", "tmp"
};

UTF8Encoding utf8NoBom = new(false);
UTF8Encoding utf8Strict = new(false, true);
int scanned = 0;
int modified = 0;
int unchanged = 0;
int skipped = 0;
int errors = 0;
List<string> changedFiles = [];

Stack<string> pending = new();
pending.Push(root);

while (pending.Count > 0)
{
	string directory = pending.Pop();

	IEnumerable<string> files;
	try
	{
		files = Directory.EnumerateFiles(directory);
	}
	catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
	{
		errors++;
		Console.Error.WriteLine($"Cannot read directory: {directory} ({ex.Message})");
		continue;
	}

	foreach (string file in files)
	{
		string extension = Path.GetExtension(file);
		string name = Path.GetFileName(file);
		if (!extensions.Contains(extension) && !exactNames.Contains(name))
			continue;

		try
		{
			FileAttributes attributes = File.GetAttributes(file);
			if ((attributes & FileAttributes.ReparsePoint) != 0)
				continue;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			errors++;
			Console.Error.WriteLine($"Cannot inspect file: {file} ({ex.Message})");
			continue;
		}

		scanned++;
		byte[] bytes;
		try
		{
			bytes = File.ReadAllBytes(file);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			errors++;
			Console.Error.WriteLine($"Cannot read file: {file} ({ex.Message})");
			continue;
		}

		bool hadBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
		int offset = hadBom ? 3 : 0;
		string text;
		try
		{
			text = utf8Strict.GetString(bytes, offset, bytes.Length - offset);
		}
		catch (DecoderFallbackException)
		{
			skipped++;
			continue;
		}

		bool hadCr = text.Contains('\r');
		string normalized = hadCr ? text.Replace("\r\n", "\n").Replace('\r', '\n') : text;
		byte[] normalizedBytes = utf8NoBom.GetBytes(normalized);

		bool changed = hadBom || !bytes.AsSpan(offset).SequenceEqual(normalizedBytes);
		if (!changed)
		{
			unchanged++;
			continue;
		}

		modified++;
		string relativePath = Path.GetRelativePath(root, file);
		string reason = hadBom && hadCr ? "BOM + CRLF/CR -> UTF-8 LF"
			: hadBom ? "BOM -> UTF-8 LF"
			: "CRLF/CR -> LF";
		changedFiles.Add($"{relativePath} ({reason})");

		if (!dryRun)
		{
			try
			{
				File.WriteAllBytes(file, normalizedBytes);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				modified--;
				changedFiles.RemoveAt(changedFiles.Count - 1);
				errors++;
				Console.Error.WriteLine($"Cannot write file: {file} ({ex.Message})");
			}
		}
	}

	IEnumerable<string> subdirectories;
	try
	{
		subdirectories = Directory.EnumerateDirectories(directory);
	}
	catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
	{
		errors++;
		Console.Error.WriteLine($"Cannot enumerate directory: {directory} ({ex.Message})");
		continue;
	}

	foreach (string subdirectory in subdirectories)
	{
		string directoryName = Path.GetFileName(subdirectory);
		if (excludedDirectoryNames.Contains(directoryName))
			continue;
		try
		{
			FileAttributes attributes = File.GetAttributes(subdirectory);
			if ((attributes & FileAttributes.ReparsePoint) != 0)
				continue;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			errors++;
			Console.Error.WriteLine($"Cannot inspect directory: {subdirectory} ({ex.Message})");
			continue;
		}
		pending.Push(subdirectory);
	}
}

foreach (string changedFile in changedFiles)
	Console.WriteLine(changedFile);

Console.WriteLine();
Console.WriteLine($"Root: {root}");
Console.WriteLine($"Scanned: {scanned}, changed: {modified}, unchanged: {unchanged}, skipped non-UTF8: {skipped}, errors: {errors}");
Console.WriteLine(dryRun ? "Dry run: no files were modified." : "Normalization complete.");

if (checkOnly && modified > 0)
	return 1;
return errors > 0 ? 2 : 0;
