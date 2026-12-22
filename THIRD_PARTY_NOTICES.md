# 第三方代码、资源与许可

ApexMovement 基于 [NohBoard v1.3.0](https://github.com/ThoNohT/NohBoard/tree/v1.3.0)，由 [meiultracrypto-hash](AUTHORS.md) 独立维护。集成的衍生程序按 [GNU GPL 第 2 版](LICENSE) 条件提供，在适用法律允许的范围内不提供担保。原文件授予的后续版本选择权和各第三方许可均保留。以下清单区分当前代码、构建工具、历史参考和运行资源。部分来源仍有待核实，本清单不代表已完成发布审核。

## NohBoard

- [原始提交](https://github.com/ThoNohT/NohBoard/commit/eafcac20d044b131f461cd52cce0c2d27c286b24) 保留 Eric Bataille、Marius Becker 等作者的版权和无担保声明。77 个上游 C# 文件明确允许选择 GPL 第 2 版或后续版本。其他文件请同时参阅各自声明。
- 本地修改涉及透明叠层、输入事件处理、项目配置、程序入口及复盘和训练集成。改动过的上游文件顶部注明具体变更。标注的本地最后修改日取自留存文件的时间戳，2026-12-22 是快照导入和补记日期。早期逐次修改日期无法还原。
- [Geom.cs](NohBoard/Extra/Geom.cs) 保留 **Copyright (c) Prodrive B.V. All rights reserved.** 文件头写作 `Shapes.cs`。上游 [2016 年导入记录](https://github.com/ThoNohT/NohBoard/commit/2a831abcd62a5b7d3bad6528b08546923b89b205) 已含此声明。[后续版本](https://github.com/ThoNohT/NohBoard/blob/6d3a2a445e7527073bba48833333b19174b14373/NohBoard/NohBoard/Extra/Geom.cs) 也保留此头部。尚未找到独立的许可说明或作者澄清，公开分发前需解决这一问题。

## Clipper 6.2.1

[clipper.cs](clipper_library/clipper.cs) 由 Angus Johnson 编写，Copyright Angus Johnson 2010–2014，适用 [Boost Software License 1.0](LICENSES/BSL-1.0.txt)（[标准文本](https://www.boost.org/LICENSE_1_0.txt)）。保留原文件中对 Bala Vatti、Max K. Agoston 及多边形偏移算法论文的致谢。源码包应包含原声明、完整许可和库源文件。

## System.ValueTuple 4.5.0

历史版本的两个项目文件引用 [Microsoft 的 NuGet 包](https://www.nuget.org/packages/System.ValueTuple/4.5.0) 中的 `lib/netstandard1.0/System.ValueTuple.dll`。当前构建已移除该依赖。对应的 [CoreFX 源码](https://github.com/dotnet/corefx/tree/30ab651fcb4354552bd4891619a0bdd81e0ebdbf) 由包内 `version.txt` 标识。

- Copyright (c) .NET Foundation and Contributors。随附包内 [MIT 许可](LICENSES/System.ValueTuple-4.5.0-MIT.txt) 与 [第三方声明](LICENSES/System.ValueTuple-4.5.0-NOTICES.txt)，整理了换行及行末空白。
- 声明文件覆盖 .NET Core 的多项组件，不代表该 DLL 包含其中的每一项。最终依赖清单应以实际构建和分发内容为准。

## gotri

[Eric Bataille 的 gotri](https://github.com/ThoNohT/gotri) 是旧版工程在编译前生成版本信息的独立 Go 工具，仓库附 [GPL 第 2 版](https://github.com/ThoNohT/gotri/blob/e294ba3008b1dcdd89e78d4a8290cbbd643c9491/LICENSE)。[NohBoard 引入的可执行文件](https://github.com/ThoNohT/NohBoard/commit/986600003215729b7e3aad50596e642612dd80a3) 与 [候选源码](https://github.com/ThoNohT/gotri/tree/e294ba3008b1dcdd89e78d4a8290cbbd643c9491) 的包路径和特定错误消息相符。当前源码树已移除该工具。尚未复现该二进制。分发含此二进制的版本或历史前，需处理工具及其所含运行库的对应源码和许可。不得仅依靠此链接替代交付。

## 输入处理参考

[HookManager.cs](Hooking/Interop/HookManager.cs) 的原作者明确注明实现大量参考了 George Mamaladze 的 [CodeProject 示例](https://www.codeproject.com/Articles/7294/Processing-Global-Mouse-and-Keyboard-Hooks-in-C)，并为 NohBoard 重写。相关 Win32 接口说明也保留了 Microsoft 文档链接。

| 可查版本 | 许可证据 |
|---|---|
| [2011 年从 CodeProject 导入的库](https://github.com/gmamaladze/globalmousekeyhook/blob/5c493e3d221510f4a35d948439a53edc1378f1f1/Gma.GlobalMouseKeyHooks/Gma.UserActivityMonitor/AssemblyInfo.cs#L13) | George Mamaladze 在库元数据中明确允许使用、复制、修改和再分发。示例程序有单独的声明。 |
| [2016 年项目快照](https://github.com/gmamaladze/globalmousekeyhook/tree/54c5b5f3666f343a9b88b76392fb2f14f9d54dd7) | README 提及 MIT，仓库内为 [BSD 风格文本](LICENSES/GlobalMouseKeyHook-2016.txt)，Copyright (c) 2004–2015, George Mamaladze。 |
| [2018 年统一声明的提交](https://github.com/gmamaladze/globalmousekeyhook/commit/ef50364f9c72e7eeb42f6e803e65e16c8abb3077) | [MIT 文本](LICENSES/GlobalMouseKeyHook-2018.txt)，Copyright (c) 2010–2018 George Mamaladze。 |

两份文本作为历史参考保留。无法确定上游参考的精确修订版，也没有依据将整个 Hooking 组件改标为 MIT 或 BSD。原 GPL 文件头保持有效。

## 布局、美术与字体

- [keyboards](keyboards) 继承自上游。布局署名见[贡献者](AUTHORS.md)。图像分布于 TheCore、joao7yt、quake、wheels 四组。导入记录包括 [joao7yt](https://github.com/ThoNohT/NohBoard/commit/25cdcc0)、[Quake](https://github.com/ThoNohT/NohBoard/commit/ce0578d)、[TheCore](https://github.com/ThoNohT/NohBoard/commit/96a81dd) 与 [wheels](https://github.com/ThoNohT/NohBoard/commit/2157f04)。提交者和布局署名不足以逐张确认底图的权利来源。
- 上游图标及其嵌入副本保留在历史中。当前应用使用训练场标识，由[图标生成器](tools/GenerateIcon.cs)生成。
- 样式提供 [Razer Blackwidow](https://www.dafont.com/razer-blackwidow.font)、[Biko](https://www.dafont.com/biko.font) 与 [Monotype](https://github.com/Monotype/Monotype_prototype_variable_fonts) 的外部链接。源树未附字体文件。下载和使用遵循各发布方条款。
- [训练图集](NohBoard/Movement/Guide.png) 由[生成脚本](tools/guide_models.py) 在本地计算生成。Python、NumPy、SciPy 和 Pillow 用于生成资源，不随图集嵌入程序。

## 身法资料

[Apex Movement Wiki](https://apexmovement.tech/wiki/catalog) 和 [Superglide Trainer](https://apexmovement.tech/superglidetrainer/) 提供机制及训练思路。制作人员见[致谢](AUTHORS.md)。本地 [GlideStats.cs](NohBoard/Movement/GlideStats.cs) 使用跳蹲间隔直方图和跨一帧的概率模型。99% 上限由 ApexMovement 自行设置。[参考站实现](https://github.com/apexmovement-tech/superglidetrainer/blob/2dd22fb5105fd5cf2d085d631cf095855a489f5c/src/routes/%2Bpage.svelte#L453-L468) 未附可确认的项目级复用许可，本文仅提供来源链接。不得据此推定可以打包站点源码、商标、图片或网页。
