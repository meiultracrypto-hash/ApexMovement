# Windows 构建与验证

推荐在可写且全新的目录里解压源码。构建脚本从主项目读取源文件、程序集引用和资源清单。它使用 PowerShell 自带的 Roslyn 编译程序集，使用 Windows .NET Framework 的 C# 编译器生成资源工具。无需旧版程序、预编译项目 DLL、Git 历史、Visual Studio 或 NuGet 还原。

## 环境

- 本机验证环境为 Windows、PowerShell 7.7.0、.NET Framework 4.8.09032。脚本最低声明 PowerShell 7.4，尚未逐版本验证。请使用 `pwsh`，Windows PowerShell 5.1 不适用。
- 检查 `%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe` 及同目录中的框架程序集。原项目文件的目标版本为 4.5.2 和 4.0，此脚本实际使用本机框架程序集，未验证在旧版运行时上的兼容性。
- 从仓库根目录运行。构建输入包含受信任的 WinForms 资源，请先审查来源。

```powershell
pwsh -NoProfile -File .\build.ps1
pwsh -NoProfile -File .\tests\run.ps1
```

运行时只需 `artifacts\single\ApexMovement.exe`，中间文件在 `artifacts\obj`。Hooking 和 Clipper 源码直接参与主程序编译。窗体、训练图集、复盘模板、布局、样式、图片、许可证、贡献者和隐私说明内嵌在程序集里。程序直接读取这些资源，保存自定义布局时才写出用户修改。

新安装将配置与复盘放在 `%LOCALAPPDATA%\ApexMovement`。已有安装沿用原目录。旧项目的 `KeyboardState.CheckKeys` 有提前返回，编译器会给出 CS0162 警告，原有按键处理行为保持不变。

## 测试层次

| 命令 | 范围 |
|---|---|
| `pwsh -File .\tests\run.ps1` | 单文件依赖、内置资源逐字节比对、布局读取及覆盖、输入判定、分组、合成 40 分钟存储和示例 HTML |
| `pwsh -File .\tests\run.ps1 -Desktop` | 追加隔离桌面上的 WinForms 显示、许可、按键设置、模拟录制、训练与跳转测试 |
| `pwsh -File .\tests\run.ps1 -Browser` | 包含前两项，再由 Playwright 检查 HTML 图表、导航、筛选和空数据 |

每次运行创建独立的 `artifacts\tests\<随机标识>`。其中 `demo.html` 是模拟对局。桌面测试需要可创建 Windows 桌面的交互式会话。浏览器测试还需要 Node.js、Playwright 和 Chromium。可在本地安装测试依赖，测试完成后无需把它们随程序分发。

```powershell
npm install --prefix tests --no-save --package-lock=false playwright@1.62.1
.\tests\node_modules\.bin\playwright.cmd install chromium
pwsh -NoProfile -File .\tests\run.ps1 -Browser
```

本机验证使用预装的 Playwright 1.62.1。已安装 Chrome 时可将环境变量 `CHROME_PATH` 指向其绝对路径，跳过 Chromium 下载。测试不要求启动 Apex。模拟结果不能替代实战兼容性测试。

## 可编辑资源

正常编译使用已入库的图集和图标。要修改或重建它们，在 Windows PowerShell 7 会话中执行以下命令。脚本会覆盖对应的生成文件。

```powershell
python -m pip install numpy==2.3.4 scipy==1.16.3 Pillow==12.0.0
python .\tools\guide_models.py
New-Item -ItemType Directory -Force artifacts\obj | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /r:System.Drawing.dll /out:artifacts\obj\GenerateIcon.exe tools\GenerateIcon.cs
.\artifacts\obj\GenerateIcon.exe
```

图集在 Python 3.12.6 下验证。图标生成器使用与训练场相同的图形元素，写入 7 种尺寸。窗体和 EXE 引用同一个图标文件。版本由 [BuildVersion.cs](../BuildVersion.cs) 集中维护。
