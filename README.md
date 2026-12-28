# PICO6 Game

两个独立的 Unity 试玩项目。一座可以把云拖去下雨的桌面小岛，一所需要在晚自习前设法离开的大学。

**[试玩包与演示视频](https://github.com/53wei/pico6-game/releases/tag/playtest-1)** · [木屋岛操作说明](tiny-alpine-isle/README.md) · [校园篇操作说明](sunshine-escape/README.md) · [WebXR 连接指南](sunshine-escape/PICO.md)

| [北欧森林木屋岛 · Tiny Alpine Isle](tiny-alpine-isle/) | [向着阳光的盛大逃亡 · 校园篇](sunshine-escape/) |
| --- | --- |
| ![萤火虫飞过亮灯的小木屋](tiny-alpine-isle/Docs/Fireflies.png) | ![向阳大学的操场与北门](sunshine-escape/Docs/Campus.png) |
| **桌面互动**　把白云拖到水车上，让雨水带动叶轮。看光点越过小桥，再去右岸点亮路灯。 | **第一人称校园喜剧**　离晚自习还有五分钟。拿到申请表，找一条获准放行的路线，或者想想广播室能帮上什么忙。 |
| [Unity 工程](https://github.com/53wei/pico6-game/releases/download/playtest-1/TinyAlpineIsle-Unity.zip) · [六个 GLB 模型](https://github.com/53wei/pico6-game/releases/download/playtest-1/TinyAlpineIsle-GLB.zip) · [演示视频](https://github.com/53wei/pico6-game/releases/download/playtest-1/Alpine_Fireflies.mp4) | [Windows 试玩](https://github.com/53wei/pico6-game/releases/download/playtest-1/SunshineEscape-Windows.zip) · [WebXR 试玩](https://github.com/53wei/pico6-game/releases/download/playtest-1/SunshineEscape-WebXR.zip) · [Unity 工程](https://github.com/53wei/pico6-game/releases/download/playtest-1/SunshineEscape-Unity.zip) · [演示视频](https://github.com/53wei/pico6-game/releases/download/playtest-1/SunshineEscape.mp4) |

## 直接试玩

- **木屋岛**　下载上表中的 Unity 工程，解压后按下方说明打开场景。按 Play，用鼠标拖云、拨动日夜圆盘或点击村民。已包含烘焙模型，首次运行无需安装 Python。
- **校园篇 · Windows**　完整解压 Windows 试玩包，双击 `SunshineEscape.exe`。回车开启限时模式，Tab 进入自由课间。
- **校园篇 · WebXR**　完整解压 WebXR 试玩包，在 Windows 上运行 `OpenSunshine.exe`。电脑可访问 [本机试玩页](http://localhost:8096/)，头显连接请看 [PICO 指南](sunshine-escape/PICO.md)。

## 用 Unity 打开源码

两个工程均使用 Unity 2022.3.62f3c1 和 URP 14.0.12。下载整个仓库后，在 Unity Hub 中分别添加下面的子目录。每个子目录都有自己的 Assets、Packages 和 ProjectSettings。

| 工程目录 | 在 Unity 中打开的场景 |
| --- | --- |
| [tiny-alpine-isle](tiny-alpine-isle/) | `Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity` |
| [sunshine-escape](sunshine-escape/) | `Assets/Sun/Scenes/Sunrise.unity` |

等待依赖还原后按 Play。校园场景在运行时生成。重建 WebXR 需要安装 WebGL Build Support。木屋岛的 [Python 建模工具](tiny-alpine-isle/Tools/Models/README.md) 可单独使用。

## 设备支持与验证范围

木屋岛已在 Unity 编辑器中验证鼠标交互，PICO 的空间输入与透视仍需集成。校园篇有 Windows 和 WebXR 构建，双眼画面及手柄使用模拟头显检查过。两款项目均未在 PICO 真机上验证，本次未提供原生 Android APK。

[校园篇测试记录](sunshine-escape/Verification.md) · [Noto Sans SC 字体授权](sunshine-escape/Font-License.txt)
