![logo](RhythmBase_banner.png)

<p align="center">
  <a href="/LICENSE"><img src="https://img.shields.io/github/license/RDCN-Community-Developers/RhythmToolkit" alt="License"></a>
  <a href="https://www.nuget.org/packages/RhythmBase/"><img src="https://img.shields.io/nuget/v/RhythmBase?logo=nuget" alt="NuGet"></a>
  <img src="https://img.shields.io/nuget/dt/RhythmBase" alt="Downloads"/>
</p>

# RhythmBase

#### \[ English | [中文](./README.zh-cn.v2.md) \]

> A cross-format, strongly typed, engine-independent level editing proxy library for rhythm game level developers.

RhythmBase unifies level files from different rhythm games into a single programmatic model and API, providing a consistent development experience across formats.

## Supported Formats

| Game | NuGet Package | Input Forms |
| --- | --- | --- |
| Rhythm Doctor | `RhythmBase.RhythmDoctor` | `.rdlevel` / `.rdzip` / `.zip` |
| A Dance of Fire and Ice | `RhythmBase.Adofai` | `.adofai` / `.adozip` / `.zip` |
| BeatBlock | `RhythmBase.BeatBlock` | multi-file directory / `.bbzip` / `.zip` |
| Rizline | `RhythmBase.Rizline` | multi-file directory / `.zip` / `.rlz` |

## Key Features

- **Unified event model**: strongly typed events, LINQ queries, event relationships, and timeline tools.
- **Source-generator-driven serialization**: automatically generated event converters and type mappings, AOT-compatible and reflection-free.
- **Unified JSON and non-JSON support**: dedicated processors, serializers, and formatters for JSON levels; consistent interfaces and code generation for non-JSON formats.
- **High performance**: bitmap enum collections and efficient serialization infrastructure.
- **Cross-platform**: built for .NET Standard 2.0 / .NET 8.0, supporting Windows, Linux, and macOS.
- **Semantic equivalence first**: no byte-for-byte writeback guarantee, but aims for equivalence at the data-model level.

## Quick Start

All four adapters provide `Level` read/write entry points and `FromZip` / `SaveToZip`. Event insertion differs by format data structure; below are working examples for each. When reading ZIP archives, use `using` to release temporary extraction directories.

<details open>
<summary>Rhythm Doctor</summary>

```powershell
dotnet add package RhythmBase.RhythmDoctor
```

```csharp
using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor;
using RhythmBase.RhythmDoctor.Components;
using RhythmBase.RhythmDoctor.Events;

var readConfig = new LevelReadConfig
{
    ZipProcessingMode = ZipProcessingMode.AllEntries,
};
var writeConfig = new LevelWriteConfig();

// Load level
using var level = Level.FromZip("level.rdzip", readConfig);

// Add an event to the main chart (Level.Add is an obsolete forwarding method)
level.MainChart.Add(new Comment
{
    Text = "hello",
    CustomTab = Tab.Windows,
    Y = 2,
});

// Save level
level.SaveToZip("out.rdzip", writeConfig);
```

</details>

<details>
<summary>A Dance of Fire and Ice</summary>

```powershell
dotnet add package RhythmBase.Adofai
```

```csharp
using RhythmBase.Adofai.Components;
using RhythmBase.Adofai.Events;
using RhythmBase.Global.Serialization;

var readConfig = new LevelReadConfig
{
    ZipProcessingMode = ZipProcessingMode.AllEntries,
};
var writeConfig = new LevelWriteConfig();

// Load level
using var level = Level.FromZip("level.adozip", readConfig);

// Add an event to the first tile
level[0].Add(new EditorComment { Comment = "hello" });

// Save level
level.SaveToZip("out.adozip", writeConfig);
```

</details>

<details>
<summary>BeatBlock</summary>

```powershell
dotnet add package RhythmBase.BeatBlock
```

```csharp
using RhythmBase.BeatBlock.Components;
using RhythmBase.BeatBlock.Events;
using RhythmBase.Global.Serialization;

var readConfig = new LevelReadConfig
{
    ZipProcessingMode = ZipProcessingMode.AllEntries,
};
var writeConfig = new LevelWriteConfig();

// Load level
using var level = Level.FromZip("level.bbzip", readConfig);

// Add an event to the first chart variant
level.Variants[0].Add(new Comment { Text = "hello" });

// Save level
level.SaveToZip("out.bbzip", writeConfig);
```

</details>

<details>
<summary>Rizline</summary>

```powershell
dotnet add package RhythmBase.Rizline
```

```csharp
using RhythmBase.Global.Serialization;
using RhythmBase.Rizline.Components;
using RhythmBase.Rizline.Events;

var readConfig = new LevelReadConfig
{
    ZipProcessingMode = ZipProcessingMode.AllEntries,
};
var writeConfig = new LevelWriteConfig();

// Load level
using var level = Level.FromZip("level.rlz", readConfig);

// Add a note to the first line of the first chart
level.Charts[0].Lines[0].Notes.Add(new Tap { FloorPosition = 1 });

// Save level
level.SaveToZip("out.rlz", writeConfig);
```

</details>

## Documentation

- [Tutorial](docs/Tutorial.md)
- [Implementing a New Level Type](docs/Tutorial.md#ii-implementing-a-new-level-type)
- [Sample Code](RhythmBase.Test/Tutorial.cs)
- [Contributing Guide](CONTRIBUTING.md)

<details>
<summary>Acknowledgements, Sponsors, and Related Projects</summary>

Thanks to [0x4D2](https://github.com/0x4D25F2) for extensive testing and feedback, [mfgujhgh](https://github.com/mfgujhgh) for algorithm guidance, and the Rhythm Doctor player community for their support.

Sponsorship: [Afdian](https://afdian.com/a/obugs) (China) / [Ko-fi](https://ko-fi.com/obugs) (International)

Related projects: [RhythmBase.View](https://github.com/OLDRedstone/RhythmBase.View) · [RhythmBase.Addition](https://github.com/RDCN-Community-Developers/RhythmBase.Addition) · [RhythmBase.Lite](https://github.com/RDCN-Community-Developers/RhythmToolkitLite)

</details>
