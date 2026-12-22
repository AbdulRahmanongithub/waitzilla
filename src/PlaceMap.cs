using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// A small picture of the screen. Drag the dancers on it, or use the arrow keys, to choose their place.
public class PlaceMap : Border
{
    readonly Config cfg; readonly Stage stage; readonly Action save;
    readonly Canvas screen = new Canvas { ClipToBounds = true };
    readonly Border box = new Border { CornerRadius = new CornerRadius(5), Background = Brushes.White, BorderThickness = new Thickness(2), Cursor = Cursors.SizeAll };
    readonly Stage mini = new Stage(); Point grab; bool dragging;

    public PlaceMap(Config c, Stage s, Action changed)
    {
        cfg = c; stage = s; save = changed; Focusable = true; Child = screen; CornerRadius = new CornerRadius(12); BorderThickness = new Thickness(5);
        BorderBrush = new SolidColorBrush(Color.FromRgb(0x14, 0x21, 0x3D)); Background = new LinearGradientBrush(Color.FromRgb(0x5B, 0x8D, 0xEF), Color.FromRgb(0xB4, 0xCE, 0xFF), 90);
        AutomationProperties.SetName(this, "Place on the screen. Use the arrow keys to move the animation.");
        box.BorderBrush = new SolidColorBrush(Color.FromRgb(0x2F, 0x5B, 0xD8)); box.Child = mini; screen.Children.Add(box);
        SizeChanged += delegate { Rect a = SystemParameters.WorkArea; Height = 10 + (ActualWidth - 10) * a.Height / a.Width; };
        LayoutUpdated += delegate { Place(); };
        MouseLeftButtonDown += (o, e) =>
        {
            Focus(); Point p = e.GetPosition(screen); double x = Canvas.GetLeft(box), y = Canvas.GetTop(box);
            bool on = p.X >= x && p.X <= x + box.Width && p.Y >= y && p.Y <= y + box.Height;
            grab = on ? new Point(p.X - x, p.Y - y) : new Point(box.Width / 2, box.Height / 2);   // a click elsewhere brings them there
            dragging = CaptureMouse(); Move(p); e.Handled = true;
        };
        MouseMove += (o, e) => { if (dragging) Move(e.GetPosition(screen)); };
        MouseLeftButtonUp += delegate { if (dragging) { ReleaseMouseCapture(); save(); } };
        LostMouseCapture += delegate { dragging = false; };
        KeyDown += (o, e) =>
        {
            double dx = e.Key == Key.Left ? -0.05 : e.Key == Key.Right ? 0.05 : 0, dy = e.Key == Key.Up ? -0.05 : e.Key == Key.Down ? 0.05 : 0;
            if (dx == 0 && dy == 0) return; Set(cfg.posX + dx, cfg.posY + dy); save(); e.Handled = true;
        };
        GotKeyboardFocus += delegate { BorderBrush = box.BorderBrush; }; LostKeyboardFocus += delegate { BorderBrush = new SolidColorBrush(Color.FromRgb(0x14, 0x21, 0x3D)); };
    }

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() { return new System.Windows.Automation.Peers.FrameworkElementAutomationPeer(this); }

    void Set(double x, double y) { cfg.posX = Math.Round(Math.Max(0.0, Math.Min(1.0, x)), 3); cfg.posY = Math.Round(Math.Max(0.0, Math.Min(1.0, y)), 3); Place(); }
    void Move(Point p)
    {
        double w = screen.ActualWidth - box.Width, h = screen.ActualHeight - box.Height;
        Set(w <= 0 ? 0.5 : (p.X - grab.X) / w, h <= 0 ? 0.5 : (p.Y - grab.Y) / h);
    }

    // Same sizes as the real dancers, scaled down.
    void Place()
    {
        if (screen.ActualWidth < 10) return;
        Rect a = SystemParameters.WorkArea; double k = screen.ActualWidth / a.Width, tall = 190 * cfg.size, w = stage.Dance.Wide * tall, h = tall * 1.28 + 14, fit = Math.Min(1.0, (a.Width - 20) / w);
        double bw = Math.Round(w * fit * k), bh = Math.Round(Math.Min(h * fit * k, screen.ActualHeight)), x = Math.Round((screen.ActualWidth - bw) * cfg.posX), y = Math.Round((screen.ActualHeight - bh) * cfg.posY);
        if (box.Width == bw && box.Height == bh && Canvas.GetLeft(box) == x && Canvas.GetTop(box) == y && mini.Dance == stage.Dance) return;
        box.Width = bw; box.Height = bh; Canvas.SetLeft(box, x); Canvas.SetTop(box, y);
        mini.Dance = stage.Dance; for (int i = 0; i < Dance.MaxPeople; i++) mini.Cast(i, stage.People(i)); mini.Tick(0.7, 120);
    }
}
