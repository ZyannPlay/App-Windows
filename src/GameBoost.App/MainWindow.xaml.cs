using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using GameBoost.Core.Display;
using GameBoost.Core.Models;
using GameBoost.Core.Services;
using Microsoft.Win32;

namespace GameBoost.App;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly StateBackup _backup;
    private readonly DisplayManager _display;
    private readonly GameSessionManager _sessions;
    private readonly DispatcherTimer _previewDebounce;
    private readonly DispatcherTimer _saveDebounce;
    private GlobalHotkey? _hotkey;
    private DisplaySettings? _watchedDisplay;
    private readonly Queue<string> _logLines = new();

    private static readonly KeyValuePair<PowerPlanMode, string>[] PowerPlans =
    {
        new(PowerPlanMode.NoChange, "No cambiar"),
        new(PowerPlanMode.HighPerformance, "Alto rendimiento"),
        new(PowerPlanMode.UltimatePerformance, "Máximo rendimiento (Ultimate)"),
    };

    public MainWindow()
    {
        InitializeComponent();
        Log.Written += OnLogWritten;
        LoadExistingLog();

        _settings = SettingsStore.Load();
        _backup = StateBackup.LoadOrCreate();
        _display = new DisplayManager(_backup);
        _sessions = new GameSessionManager(() => _settings.Profiles.ToList(), _backup, _display);
        _sessions.RecoverFromCrash();

        _sessions.SessionChanged += (profile, msg) => Dispatcher.BeginInvoke(() =>
        {
            StatusText.Text = msg;
            PlayButton.IsEnabled = true;
            UpdateQuickToggle();
        });
        _display.BoostChanged += _ => Dispatcher.BeginInvoke(UpdateQuickToggle);

        _previewDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        _previewDebounce.Tick += (_, _) => { _previewDebounce.Stop(); ApplyPreview(); };
        _saveDebounce = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _saveDebounce.Tick += (_, _) => { _saveDebounce.Stop(); Save(); };

        PowerPlanCombo.ItemsSource = PowerPlans;
        ProfileList.ItemsSource = new System.Collections.ObjectModel.ObservableCollection<GameProfile>(_settings.Profiles);
        if (_settings.Profiles.Count > 0) ProfileList.SelectedIndex = 0;
        UpdateEditorVisibility();

        AutoDetectToggle.IsChecked = _settings.StartWatcherOnLaunch;
        UpdateQuickToggle();
        CheckDisplayCapabilities();
    }

    private System.Collections.ObjectModel.ObservableCollection<GameProfile> Profiles =>
        (System.Collections.ObjectModel.ObservableCollection<GameProfile>)ProfileList.ItemsSource;

    private GameProfile? Selected => ProfileList.SelectedItem as GameProfile;

    // ---------- Ciclo de vida ----------

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        try
        {
            _hotkey = new GlobalHotkey(hwnd, _settings.ToggleHotkey, ToggleClarity);
            if (!_hotkey.IsRegistered)
                Log.Warn($"No se pudo registrar el atajo {_settings.ToggleHotkey} (¿lo usa otra app?)");
        }
        catch (Exception ex)
        {
            Log.Error($"Atajo inválido '{_settings.ToggleHotkey}'", ex);
        }
        UpdateQuickToggle();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_sessions.ActiveProfile is { } active &&
            MessageBox.Show($"{active.Name} sigue activo. Si cierras GameBoost se restaurará todo ahora.\n¿Cerrar?",
                "GameBoost", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            e.Cancel = true;
            return;
        }
        Save();
        _hotkey?.Dispose();
        _sessions.Dispose(); // restaura todo
        if (_display.IsBoostActive) _display.Restore();
        Log.Written -= OnLogWritten;
    }

    private void Save()
    {
        try
        {
            _settings.Profiles = Profiles.ToList();
            SettingsStore.Save(_settings);
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo guardar la configuración", ex);
        }
    }

    // ---------- Perfiles ----------

    private void OnAddProfile(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Elige el ejecutable del juego (o cancela para añadirlo a mano)",
            Filter = "Juegos (*.exe;*.lnk;*.url)|*.exe;*.lnk;*.url|Todos los archivos|*.*",
        };
        var profile = new GameProfile();
        if (dlg.ShowDialog(this) == true)
        {
            profile.ExecutablePath = dlg.FileName;
            profile.Name = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
        }
        Profiles.Add(profile);
        ProfileList.SelectedItem = profile;
        Save();
    }

    private void OnRemoveProfile(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } p) return;
        if (MessageBox.Show($"¿Eliminar '{p.Name}'?", "GameBoost", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Profiles.Remove(p);
        Save();
    }

    private void OnProfileSelected(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        PreviewToggle.IsChecked = false;
        if (_watchedDisplay is not null) _watchedDisplay.PropertyChanged -= OnDisplaySettingChanged;
        if (e.RemovedItems.Count > 0 && e.RemovedItems[0] is GameProfile old) Unwatch(old);

        Editor.DataContext = Selected;
        if (Selected is { } p)
        {
            _watchedDisplay = p.Display;
            _watchedDisplay.PropertyChanged += OnDisplaySettingChanged;
            Watch(p);
        }
        UpdateEditorVisibility();
        Save();
    }

    private void Watch(GameProfile p)
    {
        p.PropertyChanged += OnAnyChange;
        p.Optimization.PropertyChanged += OnAnyChange;
        p.Display.PropertyChanged += OnAnyChange;
    }

    private void Unwatch(GameProfile p)
    {
        p.PropertyChanged -= OnAnyChange;
        p.Optimization.PropertyChanged -= OnAnyChange;
        p.Display.PropertyChanged -= OnAnyChange;
    }

    private void OnAnyChange(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameProfile.Name)) ProfileList.Items.Refresh();
        _saveDebounce.Stop();
        _saveDebounce.Start();
    }

    private void UpdateEditorVisibility()
    {
        var has = Selected is not null;
        Editor.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
        EmptyHint.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnBrowseExe(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } p) return;
        var dlg = new OpenFileDialog { Filter = "Juegos (*.exe;*.lnk;*.url)|*.exe;*.lnk;*.url|Todos los archivos|*.*" };
        if (dlg.ShowDialog(this) == true)
        {
            p.ExecutablePath = dlg.FileName;
            if (p.Name == "Nuevo juego") p.Name = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
        }
    }

    // ---------- Jugar ----------

    private void OnPlay(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } p) return;
        PreviewToggle.IsChecked = false;
        Save();
        try
        {
            PlayButton.IsEnabled = false;
            _sessions.Launch(p);
            StatusText.Text = $"Lanzando {p.Name}…";
        }
        catch (Exception ex)
        {
            PlayButton.IsEnabled = true;
            MessageBox.Show(ex.Message, "No se pudo lanzar el juego", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnRestoreAll(object sender, RoutedEventArgs e)
    {
        PreviewToggle.IsChecked = false;
        _sessions.EndSession("Restaurar todo");
        if (_display.IsBoostActive) _display.Restore();
        StatusText.Text = "Todo restaurado";
        PlayButton.IsEnabled = true;
    }

    private void OnAutoDetectChanged(object sender, RoutedEventArgs e)
    {
        var on = AutoDetectToggle.IsChecked == true;
        _settings.StartWatcherOnLaunch = on;
        if (on) _sessions.StartWatching(); else _sessions.StopWatching();
        Save();
    }

    // ---------- Pantalla ----------

    private void OnDarkPreset(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } p) return;
        p.Display.ApplyDarkAreasPreset();
        p.Display.Enabled = true;
    }

    private void OnNeutralPreset(object sender, RoutedEventArgs e) => Selected?.Display.ResetToNeutral();

    private void OnPreviewChanged(object sender, RoutedEventArgs e)
    {
        if (PreviewToggle.IsChecked == true) ApplyPreview();
        else if (_sessions.ActiveProfile is null && _display.IsBoostActive) _display.Restore();
    }

    private void OnDisplaySettingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (PreviewToggle.IsChecked == true)
        {
            _previewDebounce.Stop();
            _previewDebounce.Start();
        }
    }

    private void ApplyPreview()
    {
        if (Selected is not { } p) return;
        ShowDisplayResult(_display.Apply(p.Display));
    }

    /// <summary>Atajo global: alterna la claridad aunque estés dentro del juego.</summary>
    private void ToggleClarity()
    {
        if (_display.IsBoostActive)
        {
            _display.Restore();
            StatusText.Text = "Claridad de pantalla desactivada";
            return;
        }
        var settings = _sessions.ActiveProfile?.Display is { Enabled: true } d ? d : _settings.QuickDisplay;
        ShowDisplayResult(_display.Apply(settings));
        StatusText.Text = "Claridad de pantalla activada";
    }

    private void OnQuickClarity(object sender, RoutedEventArgs e)
    {
        ToggleClarity();
        UpdateQuickToggle();
    }

    private void UpdateQuickToggle()
    {
        QuickClarityToggle.IsChecked = _display.IsBoostActive;
        QuickClarityToggle.Content = (_display.IsBoostActive ? "☀ Claridad: ON" : "☀ Claridad: OFF") +
                                     $"  ({_settings.ToggleHotkey})";
    }

    private void ShowDisplayResult(DisplayManager.ApplyResult r)
    {
        var problem = !r.GammaOk || !r.VibranceOk;
        DisplayWarning.Text = problem ? r.Message : "";
        DisplayWarning.Visibility = problem ? Visibility.Visible : Visibility.Collapsed;
        ExtendGammaButton.Visibility = !r.GammaOk && !GammaRangeRegistry.IsExtended()
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CheckDisplayCapabilities()
    {
        Log.Info(NvidiaVibrance.IsAvailable
            ? "GPU NVIDIA detectada: vibración digital disponible"
            : "NVAPI no disponible: la vibración digital no funcionará");
        Log.Info(GammaRangeRegistry.IsExtended()
            ? "Rango de gamma ampliado: activo"
            : "Rango de gamma de Windows: por defecto (limitado)");
    }

    private void OnExtendGamma(object sender, RoutedEventArgs e)
    {
        if (GammaRangeRegistry.RequestExtend())
            MessageBox.Show("Listo. Cierra sesión en Windows (o reinicia) para que el cambio tenga efecto.", "GameBoost");
    }

    // ---------- Log ----------

    private void LoadExistingLog()
    {
        try
        {
            if (!System.IO.File.Exists(Log.FilePath)) return;
            foreach (var line in System.IO.File.ReadLines(Log.FilePath).TakeLast(50)) _logLines.Enqueue(line);
            LogBox.Text = string.Join(Environment.NewLine, _logLines);
        }
        catch { }
    }

    private void OnLogWritten(string line) => Dispatcher.BeginInvoke(() =>
    {
        _logLines.Enqueue(line);
        while (_logLines.Count > 200) _logLines.Dequeue();
        LogBox.Text = string.Join(Environment.NewLine, _logLines);
        LogBox.ScrollToEnd();
    });

    private void OnOpenDataFolder(object sender, RoutedEventArgs e)
    {
        System.IO.Directory.CreateDirectory(AppPaths.DataDir);
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.DataDir) { UseShellExecute = true });
    }
}
