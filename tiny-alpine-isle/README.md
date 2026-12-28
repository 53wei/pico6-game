# 北欧森林木屋岛 · Tiny Alpine Isle MR

工程版本为 **Unity 2022.3.62f3c1**，使用 URP 14.0.12。6 套 GLB 模型已烘焙成 Unity 原生网格和共享调色板，日常试玩无需重新烘焙。

把云拖到水车上，用雨滴带动叶轮，等一颗小小的光点过桥。去右岸点亮路灯，等黄昏降临。

![黄昏的木屋与萤火虫](Docs/Fireflies.png)

| 晴天 | 引雨 |
| --- | --- |
| ![木屋白天](Docs/Day.png) | ![水车接雨](Docs/Rain.png) |

## 试玩「引雨点灯」

1. 在 Unity Hub 添加本项目的 tiny-alpine-isle 目录（包含 Assets、Packages 和 ProjectSettings 的那一层），双击 `Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity`，按 **Play**。默认可在 Game 视图用鼠标操作。
2. 按住白云，把**鼠标指针拖到桥后方的木水车上**再松开。云会停在水车上方继续下雨约 7.8 秒。雨落到轮轴周围 3.4 厘米内，水车会在 1.8 秒后逐渐加速。
3. 看水车上方的八点光环。雨落对位置约 2.5 秒，光点就会越过桥头，停在右岸等你。中途移走云，进度会逐渐回落。自然降雨或单击云朵也能带动水车，只有拖云降雨能收集光点。
4. 点击右岸的**星形灯座**。若此前已经摆出路灯，直接点路灯即可。村民会挥手，路灯在白天也会亮 12 秒。之后，每到黄昏或夜晚，只要摆着路灯，就有萤火虫在溪边飞。
5. 等本次降雨和庆祝结束，再拖云即可重玩。解锁会写入存档，未完成的蓄力不会跨会话保留。

## 自由互动

| 操作 | 效果 |
| --- | --- |
| 点击右前缘的小锁 | 按下锁住互动，再点一次解锁。锁定时自动生态继续，手动降雨取消，光点隐藏。 |
| 点击底座正面的日月圆盘 | 在清晨、午后、黄昏、星夜之间切换。黄昏先亮小屋暖窗，1.5 秒后亮篝火，3 秒后亮路灯。清晨依次熄灭。 |
| 点击村民 | 村民转头挥手。遇雨先看向云朵，随后撑伞去门廊躲雨。撑伞时用另一只手挥手。 |
| 点击白云 | 下一阵约 8 秒的短雨。 |
| 平时点击右岸星形灯座或路灯 | 仍可直接摆出或收起路灯。 |

游戏默认 240 秒经历一天。主场景的 `TinyAlpineMR_DioramaRoot` 可调整日长、天气和水车接雨半径。存档沿用 `Application.persistentDataPath/tiny_alpine_mr_save.json`，记录时段、路灯、锁定与萤火虫解锁。读取旧版存档时默认尚未解锁萤火虫。

## 工程与设备

- 顶部 **TinyAlpineMR → 2. Validate PICO Spatial MR Settings** 可检查面数和当前构建环境。面数包含收起的道具、雨滴、炊烟、萤火虫和运行时按钮。重新烘焙菜单会重建主场景，仅在模型更新且已保留手动改动时使用。
- 主相机保持透明背景。目标桌面容器为 0.32 × 0.28 × 0.32 米，场景按米建模。鼠标使用 EventSystem 和 PhysicsRaycaster。空间输入可沿用已有的 `HandleBeginDrag`、`HandleDragWorld` 和 `HandleEndDrag` 接口。
- 本次验证范围为 Windows 上的 Unity 编辑器 Play 模式。当前工程未集成 PICO SDK，测试使用的编辑器未安装 Android Build Support。设备部署前还需配置 Android 构建模块、PICO 运行环境、空间输入与透视，并在设备上验证手势、灯光和帧率。

## 工程导航

| 目录 | 内容 |
| --- | --- |
| Assets/TinyAlpineMR/RawGLB | 六个独立的 glTF 2.0 模型 |
| Assets/TinyAlpineMR/Baked | Unity 网格、材质和预制体 |
| Assets/TinyAlpineMR/Scripts | 日夜、降雨、村民、水车和点灯任务 |
| Assets/TinyAlpineMR/Editor | 模型烘焙和场景检查工具 |
| [Tools/Models](Tools/Models/README.md) | 可选的 Python 建模、预览与自检工具 |

既有编辑器测试记录显示场景为 12,438 个三角形，覆盖引雨、锁定、灯光时序、解锁保存和重玩。项目的 PICO 真机集成与验证仍需完成。
