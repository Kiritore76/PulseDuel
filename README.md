# 脉冲对决 · Pulse Duel

计算机图形学课程项目：工业科幻风格的单机 3D FPS，玩家与一名 AI 机器人进行对决。开局选择武器，双方使用相同武器。

## 下载游玩（无需 Unity）

前往 [Releases](https://github.com/Kiritore76/PulseDuel/releases/latest)，下载 **PulseDuel-Windows-v0.2.0.zip**，完整解压后运行 `PulseDuel.exe`。

支持 Windows x64。请保留 `PulseDuel_Data`、`UnityPlayer.dll` 等配套文件，不能只复制 exe。默认无边框全屏，F11 可切换窗口模式。

## 操作

| 按键 | 功能 |
| --- | --- |
| WASD / 鼠标 | 移动 / 观察 |
| 左 Shift / Space | 奔跑 / 跳跃；靠近可攀爬边沿时 W + Space 攀爬 |
| 左 Ctrl | 按住下蹲 |
| 鼠标左键 / 右键 | 射击或挥刀 / 按住开镜 |
| 鼠标滚轮 | 枪械与短匕首之间切换 |
| R | 战斗中换弹；回合结束后返回选枪 |
| Q | 按住预览穿越洞，松开施放，靠近洞口自动进入 |
| E（按住 Q 时） | 切换直接穿 / 向上穿 |
| 右键（按住 Q 时） | 取消施放，不消耗冷却 |
| E（绳索底部） / Space | 抓绳上升 / 松手 |
| 1–5 / Enter（选枪界面） | 选择武器 / 使用上次选择 |
| Esc / F11 | 暂停、退出菜单 / 切换全屏 |

## 主要功能

- 五种对决武器：狙击枪、手枪、步枪、冲锋枪和刀；枪械拥有短匕首副武器。
- 有限弹匣、无限备用弹药；换弹、后坐力、移动散射、开镜精准度提升和贴墙抬枪。
- 玩家与 AI 均有 100 生命、100 护甲；脱战恢复护甲，支持头部、躯干与腿部伤害判定。
- AI 开局追踪、寻路绕行、横移射击，可攀爬及使用穿越技能。
- 72 × 64 米竞技场：中央三层楼、可达屋顶、侧边楼梯、绳索、集装箱与砖墙掩体。
- 两种穿越形态：青色横向箭头直接穿到另一侧；紫色向上箭头到达顶面，中央楼外墙可直达屋顶。保留安全落点检测、渐进传送、15 秒冷却和出门虚空状态。
- HUD、选枪、胜负、暂停与退出菜单，以及枪口闪光、命中反馈、音效和天气。

## 源码运行与打包

- 项目版本：**Unity 6.6 / 6000.6.12f1**，Universal 3D 模板。
- 使用现有 **URP 17.6.0、Input System 1.20.1、Unity UI 2.6.0**；不需要付费资源或额外第三方插件。

1. 下载或克隆仓库，在 Unity Hub 中添加项目根目录。
2. 打开 `Assets/Scenes/PulseDuel_Riftworks.unity`，点击 Play 并选枪。
3. 如果需要生成场景，使用菜单 **Pulse Duel → Create or Open Arena**。
4. 打包前停止 Play，使用 **Pulse Duel → Build Windows App**。输出为 `Builds/Windows/PulseDuel.exe`；缺少平台模块时，在 Unity Hub 安装 Windows Build Support。

角色、HUD、引用及 NavMesh 由工具和运行时逻辑配置，无需手动拖拽或烘焙。`Builds`、`Library` 和本地检查产物不纳入 Git；可执行包通过 Releases 单独发布。

## 目录

```text
Assets/
  Scripts/
    Player/         第一人称控制、攀爬、绳索与穿越
    Weapons/        武器参数、射击、换弹与遮挡检测
    Enemy/          AI、寻路与机器人模型
    Combat/         生命、护甲、受击区域与伤害
    Game/           回合、地图与场景配置
    Presentation/   手模、武器、天气与视觉反馈
    UI/             HUD 与菜单
  Scenes/           主场景与保留的旧场景
  Materials/        材质
  Resources/        构建中使用的 Shader 与资源
  Editor/           场景生成、Windows 构建与检查工具
Packages/           包依赖
ProjectSettings/    项目设置
Tools/              C# 编译检查脚本
```

## 图形学课程内容

模型平移、旋转与缩放；第一人称视图变换与透视投影；Raycast 求交、空间向量与碰撞检测；程序化网格和纹理、基础光照与阴影；Shader 洞口动画、深度轮廓与紫色虚空视野，以及天气和粒子效果。

## 验证与限制

- 最新源码 Runtime / Editor C# 编译通过，警告按错误处理；59 项传送 Play Mode 检查通过。
- Windows x64 / Mono / DX11 构建和应用初始化检查通过；其他平台未验证。
- 本机验证使用 **6000.6.10f1 隔离副本**，主项目保持 **6000.6.12f1**；尚未使用 6000.6.12f1 完整回归。
- 最新两形态改动后，额外地图与 AI 回归未重跑；人工完整试玩、长时间运行及音效平衡仍需确认。
- 当前为单人原型，尚无多人联机；模型、动画和音效以程序化实现为主，AI 暂不使用绳索。
