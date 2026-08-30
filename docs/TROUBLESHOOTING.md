# 故障排查

## ↑ 正式播放不可用

- 确认已从官方渠道安装 VoiceMeeter Banana，并按安装程序要求重启 Windows。
- 在 Windows“更多声音设置”中确认存在 `VoiceMeeter Input` 播放设备和 `VoiceMeeter Out B1` 录音设备。
- 重新打开 Audio2Mic。↓ 本地试听不依赖 VoiceMeeter，可先用它验证本地音频。
- 在设备设置中确认选中的实体麦克风仍处于启用状态；Audio2Mic 会把该设备实时送入 VoiceMeeter Input。

## 全屏游戏里方向键无效

- 确认托盘中的 Audio2Mic 仍在运行，打开窗口查看底部状态是否提示“方向键监听未就绪”。
- 某些以管理员身份运行的游戏会限制普通权限程序的全局输入监听。可让游戏与 Audio2Mic 使用相同的权限级别；不建议在不需要时长期以管理员身份运行软件。
- Audio2Mic 不会吞掉方向键，游戏本身仍会执行绑定在方向键上的动作。

## 窗口关闭后 VoiceMeeter 还在

窗口右上角关闭按钮只是隐藏到托盘。右键托盘图标，选择“退出（同时关闭 VoiceMeeter）”才会完全退出并关闭 VoiceMeeter。

## 队友听不到，自己能听到

- 在游戏中把输入设备明确设置为 `VoiceMeeter Out B1`。
- 打开 VoiceMeeter，确认 `VoiceMeeter Input` 对应虚拟输入条的 B1 已点亮。
- 检查游戏的按键说话、输入阈值和静音状态。

## 出现回声或啸叫

麦克风监听只用于短时间比较响度。请佩戴耳机；比较完成后关闭监听。Audio2Mic 不会自动改变麦克风增益。

## SmartScreen 提示

首版没有商业代码签名。只从本仓库 Release 下载，先根据随附校验文件核对 ZIP 的 SHA-256，再决定是否通过“更多信息”运行。
