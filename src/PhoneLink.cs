using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using Mutex = System.Threading.Mutex;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PhoneLink
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(15, 17, 21);
        public static readonly Color Card = Color.FromArgb(23, 26, 32);
        public static readonly Color CardHover = Color.FromArgb(29, 33, 41);
        public static readonly Color CardSel = Color.FromArgb(30, 38, 52);
        public static readonly Color Border = Color.FromArgb(38, 43, 51);
        public static readonly Color Text = Color.FromArgb(232, 234, 237);
        public static readonly Color Muted = Color.FromArgb(138, 145, 156);
        public static readonly Color Accent = Color.FromArgb(76, 141, 255);
        public static readonly Color AccentHover = Color.FromArgb(110, 165, 255);
        public static readonly Color AccentDown = Color.FromArgb(52, 120, 235);
        public static readonly Color Green = Color.FromArgb(61, 220, 132);
        public static readonly Color Orange = Color.FromArgb(255, 181, 71);
        public static readonly Color Red = Color.FromArgb(255, 92, 92);
        public static readonly Color Btn = Color.FromArgb(35, 40, 48);
        public static readonly Color BtnHover = Color.FromArgb(43, 49, 59);
        public static readonly Color BtnDown = Color.FromArgb(30, 34, 41);
        public static readonly Color IconCircleUsb = Color.FromArgb(30, 46, 74);
        public static readonly Color IconCircleWifi = Color.FromArgb(36, 32, 58);

        public static readonly Font FTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font FSub = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font FSmall = new Font("Segoe UI", 8f, FontStyle.Bold);
        public static readonly Font FBtn = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font FPill = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        public static readonly Font FGlyph = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        public static readonly Font FHead = new Font("Segoe UI", 12f, FontStyle.Bold);
        public static readonly Font FBody = new Font("Segoe UI", 9.5f, FontStyle.Regular);

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            int d = rad * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal static class Win32
    {
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);
        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

        public const uint GA_ROOT = 2;
        public const int WS_EX_TRANSPARENT = 0x20;
        public const int WS_EX_NOACTIVATE = 0x8000000;
        public const int WS_EX_TOOLWINDOW = 0x80;
    }

    internal sealed class AdbDev
    {
        public string Serial = "";
        public string State = "";
        public string Model = "";
        public bool IsWifi { get { return Serial.IndexOf(':') >= 0; } }
    }

    internal sealed class Hist
    {
        public string Model = "";
        public string UsbSerial = "";
        public string WifiIp = "";
        public string LastType = "";
        public DateTime LastSeen = DateTime.MinValue;
    }

        internal sealed class Row
    {
        public Hist H;
        public bool Usb;
        public string Serial = "";
        public string State = "";
        public bool Live;
        public bool UsbAvail;
        public bool WifiAvail;
        public string UsbSerial = "";
        public string WifiSerial = "";
        public string UsbState = "";
        public string WifiState = "";

        public void Apply()
        {
            Serial = Usb ? UsbSerial : WifiSerial;
            State = Usb ? UsbState : WifiState;
            Live = Usb ? UsbAvail : WifiAvail;
        }
    }
    internal static class Core
    {
        public static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

        public static string Adb { get { return Path.Combine(Dir, "adb.exe"); } }
        public static string ScrcpyExe { get { return Path.Combine(Dir, "scrcpy.exe"); } }
        public static string IpFile { get { return Path.Combine(Dir, "phone-ip.txt"); } }
        public static string HistFile { get { return Path.Combine(Dir, "phonelink-history.txt"); } }

        public static string SettingsFile { get { return Path.Combine(Dir, "phone-settings.txt"); } }

        public static string GetSetting(string key, string def)
        {
            try
            {
                if (!File.Exists(SettingsFile)) return def;
                foreach (string l in File.ReadAllLines(SettingsFile, Encoding.UTF8))
                {
                    string s = l.Trim();
                    if (s.StartsWith(key + "=")) return s.Substring(key.Length + 1);
                }
            }
            catch { }
            return def;
        }

        public static void SetSetting(string key, string val)
        {
            try
            {
                List<string> lines = new List<string>();
                bool done = false;
                if (File.Exists(SettingsFile))
                {
                    foreach (string l in File.ReadAllLines(SettingsFile, Encoding.UTF8))
                    {
                        string s = l.Trim();
                        if (s.StartsWith(key + "=")) { lines.Add(key + "=" + val); done = true; }
                        else if (s.Length > 0) lines.Add(s);
                    }
                }
                if (!done) lines.Add(key + "=" + val);
                File.WriteAllText(SettingsFile, string.Join(Environment.NewLine, lines.ToArray()) + Environment.NewLine, new UTF8Encoding(false));
            }
            catch { }
        }

        public static bool LoadAuto() { return GetSetting("auto", "0") == "1"; }

        public static void SaveAuto(bool on) { SetSetting("auto", on ? "1" : "0"); }

        // Автозапуск при входе: HKCU\...\Run, значение PhoneLink = "<exe>" --tray.
        // HKCU — без админа и без UAC, как у остальных наших утилит.
        public static string RunPath { get { return @"Software\Microsoft\Windows\CurrentVersion\Run"; } }

        public static bool LoadStartup()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunPath))
                {
                    if (k == null) return false;
                    object v = k.GetValue("PhoneLink");
                    if (v == null) return false;
                    return Convert.ToString(v).IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public static void SaveStartup(bool on)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunPath))
                {
                    if (k == null) return;
                    if (on) k.SetValue("PhoneLink", "\"" + Application.ExecutablePath + "\" --tray");
                    else k.DeleteValue("PhoneLink", false);
                }
            }
            catch { }
        }

        // Автозапуск включён по умолчанию: если пользователь ещё не трогал галочку,
        // при первом старте сами прописываем ключ в автозагрузку.
        public static void EnsureStartupDefault()
        {
            if (GetSetting("startup", "") != "") return;
            SetSetting("startup", "1");
            SaveStartup(true);
        }

        public static string AdbRun(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Adb, args);
                psi.WorkingDirectory = Dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process p = Process.Start(psi))
                {
                    StringBuilder sb = new StringBuilder();
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) sb.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) sb.AppendLine(e.Data); };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(10000)) { try { p.Kill(); } catch { } }
                    p.WaitForExit(500);
                    return sb.ToString();
                }
            }
            catch { return ""; }
        }

        // spacedesk у нас всегда работает по Wi-Fi, кабель он не занимает,
        // поэтому adb-сервер при выходе больше не гасится — он никому не мешает.

        public static List<AdbDev> GetDevices()
        {
            List<AdbDev> res = new List<AdbDev>();
            string outp = AdbRun("devices -l");
            string[] lines = outp.Replace("\r", "").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("List of devices")) continue;
                // adb пишет служебные строки в тот же поток. При холодном старте сервера
                // это "* daemon not running; starting now at tcp:5037" и
                // "* daemon started successfully" — раньше они попадали в список как
                // фейковое устройство "*" со статусом "daemon" и мелькали при запуске.
                if (line.StartsWith("*")) continue;
                if (line.StartsWith("adb ")) continue;
                if (line.StartsWith("error")) continue;
                if (line.StartsWith("cannot")) continue;
                string[] parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                AdbDev d = new AdbDev();
                d.Serial = parts[0];
                d.State = parts[1];
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i].StartsWith("model:"))
                        d.Model = parts[i].Substring(6).Replace('_', ' ');
                }
                if (string.IsNullOrEmpty(d.Model)) d.Model = d.Serial;
                res.Add(d);
            }
            return res;
        }

        public static string GetScrcpySerial()
        {
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='scrcpy.exe'"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        string cmd = Convert.ToString(mo["CommandLine"]);
                        Match m = Regex.Match(cmd, "--serial=(\\S+)");
                        if (m.Success) return m.Groups[1].Value;
                        return "?";
                    }
                }
            }
            catch { }
            return "";
        }

        // На телефоне сейчас открыто «защищённое» окно (FLAG_SECURE): экран
        // блокировки, поле пароля, банковское приложение. Захват такого окна
        // система отдаёт чёрным прямоугольником — на этом и построено определение.
        public static bool IsSecureScreen(string serial)
        {
            string s = serial == null ? "" : serial;
            string args = (s.Length > 0 ? "-s " + s + " " : "") +
                "shell \"dumpsys window windows | grep -E '^  Window #|SECURE|isVisible='\"";
            string o = AdbRun(args);
            if (string.IsNullOrEmpty(o)) return false;

            bool sec = false;
            bool vis = false;
            foreach (string raw in o.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("Window #"))
                {
                    if (sec && vis) return true;
                    sec = false;
                    vis = false;
                    continue;
                }
                if (line.Contains("SECURE")) sec = true;
                if (line.Contains("isVisible=true")) vis = true;
            }
            return sec && vis;
        }

        // Есть ли вообще живой процесс зеркала (даже если окно свёрнуто).
        public static bool HasMirror()
        {
            try { return Process.GetProcessesByName("scrcpy").Length > 0; }
            catch { return false; }
        }

        public static void StopMirror()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("scrcpy");
                foreach (Process p in ps) { try { p.Kill(); } catch { } }
                if (ps.Length > 0) System.Threading.Thread.Sleep(800);
            }
            catch { }
        }

        public static Process StartMirror(string serial, StringBuilder err)
        {
            string title = serial.IndexOf(':') >= 0 ? "Phone-WiFi" : "Phone-USB";
            ProcessStartInfo psi = new ProcessStartInfo(ScrcpyExe);
            psi.WorkingDirectory = Dir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.Arguments = "--serial=" + serial
                + " --max-size=1280 --video-bit-rate=12M --max-fps=60 --stay-awake"
                + " --window-title=" + title
                + " --keyboard=uhid --mouse=uhid";

            Process p = Process.Start(psi);
            StringBuilder sb = err;
            p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { };
            p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
            {
                if (e.Data != null) { lock (sb) sb.AppendLine(e.Data); }
            };
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            return p;
        }

        public static List<Hist> LoadHist()
        {
            List<Hist> list = new List<Hist>();
            try
            {
                if (!File.Exists(HistFile)) return list;
                foreach (string line in File.ReadAllLines(HistFile, Encoding.UTF8))
                {
                    string[] p = line.Split('|');
                    if (p.Length < 5) continue;
                    Hist h = new Hist();
                    h.Model = p[0];
                    h.UsbSerial = p[1];
                    h.WifiIp = p[2];
                    h.LastType = p[3];
                    long ticks;
                    if (long.TryParse(p[4], out ticks)) h.LastSeen = new DateTime(ticks);
                    list.Add(h);
                }
            }
            catch { }
            return list;
        }

        public static void SaveHist(List<Hist> list)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (Hist h in list)
                {
                    string model = (h.Model == null ? "" : h.Model).Replace("|", "/");
                    sb.AppendLine(model + "|" + h.UsbSerial + "|" + h.WifiIp + "|" + h.LastType + "|" + h.LastSeen.Ticks);
                }
                File.WriteAllText(HistFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static string MapState(string st)
        {
            if (st == "device") return "Доступно";
            if (st == "unauthorized") return "Нет прав";
            if (st == "offline") return "Офлайн";
            if (st == "no permissions") return "Нет прав";
            if (string.IsNullOrEmpty(st)) return "Недоступно";
            return st;
        }
    }

    internal sealed class FlatButton : Control
    {
        public bool Accent;
        private bool hover;
        private bool down;

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Theme.FBtn;
            Height = 40;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color bg;
            if (!Enabled) bg = Color.FromArgb(26, 30, 36);
            else if (Accent) bg = down ? Theme.AccentDown : (hover ? Theme.AccentHover : Theme.Accent);
            else bg = down ? Theme.BtnDown : (hover ? Theme.BtnHover : Theme.Btn);

            using (GraphicsPath p = Theme.Round(r, 9))
            {
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                if (!Accent)
                {
                    using (Pen pen = new Pen(Enabled ? Theme.Border : Color.FromArgb(32, 37, 44))) g.DrawPath(pen, p);
                }
            }

            Color fg = !Enabled ? Color.FromArgb(90, 97, 106) : (Accent ? Color.White : Theme.Text);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class IconButton : Control
    {
        public enum Kind { Info, History, Minimize, Close }
        public Kind IconKind;

        private bool hover;
        private bool down;

        public IconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(32, 28);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg;
            if (IconKind == Kind.Close && (hover || down)) bg = down ? Color.FromArgb(200, 60, 60) : Theme.Red;
            else bg = down ? Theme.BtnDown : (hover ? Theme.BtnHover : Color.Transparent);

            if (bg != Color.Transparent)
            {
                using (GraphicsPath p = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 7))
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
            }

            Color fg = (IconKind == Kind.Close && (hover || down)) ? Color.White : Theme.Muted;
            using (Pen pen = new Pen(fg, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width / 2f, cy = Height / 2f;

                if (IconKind == Kind.Info)
                {
                    using (SolidBrush b = new SolidBrush(fg)) g.FillEllipse(b, cx - 7, cy - 7, 14, 14);
                    TextRenderer.DrawText(g, "i", Theme.FSmall,
                        new Rectangle((int)(cx - 7), (int)(cy - 8), 14, 16), Theme.Bg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else if (IconKind == Kind.History)
                {
                    g.DrawEllipse(pen, cx - 7, cy - 7, 14, 14);
                    g.DrawLine(pen, cx, cy - 3.5f, cx, cy);
                    g.DrawLine(pen, cx, cy, cx + 3.5f, cy + 1.5f);
                }
                else if (IconKind == Kind.Minimize)
                {
                    g.DrawLine(pen, cx - 6, cy + 1, cx + 6, cy + 1);
                }
                else
                {
                    g.DrawLine(pen, cx - 5.5f, cy - 5.5f, cx + 5.5f, cy + 5.5f);
                    g.DrawLine(pen, cx + 5.5f, cy - 5.5f, cx - 5.5f, cy + 5.5f);
                }
            }
        }
    }

    internal sealed class CustomCheck : Control
    {
        public bool Checked;
        private bool hover;

        public CustomCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Theme.FSub;
            Height = 24;
        }

        public event EventHandler CheckedChanged;

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Checked = !Checked;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(0, (Height - 18) / 2, 18, 18);

            using (GraphicsPath p = Theme.Round(box, 5))
            {
                using (SolidBrush b = new SolidBrush(Checked ? Theme.Accent : (hover ? Theme.BtnHover : Theme.Card))) g.FillPath(b, p);
                using (Pen pen = new Pen(Checked ? Theme.Accent : Theme.Border)) g.DrawPath(pen, p);
            }

            if (Checked)
            {
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, new PointF[] {
                        new PointF(box.X + 4.5f, box.Y + 9f),
                        new PointF(box.X + 7.5f, box.Y + 12f),
                        new PointF(box.X + 13.5f, box.Y + 5.5f)
                    });
                }
            }

            TextRenderer.DrawText(g, Text, Font, new Rectangle(26, 0, Width - 26, Height), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
    }

    internal sealed class DeviceCard : Control
    {
        public Row Data;
        public bool Selected;
        public bool IsCurrent;
        private bool hover;

        public event EventHandler CardClick;
        public event EventHandler CardDoubleClick;
        public event Action<DeviceCard, bool> TypeClick;

        public DeviceCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Height = 76;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        public Rectangle[] PillRects()
        {
            Rectangle[] rr = new Rectangle[2];
            string[] names = new string[] { "Wi-Fi", "USB" };
            int x = 62;
            for (int i = 0; i < 2; i++)
            {
                Size s = TextRenderer.MeasureText(names[i], Theme.FSmall);
                int w = s.Width + 18;
                rr[i] = new Rectangle(x, 34, w, 21);
                x += w + 6;
            }
            return rr;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Rectangle[] pr = PillRects();
                if (pr[0].Contains(e.Location)) { if (TypeClick != null) TypeClick(this, false); base.OnMouseDown(e); return; }
                if (pr[1].Contains(e.Location)) { if (TypeClick != null) TypeClick(this, true); base.OnMouseDown(e); return; }
                if (CardClick != null) CardClick(this, EventArgs.Empty);
            }
            base.OnMouseDown(e);
        }
        protected override void OnDoubleClick(EventArgs e)
        {
            if (CardDoubleClick != null) CardDoubleClick(this, EventArgs.Empty);
            base.OnDoubleClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color bg = Selected ? Theme.CardSel : (hover ? Theme.CardHover : Theme.Card);
            using (GraphicsPath p = Theme.Round(r, 11))
            {
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                using (Pen pen = new Pen(Selected ? Theme.Accent : Theme.Border, Selected ? 1.5f : 1f)) g.DrawPath(pen, p);
            }

            Rectangle ic = new Rectangle(14, (Height - 36) / 2, 36, 36);
            using (SolidBrush b = new SolidBrush(Data.Usb ? Theme.IconCircleUsb : Theme.IconCircleWifi)) g.FillEllipse(b, ic);
            TextRenderer.DrawText(g, Data.Usb ? "USB" : "WiFi", Theme.FGlyph, ic,
                Data.Usb ? Color.FromArgb(120, 175, 255) : Color.FromArgb(180, 160, 255),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int textW = Width - 62 - 150;
            TextRenderer.DrawText(g, Data.H.Model, Theme.FTitle, new Rectangle(62, 13, textW, 20), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // выбор способа подключения: Wi-Fi / USB
            string[] mnames = new string[] { "Wi-Fi", "USB" };
            bool[] mavail = new bool[] { Data.WifiAvail, Data.UsbAvail };
            Rectangle[] prs = PillRects();
            for (int i = 0; i < 2; i++)
            {
                bool sel = (i == 0) ? !Data.Usb : Data.Usb;
                Color fg;
                Color bgc;
                Color brd;
                if (sel && mavail[i]) { fg = Color.White; bgc = Theme.Accent; brd = Theme.Accent; }
                else if (sel) { fg = Color.FromArgb(205, 210, 218); bgc = Color.FromArgb(46, 52, 62); brd = Color.FromArgb(72, 80, 92); }
                else if (mavail[i]) { fg = Theme.Green; bgc = Color.FromArgb(22, 34, 32); brd = Color.FromArgb(42, 94, 74); }
                else { fg = Color.FromArgb(112, 119, 130); bgc = Color.FromArgb(26, 30, 36); brd = Theme.Border; }

                using (GraphicsPath pp = Theme.Round(prs[i], 10))
                {
                    using (SolidBrush b = new SolidBrush(bgc)) g.FillPath(b, pp);
                    using (Pen pen = new Pen(brd)) g.DrawPath(pen, pp);
                }
                TextRenderer.DrawText(g, mnames[i], Theme.FSmall, prs[i], fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            string ptxt;
            Color pfg;
            Color pbg;

            if (IsCurrent) { ptxt = "В эфире"; pfg = Color.White; pbg = Theme.Accent; }
            else if (Data.Live) { ptxt = "Доступно"; pfg = Theme.Green; pbg = Color.FromArgb(30, 61, 220, 132); }
            else if (Data.State == "Недоступно") { ptxt = "Недоступно"; pfg = Theme.Muted; pbg = Color.FromArgb(26, 38, 43, 51); }
            else { ptxt = Data.State; pfg = Theme.Orange; pbg = Color.FromArgb(30, 255, 181, 71); }

            Size ts = TextRenderer.MeasureText(ptxt, Theme.FPill);
            int pw = ts.Width + 22;
            Rectangle pr = new Rectangle(Width - pw - 14, (Height - 24) / 2, pw, 24);
            using (GraphicsPath pp = Theme.Round(pr, 12))
            using (SolidBrush b = new SolidBrush(pbg)) g.FillPath(b, pp);
            TextRenderer.DrawText(g, ptxt, Theme.FPill, pr, pfg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    internal sealed class HistoryRow : Control
    {
        public Hist Data;

        public HistoryRow()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 58;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.Round(r, 9))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }

            TextRenderer.DrawText(g, string.IsNullOrEmpty(Data.Model) ? "Телефон" : Data.Model, Theme.FTitle,
                new Rectangle(14, 9, Width - 180, 20), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            List<string> ch = new List<string>();
            if (!string.IsNullOrEmpty(Data.UsbSerial)) ch.Add("USB");
            if (!string.IsNullOrEmpty(Data.WifiIp)) ch.Add("Wi-Fi");
            TextRenderer.DrawText(g, string.Join(" + ", ch.ToArray()), Theme.FSub,
                new Rectangle(14, 31, Width - 180, 18), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            string when = Data.LastSeen > DateTime.MinValue ? Data.LastSeen.ToString("dd.MM.yyyy HH:mm") : "—";
            TextRenderer.DrawText(g, when, Theme.FSub, new Rectangle(Width - 160, 0, 146, Height), Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Panel titleBar;
        private readonly Panel cardsPanel;
        private readonly IconButton btnInfo;
        private readonly IconButton btnHist;
        private readonly IconButton btnMin;
        private readonly IconButton btnClose;
        private readonly FlatButton btnConnect;
        private readonly FlatButton btnDisconnect;
        private readonly FlatButton btnRefresh;
        private readonly CustomCheck chkAuto;
        private readonly Label lblStatus;
        private readonly Timer timer;
        private readonly Timer secureTimer;
        private SecureOverlay overlay;
        private SecureWatcher secureWatch;
        private bool secureNow;
        private readonly ToolTip tips;
        private readonly Image logo;

        private readonly List<DeviceCard> cards = new List<DeviceCard>();
        private List<Row> rows = new List<Row>();
        private List<Hist> hist = new List<Hist>();
        private string currentSerial = "";
        private string selectedSerial = "";
        private string signature = "";
        private bool busy;
        private DateTime lastAuto = DateTime.MinValue;

        private NotifyIcon tray;
        private bool reallyExit;
        private bool allowVisible = true;
        private bool balloonShown;

        public MainForm(bool startHidden)
        {
            if (startHidden) allowVisible = false;

            Text = "Телефон — подключение";
            ClientSize = new Size(700, 660);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.FBody;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            try
            {
                using (Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    if (ic != null) logo = ic.ToBitmap();
            }
            catch { }

            tips = new ToolTip();
            tips.BackColor = Theme.Card;
            tips.ForeColor = Theme.Text;

            titleBar = new Panel();
            titleBar.SetBounds(0, 0, 700, 64);
            titleBar.BackColor = Theme.Bg;
            titleBar.Paint += PaintTitle;
            titleBar.MouseDown += DragWindow;
            Controls.Add(titleBar);

            btnInfo = new IconButton();
            btnInfo.IconKind = IconButton.Kind.Info;
            btnInfo.SetBounds(520, 18, 32, 28);
            btnInfo.Click += delegate { ShowGuide(); };
            titleBar.Controls.Add(btnInfo);

            btnHist = new IconButton();
            btnHist.IconKind = IconButton.Kind.History;
            btnHist.SetBounds(558, 18, 32, 28);
            btnHist.Click += delegate { ShowHistory(); };
            titleBar.Controls.Add(btnHist);

            btnMin = new IconButton();
            btnMin.IconKind = IconButton.Kind.Minimize;
            btnMin.SetBounds(606, 18, 32, 28);
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            titleBar.Controls.Add(btnMin);

            btnClose = new IconButton();
            btnClose.IconKind = IconButton.Kind.Close;
            btnClose.SetBounds(644, 18, 32, 28);
            btnClose.Click += delegate { Close(); }; // крестик = в трей (см. OnFormClosing)
            titleBar.Controls.Add(btnClose);

            tips.SetToolTip(btnInfo, "Гайд");
            tips.SetToolTip(btnHist, "История устройств");
            tips.SetToolTip(btnMin, "Свернуть");
            tips.SetToolTip(btnClose, "Закрыть");

            Label sec = new Label();
            sec.Text = "УСТРОЙСТВА";
            sec.Font = Theme.FSmall;
            sec.ForeColor = Theme.Muted;
            sec.SetBounds(20, 78, 200, 18);
            Controls.Add(sec);

            cardsPanel = new Panel();
            cardsPanel.SetBounds(12, 100, 676, 392);
            cardsPanel.BackColor = Theme.Bg;
            cardsPanel.AutoScroll = true;
            Controls.Add(cardsPanel);

            btnConnect = new FlatButton();
            btnConnect.Text = "Подключить";
            btnConnect.Accent = true;
            btnConnect.SetBounds(20, 546, 150, 40);
            btnConnect.Click += delegate { ConnectSelected(false); };
            Controls.Add(btnConnect);

            btnDisconnect = new FlatButton();
            btnDisconnect.Text = "Отключить";
            btnDisconnect.SetBounds(182, 546, 130, 40);
            btnDisconnect.Click += delegate { DisconnectMirror(); };
            Controls.Add(btnDisconnect);

            btnRefresh = new FlatButton();
            btnRefresh.Text = "Обновить";
            btnRefresh.SetBounds(324, 546, 120, 40);
            btnRefresh.Click += delegate { RefreshAll(true); };
            Controls.Add(btnRefresh);

            chkAuto = new CustomCheck();
            chkAuto.Text = "Авто-переключение при обрыве";
            chkAuto.SetBounds(462, 554, 218, 24);
            chkAuto.Checked = Core.LoadAuto();
            chkAuto.CheckedChanged += delegate { Core.SaveAuto(chkAuto.Checked); };
            if (!File.Exists(Core.SettingsFile)) Core.SaveAuto(chkAuto.Checked);
            Controls.Add(chkAuto);

            lblStatus = new Label();
            lblStatus.SetBounds(20, 602, 660, 38);
            lblStatus.ForeColor = Theme.Muted;
            lblStatus.Font = Theme.FSub;
            lblStatus.Text = "Зеркало: не запущено";
            Controls.Add(lblStatus);

            timer = new Timer();
            timer.Interval = 2000;
            timer.Tick += delegate { RefreshAll(false); };

            // Локальный таймер под заглушку: только геометрия окна зеркала
            // (перемещение, перекрытие другими окнами). Никакого adb тут нет —
            // состояние «защищённого экрана» приходит от SecureWatcher мгновенно.
            secureTimer = new Timer();
            secureTimer.Interval = 100;
            secureTimer.Tick += delegate { UpdateOverlay(); };

            BuildTray();
        }

        // --- трей -------------------------------------------------------------

        private void BuildTray()
        {
            tray = new NotifyIcon();
            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tray.Text = "Телефон — подключение";
            tray.Visible = true;
            tray.DoubleClick += delegate { RestoreWindow(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Открыть окно", null, delegate { RestoreWindow(); });

            ToolStripMenuItem miStart = new ToolStripMenuItem("Запускать при входе");
            miStart.CheckOnClick = true;
            miStart.Checked = Core.LoadStartup();
            miStart.CheckedChanged += delegate
            {
                Core.SetSetting("startup", miStart.Checked ? "1" : "0");
                Core.SaveStartup(miStart.Checked);
            };
            menu.Items.Add(miStart);

            menu.Items.Add("Подключить", null, delegate { ConnectSelected(false); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, delegate { ExitApp(); });
            tray.ContextMenuStrip = menu;
        }

        protected override void SetVisibleCore(bool value)
        {
            // Старт с --tray: окно вообще не показываем, только иконку в трее.
            if (!allowVisible)
            {
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        internal void RestoreWindow()
        {
            allowVisible = true;
            ShowInTaskbar = true;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            try { Win32.SetForegroundWindow(Handle); } catch { }
        }

        private void HideToTray()
        {
            Hide();
            ShowInTaskbar = false;
            if (!balloonShown && tray != null)
            {
                balloonShown = true;
                try { tray.ShowBalloonTip(2500, "Телефон", "Свёрнуто в трей. Двойной клик по иконке вернёт окно.", ToolTipIcon.Info); } catch { }
            }
        }

        private void ExitApp()
        {
            reallyExit = true;
            Close();
            Application.Exit();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                // У окна без рамки нет WS_MINIMIZEBOX, поэтому Win+M / «Свернуть все»
                // его пропускают. Бит добавляем вручную — визуально ничего не меняет,
                // но система начинает сворачивать окно вместе с остальными.
                cp.Style |= 0x00020000; // WS_MINIMIZEBOX
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_SYSCOMMAND = 0x0112;
            const int SC_MINIMIZE = 0xF020;
            if (m.Msg == WM_SYSCOMMAND && (m.WParam.ToInt32() & 0xFFF0) == SC_MINIMIZE)
            {
                WindowState = FormWindowState.Minimized;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                using (GraphicsPath p = Theme.Round(new Rectangle(0, 0, Width, Height), 16))
                    Region = new Region(p);
            }
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Win32.ReleaseCapture();
                Win32.SendMessage(Handle, Win32.WM_NCLBUTTONDOWN, Win32.HTCAPTION, 0);
            }
        }

        private void PaintTitle(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle ic = new Rectangle(20, 16, 32, 32);
            if (logo != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, ic);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, ic);
                TextRenderer.DrawText(g, "T", Theme.FHead, ic, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            TextRenderer.DrawText(g, "Телефон", Theme.FHead, new Rectangle(62, 12, 300, 22), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "USB  ·  Wi-Fi  ·  зеркало экрана", Theme.FSub, new Rectangle(62, 34, 400, 18), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            using (Pen pen = new Pen(Theme.Border)) g.DrawLine(pen, 0, 63, Width, 63);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RefreshAll(true);
            timer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit)
            {
                // Крестик больше не выходит из программы: прячемся в трей,
                // опрос устройств и авто-переключение продолжают работать.
                e.Cancel = true;
                HideToTray();
                return;
            }
            timer.Stop();
            secureTimer.Stop();
            StopSecureWatch();
            HideOverlay();
            if (overlay != null) { try { overlay.Dispose(); } catch { } overlay = null; }
            if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
            base.OnFormClosing(e);
        }

        private async void RefreshAll(bool force)
        {
            if (busy) return;
            busy = true;
            try
            {
                List<AdbDev> devs = await Task.Run(() => Core.GetDevices());
                string cur = await Task.Run(() => Core.GetScrcpySerial());
                List<Hist> h = await Task.Run(() => Core.LoadHist());

                foreach (AdbDev d in devs)
                {
                    Hist target = null;
                    if (d.IsWifi)
                    {
                        string ip = d.Serial.Substring(0, d.Serial.IndexOf(':'));
                        target = h.FirstOrDefault(x => x.WifiIp == ip);
                        if (target == null) target = h.FirstOrDefault(x => x.Model == d.Model);
                        if (target == null) { target = new Hist(); target.Model = d.Model; h.Add(target); }
                        target.WifiIp = ip;
                    }
                    else
                    {
                        target = h.FirstOrDefault(x => x.UsbSerial == d.Serial);
                        if (target == null) target = h.FirstOrDefault(x => x.Model == d.Model && string.IsNullOrEmpty(x.UsbSerial));
                        if (target == null) { target = new Hist(); target.Model = d.Model; h.Add(target); }
                        target.UsbSerial = d.Serial;
                    }
                    if (string.IsNullOrEmpty(target.Model) || target.Model == target.UsbSerial) target.Model = d.Model;
                    target.LastSeen = DateTime.Now;
                }

                                List<Hist> merged = new List<Hist>();
                foreach (Hist hh in h)
                {
                    Hist t = null;
                    foreach (Hist m in merged)
                    {
                        bool sameUsb = !string.IsNullOrEmpty(hh.UsbSerial) && hh.UsbSerial == m.UsbSerial;
                        bool sameWifi = !string.IsNullOrEmpty(hh.WifiIp) && hh.WifiIp == m.WifiIp;
                        bool sameModel = !string.IsNullOrEmpty(hh.Model) && hh.Model == m.Model
                            && !(!string.IsNullOrEmpty(hh.UsbSerial) && !string.IsNullOrEmpty(m.UsbSerial) && hh.UsbSerial != m.UsbSerial);
                        if (sameUsb || sameWifi || sameModel) { t = m; break; }
                    }
                    if (t == null) { merged.Add(hh); continue; }
                    if (string.IsNullOrEmpty(t.UsbSerial)) t.UsbSerial = hh.UsbSerial;
                    if (string.IsNullOrEmpty(t.WifiIp)) t.WifiIp = hh.WifiIp;
                    else if (!string.IsNullOrEmpty(hh.WifiIp) && hh.WifiIp != t.WifiIp && hh.LastSeen > t.LastSeen) t.WifiIp = hh.WifiIp;
                    if (string.IsNullOrEmpty(t.Model)) t.Model = hh.Model;
                    if (hh.LastSeen > t.LastSeen) t.LastSeen = hh.LastSeen;
                    if (string.IsNullOrEmpty(t.LastType)) t.LastType = hh.LastType;
                }
                h = merged;

                List<Row> nr = new List<Row>();
                foreach (Hist hh in h)
                {
                    AdbDev usbDev = null;
                    if (!string.IsNullOrEmpty(hh.UsbSerial))
                        usbDev = devs.FirstOrDefault(x => !x.IsWifi && x.Serial == hh.UsbSerial);
                    AdbDev wifiDev = null;
                    if (!string.IsNullOrEmpty(hh.WifiIp))
                        wifiDev = devs.FirstOrDefault(x => x.IsWifi && x.Serial == hh.WifiIp + ":5555");

                    if (usbDev == null && wifiDev == null) continue;

                    Row r = new Row();
                    r.H = hh;
                    r.UsbSerial = hh.UsbSerial == null ? "" : hh.UsbSerial;
                    r.WifiSerial = string.IsNullOrEmpty(hh.WifiIp) ? "" : hh.WifiIp + ":5555";
                    r.UsbAvail = usbDev != null && usbDev.State == "device";
                    r.WifiAvail = wifiDev != null && wifiDev.State == "device";
                    r.UsbState = usbDev != null ? Core.MapState(usbDev.State) : Core.MapState("");
                    r.WifiState = wifiDev != null ? Core.MapState(wifiDev.State) : Core.MapState("");

                    bool useUsb = hh.LastType != "Wi-Fi";
                    if (useUsb && r.UsbSerial == "") useUsb = false;
                    if (!useUsb && r.WifiSerial == "") useUsb = true;
                    if (useUsb && !r.UsbAvail && r.WifiAvail) useUsb = false;
                    if (!useUsb && !r.WifiAvail && r.UsbAvail) useUsb = true;
                    r.Usb = useUsb;
                    r.Apply();
                    nr.Add(r);
                }

                nr = nr.OrderBy(r => r.H.Model).ToList();

                string sig = string.Join("|", nr.Select(r => (r.Usb ? "U" : "W") + r.Serial + "=" + r.State + (r.UsbAvail ? "1" : "0") + (r.WifiAvail ? "1" : "0")).ToArray())
                    + "|cur=" + cur;
                bool changed = force || sig != signature;

                rows = nr;
                hist = h;
                currentSerial = cur;
                signature = sig;

                if (changed)
                {
                    if (selectedSerial != "")
                    {
                        Row sr = rows.FirstOrDefault(x => x.Serial == selectedSerial || x.UsbSerial == selectedSerial || x.WifiSerial == selectedSerial);
                        selectedSerial = sr != null ? sr.Serial : "";
                    }
                    RebuildCards();
                }
                UpdateStatus();
                UpdateButtons();

                if (chkAuto.Checked) TryAutoSwitch();

                Core.SaveHist(hist);
            }
            finally
            {
                busy = false;
            }
        }

        private void RebuildCards()
        {
            while (cardsPanel.Controls.Count > 0)
            {
                Control c = cardsPanel.Controls[0];
                cardsPanel.Controls.Remove(c);
                c.Dispose();
            }
            cards.Clear();

            if (rows.Count == 0)
            {
                Label empty = new Label();
                empty.Text = "Устройства не найдены\r\n\r\nПодключи телефон кабелем или проверь Wi-Fi";
                empty.ForeColor = Theme.Muted;
                empty.Font = Theme.FBody;
                empty.TextAlign = ContentAlignment.MiddleCenter;
                empty.SetBounds(0, 120, cardsPanel.ClientSize.Width, 90);
                cardsPanel.Controls.Add(empty);
                return;
            }

            int y = 2;
            foreach (Row r in rows)
            {
                DeviceCard card = new DeviceCard();
                card.Data = r;
                card.Selected = (r.Serial != "" && r.Serial == selectedSerial);
                card.IsCurrent = (currentSerial != "" && r.Serial == currentSerial);
                card.SetBounds(2, y, cardsPanel.ClientSize.Width - 22, 76);

                DeviceCard cc = card;
                card.CardClick += delegate { SelectRow(cc); };
                card.TypeClick += delegate(DeviceCard c, bool usb) { SelectType(c, usb); };

                cardsPanel.Controls.Add(card);
                cards.Add(card);
                y += 86;
            }
        }

        private void SelectRow(DeviceCard card)
        {
            if (card.Data == null) return;
            selectedSerial = card.Data.Serial;
            foreach (DeviceCard c in cards) { c.Selected = (c == card); c.Invalidate(); }
            UpdateButtons();
        }

        private void SelectType(DeviceCard card, bool usb)
        {
            if (card.Data == null) return;
            Row r = card.Data;
            bool avail = usb ? r.UsbAvail : r.WifiAvail;
            if (!avail)
            {
                lblStatus.Text = usb
                    ? "USB недоступен: подключи кабель и разреши отладку на телефоне"
                    : "Wi-Fi недоступен: включи отладку по Wi-Fi (кабель + «Подключить»)";
                return;
            }
            if (r.Usb == usb) { SelectRow(card); return; }

            r.Usb = usb;
            r.Apply();
            r.H.LastType = usb ? "USB" : "Wi-Fi";
            Core.SaveHist(hist);

            selectedSerial = r.Serial;
            foreach (DeviceCard c in cards) { c.Selected = (c == card); c.Invalidate(); }
            UpdateButtons();
            UpdateStatus();
        }
        private void UpdateStatus()
        {
            if (string.IsNullOrEmpty(currentSerial))
            {
                lblStatus.Text = "Зеркало: не запущено";
                return;
            }
            Row r = rows.FirstOrDefault(x => x.Serial == currentSerial || x.UsbSerial == currentSerial || x.WifiSerial == currentSerial);
            string name = r != null ? r.H.Model : currentSerial;
            string type = currentSerial.IndexOf(':') >= 0 ? "Wi-Fi" : "USB";
            lblStatus.Text = "Зеркало: " + name + "  ·  " + type;
        }

        private void UpdateButtons()
        {
            Row r = SelectedRow();
            btnConnect.Enabled = r != null && r.Live;
            btnDisconnect.Enabled = !string.IsNullOrEmpty(currentSerial);
        }

        private Row SelectedRow()
        {
            if (selectedSerial == "") return null;
            return rows.FirstOrDefault(x => x.Serial == selectedSerial);
        }

        private async void ConnectSelected(bool silent)
        {
            Row r = SelectedRow();
            if (r == null) return;
            if (!r.Live)
            {
                if (!silent)
                    MessageBox.Show(this, "Этот вариант сейчас недоступен.\n\n" + (r.Usb ? "Проверь кабель и «Отладку по USB»." : "Проверь, что телефон в той же Wi-Fi сети."), "Недоступно", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await ConnectRow(r, silent);
        }

        private async Task ConnectRow(Row r, bool silent)
        {
            btnConnect.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                string serial = r.Serial;
                if (!r.Usb)
                {
                    List<AdbDev> devs = await Task.Run(() => Core.GetDevices());
                    bool ok = devs.Any(x => x.Serial == serial && x.State == "device");
                    if (!ok)
                    {
                        await Task.Run(() => Core.AdbRun("connect " + serial));
                        await Task.Delay(1200);
                        devs = await Task.Run(() => Core.GetDevices());
                        ok = devs.Any(x => x.Serial == serial && x.State == "device");
                        if (!ok)
                        {
                            AdbDev usb = devs.FirstOrDefault(x => !x.IsWifi && x.State == "device");
                            if (usb != null)
                            {
                                await Task.Run(() => Core.AdbRun("-s " + usb.Serial + " tcpip 5555"));
                                await Task.Delay(2000);
                                await Task.Run(() => Core.AdbRun("connect " + serial));
                                await Task.Delay(1200);
                                devs = await Task.Run(() => Core.GetDevices());
                                ok = devs.Any(x => x.Serial == serial && x.State == "device");
                            }
                        }
                    }
                    if (!ok)
                    {
                        if (!silent)
                            MessageBox.Show(this, "Не удалось подключиться по Wi-Fi.\n\nПодключи кабель — программа поднимет Wi-Fi отладку автоматически.", "Wi-Fi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                await Task.Run(() => Core.StopMirror());

                StringBuilder err = new StringBuilder();
                Process p = await Task.Run(() => Core.StartMirror(serial, err));
                await Task.Delay(1800);

                bool dead = false;
                try { dead = p.HasExited; } catch { dead = true; }

                if (dead)
                {
                    string e;
                    lock (err) e = err.ToString();
                    if (e.Length > 400) e = e.Substring(0, 400);
                    if (!silent)
                        MessageBox.Show(this, "Не удалось запустить зеркало.\n\n" + e, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Hist hh = r.H;
                hh.LastSeen = DateTime.Now;
                hh.LastType = r.Usb ? "USB" : "Wi-Fi";
                Core.SaveHist(hist);

                secureTimer.Start();
                StartSecureWatch();
            }
            finally
            {
                Cursor = Cursors.Default;
                RefreshAll(true);
            }
        }

        private async void DisconnectMirror()
        {
            btnDisconnect.Enabled = false;
            secureTimer.Stop();
            StopSecureWatch();
            HideOverlay();
            await Task.Run(() => Core.StopMirror());
            RefreshAll(true);
        }

        // --- заглушка вместо чёрного кадра -----------------------------------

        private static IntPtr FindMirrorWindow()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("scrcpy"))
                {
                    IntPtr h = p.MainWindowHandle;
                    if (h == IntPtr.Zero) continue;
                    if (Win32.IsIconic(h)) continue;
                    if (!Win32.IsWindowVisible(h)) continue;
                    return h;
                }
            }
            catch { }
            return IntPtr.Zero;
        }

        // Запуск постоянного слушателя защищённого экрана (один adb-shell на всё зеркало).
        private void StartSecureWatch()
        {
            StopSecureWatch();
            secureNow = false;
            if (string.IsNullOrEmpty(currentSerial)) return;

            // Заранее создаём окно заглушки (скрытым), чтобы первый показ был без задержки
            // на создание хендла и загрузку шрифтов.
            EnsureOverlay();
            secureWatch = new SecureWatcher(currentSerial, OnSecureState);
        }

        private void StopSecureWatch()
        {
            secureNow = false;
            SecureWatcher w = secureWatch;
            secureWatch = null;
            if (w != null) { try { w.Dispose(); } catch { } }
        }

        // Приходит из фонового потока слушателя — переводим в UI-поток.
        private void OnSecureState(bool sec)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed) return;
                    secureNow = sec;
                    UpdateOverlay();
                });
            }
            catch { }
        }

        // Только локальная часть: где окно зеркала и видно ли его. Без adb.
        private void UpdateOverlay()
        {
            IntPtr hw = FindMirrorWindow();

            // Зеркало закрыли крестиком (процесса scrcpy больше нет) — слушатель
            // и его adb-shell больше не нужны, гасим, чтобы не крутить dumpsys зря.
            if (secureWatch != null && hw == IntPtr.Zero && !Core.HasMirror())
            {
                StopSecureWatch();
                HideOverlay();
                return;
            }

            if (string.IsNullOrEmpty(currentSerial) || !secureNow) { HideOverlay(); return; }
            if (hw == IntPtr.Zero) { HideOverlay(); return; }

            Win32.RECT rc;
            if (!Win32.GetWindowRect(hw, out rc)) { HideOverlay(); return; }
            if (rc.Right - rc.Left < 40 || rc.Bottom - rc.Top < 40) { HideOverlay(); return; }

            // Заглушка садится ровно в клиентскую область окна зеркала:
            // заголовок с кнопками свернуть/развернуть/закрыть и рамки остаются открытыми.
            Win32.RECT cl;
            if (Win32.GetClientRect(hw, out cl))
            {
                Win32.POINT tl = new Win32.POINT();
                tl.X = 0; tl.Y = 0;
                if (Win32.ClientToScreen(hw, ref tl) && cl.Right > cl.Left && cl.Bottom > cl.Top)
                {
                    rc.Left = tl.X;
                    rc.Top = tl.Y;
                    rc.Right = tl.X + (cl.Right - cl.Left);
                    rc.Bottom = tl.Y + (cl.Bottom - cl.Top);
                }
            }

            // Если окно зеркала перекрыто другим окном — заглушку не рисуем.
            Win32.POINT pt = new Win32.POINT();
            pt.X = rc.Left + (rc.Right - rc.Left) / 2;
            pt.Y = rc.Top + (rc.Bottom - rc.Top) / 2;
            IntPtr under = Win32.GetAncestor(Win32.WindowFromPoint(pt), Win32.GA_ROOT);
            bool onTop = under == hw || (overlay != null && overlay.IsHandleCreated && under == overlay.Handle);

            if (onTop)
                ShowOverlay(new Rectangle(rc.Left, rc.Top, rc.Right - rc.Left, rc.Bottom - rc.Top));
            else
                HideOverlay();
        }

        private void EnsureOverlay()
        {
            try
            {
                if (overlay == null || overlay.IsDisposed) overlay = new SecureOverlay();
                if (!overlay.IsHandleCreated) { IntPtr h = overlay.Handle; }
            }
            catch { }
        }

        private void ShowOverlay(Rectangle rc)
        {
            try
            {
                EnsureOverlay();
                if (!overlay.Visible)
                {
                    // Сначала ставим позицию, потом показываем — без промежуточного кадра не там.
                    overlay.Bounds = rc;
                    overlay.Show();
                }
                else if (overlay.Bounds != rc)
                {
                    overlay.Bounds = rc;
                }
            }
            catch { }
        }

        private void HideOverlay()
        {
            try
            {
                if (overlay != null && overlay.Visible) overlay.Hide();
            }
            catch { }
        }

        private void TryAutoSwitch()
        {
            if (string.IsNullOrEmpty(currentSerial)) return;
            if (DateTime.Now - lastAuto < TimeSpan.FromSeconds(10)) return;

            Row cur = rows.FirstOrDefault(x => x.UsbSerial == currentSerial || x.WifiSerial == currentSerial);
            if (cur == null) return;

            bool alive = (cur.UsbSerial == currentSerial && cur.UsbAvail) || (cur.WifiSerial == currentSerial && cur.WifiAvail);
            if (alive) return;

            bool altUsb = cur.UsbSerial != currentSerial;
            if (altUsb ? !cur.UsbAvail : !cur.WifiAvail) return;
            if (altUsb ? cur.UsbSerial == "" : cur.WifiSerial == "") return;

            lastAuto = DateTime.Now;
            cur.Usb = altUsb;
            cur.Apply();
            cur.H.LastType = altUsb ? "USB" : "Wi-Fi";
            ConnectRow(cur, true);
        }
        private void ShowGuide()
        {
            GuideForm f = new GuideForm();
            f.ShowDialog(this);
        }

        private void ShowHistory()
        {
            HistoryForm f = new HistoryForm(hist, Core.HistFile);
            f.ShowDialog(this);
            RefreshAll(true);
        }
    }

    // Постоянный слушатель «защищённого экрана» (FLAG_SECURE).
    // Раньше каждые 900 мс запускался новый adb.exe: ожидание таймера + старт процесса
    // + dumpsys давали задержку до секунды. Теперь один adb-shell живёт всё время
    // зеркала и сам крутит dumpsys на телефоне; в ПК уходят только короткие строки.
    // Реакция — один цикл dumpsys (~70 мс) + пауза 50 мс, то есть порядка 0.1 с.
    internal sealed class SecureWatcher : IDisposable
    {
        private const string LoopScript =
            "while true; do echo @@T; dumpsys window windows | grep -E '^  Window #|SECURE|isVisible='; sleep 0.05; done";

        private readonly string serial;
        private readonly Action<bool> onState;
        private Process proc;
        private volatile bool stopped;
        private System.Threading.Timer restartTimer;
        private bool last;
        private bool hasLast;

        // Состояние разбора текущего блока (живёт только в потоке stdout).
        private bool curSec, curVis, anySec;

        public SecureWatcher(string serial, Action<bool> onState)
        {
            this.serial = serial;
            this.onState = onState;
            Start();
        }

        private void Start()
        {
            if (stopped) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Core.Adb);
                psi.WorkingDirectory = Core.Dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardInput = true;
                psi.Arguments = "-s " + serial + " shell \"" + LoopScript + "\"";

                Process p = new Process();
                p.StartInfo = psi;
                p.EnableRaisingEvents = true;
                p.OutputDataReceived += OnLine;
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { };
                p.Exited += delegate { OnExited(p); };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                proc = p;
            }
            catch
            {
                ScheduleRestart();
            }
        }

        private void OnLine(object sender, DataReceivedEventArgs e)
        {
            if (e.Data == null) return;
            string line = e.Data.Trim();

            if (line == "@@T")
            {
                bool state = anySec || (curSec && curVis);
                curSec = false; curVis = false; anySec = false;
                if (!hasLast || state != last)
                {
                    last = state;
                    hasLast = true;
                    try { onState(state); } catch { }
                }
                return;
            }

            if (line.StartsWith("Window #"))
            {
                if (curSec && curVis) anySec = true;
                curSec = false; curVis = false;
                return;
            }
            if (line.Contains("SECURE")) curSec = true;
            if (line.Contains("isVisible=true")) curVis = true;
        }

        private void OnExited(Process p)
        {
            if (stopped) return;
            try { if (p != null) p.Dispose(); } catch { }
            if (proc == p) proc = null;
            if (hasLast && last) { last = false; try { onState(false); } catch { } }
            ScheduleRestart();
        }

        private void ScheduleRestart()
        {
            if (stopped) return;
            try
            {
                if (restartTimer == null)
                    restartTimer = new System.Threading.Timer(delegate { Start(); }, null, 800, System.Threading.Timeout.Infinite);
                else
                    restartTimer.Change(800, System.Threading.Timeout.Infinite);
            }
            catch { }
        }

        public void Dispose()
        {
            stopped = true;
            try { if (restartTimer != null) restartTimer.Dispose(); } catch { }
            restartTimer = null;
            Process p = proc;
            proc = null;
            if (p != null)
            {
                try { if (!p.HasExited) p.Kill(); } catch { }
                try { p.Dispose(); } catch { }
            }
        }
    }

    // Заглушка вместо чёрного кадра.
    // Android помечает окна с паролем флагом FLAG_SECURE, и любой захват экрана
    // получает чёрный прямоугольник. Вместо него показываем спокойный серый
    // экран с подсказкой. Окно прозрачно для мыши (WS_EX_TRANSPARENT), поэтому
    // клики и набор с клавиатуры уходят в зеркало как обычно.
    // Две раскладки: вертикальная (портрет) и горизонтальная (ландшафт).
    internal sealed class SecureOverlay : Form
    {
        private static readonly Color GrayBg = Color.FromArgb(58, 61, 67);
        private static readonly Color GrayLine = Color.FromArgb(76, 80, 88);
        private static readonly Color GrayText = Color.FromArgb(219, 222, 227);
        private static readonly Color GrayDim = Color.FromArgb(152, 158, 167);

        private const string LockGlyph = "\uE72E";

        private readonly Font fIconN, fTitleN, fSubN;
        private readonly Font fIconW, fTitleW, fSubW;
        private readonly Font fIconS, fTitleS, fSubS;

        public SecureOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = GrayBg;
            Opacity = 0.97;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            fIconN = new Font("Segoe MDL2 Assets", 26f, FontStyle.Regular);
            fTitleN = new Font("Segoe UI Semibold", 11f, FontStyle.Bold);
            fSubN = new Font("Segoe UI", 8.5f, FontStyle.Regular);

            fIconW = new Font("Segoe MDL2 Assets", 30f, FontStyle.Regular);
            fTitleW = new Font("Segoe UI Semibold", 13f, FontStyle.Bold);
            fSubW = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            fIconS = new Font("Segoe MDL2 Assets", 16f, FontStyle.Regular);
            fTitleS = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
            fSubS = new Font("Segoe UI", 7f, FontStyle.Regular);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle r = ClientRectangle;
            using (SolidBrush bg = new SolidBrush(GrayBg)) g.FillRectangle(bg, r);
            using (Pen pen = new Pen(GrayLine)) g.DrawRectangle(pen, 0, 0, r.Width - 1, r.Height - 1);

            bool tiny = r.Width < 300 || r.Height < 260;
            bool wide = r.Width > r.Height;

            Font fi = tiny ? fIconS : (wide ? fIconW : fIconN);
            Font ft = tiny ? fTitleS : (wide ? fTitleW : fTitleN);
            Font fs = tiny ? fSubS : (wide ? fSubW : fSubN);

            string title = "Защищённый экран";
            string sub = tiny ? "ввод скрыт" : "ввод скрыт · пароль можно напечатать с ПК";

            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;

                SizeF si = g.MeasureString(LockGlyph, fi);
                SizeF st = g.MeasureString(title, ft);
                SizeF ss = g.MeasureString(sub, fs);

                if (wide)
                {
                    // горизонтальная раскладка: замок слева, текст справа
                    float tw = Math.Max(st.Width, ss.Width);
                    float blockW = si.Width + 22 + tw;
                    float left = r.Left + (r.Width - blockW) / 2f;
                    float cy = r.Top + r.Height / 2f;

                    using (SolidBrush bi = new SolidBrush(GrayDim))
                        g.DrawString(LockGlyph, fi, bi, new RectangleF(left, cy - si.Height / 2f, si.Width, si.Height), sf);

                    float tx = left + si.Width + 22;
                    using (SolidBrush bt = new SolidBrush(GrayText))
                        g.DrawString(title, ft, bt, new RectangleF(tx, cy - (st.Height + ss.Height + 4) / 2f, tw, st.Height), sf);
                    using (SolidBrush bs = new SolidBrush(GrayDim))
                        g.DrawString(sub, fs, bs, new RectangleF(tx, cy + (st.Height + 4) / 2f, tw, ss.Height), sf);
                }
                else
                {
                    // вертикальная раскладка: всё по центру столбиком
                    float total = si.Height + 14 + st.Height + 6 + ss.Height;
                    float top = r.Top + (r.Height - total) / 2f;
                    float cx = r.Left + r.Width / 2f;
                    float w = Math.Min(r.Width - 16, Math.Max(st.Width, ss.Width) + 8);

                    using (SolidBrush bi = new SolidBrush(GrayDim))
                        g.DrawString(LockGlyph, fi, bi, new RectangleF(cx - w / 2f, top, w, si.Height), sf);
                    using (SolidBrush bt = new SolidBrush(GrayText))
                        g.DrawString(title, ft, bt, new RectangleF(cx - w / 2f, top + si.Height + 14, w, st.Height), sf);
                    using (SolidBrush bs = new SolidBrush(GrayDim))
                        g.DrawString(sub, fs, bs, new RectangleF(cx - w / 2f, top + si.Height + 14 + st.Height + 6, w, ss.Height), sf);
                }
            }
        }
    }

    internal sealed class GuideForm : Form
    {
        public GuideForm()
        {
            Text = "Гайд";
            ClientSize = new Size(640, 600);
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.FBody;

            Panel bar = new Panel();
            bar.SetBounds(0, 0, 640, 56);
            bar.BackColor = Theme.Bg;
            bar.Paint += delegate(object s, PaintEventArgs e)
            {
                TextRenderer.DrawText(e.Graphics, "Гайд", Theme.FHead, new Rectangle(20, 0, 400, 56), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                using (Pen pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, 0, 55, 640, 55);
            };
            bar.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { Win32.ReleaseCapture(); Win32.SendMessage(Handle, Win32.WM_NCLBUTTONDOWN, Win32.HTCAPTION, 0); }
            };
            Controls.Add(bar);

            IconButton close = new IconButton();
            close.IconKind = IconButton.Kind.Close;
            close.SetBounds(596, 14, 32, 28);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            RichTextBox tb = new RichTextBox();
            tb.ReadOnly = true;
            tb.BorderStyle = BorderStyle.None;
            tb.BackColor = Theme.Bg;
            tb.ForeColor = Theme.Text;
            tb.Font = Theme.FBody;
            tb.ScrollBars = RichTextBoxScrollBars.Vertical;
            tb.SetBounds(20, 70, 600, 452);
            tb.Rtf = BuildGuideRtf();
            tb.SelectionStart = 0;
            tb.SelectionLength = 0;
            Controls.Add(tb);

            FlatButton bCloseText = new FlatButton();
            bCloseText.Accent = true;
            bCloseText.Text = "Закрыть";
            bCloseText.SetBounds(488, 536, 120, 40);
            bCloseText.Click += delegate { Close(); };
            Controls.Add(bCloseText);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                using (GraphicsPath p = Theme.Round(new Rectangle(0, 0, Width, Height), 16))
                    Region = new Region(p);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
            base.OnKeyDown(e);
        }

        private static string Esc(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s)
            {
                if (c == '\\' || c == '{' || c == '}') b.Append('\\').Append(c);
                else if (c > 127) b.Append("\\u").Append((int)c).Append('?');
                else b.Append(c);
            }
            return b.ToString();
        }

        private static void Section(StringBuilder r, string t)
        {
            r.Append("\\pard\\sa60\\sb200\\b\\fs22\\cf2 ").Append(Esc(t)).Append("\\b0\\fs19\\cf1\\par ");
        }

        private static void Bullet(StringBuilder r, string t)
        {
            r.Append("\\pard\\fi-240\\li340\\sa40 ").Append(Esc("•  " + t)).Append("\\par ");
        }

        private static string BuildGuideRtf()
        {
            StringBuilder r = new StringBuilder();
            r.Append("{\\rtf1\\ansi\\deff0{\\fonttbl{\\f0 Segoe UI;}}");
            r.Append("{\\colortbl ;\\red232\\green234\\blue237;\\red76\\green141\\blue255;\\red138\\green145\\blue156;\\red61\\green220\\blue132;\\red255\\green181\\blue71;}");
            r.Append("\\viewkind4\\uc1\\f0\\fs19\\cf1 ");

            r.Append("\\pard\\qc\\b\\fs30\\cf2 ").Append(Esc("Телефон как экран")).Append("\\b0\\fs19\\cf1\\par ");
            r.Append("\\pard\\qc\\sa80\\fs17\\cf3 ").Append(Esc("зеркало телефона на ПК  ·  USB и Wi-Fi")).Append("\\par ");
            r.Append("\\pard\\qc\\sa180\\fs16\\cf3 ").Append(Esc("Esc или кнопка «Закрыть» внизу — выход")).Append("\\par ");

            Section(r, "1. USB — основной вариант");
            Bullet(r, "Подключи телефон кабелем к ПК.");
            Bullet(r, "На телефоне: Настройки → Для разработчиков → Отладка по USB.");
            Bullet(r, "При первом подключении телефон спросит «Разрешить отладку по USB» — нажми «Разрешить».");
            Bullet(r, "В списке появится карточка телефона; выбери её и нажми «Подключить».");

            Section(r, "2. Выбор способа подключения");
            Bullet(r, "Один телефон — одна карточка, даже если виден и по USB, и по Wi-Fi.");
            Bullet(r, "Под названием два чипа: нажми «USB» или «Wi-Fi» — выбранный станет синим.");
            Bullet(r, "Зелёный чип — канал сейчас живой, серый — недоступен.");
            Bullet(r, "Выбор запоминается и восстанавливается при следующем запуске.");

            Section(r, "3. Wi-Fi — резервный вариант");
            Bullet(r, "Телефон и ПК должны быть в одной сети Wi-Fi.");
            Bullet(r, "Wi-Fi отладка включается сама при первом USB-подключении (adb tcpip 5555).");
            Bullet(r, "После перезагрузки телефона Wi-Fi отладка сбрасывается: подключи кабель, выбери Wi-Fi и нажми «Подключить».");
            r.Append("\\pard\\li340\\sa40\\cf4 ").Append(Esc("Совет: ")).Append("\\cf3 ").Append(Esc("доступный канал подсвечен зелёным на карточке.")).Append("\\par ");

            Section(r, "4. Статусы");
            Bullet(r, "Доступно — канал живой, можно подключаться.");
            Bullet(r, "Недоступно — канал не найден (кабель выдернут / Wi-Fi выключен).");
            Bullet(r, "Нет прав — на телефоне не подтверждено окно отладки.");
            Bullet(r, "Офлайн — устройство есть, но связь потеряна.");
            Bullet(r, "В эфире — это зеркало сейчас запущено.");

            Section(r, "5. Кнопки");
            Bullet(r, "Подключить — запускает зеркало без окна cmd.");
            Bullet(r, "Отключить — закрывает зеркало.");
            Bullet(r, "Обновить — перечитать список устройств.");
            Bullet(r, "Авто-переключение — при обрыве канала программа сама перейдёт на другой живой канал.");
            Bullet(r, "История (иконка часов) — устройства, с которыми ты работал.");
            Bullet(r, "Крестик — прячет окно в трей; кнопки «Выход» в окне нет, выход — только из меню иконки в трее.");
            Bullet(r, "Меню иконки в трее: открыть, подключить, «Запускать при входе», выход.");
            Bullet(r, "Автозапуск включён по умолчанию: при входе программа стартует сразу в трее (--tray).");

            Section(r, "6. Spacedesk — это другая вещь");
            Bullet(r, "Spacedesk показывает экран ПК на телефоне (телефон = монитор).");
            Bullet(r, "Это приложение показывает экран телефона на ПК (ПК = монитор).");
            Bullet(r, "Каналы независимые: можно одновременно spacedesk по Wi-Fi и зеркало по USB.");
            Bullet(r, "Spacedesk у нас всегда по Wi-Fi: кабель он не занимает, adb-сервер не трогаем.");
            Bullet(r, "Выход из программы adb больше не гасит — он никому не мешает.");

            r.Append("}");
            return r.ToString();
        }
        private static string GuideText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ТЕЛЕФОН КАК ЭКРАН — КАК ЭТО РАБОТАЕТ");
            sb.AppendLine();
            sb.AppendLine("1. USB (основной вариант)");
            sb.AppendLine("   • Подключи телефон кабелем к ПК.");
            sb.AppendLine("   • На телефоне: Настройки → Для разработчиков → Отладка по USB.");
            sb.AppendLine("   • При первом подключении телефон спросит «Разрешить отладку по USB» — нажми «Разрешить».");
            sb.AppendLine("   • В списке появится карточка «... / USB» со статусом «Доступно».");
            sb.AppendLine("   • Выбери её и нажми «Подключить» (или двойной клик).");
            sb.AppendLine();
            sb.AppendLine("2. Wi-Fi (резервный вариант)");
            sb.AppendLine("   • Телефон и ПК должны быть в одной сети Wi-Fi.");
            sb.AppendLine("   • Wi-Fi отладка включается автоматически при первом USB-подключении");
            sb.AppendLine("     (программа делает adb tcpip 5555).");
            sb.AppendLine("   • Если телефон перезагружался — Wi-Fi отладка сбрасывается:");
            sb.AppendLine("     подключи кабель, выбери карточку «Wi-Fi» и нажми «Подключить» —");
            sb.AppendLine("     программа сама поднимет её через кабель.");
            sb.AppendLine();
            sb.AppendLine("3. Статусы");
            sb.AppendLine("   • Доступно — канал живой, можно подключаться.");
            sb.AppendLine("   • Недоступно — канал не найден (кабель выдернут / Wi-Fi выключен).");
            sb.AppendLine("   • Нет прав — на телефоне не подтверждено окно отладки.");
            sb.AppendLine("   • Офлайн — устройство есть, но связь потеряна.");
            sb.AppendLine("   • В эфире — это зеркало сейчас запущено.");
            sb.AppendLine();
            sb.AppendLine("4. Кнопки");
            sb.AppendLine("   • Подключить — запускает зеркало без окна cmd.");
            sb.AppendLine("   • Отключить — закрывает зеркало.");
            sb.AppendLine("   • Обновить — перечитать список устройств.");
            sb.AppendLine("   • Авто-переключение — если канал оборвался, программа сама");
            sb.AppendLine("     перейдёт на другой живой канал того же телефона.");
            sb.AppendLine("   • История (иконка часов) — устройства, с которыми ты работал.");
            sb.AppendLine("   • Крестик — прячет окно в трей; кнопки «Выход» в окне нет,");
            sb.AppendLine("     выход — только из меню иконки в трее.");
            sb.AppendLine("   • Трей: открыть, подключить, «Запускать при входе», выход.");
            sb.AppendLine();
            sb.AppendLine("5. Spacedesk — это ДРУГАЯ вещь");
            sb.AppendLine("   • Spacedesk показывает экран ПК на телефоне (телефон = монитор).");
            sb.AppendLine("   • Это приложение показывает экран ТЕЛЕФОНА на ПК (ПК = монитор).");
            sb.AppendLine("   • Каналы независимые: можно одновременно spacedesk по Wi-Fi");
            sb.AppendLine("     и зеркало по USB.");
            sb.AppendLine("   • Spacedesk у нас всегда по Wi-Fi: кабель он не занимает, adb не трогаем.");
            sb.AppendLine("   • Выход из программы adb-сервер больше не гасит.");
            return sb.ToString();
        }
    }

    internal sealed class HistoryForm : Form
    {
        public HistoryForm(List<Hist> hist, string file)
        {
            Text = "История устройств";
            ClientSize = new Size(600, 460);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.FBody;

            Panel bar = new Panel();
            bar.SetBounds(0, 0, 600, 56);
            bar.BackColor = Theme.Bg;
            bar.Paint += delegate(object s, PaintEventArgs e)
            {
                TextRenderer.DrawText(e.Graphics, "История устройств", Theme.FHead, new Rectangle(20, 0, 400, 56), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                using (Pen pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, 0, 55, 600, 55);
            };
            bar.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { Win32.ReleaseCapture(); Win32.SendMessage(Handle, Win32.WM_NCLBUTTONDOWN, Win32.HTCAPTION, 0); }
            };
            Controls.Add(bar);

            IconButton close = new IconButton();
            close.IconKind = IconButton.Kind.Close;
            close.SetBounds(556, 14, 32, 28);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            Panel listPanel = new Panel();
            listPanel.SetBounds(12, 68, 576, 320);
            listPanel.BackColor = Theme.Bg;
            listPanel.AutoScroll = true;
            Controls.Add(listPanel);

            List<Hist> sorted = hist.OrderByDescending(x => x.LastSeen).ToList();
            if (sorted.Count == 0)
            {
                Label empty = new Label();
                empty.Text = "Пока пусто";
                empty.ForeColor = Theme.Muted;
                empty.TextAlign = ContentAlignment.MiddleCenter;
                empty.SetBounds(0, 100, listPanel.ClientSize.Width, 60);
                listPanel.Controls.Add(empty);
            }
            else
            {
                int y = 2;
                foreach (Hist h in sorted)
                {
                    HistoryRow row = new HistoryRow();
                    row.Data = h;
                    row.SetBounds(2, y, listPanel.ClientSize.Width - 22, 58);
                    listPanel.Controls.Add(row);
                    y += 66;
                }
            }

            FlatButton bClear = new FlatButton();
            bClear.Text = "Очистить историю";
            bClear.SetBounds(12, 404, 170, 40);
            bClear.Click += delegate
            {
                if (MessageBox.Show(this, "Удалить историю устройств?", "История", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try { File.WriteAllText(file, ""); } catch { }
                    listPanel.Controls.Clear();
                }
            };
            Controls.Add(bClear);

            FlatButton bClose = new FlatButton();
            bClose.Accent = true;
            bClose.Text = "Закрыть";
            bClose.SetBounds(480, 404, 108, 40);
            bClose.Click += delegate { Close(); };
            Controls.Add(bClose);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                using (GraphicsPath p = Theme.Round(new Rectangle(0, 0, Width, Height), 16))
                    Region = new Region(p);
            }
        }
    }

    internal static class Program
    {
[STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool startHidden = false;
            if (args != null)
                foreach (string a in args)
                    if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase)) startHidden = true;

            Core.EnsureStartupDefault();

            bool created;
            using (Mutex mutex = new Mutex(true, "PhoneLink_SingleInstance_7A3F", out created))
            {
                if (!created)
                {
                    ShowExisting();
                    return;
                }

                MainForm form = new MainForm(startHidden);
                using (System.Threading.EventWaitHandle show = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "PhoneLink_Show_7A3F"))
                {
                    System.Threading.Thread th = new System.Threading.Thread(delegate()
                    {
                        while (true)
                        {
                            show.WaitOne();
                            try { form.BeginInvoke(new Action(form.RestoreWindow)); } catch { }
                        }
                    });
                    th.IsBackground = true;
                    th.Start();

                    Application.Run(form);
                }
                GC.KeepAlive(mutex);
            }
        }

        // Второй запуск (ярлык/автозапуск) не плодит копию, а просит уже
        // работающий экземпляр показать окно — даже если он спрятан в трее.
        private static void ShowExisting()
        {
            try
            {
                using (System.Threading.EventWaitHandle show = System.Threading.EventWaitHandle.OpenExisting("PhoneLink_Show_7A3F"))
                {
                    show.Set();
                    return;
                }
            }
            catch { }
            FocusExisting();
        }

        private static void FocusExisting()
        {
            try
            {
                int self = Process.GetCurrentProcess().Id;
                foreach (Process p in Process.GetProcessesByName("PhoneLink"))
                {
                    try
                    {
                        if (p.Id == self) continue;
                        IntPtr h = p.MainWindowHandle;
                        if (h == IntPtr.Zero) continue;
                        Win32.ShowWindow(h, 9);
                        Win32.SetForegroundWindow(h);
                        return;
                    }
                    catch { }
                }
            }
            catch { }
        }
    }
}
