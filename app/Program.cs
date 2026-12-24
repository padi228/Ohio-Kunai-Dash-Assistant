using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace OhioKunaiDashAssistant;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class AppSettings
{
    public int KunaiSlot { get; set; } = 3;
    public int DelayMs { get; set; } = 80;
    public string Hotkey { get; set; } = "Q";
    public bool Enabled { get; set; } = true;
}

internal sealed class MainForm : Form
{
    private const int HotkeyId = 0x5041;
    private const int WmHotkey = 0x0312;
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;
    private const uint LlkhfInjected = 0x10;
    private const uint InputKeyboard = 1;
    private const uint InputMouse = 0;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint MouseeventfLeftdown = 0x0002;
    private const uint MouseeventfLeftup = 0x0004;

    private readonly string _settingsPath = Path.Combine(AppContext.BaseDirectory, "settings.json");
    private readonly ComboBox _slot = new();
    private readonly ComboBox _hotkey = new();
    private readonly NumericUpDown _delay = new();
    private readonly CheckBox _enabled = new();
    private readonly Label _status = new();
    private readonly Button _toggle = new();
    private AppSettings _settings = new();
    private string _previousSlot = "1";
    private bool _running;
    private bool _hotkeyRegistered;
    private IntPtr _keyboardHook;
    private HookProc? _hookProc;

    public MainForm()
    {
        Text = "Ohio Kunai Dash Assistant";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(440, 390);
        BackColor = Color.FromArgb(23, 25, 35);
        ForeColor = Color.FromArgb(235, 237, 244);
        Font = new Font("Segoe UI", 9.5f);

        LoadSettings();
        BuildUi();
        ApplySettingsToUi();
        RegisterConfiguredHotkey();
        InstallKeyboardHook();
        FormClosing += (_, _) => Cleanup();
    }

    private void BuildUi()
    {
        var heading = new Label
        {
            Text = "Ohio Kunai Dash Assistant",
            Font = new Font("Segoe UI Semibold", 17),
            ForeColor = Color.White,
            Location = new Point(22, 18),
            AutoSize = true
        };
        Controls.Add(heading);
        Controls.Add(new Label
        {
            Text = "Настрой быстрый вызов и параметры переключения",
            ForeColor = Color.FromArgb(166, 173, 190),
            Location = new Point(24, 55),
            AutoSize = true
        });

        AddLabel("Слот Kunai", 24, 102);
        _slot.DropDownStyle = ComboBoxStyle.DropDownList;
        _slot.Items.AddRange(Enumerable.Range(1, 9).Select(x => (object)x.ToString()).ToArray());
        StyleCombo(_slot, 24, 128, 170);
        Controls.Add(_slot);

        AddLabel("Задержка перед кликом (мс)", 225, 102);
        _delay.Minimum = 0;
        _delay.Maximum = 2000;
        _delay.Increment = 10;
        _delay.Location = new Point(225, 128);
        _delay.Size = new Size(180, 30);
        _delay.BackColor = Color.FromArgb(37, 40, 53);
        _delay.ForeColor = Color.White;
        Controls.Add(_delay);

        AddLabel("Горячая клавиша", 24, 184);
        _hotkey.DropDownStyle = ComboBoxStyle.DropDownList;
        _hotkey.Items.AddRange(new object[] { "Q", "E", "R", "F", "G", "V", "X", "C", "Z" });
        StyleCombo(_hotkey, 24, 210, 170);

        _enabled.Text = "Макрос включён";
        _enabled.Location = new Point(225, 213);
        _enabled.AutoSize = true;
        _enabled.ForeColor = Color.FromArgb(220, 223, 233);
        Controls.Add(_enabled);

        var save = new Button
        {
            Text = "Сохранить настройки",
            Location = new Point(24, 276),
            Size = new Size(180, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(91, 83, 210),
            ForeColor = Color.White
        };
        save.FlatAppearance.BorderSize = 0;
        save.Click += (_, _) => SaveSettings();
        Controls.Add(save);

        _toggle.Text = "Выключить";
        _toggle.Location = new Point(225, 276);
        _toggle.Size = new Size(180, 42);
        _toggle.FlatStyle = FlatStyle.Flat;
        _toggle.BackColor = Color.FromArgb(45, 49, 64);
        _toggle.ForeColor = Color.White;
        _toggle.FlatAppearance.BorderColor = Color.FromArgb(78, 84, 105);
        _toggle.Click += (_, _) =>
        {
            _enabled.Checked = !_enabled.Checked;
            UpdateToggleText();
            SaveSettings();
        };
        Controls.Add(_toggle);

        _status.Text = "Статус: готов";
        _status.Location = new Point(24, 338);
        _status.AutoSize = true;
        _status.ForeColor = Color.FromArgb(142, 161, 255);
        Controls.Add(_status);

        Controls.Add(new Label
        {
            Text = "Работает только при активном окне Roblox. Esc — закрыть.",
            Location = new Point(24, 365),
            AutoSize = true,
            Font = new Font("Segoe UI", 8),
            ForeColor = Color.FromArgb(145, 150, 166)
        });
    }

    private void AddLabel(string text, int x, int y) => Controls.Add(new Label
    {
        Text = text, Location = new Point(x, y), AutoSize = true,
        ForeColor = Color.FromArgb(215, 218, 228)
    });

    private static void StyleCombo(ComboBox combo, int x, int y, int width)
    {
        combo.Location = new Point(x, y);
        combo.Size = new Size(width, 30);
        combo.BackColor = Color.FromArgb(37, 40, 53);
        combo.ForeColor = Color.White;
        combo.FlatStyle = FlatStyle.Flat;
    }

    private void ApplySettingsToUi()
    {
        _slot.SelectedItem = _settings.KunaiSlot.ToString();
        _delay.Value = Math.Clamp(_settings.DelayMs, 0, 2000);
        _hotkey.SelectedItem = _settings.Hotkey;
        if (_hotkey.SelectedIndex < 0) _hotkey.SelectedItem = "Q";
        _enabled.Checked = _settings.Enabled;
        UpdateToggleText();
    }

    private void UpdateToggleText() => _toggle.Text = _enabled.Checked ? "Выключить" : "Включить";

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
                _settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_settingsPath)) ?? new();
        }
        catch
        {
            _settings = new();
        }
    }

    private void SaveSettings()
    {
        var oldHotkey = _settings.Hotkey;
        _settings.KunaiSlot = int.Parse(_slot.SelectedItem?.ToString() ?? "3");
        _settings.DelayMs = (int)_delay.Value;
        _settings.Hotkey = _hotkey.SelectedItem?.ToString() ?? "Q";
        _settings.Enabled = _enabled.Checked;

        if (oldHotkey != _settings.Hotkey)
        {
            UnregisterHotKey(Handle, HotkeyId);
            _hotkeyRegistered = false;
            if (!RegisterConfiguredHotkey())
            {
                _settings.Hotkey = oldHotkey;
                _hotkey.SelectedItem = oldHotkey;
                RegisterConfiguredHotkey();
                SetStatus("Эта клавиша уже занята системой или приложением");
                return;
            }
        }

        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true }));
        UpdateToggleText();
        SetStatus("Настройки сохранены");
    }

    private bool RegisterConfiguredHotkey()
    {
        var key = _settings.Hotkey.Length == 1 ? char.ToUpperInvariant(_settings.Hotkey[0]) : 'Q';
        _hotkeyRegistered = RegisterHotKey(Handle, HotkeyId, 0, (uint)key);
        return _hotkeyRegistered;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            if (_settings.Enabled && IsRobloxForeground() && !_running)
                RunSequence();
        }
        base.WndProc(ref m);
    }

    private void RunSequence()
    {
        _running = true;
        try
        {
            if (!IsRobloxForeground()) return;
            SendKey(_settings.KunaiSlot.ToString());
            Thread.Sleep(_settings.DelayMs);
            if (!IsRobloxForeground()) return;
            SendLeftClick();
            Thread.Sleep(35);
            if (IsRobloxForeground())
                SendKey(_previousSlot);
            SetStatus("Действие выполнено");
        }
        finally
        {
            _running = false;
        }
    }

    private void InstallKeyboardHook()
    {
        _hookProc = KeyboardHookCallback;
        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule!;
        _keyboardHook = SetWindowsHookEx(WhKeyboardLl, _hookProc,
            GetModuleHandle(module.ModuleName), 0);
        if (_keyboardHook == IntPtr.Zero)
            SetStatus("Не удалось включить отслеживание слотов");
    }

    private IntPtr KeyboardHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && (wParam == (IntPtr)WmKeyDown || wParam == (IntPtr)WmSysKeyDown))
        {
            var data = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            if ((data.Flags & LlkhfInjected) == 0 && !_running && IsRobloxForeground())
            {
                var key = data.VkCode;
                if (key >= 0x31 && key <= 0x39)
                    _previousSlot = ((char)key).ToString();
                else if (key >= 0x61 && key <= 0x69)
                    _previousSlot = (key - 0x60).ToString();
            }
        }
        return CallNextHookEx(_keyboardHook, code, wParam, lParam);
    }

    private static bool IsRobloxForeground()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;
        GetWindowThreadProcessId(hwnd, out var processId);
        try { return Process.GetProcessById((int)processId).ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    private static void SendKey(string key)
    {
        var vk = (ushort)char.ToUpperInvariant(key[0]);
        SendInput(2, new[]
        {
            new Input { Type = InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = vk } } },
            new Input { Type = InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = vk, Flags = KeyeventfKeyup } } }
        }, Marshal.SizeOf<Input>());
    }

    private static void SendLeftClick()
    {
        SendInput(2, new[]
        {
            new Input { Type = InputMouse, Data = new InputUnion { Mouse = new MouseInput { Flags = MouseeventfLeftdown } } },
            new Input { Type = InputMouse, Data = new InputUnion { Mouse = new MouseInput { Flags = MouseeventfLeftup } } }
        }, Marshal.SizeOf<Input>());
    }

    private void SetStatus(string text) => _status.Text = "Статус: " + text;

    private void Cleanup()
    {
        if (_hotkeyRegistered) UnregisterHotKey(Handle, HotkeyId);
        if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook);
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct { public uint VkCode, ScanCode, Flags, Time; public IntPtr ExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public InputUnion Data; }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey, ScanCode;
        public uint Flags, Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx, Dy;
        public uint MouseData, Flags, Time;
        public IntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc callback, IntPtr module, uint threadId);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
}
