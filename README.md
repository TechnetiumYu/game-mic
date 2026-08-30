# Audio2Mic

一个面向 Windows 10/11 的简洁声音面板。它把本地音频同时送到你的耳机和麦克风，让游戏队友直接收到数字音频，避免扬声器到麦克风的二次录音。

[English summary](README.en.md)

## 功能

- `↑`：播放给队友，同时自己也能听见；再次按下立即停止，第三次从头播放。
- `←` / `→`：循环切换上一个 / 下一个音频，并只向本地输出播报文件名。
- `↓`：只在本地试听；再次按下停止。
- 使用低级全局键盘监听，全屏游戏中也能响应；方向键事件不会被拦截，游戏仍能收到按键。
- 显示音频列表与每段音频的时长。
- 只调整软件音频的 dB 音量，不改变物理麦克风音量。
- 100% 麦克风监听，便于亲自比较说话和音频的响度；请戴耳机避免回声。
- 首次运行只需选择物理麦克风和本地输出设备。
- 窗口不占用任务栏，最小化或关闭按钮会隐藏到系统托盘；双击托盘图标可重新打开。
- 托盘菜单可由用户主动开启“开机自动启动（托盘）”。

## 安全边界

Audio2Mic 会直接实时采集首次向导中选定的实体麦克风，并把它送入 `VoiceMeeter Input`，从而避免 VoiceMeeter 在没有设置 A1 时漏掉真人声音。麦克风音量不会被程序修改，软件音频与真人声音在同一条 B1 通道中混合。

Audio2Mic 不会隐藏 Windows 音频设备，不会静默修改默认麦克风，也不会改写 VoiceMeeter 的硬件输入、A1 硬件输出、增益、静音或其他总线路由。程序只设置一个必要项目：`Strip[3].B1 = 1`，将 `VoiceMeeter Input` 中的麦克风和软件音频送到 B1。

首次向导中的“设 B1 为默认麦克风”默认不勾选；只有勾选并在第二次确认对话框选择“是”后才会修改 Windows 设置。你也可以完全不授权，然后在游戏中手动选择 `VoiceMeeter Out B1`。

## 快速开始

1. 从本仓库 Releases 下载 `Audio2Mic-*-win-x64.zip` 并解压到有写入权限的目录。
2. 从 [VB-Audio 官方网站](https://vb-audio.com/Voicemeeter/banana.htm) 安装 VoiceMeeter Banana，并按官方要求重启 Windows。
3. 把你拥有使用权的音频放到解压目录的 `audio` 文件夹。
4. 运行 `app/Audio2Mic.exe`，在首次向导中选择物理麦克风和你使用的耳机或音箱。
5. 在游戏语音设置中选择 `VoiceMeeter Out B1` 作为输入设备。

未安装 VoiceMeeter 时，`↓` 本地试听和音频管理仍可用，`↑` 正式播放会保持禁用。程序不会代替用户下载或安装 VoiceMeeter。

程序启动后常驻系统托盘。按窗口关闭按钮只会隐藏窗口；需要完全退出时，右键托盘图标并选择“退出（同时关闭 VoiceMeeter）”。开机启动默认关闭，只有你在托盘菜单中主动勾选后才会写入当前用户的 Windows 启动项，取消勾选即可移除。

便携目录结构：

```text
Audio2Mic/
├─ app/       Audio2Mic.exe
├─ audio/     用户自行放入音频
├─ config/    首次运行后自动创建
└─ logs/      首次运行后自动创建
```

支持 WAV、MP3、AIFF、WMA、M4A 和 MP4 音频容器；实际解码能力取决于 Windows 媒体组件。

## 音量校准

先戴好耳机，打开“监听麦克风（100%）”，用正常说话音量说一句话，再按 `↓` 播放音频。只拖动“软件音量”滑块，直到两者听起来接近。监听链路不会自动增益，也不会修改麦克风音量。

## 音频版权与隐私

本项目不附带任何歌曲、影视片段或其他媒体文件，也不包含在线视频下载或剪辑功能。请只使用你自己创作、获得授权或依法可以使用的音频。配置和日志只保存在解压目录内，不会上传。

## 从源码构建

要求：Windows 10/11 x64、[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。

```powershell
dotnet restore Audio2Mic.sln
dotnet test Audio2Mic.sln -c Release --no-restore
dotnet publish src/Audio2Mic/Audio2Mic.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish/app
```

发布结果为 .NET 自包含单文件，不要求目标电脑安装 .NET。VoiceMeeter 仍需用户从官方渠道单独安装。

## Windows SmartScreen

首版程序未购买商业代码签名证书。Windows SmartScreen 可能显示“Windows 已保护你的电脑”；请先核对 Release 页提供的 SHA-256 校验值，只从本仓库的正式 Release 获取程序。你可以选择“更多信息”后自行决定是否运行。

## 参与和安全

参见 [CONTRIBUTING.md](CONTRIBUTING.md)、[SECURITY.md](SECURITY.md) 与 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。项目采用 [MIT License](LICENSE)。
