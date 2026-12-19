using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;
using static LnkMenu.Util;
using Brush = System.Drawing.Brush;
using Color = System.Drawing.Color;
using Image = System.Windows.Controls.Image;

namespace LnkMenu;

public class AppSettings
{
    public string ShortcutsRootPath { get; set; } = @"MenuData";
    public bool ShowShortcutIcons { get; set; } = true;
}

public partial class App
{
    private readonly string _settingsFilePath = Path.Combine(AppContext.BaseDirectory, "settings.json");
    private bool _currentIsLightTheme;
    private Icon? _customTrayIcon;
    private AppSettings _settings = new();
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LoadSettings();
        Directory.CreateDirectory(_settings.ShortcutsRootPath);

        var contextMenu = new ContextMenu();
        contextMenu.Opened += ContextMenu_Opened;

        _currentIsLightTheme = IsWindowsTaskbarLight();
        _customTrayIcon = CreateHamburgerTrayIcon(_currentIsLightTheme);

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Меню ярлыков (ЛКМ — открыть папку)",
            Icon = _customTrayIcon,
            ContextMenu = contextMenu,
            MenuActivation = PopupActivationMode.RightClick
        };

        _trayIcon.TrayLeftMouseUp += (_, _) => OpenRootFolderInExplorer();

        // Подписываемся на изменение системных настроек (в т.ч. смены темы Windows)
        SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
    }

    private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General || _trayIcon == null) return;

        var newIsLightTheme = IsWindowsTaskbarLight();
        if (newIsLightTheme == _currentIsLightTheme) return;

        _currentIsLightTheme = newIsLightTheme;

        // Обновляем UI-элемент строго в основном потоке приложения
        Dispatcher.Invoke(() =>
        {
            var oldIcon = _customTrayIcon;
            _customTrayIcon = CreateHamburgerTrayIcon(_currentIsLightTheme);
            _trayIcon.Icon = _customTrayIcon;
            oldIcon?.Dispose();
        });
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                var json = File.ReadAllText(_settingsFilePath);
                _settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            else
            {
                SaveDefaultSettings();
            }
        }
        catch
        {
            _settings = new AppSettings();
        }
    }

    private void SaveDefaultSettings()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        var json = JsonSerializer.Serialize(_settings, options);
        File.WriteAllText(_settingsFilePath, json);
    }

    private void OpenRootFolderInExplorer()
    {
        LoadSettings();
        try
        {
            Directory.CreateDirectory(_settings.ShortcutsRootPath);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{_settings.ShortcutsRootPath}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось открыть папку:\n{ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }

    private void ContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        if (sender is not ContextMenu menu) return;

        LoadSettings();
        menu.Items.Clear();

        PopulateMenuFromDirectory(_settings.ShortcutsRootPath, menu.Items);

        if (menu.Items.Count > 0) menu.Items.Add(new Separator());

        var exitItem = new MenuItem { Header = "Выйти" };
        exitItem.Click += (_, _) => Shutdown();
        menu.Items.Add(exitItem);
    }

    private void PopulateMenuFromDirectory(string directoryPath, ItemCollection targetItems)
    {
        if (!Directory.Exists(directoryPath)) return;

        try
        {
            var subDirectories = Directory.GetDirectories(directoryPath)
                .OrderBy(Path.GetFileName, StringComparer.Ordinal);

            foreach (var subDir in subDirectories)
            {
                var subMenuItem = new MenuItem
                {
                    Header = Path.GetFileName(subDir)
                };

                PopulateMenuFromDirectory(subDir, subMenuItem.Items);

                if (subMenuItem.Items.Count > 0) targetItems.Add(subMenuItem);
            }

            var lnkFiles = Directory.GetFiles(directoryPath, "*.lnk")
                .OrderBy(Path.GetFileNameWithoutExtension, StringComparer.Ordinal);

            foreach (var lnkFile in lnkFiles)
            {
                var shortcutItem = new MenuItem
                {
                    Header = Path.GetFileNameWithoutExtension(lnkFile)
                };

                if (_settings.ShowShortcutIcons)
                {
                    var iconSource = GetShortcutIcon(lnkFile);
                    if (iconSource != null)
                        shortcutItem.Icon = new Image
                        {
                            Source = iconSource,
                            Width = 24,
                            Height = 16
                        };
                }

                shortcutItem.Click += (_, _) => LaunchShortcut(lnkFile);
                targetItems.Add(shortcutItem);
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Игнорируем закрытые папки
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Отписываемся от статического системного события
        SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        _trayIcon?.Dispose();
        _customTrayIcon?.Dispose();
        base.OnExit(e);
    }
}