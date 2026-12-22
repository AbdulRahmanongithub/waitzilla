using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// The app window: a live stage on the left, and the steps Dance, People, Music and Settings on the right.
// Every change is saved at once, and dancers already on the desktop pick it up.
public class MainWindow : Window
{
    const string PictureFilter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp", SongFilter = "Songs|*.mp3;*.m4a;*.wav;*.wma;*.aac", SampleSong = "zz-original-beat.wav", CatSong = "zz-polka-cat.wav";
    static readonly string[] NextText = { "Next: edit it", "Next: choose music", "", "" };

    readonly Config cfg = FightSong.Refresh(Config.Load());
    readonly Stage stage = new Stage();
    readonly List<BitmapSource>[] cast = new List<BitmapSource>[Dance.MaxPeople];
    readonly Dictionary<string, Stage> thumbs = new Dictionary<string, Stage>();
    readonly MediaPlayer preview = new MediaPlayer(), probe = new MediaPlayer(); PartLoop part; readonly PartBar bar = new PartBar();
    Button partPlay, wholeSong; TextBox partFrom, partTo; TextBlock partNote; Panel partBox; string partSong;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly RadioButton[] tabs; readonly ScrollViewer[] pages;
    readonly Button addVideo, go, next; readonly TextBlock status, title, about; readonly TextBox danceName;
    readonly Border editor; readonly Panel dances, people, songs;
    Slider speed, musicVolume, volume; string playing; Button playButton; bool ready, dancing; int tab, choosing = -1;   // choosing: whose character gallery is open

    public MainWindow()
    {
        Title = "Waitzilla"; FontFamily = new FontFamily("Segoe UI"); FontSize = 14; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
        Rect area = SystemParameters.WorkArea;                              // never open larger than the screen
        MinWidth = 900; MinHeight = 560; Width = Math.Min(1120, area.Width - 20); Height = Math.Min(720, area.Height - 20);
        Resources = (ResourceDictionary)Embedded("Theme.xaml");
        Background = (Brush)Resources["Page"]; Foreground = (Brush)Resources["Ink"];
        var root = (Grid)Embedded("MainWindow.xaml", Resources); Content = root;
        Func<string, object> get = root.FindName;

        tabs = Enumerable.Range(0, 4).Select(i => (RadioButton)get("Tab" + i)).ToArray(); pages = Enumerable.Range(0, 4).Select(i => (ScrollViewer)get("Page" + i)).ToArray();
        go = (Button)get("Go"); next = (Button)get("Next");
        status = (TextBlock)get("Status"); title = (TextBlock)get("DanceTitle"); about = (TextBlock)get("DanceAbout");
        danceName = (TextBox)get("DanceName"); editor = (Border)get("Editor"); dances = (Panel)get("Dances"); people = (Panel)get("People"); songs = (Panel)get("Songs");
        ((ContentControl)get("StageHost")).Content = stage;

        for (int i = 0; i < 4; i++) { int t = i; tabs[i].Checked += delegate { ShowTab(t); }; }
        ((Button)get("Make")).Click += delegate { NewFight(); };
        addVideo = (Button)get("AddVideo"); addVideo.Click += delegate { PickVideo(); };
        next.Click += delegate { tabs[tab + 1].IsChecked = true; };
        go.Click += delegate { ToggleDancing(); };
        ((Button)get("Delete")).Click += delegate { DeleteFight(); };
        danceName.TextChanged += delegate { Rename(); };
        ((Button)get("AddSong")).Click += delegate { AddSong(); };
        var box = (Border)get("StageBox"); box.Drop += (s, e) => DropOn(e, FirstEmptyRole());
        preview.MediaEnded += delegate { StopPreview(); }; part = new PartLoop(preview);
        preview.MediaOpened += delegate { if (playing != null) { part.Restart(); preview.Play(); } };
        partBox = (Panel)get("PartBox"); partPlay = (Button)get("PartPlay"); wholeSong = (Button)get("WholeSong"); partFrom = (TextBox)get("PartFrom"); partTo = (TextBox)get("PartTo"); partNote = (TextBlock)get("PartNote"); ((ContentControl)get("PartHost")).Content = bar; BuildPart();

        BuildSettings((Panel)get("Sound"), (Panel)get("Look"), (Panel)get("Timing"), (CheckBox)get("Mute"), (CheckBox)get("Auto"));
        BuildApps((RadioButton)get("Everywhere"), (RadioButton)get("Chosen"), (FrameworkElement)get("AppBox"), (Panel)get("Apps"));
        BuildWord((CheckBox)get("Auto"), (Panel)get("WordBox"), (TextBox)get("Word"));
        BuildAgents((CheckBox)get("Auto"), (Panel)get("AgentBox"), (Panel)get("Agents"));
        BuildCommands((TextBox)get("StartCommand"), (Button)get("CopyStart"), (TextBox)get("StopCommand"), (Button)get("CopyStop"));
        ((ContentControl)get("Map")).Content = new PlaceMap(cfg, stage, Save);
        for (int i = 0; i < Dance.MaxPeople; i++) LoadPerson(i);
        ShowDance(true); ShowSongs(); tabs[0].IsChecked = true; ready = true;

        var timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) };
        timer.Tick += delegate { if (WindowState != WindowState.Minimized) Animate(); };
        timer.Start();
        var watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        watch.Tick += delegate { ShowDancing(Launcher.Dancing); }; watch.Start();
        ShowDancing(Launcher.Dancing);
        Closed += delegate { preview.Close(); probe.Close(); };
    }

    static object Embedded(string name, ResourceDictionary theme = null)
    {
        using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))
        {
            string xaml = r.ReadToEnd();
            if (theme != null) xaml = xaml.Replace("{StaticResource ", "{DynamicResource ");   // resolved from the window once attached
            return XamlReader.Parse(xaml);
        }
    }
    object Res(string key) { return Resources[key]; }
    Button Btn(string text, string style, Action click)
    {
        var b = new Button { Content = text }; if (style != null) b.Style = (Style)Res(style);
        b.Click += delegate { click(); }; return b;
    }
    TextBlock Text(string s, string brush, bool bold) { return new TextBlock { Text = s, Foreground = (Brush)Res(brush), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis }; }
    // Unlike Click, this also fires when a screen reader flips the switch.
    static void OnSwitch(CheckBox c, Action act) { c.Checked += delegate { act(); }; c.Unchecked += delegate { act(); }; }
    void Say(string s) { status.Text = s; }
    void Save() { if (ready) cfg.Save(); }

    // ---- steps
    void ShowTab(int t)
    {
        tab = t; StopPreview(); if (choosing >= 0) { choosing = -1; ShowPeople(); }
        for (int i = 0; i < 4; i++) pages[i].Visibility = i == t ? Visibility.Visible : Visibility.Collapsed;
        next.Content = NextText[t]; next.Visibility = NextText[t] == "" ? Visibility.Collapsed : Visibility.Visible;
    }
    void Animate()
    {
        double t = clock.Elapsed.TotalSeconds; stage.Tick(t, cfg.bpm);
        if (playing != null && part.Over) StopPreview();
        double head = playing != null && playing == partSong ? preview.Position.TotalSeconds : -1; if (head != bar.Head) { bar.Head = head; bar.InvalidateVisual(); }
        if (tab == 0) foreach (var x in thumbs) if (((FrameworkElement)x.Value.Tag).IsMouseOver) x.Value.Tick(t, cfg.bpm);   // cards move only under the pointer
    }

    // ---- 1. dance
    CustomFight Own() { return cfg.fights.FirstOrDefault(d => d.id == cfg.dance); }

    void ShowDance(bool rebuildCards)
    {
        bool was = ready; ready = false;
        stage.Dance = Dance.Get(cfg); for (int i = 0; i < Dance.MaxPeople; i++) if (!Media.Uploaded(cfg, i)) LoadPerson(i);   // stand-ins depend on the dance
        title.Text = stage.Dance.Name; about.Text = stage.Dance.About;
        if (rebuildCards)
        {
            dances.Children.Clear(); thumbs.Clear();
            foreach (string id in Dance.All.Select(d => d.Id).Concat(cfg.fights.Select(f => f.id)).Concat(cfg.clips.Select(v => v.id))) dances.Children.Add(DanceCard(id));
        }
        var own = Own(); editor.Visibility = own == null ? Visibility.Collapsed : Visibility.Visible;
        if (own != null)
        {
            if (danceName.Text.Trim() != own.name) danceName.Text = own.name;
        }
        ShowPeople(); stage.InvalidateVisual(); ready = was;
    }

    UIElement DanceCard(string id)
    {
        var with = new Config { dance = id, fights = cfg.fights, clips = cfg.clips, fight = cfg.fight, edits = cfg.edits }; var look = Dance.Get(with);
        var card = new RadioButton { Style = (Style)Res("Card"), GroupName = "Dances", Margin = new Thickness(0, 0, 10, 10), Padding = new Thickness(6), IsChecked = id == cfg.dance };
        AutomationProperties.SetName(card, look.Name);
        var mini = new Stage { Dance = look, Height = 78, Tag = card, IsHitTestVisible = false };
        for (int i = 0; i < Dance.MaxPeople; i++) { with.SetDancer(i, cfg.Dancer(i)); mini.Cast(i, Media.Uploaded(cfg, i) ? cast[i] : Character.For(with, i).Frames()); }
        mini.Tick(0.7, 120); thumbs[id] = mini;
        var body = new StackPanel();
        body.Children.Add(new Border { Background = (Brush)Res("Backdrop"), CornerRadius = new CornerRadius(8), Child = mini, Padding = new Thickness(4, 2, 4, 0) });
        var name = Text(look.Name, "Ink", true); name.Margin = new Thickness(4, 6, 4, 0); body.Children.Add(name);
        var size = Text(look.Clip != null ? "Your video" : look.Roles.Length == 0 ? "Stickmen" : look.Roles.Length == 1 ? "1 person" : look.Roles.Length + " people", "Soft", false); size.FontSize = 12; size.Margin = new Thickness(4, 0, 4, 2); body.Children.Add(size);
        card.Content = body;
        card.Checked += delegate { cfg.dance = id; var clip = cfg.clips.FirstOrDefault(v => v.id == id); if (ready) { if (clip == null) OwnSong(look.Song); else { UseSound(clip); ShowSongs(); } } Save(); ShowDance(false); };
        return card;
    }

    // The cat and the fight have songs made for them. Swaps only between the app's own songs, never one the user added.
    void OwnSong(string made)
    {
        string now = Path.GetFileName(cfg.SongPath() ?? ""), to = made != null && File.Exists(Path.Combine(Config.Music, made)) ? made : SampleSong;
        if (!now.StartsWith("zz-") && !cfg.clips.Any(v => v.song == now)) return;
        if (Dance.IsFight(cfg)) try { to = FightSong.Make(Fight.Order(cfg)); } catch (IOException x) { Say("Couldn't make the fight sounds: " + x.Message); return; }
        if (now == to || !File.Exists(Path.Combine(Config.Music, to))) return;
        cfg.song = to; speed.Value = 120; ShowSongs();
    }

    // ---- the user's own videos
    void PickVideo()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a video", Filter = "Videos|" + string.Join(";", VideoClip.Types.Select(t => "*" + t)) };
        if (d.ShowDialog(this) == true) AddClip(d.FileName);
    }
    void AddClip(string file)
    {
        if (!addVideo.IsEnabled) { Say("Wait until the first video is ready."); return; }
        addVideo.IsEnabled = false; Action<string> tell = s => Dispatcher.BeginInvoke(new Action(() => Say(s)));
        ThreadPool.QueueUserWorkItem(delegate
        {
            VideoClip made = null; bool plain = false; string problem = null; try { made = VideoClip.Import(file, tell, out plain); } catch (Exception x) { problem = x.Message; }
            Dispatcher.BeginInvoke(new Action(delegate
            {
                addVideo.IsEnabled = true; if (problem != null) { Say(problem); return; }
                cfg.clips.Add(made); cfg.dance = made.id; UseSound(made); cfg.Save(); ShowDance(true); ShowSongs(); tabs[1].IsChecked = true;
                Say(plain ? "Your video is ready, without its background." : "Your video is ready. Its background isn't one plain colour, so it was kept.");
            }));
        });
    }
    void UseSound(VideoClip v) { if (v.song != "") cfg.song = v.song; }
    void DeleteClip(VideoClip v)
    {
        if (MessageBox.Show(this, "Delete \"" + v.name + "\" from Waitzilla? Your original video file is kept.", "Delete video", MessageBoxButton.OKCancel) == MessageBoxResult.OK) RemoveClip(v);
    }
    void RemoveClip(VideoClip v)
    {
        StopPreview(); cfg.dance = Dance.All[0].Id; OwnSong(null); cfg.clips.Remove(v); cfg.edits.Remove(v.id); if (v.song != null) cfg.parts.Remove(v.song); cfg.Save(); v.Delete(); ShowDance(true); ShowSongs(); tabs[0].IsChecked = true; Say("Video deleted.");
    }

    // ---- the user's own fights
    void NewFight()
    {
        int n = 1; while (cfg.fights.Any(f => f.name == "My fight " + n)) n++;
        var own = new CustomFight { id = "fight-" + Guid.NewGuid().ToString("N").Substring(0, 8), name = "My fight " + n, scenes = new List<string> { "bladedance", "twinguns", "giant" } };
        cfg.fights.Add(own); cfg.dance = own.id; OwnSong(null); cfg.Save(); ShowDance(true); tabs[1].IsChecked = true;
        Say("Name your fight, then choose its colours and scenes."); danceName.Focus(); danceName.SelectAll();
    }
    void Rename()
    {
        var own = Own(); if (!ready || own == null) return;
        own.name = danceName.Text.Trim() == "" ? "My fight" : danceName.Text.Trim(); cfg.Save(); ShowDance(true);
    }
    void DeleteFight()
    {
        var own = Own(); if (own == null) return;
        if (MessageBox.Show(this, "Delete \"" + own.name + "\"? This can't be undone.", "Delete fight", MessageBoxButton.OKCancel) == MessageBoxResult.OK) RemoveFight(own);
    }
    void RemoveFight(CustomFight own)
    {
        cfg.fights.Remove(own); cfg.edits.Remove(own.id); cfg.dance = Dance.StickFight; OwnSong(null); cfg.Save(); ShowDance(true); tabs[0].IsChecked = true; Say("Fight deleted.");
    }

    // ---- 2. people
    void ShowPeople()
    {
        people.Children.Clear(); people.Children.Add(EditCard());
        if (stage.Dance.Scenes != null) ShowScenes();
        for (int i = 0; i < stage.Dance.Roles.Length; i++) people.Children.Add(PersonRow(i));
    }

    // Changes that every animation can have, whoever is in it.
    UIElement EditCard()
    {
        string id = stage.Dance.Id; var now = stage.Dance.Edit; bool fight = stage.Dance.Scenes != null; var clip = cfg.clips.FirstOrDefault(v => v.id == id); var box = new StackPanel();
        Action done = () => { cfg.edits[id] = now; cfg.Save(); stage.Dance = Dance.Get(cfg); Stage mini; if (thumbs.TryGetValue(id, out mini)) { mini.Dance = stage.Dance; mini.Tick(0.7, 120); } stage.InvalidateVisual(); };
        var top = new DockPanel(); var reset = Btn("Reset", "Quiet", () => { cfg.edits.Remove(id); cfg.Save(); ShowDance(true); Say("Back to how it was made."); }); reset.Height = 30; DockPanel.SetDock(reset, Dock.Right); top.Children.Add(reset);
        var head = Text("Edit this animation", "Ink", true); head.VerticalAlignment = VerticalAlignment.Center; top.Children.Add(head); box.Children.Add(top);
        Action<string, string[], int, Action<int>> choice = (says, names, at, set) =>
        {
            var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) }; var word = Text(says, "Ink", false); word.Width = 130; word.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(word, Dock.Left); row.Children.Add(word);
            var pick = new ComboBox { ItemsSource = names, SelectedIndex = Math.Max(0, at) }; AutomationProperties.SetName(pick, says); pick.SelectionChanged += delegate { set(pick.SelectedIndex); done(); }; row.Children.Add(pick); box.Children.Add(row);
        };
        Action<string, bool, Action<bool>> turn = (says, on, set) => { var c = new CheckBox { Content = says, IsChecked = on, Margin = new Thickness(0, 12, 0, 0) }; OnSwitch(c, () => { set(c.IsChecked == true); done(); }); box.Children.Add(c); };
        if (clip != null)
        {
            var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) }; var word = Text("Name", "Ink", false); word.Width = 130; word.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(word);
            var called = new TextBox { Text = clip.name, MaxLength = 30 }; AutomationProperties.SetName(called, "Name"); row.Children.Add(called); box.Children.Add(row);
            called.LostFocus += delegate { string to = called.Text.Trim(); if (to == "" || to == clip.name || !cfg.clips.Contains(clip)) return; clip.name = to; cfg.Save(); ShowDance(true); ShowSongs(); };
        }
        if (fight)
        {
            var glows = Fight.Glows.Select(g => g[0]).ToArray();
            choice("Hero colour", glows, Array.IndexOf(glows, now.hero == "" ? "Blue" : now.hero), i => now.hero = glows[i]); choice("Enemy colour", glows, Array.IndexOf(glows, now.foe == "" ? "Red" : now.foe), i => now.foe = glows[i]);
        }
        else if (clip == null || clip.song == "")
        {
            var speeds = new[] { 0.5, 1, 2 }; var sizes = new[] { 0.6, 1, 1.4 };
            choice("Speed", new[] { "Half speed", "Normal", "Double speed" }, Array.IndexOf(speeds, now.speed), i => now.speed = speeds[i]);
            if (id != Dance.CatVibe && clip == null) choice("Movement", new[] { "Gentle", "Normal", "Big" }, Array.IndexOf(sizes, now.move), i => now.move = sizes[i]);
        }
        turn("Swap left and right", now.flip, on => now.flip = on);
        if (clip != null) { var gone = Btn("Delete video", "Quiet", () => DeleteClip(clip)); gone.Foreground = new SolidColorBrush(Color.FromRgb(179, 38, 30)); gone.HorizontalAlignment = HorizontalAlignment.Left; gone.Margin = new Thickness(-8, 8, 0, 0); box.Children.Add(gone); }
        return new Border { Background = (Brush)Res("Tint"), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10, 14, 14), Margin = new Thickness(0, 0, 0, 12), Child = box };
    }

    // The stickman fight has scenes instead of people: change, reorder, add and remove them.
    void ShowScenes()
    {
        var order = stage.Dance.Scenes.ToList();
        var own = Own(); Action<string> done = said => { if (own == null) cfg.fight = order; else own.scenes = order; OwnSong(null); cfg.Save(); ShowDance(true); Say(said); };
        var head = Text("Choose the scenes and their order.", "Soft", false); head.TextWrapping = TextWrapping.Wrap; head.Margin = new Thickness(2, 0, 0, 10); people.Children.Add(head);
        for (int n = 0; n < order.Count; n++)
        {
            int i = n; var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Func<string, string, bool, Action, Button> small = (sign, says, on, act) => { var b = Btn(sign, null, act); b.Width = 36; b.Padding = new Thickness(0); b.Margin = new Thickness(6, 0, 0, 0); b.IsEnabled = on; b.ToolTip = says; AutomationProperties.SetName(b, says + ": scene " + (i + 1)); DockPanel.SetDock(b, Dock.Right); row.Children.Add(b); return b; };
            small("\u2715", "Remove", order.Count > 1, () => { order.RemoveAt(i); done("Scene removed."); });
            small("\u2193", "Move down", i < order.Count - 1, () => { order.Reverse(i, 2); done("Scene moved."); });
            small("\u2191", "Move up", i > 0, () => { order.Reverse(i - 1, 2); done("Scene moved."); });
            var pick = new ComboBox { ItemsSource = Fight.Scenes.Select(s => s.Name).ToArray(), SelectedIndex = Array.FindIndex(Fight.Scenes, s => s.Id == order[i]) }; AutomationProperties.SetName(pick, "Scene " + (i + 1));
            pick.SelectionChanged += delegate { order[i] = Fight.Scenes[pick.SelectedIndex].Id; done("Scene changed."); }; row.Children.Add(pick); people.Children.Add(row);
        }
        var ways = new UniformGrid { Rows = 1, Margin = new Thickness(0, 4, 0, 10) };
        var add = Btn("+ Add scene", null, () => { order.Add(Fight.Scenes.Select(s => s.Id).FirstOrDefault(s => !order.Contains(s)) ?? "punches"); done("Scene added."); }); add.IsEnabled = order.Count < Fight.MaxScenes; add.Margin = new Thickness(0, 0, 5, 0); ways.Children.Add(add);
        var usual = Btn("Usual fight", null, () => { order.Clear(); done("Back to the usual fight."); }); usual.IsEnabled = (own == null ? cfg.fight : own.scenes).Count > 0; usual.Margin = new Thickness(5, 0, 0, 0); ways.Children.Add(usual); people.Children.Add(ways);
    }

    UIElement PersonRow(int i)
    {
        bool mine = Media.Uploaded(cfg, i); string role = stage.Dance.Roles[i];
        var box = new StackPanel(); var top = new DockPanel(); box.Children.Add(top);
        var face = new Border { Width = 58, Height = 66, CornerRadius = new CornerRadius(8), Background = (Brush)Res("Tint"), Padding = new Thickness(4), Margin = new Thickness(0, 0, 12, 0), Child = new Image { Source = cast[i].FirstOrDefault() } };
        DockPanel.SetDock(face, Dock.Left); top.Children.Add(face);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        words.Children.Add(Text(role, "Ink", true));
        words.Children.Add(Text(mine ? Regex.Replace(cfg.Dancer(i), @"-\d{8}-\d{6}$", "") : Character.For(cfg, i).Name, "Soft", false)); top.Children.Add(words);
        var pick = Btn(mine ? "Change photo" : "Add photo", null, () => PickPhoto(i)); pick.Margin = new Thickness(5, 0, 0, 0);
        var choose = Btn(choosing == i ? "Close" : "Choose character", null, () => { choosing = choosing == i ? -1 : i; ShowPeople(); }); choose.Margin = new Thickness(0, 0, 5, 0);
        foreach (var b in new[] { choose, pick }) AutomationProperties.SetName(b, b.Content + ": " + role);
        var ways = new UniformGrid { Rows = 1, Margin = new Thickness(0, 10, 0, 0) }; ways.Children.Add(choose); ways.Children.Add(pick); box.Children.Add(ways);
        if (choosing == i) box.Children.Add(Gallery(i, mine));
        if (mine)
        {
            var row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            var remove = Btn("Remove photo", "Quiet", () => { cfg.SetDancer(i, ""); PersonChanged(i, "Photo removed."); }); remove.Height = 30; remove.Margin = new Thickness(-8, 0, 16, 0); DockPanel.SetDock(remove, Dock.Left); row.Children.Add(remove);
            var cut = new CheckBox { Content = "Hide background", IsChecked = cfg.Cut(i), HorizontalAlignment = HorizontalAlignment.Right }; AutomationProperties.SetName(cut, "Hide background: " + role);
            OnSwitch(cut, delegate { cfg.SetCut(i, cut.IsChecked == true); PersonChanged(i, cut.IsChecked == true ? "Background hidden." : "Background shown."); });
            row.Children.Add(cut); box.Children.Add(row);
        }
        var card = new Border { Background = Brushes.White, BorderBrush = (Brush)Res("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 10), Child = box, AllowDrop = true };
        card.Drop += (s, e) => { e.Handled = true; DropOn(e, i); };
        return card;
    }

    // Every character that comes with the app, to pick for one person.
    UIElement Gallery(int i, bool mine)
    {
        var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 10, -6, 0) }; var now = Character.For(cfg, i);
        foreach (var k in Character.All)
        {
            var who = k; var body = new StackPanel(); body.Children.Add(new Image { Source = k.Frames().FirstOrDefault(), Height = 62 });
            var name = Text(k.Name, "Ink", false); name.FontSize = 12; name.TextAlignment = TextAlignment.Center; name.Margin = new Thickness(0, 2, 0, 0); body.Children.Add(name);
            var card = new RadioButton { Style = (Style)Res("Card"), GroupName = "Character" + i, Content = body, Padding = new Thickness(2, 6, 2, 4), Margin = new Thickness(0, 0, 6, 6), IsChecked = !mine && k == now };
            AutomationProperties.SetName(card, k.Name + ": " + stage.Dance.Roles[i]);
            card.Checked += delegate { cfg.SetDancer(i, who.Key); PersonChanged(i, who.Name + " joined in."); };   // the gallery stays open to try others
            grid.Children.Add(card);
        }
        return grid;
    }

    int FirstEmptyRole() { for (int i = 0; i < stage.Dance.Roles.Length; i++) if (!Media.Uploaded(cfg, i)) return i; return 0; }
    void DropOn(DragEventArgs e, int i) { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null || f.Length == 0) return; if (VideoClip.Types.Contains(Path.GetExtension(f[0]).ToLower())) AddClip(f[0]); else if (stage.Dance.Roles.Length > 0) SetPhoto(i, f[0]); else Say("Choose an animation with people first, then drop the photo."); }
    void PickPhoto(int i)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a photo: " + stage.Dance.Roles[i], Filter = PictureFilter };
        if (d.ShowDialog(this) == true) SetPhoto(i, d.FileName);
    }
    void SetPhoto(int i, string file)
    {
        Mouse.OverrideCursor = Cursors.Wait;
        try { cfg.SetDancer(i, Media.ImportPicture(file)); PersonChanged(i, "Photo added: " + stage.Dance.Roles[i] + "."); tabs[1].IsChecked = true; }
        catch (Exception x) { Say(x.Message); }
        finally { Mouse.OverrideCursor = null; }
    }
    void LoadPerson(int i) { cast[i] = Media.ForRole(cfg, i); stage.Cast(i, cast[i]); }
    void PersonChanged(int i, string message) { cfg.Save(); LoadPerson(i); ShowDance(true); Say(message); }

    // ---- 3. music
    void ShowSongs()
    {
        songs.Children.Clear(); string current = Path.GetFileName(cfg.SongPath() ?? "");
        foreach (string file in Config.Songs())
        {
            if (file.StartsWith(FightSong.Prefix) && file != current) continue;                   // left from an earlier scene order
            var from = cfg.clips.FirstOrDefault(v => v.song == file); string f = file, name = from != null ? from.name + " (video sound)" : f == SampleSong ? "Sample beat" : f == CatSong ? "Cat polka" : f.StartsWith(FightSong.Prefix) ? "Stickman fight beat" : Path.GetFileNameWithoutExtension(f);
            var row = new DockPanel(); Button play = null;
            play = Btn("Listen", "Quiet", () => { if (playing == f) StopPreview(); else Listen(f, play); }); AutomationProperties.SetName(play, "Listen: " + name);
            DockPanel.SetDock(play, Dock.Right); row.Children.Add(play);
            var label = Text(name, "Ink", true); label.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(label);
            var card = new RadioButton { Style = (Style)Res("Card"), GroupName = "Songs", Content = row, Padding = new Thickness(12, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8), IsChecked = f == current };
            AutomationProperties.SetName(card, name); card.Checked += delegate { cfg.song = f; Save(); ShowPart(); MatchSpeed(); };
            songs.Children.Add(card);
        }
        ShowPart();
    }
    void Listen(string file, Button b) { var p = cfg.Part(file); Listen(file, b, p.start, p.end); }
    void Listen(string file, Button b, double from, double to)
    {
        StopPreview(); playing = file; playButton = b; b.Content = "Pause"; part.Part = new SongPart { start = from, end = to };
        preview.Volume = cfg.volume; preview.Open(new Uri(Path.Combine(Config.Music, file)));      // plays once it is open
    }

    // ---- which part of the song plays
    void BuildPart()
    {
        probe.MediaOpened += delegate
        {
            if (partSong == null || !probe.NaturalDuration.HasTimeSpan) return;
            bar.Length = Math.Floor(probe.NaturalDuration.TimeSpan.TotalSeconds * 10) / 10; probe.Close(); var p = cfg.Part(partSong);
            bar.From = Math.Max(0.0, Math.Min(p.start, bar.Length - SongPart.Shortest)); bar.To = p.end > 0 ? Math.Min(bar.Length, Math.Max(p.end, bar.From + SongPart.Shortest)) : bar.Length; PartText();
        };
        bar.Moved += PartText;
        bar.FromSet += delegate { SavePart(); Listen(partSong, partPlay); };                                   // hear how it starts
        bar.ToSet += delegate { SavePart(); Listen(partSong, partPlay, Math.Max(bar.From, bar.To - 3), bar.To); };   // hear how it ends
        partPlay.Click += delegate { if (playing == partSong && playButton == partPlay) StopPreview(); else if (partSong != null) Listen(partSong, partPlay); };
        wholeSong.Click += delegate { bar.From = 0; bar.To = bar.Length; SavePart(); PartText(); Say("The whole song will play."); };
        foreach (var box in new[] { partFrom, partTo })
        {
            var b = box; b.LostKeyboardFocus += delegate { TypedPart(); }; b.KeyDown += (o, e) => { if (e.Key == Key.Enter) { TypedPart(); e.Handled = true; } };
        }
    }
    void ShowPart()
    {
        string now = Path.GetFileName(cfg.SongPath() ?? ""); partBox.Visibility = now == "" ? Visibility.Collapsed : Visibility.Visible;
        if (now == partSong) return; partSong = now == "" ? null : now; bar.Length = 0; bar.Wave = null; PartText(); if (partSong == null) return;
        string path = Path.Combine(Config.Music, now); probe.Close(); probe.Open(new Uri(path));
        ThreadPool.QueueUserWorkItem(delegate { var w = Media.Wave(path, 240); Dispatcher.BeginInvoke(new Action(delegate { if (partSong == now) { bar.Wave = w; bar.InvalidateVisual(); } })); });
    }
    void PartText()
    {
        bool can = bar.Length > SongPart.Shortest, whole = bar.From <= 0 && bar.To >= bar.Length; bar.InvalidateVisual();
        partFrom.IsEnabled = partTo.IsEnabled = can; wholeSong.Visibility = can && !whole ? Visibility.Visible : Visibility.Hidden;
        partFrom.Text = can ? SongPart.Clock(bar.From) : ""; partTo.Text = can ? SongPart.Clock(bar.To) : "";
        bool follows = partSong != null && (partSong.StartsWith(FightSong.Prefix) || cfg.clips.Any(v => v.song == partSong));
        partNote.Text = !can ? "" : (whole ? "Drag the two ends to choose a part. " : "This part repeats: " + (bar.To - bar.From < 60 ? (bar.To - bar.From).ToString("0.#") + " seconds. " : SongPart.Clock(bar.To - bar.From) + " minutes. ")) + (follows ? (partSong.StartsWith(FightSong.Prefix) ? "The fight" : "The video") + " follows the part you choose." : "");
    }
    void SavePart()
    {
        if (partSong == null || bar.Length <= 0) return; bool toEnd = bar.To >= bar.Length;
        if (bar.From <= 0 && toEnd) cfg.parts.Remove(partSong); else cfg.parts[partSong] = new SongPart { start = bar.From, end = toEnd ? 0 : bar.To };
        Save();
    }
    void TypedPart()
    {
        if (bar.Length <= 0 || (partFrom.Text == SongPart.Clock(bar.From) && partTo.Text == SongPart.Clock(bar.To))) return;
        double a = SongPart.Read(partFrom.Text), b = SongPart.Read(partTo.Text);
        string problem = a < 0 || b < 0 ? "Type times like 1:05." : a > bar.Length - SongPart.Shortest || b - a < SongPart.Shortest ? "The part has to be at least " + SongPart.Shortest + " seconds long, inside the song." : null;
        if (problem != null) { PartText(); Say(problem); return; }
        bar.From = a; bar.To = Math.Min(bar.Length, b); SavePart(); PartText(); Say("Saved.");
    }
    void StopPreview() { if (playing == null) return; preview.Stop(); preview.Close(); playButton.Content = "Listen"; playing = null; }
    void AddSong()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a song", Filter = SongFilter };
        if (d.ShowDialog(this) != true) return;
        try { cfg.song = Media.ImportSong(d.FileName); cfg.Save(); ShowSongs(); MatchSpeed(); } catch (Exception x) { Say(x.Message); }
    }
    void MatchSpeed()
    {
        string path = cfg.SongPath(); if (path == null) { Say("Add a song first."); return; }
        Say("Finding the beat..."); var chosen = cfg.Part(Path.GetFileName(path));
        ThreadPool.QueueUserWorkItem(delegate
        {
            double bpm = Media.DetectBpm(path, chosen);
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (cfg.SongPath() != path) return;
                if (bpm > 0) speed.Value = bpm;
                Say(bpm > 0 ? "Speed matched to the song." : "Couldn't find the beat. Set the speed yourself.");
            }));
        });
    }

    // ---- settings
    void BuildSettings(Panel sound, Panel look, Panel timing, CheckBox mute, CheckBox auto)
    {
        speed = AddSlider(sound, "Speed", 70, 170, cfg.bpm, v => v < 95 ? "Slow" : v < 130 ? "Medium" : "Fast", v => cfg.bpm = Math.Round(v));
        var match = Btn("Match speed to the song", "Quiet", MatchSpeed); match.HorizontalAlignment = HorizontalAlignment.Left; match.Height = 30; match.Margin = new Thickness(-8, 2, 0, 0); sound.Children.Add(match);
        AddSlider(look, "Size on the desktop", 0.6, 2, cfg.size, v => v < 0.9 ? "Small" : v < 1.4 ? "Medium" : "Large", v => cfg.size = Math.Round(v, 2));
        Func<double, string> percent = v => Math.Round(v * 100) + "%";                       // the same volume, on both the Music and Settings pages
        musicVolume = AddSlider(sound, "Volume", 0, 1, cfg.volume, percent, v => { cfg.volume = Math.Round(v, 2); preview.Volume = v; if (volume != null) volume.Value = v; });
        volume = AddSlider(look, "Volume", 0, 1, cfg.volume, percent, v => musicVolume.Value = v);
        mute.IsChecked = cfg.mute; OnSwitch(mute, delegate { cfg.mute = mute.IsChecked == true; Save(); });
        AddSlider(timing, "Stop by itself after", 5, 60, cfg.maxMinutes, v => Math.Round(v) + " minutes", v => cfg.maxMinutes = Math.Round(v));
        auto.IsChecked = cfg.auto; OnSwitch(auto, delegate { cfg.auto = auto.IsChecked == true; Save(); });
    }

    // ---- AI agents
    void BuildAgents(CheckBox auto, Panel box, Panel list)
    {
        Action fill = null; bool filling = false;
        fill = delegate
        {
            filling = true; list.Children.Clear();
            foreach (var agent in Agent.All().OrderBy(x => x.Found ? 0 : 1))
            {
                var a = agent; bool on = a.On, found = a.Found || on;
                var c = new CheckBox { Content = found ? a.Name : a.Name + " (not on this computer)", IsChecked = on, IsEnabled = found, Height = 34 }; if (!found) c.Opacity = 0.5;
                AutomationProperties.SetName(c, "Connect to " + a.Name);
                OnSwitch(c, delegate
                {
                    if (filling) return; bool want = c.IsChecked == true; string problem = a.Set(want);
                    if (problem != null) { filling = true; c.IsChecked = !want; filling = false; }
                    Say(problem ?? (want ? (a.Name + " is connected. " + (a.Note != "" ? a.Note : "Restart it if it's open.")) : a.Name + " is disconnected."));
                });
                list.Children.Add(c);
            }
            filling = false;
        };
        fill(); tabs[3].Checked += delegate { fill(); };
        Action show = delegate { box.IsEnabled = auto.IsChecked == true; box.Opacity = box.IsEnabled ? 1 : 0.4; }; show(); OnSwitch(auto, show);
    }
    void BuildCommands(TextBox start, Button copyStart, TextBox stop, Button copyStop)
    {
        start.Text = "\"" + Path.Combine(Config.Root, "start.cmd") + "\""; stop.Text = "\"" + Path.Combine(Config.Root, "stop.cmd") + "\"";
        Action<Button, TextBox> copy = (b, t) => b.Click += delegate
        {
            try { Clipboard.SetText(t.Text); Say("Copied."); } catch (System.Runtime.InteropServices.COMException) { Say("Another app is using the clipboard. Try again."); }
        };
        copy(copyStart, start); copy(copyStop, stop);
    }
    // Asked once, the first time the window opens: other apps' settings are only changed with a yes.
    public void Welcome()
    {
        if (cfg.asked) return; cfg.asked = true; cfg.Save();
        var ask = Agent.All().Where(a => a.Found && !a.On).ToArray(); if (ask.Length == 0) return;
        if (MessageBox.Show(this, "Play by itself while these are working?\n\n" + string.Join("\n", ask.Select(a => a.Name)) + "\n\nThis adds Waitzilla to their settings. You can change it any time in Settings.", "Waitzilla", MessageBoxButton.YesNo) == MessageBoxResult.Yes) Connect(ask);
    }
    void Connect(Agent[] ask)
    {
        var said = new List<string>(); var done = new List<Agent>();
        foreach (var a in ask) { string problem = a.Set(true); if (problem == null) done.Add(a); else said.Add(problem); }
        if (done.Count > 0) said.Insert(0, "Connected: " + string.Join(", ", done.Select(a => a.Name)) + ". Restart them if they're open.");
        said.AddRange(done.Where(a => a.Note != "").Select(a => a.Note)); Say(string.Join(" ", said));
    }

    void BuildApps(RadioButton every, RadioButton chosen, FrameworkElement box, Panel list)
    {
        Action fill = null;
        fill = delegate
        {
            var names = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase); names["claude"] = "Claude";
            foreach (var p in Process.GetProcesses())
                using (p) try { if (p.MainWindowTitle != "" && !NotApps.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase) && !p.ProcessName.StartsWith("Waitzilla")) names[p.ProcessName] = FullName(p); } catch (InvalidOperationException) { }
            names["claude"] = "Claude"; foreach (string a in cfg.apps) if (!names.ContainsKey(a)) names[a] = AppName(a);
            list.Children.Clear();
            foreach (var x in names.OrderBy(n => cfg.apps.Contains(n.Key, StringComparer.OrdinalIgnoreCase) ? 0 : 1).ThenBy(n => n.Value))
            {
                string id = x.Key; var c = new CheckBox { Content = x.Value, IsChecked = cfg.apps.Contains(id, StringComparer.OrdinalIgnoreCase), Height = 34 };
                AutomationProperties.SetName(c, "Show in " + x.Value);
                OnSwitch(c, delegate
                {
                    cfg.apps.RemoveAll(a => a.Equals(id, StringComparison.OrdinalIgnoreCase)); if (c.IsChecked == true) cfg.apps.Add(id);
                    Save(); if (cfg.apps.Count == 0) every.IsChecked = true;      // none chosen means every app
                });
                list.Children.Add(c);
            }
        };
        Action show = delegate { box.Visibility = chosen.IsChecked == true ? Visibility.Visible : Visibility.Collapsed; };
        chosen.IsChecked = cfg.apps.Count > 0; every.IsChecked = cfg.apps.Count == 0; fill(); show();
        every.Checked += delegate { cfg.apps.Clear(); Save(); show(); };
        chosen.Checked += delegate { if (cfg.apps.Count == 0) cfg.apps.Add("claude"); Save(); fill(); show(); };
        tabs[3].Checked += delegate { fill(); };                               // apps opened since then appear too
    }

    void BuildWord(CheckBox auto, Panel wordBox, TextBox word)
    {
        word.Text = cfg.trigger ?? ""; word.TextChanged += delegate { cfg.trigger = word.Text.Trim(); Save(); };
        Action show = delegate { wordBox.IsEnabled = auto.IsChecked == true; wordBox.Opacity = wordBox.IsEnabled ? 1 : 0.4; };
        show(); OnSwitch(auto, show);
    }
    // Windows' own helpers that own a window but aren't apps a person would pick.
    static readonly string[] NotApps = { "ApplicationFrameHost", "TextInputHost", "svchost", "ShellExperienceHost", "SearchHost", "SearchApp", "StartMenuExperienceHost", "SystemSettings", "LockApp", "conhost" };
    static string FullName(Process p)
    {
        if (p.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase)) return "File Explorer and desktop";
        try { string d = p.MainModule.FileVersionInfo.FileDescription; if (!string.IsNullOrWhiteSpace(d) && d.Length <= 40) return d.Trim(); }
        catch (System.ComponentModel.Win32Exception) { }                       // a protected program: fall back to its short name
        return AppName(p.ProcessName);
    }
    static string AppName(string process) { return process.Length == 0 ? process : char.ToUpper(process[0]) + process.Substring(1); }

    Slider AddSlider(Panel p, string name, double min, double max, double value, Func<double, string> show, Action<double> set)
    {
        var head = new DockPanel { Margin = new Thickness(0, p.Children.Count == 0 ? 4 : 14, 0, 4) }; var shown = Text(show(value), "Soft", false);
        DockPanel.SetDock(shown, Dock.Right); head.Children.Add(shown); head.Children.Add(Text(name, "Ink", true)); p.Children.Add(head);
        var s = new Slider { Minimum = min, Maximum = max, Value = value }; AutomationProperties.SetName(s, name);
        s.ValueChanged += delegate { shown.Text = show(s.Value); set(s.Value); Save(); };
        p.Children.Add(s); return s;
    }

    // ---- desktop
    void ToggleDancing()
    {
        StopPreview();
        try { if (dancing) Launcher.Stop(); else { cfg.Save(); Launcher.Start(); } } catch (Exception x) { Say(x.Message); return; }
        go.IsEnabled = false; var wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        wait.Tick += delegate { wait.Stop(); go.IsEnabled = true; }; wait.Start();
    }
    void ShowDancing(bool on)
    {
        if (on == dancing) return;
        dancing = on; go.Content = on ? "Stop" : "Show on my desktop";
        Say(on ? "Waitzilla is on your desktop" + (cfg.apps.Count == 0 ? "" : " in " + string.Join(", ", cfg.apps.Select(AppName))) + ". Changes you make here show there too." : "");
    }

    // Draws the window to a PNG without opening it.
    public void Snapshot(string path, string dance, double beat, int showTab)
    {
        const int W = 1100, H = 622;
        cfg.dance = dance; ready = false; ShowDance(true); tabs[showTab].IsChecked = true;
        var body = (FrameworkElement)Content; Content = null;
        var page = new Border { Background = Background, Child = body, Resources = Resources };
        System.Windows.Documents.TextElement.SetFontFamily(page, FontFamily); System.Windows.Documents.TextElement.SetFontSize(page, FontSize); System.Windows.Documents.TextElement.SetForeground(page, Foreground);
        page.Measure(new Size(W, H)); page.Arrange(new Rect(0, 0, W, H)); stage.Tick(beat * 60 / cfg.bpm, cfg.bpm); page.UpdateLayout();
        var b = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32); b.Render(page);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(path)) e.Save(s);
    }
}
