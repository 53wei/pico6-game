# 模型生成与预览

Unity 项目已包含六个 GLB 和烘焙资源，正常游玩无需 Python。以下工具用于调整模型、重新生成预览或排查几何问题。

在单独的 Python 3.12 环境中安装 requirements.txt 列出的依赖。从本目录运行，脚本会在当前目录生成文件。工具输出与 Unity 原始模型分开放置。

| 内容 | 构建 | 预览 | 自检 |
| --- | --- | --- | --- |
| 草地与木托盘 | island.py | preview.py | audit.py |
| 木屋 | cabin.py | cabin_preview.py | cabin_audit.py |
| 水车 | mill.py | mill_preview.py | mill_audit.py |
| 树、篝火、桥和路灯 | nature.py | nature_preview.py | nature_audit.py |
| 雨云与关节木偶 | weather_puppet.py | weather_view.py | weather_audit.py |

如只需检查现有模型，可将 ../../Assets/TinyAlpineMR/RawGLB 中的 GLB 复制到本目录，再运行对应预览与自检脚本。确认结果后再更新 Unity 的 RawGLB。重新烘焙前请保留场景中需要的手动修改。
