# BeanEscape · 豆子逃生

纸片手账风格的反向贪吃蛇 Demo：你是被追逐的豆子，蛇使用 BFS 自动寻路。

![游戏预览](docs/images/preview.png)

## 下载试玩

在 [Releases](https://github.com/zambozambo/BeanEscape/releases) 下载 `BeanEscape-Windows-x64.zip`，解压全部文件后运行 `BeanEscape.exe`，无需安装 Unity。

当前试玩包来自 2026-11-28 保存的 Windows 构建；源码是本次整理时的已保存快照。

## 玩法

- WASD / 方向键移动，Shift 消耗体力冲刺。
- 拾取星星恢复体力，同时让蛇增长。
- 碰蛇身会眩晕，撞蛇身或障碍会使蛇增长。
- 碰蛇头失败；存活 90 秒获胜。
- Esc 暂停或继续，R 重新开始。

## 技术与打开方式

使用 Unity **6000.6.4f1**、C#、URP、Input System。双向链表维护蛇身，队列与 BFS 实现四方向寻路；逻辑格坐标与动画显示分离。

1. 克隆或下载本仓库。
2. 在 Unity Hub 添加包含 `Assets`、`Packages`、`ProjectSettings` 的仓库目录。
3. 使用对应 Unity 版本导入依赖。
4. 打开 `Assets/Scenes/GridPractice.unity`，点击播放并开始游戏。

## 主要脚本

| 文件 | 用途 |
|---|---|
| `Assets/Scripts/PlayerGridMovement.cs` | 移动、冲刺、体力与碰撞 |
| `Assets/Scripts/Snake.cs` | 蛇身链表、增长、BFS |
| `Assets/Scripts/Food.cs` | 可达空格筛选和补给 |
| `Assets/Scripts/Obstacle.cs` | 障碍生成、预警和消失 |
| `Assets/Scripts/Paper/` | 游戏状态、纸片 UI、动画与音效 |

## 项目说明

双人数据结构课程项目：本人负责方案设计和程序编写，队友负责课题演示与说明视频。开发中使用 AI 辅助部分功能、界面、排障与视觉优化。

- [设计文档](docs/设计文档.md)
- [课题演示](docs/课题演示.md)

当前为单地图 Demo。反向贪吃蛇已有先例，本项目不宣称玩法首创。

Noto Sans SC 字体授权见 `Assets/Resources/Paper/NotoSansSC-OFL.txt`。本仓库未对项目代码另行授予开源许可证。
