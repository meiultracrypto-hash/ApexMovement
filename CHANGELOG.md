# 变更记录

## 2.3.3 · 输入计时

- 实战录制与 Superglide 训练改为在收到输入时读取单调时钟，避免旧版消息时间戳导致间隔集中在 0、15 和 16 ms。沿用 1 ms 分箱、±33 ms 配对范围和原有概率公式。
- 录制期间的 Lurch、Tap Strafe、前台时长和切片使用同一计时基准。已有复盘不会被修改。
- 修复训练场将鼠标按键绑定到 Superglide 后，松开事件可能丢失导致后续配对被忽略的问题。

## 基于 ApexMovement 2.3.2 的独立构建

- 独立维护项目，补充上游来源、作者、第三方许可和历史说明。使用独立图标，提供右键菜单“关于与许可”。
- 构建从源码生成 Clipper、Hooking、WinForms 资源和主程序。移除旧的 gotri 构建步骤、System.ValueTuple 引用及上游更新入口。
- 加入图集和图标生成器、合成复盘、输入规则及界面测试。分离运行数据、测试产物和源码。

## 导入的两个本地阶段

| 提交 | 内容 |
|---|---|
| `676315d` | ApexMovement 2.3.2 源码快照。包括手动录制、可配置键位、动作判定、本地复盘、训练及 Superglide 统计 |
| `0a5b816` | NohBoard 本地显示增强快照。包括透明背景、图像边缘和边框控制 |

上述提交保留可核验的开发阶段。未重建缺失的中间版本或虚构发布时间。

## 上游基线

[NohBoard v1.3.0](https://github.com/ThoNohT/NohBoard/tree/v1.3.0) · [上游发布记录](https://github.com/ThoNohT/NohBoard/releases) · [作者与贡献](AUTHORS.md)
