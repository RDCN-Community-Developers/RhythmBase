![logo](RhythmBase_banner.png)

<p align="center">
  <a href="/LICENSE"><img src="https://img.shields.io/github/license/RDCN-Community-Developers/RhythmToolkit" alt="License"></a>
  <a href="https://www.nuget.org/packages/RhythmBase/"><img src="https://img.shields.io/nuget/v/RhythmBase?logo=nuget" alt="NuGet"></a>
  <img src="https://img.shields.io/nuget/dt/RhythmBase" alt="Downloads"/>
</p>

# RhythmBase

#### \[ [English](./README.md) | 中文 \]

> 面向音游关卡开发者的跨格式、强类型、引擎无关的关卡编辑代理库。

RhythmBase 将不同游戏的关卡文件统一为一套可编程模型和 API，让你可以在多个音游格式上获得相似的开发体验。

## 支持格式

| 游戏 | NuGet 包 | 输入形式 |
| --- | --- | --- |
| 节奏医生 | `RhythmBase.RhythmDoctor` | `.rdlevel` / `.rdzip` / `.zip` |
| 冰与火之舞 | `RhythmBase.Adofai` | `.adofai` / `.adozip` / `.zip` |
| BeatBlock | `RhythmBase.BeatBlock` | 多文件目录 / `.bbzip` / `.zip` |
| Rizline | `RhythmBase.Rizline` | 多文件目录 / `.zip` / `.rlz` |

## 核心特性

- **统一的事件模型**：强类型事件、LINQ 查询、事件关系与时间线工具。
- **源生成驱动的序列化**：自动生成事件转换器和类型映射，AOT 兼容、无反射。
- **JSON 与非 JSON 格式统一**：为 JSON 关卡提供专用处理器、序列化器与格式化器；非 JSON 格式保持一致的接口和代码生成体验。
- **高性能**：位图枚举集合与高效的序列化基础设施。
- **跨平台**：基于 .NET Standard 2.0 / .NET 8.0，支持 Windows、Linux、macOS。
- **语义等价优先**：不保证逐字节写回原文件，但追求数据模型层面的等价性。

## 快速开始

四个适配器都提供 `Level` 读写入口和 `FromZip` / `SaveToZip`，但事件的添加方式随各格式的数据结构而不同，下面展示各自可用的写法。读取 ZIP 时建议使用 `using`，以便释放临时解压目录。

<details open>
<summary>节奏医生</summary>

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

// 读取关卡
using var level = Level.FromZip("level.rdzip", readConfig);

// 向主谱面添加事件
level.MainChart.Add(new Comment
{
    Text = "hello",
    CustomTab = Tab.Windows,
    Y = 2,
});

// 保存关卡
level.SaveToZip("out.rdzip", writeConfig);
```

</details>

<details>
<summary>冰与火之舞</summary>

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

// 读取关卡
using var level = Level.FromZip("level.adozip", readConfig);

// 向首个砖块添加事件
level[0].Add(new EditorComment { Comment = "hello" });

// 保存关卡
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

// 读取关卡
using var level = Level.FromZip("level.bbzip", readConfig);

// 向首个谱面变体添加事件
level.Variants[0].Add(new Comment { Text = "hello" });

// 保存关卡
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

// 读取关卡
using var level = Level.FromZip("level.rlz", readConfig);

// 向首个谱面的第一条轨道添加音符
level.Charts[0].Lines[0].Notes.Add(new Tap { FloorPosition = 1 });

// 保存关卡
level.SaveToZip("out.rlz", writeConfig);
```

</details>

## 文档

- [使用教程](docs/Tutorial.zh-cn.md)
- [实现新的关卡类型](docs/Tutorial.zh-cn.md#二实现新的关卡类型)
- [示例代码](RhythmBase.Test/Tutorial.cs)
- [贡献指南](CONTRIBUTING.zh-cn.md)

<details>
<summary>致谢、赞助与相关项目</summary>

感谢 [0x4D2](https://github.com/0x4D25F2) 的大量测试与反馈、[mfgujhgh](https://github.com/mfgujhgh) 的算法指导，以及节奏医生玩家社区的支持。

赞助支持：[爱发电](https://afdian.com/a/obugs)（中国大陆） / [Ko-fi](https://ko-fi.com/obugs)（国际）

相关项目：[RhythmBase.View](https://github.com/OLDRedstone/RhythmBase.View) · [RhythmBase.Addition](https://github.com/RDCN-Community-Developers/RhythmBase.Addition) · [RhythmBase.Lite](https://github.com/RDCN-Community-Developers/RhythmToolkitLite)

</details>
