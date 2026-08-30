using Audio2Mic.Services;
using System.Diagnostics;

namespace Audio2Mic.UI;

internal sealed class SetupForm : Form
{
    private const string VoiceMeeterUrl = "https://vb-audio.com/Voicemeeter/banana.htm";
    private readonly AppConfig config;
    private readonly AudioDeviceService devices;
    private readonly DefaultAudioDeviceService defaultDevice;
    private readonly LogService log;
    private readonly ComboBox microphoneBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox outputBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly CheckBox defaultB1 = new()
    {
        AutoSize = true,
        Text = "将 VoiceMeeter Out B1 设为 Windows 默认麦克风（可选）"
    };
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.DimGray };

    internal SetupForm(AppConfig config, AudioDeviceService devices,
        DefaultAudioDeviceService defaultDevice, LogService log)
    {
        this.config = config;
        this.devices = devices;
        this.defaultDevice = defaultDevice;
        this.log = log;

        Text = config.FirstRunComplete ? "Audio2Mic - 设备设置" : "Audio2Mic - 首次设置";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(610, 365);
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Color.White;

        BuildLayout();
        LoadDevices();
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 24, 28, 22),
            ColumnCount = 1,
            RowCount = 11
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "只需要选择两个设备",
            Font = new Font(Font.FontFamily, 16F, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55)
        }, 0, 0);
        layout.Controls.Add(new Label { AutoSize = true, Text = "你的物理麦克风" }, 0, 1);
        layout.Controls.Add(microphoneBox, 0, 2);
        layout.Controls.Add(new Label { AutoSize = true, Text = "你自己听声音的耳机或音箱" }, 0, 4);
        layout.Controls.Add(outputBox, 0, 5);
        layout.Controls.Add(defaultB1, 0, 7);

        var vmPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        vmPanel.Controls.Add(status);
        var link = new LinkLabel { AutoSize = true, Text = "VoiceMeeter Banana 官方下载" };
        link.LinkClicked += (_, _) => Process.Start(new ProcessStartInfo(VoiceMeeterUrl) { UseShellExecute = true });
        vmPanel.Controls.Add(link);
        layout.Controls.Add(vmPanel, 0, 8);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        var save = new Button { Text = "保存", Width = 100, Height = 34, BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        save.FlatAppearance.BorderSize = 0;
        save.Click += SaveOnClick;
        var cancel = new Button { Text = "取消", Width = 90, Height = 34, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 10);

        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(layout);
    }

    private void LoadDevices()
    {
        var microphones = devices.GetPhysicalMicrophones().ToList();
        var outputs = devices.GetLocalOutputs().ToList();
        microphoneBox.DataSource = microphones;
        outputBox.DataSource = outputs;

        SelectDevice(microphoneBox, config.PhysicalMicrophoneDeviceId, devices.GetDefaultCapture()?.Id);
        SelectDevice(outputBox, config.LocalOutputDeviceId, devices.GetDefaultRender()?.Id);

        var b1 = devices.FindVoiceMeeterB1();
        defaultB1.Enabled = b1 is not null;
        defaultB1.Checked = false;
        status.Text = b1 is null
            ? "未检测到 VoiceMeeter：↓ 试听可用，↑ 正式播放将暂时禁用。"
            : "已检测到 VoiceMeeter。默认麦克风不会被自动修改。";
    }

    private static void SelectDevice(ComboBox box, string? preferredId, string? fallbackId)
    {
        var values = box.DataSource as List<DeviceInfo>;
        if (values is null || values.Count == 0)
            return;
        var index = values.FindIndex(item => string.Equals(item.Id, preferredId, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            index = values.FindIndex(item => string.Equals(item.Id, fallbackId, StringComparison.OrdinalIgnoreCase));
        box.SelectedIndex = index >= 0 ? index : 0;
    }

    private void SaveOnClick(object? sender, EventArgs eventArgs)
    {
        if (microphoneBox.SelectedItem is not DeviceInfo microphone || outputBox.SelectedItem is not DeviceInfo output)
        {
            MessageBox.Show("没有可用的麦克风或输出设备。请连接设备后重试。", "Audio2Mic",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (defaultB1.Checked)
        {
            var b1 = devices.FindVoiceMeeterB1();
            if (b1 is null)
            {
                MessageBox.Show("当前没有找到 VoiceMeeter Out B1。", "Audio2Mic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirmation = MessageBox.Show(
                "确认把 VoiceMeeter Out B1 设为 Windows 默认麦克风吗？\n\n这会修改系统的默认录音设备。",
                "确认系统设置变更", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (confirmation == DialogResult.Yes)
            {
                try
                {
                    defaultDevice.SetDefaultCapture(b1.Id);
                    log.Write("USER CONFIRMED DEFAULT CAPTURE B1");
                }
                catch (Exception exception)
                {
                    log.Write("DEFAULT CAPTURE ERROR " + exception);
                    MessageBox.Show("无法修改默认麦克风。你仍可在 Windows 或游戏中手动选择 VoiceMeeter Out B1。",
                        "Audio2Mic", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        config.PhysicalMicrophoneDeviceId = microphone.Id;
        config.PhysicalMicrophoneName = microphone.Name;
        config.LocalOutputDeviceId = output.Id;
        config.LocalOutputName = output.Name;
        config.FirstRunComplete = true;
        DialogResult = DialogResult.OK;
        Close();
    }
}
