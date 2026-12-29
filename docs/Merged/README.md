# v2.4.1 发布验证

[玩法](../GAMEPLAY.md) · [开发过程与复测命令](../DEVELOPMENT.md) · [发布下载](https://github.com/luokong58/Toto-Run/releases/tag/v2.4.1)

| 检查 | 本次结果 | 证据 |
| --- | --- | --- |
| Unity Windows x64 构建 | 6000.0.63f1 构建成功，检查 449 项预制体与场景 | [构建摘要](build.txt) |
| Blender 4.5.9 LTS 回读 | 角色、校园与活动 15 对，室内 8 份工程与 85 份 FBX，共 23 份源工程和 100 份 FBX | [角色及场景](SourceChecks.txt) · [室内](../V23/QA/geometry.txt) |
| 独立 C# 仿真 | 436 项通过，0 项失败，包含存档迁移、楼层进度、模拟跑酷和连续重试 | [逐项结果](../V23/QA/Sim84.txt) |
| Windows 独立程序 | 2,247 项通过，0 项失败，覆盖七校室内外和职业活动 | [原始走查](../V23/QA/checks.txt) · [地图末页](MapLastPage.png) |
| Windows Installer 管理解包 | 203 个文件与构建及 ZIP 内容匹配。解包后运行，2,247 项通过，0 项失败 | [MSI 走查](MSI-checks.txt) |
| 四项活动返回原位 | 飞行、警务、洪拳和羽毛球的抽测返回误差均为 0.000 米。两个职业均恢复默认状态 | [活动记录](activities.txt) |

## 性能采样

在 Windows 11、i9-14900HX 和 RTX 4070 Laptop GPU 上，使用 1920 × 1080、Direct3D 11、High、关闭垂直同步，跑酷采样 9,160 帧，平均 508.85 FPS，第 95 百分位帧时间 2.263 ms。该短样本只描述这一台机器的一段跑酷。七校开门、入场与室内的采样使用独立流程。

[机器信息](machine.txt) · [逐帧 CSV](frames.csv) · [七校采样与测量方法](../V23/PERFORMANCE.md)

## 测试边界

- 合并版重跑 Unity EditMode 时，编辑器许可检查返回 198，未产生新结果。本轮也没有新的 PlayMode 结果。历史版本的编辑器测试未计入上表。
- Windows Installer 通过了打包、管理解包和解包后启动检查。未在用户系统注册安装、点击开始菜单或执行卸载。MSI 未作代码签名。
- 自动走查使用隔离存档，覆盖固定路径和指定交互。室内布局含游戏创作，测试不代表所有位置均无穿模，也不验证现实建筑布局。
