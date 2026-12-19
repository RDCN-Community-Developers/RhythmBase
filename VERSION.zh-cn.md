#### \[ [English](./VERSION.md) | 中文 \]

### 20261219 未发布
- 添加 MSBuild 引用切换开关（`RhythmBaseUseProjectReferences`、`RhythmBaseLocalFeed`、`RhythmBaseConsumer`）及兼容 Unity/Mono 的特性编译分支（`RHYTHMBASE_NO_GENERIC_ATTRIBUTES`）
- Diff 现在会比较 `ModelPath`，并补充对应测试
- 将解压文件的生命周期管理从 `Chart` 迁移到 `Level`，移除已废弃的 `Chart.Dispose`
- 将 `RhythmBase.Generator` 更名为 `RhythmBase.Analyzer`，新增 `LevelDisposeAnalyzer`（`RB1001`/`RB1002`）检测未释放的解压关卡
- 将 `OfEvent<T>()` 迁移为 `OfType<T>()`，旧方法保留为弃用别名
- 将 JSON 专用配置从核心关卡配置拆分到 `JsonLevelReadConfig` 和 `JsonLevelWriteConfig`，核心配置不再包含 JSON 类型
- 在生成的枚举/数组读取器及 Rhythm Doctor 转换器中完善 `JsonStrictness` 三档策略（Strict/Corrective/Fallback），包括未知属性与升级处理
- 新增 Adofai 的 `ColorGradientConverter` 和 `ValueRangeConverters`，并修复 `ForwardEvent`/`ForwardTileEvent` 的原始数据与头部字段读取
- 修复 Rhythm Doctor 解析与升级兼容：
    - 旧版 `Sprites` tab 值和 `ReorderSprite` 事件名升级为 `Decorations`/`ReorderDecoration`，版本 68 严格模式下拒绝旧值
    - 恢复 `Comment` 的装饰目标绑定解析
    - 修正 `AddClassicBeat.Swing` 序列化条件及若干事件/属性解析细节
    - 修正 `SetVfxPreset` 能力标志：`TileN` 输出 `amount`，仅支持该能力的预设输出 `xySpeed`
- 补充严格模式、配置拆分、源生成管道、Diff、释放分析、`OfType`、tab 升级及 VFX 序列化等回归测试

### 20261106 v1.3.13
- 添加 Diff 框架（`DiffModel`、`DiffCollector`、`ChartDiffer`、`LevelDiffer`）及源生成的 `[Diffable]` 支持
- 使用 ANTLR 语法重写表达式求值、条件表达式及 `CallCustomMethod` 的解析与求值
- 添加 Playhead/Playerhead 模拟运行模块，包括变量、条件求值、事件调度以及房间/行/文本/音频/特效/窗口模块
- 将语言与 Playhead 实现分离为 `RhythmBase.RhythmDoctor.Lang` 和 `RhythmBase.RhythmDoctor.Playhead` 项目
- 添加 `JsonUnitAttribute`，在序列化时自动进行原始值与模型值的单位转换，支持复合成员以及自定义正反转换函数
- 添加 `ValueRangeAttribute` 元数据并标注事件与关卡模型的数值范围
- 实现 `AdofaiUpgrader`，按版本执行旧格式规范化（包括 `pathData` 转 `angleData`、`enabled` 转 `active` 以及旧版开关），添加 `AdofaiPathData`，并重写 Adofai `TickTime`
- 将源生成器的读写代码生成逻辑重构为基于 `SyntaxFactory`（`ReadSyntax`、`WriteSyntax`、`SyntaxHelpers`）
- 添加 `PulseFreeTimeBeat.IsBombBeat`/BombBeat 检测，修复 CustomPulse 阈值、浮动文字行重置与成员打印
- 解决方案迁移到 `.slnx`，并添加 CI 发布流程

### 20260930 v1.3.12
- 添加全局 JSON 升级管道（`JsonUpgrading`）及按版本执行的 `RhythmDoctorUpgrader` 和 `BeatBlockUpgrader`
- 重做 `SetGameSound` 的读写与旧格式迁移：扁平音频字段及 `soundSubtypes` 数组会规范化为 `soundType` 加按位置排列的 `sounds`
- 添加旧版 `SetGameSound` 修复，包括分组音效别名、版本 <= 42 的 `Stick`/`ClosedHat` 重命名及版本 <= 9 的音量缩放
- 修复生成的 `Calculator`/`TickTime` 与 `BeatCalculator` 中 BPM/CPB 缓存重算异常
- 修复房间或窗口数量过大时 `Order` 溢出的异常
- 重构 `Room`、`RoomHeight` 和 `SingleRoom` 的存储方式，便于未来扩展房间数量

### 20260926 v1.3.11-alpha9
- 将 Rhythm Doctor 默认关卡版本更新至 v68，添加文本装饰模型（`DecorationType`、`SetText`、`TintText`、`SetFont`、`AdvanceTextDecoration`、`GoToLevel`/`GoToLevelAction`）；将 `ReorderSprite` 重命名为 `ReorderDecoration`
- 拆分 `Level` 与 `Chart` 职责（`Level` 管理多个 Chart，`Chart` 保存行/事件/装饰/条件），添加 `ChartCollection`/`ChartFileNaming`
- 将配置结构由 `Settings` 调整为 `Config`，修复启用或禁用 `SetCrotchetsPerBar`/`BaseBeatsPerMinute` 后缓存滞留的问题
- 添加 `LinkRows` 事件、条件索引校验及关卡版本存在性校验
- 将大量关卡、TickTime、BeatCalculator 与升级器逻辑迁移到源生成模板
- 将条件重写为 record 类型，并通过 `ITextEvent` 统一 `FloatingText` 与 `SetText` 的 API
- 添加 `Hit.IsCompatible` 和 `Hit.Merge`，重写 `AddOneshotBeat.Hits` 求值，将 `Hit.Beat` 重命名为 `Hit.Tick`，并修复自由拍/摇摆拍计算问题
- 修正 `SetVfxPreset` 属性命名与能力元数据，添加音效组映射，补充 `HideRow.Shake`，并修复 RDPointE 与表达式括号序列化
- 添加快照发布流程，修复 zip 资源打包与文本精灵轴点问题

### 20260708 v1.3.11-alpha8
- 添加兼容/修正读取模式（`JsonStrictness`：`Strict`/`Corrective`/`Fallback`），使 Forward 事件携带真实事件类型
- 添加 `ZipStream` 读写 API 与 JSON 数据源抽象
- 移除事件中对 Row/Decoration 的直接引用，并修复内部存储与索引
- 为行与装饰集合添加 `Insert`，并同步 `Remove`/`RemoveAt` 行为
- `Condition` 索引器现在可直接赋值
- 添加简化的 `TypeConverterRegistry.Write` 重载，修复严格模式下定长数组元素未被消费的异常，并将 CI/发布流程更新为 Trusted Publishing

### 20260628 v1.3.11-alpha7
- 重写条件及条件集合（`ConditionalList`），修复早期遗留的条件处理问题
- 将大部分关卡逻辑生成迁移至源生成器
- 添加全局升级器基类（`BackwardCompatibleMetadataJsonConverter`）及事件向下兼容钩子
- 添加 BeatBlock 旧版本迁移及小驼峰枚举变体序列化支持
- 移除 `PaletteColor.Value` 与到 `Color` 的隐式转换，添加与 `System.Drawing.Color` 的显式转换
- 将共享的 .NET Standard 兼容源码移至父级目录，并整理命名空间与编译警告

### 20260619 v1.3.11-alpha6
- 添加未处理字段注册表及旧数据自定义字段处理器（如 `Tint` 透明度、`SetVfxPreset.speed` 转 `amount` 等）
- 为 `PlaySong` 应用音频属性展开，并添加自定义未知字段读取参数
- 为 `Row` 与 `Decoration` 添加额外数据索引器及序列化支持
- 恢复旧版字段与兼容情况，包括 `HeartExplodeIntervalType.Disabled`、`SetGameSound` 的 `soundSubtypes` 别名及缺失的事件/主题/角色项
- 将 `Bookmark.Beat` 重命名为 `Tick`，并修复书签缩进
- 将共享常量下放到各附属包的 `Constants` 类，修复 zip 流读取，向量化/优化 `JsonCompactStream` 内存分配，并移除 JSON 选项中的尾随逗号允许配置

### 20260613 v1.3.11-alpha5
- 完成 Adofai 基础序列化并修复大量 Adofai 转换器与 Forward 事件；将 `Adofal` 项目目录更名为 `Adofai`
- 实现 Rizline 模型与基础序列化
- 适配 BeatBlock 序列化，并添加枚举直接转 UTF-8 字符串的方法
- 扩展 `EnumCollection` 以支持负数枚举值和 `ulong` 存储
- 添加 `JsonFlatten` 对象展开支持及初版 JSON 严格度配置（当时为 `Strict`/`Relaxed`）
- 提升旧版关卡兼容性：字符串版本号、`Room = -1`、空 `SingleRoom`、短 `PlayerTypeGroup`、Narration 大小写变体、评级描述匹配、缺失的特效预设属性及房间索引越界
- 补充缺失属性与 XML 文档，并修复导出时 zip 未能完全覆盖/写入文件的问题

### 20260530 v1.3.11-alpha4
- 将单体项目拆分为核心 `RhythmBase` 以及独立的 `RhythmBase.RhythmDoctor`、`RhythmBase.Adofai`（最初误拼为 `Adofal`）、`RhythmBase.BeatBlock`、`RhythmBase.Rizline` 项目
- 基本实现 BeatBlock 关卡写入
- 添加 JSON 缩进对齐输出（`WriteAligned`/`NoIndentScope`），并修复 BeatBlock 格式化问题
- 添加 `u8` JSON 字面量优化，并移除关卡设置中的读写事件钩子
- 移除 BeatBlock 中弃用及高级事件模型
- 修复 BOM 解码缺失及 Rhythm Doctor 异常 JSON 流的问题

### 20260420 v1.3.11-alpha3
- 修复部分配置（如编码器、缩进等）不生效的异常
- 修复可空类型属性序列化时找不到对应的序列化器而默认写入空值的异常
- 添加统一的序列化器生成器配置接口

### 20260420 v1.3.11-alpla2
- 重构序列化器生成器
- 移除 MacroEvent 事件类型
- 补充 .NET Standard 2.0 兼容
- 修复特定条件下触发更改 BPM 导致的异常
- 添加 PlayerTypeGroup 构造方法
- 修复 PaletteColor 和 PaletteColorWithAlpha 索引色和自定义颜色反转的问题

### 20260405 v1.3.11-alpha1
- 同步 Rhythm Doctor 关卡版本
- 为 LevelReadConfig 和 LevelWriteConfig 添加自定义序列化接口

### 20260330 v1.3.10
- 修复以下事件模型的异常
    - CallCustomMethod 不再实现 IRoomEvent 接口
    - TagAction 适配新的枚举类型
    - FloatingText.Position 属性命名不统一
    - TextExplosion.Speed 属性默认值不正确
    - ReorderWindows.Order 属性默认值不正确
    - ReorderRooms.Order 属性默认值不正确
    - ReorderRow.Tab 属性值不正确
    - SetVFXPreset 属性可空
- 添加类型 RDExpressionBuilder，用于辅助表达式构造
- RDLevel 现已支持从 JsonDocument 加载
- RoomHeight 可以直接使用元组声明并隐式转换
- 缓存目录名添加合法性检查
- BaseDecorationAction 通过父 Decoration 获取其 Y 属性值
- 修复 EventEnumerator\<TEvent\> 边界问题
- 添加 ITintEvent 接口，用于统一 PaintHands/Tint/TintRows 事件属性
- 修复 AddClassicBeat 的 Splitted 扩展方法不按 Length 属性拆分的异常
- 修复调整拍号时 Bookmark 不会随之调整的问题
- 修复导出为压缩包时不会打包精灵素材的问题
- 为 .NET Standard 添加 RDLine<TStyle>.Deserialize 扩展方法适配
- 修复 BeatCalculator 计算异常
- RDBeat 类型可以用元组声明并隐式转换了
- 添加 Row 事件的 Y 属性指向 Row 在其所在房间的索引
- 修复 Order 类型无法表示窗口数量超过 4 的情况
- 添加 Corner 类型，用于适配 SetRoomPerspective

### 20260320 v1.3.9-patch2
- 修复 BeatCalculator 计算异常

### 20260319 v1.3.9-patch1
- 修复 .NET Standard 2.0 下 Nuget 错误打包异常

### 20260319 v1.3.9
- 将所有枚举类型移动到了父级命名空间下
- 修复在自动拍号修复时不会触发修改事件的异常
- 移除了弃用的方法

### 20260306 v1.3.9-alpha2
- 修复以下事件模型的异常
    - Move.Pivot 属性类型不正确
    - NarrateRowInfo.CustomRowLength 属性缺失
    - NewWindowDance.Position 属性类型不正确
    - TintRows.HeartTransition 属性缺失
    - TintRows.Rooms 属性默认值不正确
    - WindowResize.Pivot 属性类型不正确
    - FloatingText.Id 属性补充
    - AdvanceText.Duration 属性类型不正确
- 添加 PaletteColorWithAlpha 类型，并同步至相关事件模型
- 修改 RDCharacter 默认值的行为
- 移除坐标转换方法

### 20260306 v1.3.9-alpha1
- 修复移除事件时事件的节拍失效的异常
- 修复以下事件模型的异常
    - SetCrotchetsPerBar.CrotchetsPerBar 下限调整为 1
    - MoveCamera.Angle 属性类型不正确
    - AddOneshotBeat 部分属性未参与序列化
- 重写 BeatCalculator
- RDCharacter 添加判等方法
- 修复 RDBeat 缓存值标记错误异常
- 修复找不到文件夹资源的异常
- 序列化逻辑优化

### 20260226 v1.3.8
- 修复 Row 和 Decoration 序列化逻辑
- FileReference 添加判等方法
- 添加部分类型的集合表达式声明方式

### 20260208 v1.3.7
- 修复以下事件模型的异常
    - NewWindowDance.Tab 默认为 Actions 而不是 Windows
    - WindowResize.Tab 默认为 Actions 而不是 Windows
- 添加 LevelWriteConfig.EnableUnsafeRelaxedJsonEscaping 方法，用于启用或禁用 html 非安全字符转义
- 修复 RDBeat 比较时缓存失效异常
- 修复 RDRange 范围异常
- 修复 TimesExecuted 条件的序列化异常
- 修复 RDLevel.Add 重载异常

### 20260128 v1.3.6
- 所有事件类型都更新为记录类型
- 修复以下事件模型的异常
    - PaintHands 部分属性不能禁用
    - Tint 部分属性不能禁用
    - TintRows 部分属性不能禁用
    - MoveCamera.Window 属性缺失
- 优化源生成器逻辑

### 20260120 v1.3.5
- 适配游戏版本 v1.0.4
- 修复以下事件模型的异常
    - AddOneshotBeat 部分属性默认值不正确
    - NewWindowDance.Tab 属性默认值异常
    - ChangeCharacter 部分属性序列化异常
- 修复 RDColor 颜色读取异常
- 部分属性替换为富文本类型

### 20260108 v1.3.4
- 修复以下事件模型的异常
    - AddClassicBeat.Sound 默认值
- 修改 Condition 使用方式
- RDRoom.Default 默认值改为属性
- 添加属性 PaletteColor.PaletteIndex
- 修复枚举常量命名问题

### 20251227 v1.3.3
- 修复以下事件模型的异常
    - NarrateRowInfo.Pattern 属性类型变更
    - AddClassicBeat.Length 属性类型变更
    - ReorderSprite 缺失以下属性
        - LayerType
- 修复 Row/Decoration 事件在加载关卡时丢失其父对象引用的异常
- 将所有枚举类型移动到了类型外部

### 20251215 v1.3.2
- 修复以下事件模型的异常
    - NewWindowDance 无法自定义 Tab 属性
    - SetRowXs 缺失以下属性
        - SyncoPlayModifierOffSound
        - SyncoPitch
    - WindowResize 缺失以下属性
        - ZoomMode
    - BaseWindowEvent 限制 Y <= 3
    - SetGameSound.Tab 属性值错误
- 取消 Row 事件的类型限制，Row 事件现在可以自由放在 Classic 和 Oneshot 类型 Row 上了

### 20251210 v1.3.1
- 修复以下事件模型的异常
    - DesktopColor 继承关系错误
    - ReorderWindows.Order 属性名不正确
    - SpinningRows.Tab 属性值不正确
- 修复窗口事件的继承与部分属性

### 20251209 v1.3.0
- 适配正式版所有事件
- 修复 BeatCalculator 计算异常
- PatternCollection 添加 Length 属性
- Condition 添加隐式创建方法