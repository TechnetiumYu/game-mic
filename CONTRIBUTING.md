# 参与贡献

感谢你改进 Audio2Mic。

1. Fork 仓库并从 `main` 创建功能分支。
2. 不要提交音频、视频、安装包、下载工具、个人设备名称或端点 ID、配置与日志。
3. 保持默认行为安全：不得静默修改 Windows 默认设备、隐藏端点或覆盖 VoiceMeeter 的非必要设置。
4. 修改行为时补充测试，并在 Windows 上运行 `dotnet test Audio2Mic.sln -c Release`。
5. Pull Request 请写明用户可见变化、验证步骤以及是否触及音频路由。

提交即表示你有权以项目的 MIT License 提供该贡献。请勿把版权媒体用作测试夹具；测试应使用运行时生成的数据或不进入仓库的本地文件。
