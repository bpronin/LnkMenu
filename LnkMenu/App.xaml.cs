using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hardcodet.Wpf.TaskbarNotification;
using Image = System.Windows.Controls.Image;

namespace LnkMenu;

public class AppSettings
{
    public string ShortcutsRootPath { get; set; } = @"c:\Projects\LnkMenu\MenuData";
    public bool ShowShortcutIcons { get; set; } = true;
}

public partial class App
{
    private readonly string _settingsFilePath = Path.Combine(AppContext.BaseDirectory, "settings.json");
    private AppSettings _settings = new();
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LoadSettings();
        Directory.CreateDirectory(_settings.ShortcutsRootPath);

        var contextMenu = new ContextMenu();
        contextMenu.Opened += ContextMenu_Opened;

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Меню ярлыков (ЛКМ — открыть папку)",
            Icon = SystemIcons.Application,
            ContextMenu = contextMenu,
            MenuActivation = PopupActivationMode.RightClick
        };

        // Открытие корневой папки в Проводнике по ЛКМ
        _trayIcon.TrayLeftMouseUp += (_, _) => OpenRootFolderInExplorer();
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
            // При ошибке чтения/парсинга JSON используем настройки по умолчанию
            _settings = new AppSettings();
        }
    }

    private void SaveDefaultSettings()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Чтобы кириллица в путях сохранялась читаемо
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

        // Перечитываем настройки при каждом открытии меню (изменения применяются на лету)
        LoadSettings();
        menu.Items.Clear();

        PopulateMenuFromDirectory(_settings.ShortcutsRootPath, menu.Items);

        if (menu.Items.Count > 0) menu.Items.Add(new Separator());

        var exitItem = new MenuItem { Header = "Выход" };
        exitItem.Click += (_, _) => Shutdown();
        menu.Items.Add(exitItem);
    }

    private void PopulateMenuFromDirectory(string directoryPath, ItemCollection targetItems)
    {
        if (!Directory.Exists(directoryPath)) return;

        try
        {
            // 1. Подпапки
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

            // 2. Ярлыки (*.lnk)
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
                            Width = 16,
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

    private static ImageSource? GetShortcutIcon(string shortcutPath)
    {
        try
        {
            using var icon = Icon.ExtractAssociatedIcon(shortcutPath);
            if (icon == null) return null;

            var bitmapSource = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions()
            );
            bitmapSource.Freeze(); // Освобождаем ресурсы и оптимизируем отрисовку в WPF
            return bitmapSource;
        }
        catch
        {
            return null;
        }
    }

    private static void LaunchShortcut(string shortcutPath)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = shortcutPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось запустить ярлык:\n{ex.Message}",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}