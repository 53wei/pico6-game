# Windows 本机试玩服务

WebXR 试玩包自带 OpenSunshine.exe。此目录只保留 C# 源码。需要从源码重新生成启动器时，可以在装有 .NET Framework 4.x 的 Windows 电脑上进入本目录，打开 PowerShell，执行下面两行。

    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $compiler /nologo /target:exe /out:OpenSunshine.exe OpenSunshine.cs

将生成的 OpenSunshine.exe 和 WebXR 构建中的 index.html 放在同一目录。服务只监听本机 127.0.0.1 的 8096 端口，连接方式见 [PICO 说明](../../PICO.md)。
