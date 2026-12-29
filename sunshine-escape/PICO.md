# 《向着阳光的盛大逃亡》头显使用说明

## 运行范围

这是 PICO 浏览器的 WebXR 入口。电脑上的 Windows 版走普通键鼠控制。两种版本共用 Unity 项目和游戏逻辑。本项目没有生成或安装原生 Android APK，也没有上传任何服务。

目标设备是带左右运动手柄、支持 WebGL 2 与 `immersive-vr` 的 PICO 浏览器。请参阅 [PICO 官方 WebXR 说明](https://developer.picoxr.com/document/web/webxr/)。本版采用头显姿态与手柄射线，未接入裸手识别或透视模式。使用前清出伸手范围，按系统要求设置安全边界。

## 打开已经构建的网页

如果已经拿到 `WebXR` 文件夹，保留 `index.html`、`sunxr.js`、`Build` 和其余输出目录的相对位置。不要直接双击 HTML。浏览器的沉浸式 WebXR 需要安全上下文，推荐以下任选一种方式。

### 已授权 USB 调试的本地测试

在 Windows 电脑双击 WebXR 文件夹中的 `OpenSunshine.exe` 并保持窗口开启。它仅在本机 127.0.0.1 的 8096 端口提供游戏文件。可以先在电脑浏览器打开 http://localhost:8096/ 检查页面。

用数据线连接已授权 USB 调试的自有头显。在装有 Android Platform Tools 的电脑上打开 PowerShell，确认 `adb devices` 只显示目标头显且状态为 `device` 后执行端口转发。若有多个设备，请用 `adb -s 设备序列号 reverse tcp:8096 tcp:8096` 指定头显。

```powershell
adb reverse tcp:8096 tcp:8096
```

保持 USB 连接。在头显的 PICO 浏览器里打开 [http://localhost:8096/](http://localhost:8096/)。测试完成后可用 `adb reverse --remove tcp:8096` 结束该端口转发，并在服务器窗口按 Ctrl+C 停止服务。

### 自己控制的 HTTPS 测试站点

仅部署 index.html、sunxr.js 和 Build 目录，用头显已信任有效证书的 HTTPS 地址打开。服务端需将 `.wasm` 返回为 `application/wasm`，将 `.js` 返回为 `text/javascript` 或 `application/javascript`。本项目构建脚本关闭了 Unity 的文件压缩，不依赖特殊压缩标头。仅仅用 HTTP 访问电脑的局域网 IP 通常无法开启 WebXR。

## 进入和退出

1. 等页面加载完成，正对希望作为前方的位置。用手柄选择右下角「进入 VR」，按照浏览器提示允许进入沉浸模式。按钮仅在浏览器报告支持时出现。
2. 进入时以当时的头部位置校准游戏内身高，可以坐着玩。左摇杆移动，左握把加速，右摇杆横向拨动分段转身。右手柄射线瞄准，右扳机或 A 互动，右握把攻击，X 切换路线，Y 使用特殊动作，B 暂停或退出办理窗口。在首页按右握把打开纪念册，按左扳机进入七秒毕业照，按左手柄 Y 进入熄灯查寝。

在纪念册里，轻推左摇杆选页，回中后再推可以继续移动。第 15 页按 A 或右扳机开始，把黄框移到两块底片上分别确认即可交换。X 切换原图，B 依次收起原图、放下底片、返回。第 12 至 14 页保留三种毕业照各自最近的一张，按 X 可以去操场重拍。结算时按右握把可以打开刚拍的那页。

毕业照模式用左摇杆移动，在蓝圈和红圈按右扳机或 A 留影。X 切换姿势，右握把回起点，Y 撤销上一段。两人到齐后跑进金圈即可入镜。每次留影后角色会回到起点，拍照由游戏中的三脚架完成。

夜间继续用右扳机或 A 互动。Y 改为开关手电，右握把可以遥控 103 的闹钟。翻窗时对准西窗按互动键，角色直接出现在窗外。玩家保持原地，无需跳跃或探身。
3. 用头显提供的退出沉浸式浏览功能返回平面网页。退出后再次进入可重设坐姿基准。
4. 如果头显帧率不稳定，先退出并用 `?xrScale=0.5` 重新打开页面。例如 [http://localhost:8096/?xrScale=0.5](http://localhost:8096/?xrScale=0.5)。默认分辨率比例为 0.68，可调区间为 0.4 到 1。建议单独验证中文文字清晰度和手柄操作精度。

## 从 Unity 重建

使用 Unity 2022.3.62f3c1 和 WebGL Build Support，打开项目后选择 `Sunshine → Build WebXR`。输出到项目同级的 `SunBuild/WebXR`。模板为 `PROJECT:SunshineXR`，使用 WebGL 2、Gamma 和单线程。手工更改构建设置时不要启用 WebGL 线程或替换模板。保留平台默认的浏览器帧调度。

本地 WebXR 桥接位于 `Assets/Sun/XR` 和 `Assets/WebGLTemplates/SunshineXR`。它通过 WebXR 的双眼投影与控制器姿态驱动 Unity，使用两个独立摄像机将画面提交到头显。辅助 UI 需使用世界空间，屏幕叠加内容不会自动进入双眼纹理。

## 验证边界

在项目根目录执行 `node "Assets/Sun/XR/Tests~/WebXRMock.cjs"` 可检查模拟的两眼数据、手柄输入、提交区域、焦点丢失和会话退出。该测试已通过。另外在电脑 Chrome 中运行了实际构建的 WebGL，使用模拟头显和右扳机测试了双眼纹理、开局及退出。桌面测试中 URP 提示浏览器不支持 HDRDebugView。游戏已关闭 HDR，测试画面与交互正常。PICO 实机尚未验证，双眼对齐、控制器映射、延迟、帧率、热稳定性与不同浏览器版本的兼容性均需实机检查。
