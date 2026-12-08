// TerminalHotkey - press a global hotkey anywhere to open a terminal window.
//
// Build:   build.bat   (uses csc.exe from .NET Framework 4.x, no SDK needed)
// Run:     TerminalHotkey.exe [--hotkey CTRL+ALT+[] [--target powershell.exe] [--test]
//
// The process has no window: it creates a hidden message-only window, registers
// a system-wide hotkey with RegisterHotKey and waits for WM_HOTKEY.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace TerminalHotkey
{
    internal static class HotkeyParser
    {
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        static readonly Dictionary<string, uint> ModifierNames =
            new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
            {
                { "ctrl", MOD_CONTROL }, { "control", MOD_CONTROL },
                { "alt", MOD_ALT },
                { "shift", MOD_SHIFT },
                { "win", MOD_WIN }, { "super", MOD_WIN }, { "meta", MOD_WIN }
            };

        static readonly Dictionary<string, uint> KeyNames =
            new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
            {
                { "space", 0x20 }, { "tab", 0x09 }, { "enter", 0x0D }, { "return", 0x0D },
                { "esc", 0x1B }, { "escape", 0x1B }, { "backspace", 0x08 },
                { "pause", 0x13 }, { "printscreen", 0x2C }, { "insert", 0x2D }, { "delete", 0x2E },
                { "home", 0x24 }, { "end", 0x23 }, { "pageup", 0x21 }, { "pagedown", 0x22 },
                { "left", 0x25 }, { "up", 0x26 }, { "right", 0x27 }, { "down", 0x28 }
            };

        static readonly Dictionary<char, uint> PunctuationKeys =
            new Dictionary<char, uint>
            {
                { ';', 0xBA }, { '=', 0xBB }, { ',', 0xBC }, { '-', 0xBD }, { '.', 0xBE },
                { '/', 0xBF }, { '`', 0xC0 }, { '[', 0xDB }, { '\\', 0xDC }, { ']', 0xDD },
                { '\'', 0xDE }, { '+', 0x6B }, { '*', 0x6A }
            };

        static bool TryParseFunctionKey(string key, out uint code)
        {
            code = 0;
            if (key.Length < 2) return false;
            if (key[0] != 'f' && key[0] != 'F') return false;

            int n;
            if (!int.TryParse(key.Substring(1), NumberStyles.Integer,
                              CultureInfo.InvariantCulture, out n))
                return false;
            if (n < 1 || n > 24) return false;

            code = (uint)(0x6F + n);    // VK_F1 = 0x70
            return true;
        }

        public static bool TryParse(string text, out uint modifiers, out uint vk, out string error)
        {
            modifiers = 0;
            vk = 0;
            error = null;

            if (string.IsNullOrWhiteSpace(text))
            {
                error = "hotkey is empty";
                return false;
            }

            string[] parts = text.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                error = "hotkey is empty";
                return false;
            }

            for (int i = 0; i < parts.Length - 1; i++)
            {
                uint mod;
                if (!ModifierNames.TryGetValue(parts[i].Trim(), out mod))
                {
                    error = "unknown modifier: " + parts[i];
                    return false;
                }
                modifiers |= mod;
            }

            string key = parts[parts.Length - 1].Trim();
            uint code;

            if (key.Length == 1)
            {
                char c = key[0];
                if (c >= 'a' && c <= 'z') code = (uint)(c - 'a' + 'A');
                else if (c >= 'A' && c <= 'Z') code = c;
                else if (c >= '0' && c <= '9') code = c;
                else if (PunctuationKeys.TryGetValue(c, out code)) { }
                else
                {
                    error = "unsupported key: " + key;
                    return false;
                }
            }
            else if (TryParseFunctionKey(key, out code))
            {
                // code is already set (F1..F24)
            }
            else if (!KeyNames.TryGetValue(key, out code))
            {
                error = "unknown key: " + key;
                return false;
            }

            if (modifiers == 0)
            {
                error = "at least one modifier is required (ctrl/alt/shift/win)";
                return false;
            }

            if (code == 0)
            {
                error = "unknown key: " + key;
                return false;
            }

            modifiers |= MOD_NOREPEAT;
            vk = code;
            return true;
        }
    }

    internal sealed class HotkeyWindow : Form
    {
        const int WM_HOTKEY = 0x0312;
        const int HotkeyId = 1;

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        readonly string target;
        readonly uint modifiers;
        readonly uint vk;
        readonly string hotkeyText;

        public bool Registered { get; private set; }
        public int LastError { get; private set; }

        public HotkeyWindow(string target, uint modifiers, uint vk, string hotkeyText)
        {
            this.target = target;
            this.modifiers = modifiers;
            this.vk = vk;
            this.hotkeyText = hotkeyText;

            // The form never becomes visible, so force the handle here:
            // otherwise OnHandleCreated would not fire and nothing is registered.
            IntPtr unused = Handle;
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Registered = RegisterHotKey(Handle, HotkeyId, modifiers, vk);
            LastError = Registered ? 0 : Marshal.GetLastWin32Error();

            if (Registered)
                Log.Info("hotkey registered: " + hotkeyText + " -> " + target);
            else
                Log.Info("FAILED to register " + hotkeyText + " (win32 error " + LastError +
                         "); the combination is probably taken by another application");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (Registered)
                UnregisterHotKey(Handle, HotkeyId);
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                try
                {
                    var psi = new ProcessStartInfo(target);
                    psi.UseShellExecute = true;
                    psi.WorkingDirectory =
                        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    Process.Start(psi);
                    Log.Info("launched: " + target);
                }
                catch (Exception ex)
                {
                    Log.Info("launch failed: " + ex.Message);
                }
            }
            base.WndProc(ref m);
        }
    }

    internal static class Log
    {
        static readonly object Gate = new object();
        static readonly string Path = System.IO.Path.Combine(LogDirectory, "hotkey.log");

        public static string LogDirectory
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static void Info(string message)
        {
            try
            {
                lock (Gate)
                {
                    File.AppendAllText(Path,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message +
                        Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // logging must never break the app
            }
        }
    }

    internal static class Program
    {
        const string DefaultHotkey = "CTRL+ALT+[";
        const string DefaultTarget = "powershell.exe";

        [STAThread]
        static int Main(string[] args)
        {
            string hotkeyText = DefaultHotkey;
            string target = DefaultTarget;
            bool testOnly = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--hotkey":
                        if (++i >= args.Length) return Usage("missing value for --hotkey");
                        hotkeyText = args[i];
                        break;
                    case "--target":
                        if (++i >= args.Length) return Usage("missing value for --target");
                        target = args[i];
                        break;
                    case "--test":
                        testOnly = true;
                        break;
                    case "--help":
                    case "-h":
                    case "/?":
                        return Usage(null);
                    default:
                        return Usage("unknown argument: " + args[i]);
                }
            }

            uint modifiers, vk;
            string error;
            if (!HotkeyParser.TryParse(hotkeyText, out modifiers, out vk, out error))
                return Usage(error);

            Application.EnableVisualStyles();

            // --test: only check that the combination can be registered
            if (testOnly)
            {
                var probe = new HotkeyWindow(target, modifiers, vk, hotkeyText);
                Log.Info("test mode: " + (probe.Registered ? "hotkey is available" : "hotkey is taken"));
                return probe.Registered ? 0 : 3;
            }

            bool created;
            using (var mutex = new Mutex(true, "Local\\TerminalHotkey", out created))
            {
                if (!created)
                {
                    Log.Info("another instance is already running, exiting");
                    return 2;
                }

                var window = new HotkeyWindow(target, modifiers, vk, hotkeyText);
                if (!window.Registered)
                    return 3;

                Application.Run(window);
                return 0;
            }
        }

        static int Usage(string error)
        {
            if (error != null)
                Console.Error.WriteLine("error: " + error);

            Console.Error.WriteLine(
                "TerminalHotkey - open a terminal window with a global hotkey\n" +
                "\n" +
                "Usage: TerminalHotkey.exe [options]\n" +
                "\n" +
                "  --hotkey <chord>   default CTRL+ALT+[\n" +
                "                     modifiers: ctrl, alt, shift, win\n" +
                "                     keys: a-z, 0-9, f1-f24, [ ] ; ' , . / \\ - = `\n" +
                "  --target <command> default powershell.exe (wt.exe, cmd.exe, ...)\n" +
                "  --test             check that the hotkey can be registered and exit\n" +
                "  --help             show this text\n" +
                "\n" +
                "Exit codes: 0 ok, 2 already running, 3 hotkey is taken.\n" +
                "Log: hotkey.log next to the executable.");

            return error == null ? 0 : 1;
        }
    }
}
