# ApexMovement

**Windows 键鼠身法复盘与训练工具。** 录制一段 Apex Legends 对局，在时间线上找出哪一步换向偏了、哪次滚轮输入与 W 重叠，再从复盘跳到对应训练。

> 本项目衍生自 **Eric “ThoNohT” Bataille** 及贡献者开发的 [NohBoard](https://github.com/ThoNohT/NohBoard)，基于 [v1.3.0](https://github.com/ThoNohT/NohBoard/tree/v1.3.0)。由 [meiultracrypto-hash](https://github.com/meiultracrypto-hash) 独立开发和维护，属非官方衍生发行。与 NohBoard 官方、EA、Respawn 和 apexmovement.tech 无隶属或背书关系。

[下载 Windows 单文件 EXE](https://github.com/meiultracrypto-hash/ApexMovement/releases/latest/download/ApexMovement.exe) · [源码与校验值](https://github.com/meiultracrypto-hash/ApexMovement/releases/latest) · [快速开始](#快速开始) · [构建与测试](docs/BUILD.md) · [数据与隐私](docs/PRIVACY.md) · [贡献者](AUTHORS.md) · [GPL v2](LICENSE) · [第三方声明](THIRD_PARTY_NOTICES.md)

![左手训练示例，右向左前旋时点按 S，保留 A 并配合滚轮前进](docs/images/front.png)

*本页截图由合成输入生成。上图以 0.5× 速度练习右→左前旋。*

## 从复盘到训练

下图中，起跳前已按住 D。起跳后 41 ms 按下 W，82 ms 按下 A，114 ms 释放 D，135 ms 释放 W，163 ms 点按 S 并上滚。时间线把每次按下、松开和滚轮脉冲分开显示，方向图则显示它们合成的方向。点击 **跟练这一跳** 可打开对应预设。

![合成复盘示例，动作序列、方向轨迹、按键持续时间与逐次输入说明](docs/images/review.png)

| 想知道什么 | 去哪里看 |
|---|---|
| 换向为什么容易丢速度 | Lurch 轨迹和逐键夹角。90° 标黄，大于 90° 标红。可按问题类型定位动作 |
| 是哪一段节奏偏慢 | 对照满强度、衰减与 Air Strafe 区间，区分单次动作和连续序列 |
| 滚轮前进有多少次受到 W 干扰 | 全场 Tap Strafe 冲突占比，含 Lurch，动态排除疑似滚轮回正。最后一次重叠后仍有至少两次有效前进脉冲可免计 |
| 有多少次 Lurch 同时开火 | 每次有效 Lurch 最多记一次，按有开火的动作数除以有效动作数 |
| 跳蹲间隔是否稳定 | Superglide 的最常见间隔、中间 80% 区间和按指定 FPS 推算的概率。两键相隔超过 33 ms 时排除 |
| 怎样练习 | 左手训练支持四种左右前后旋、准备时间、0.1× 至 1× 慢放和示范。自由训练可检查角度与 W 冲突。另有 Superglide 训练 |

**计时方式**　从 2.3.3 起，录制和训练在收到输入时读取单调时钟，以整数毫秒计算间隔。复盘中的小数帧目标和偏差来自 FPS 换算。设备上报和消息排队会影响实测间隔。旧报告保留原始统计，无法补回当时丢失的时间精度。

程序根据键鼠输入推断动作。图中的方向、滑铲类型、收枪状态和成功率均有误差，无法确认游戏内速度、实际离地时刻、碰撞或攀爬结束帧。

## 快速开始

在 Windows 上下载 [ApexMovement.exe](https://github.com/meiultracrypto-hash/ApexMovement/releases/latest/download/ApexMovement.exe)，直接运行。已在 Windows 11、.NET Framework 4.8 系列上测试。复盘使用默认浏览器。上游来源说明见[第三方声明](THIRD_PARTY_NOTICES.md)。

1. 首次启动使用内置的 `joao7yt / fps` 布局和 `clean-black_clean-white` 样式。右键选择 **Load Keyboard** 切换布局。默认英文。未录制时可在 **Language → 简体中文** 切换语言。新复盘使用录制时的语言，已有 HTML 不变。
2. 在 **Recording keybinds / 录制键位设置** 里核对主副键。默认滚轮下跳跃、滚轮上前进、空格跳跃、WASD 移动、左 Ctrl 或 C 蹲下，鼠标左右键开火与开镜。Superglide 单独设置，默认空格和左 Ctrl、144 FPS。
3. 右键选择 **Start recording / 启动录制**，或勾选 **Auto-record when Apex starts / 检测到 Apex 时自动录制**（默认关闭）。启用时若 Apex 已在运行会立即开始。黄点表示等待游戏，蓝点表示游戏在后台，红点表示正在记录游戏前台输入。
4. 退出 Apex 或选择 **Stop recording / 关闭录制** 会保存并打开本地 HTML。切出游戏只暂停前台采集。手动停止后，本次游戏进程不会自动重录，仍可手动开始。也可以使用 **查看最近复盘** 或 **打开录制目录**。
5. 不开游戏时可直接进入 **训练场**。Enter 开始，Esc 停止或退出，长按 R 清空训练统计。首次从浏览器跳转可能需要确认打开本地应用。

新安装的数据存放在 `%LOCALAPPDATA%\ApexMovement`。升级时退出旧程序，将新版 EXE 放在原目录即可继续使用原有设置和录制。自定义布局可以覆盖同名内置资源。自行编译请参阅[构建说明](docs/BUILD.md)，产物为 `artifacts\single\ApexMovement.exe`。

**全场复盘**　拖动 Lurch 时间轴上的窗口或拉伸两端，默认显示 8 分钟。也可从问题排行、擅长扇区或连续动作定位到单次输入。「表现对比」对照历史与本次，给出顺、逆时针擅长路线。弧段成功率按相邻 45° 换向且在满强度窗口内的比例估算。灰色表示缺少数据。档案只使用包含 A、S、D 和有效上滚前进的完整动作。

**Lurch 档案**　右键选择 **Lurch Profile / Lurch 档案** 打开长期表现，查看方向偏好、换向质量、起步与收尾、输入问题、擅长扇区及路线。自 2.6.0 起，成功保存的复盘会更新累计数据。旧版报告不自动导入。更换复盘目录不会重置档案。

**可选统计**　录制前右键打开 **Optional statistics / 可选统计**。开火参与度、副开火键、Tap Strafe、Superglide 可独立启用，新安装默认全关，升级沿用原副开火键开关。悬停在卡片上查看详情。开火参与度按有效 Lurch 中有开火输入的动作占比计算。副键分别统计全场副键按下占主副键总按下次数的比例，以及有开火的 Lurch 中使用副键的比例。按住不重复计次。

**W 冲突率动态优化**　滚轮跳后 400 ms 内，若反向滚轮前进全部被 W 阻挡，且最后一次重叠后没有在本场阈值内松开 W，视作疑似滚轮回正。该跳从尝试数、冲突数、问题排行及方向统计中排除。释放恰好达到阈值仍计入尝试。空格跳、键盘替代滚轮或已有有效前进的跳跃不受此筛选影响。复位延迟仅用于估计操作意图，不延长游戏窗口。

默认 40 ms。启用 Tap Strafe 统计后，每场只使用最后一次重叠后松开 W、且 75 ms 内出现有效前进的同段滚轮样本，每跳最多一次。最近 12 场有样本的已保存复盘中，至少 3 场且合计至少 20 个样本后，阈值逐步靠近释放延迟的第 90 百分位，每场最多变化 2 ms，范围 20–65 ms。下场起生效，不回算旧报告。个人记录的重置方式见[隐私说明](docs/PRIVACY.md)。

问题排行中展开「W 未松开」下方的快速触发（RT）建议，可查看独立调节和共用灵敏度两种设置的调整方法。

**生效方向**　时间轴上的荧光黄绿色圆角框表示按输入推算仍有方向分量的按键。换向时仍生效的键沿用原框，失效后恢复才分段。上滚按瞬时脉冲显示，S 框上的缺口仅用于对齐滚轮刻度。框线不代表游戏内实际位移或 Lurch 强度。

**方向抵消**　起跳后 400 ms 内，方向键按下、松开或上滚后形成 A+D、W+S 或两组同时抵消，且没有剩余方向时，复盘标黄并注明组合。起跳前按住的方向持续参与判断，上滚只在该次输入中补 W。两组同时抵消按一次输入计。

**复盘存储**　每次录制保存一份完整 HTML，每 5 分钟更新同一文件。右键打开 **Review storage / 复盘存储** 可选择目录、恢复默认目录或查看占用。默认保存到数据目录的 `Recordings`。上限为当前目录下 `Apex-*.html` 合计 100 MB（100,000,000 字节），不递归统计子目录。空间不足时只显示静态浅蓝空心圆和右键菜单提示，不弹窗、不发声。已停止但未保存的复盘暂存于内存，请移走旧复盘或换目录后点击「重试保存」。程序不会自动删除文件，强制退出会丢失尚未写入的内容。分享 HTML 前请阅读[隐私说明](docs/PRIVACY.md)。

## 项目来源与结构

| 来源 | 内容 | 主要位置 |
|---|---|---|
| NohBoard 上游 | 输入显示、布局、样式、编辑器和 WinForms 窗口基础 | [Hooking](Hooking)、[NohBoard](NohBoard)、[keyboards](keyboards) |
| 本地早期改造 | 透明背景、点击恢复边框和标题栏、鼠标图像边缘处理 | [显示控制](NohBoard/Forms/MainForm.Display.cs)、[图像缓存](NohBoard/Extra/ImageCache.cs) |
| ApexMovement 独立开发 | 前台录制、绑定、动作识别、统计、复盘、训练和本地跳转 | [Movement](NohBoard/Movement) |
| 构建与验证 | 版本、资源生成、合成对局与回归测试 | [build.ps1](build.ps1)、[tools](tools)、[tests](tests) |

完整保留截至 v1.3.0 的 302 条上游提交。之后两次本地导入分别对应显示增强版和 ApexMovement 源码快照。详见[作者与贡献](AUTHORS.md)及[上游 README 原件](docs/NohBoard-v1.3.0-README.md)。原件中的支持、捐赠和发布链接均属于上游。

## 许可与参与

整体衍生程序按 [GNU GPL 第 2 版](LICENSE) 条件提供，不附带担保。保留原文件允许选择后续版本的声明和第三方的独立许可。程序内可在 **关于与许可** 查阅全文。提交问题时请提供版本、键位和最小复现步骤，优先用合成样本代替个人复盘。

[变更记录](CHANGELOG.md) · [发行核对表](docs/RELEASE.md)
