using Audio2Mic.Audio;
using Audio2Mic.Services;
using System.Diagnostics;

namespace Audio2Mic.UI;

internal sealed class MainForm : Form
{
    private const string VoiceMeeterUrl = "https://vb-audio.com/Voicemeeter/banana.htm";
    private readonly AppPaths paths;
    private readonly AppConfig config;
    private readonly AudioDeviceService devices;
    private readonly LogService log;
    private readonly VoiceMeeterService voiceMeeter;
    private readonly AudioPlayback playback;
    private readonly MicrophoneMonitor monitor;
    private readonly MicrophoneRelay microphoneRelay;
    private readonly SelectionAnnouncer announcer;
    private readonly GlobalArrowKeyMonitor arrowKeys;
    private readonly AutoStartService autoStart;
    private readonly EventWaitHandle showWindowEvent;
    private readonly bool startInTray;
    private readonly NotifyIcon trayIcon = new();
    private readonly ContextMenuStrip trayMenu = new();
    private readonly ListView audioList = new() { Dock = DockStyle.Fill, FullRowSelect = true, HideSelection = false, MultiSelect = false, View = View.Details };
    private readonly Button playButton = CreateActionButton("↑  播放给队友 + 自己", Color.FromArgb(37, 99, 235));
    private readonly Button previewButton = CreateActionButton("↓  只给自己试听", Color.FromArgb(15, 118, 110));
    private readonly Button monitorButton = CreateActionButton("监听麦克风（100%）", Color.FromArgb(107, 114, 128));
    private readonly Label selectedLabel = new() { AutoSize = true, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(31, 41, 55) };
    private readonly Label deviceLabel = new() { AutoSize = true, ForeColor = Color.DimGray };
    private readonly Label statusLabel = new() { AutoSize = true, ForeColor = Color.FromArgb(75, 85, 99) };
    private readonly Label volumeLabel = new() { AutoSize = true, Width = 80 };
    private readonly TrackBar volume = new()
    {
        Minimum = VolumeMath.DbToSlider(VolumeMath.MinimumDb),
        Maximum = VolumeMath.DbToSlider(VolumeMath.MaximumDb),
        TickFrequency = 10,
        SmallChange = 1,
        LargeChange = 4,
        Dock = DockStyle.Fill
    };
    private IReadOnlyList<AudioClip> clips = Array.Empty<AudioClip>();
    private string? voiceMeeterInputId;
    private bool voiceMeeterReady;
    private bool arrowKeysReady;
    private bool closing;
    private bool allowExit;
    private bool shutdownVoiceMeeterOnExit;
    private Thread? showWindowThread;

    internal MainForm(AppPaths paths, AppConfig config, AudioDeviceService devices, LogService log,
        bool startInTray, EventWaitHandle showWindowEvent)
    {
        this.paths = paths;
        this.config = config;
        this.devices = devices;
        this.log = log;
        this.startInTray = startInTray;
        this.showWindowEvent = showWindowEvent;
        voiceMeeter = new VoiceMeeterService(log);
        playback = new AudioPlayback(devices, log);
        monitor = new MicrophoneMonitor(devices, log);
        microphoneRelay = new MicrophoneRelay(devices, log);
        announcer = new SelectionAnnouncer(devices, () => this.config.LocalOutputDeviceId, log);
        arrowKeys = new GlobalArrowKeyMonitor(log);
        autoStart = new AutoStartService(log);

        Text = "Audio2Mic";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(780, 560);
        ClientSize = new Size(920, 650);
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Color.FromArgb(248, 250, 252);
        ShowInTaskbar = false;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        BuildLayout();
        BuildTrayIcon();
        WireEvents();
        volume.Value = VolumeMath.DbToSlider(config.SoftwareVolumeDb);
        UpdateVolumeLabel();
        LoadAudioList();
        UpdateDeviceLabel();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22),
            ColumnCount = 1,
            RowCount = 6
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Audio2Mic",
            Font = new Font(Font.FontFamily, 21F, FontStyle.Bold),
            ForeColor = Color.FromArgb(17, 24, 39)
        }, 0, 0);
        var tools = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        tools.Controls.Add(CreateSmallButton("设备设置", (_, _) => OpenSettings()));
        tools.Controls.Add(CreateSmallButton("打开音频目录", (_, _) => OpenAudioDirectory()));
        tools.Controls.Add(CreateSmallButton("刷新列表", (_, _) => LoadAudioList()));
        header.Controls.Add(tools, 1, 0);
        root.Controls.Add(header, 0, 0);

        var selection = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        selection.Controls.Add(selectedLabel);
        selection.Controls.Add(deviceLabel);
        root.Controls.Add(selection, 0, 1);

        audioList.Columns.Add("音频", 650);
        audioList.Columns.Add("时长", 100, HorizontalAlignment.Right);
        audioList.BorderStyle = BorderStyle.FixedSingle;
        root.Controls.Add(audioList, 0, 2);

        var navigation = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Padding = new Padding(0, 10, 0, 8) };
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
        navigation.Controls.Add(CreateActionButton("←  上一个", Color.FromArgb(75, 85, 99), (_, _) => SelectRelative(-1)), 0, 0);
        navigation.Controls.Add(playButton, 1, 0);
        navigation.Controls.Add(previewButton, 2, 0);
        navigation.Controls.Add(CreateActionButton("→  下一个", Color.FromArgb(75, 85, 99), (_, _) => SelectRelative(1)), 3, 0);
        root.Controls.Add(navigation, 0, 3);

        var sound = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Padding = new Padding(0, 7, 0, 7) };
        sound.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        sound.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sound.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
        sound.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        sound.Controls.Add(new Label { AutoSize = true, Text = "软件音量", Anchor = AnchorStyles.Left }, 0, 0);
        sound.Controls.Add(volume, 1, 0);
        sound.Controls.Add(volumeLabel, 2, 0);
        sound.Controls.Add(monitorButton, 3, 0);
        root.Controls.Add(sound, 0, 4);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(statusLabel, 0, 0);
        var official = new LinkLabel { AutoSize = true, Text = "VoiceMeeter 官方网站" };
        official.LinkClicked += (_, _) => Process.Start(new ProcessStartInfo(VoiceMeeterUrl) { UseShellExecute = true });
        footer.Controls.Add(official, 1, 0);
        root.Controls.Add(footer, 0, 5);
        Controls.Add(root);
    }

    private void WireEvents()
    {
        Shown += async (_, _) =>
        {
            StartArrowKeys();
            StartShowWindowWatcher();
            if (startInTray)
                BeginInvoke(HideToTray);
            await RefreshVoiceMeeterAsync();
        };
        FormClosing += OnFormClosing;
        FormClosed += (_, _) => Cleanup();
        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized)
                HideToTray();
        };
        audioList.SelectedIndexChanged += (_, _) => OnSelectionChanged();
        playButton.Click += (_, _) => TogglePlayback(PlaybackMode.Dual);
        previewButton.Click += (_, _) => TogglePlayback(PlaybackMode.LocalOnly);
        monitorButton.Click += (_, _) => ToggleMonitor();
        volume.ValueChanged += (_, _) =>
        {
            config.SoftwareVolumeDb = VolumeMath.SliderToDb(volume.Value);
            UpdateVolumeLabel();
            config.Save(paths.ConfigPath, log);
        };
        playback.StateChanged += (_, _) => SafeUpdateControls();
        monitor.StateChanged += (_, _) => SafeUpdateControls();
        arrowKeys.Pressed += key =>
        {
            if (closing)
                return;
            BeginInvoke(() => HandleHotKey(key));
        };
    }

    private void StartArrowKeys()
    {
        arrowKeysReady = arrowKeys.Start(out var message);
        if (!arrowKeysReady)
            statusLabel.Text = $"方向键全局监听失败：{message}；界面按钮仍可使用。";
    }

    private async Task RefreshVoiceMeeterAsync()
    {
        voiceMeeterReady = false;
        voiceMeeterInputId = null;
        microphoneRelay.Stop();
        UpdateControls();
        if (!voiceMeeter.IsInstalled)
        {
            statusLabel.Text = "未检测到 VoiceMeeter：↓ 试听可用，↑ 正式播放暂时禁用。";
            return;
        }

        statusLabel.Text = "正在连接 VoiceMeeter…";
        var result = await Task.Run(() => voiceMeeter.Configure());
        if (closing)
            return;
        var input = devices.FindVoiceMeeterInput();
        voiceMeeterInputId = input?.Id;
        if (result.Success && input is not null && !string.IsNullOrWhiteSpace(config.PhysicalMicrophoneDeviceId))
        {
            voiceMeeterInputId = input.Id;
            voiceMeeterReady = microphoneRelay.Start(
                config.PhysicalMicrophoneDeviceId, input.Id, out var relayMessage);
            statusLabel.Text = relayMessage;
        }
        else
        {
            voiceMeeterReady = false;
            statusLabel.Text = input is null && result.Success
                ? "未找到 VoiceMeeter Input 播放设备；↑ 正式播放暂时禁用。"
                : result.Message;
        }
        if (!arrowKeysReady)
            statusLabel.Text += " 方向键监听未就绪。";
        UpdateControls();
    }

    private void LoadAudioList()
    {
        playback.Stop();
        var preferredName = SelectedClip()?.Name;
        clips = AudioLibrary.Load(paths.AudioDirectory, log);
        audioList.BeginUpdate();
        audioList.Items.Clear();
        foreach (var clip in clips)
        {
            var item = new ListViewItem(clip.Name) { Tag = clip };
            item.SubItems.Add(clip.DurationText);
            audioList.Items.Add(item);
        }
        audioList.EndUpdate();

        if (clips.Count > 0)
        {
            var index = preferredName is null
                ? Math.Clamp(config.SelectedIndex, 0, clips.Count - 1)
                : clips.ToList().FindIndex(clip => string.Equals(clip.Name, preferredName, StringComparison.CurrentCultureIgnoreCase));
            SelectIndex(index >= 0 ? index : 0, announce: false);
            statusLabel.Text = $"已载入 {clips.Count} 个音频。";
        }
        else
        {
            selectedLabel.Text = "音频列表为空";
            statusLabel.Text = "请把你有权使用的音频放入 audio 目录，然后刷新列表。";
        }
        UpdateControls();
    }

    private void OnSelectionChanged()
    {
        if (audioList.SelectedIndices.Count != 1)
            return;
        config.SelectedIndex = audioList.SelectedIndices[0];
        config.Save(paths.ConfigPath, log);
        selectedLabel.Text = SelectedClip()?.Name ?? "未选择音频";
        UpdateControls();
    }

    private void SelectRelative(int delta)
    {
        if (clips.Count == 0)
            return;
        playback.Stop();
        var current = audioList.SelectedIndices.Count == 1 ? audioList.SelectedIndices[0] : config.SelectedIndex;
        SelectIndex(SelectionNavigator.Wrap(current, delta, clips.Count), announce: true);
    }

    private void SelectIndex(int index, bool announce)
    {
        if (index < 0 || index >= audioList.Items.Count)
            return;
        audioList.SelectedItems.Clear();
        audioList.Items[index].Selected = true;
        audioList.Items[index].Focused = true;
        audioList.Items[index].EnsureVisible();
        if (announce && config.AnnounceSelection)
            announcer.Announce(FileNameSpeech.FromDisplayName(clips[index].Name));
    }

    private AudioClip? SelectedClip() => audioList.SelectedItems.Count == 1
        ? audioList.SelectedItems[0].Tag as AudioClip
        : null;

    private void TogglePlayback(PlaybackMode mode)
    {
        var clip = SelectedClip();
        if (clip is null || string.IsNullOrWhiteSpace(config.LocalOutputDeviceId))
            return;
        if (mode == PlaybackMode.Dual && !voiceMeeterReady)
        {
            statusLabel.Text = "↑ 正式播放需要 VoiceMeeter 和实体麦克风转发；↓ 试听仍可使用。";
            return;
        }

        try
        {
            playback.Toggle(clip.Path, mode, config.LocalOutputDeviceId, voiceMeeterInputId, config.SoftwareVolumeDb);
            statusLabel.Text = mode == PlaybackMode.Dual ? "正在播放给队友和自己。" : "正在本地试听。";
        }
        catch (Exception exception)
        {
            log.Write("PLAY ERROR " + exception);
            statusLabel.Text = "播放失败，请检查音频文件和设备设置。";
        }
    }

    private void ToggleMonitor()
    {
        if (string.IsNullOrWhiteSpace(config.PhysicalMicrophoneDeviceId) ||
            string.IsNullOrWhiteSpace(config.LocalOutputDeviceId))
            return;
        try
        {
            monitor.Toggle(config.PhysicalMicrophoneDeviceId, config.LocalOutputDeviceId);
            statusLabel.Text = monitor.IsRunning
                ? "麦克风监听已开启（100%，可能产生回声，请戴耳机）。"
                : "麦克风监听已关闭。";
        }
        catch (Exception exception)
        {
            log.Write("MONITOR START ERROR " + exception);
            statusLabel.Text = "无法开启麦克风监听，请检查设备是否被占用。";
        }
    }

    private void HandleHotKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up: TogglePlayback(PlaybackMode.Dual); break;
            case Keys.Left: SelectRelative(-1); break;
            case Keys.Right: SelectRelative(1); break;
            case Keys.Down: TogglePlayback(PlaybackMode.LocalOnly); break;
        }
    }

    private void OpenSettings()
    {
        playback.Stop();
        monitor.Stop();
        using var setup = new SetupForm(config, devices, new DefaultAudioDeviceService(), log);
        if (setup.ShowDialog(this) != DialogResult.OK)
            return;
        config.Save(paths.ConfigPath, log);
        UpdateDeviceLabel();
        _ = RefreshVoiceMeeterAsync();
    }

    private void OpenAudioDirectory()
    {
        Directory.CreateDirectory(paths.AudioDirectory);
        Process.Start(new ProcessStartInfo("explorer.exe", paths.AudioDirectory) { UseShellExecute = true });
    }

    private void UpdateDeviceLabel()
    {
        deviceLabel.Text = $"麦克风：{config.PhysicalMicrophoneName}    输出：{config.LocalOutputName}";
    }

    private void UpdateVolumeLabel()
    {
        volumeLabel.Text = $"{VolumeMath.SliderToDb(volume.Value):0.0} dB";
    }

    private void SafeUpdateControls()
    {
        if (closing || IsDisposed)
            return;
        if (InvokeRequired)
            BeginInvoke(UpdateControls);
        else
            UpdateControls();
    }

    private void UpdateControls()
    {
        if (closing || IsDisposed)
            return;
        var hasClip = SelectedClip() is not null;
        playButton.Enabled = hasClip && voiceMeeterReady;
        previewButton.Enabled = hasClip;
        playButton.Text = playback.Mode == PlaybackMode.Dual ? "↑  停止播放" : "↑  播放给队友 + 自己";
        previewButton.Text = playback.Mode == PlaybackMode.LocalOnly ? "↓  停止试听" : "↓  只给自己试听";
        monitorButton.Text = monitor.IsRunning ? "关闭麦克风监听" : "监听麦克风（100%）";
    }

    private void Cleanup()
    {
        closing = true;
        showWindowEvent.Set();
        if (showWindowThread is not null && showWindowThread != Thread.CurrentThread)
            showWindowThread.Join(1000);
        config.Save(paths.ConfigPath, log);
        trayIcon.Visible = false;
        arrowKeys.Dispose();
        announcer.Dispose();
        monitor.Dispose();
        playback.Dispose();
        microphoneRelay.Dispose();
        if (shutdownVoiceMeeterOnExit)
            voiceMeeter.Shutdown();
        voiceMeeter.Dispose();
        trayIcon.Dispose();
        trayMenu.Dispose();
    }

    private void BuildTrayIcon()
    {
        trayMenu.Items.Add("打开 Audio2Mic", null, (_, _) => ShowFromTray());
        var autoStartItem = new ToolStripMenuItem("开机自动启动（托盘）")
        {
            CheckOnClick = true,
            Checked = autoStart.IsEnabled
        };
        var updatingAutoStart = false;
        autoStartItem.CheckedChanged += (_, _) =>
        {
            if (updatingAutoStart)
                return;
            try
            {
                autoStart.SetEnabled(autoStartItem.Checked);
            }
            catch (Exception exception)
            {
                log.Write("AUTOSTART CHANGE ERROR " + exception);
                updatingAutoStart = true;
                try { autoStartItem.Checked = autoStart.IsEnabled; }
                finally { updatingAutoStart = false; }
                MessageBox.Show("无法修改开机启动设置。", "Audio2Mic",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        trayMenu.Items.Add(autoStartItem);
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("退出（同时关闭 VoiceMeeter）", null, (_, _) =>
        {
            shutdownVoiceMeeterOnExit = true;
            allowExit = true;
            Close();
        });
        trayIcon.ContextMenuStrip = trayMenu;
        trayIcon.Icon = Icon ?? SystemIcons.Application;
        trayIcon.Text = "Audio2Mic";
        trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, _) => ShowFromTray();
    }

    private void HideToTray()
    {
        Hide();
        WindowState = FormWindowState.Normal;
    }

    private void ShowFromTray()
    {
        if (closing)
            return;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
    }

    private void StartShowWindowWatcher()
    {
        if (showWindowThread is not null)
            return;
        showWindowThread = new Thread(() =>
        {
            while (!closing)
            {
                if (!showWindowEvent.WaitOne(500) || closing)
                    continue;
                try { BeginInvoke(ShowFromTray); }
                catch (InvalidOperationException) { return; }
            }
        })
        {
            IsBackground = true,
            Name = "Audio2Mic.ShowWindow"
        };
        showWindowThread.Start();
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs eventArgs)
    {
        if (!allowExit && eventArgs.CloseReason == CloseReason.UserClosing)
        {
            eventArgs.Cancel = true;
            HideToTray();
            return;
        }
        closing = true;
    }

    private static Button CreateActionButton(string text, Color color, EventHandler? click = null)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Margin = new Padding(5, 0, 5, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White
        };
        button.FlatAppearance.BorderSize = 0;
        if (click is not null)
            button.Click += click;
        return button;
    }

    private static Button CreateSmallButton(string text, EventHandler click)
    {
        var button = new Button { AutoSize = true, Height = 30, Text = text, FlatStyle = FlatStyle.Flat };
        button.Click += click;
        return button;
    }
}
