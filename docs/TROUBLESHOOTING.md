# 故障排查

## F5 不可用

- 确认已从官方渠道安装 VoiceMeeter Banana，并按安装程序要求重启 Windows。
- 在 Windows“更多声音设置”中确认存在 `VoiceMeeter Input` 播放设备和 `VoiceMeeter Out B1` 录音设备。
- 重新打开 Audio2Mic。F8 不依赖 VoiceMeeter，可先用它验证本地音频。

## 队友听不到，自己能听到

- 在游戏中把输入设备明确设置为 `VoiceMeeter Out B1`。
- 打开 VoiceMeeter，确认 Strip 0 和 Strip 3 的 B1 点亮。
- 检查游戏的按键说话、输入阈值和静音状态。

## 出现回声或啸叫

麦克风监听只用于短时间比较响度。请佩戴耳机；比较完成后关闭监听。Audio2Mic 不会自动改变麦克风增益。

## SmartScreen 提示

首版没有商业代码签名。只从本仓库 Release 下载，先根据随附校验文件核对 ZIP 的 SHA-256，再决定是否通过“更多信息”运行。
