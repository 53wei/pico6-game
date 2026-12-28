# 北欧森林木屋岛 · Tiny Alpine Isle MR

工程版本为 **Unity 2022.3.62f3c1**，使用 URP 14.0.12。6 套 GLB 模型已烘焙成 Unity 原生网格和共享调色板，日常试玩无需重新烘焙。

[Windows x64 试玩](https://github.com/53wei/pico6-game/releases/download/playtest-2/TinyAlpineIsle-Windows.zip) · [双游戏大厅与 WebXR](https://github.com/53wei/pico6-game/releases/download/playtest-2/PICO6-Playroom.zip) · [头显连接指南](https://github.com/53wei/pico6-game/blob/playtest-2/playroom/README.md)

完整解压 Windows 版，运行 `TinyAlpineIsle.exe`。下载双游戏大厅时，启动 `Playroom.exe` 并在浏览器打开 [本机大厅](http://localhost:8096/)。按 **1** 进入木屋岛。

![萤火虫陪村民过桥](Docs/Journey.png)

| 晴天 | 引雨 |
| --- | --- |
| ![木屋白天](Docs/Day.png) | ![水车接雨](Docs/Rain.png) |

## 控制

| 操作 | 电脑 | WebXR 手柄 |
| --- | --- | --- |
| 点击与拖云 | 鼠标左键 | 右手柄瞄准，按右扳机 |
| 执行当前提示 | E 或点黄色按钮 | A |
| 环视与缩放 | 右键拖动、滚轮 | 右摇杆左右转向、左摇杆前后调距离 |
| 重置视角 | R | B |
| 切换时段 | 空格 | Y |
| 锁定或解锁互动 | L | X |
| 隐藏或显示提示 | H | 左握把 |

## 第一段 · 引雨点灯

1. 找到桥后方的木水车。调整视角，让云朵和水车同时出现在画面里。
2. 按住白云，把**鼠标指针拖到桥后方的木水车上**再松开。云会停在水车上方继续下雨约 7.8 秒。雨落到轮轴周围 3.4 厘米内，水车会在 1.8 秒后逐渐加速。
3. 看水车上方的八点光环。雨落对位置约 2.5 秒，光点就会越过桥头，停在右岸等你。中途移走云，进度会逐渐回落。自然降雨或单击云朵也能带动水车，只有拖云降雨能收集光点。
4. 点击右岸的**星形灯座**。若此前已经摆出路灯，直接点路灯即可。村民会挥手，路灯在白天也会亮 12 秒。之后，每到黄昏或夜晚，只要摆着路灯，就有萤火虫在溪边飞。
5. 等本次降雨和庆祝结束，再拖云即可重玩。解锁会写入存档，未完成的蓄力不会跨会话保留。

## 第二段 · 萤火归家

1. 保持路灯在右岸，用日月盘切到黄昏或星夜。等雨停，村民收起伞。
2. 点村民，等他赶到路灯旁。再次点路灯，萤火虫会跟他一起过桥回家。
3. 路上忽然下雨、天亮或锁住小岛，村民会暂时离开任务。等条件合适再招呼他。送达后第二颗菱形点亮，过几秒即可再玩。

## 自由互动

| 操作 | 效果 |
| --- | --- |
| 点击右前缘的小锁 | 按下锁住互动，再点一次解锁。锁定时自动生态继续，手动降雨取消，光点隐藏。 |
| 点击底座正面的日月圆盘 | 在清晨、午后、黄昏、星夜之间切换。黄昏先亮小屋暖窗，1.5 秒后亮篝火，3 秒后亮路灯。清晨依次熄灭。 |
| 平时点击村民 | 村民转头挥手。遇雨先看向云朵，随后撑伞去门廊躲雨。撑伞时用另一只手挥手。 |
| 点击白云 | 下一阵约 8 秒的短雨。 |
| 平时点击右岸星形灯座或路灯 | 仍可直接摆出或收起路灯。 |

游戏默认 240 秒经历一天。主场景的 `TinyAlpineMR_DioramaRoot` 可调整日长、天气和水车接雨半径。存档记录时段、路灯、互动锁和两段任务的完成状态。Windows 版存于程序旁的 `Saves/tiny_alpine_mr_save.json`，请解压至可写目录。编辑器使用 `UserSettings`，浏览器使用本地 PlayerPrefs。三个位置相互独立。若要沿用旧版 JSON，请先退出游戏，备份后再将旧文件复制到对应目录。旧版没有的归家进度默认为未完成。

## 工程与设备

- 在 Unity Hub 添加含 Assets、Packages 和 ProjectSettings 的目录。打开 `Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity` 后按 Play。使用菜单 **TinyAlpineMR → Build Windows** 或 **Build WebXR**，产物位于项目旁的 `IslandBuild` 目录。后者需要 WebGL Build Support。

- 顶部 **TinyAlpineMR → 2. Validate PICO Spatial MR Settings** 可检查面数和当前构建环境。面数包含收起的道具、雨滴、炊烟、萤火虫和运行时按钮。重新烘焙菜单会重建主场景，仅在模型更新且已保留手动改动时使用。
- 主相机保持透明背景。目标桌面容器为 0.32 × 0.28 × 0.32 米，场景按米建模。鼠标使用 EventSystem 和 PhysicsRaycaster。空间输入可沿用已有的 `HandleBeginDrag`、`HandleDragWorld` 和 `HandleEndDrag` 接口。
- 已提供键鼠和 WebXR 手柄控制。浏览器采用沉浸式 VR，未集成原生 PICO SDK、裸手跟踪或 MR 透视，未做真机帧率验证。

## 工程导航

| 目录 | 内容 |
| --- | --- |
| Assets/TinyAlpineMR/RawGLB | 六个独立的 glTF 2.0 模型 |
| Assets/TinyAlpineMR/Baked | Unity 网格、材质和预制体 |
| Assets/TinyAlpineMR/Scripts | 日夜、降雨、村民、水车、任务与视角控制 |
| Assets/TinyAlpineMR/Editor | 模型烘焙、场景检查、构建和自动试玩 |
| [Tools/Models](Tools/Models/README.md) | 可选的 Python 建模、预览与自检工具 |

## 回归测试

在没有存档的临时工程副本中，用 Unity 的 `-batchmode -projectPath <项目路径> -executeMethod TinyAlpineMR.Editor.IslandTour.Verify` 启动。保留图形环境，不加 `-quit`。测试会自动进入 Play，生成测试存档和项目旁的 `Checks` 截图，并在日志中输出 `PICO2 TOUR PASSED`。18 项检查涵盖拖云命中、点灯、锁定中断、过桥、读档、旧档默认值和雨天重试。

在工程目录执行 `node Assets/Sun/XR/Tests~/WebXRMock.cjs` 可检查模拟头显姿态、按钮、双眼提交、失焦和退出。字体授权见 [Font-License.txt](Font-License.txt)。
