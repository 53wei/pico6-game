# PICO6 Game

两个独立的 Unity 试玩项目。一座可以把云拖去下雨的桌面小岛，一所白天要领离校证明、夜里要躲宿管的大学。

**[下载双游戏大厅 · Windows + WebXR](https://github.com/53wei/pico6-game/releases/download/playtest-6/PICO6-Playroom.zip)**　[连接头显和操作说明](playroom/README.md)　[第六版下载页](https://github.com/53wei/pico6-game/releases/tag/playtest-6)

在 Windows 电脑上完整解压，启动 `Playroom.exe` 并保持窗口开启。用浏览器打开 [本机大厅](http://localhost:8096/)，按 **1** 进入木屋岛，按 **2** 进入向阳大学。两个游戏均可离线游玩，无需安装 Unity。

![游戏大厅中的木屋岛和向阳大学摄影社的天台合照](playroom/Preview.png)

| [北欧森林木屋岛 · Tiny Alpine Isle](tiny-alpine-isle/) | [向着阳光的盛大逃亡 · 校园篇](sunshine-escape/) |
| --- | --- |
| **桌面互动**　把白云拖到水车上，让雨水带动叶轮。点亮右岸的路灯，等黄昏雨停，把萤火虫交给村民，陪他过桥回家。 | **第一人称校园喜剧**　翻开纪念册，拼回摄影社散落的八块底片。还可以和七秒前的自己拍张新照片，去食堂送饭，或在熄灯后躲开猫宿管。 |
| [Windows 试玩](https://github.com/53wei/pico6-game/releases/download/playtest-2/TinyAlpineIsle-Windows.zip) · [Unity 工程](https://github.com/53wei/pico6-game/releases/download/playtest-2/TinyAlpineIsle-Unity.zip) · [六个 GLB 模型](https://github.com/53wei/pico6-game/releases/download/playtest-1/TinyAlpineIsle-GLB.zip) · [初版演示](https://github.com/53wei/pico6-game/releases/download/playtest-1/Alpine_Fireflies.mp4) | [Windows 试玩](https://github.com/53wei/pico6-game/releases/download/playtest-6/SunshineEscape-Windows.zip) · [WebXR 试玩](https://github.com/53wei/pico6-game/releases/download/playtest-6/SunshineEscape-WebXR.zip) · [Unity 工程](https://github.com/53wei/pico6-game/releases/download/playtest-6/SunshineEscape-Unity.zip) · [拼图演示，含结局剧透](https://github.com/53wei/pico6-game/releases/download/playtest-6/SunshineEscape-Yearbook.mp4) |

## 第一次玩

- **[木屋岛](tiny-alpine-isle/README.md)**　单独下载 Windows 版时，完整解压后打开 `TinyAlpineIsle.exe`。按提示用鼠标操作，或按 **E** 推进当前步骤。右键拖动环视，滚轮缩放，空格换时段。
- **[校园篇](sunshine-escape/README.md)**　单独下载 Windows 版时，完整解压后打开 `SunshineEscape.exe`。首页按 **H** 或右握把翻开毕业纪念册，在第 15 页按回车或 A 开始拼图。按 **G** 或左扳机进入七秒毕业照。回车开始白天挑战，Tab 开启自由课间，N 进入熄灯查寝。
- **[PICO 浏览器](playroom/README.md#头显连接)**　电脑打开双游戏大厅，通过已授权的 USB 调试连接，在电脑运行 `adb reverse tcp:8096 tcp:8096`，头显中访问 [本机大厅](http://localhost:8096/)。选择游戏后，等加载完成再点「进入 VR」。切换游戏前先退出 VR，再选「返回大厅」。

## 用 Unity 打开源码

两个工程均使用 Unity 2022.3.62f3c1 和 URP 14.0.12。下载整个仓库后，在 Unity Hub 中分别添加下面的子目录。每个子目录都有自己的 Assets、Packages 和 ProjectSettings。

| 工程目录 | 在 Unity 中打开的场景 |
| --- | --- |
| [tiny-alpine-isle](tiny-alpine-isle/) | `Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity` |
| [sunshine-escape](sunshine-escape/) | `Assets/Sun/Scenes/Sunrise.unity` |

等待依赖还原后按 Play。校园场景在运行时生成。重建 WebXR 需要安装 WebGL Build Support。木屋岛的 [Python 建模工具](tiny-alpine-isle/Tools/Models/README.md) 可单独使用。

## 设备支持与验证范围

两款游戏均提供 Windows x64 和 WebXR 试玩。第六版更新了校园篇和双游戏大厅，木屋岛沿用[第二版](https://github.com/53wei/pico6-game/releases/tag/playtest-2)。模拟头显覆盖双眼输出和手柄输入。尚未进行 PICO 真机测试，没有原生 Android APK、裸手追踪或 MR 透视。

[大厅打包方法](playroom/README.md#从仓库重新构建) · [校园篇测试记录](sunshine-escape/Verification.md) · [Noto Sans SC 字体授权](sunshine-escape/Font-License.txt)
