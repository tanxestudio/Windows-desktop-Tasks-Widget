using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Forms;
using DesktopTasks.Helpers;
using DesktopTasks.Windows;
using Microsoft.Win32;
using Application = System.Windows.Application;

namespace DesktopTasks
{
    public partial class App : Application
    {
        private NotifyIcon? _notifyIcon;
        private DesktopOverlay? _desktopOverlay;

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // Create desktop overlay window
            _desktopOverlay = new DesktopOverlay();
            _desktopOverlay.LockStateChanged += (s, e) => UpdateTrayIcon();
            _desktopOverlay.Show();

            // Create system tray icon
            SetupSystemTray();
        }

        private void SetupSystemTray()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = IconHelper.CreateDefaultIcon(),
                Visible = true,
                Text = "桌面待办 - 锁定或解锁"
            };

            // Create context menu
            var contextMenu = new ContextMenuStrip();

            var lockMenuItem = new ToolStripMenuItem("锁定 / 解锁");
            lockMenuItem.Click += (s, e) => ToggleLock();
            contextMenu.Items.Add(lockMenuItem);

            var alwaysOnTopMenuItem = new ToolStripMenuItem("始终置顶");
            alwaysOnTopMenuItem.CheckOnClick = true;
            alwaysOnTopMenuItem.Click += (s, e) =>
            {
                _desktopOverlay?.ToggleAlwaysOnTop();
                UpdateTrayIcon();
            };
            contextMenu.Items.Add(alwaysOnTopMenuItem);

            var minimalModeMenuItem = new ToolStripMenuItem("简洁模式");
            minimalModeMenuItem.CheckOnClick = true;
            minimalModeMenuItem.Click += (s, e) =>
            {
                _desktopOverlay?.ToggleMinimalMode();
                UpdateTrayIcon();
            };
            contextMenu.Items.Add(minimalModeMenuItem);

            var opacityMenuItem = new ToolStripMenuItem("整体不透明度");
            foreach (int percent in new[] { 100, 90, 80, 70, 60, 50 })
            {
                var option = new ToolStripMenuItem($"{percent}%") { Tag = percent };
                option.Click += (s, e) => _desktopOverlay?.SetOpacityPercent(percent);
                opacityMenuItem.DropDownItems.Add(option);
            }
            contextMenu.Items.Add(opacityMenuItem);

            var startWithWindowsMenuItem = new ToolStripMenuItem("开机启动");
            startWithWindowsMenuItem.CheckOnClick = true;
            startWithWindowsMenuItem.Click += (s, e) =>
            {
                ToggleStartWithWindows();
            };
            contextMenu.Items.Add(startWithWindowsMenuItem);

            contextMenu.Items.Add(new ToolStripSeparator());

            var exitMenuItem = new ToolStripMenuItem("退出");
            exitMenuItem.Click += (s, e) => Shutdown();
            contextMenu.Items.Add(exitMenuItem);

            _notifyIcon.ContextMenuStrip = contextMenu;

            // Update menu checkmarks and labels before opening
            contextMenu.Opening += (s, e) =>
            {
                // Update lock menu item text
                bool isLocked = _desktopOverlay?.IsLocked ?? true;
                lockMenuItem.Text = isLocked ? "解锁并编辑 (Ctrl+Alt+T)" : "锁定并穿透 (Ctrl+Alt+T)";

                alwaysOnTopMenuItem.Checked = _desktopOverlay?.IsAlwaysOnTop ?? false;
                minimalModeMenuItem.Checked = _desktopOverlay?.IsMinimalMode ?? false;
                foreach (ToolStripMenuItem option in opacityMenuItem.DropDownItems)
                    option.Checked = _desktopOverlay != null && (int)option.Tag! == _desktopOverlay.OpacityPercent;
                startWithWindowsMenuItem.Checked = IsStartupEnabled();
            };

            UpdateTrayIcon();
        }

        private void ToggleLock()
        {
            _desktopOverlay?.ToggleLock();
            UpdateTrayIcon();
        }

        private void UpdateTrayIcon()
        {
            if (_notifyIcon != null && _desktopOverlay != null)
            {
                _notifyIcon.Text = _desktopOverlay.IsLocked
                    ? "🔒 已锁定 - 右键菜单可解锁"
                    : "🔓 已解锁 - 右键菜单可锁定";
            }
        }

        private void ToggleStartWithWindows()
        {
            bool isEnabled = IsStartupEnabled();
            SetStartup(!isEnabled);
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false);
                return key?.GetValue("DesktopTasks") != null;
            }
            catch
            {
                return false;
            }
        }

        private void SetStartup(bool enable)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    if (enable)
                    {
                        // Get the path to the executable
                        string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? Assembly.GetExecutingAssembly().Location;

                        // For .NET apps, we need the exe path, not the dll
                        if (exePath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                        {
                            exePath = exePath.Replace(".dll", ".exe");
                        }

                        key.SetValue("DesktopTasks", $"\"{exePath}\"");
                    }
                    else
                    {
                        key.DeleteValue("DesktopTasks", false);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"更新开机启动设置失败：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            _notifyIcon?.Dispose();
        }
    }
}
