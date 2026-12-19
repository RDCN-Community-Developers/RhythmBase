#### \[ English | [中文](./VERSION.zh-cn.md) \]

### 20261219 Unreleased
- Added MSBuild reference switches (`RhythmBaseUseProjectReferences`, `RhythmBaseLocalFeed`, `RhythmBaseConsumer`) and a Unity/Mono-compatible attribute branch (`RHYTHMBASE_NO_GENERIC_ATTRIBUTES`)
- Diffing now compares `ModelPath` in addition to values, with corresponding tests
- Moved extracted-archive file lifecycle management from `Chart` to `Level` and removed the obsolete `Chart.Dispose`
- Renamed `RhythmBase.Generator` to `RhythmBase.Analyzer` and added `LevelDisposeAnalyzer` diagnostics (`RB1001`/`RB1002`) for extracted levels that are not disposed
- Renamed `OfEvent<T>()` to `OfType<T>()` and kept the old method as an obsolete alias
- Split JSON-specific options from core level configuration into `JsonLevelReadConfig` and `JsonLevelWriteConfig`, removing JSON types from the core configuration
- Completed the three-mode `JsonStrictness` contract (`Strict`, `Corrective`, `Fallback`) in generated enum/array readers and Rhythm Doctor converters, including unexpected-property and upgrade handling
- Added Adofai `ColorGradientConverter` and `ValueRangeConverters`, and fixed raw payload/header field reading for `ForwardEvent`/`ForwardTileEvent`
- Fixed Rhythm Doctor parsing and upgrade compatibility:
    - Upgraded legacy `Sprites` tab values and `ReorderSprite` event names to `Decorations`/`ReorderDecoration`; strict version 68 input rejects them
    - Restored decoration-target handling for `Comment` events
    - Corrected the `AddClassicBeat.Swing` serialization condition and several event/property parsing details
    - Corrected `SetVfxPreset` capability flags so `TileN` emits `amount`, while `xySpeed` is emitted only for presets that support it
- Added regression tests for strictness policies, configuration separation, generator pipeline, diffing, dispose analysis, `OfType`, tab upgrades and VFX serialization

### 20261106 v1.3.13
- Added a diff framework (`DiffModel`, `DiffCollector`, `ChartDiffer`, `LevelDiffer`) with source-generated `[Diffable]` support
- Redesigned expression and condition evaluation using ANTLR grammars for expressions, conditional expressions and `CallCustomMethod`
- Added the Playhead/Playerhead simulation runtime, including variables, condition evaluation, event scheduling and room/row/text/audio/VFX/window modules
- Split language and Playhead implementations into `RhythmBase.RhythmDoctor.Lang` and `RhythmBase.RhythmDoctor.Playhead`
- Added `JsonUnitAttribute` for automatic raw/model unit conversion, including per-member conversions and custom scale/reverse functions
- Added `ValueRangeAttribute` metadata and annotated ranges across event and level models
- Implemented `AdofaiUpgrader` with version-gated legacy normalization (including `pathData` to `angleData`, `enabled` to `active` and legacy toggles), added `AdofaiPathData`, and reworked Adofai `TickTime`
- Refactored source generator read/write generation to use `SyntaxFactory` (`ReadSyntax`, `WriteSyntax`, `SyntaxHelpers`)
- Added `PulseFreeTimeBeat.IsBombBeat`/bomb-beat detection and fixed CustomPulse threshold, floating-text row reset and member printing
- Switched the solution to `.slnx` and added the CI publishing workflow

### 20260930 v1.3.12
- Added a global JSON upgrade pipeline (`JsonUpgrading`) with version-gated `RhythmDoctorUpgrader` and `BeatBlockUpgrader`
- Reworked `SetGameSound` read/write handling and legacy migration: flat audio fields and `soundSubtypes` arrays are normalized to `soundType` plus positional `sounds`
- Added legacy `SetGameSound` fixes, including grouped sound aliases, version <= 42 `Stick`/`ClosedHat` renames and version <= 9 volume scaling
- Fixed BPM/CPB cache recalculation in generated `Calculator`/`TickTime` and `BeatCalculator`
- Fixed `Order` overflow for large room/window counts
- Refactored `Room`, `RoomHeight` and `SingleRoom` storage to support future room expansion

### 20260926 v1.3.11-alpha9
- Updated the default Rhythm Doctor level version to v68 and added text-decoration models (`DecorationType`, `SetText`, `TintText`, `SetFont`, `AdvanceTextDecoration`, `GoToLevel`/`GoToLevelAction`); renamed `ReorderSprite` to `ReorderDecoration`
- Split `Level` and `Chart` responsibilities (`Level` owns charts, while `Chart` holds rows/events/decorations/conditionals) and added `ChartCollection`/`ChartFileNaming`
- Restructured configuration from `Settings` to `Config`, fixing stale caches after enabling or disabling `SetCrotchetsPerBar`/`BaseBeatsPerMinute`
- Added the `LinkRows` event, condition index validation and level version validation
- Moved large parts of level, tick-time, beat-calculation and upgrader logic into source generator templates
- Reworked conditions into records and unified `FloatingText`/`SetText` through `ITextEvent`
- Added `Hit.IsCompatible` and `Hit.Merge`, rewrote `AddOneshotBeat.Hits`, renamed `Hit.Beat` to `Hit.Tick`, and fixed free/swing beat calculation issues
- Fixed `SetVfxPreset` property naming/capability metadata, added sound group mappings, added `HideRow.Shake`, and corrected RDPointE/expression serialization
- Added the snapshot workflow and fixed zip resource packaging and text-sprite anchor handling

### 20260708 v1.3.11-alpha8
- Added compatibility/corrective read modes (`JsonStrictness`: `Strict`/`Corrective`/`Fallback`) and made Forward events carry their actual event type
- Added `ZipStream` read/write APIs and JSON data source abstractions
- Removed direct Row/Decoration references from event data and fixed internal storage/indices
- Added `Insert` to row and decoration collections and synchronized `Remove`/`RemoveAt` behavior
- Made `Condition` indexers assignable
- Added simplified `TypeConverterRegistry.Write` overloads, fixed strict-mode fixed-length array consumption, and updated CI/release workflows to Trusted Publishing

### 20260628 v1.3.11-alpha7
- Rewrote conditions and conditional collections (`ConditionalList`), fixing legacy conditional bugs
- Moved most level logic generation into the source generator
- Added a global upgrader base (`BackwardCompatibleMetadataJsonConverter`) and event backward-compatibility hooks
- Added BeatBlock legacy-version migration and camel-case enum variant serialization support
- Removed `PaletteColor.Value` and its implicit `Color` conversion, and added explicit conversion with `System.Drawing.Color`
- Moved shared .NET Standard compatibility sources to a parent folder and cleaned up namespaces and warnings

### 20260619 v1.3.11-alpha6
- Added an unhandled-field registry and custom field handlers for legacy data (`Tint` opacity, `SetVfxPreset.speed` to `amount`, and others)
- Applied flattened audio properties to `PlaySong` and added custom unknown-field read arguments
- Added extra-data indexers and serialization to `Row` and `Decoration`
- Restored legacy fields and compatibility cases, including `HeartExplodeIntervalType.Disabled`, `SetGameSound` `soundSubtypes` alias, and missing event/theme/character entries
- Renamed `Bookmark.Beat` to `Tick` and fixed bookmark indentation
- Moved shared constants into package-specific `Constants` classes, fixed zip stream reading, vectorized/memory-optimized `JsonCompactStream`, and removed trailing-comma acceptance from JSON options

### 20260613 v1.3.11-alpha5
- Completed basic Adofai serialization and fixed numerous Adofai converters/forward events; renamed the `Adofal` project directory to `Adofai`
- Implemented Rizline models and basic serialization
- Adapted BeatBlock serialization and added direct enum-to-UTF8-string conversion
- Extended `EnumCollection` to support negative values and `ulong` storage
- Added `JsonFlatten` object flattening support and the initial JSON strictness option (`Strict`/`Relaxed` at the time)
- Improved legacy level tolerance: string versions, `Room = -1`, empty `SingleRoom`, short `PlayerTypeGroup`, case variants of Narration values, rating description matching, missing VFX preset fields and room index bounds
- Added missing properties and XML documentation, and fixed zip overwrite/file writing issues

### 20260530 v1.3.11-alpha4
- Split the monolithic project into `RhythmBase` and separate `RhythmBase.RhythmDoctor`, `RhythmBase.Adofai` (initially misspelled `Adofal`), `RhythmBase.BeatBlock` and `RhythmBase.Rizline` projects
- Implemented basic BeatBlock level writing
- Added JSON indentation/alignment output (`WriteAligned`/`NoIndentScope`) and fixed BeatBlock formatting
- Added `u8` JSON literal optimizations and removed read/write hook events from level settings
- Removed deprecated and advanced BeatBlock event models
- Fixed BOM decoding and malformed Rhythm Doctor JSON stream handling

### 20260420 v1.3.11-alpha3
- Fixed an issue where some configurations (such as encoder, indentation, etc.) did not take effect
- Fixed an issue where nullable type properties could not find the corresponding serializer during serialization and defaulted to writing empty values
- Added a unified serializer generator configuration interface

### 20260420 v1.3.11-alpha2
- Refactored serializer generator
- Removed MacroEvent event type
- Added .NET Standard 2.0 compatibility
- Fixed exception triggered when changing BPM under specific conditions
- Added PlayerTypeGroup constructor
- Fixed reversed index color and custom color issues in PaletteColor and PaletteColorWithAlpha

### 20260405 v1.3.11-alpha1
- Synchronized with Rhythm Doctor level version
- Added custom serialization interfaces for LevelReadConfig and LevelWriteConfig

### 20260330 v1.3.10
- Fixed event model anomalies:
    - CallCustomMethod no longer implements IRoomEvent interface
    - TagAction adapted to new enum types
    - FloatingText.Position property naming inconsistency
    - TextExplosion.Speed property default value incorrect
    - ReorderWindows.Order property default value incorrect
    - ReorderRooms.Order property default value incorrect
    - ReorderRow.Tab property value incorrect
    - SetVFXPreset property nullable
- Added RDExpressionBuilder type for auxiliary expression construction
- RDLevel now supports loading from JsonDocument
- RoomHeight can be declared directly using tuple syntax with implicit conversion
- Added legality check for cache directory names
- BaseDecorationAction retrieves its Y property value from parent Decoration
- Fixed EventEnumerator\<TEvent\> boundary issue
- Added ITintEvent interface to unify PaintHands/Tint/TintRows event properties
- Fixed AddClassicBeat Splitted extension method not splitting by Length property
- Fixed Bookmark not adjusting when changing time signature
- Fixed exported compressed packages not including decoration assets
- Added RDLine<TStyle>.Deserialize extension method adaptation for .NET Standard
- Fixed BeatCalculator calculation anomaly
- RDBeat type can now be declared using tuple syntax with implicit conversion
- Added Y property for Row events pointing to the row's index in its room
- Fixed Order type unable to represent window counts exceeding 4
- Added Corner type for SetRoomPerspective adaptation

### 20260320 v1.3.9-patch2
- Fixed BeatCalculator calculation anomaly

### 20260319 v1.3.9-patch1
- Fixed NuGet packaging error under .NET Standard 2.0

### 20260319 v1.3.9
- Moved all enum types to parent namespace
- Fixed exception where modification events were not triggered during automatic time signature repair
- Removed deprecated methods

### 20260306 v1.3.9-alpha2
- Fixed event model anomalies:
    - Move.Pivot property type incorrect
    - NarrateRowInfo.CustomRowLength property missing
    - NewWindowDance.Position property type incorrect
    - TintRows.HeartTransition property missing
    - TintRows.Rooms property default value incorrect
    - WindowResize.Pivot property type incorrect
    - FloatingText.Id property supplement
    - AdvanceText.Duration property type incorrect
- Added PaletteColorWithAlpha type and synchronized to related event models
- Modified RDCharacter default value behavior
- Removed coordinate conversion methods

### 20260306 v1.3.9-alpha1
- Fixed exception where event beats became invalid when removing events
- Fixed event model anomalies:
    - SetCrotchetsPerBar.CrotchetsPerBar lower limit adjusted to 1
    - MoveCamera.Angle property type incorrect
    - AddOneshotBeat partial properties not participating in serialization
- Rewrote BeatCalculator
- Added RDCharacter equality method
- Fixed RDBeat cached value marking error exception
- Fixed exception for missing folder resources
- Serialization logic optimization

### 20260226 v1.3.8
- Fixed Row and Decoration serialization logic
- FileReference added equality method
- Added collection expression declarations for some types

### 20260208 v1.3.7
- Fixed event model anomalies:
    - NewWindowDance.Tab defaulting to Actions instead of Windows
    - WindowResize.Tab defaulting to Actions instead of Windows
- Added LevelWriteConfig.EnableUnsafeRelaxedJsonEscaping method to enable or disable HTML unsafe character escaping
- Fixed RDBeat comparison cache invalidation exception
- Fixed RDRange range exception
- Fixed TimesExecuted condition serialization exception
- Fixed RDLevel.Add overload exception

### 20260128 v1.3.6
- All event types updated to record types
- Fixed event model anomalies:
    - PaintHands partial properties could not be disabled
    - Tint partial properties could not be disabled
    - TintRows partial properties could not be disabled
    - MoveCamera.Window property missing
- Optimized source generator logic

### 20260120 v1.3.5
- Adapted to game version v1.0.4
- Fixed event model anomalies:
    - AddOneshotBeat partial property default values incorrect
    - NewWindowDance.Tab property default value anomaly
    - ChangeCharacter partial property serialization anomaly
- Fixed RDColor color reading anomaly
- Some properties replaced with rich text types

### 20260108 v1.3.4
- Fixed event model anomalies:
    - AddClassicBeat.Sound default value
- Modified Condition usage
- RDRoom.Default default value changed to property
- Added PaletteColor.PaletteIndex property
- Fixed enum constant naming issues

### 20251227 v1.3.3
- Fixed event model anomalies:
    - NarrateRowInfo.Pattern property type change
    - AddClassicBeat.Length property type change
    - ReorderSprite missing properties:
        - LayerType
- Fixed Row/Decoration events losing parent object references when loading levels
- Moved all enum types outside of types

### 20251215 v1.3.2
- Fixed event model anomalies:
    - NewWindowDance unable to customize Tab property
    - SetRowXs missing properties:
        - SyncoPlayModifierOffSound
        - SyncoPitch
    - WindowResize missing properties:
        - ZoomMode
    - BaseWindowEvent limiting Y <= 3
    - SetGameSound.Tab property value error
- Removed Row event type restrictions; Row events can now be freely placed on Classic and Oneshot type Rows

### 20251210 v1.3.1
- Fixed event model anomalies:
    - DesktopColor inheritance relationship error
    - ReorderWindows.Order property name incorrect
    - SpinningRows.Tab property value incorrect
- Fixed window event inheritance and partial properties

### 20251209 v1.3.0
- Adapted to all official release events
- Fixed BeatCalculator calculation anomaly
- PatternCollection added Length property
- Condition added implicit creation method
