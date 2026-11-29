// EnshroudedVR-Config - desktop settings tool for the EnshroudedVR mod.
// Edits enshrouded_vr\vr.ini (same folder as this exe). The mod re-reads vr.ini within ~0.5 s, so changes apply live.
// Build: csc /target:winexe /out:EnshroudedVR-Config.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll EnshroudedVRConfig.cs
// C# 5 only (the .NET Framework csc): no $"", no ?., no nameof, no inline out.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("EnshroudedVR Configuration Tool")]
[assembly: AssemblyDescription("GUI configuration utility for EnshroudedVR")]
[assembly: AssemblyProduct("EnshroudedVR")]
[assembly: AssemblyCompany("ivannikoffm")]
[assembly: AssemblyCopyright("Copyright (c) 2026 ivannikoffm")]
[assembly: AssemblyVersion("1.3.1.0")]
[assembly: AssemblyFileVersion("1.3.1.0")]

static class Ini {
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetPrivateProfileString(string s, string k, string d, StringBuilder r, int n, string f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool WritePrivateProfileString(string s, string k, string v, string f);
    public static string Get(string f, string s, string k, string d) { var sb = new StringBuilder(512); GetPrivateProfileString(s, k, d, sb, 512, f); return sb.ToString(); }
    public static int GetInt(string f, string k, int d) { int v; return int.TryParse(Get(f, "vr", k, d.ToString()).Trim(), out v) ? v : d; }
    public static void Set(string f, string s, string k, string v) { WritePrivateProfileString(s, k, v, f); }
}

static class KeyNames {   // MUST match kKeyNames in xr.cpp
    public static readonly KeyValuePair<string, int>[] Table = {
        P("None", 0), P("Insert", 0x2D), P("Home", 0x24), P("PageUp", 0x21), P("PageDown", 0x22), P("End", 0x23), P("Delete", 0x2E), P("Pause", 0x13),
        P("ScrollLock", 0x91), P("Up", 0x26), P("Down", 0x28), P("Left", 0x25), P("Right", 0x27),
        P("Num0", 0x60), P("Num1", 0x61), P("Num2", 0x62), P("Num3", 0x63), P("Num4", 0x64), P("Num5", 0x65), P("Num6", 0x66), P("Num7", 0x67),
        P("Num8", 0x68), P("Num9", 0x69), P("Num+", 0x6B), P("Num-", 0x6D), P("Num*", 0x6A), P("Num/", 0x6F), P("NumDel", 0x6E),
        P("[", 0xDB), P("]", 0xDD), P("'", 0xDE), P(",", 0xBC), P(".", 0xBE), P("/", 0xBF), P("\\", 0xDC), P("-", 0xBD), P("=", 0xBB), P("`", 0xC0),
        P("F1", 0x70), P("F2", 0x71), P("F3", 0x72), P("F4", 0x73), P("F5", 0x74), P("F6", 0x75), P("F7", 0x76), P("F8", 0x77), P("F9", 0x78),
        P("F10", 0x79), P("F11", 0x7A), P("F12", 0x7B) };
    static KeyValuePair<string, int> P(string n, int v) { return new KeyValuePair<string, int>(n, v); }
    public static string Name(int vk) {
        foreach (var p in Table) if (p.Value == vk) return p.Key;
        if ((vk >= 'A' && vk <= 'Z') || (vk >= '0' && vk <= '9')) return ((char)vk).ToString();
        return "0x" + vk.ToString("x2");
    }
    public static int Parse(string s) {
        s = s.Trim(); if (s.Length == 0) return 0;
        foreach (var p in Table) if (string.Equals(p.Key, s, StringComparison.OrdinalIgnoreCase)) return p.Value;
        if (s.Length == 1) { char c = char.ToUpperInvariant(s[0]); if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) return c; }
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) { try { return Convert.ToInt32(s.Substring(2), 16) & 0xff; } catch { } }
        return -1;
    }
}

class Act { public string Id, Def, Text; public Act(string i, string d, string t) { Id = i; Def = d; Text = t; } }

class MainForm : Form {
    // 24 public [keys] actions matching kActs in xr.cpp under EVR_PUBLIC and vr.ini template.
    static readonly Act[] Acts = {
        new Act("recenter", "Home", "Recenter view"),
        new Act("ipd_up", "Num+", "Stereo strength (IPD) +10%"),
        new Act("ipd_down", "Num-", "Stereo strength (IPD) -10%"),
        new Act("ipd_up_alt", "]", "Stereo strength + (alternative key)"),
        new Act("ipd_down_alt", "[", "Stereo strength - (alternative key)"),
        new Act("ipd_reset", "Num0", "Stereo strength reset to 100%"),
        new Act("cam_closer", "Num4", "Camera closer (-10%)"),
        new Act("cam_farther", "Num6", "Camera farther (+10%)"),
        new Act("cam_reset", "Num3", "Camera distance reset"),
        new Act("hud_mode", "NumDel", "HUD: in image / panel 55\u00b0 / panel 70\u00b0"),
        new Act("fov_toggle", "Num*", "Headset FOV on/off"),
        new Act("fov_fill_fit", "Num/", "FOV mode FILL / FIT"),
        new Act("head_look", "Num5", "Head look on/off (off = fixed stereo screen)"),
        new Act("six_dof", "Num8", "6DoF head position on/off"),
        new Act("toggle_tracking", "Insert", "Head tracking on/off"),
        new Act("stereo_mode", "ScrollLock", "Stereo / swapped eyes / mono"),
        new Act("sharpen", "Num9", "AMD CAS sharpening (0 / 25 / 50 / 75 / 100%)"),
        new Act("dlss_mode", "Num1", "DLSS stereo fix on/off"),
        new Act("menu_bigger", "PageUp", "Virtual menu screen larger (+5\u00b0)"),
        new Act("menu_smaller", "PageDown", "Virtual menu screen smaller (-5\u00b0)"),
        new Act("menu_shape", "End", "Virtual menu screen aspect (frame / 4:3 / 16:10 / 16:9)"),
        new Act("yaw_sign", "None", "(advanced) flip yaw"),
        new Act("pitch_sign", "None", "(advanced) flip pitch"),
        new Act("roll_mode", "None", "(advanced) roll mode")
    };

    static readonly string[] fwItems = {
        "Off (use game's window size)",
        "1620x1620 (Square - 16 GB / lighter GPU)",
        "2160x2160 (Square - Quest 3 / Pico)",
        "2496x1872 (4:3 Sharp Default)",
        "2880x2160 (4:3 High / Author Golden)",
        "3200x2400 (4:3 Ultra)",
        "3680x3200 (High-Res HMD / Pimax)",
        "Custom WxH (type Width x Height below)"
    };
    static readonly string[] fwVals = { "0", "1620x1620", "2160x2160", "2496x1872", "2880x2160", "3200x2400", "3680x3200", "custom" };
    const string fwDefault = "2496x1872";

    readonly string ini, dir;
    DateTime lastWrite; bool loading;
    readonly Dictionary<string, TrackBar> bars = new Dictionary<string, TrackBar>();
    readonly Dictionary<string, Label> barVals = new Dictionary<string, Label>();
    readonly Dictionary<string, CheckBox> checks = new Dictionary<string, CheckBox>();
    readonly Dictionary<string, ComboBox> combos = new Dictionary<string, ComboBox>();
    readonly Dictionary<string, int[]> comboVals = new Dictionary<string, int[]>();
    readonly Dictionary<string, int> defaults = new Dictionary<string, int>();
    readonly Dictionary<string, ComboBox> sCombos = new Dictionary<string, ComboBox>();   // string-valued settings
    readonly Dictionary<string, string[]> sVals = new Dictionary<string, string[]>();
    readonly Dictionary<string, string> sDefs = new Dictionary<string, string>();
    readonly HashSet<string> pending = new HashSet<string>();
    readonly Timer debounce = new Timer(), watch = new Timer();
    ComboBox fwCombo; TextBox fwCustomBox; Button fwApplyBtn; string fwValue = fwDefault;
    ListView keyList; Label status; CheckBox flatMode; public TabControl Tabs;

    public MainForm(string iniPath) {
        ini = iniPath; dir = Path.GetDirectoryName(iniPath);
        Text = "EnshroudedVR v1.3.1 \u2014 Configuration"; Font = new Font("Segoe UI", 9.5f); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(640, 600); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Tabs = new TabControl { Dock = DockStyle.Top, Height = 478 };
        Tabs.TabPages.Add(BuildComfort());
        Tabs.TabPages.Add(BuildDisplay());
        Tabs.TabPages.Add(BuildImageMenu());
        Tabs.TabPages.Add(BuildKeys());
        Tabs.TabPages.Add(BuildHelp());
        Controls.Add(Tabs);
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 118 };
        var preset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 12, Top = 10, Width = 284, DropDownWidth = 310 };
        preset.Items.AddRange(new object[] {
            "Preset: Defaults (v1.3.1)",
            "Preset: Author Golden (Quest 3 / RTX 5090)",
            "Preset: Deep stereo",
            "Preset: Combat (HUD 55\u00b0)",
            "Preset: Exploring (HUD 70\u00b0)",
            "Preset: High-Res HMD (3680x3200)"
        });
        preset.SelectedIndex = 0;
        var apply = new Button { Text = "Apply preset", Left = 304, Top = 9, Width = 104 };
        apply.Click += delegate { ApplyPreset(preset.SelectedIndex); };
        var log = new Button { Text = "Open log", Left = 416, Top = 9, Width = 100 };
        log.Click += delegate { var f = Path.Combine(dir, "vrlog.txt"); if (File.Exists(f)) Process.Start("notepad.exe", "\"" + f + "\""); else SetStatus("No vrlog.txt yet - start the game once."); };
        var folder = new Button { Text = "Open folder", Left = 524, Top = 9, Width = 104 };
        folder.Click += delegate { Process.Start("explorer.exe", "\"" + dir + "\""); };
        flatMode = new CheckBox { Text = "Disable VR (play flat) - takes effect on next game start", Left = 12, Top = 44, Width = 600, AutoSize = true };
        flatMode.Checked = File.Exists(Path.Combine(dir, "xr_off.txt"));
        flatMode.CheckedChanged += delegate { var f = Path.Combine(dir, "xr_off.txt"); if (flatMode.Checked) File.WriteAllText(f, "delete this file to enable VR\r\n"); else if (File.Exists(f)) File.Delete(f); SetStatus(flatMode.Checked ? "VR disabled for the next start." : "VR enabled for the next start."); };
        status = new Label { Left = 12, Top = 70, Width = 616, Height = 44, AutoSize = false, ForeColor = Color.DimGray };
        bottom.Controls.AddRange(new Control[] { preset, apply, log, folder, flatMode, status });
        Controls.Add(bottom);
        debounce.Interval = 300; debounce.Tick += delegate { debounce.Stop(); Flush(); };
        watch.Interval = 1000; watch.Tick += delegate { CheckExternal(); }; watch.Start();
        FixButtons(this);
        LoadAll();
        SetStatus(File.Exists(ini) ? "Editing " + ini + "  -  changes apply live while the game runs." : "vr.ini will be created at " + ini);
    }

    static void FixButtons(Control c) { foreach (Control k in c.Controls) { if (k is Button) k.Height = 30; FixButtons(k); } }

    TabPage BuildComfort() {
        var p = new TabPage("Comfort") { AutoScroll = true, Padding = new Padding(8) }; int y = 12;
        AddBar(p, ref y, "ipd_pct", "Stereo strength (IPD)", 10, 400, 10, 120, "%", "Higher = stronger 3D but the world looks smaller (toy-like).");
        AddBar(p, ref y, "cam_dist_pct", "Camera distance (3rd person)", 20, 150, 10, 100, "%", "Closer camera = more depth without shrinking the world.");
        AddCombo(p, ref y, "hud_mode", "HUD", new[] { "In the game image", "Panel 55\u00b0 (combat)", "Panel 70\u00b0 (exploring)" }, new[] { 0, 1, 2 }, 2);
        AddBar(p, ref y, "hud_dist_cm", "HUD panel distance", 50, 500, 10, 150, " cm", null);
        AddCheck(p, ref y, "fov_override", "Use the headset's full field of view", 1);
        AddCombo(p, ref y, "fov_axis", "FOV mode", new[] { "FILL - full height (wider, softer)", "FIT - full width (sharper, bands)" }, new[] { 0, 1 }, 0);
        AddCheck(p, ref y, "head_look", "Head turns the camera (off = fixed stereo screen, mouse only)", 1);
        AddCheck(p, ref y, "head_pos", "6DoF: lean with your head (positional tracking)", 1);
        AddCheck(p, ref y, "hud_sync", "HUD from one eye (stops doubled world prompts)", 1);
        AddCombo(p, ref y, "stereo", "Stereo", new[] { "Stereo", "Stereo (swap eyes)", "Mono" }, new[] { 1, -1, 0 }, 1);
        return p;
    }

    TabPage BuildDisplay() {
        var p = new TabPage("Display & Headset") { AutoScroll = true, Padding = new Padding(8) }; int y = 12;
        p.Controls.Add(new Label { Text = "Game frame size", Left = 12, Top = y + 3, Width = 160 });
        fwCombo = new ComboBox { Left = 175, Top = y, Width = 435, DropDownStyle = ComboBoxStyle.DropDownList };
        fwCombo.Items.AddRange(fwItems);
        fwCombo.SelectedIndexChanged += delegate { OnForceWindowComboChanged(); };
        p.Controls.Add(fwCombo);
        y += 34;

        p.Controls.Add(new Label { Text = "Custom WxH", Left = 12, Top = y + 4, Width = 160 });
        fwCustomBox = new TextBox { Left = 175, Top = y + 1, Width = 140, Text = fwDefault };
        fwCustomBox.KeyDown += delegate(object s, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; e.Handled = true; ApplyCustomForceWindow(true); }
        };
        fwCustomBox.Leave += delegate { ApplyCustomForceWindow(false); };
        fwApplyBtn = new Button { Text = "Apply", Left = 323, Top = y - 2, Width = 80 };
        fwApplyBtn.Click += delegate { ApplyCustomForceWindow(true); };
        p.Controls.Add(fwCustomBox);
        p.Controls.Add(fwApplyBtn);
        p.Controls.Add(new Label { Text = "640..8192 x 480..8192 (0 = off)", Left = 412, Top = y + 4, Width = 205, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) });
        y += 36;

        p.Controls.Add(new Label { Text = "Works only when the game's Display Mode is WINDOWED (Settings > Graphics). Default 2496x1872 (4:3) keeps menus normal and sharp. Higher sizes up to 8192x8192 are clamped to your OpenXR runtime's maxSwapchainImageWidth/Height. Restart the game after changing.", Left = 12, Top = y, Width = 600, Height = 64, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) });
        y += 70;
        AddCheck(p, ref y, "layer_eyefov", "Fit the image to each eye's lens (required for Quest 3 / angled lenses; keep on)", 1);
        AddSCombo(p, ref y, "xr_runtime", "OpenXR runtime", new[] {
            "Auto (active runtime, then Meta, then Virtual Desktop)", "Meta Quest Link / Air Link", "Virtual Desktop (VDXR)", "SteamVR", "PICO Connect", "Windows active runtime only" },
            new[] { "auto", "meta", "vd", "steamvr", "pico", "active" }, "auto");
        p.Controls.Add(new Label { Text = "Auto picks the first runtime that has a headset connected. Choose explicitly if you have several VR apps installed and the wrong one starts. Takes effect on the next game start.", Left = 12, Top = y, Width = 600, Height = 48, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) });
        y += 54;
        AddBar(p, ref y, "fov_pct", "Rendered FOV (of headset)", 60, 100, 5, 100, "%", "Lower = sharper centre and faster, black edges in the headset.");
        return p;
    }

    TabPage BuildImageMenu() {
        var p = new TabPage("Image & Menu") { AutoScroll = true, Padding = new Padding(8) }; int y = 12;
        AddCheck(p, ref y, "dlss_fix", "DLSS/DLAA stereo fix (per-eye history + MV fix, removes ghosting)", 1);
        AddBar(p, ref y, "post_sharpen", "AMD CAS sharpening", 0, 100, 5, 50, "%", "0% = off (hotkey Num9 cycles 0/25/50/75/100%).");
        AddBar(p, ref y, "post_contrast", "Contrast", 50, 200, 5, 100, "%", null);
        AddBar(p, ref y, "post_saturation", "Saturation", 0, 200, 5, 100, "%", null);
        AddBar(p, ref y, "post_brightness", "Brightness", 50, 200, 5, 100, "%", "100% = untouched. At 0% sharpen + 100% colour no extra pass runs.");
        AddBar(p, ref y, "menu_deg", "Menu screen width", 20, 100, 5, 60, " deg", "Virtual menu width when cursor is visible (PageUp / PageDown).");
        AddCombo(p, ref y, "menu_shape", "Menu screen shape", new[] { "0 = Square / Full frame", "1 = 4:3", "2 = 16:10", "3 = 16:9" }, new[] { 0, 1, 2, 3 }, 0);
        p.Controls.Add(new Label { Text = "Aspect crop of the virtual menu screen (hotkey End cycles).", Left = 225, Top = y - 2, Width = 385, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) });
        return p;
    }

    void AddSCombo(TabPage p, ref int y, string key, string label, string[] items, string[] vals, string def) {
        p.Controls.Add(new Label { Text = label, Left = 12, Top = y + 3, Width = 160 });
        var c = new ComboBox { Left = 175, Top = y, Width = 435, DropDownStyle = ComboBoxStyle.DropDownList };
        c.Items.AddRange(items); c.SelectedIndexChanged += delegate { Changed(key); };
        p.Controls.Add(c); sCombos[key] = c; sVals[key] = vals; sDefs[key] = def; y += 34;
    }
    void AddBar(TabPage p, ref int y, string key, string label, int min, int max, int step, int def, string unit, string hint) {
        p.Controls.Add(new Label { Text = label, Left = 12, Top = y + 4, Width = 210 });
        var tb = new TrackBar { Left = 225, Top = y, Width = 285, Minimum = min / step, Maximum = max / step, TickFrequency = Math.Max(1, (max - min) / step / 10), SmallChange = 1, LargeChange = 1, Tag = step };
        var val = new Label { Left = 516, Top = y + 4, Width = 96, Font = new Font(Font, FontStyle.Bold) };
        tb.ValueChanged += delegate { val.Text = (tb.Value * step) + unit; Changed(key); };
        p.Controls.Add(tb); p.Controls.Add(val); bars[key] = tb; barVals[key] = val; defaults[key] = def;
        val.Tag = unit;
        y += 40;
        if (hint != null) { p.Controls.Add(new Label { Text = hint, Left = 225, Top = y - 4, Width = 395, Height = 26, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) }); y += 22; }
    }
    void AddCheck(TabPage p, ref int y, string key, string label, int def) {
        var cb = new CheckBox { Text = label, Left = 12, Top = y, Width = 600 };
        cb.CheckedChanged += delegate { Changed(key); };
        p.Controls.Add(cb); checks[key] = cb; defaults[key] = def; y += 30;
    }
    void AddCombo(TabPage p, ref int y, string key, string label, string[] items, int[] vals, int def) {
        p.Controls.Add(new Label { Text = label, Left = 12, Top = y + 3, Width = 210 });
        var c = new ComboBox { Left = 225, Top = y, Width = 285, DropDownStyle = ComboBoxStyle.DropDownList };
        c.Items.AddRange(items); c.SelectedIndexChanged += delegate { Changed(key); };
        p.Controls.Add(c); combos[key] = c; comboVals[key] = vals; defaults[key] = def; y += 34;
    }

    static bool TryParseWindowSize(string raw, out int w, out int h, out string norm) {
        w = 0; h = 0; norm = null;
        if (raw == null) return false;
        string s = raw.Trim();
        int sep = s.IndexOf('x');
        if (sep < 0) sep = s.IndexOf('X');
        if (sep <= 0 || sep >= s.Length - 1) return false;
        if (s.IndexOf('x', sep + 1) >= 0 || s.IndexOf('X', sep + 1) >= 0) return false;
        string sw = s.Substring(0, sep).Trim();
        string sh = s.Substring(sep + 1).Trim();
        if (!int.TryParse(sw, out w) || !int.TryParse(sh, out h)) return false;
        if (w < 640 || w > 8192 || h < 480 || h > 8192) return false;
        norm = string.Format("{0}x{1}", w, h);
        return true;
    }

    void SetForceWindowControl(string val, bool markChanged) {
        bool prev = loading;
        loading = true;
        try {
            string s = (val ?? "").Trim();
            if (s == "0") {
                fwValue = "0";
                fwCombo.SelectedIndex = 0;
                fwCustomBox.Text = "0";
            } else {
                int w, h; string norm;
                if (TryParseWindowSize(s, out w, out h, out norm)) {
                    fwValue = norm;
                    int idx = Array.IndexOf(fwVals, norm);
                    fwCombo.SelectedIndex = (idx >= 1 && idx <= 6) ? idx : 7;
                    fwCustomBox.Text = norm;
                } else {
                    fwValue = fwDefault;
                    fwCombo.SelectedIndex = Array.IndexOf(fwVals, fwDefault);
                    fwCustomBox.Text = fwDefault;
                }
            }
        } finally {
            loading = prev;
        }
        if (markChanged) Changed("force_window");
    }

    void OnForceWindowComboChanged() {
        if (loading) return;
        int idx = fwCombo.SelectedIndex;
        if (idx >= 0 && idx < 7) {
            fwValue = fwVals[idx];
            fwCustomBox.Text = fwValue;
            Changed("force_window");
        } else if (idx == 7) {
            int w, h; string norm;
            if (TryParseWindowSize(fwCustomBox.Text, out w, out h, out norm)) {
                fwCustomBox.Text = norm;
                if (norm != fwValue) {
                    fwValue = norm;
                    Changed("force_window");
                }
            } else {
                SetStatus("Type custom WxH (640..8192 x 480..8192) and press Enter or click Apply.");
            }
            fwCustomBox.Focus();
            fwCustomBox.SelectAll();
        }
    }

    bool ApplyCustomForceWindow(bool flushNow) {
        if (loading) return false;
        string raw = (fwCustomBox.Text ?? "").Trim();
        if (raw == "0") {
            if (fwValue != "0" || fwCombo.SelectedIndex != 0) {
                SetForceWindowControl("0", true);
                if (flushNow) FlushNow();
            }
            return true;
        }
        int w, h; string norm;
        if (TryParseWindowSize(raw, out w, out h, out norm)) {
            int expectedIdx = Array.IndexOf(fwVals, norm);
            if (expectedIdx < 1 || expectedIdx > 6) expectedIdx = 7;
            if (norm != fwValue || fwCombo.SelectedIndex != expectedIdx) {
                SetForceWindowControl(norm, true);
                if (flushNow) FlushNow();
            } else if (fwCustomBox.Text != norm) {
                fwCustomBox.Text = norm;
            }
            return true;
        }
        SetStatus("Invalid custom size '" + raw + "' - use WxH with 640<=W<=8192 and 480<=H<=8192 (or 0 for Off).");
        return false;
    }

    TabPage BuildKeys() {
        var p = new TabPage("Keys") { Padding = new Padding(8) };
        keyList = new ListView { View = View.Details, FullRowSelect = true, Left = 8, Top = 8, Width = 610, Height = 380, HideSelection = false, MultiSelect = false };
        keyList.Columns.Add("Action", 430); keyList.Columns.Add("Key", 150);
        foreach (var a in Acts) keyList.Items.Add(new ListViewItem(new[] { a.Text, a.Def }) { Tag = a });
        var change = new Button { Text = "Change key...", Left = 8, Top = 396, Width = 130 };
        change.Click += delegate { ChangeKey(); };
        keyList.DoubleClick += delegate { ChangeKey(); };
        var clear = new Button { Text = "Unbind", Left = 146, Top = 396, Width = 100 };
        clear.Click += delegate { if (keyList.SelectedItems.Count == 1) SetKey(keyList.SelectedItems[0], 0); };
        var reset = new Button { Text = "Default keys", Left = 254, Top = 396, Width = 120 };
        reset.Click += delegate { foreach (ListViewItem it in keyList.Items) SetKey(it, KeyNames.Parse(((Act)it.Tag).Def)); };
        p.Controls.AddRange(new Control[] { keyList, change, clear, reset });
        p.Controls.Add(new Label { Text = "No numpad? Use F-keys. Avoid Ctrl (= sneak).", Left = 386, Top = 396, Width = 230, Height = 40, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) });
        return p;
    }
    void ChangeKey() {
        if (keyList.SelectedItems.Count != 1) { SetStatus("Select an action first."); return; }
        var it = keyList.SelectedItems[0];
        using (var dlg = new Form { Text = "Press a key", ClientSize = new Size(360, 90), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, KeyPreview = true, MinimizeBox = false, MaximizeBox = false }) {
            dlg.Controls.Add(new Label { Text = "Press the new key for:\r\n" + ((Act)it.Tag).Text + "\r\n(Esc = cancel)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            int got = -1;
            dlg.KeyDown += delegate(object s, KeyEventArgs e) {
                if (e.KeyCode == Keys.Escape) { dlg.Close(); return; }
                if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu) return;
                got = (int)e.KeyCode & 0xff; e.Handled = true; e.SuppressKeyPress = true; dlg.Close();
            };
            dlg.ShowDialog(this);
            if (got > 0) {
                foreach (ListViewItem o in keyList.Items) if (o != it && KeyNames.Parse(o.SubItems[1].Text) == got) { SetKey(o, 0); SetStatus("Key " + KeyNames.Name(got) + " was used by '" + ((Act)o.Tag).Text + "' - that action is now unbound."); }
                SetKey(it, got);
            }
        }
    }
    void SetKey(ListViewItem it, int vk) {
        it.SubItems[1].Text = KeyNames.Name(vk);
        Ini.Set(ini, "keys", ((Act)it.Tag).Id, KeyNames.Name(vk)); Stamp();
        SetStatus("Saved: " + ((Act)it.Tag).Text + " = " + KeyNames.Name(vk));
    }

    TabPage BuildHelp() {
        var p = new TabPage("Help");
        var t = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = SystemColors.Window, Font = new Font("Segoe UI", 9.5f) };
        t.Text = "EnshroudedVR v1.3.1 - quick help\r\n\r\n" +
            "\u2022 Start your OpenXR runtime (Virtual Desktop / Quest Link / SteamVR) first, then the game. Press the Recenter key (Home) once in the world.\r\n" +
            "\u2022 Every hotkey shows a short message inside the headset and beeps.\r\n" +
            "\u2022 This window can stay open while you play: every change is written to vr.ini and the mod applies it within ~0.5 s.\r\n\r\n" +
            "Depth vs. world size: stereo strength (IPD) above 100% gives more 3D but makes the world look smaller (default 120%, Author Golden 150%). " +
            "For depth at normal scale move the camera closer (Camera distance) and keep 6DoF enabled.\r\n\r\n" +
            "Sharper image: set the game's Display Mode to WINDOWED - the mod defaults to 2496x1872 (4:3, sharp VR + normal menus) or try Author Golden 2880x2160, square presets, or custom WxH up to 8192x8192 (tab Display & Headset). " +
            "Keep 72+ fps: DLSS Quality, and switch off the game's automatic render scale.\r\n\r\n" +
            "Image & Menu tab: toggle the DLSS/DLAA stereo fix (Num1), tune AMD CAS sharpening (Num9) and colour, and resize or crop the virtual menu screen (PageUp / PageDown / End).\r\n\r\n" +
            "Quest via Air Link: raise the Link bitrate (Oculus Debug Tool > Encode Bitrate 150) for a cleaner image.\r\n\r\n" +
            "Problems: open the log (button below) and attach vrlog.txt to your report. Uninstall: run Uninstall_EnshroudedVR.bat in the game folder.";
        t.GotFocus += delegate { t.SelectionLength = 0; }; t.TabStop = false;
        p.Controls.Add(t); return p;
    }

    void Changed(string key) { if (loading) return; pending.Add(key); debounce.Stop(); debounce.Start(); }
    void Flush() {
        var names = new List<string>();
        foreach (var k in pending) {
            if (k == "force_window") {
                Ini.Set(ini, "vr", "force_window", fwValue);
                names.Add("force_window=" + fwValue);
                continue;
            }
            ComboBox sc; if (sCombos.TryGetValue(k, out sc)) { string v = sVals[k][Math.Max(0, sc.SelectedIndex)]; Ini.Set(ini, "vr", k, v); names.Add(k + "=" + v); continue; }
            Ini.Set(ini, "vr", k, Value(k).ToString()); names.Add(k + "=" + Value(k));
        }
        pending.Clear(); Stamp();
        if (names.Count > 0) SetStatus("Saved " + string.Join(", ", names.ToArray()) + "  (applies live)");
    }
    int Value(string k) {
        TrackBar tb; CheckBox cb; ComboBox c;
        if (bars.TryGetValue(k, out tb)) return tb.Value * (int)tb.Tag;
        if (checks.TryGetValue(k, out cb)) return cb.Checked ? 1 : 0;
        if (combos.TryGetValue(k, out c)) return comboVals[k][Math.Max(0, c.SelectedIndex)];
        return 0;
    }
    void SetValue(string k, int v) {
        TrackBar tb; CheckBox cb; ComboBox c;
        if (bars.TryGetValue(k, out tb)) {
            int s = (int)tb.Tag;
            int tv = (int)Math.Round(v / (double)s);
            tb.Value = Math.Max(tb.Minimum, Math.Min(tb.Maximum, tv));
            barVals[k].Text = (tb.Value * s) + (string)barVals[k].Tag;
        }
        else if (checks.TryGetValue(k, out cb)) cb.Checked = v != 0;
        else if (combos.TryGetValue(k, out c)) { int i = Array.IndexOf(comboVals[k], v); c.SelectedIndex = i < 0 ? Array.IndexOf(comboVals[k], defaults[k]) : i; }
    }
    void LoadAll() {
        loading = true;
        foreach (var k in defaults.Keys) SetValue(k, Ini.GetInt(ini, k, defaults[k]));
        SetForceWindowControl(Ini.Get(ini, "vr", "force_window", fwDefault), false);
        foreach (var k in sCombos.Keys) { string v = Ini.Get(ini, "vr", k, sDefs[k]).Trim(); int i = Array.IndexOf(sVals[k], v);
            if (i < 0) i = Array.IndexOf(sVals[k], sDefs[k]); sCombos[k].SelectedIndex = Math.Max(0, i); }
        foreach (ListViewItem it in keyList.Items) {
            var a = (Act)it.Tag; int vk = KeyNames.Parse(Ini.Get(ini, "keys", a.Id, a.Def)); if (vk < 0) vk = KeyNames.Parse(a.Def);
            it.SubItems[1].Text = KeyNames.Name(vk);
        }
        loading = false; Stamp();
    }
    void ApplyPreset(int i) {
        var v = new Dictionary<string, int>(defaults);
        if (i == 0) {
            SetForceWindowControl("2496x1872", true);
        } else if (i == 1) {
            SetForceWindowControl("2880x2160", true);
            v["ipd_pct"] = 150;
        } else if (i == 2) {
            v["ipd_pct"] = 150;
        } else if (i == 3) {
            v["hud_mode"] = 1;
            v["cam_dist_pct"] = 100;
        } else if (i == 4) {
            v["hud_mode"] = 2;
            v["cam_dist_pct"] = 110;
        } else if (i == 5) {
            SetForceWindowControl("3680x3200", true);
            v["ipd_pct"] = 120;
            v["dlss_fix"] = 1;
            v["post_sharpen"] = 50;
            v["hud_mode"] = 2;
            v["head_pos"] = 1;
        }
        foreach (var k in v.Keys) { SetValue(k, v[k]); pending.Add(k); }
        FlushNow(); SetStatus("Preset applied (live).");
    }
    void Stamp() { lastWrite = File.Exists(ini) ? File.GetLastWriteTimeUtc(ini) : DateTime.MinValue; }
    void CheckExternal() {   // the game changed vr.ini (hotkey) -> reflect it here
        if (pending.Count > 0 || !File.Exists(ini)) return;
        var t = File.GetLastWriteTimeUtc(ini);
        if (t != lastWrite) { LoadAll(); SetStatus("Updated from the game (hotkey) at " + DateTime.Now.ToString("HH:mm:ss")); }
    }
    void SetStatus(string s) { status.Text = s; }
    public void FlushNow() { debounce.Stop(); Flush(); }
    public void SetForTest(string k, int v) { SetValue(k, v); pending.Add(k); }
    public int GetForTest(string k) { return Value(k); }
    public void ReloadForTest() { LoadAll(); }
    public void SetSForTest(string k, int idx) {
        if (k == "force_window") {
            if (idx >= 0 && idx < 7) SetForceWindowControl(fwVals[idx], true);
            return;
        }
        sCombos[k].SelectedIndex = idx; pending.Add(k);
    }
    public string GetSForTest(string k) {
        if (k == "force_window") return fwValue;
        return sVals[k][sCombos[k].SelectedIndex];
    }
    public bool SetCustomForceWindowForTest(string raw) {
        fwCustomBox.Text = raw;
        return ApplyCustomForceWindow(false);
    }
    public int GetForceWindowComboIndexForTest() { return fwCombo.SelectedIndex; }
    public string GetForceWindowCustomTextForTest() { return fwCustomBox.Text; }
    public void ApplyPresetForTest(int i) { ApplyPreset(i); }
    public int GetKeyCountForTest() { return keyList.Items.Count; }
    public string GetKeyBindingForTest(string id) {
        foreach (ListViewItem it in keyList.Items) if (((Act)it.Tag).Id == id) return it.SubItems[1].Text;
        return null;
    }

    static bool Assert(bool cond, string msg, List<string> fails) {
        Console.WriteLine((cond ? "[PASS] " : "[FAIL] ") + msg);
        if (!cond) fails.Add(msg);
        return cond;
    }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread]
    static int Main(string[] args) {
        try { SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        string exeDir = AppDomain.CurrentDomain.BaseDirectory;
        string ini = Path.Combine(exeDir, "vr.ini");
        bool hasIniArg = false;
        bool isSelftest = false;
        string screenshotPrefix = null;
        for (int i = 0; i < args.Length; ++i) {
            if (args[i] == "--ini" && i + 1 < args.Length) {
                ini = Path.GetFullPath(args[++i]);
                hasIniArg = true;
            } else if (args[i] == "--selftest") {
                isSelftest = true;
            } else if (args[i] == "--screenshot" && i + 1 < args.Length) {
                screenshotPrefix = args[++i];
            }
        }
        bool cleanupTempIni = false;
        if (isSelftest && !hasIniArg) {
            ini = Path.Combine(Path.GetTempPath(), "enshroudedvr_selftest_" + Process.GetCurrentProcess().Id + ".ini");
            cleanupTempIni = true;
        }
        string iniDir = Path.GetDirectoryName(ini);
        if (!string.IsNullOrEmpty(iniDir) && (isSelftest || screenshotPrefix != null) && !Directory.Exists(iniDir)) {
            Directory.CreateDirectory(iniDir);
        }
        if (!hasIniArg && !isSelftest && screenshotPrefix == null &&
            (!Directory.Exists(Path.Combine(exeDir, "..")) || !File.Exists(Path.Combine(exeDir, "openxr_loader.dll")))) {
            if (!File.Exists(ini)) MessageBox.Show("Put EnshroudedVR-Config.exe into <Enshrouded>\\enshrouded_vr\\ (next to openxr_loader.dll).\r\nvr.ini will be created here:\r\n" + ini, "EnshroudedVR");
        }
        var f = new MainForm(ini);
        if (isSelftest) {
            var fails = new List<string>();
            if (File.Exists(ini)) File.Delete(ini);
            f.ReloadForTest();

            // 1. Defaults 2A + 24 public keys check
            Assert(f.GetSForTest("force_window") == "2496x1872", "default force_window=2496x1872", fails);
            Assert(f.GetForceWindowComboIndexForTest() == 3, "default force_window combo index=3", fails);
            Assert(f.GetForTest("ipd_pct") == 120, "default ipd_pct=120", fails);
            Assert(f.GetForTest("dlss_fix") == 1, "default dlss_fix=1", fails);
            Assert(f.GetForTest("post_sharpen") == 50, "default post_sharpen=50", fails);
            Assert(f.GetForTest("post_contrast") == 100, "default post_contrast=100", fails);
            Assert(f.GetForTest("post_saturation") == 100, "default post_saturation=100", fails);
            Assert(f.GetForTest("post_brightness") == 100, "default post_brightness=100", fails);
            Assert(f.GetForTest("hud_mode") == 2, "default hud_mode=2", fails);
            Assert(f.GetForTest("head_pos") == 1, "default head_pos=1", fails);
            Assert(f.GetForTest("menu_deg") == 60, "default menu_deg=60", fails);
            Assert(f.GetForTest("menu_shape") == 0, "default menu_shape=0", fails);
            Assert(f.GetKeyCountForTest() == 24, "public [keys] count == 24", fails);
            Assert(f.GetKeyBindingForTest("sharpen") == "Num9", "key sharpen=Num9", fails);
            Assert(f.GetKeyBindingForTest("dlss_mode") == "Num1", "key dlss_mode=Num1", fails);
            Assert(f.GetKeyBindingForTest("menu_bigger") == "PageUp", "key menu_bigger=PageUp", fails);
            Assert(f.GetKeyBindingForTest("menu_smaller") == "PageDown", "key menu_smaller=PageDown", fails);
            Assert(f.GetKeyBindingForTest("menu_shape") == "End", "key menu_shape=End", fails);
            Assert(f.GetKeyBindingForTest("yaw_sign") == "None" && f.GetKeyBindingForTest("pitch_sign") == "None" && f.GetKeyBindingForTest("roll_mode") == "None", "advanced keys default None", fails);
            string[] expectedKeyIds = {
                "recenter", "ipd_up", "ipd_down", "ipd_up_alt", "ipd_down_alt", "ipd_reset",
                "cam_closer", "cam_farther", "cam_reset", "hud_mode", "fov_toggle", "fov_fill_fit",
                "head_look", "six_dof", "toggle_tracking", "stereo_mode", "sharpen", "dlss_mode",
                "menu_bigger", "menu_smaller", "menu_shape", "yaw_sign", "pitch_sign", "roll_mode"
            };
            bool allPublicPresent = expectedKeyIds.Length == 24 && f.GetKeyCountForTest() == 24;
            foreach (string kid in expectedKeyIds) if (f.GetKeyBindingForTest(kid) == null) allPublicPresent = false;
            Assert(allPublicPresent, "all 24 public [keys] actions present and no extras", fails);

            // 2. Round-trip old & new fields + preset index 1 (1620x1620)
            f.SetForTest("ipd_pct", 230); f.SetForTest("hud_mode", 0); f.SetForTest("stereo", -1); f.SetForTest("head_pos", 0);
            f.SetForTest("dlss_fix", 0); f.SetForTest("post_sharpen", 75); f.SetForTest("post_contrast", 125); f.SetForTest("post_saturation", 80); f.SetForTest("post_brightness", 110);
            f.SetForTest("menu_deg", 85); f.SetForTest("menu_shape", 2);
            f.SetSForTest("force_window", 1);
            Assert(f.GetForceWindowCustomTextForTest() == "1620x1620", "preset selection syncs custom box to 1620x1620", fails);
            f.FlushNow();
            f.SetForTest("ipd_pct", 10); f.SetForTest("dlss_fix", 1); f.SetForTest("post_sharpen", 0); f.SetForTest("menu_deg", 20); f.SetForTest("menu_shape", 0);
            f.ReloadForTest();
            Assert(f.GetForTest("ipd_pct") == 230 && f.GetForTest("hud_mode") == 0 && f.GetForTest("stereo") == -1 && f.GetForTest("head_pos") == 0, "round-trip old fields", fails);
            Assert(f.GetForTest("dlss_fix") == 0 && f.GetForTest("post_sharpen") == 75 && f.GetForTest("post_contrast") == 125 && f.GetForTest("post_saturation") == 80 && f.GetForTest("post_brightness") == 110, "round-trip Image fields", fails);
            Assert(f.GetForTest("menu_deg") == 85 && f.GetForTest("menu_shape") == 2 && f.GetSForTest("force_window") == "1620x1620", "round-trip Menu & force_window index 1", fails);

            // 3. Custom force_window validation + 4700x3700 round-trip + flush safety
            Assert(!f.SetCustomForceWindowForTest("639x480"), "reject W<640", fails);
            Assert(!f.SetCustomForceWindowForTest("8193x2000"), "reject W>8192", fails);
            Assert(!f.SetCustomForceWindowForTest("1920x479"), "reject H<480", fails);
            Assert(!f.SetCustomForceWindowForTest("1920x8193"), "reject H>8192", fails);
            Assert(!f.SetCustomForceWindowForTest("bad_res"), "reject non-WxH", fails);
            Assert(f.SetCustomForceWindowForTest("4700x3700"), "accept custom 4700x3700", fails);
            f.FlushNow();
            f.SetForTest("ipd_pct", 130); f.FlushNow();
            f.ReloadForTest();
            Assert(f.GetForceWindowComboIndexForTest() == 7 && f.GetForceWindowCustomTextForTest() == "4700x3700" && f.GetSForTest("force_window") == "4700x3700", "custom 4700x3700 preserved across Flush and ReloadForTest", fails);

            // 4. Author Golden preset round-trip
            f.ApplyPresetForTest(1);
            f.FlushNow();
            f.SetForTest("ipd_pct", 10); f.SetSForTest("force_window", 0);
            f.ReloadForTest();
            Assert(f.GetSForTest("force_window") == "2880x2160" && f.GetForceWindowComboIndexForTest() == 4 && f.GetForceWindowCustomTextForTest() == "2880x2160", "Author Golden force_window=2880x2160", fails);
            Assert(f.GetForTest("ipd_pct") == 150 && f.GetForTest("dlss_fix") == 1 && f.GetForTest("post_sharpen") == 50 && f.GetForTest("hud_mode") == 2 && f.GetForTest("head_pos") == 1 && f.GetForTest("menu_deg") == 60 && f.GetForTest("menu_shape") == 0, "Author Golden settings round-trip", fails);

            // 5. High-Res HMD preset + Defaults preset
            f.ApplyPresetForTest(5); f.FlushNow(); f.ReloadForTest();
            Assert(f.GetSForTest("force_window") == "3680x3200" && f.GetForTest("ipd_pct") == 120 && f.GetForTest("dlss_fix") == 1 && f.GetForTest("post_sharpen") == 50 && f.GetForTest("hud_mode") == 2 && f.GetForTest("head_pos") == 1, "High-Res HMD preset round-trip", fails);
            f.ApplyPresetForTest(0); f.FlushNow(); f.ReloadForTest();
            Assert(f.GetSForTest("force_window") == "2496x1872" && f.GetForTest("ipd_pct") == 120 && f.GetForTest("hud_mode") == 2 && f.GetForTest("head_pos") == 1, "Defaults (v1.3.1) preset round-trip", fails);

            f.Dispose();
            if (cleanupTempIni && File.Exists(ini)) File.Delete(ini);
            Console.WriteLine(fails.Count == 0 ? "SELFTEST PASS" : ("SELFTEST FAIL (" + fails.Count + " failures)"));
            return fails.Count == 0 ? 0 : 1;
        }
        if (screenshotPrefix != null) {
            string ssDir = Path.GetDirectoryName(Path.GetFullPath(screenshotPrefix));
            if (!string.IsNullOrEmpty(ssDir) && !Directory.Exists(ssDir)) Directory.CreateDirectory(ssDir);
            f.Show(); Application.DoEvents();
            for (int i = 0; i < f.Tabs.TabCount; ++i) {
                f.Tabs.SelectedIndex = i; f.Refresh(); Application.DoEvents();
                using (var bmp = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height)); bmp.Save(screenshotPrefix + "_" + i + ".png"); }
            }
            f.Close();
            return 0;
        }
        Application.Run(f); return 0;
    }
}
