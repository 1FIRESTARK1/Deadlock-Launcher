using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace DeadlockLauncher
{
    // ── InfoRow ──────────────────────────────────────────────────────────────
    public class InfoRow : UserControl
    {
        public static readonly DependencyProperty LabelProperty =
            DependencyProperty.Register(nameof(Label), typeof(string), typeof(InfoRow));
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(string), typeof(InfoRow));
        public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
        public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public InfoRow()
        {
            var g = new Grid { Margin = new Thickness(0,0,0,8) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var l = new TextBlock { FontSize = 13 };
            l.SetResourceReference(ForegroundProperty, "TextMutedBrush");
            l.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(Label)) { Source = this });
            var v = new TextBlock { FontSize = 13 };
            v.SetResourceReference(ForegroundProperty, "TextMutedBrush");
            v.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(Value)) { Source = this });
            Grid.SetColumn(v, 1);
            g.Children.Add(l); g.Children.Add(v);
            Content = g;
        }
    }

    // ── NewsItem ─────────────────────────────────────────────────────────────
    public class NewsItem
    {
        public string Tag     { get; set; } = "";
        public string TagType { get; set; } = "patch";
        public string Title   { get; set; } = "";
        public string Body    { get; set; } = "";
        public string Full    { get; set; } = "";
        public string Date    { get; set; } = "";
        public string Url     { get; set; } = "";
        public Brush TagBg => TagType == "launcher"
            ? new SolidColorBrush(Color.FromArgb(55,30,180,80))
            : new SolidColorBrush(Color.FromArgb(55,255,100,20));
        public Brush TagFg => TagType == "launcher"
            ? new SolidColorBrush(Color.FromArgb(255,80,220,120))
            : new SolidColorBrush(Color.FromArgb(255,255,170,100));
    }

    // ── L10n ─────────────────────────────────────────────────────────────────
    static class L
    {
        static bool _ru = true;
        public static void Set(string lang) => _ru = lang != "en";
        public static string Ready       => _ru ? "Игра готова к запуску" : "Game is ready";
        public static string Launched    => _ru ? "Игра запущена…"        : "Game launched…";
        public static string Saved       => _ru ? "Настройки сохранены"   : "Settings saved";
        public static string NavGame     => _ru ? "Игра"       : "Game";
        public static string NavNews     => _ru ? "Новости"    : "News";
        public static string NavSettings => _ru ? "Настройки"  : "Settings";
        public static string Play        => _ru ? "ИГРАТЬ"     : "PLAY";
        public static string PathBtn     => _ru ? "Путь к игре"  : "Game Path";
        public static string NewsTitle   => _ru ? "Новости"     : "News";
        public static string NewsSub     => _ru ? "Патчноуты, анонсы и обновления" : "Patch notes and announcements";
        public static string FAll        => _ru ? "Все"     : "All";
        public static string FPatch      => _ru ? "Патчи"   : "Patches";
        public static string FLauncher   => _ru ? "Лаунчер" : "Launcher";
        public static string Refresh     => _ru ? "⟳  Обновить" : "⟳  Refresh";
        public static string STitle      => _ru ? "Настройки"  : "Settings";
        public static string SSub        => _ru ? "Параметры лаунчера и запуска игры" : "Launcher and game settings";
        public static string LaunchSec   => _ru ? "Запуск игры" : "Game Launch";
        public static string PathLbl     => _ru ? "Путь к deadlock.exe" : "Path to deadlock.exe";
        public static string Browse      => _ru ? "Обзор…"  : "Browse…";
        public static string AutoFind    => _ru ? "Найти"   : "Detect";
        public static string ArgsLbl     => _ru ? "Аргументы запуска" : "Launch arguments";
        public static string Save        => _ru ? "Сохранить" : "Save";
        public static string LangSec     => _ru ? "Язык интерфейса" : "Interface Language";
        public static string AboutSec    => _ru ? "О программе"     : "About";
        public static string Step(int i) => _ru
            ? new[]{"Инициализация…","Загрузка ресурсов…","Проверка файлов…","Готово!"}[i]
            : new[]{"Initializing…","Loading resources…","Checking files…","Ready!"}[i];
        public static string LoadingNews => _ru ? "Загрузка из Steam…" : "Loading from Steam…";
        public static string NoPath      => _ru
            ? "Путь к игре не задан или файл не найден.\nПерейди в Настройки."
            : "Game path not set or file not found.\nGo to Settings.";
        public static string FoundOk(string p) => _ru ? $"Найдено:\n{p}" : $"Found:\n{p}";
        public static string NotFound    => _ru
            ? "Игра не найдена.\nУкажи путь вручную в Настройках."
            : "Game not found.\nSet the path manually in Settings.";
        public static string PatchTag    => _ru ? "ПАТЧ"    : "PATCH";
        public static string LaunchTag   => _ru ? "ЛАУНЧЕР" : "LAUNCHER";
    }

    // ── MainWindow ───────────────────────────────────────────────────────────
    public partial class MainWindow : Window
    {
        readonly LauncherConfig _cfg;
        readonly ObservableCollection<NewsItem> _all      = new();
        readonly ObservableCollection<NewsItem> _filtered = new();
        string _filter = "all";
        static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(12) };

        public MainWindow()
        {
            InitializeComponent();
            _cfg = LauncherConfig.Load();
            if (!string.IsNullOrEmpty(_cfg.Language)) L.Set(_cfg.Language);
            ApplyLang();
            NewsList.ItemsSource = _filtered;
            PathBox.Text = _cfg.GameExePath;
            ArgsBox.Text = _cfg.LaunchArgs;
            LoadLocalNews();
            ApplyFilter("all");
        }

        async void Window_Loaded(object s, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_cfg.Language))
            {
                var lw = new LanguageWindow { Owner = this };
                if (lw.ShowDialog() == true)
                {
                    _cfg.Language = lw.SelectedLang;
                    _cfg.Save();
                    L.Set(_cfg.Language);
                    ApplyLang();
                }
                else { _cfg.Language = "ru"; _cfg.Save(); }
            }
            await RunLoading();
            LoadingOverlay.Visibility = Visibility.Collapsed;
            FadeIn(LogoImage,   0);
            FadeIn(TxtGameDesc, 250);
            FadeIn(BtnPanel,    500);
            _ = FetchSteamNewsAsync();
        }

        async Task RunLoading()
        {
            for (int i = 0; i < 4; i++)
            {
                LoadingText.Text = L.Step(i);
                double w = 280.0 * (i + 1) / 4;
                var a = new DoubleAnimation(ProgressFill.Width, w, TimeSpan.FromMilliseconds(320))
                    { EasingFunction = new CubicEase() };
                ProgressFill.BeginAnimation(WidthProperty, a);
                await Task.Delay(400);
            }
            await Task.Delay(150);
        }

        void FadeIn(UIElement el, int ms)
        {
            el.Opacity = 0;
            var t = new System.Windows.Threading.DispatcherTimer
                { Interval = TimeSpan.FromMilliseconds(Math.Max(1, ms)) };
            t.Tick += (_, _) =>
            {
                t.Stop();
                el.BeginAnimation(OpacityProperty,
                    new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(600))
                    { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            };
            t.Start();
        }

        void ApplyLang()
        {
            StatusLabel.Text      = L.Ready;
            TxtNavGame.Text       = L.NavGame;
            TxtNavNews.Text       = L.NavNews;
            TxtNavSettings.Text   = L.NavSettings;
            TxtPlayBtn.Text       = L.Play;
            TxtPathBtn.Text       = L.PathBtn;
            TxtNewsTitle.Text     = L.NewsTitle;
            TxtNewsSub.Text       = L.NewsSub;
            TxtFAll.Text          = L.FAll;
            TxtFPatch.Text        = L.FPatch;
            TxtFLauncher.Text     = L.FLauncher;
            TxtRefresh.Text       = L.Refresh;
            TxtSettingsTitle.Text = L.STitle;
            TxtSettingsSub.Text   = L.SSub;
            TxtLaunchSec.Text     = L.LaunchSec;
            TxtPathLbl.Text       = L.PathLbl;
            TxtBrowse.Text        = L.Browse;
            TxtAutoFind.Text      = L.AutoFind;
            TxtArgsLbl.Text       = L.ArgsLbl;
            TxtSave.Text          = L.Save;
            TxtLangSec.Text       = L.LangSec;
            TxtAboutSec.Text      = L.AboutSec;
        }

        void BtnLangRu_Click(object s, RoutedEventArgs e)
        { _cfg.Language="ru"; _cfg.Save(); L.Set("ru"); ApplyLang(); ReloadNews(); }
        void BtnLangEn_Click(object s, RoutedEventArgs e)
        { _cfg.Language="en"; _cfg.Save(); L.Set("en"); ApplyLang(); ReloadNews(); }

        void ShowView(UIElement v)
        {
            ViewGame.Visibility=ViewNews.Visibility=ViewSettings.Visibility=Visibility.Collapsed;
            v.Visibility=Visibility.Visible;
        }
        void SetNav(Button active)
        {
            BtnGame.Style=BtnNews.Style=(Style)FindResource("NavButton");
            BtnSettings.Style=(Style)FindResource("BottomNavButton");
            if(active==BtnGame||active==BtnNews) active.Style=(Style)FindResource("NavButtonActive");
        }
        void BtnGame_Click(object s, RoutedEventArgs e)      { ShowView(ViewGame);     SetNav(BtnGame); }
        void BtnNews_Click(object s, RoutedEventArgs e)      { ShowView(ViewNews);     SetNav(BtnNews); }
        void BtnSettings_Click(object s, RoutedEventArgs e)  { ShowView(ViewSettings); SetNav(BtnSettings); }
        void BtnGoSettings_Click(object s, RoutedEventArgs e){ ShowView(ViewSettings); SetNav(BtnSettings); }

        void BtnPlay_Click(object s, RoutedEventArgs e)
        {
            var exe = _cfg.GameExePath;
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
            { MessageBox.Show(L.NoPath,"Deadlock Launcher",MessageBoxButton.OK,MessageBoxImage.Warning); return; }
            try
            {
                Process.Start(new ProcessStartInfo(exe)
                { Arguments=_cfg.LaunchArgs, WorkingDirectory=Path.GetDirectoryName(exe)!, UseShellExecute=true });
                StatusLabel.Text = L.Launched;
            }
            catch(Exception ex){ MessageBox.Show($"Ошибка: {ex.Message}","Ошибка",MessageBoxButton.OK,MessageBoxImage.Error); }
        }

        void BtnBrowse_Click(object s, RoutedEventArgs e)
        {
            var d=new OpenFileDialog{Title="Выберите deadlock.exe",Filter="Exe|*.exe|Все файлы|*.*"};
            if(d.ShowDialog()==true) PathBox.Text=d.FileName;
        }

        void BtnAutoFind_Click(object s, RoutedEventArgs e)
        {
            var f=FindDeadlock();
            if(f!=null){ PathBox.Text=f; MessageBox.Show(L.FoundOk(f),"Deadlock Launcher",MessageBoxButton.OK,MessageBoxImage.Information); }
            else MessageBox.Show(L.NotFound,"Deadlock Launcher",MessageBoxButton.OK,MessageBoxImage.Warning);
        }

        static string? FindDeadlock()
        {
            var roots=new List<string>();
            try
            {
                using var k=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam")
                           ??Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Valve\Steam");
                if(k?.GetValue("InstallPath") is string rp) roots.Add(rp);
            }catch{}
            foreach(var d in DriveInfo.GetDrives().Where(x=>x.IsReady))
            {
                roots.Add(Path.Combine(d.RootDirectory.FullName,"Program Files (x86)","Steam"));
                roots.Add(Path.Combine(d.RootDirectory.FullName,"Program Files","Steam"));
                roots.Add(Path.Combine(d.RootDirectory.FullName,"Steam"));
            }
            var libs=new List<string>();
            foreach(var root in roots.Distinct())
            {
                libs.Add(root);
                var vdf=Path.Combine(root,"steamapps","libraryfolders.vdf");
                if(!File.Exists(vdf)) continue;
                foreach(var line in File.ReadAllLines(vdf))
                {
                    if(!line.Trim().StartsWith("\"path\"")) continue;
                    var p=line.Trim().Split('"');
                    if(p.Length>=4) libs.Add(p[3].Replace("\\\\","\\"));
                }
            }
            foreach(var lib in libs.Distinct())
            {
                var c1=Path.Combine(lib,"steamapps","common","Deadlock","game","bin","win64","deadlock.exe");
                if(File.Exists(c1)) return c1;
                var c2=Path.Combine(lib,"steamapps","common","Deadlock","deadlock.exe");
                if(File.Exists(c2)) return c2;
            }
            return null;
        }

        void BtnSave_Click(object s, RoutedEventArgs e)
        {
            _cfg.GameExePath=PathBox.Text.Trim();
            _cfg.LaunchArgs=ArgsBox.Text.Trim();
            _cfg.Save();
            StatusLabel.Text=L.Saved;
            MessageBox.Show(L.Saved+".","Deadlock Launcher",MessageBoxButton.OK,MessageBoxImage.Information);
        }

        void LoadLocalNews()
        {
            var steam=_all.Where(n=>n.TagType=="steam").ToList();
            _all.Clear();
            _all.Add(new NewsItem{Tag=L.PatchTag,TagType="patch",Title="Update 29-12-2025",Date="29 Dec 2025",
                Body="Балансировка Bebop, Grey Talon, Holliday, Ivy, Kelvin. Исправления предметов.",
                Full="ГЕРОИ\n\nBebop\n• Stamina: 2→3\n• HP/boon +46→+52\n\nGrey Talon\n• Rain of Arrows cd: 35s→30s\n\nПРЕДМЕТЫ\n• Berserker: до 8 стаков"});
            _all.Add(new NewsItem{Tag=L.PatchTag,TagType="patch",Title="Update 21-11-2025",Date="21 Nov 2025",
                Body="Новый герой Sinclair, новые предметы, изменения карты.",
                Full="НОВЫЙ ГЕРОЙ\n\nSinclair — Иллюзионист\n• Vexing Bolt\n• Rabbit Hex\n• Spectral Assistant\n• The Amazing Sinclair\n\nНОВЫЕ ПРЕДМЕТЫ\n• Titanfall Medallion\n• Improved Reach"});
            _all.Add(new NewsItem{Tag=L.LaunchTag,TagType="launcher",Title="Launcher v0.3",Date="20 Apr 2026",
                Body="Анимация загрузки, автопоиск, фильтры, выбор языка, Steam-новости.",
                Full="v0.3\n\n• Сплэш-экран с прогресс-баром\n• Fade-in логотипа\n• Автопоиск deadlock.exe\n• Фильтры новостей\n• Steam API\n• Выбор языка RU/EN"});
            _all.Add(new NewsItem{Tag=L.LaunchTag,TagType="launcher",Title="Launcher v0.1",Date="20 Apr 2026",
                Body="Первый выпуск: главный экран, кнопка Играть, боковое меню.",
                Full="v0.1\n\n• Главный экран\n• Кнопка Играть\n• Боковая панель\n• Настройки пути\n• Кастомное окно"});
            foreach(var sn in steam) _all.Add(sn);
        }

        void ReloadNews(){ LoadLocalNews(); ApplyFilter(_filter); }

        async Task FetchSteamNewsAsync()
        {
            try
            {
                Dispatcher.Invoke(()=>{ NewsLoading.Text=L.LoadingNews; NewsLoading.Visibility=Visibility.Visible; });
                const string url="https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=1422450&count=6&maxlength=280&format=json";
                var json=await _http.GetStringAsync(url);
                using var doc=JsonDocument.Parse(json);
                foreach(var item in doc.RootElement.GetProperty("appnews").GetProperty("newsitems").EnumerateArray())
                {
                    var title=item.GetProperty("title").GetString()??"";
                    var body=item.GetProperty("contents").GetString()??"";
                    var link=item.GetProperty("url").GetString()??"";
                    var date=DateTimeOffset.FromUnixTimeSeconds(item.GetProperty("date").GetInt64()).LocalDateTime.ToString("dd MMM yyyy");
                    body=System.Text.RegularExpressions.Regex.Replace(body,@"\[.*?\]","").Trim();
                    if(body.Length>200) body=body[..200]+"…";
                    Dispatcher.Invoke(()=>_all.Add(new NewsItem{Tag="STEAM",TagType="steam",Title=title,Body=body,Full=body,Date=date,Url=link}));
                }
                Dispatcher.Invoke(()=>{ NewsLoading.Visibility=Visibility.Collapsed; ApplyFilter(_filter); });
            }
            catch{ Dispatcher.Invoke(()=>NewsLoading.Visibility=Visibility.Collapsed); }
        }

        void ApplyFilter(string f)
        {
            _filter=f; _filtered.Clear();
            var src=f switch{"patch"=>_all.Where(n=>n.TagType is "patch" or "steam"),"launcher"=>_all.Where(n=>n.TagType=="launcher"),_=>_all.AsEnumerable()};
            foreach(var n in src) _filtered.Add(n);
            FAll.Style=(Style)FindResource(f=="all"?"FilterButtonActive":"FilterButton");
            FPatch.Style=(Style)FindResource(f=="patch"?"FilterButtonActive":"FilterButton");
            FLauncher.Style=(Style)FindResource(f=="launcher"?"FilterButtonActive":"FilterButton");
        }
        void FAll_Click(object s, RoutedEventArgs e)      => ApplyFilter("all");
        void FPatch_Click(object s, RoutedEventArgs e)    => ApplyFilter("patch");
        void FLauncher_Click(object s, RoutedEventArgs e) => ApplyFilter("launcher");
        void BtnRefresh_Click(object s, RoutedEventArgs e){ ReloadNews(); _=FetchSteamNewsAsync(); }

        void NewsCard_Click(object s, MouseButtonEventArgs e)
        {
            if(s is FrameworkElement fe && fe.DataContext is NewsItem item)
            {
                if(item.TagType=="steam"&&!string.IsNullOrEmpty(item.Url))
                { Process.Start(new ProcessStartInfo(item.Url){UseShellExecute=true}); return; }
                var w=new Window{Title=item.Title,Width=700,Height=560,
                    WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,
                    Background=new SolidColorBrush(Color.FromRgb(14,17,20)),WindowStyle=WindowStyle.ToolWindow};
                var sv=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
                var sp=new StackPanel{Margin=new Thickness(36,32,36,36)};
                var tb=new Border{CornerRadius=new CornerRadius(999),Background=item.TagBg,HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,0,0,14)};
                tb.Child=new TextBlock{Text=item.Tag,Foreground=item.TagFg,FontSize=10,FontWeight=FontWeights.Bold};
                sp.Children.Add(tb);
                sp.Children.Add(new TextBlock{Text=item.Title,Foreground=Brushes.White,FontSize=20,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)});
                sp.Children.Add(new TextBlock{Text=item.Date,Foreground=new SolidColorBrush(Color.FromRgb(100,120,140)),FontSize=12,Margin=new Thickness(0,0,0,20)});
                sp.Children.Add(new Border{Height=1,Background=new SolidColorBrush(Color.FromArgb(30,255,255,255)),Margin=new Thickness(0,0,0,20)});
                sp.Children.Add(new TextBlock{Text=item.Full,Foreground=new SolidColorBrush(Color.FromRgb(185,195,210)),FontSize=13,LineHeight=22,TextWrapping=TextWrapping.Wrap});
                sv.Content=sp; w.Content=sv; w.ShowDialog();
            }
        }

        void TopBar_MouseDown(object s, MouseButtonEventArgs e)
        { if(e.LeftButton==MouseButtonState.Pressed) DragMove(); }
        void BtnMinimize_Click(object s, RoutedEventArgs e) => WindowState=WindowState.Minimized;
        void BtnClose_Click(object s, RoutedEventArgs e)    => Close();
    }
}
