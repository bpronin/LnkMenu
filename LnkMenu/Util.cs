using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Brush = System.Drawing.Brush;
using Color = System.Drawing.Color;

namespace LnkMenu;

public static class Util
{
    public static bool IsWindowsTaskbarLight()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("SystemUsesLightTheme") is 1;
        }
        catch
        {
            return false;
        }
    }

    public static ImageSource? GetShortcutIcon(string shortcutPath)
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
            bitmapSource.Freeze();
            return bitmapSource;
        }
        catch
        {
            return null;
        }
    }

    public static void LaunchShortcut(string shortcutPath)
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

    public static Icon CreateHamburgerTrayIcon(bool isLightTaskbar)
    {
        const int size = 32;
        using var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        var iconColor = isLightTaskbar ? Color.FromArgb(24, 24, 24) : Color.White;
        using Brush brush = new SolidBrush(iconColor);

        const float marginX = 4f;
        const float width = size - marginX * 2;
        const float barHeight = 3.2f;
        const float radius = barHeight / 2f;
        float[] yPositions = [7f, 14.4f, 21.8f];

        foreach (var y in yPositions)
        {
            using var path = CreateRoundedRectPath(marginX, y, width, barHeight, radius);
            g.FillPath(brush, path);
        }

        var hIcon = bitmap.GetHicon();
        try
        {
            using var tempIcon = Icon.FromHandle(hIcon);
            return (Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath CreateRoundedRectPath(float x, float y, float width, float height, float radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(x, y, diameter, diameter, 180, 90);
        path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
        path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
        path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}