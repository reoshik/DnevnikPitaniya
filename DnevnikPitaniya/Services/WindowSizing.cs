using System.Windows;
namespace DnevnikPitaniya;

public static class WindowSizing
{
    public static void FitToWorkArea(Window window)
    {
        Rect area = SystemParameters.WorkArea;
        Fit(window, area.Width, area.Height);
    }
    public static void Fit(Window window, double width, double height)
    {
        if (width <= 0 || height <= 0) return;
        window.MinWidth = Math.Min(window.MinWidth, width);
        window.MinHeight = Math.Min(window.MinHeight, height);
        window.MaxWidth = width;
        window.MaxHeight = height;
        if (!double.IsNaN(window.Width)) window.Width = Math.Min(window.Width, width);
        if (!double.IsNaN(window.Height)) window.Height = Math.Min(window.Height, height);
    }
}
