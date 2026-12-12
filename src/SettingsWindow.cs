using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace CodexUsageOverlay
{
    public sealed class SettingsWindow : Window
    {
        readonly string project;
        readonly OverlaySettings original;
        readonly ComboBox theme, preset, imageMode, placement, displayMode;
        readonly TextBox width, height, five, week, high, medium, low, background, text, x, bottom;
        readonly TextBlock message, startupStatus, imageName;
        readonly CheckBox startup, automaticColours;
        readonly TabControl tabs;
        readonly StackPanel dimensions;
        readonly Image previewImage;
        readonly TextBlock previewSymbol;
        readonly OverlaySurface sample;
        readonly TextBlock sampleLabel, imageNote;
        readonly QuotaView sampleUsage;
        readonly WindowBackdrop backdrop;
        string imagePath, chosenName;
        bool saved, ready;
        public event Action<OverlaySettings> PreviewRequested, Saved;
        public event Action RepositionRequested;
        public SettingsWindow(string root, OverlaySettings settings, string section = "Appearance")
        {
            project = root; original = settings.Copy(); imagePath = settings.ImagePath;
            Title = "Usage Overlay Settings"; Width = 516; Height = 554; MinWidth = 452; MinHeight = 422;
            MaxHeight = Math.Max(440, SystemParameters.WorkArea.Height - 40); WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WidgetAppearance.Install(this, Palette.Resolve(new OverlaySettings { Theme = settings.Theme }));
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); layout.RowDefinitions.Add(new RowDefinition());
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            // Windows already provides the resizable frame, caption and rounded corners.
            var frame = new Border { Padding = new Thickness(20, 16, 20, 18), Child = layout };
            frame.SetResourceReference(Border.BackgroundProperty, "GlassSurface"); Content = frame;

            var example = new QuotaSnapshot();
            example.FiveHour.RemainingPercent = 83; example.Weekly.RemainingPercent = 40;
            sampleUsage = new QuotaView { State = DisplayState.Current, Current = example };
            sample = new OverlaySurface(root, false);
            AutomationProperties.SetAutomationId(sample, "WidgetSample");
            var stage = new Grid { Margin = new Thickness(4, 0, 4, 16), MinHeight = 58 };
            stage.ColumnDefinitions.Add(new ColumnDefinition());
            stage.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var heading = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            heading.Children.Add(new TextBlock { Text = "Preview", FontSize = 19, FontWeight = FontWeights.SemiBold });
            sampleLabel = Hint("Sample values"); sampleLabel.Margin = new Thickness(0, 2, 0, 0);
            heading.Children.Add(sampleLabel); stage.Children.Add(heading);
            var sampleBox = new Viewbox { StretchDirection = StretchDirection.DownOnly, MaxHeight = 94, Child = sample };
            Grid.SetColumn(sampleBox, 1); stage.Children.Add(sampleBox); layout.Children.Add(stage);

            tabs = new TabControl { Padding = new Thickness(16, 9, 12, 9) };
            System.Windows.Automation.AutomationProperties.SetAutomationId(tabs, "SettingsSections"); Grid.SetRow(tabs, 1); layout.Children.Add(tabs);

            var appearance = Page("Appearance");
            theme = Choice(appearance, "Card theme", new[] { "System", "Light", "Dark" }, settings.Theme);
            theme.SelectionChanged += delegate { ApplyTheme(Palette.Resolve(new OverlaySettings { Theme = (string)theme.SelectedItem })); };
            var themeHint = Hint("System follows your Windows theme.");
            appearance.Children.Add(themeHint);
            theme.SelectionChanged += delegate { themeHint.Visibility = (string)theme.SelectedItem == "System" ? Visibility.Visible : Visibility.Collapsed; };
            themeHint.Visibility = settings.Theme == "System" ? Visibility.Visible : Visibility.Collapsed;
            Divider(appearance);
            automaticColours = Switch(appearance, "Automatic ring colours", settings.AutomaticRingColours);
            var thresholds = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 6) };
            appearance.Children.Add(thresholds);
            var fixedColours = Hint("Choose a separate colour for each ring below."); appearance.Children.Add(fixedColours);
            var colours = new StackPanel(); var automaticPalette = new StackPanel(); var manualPalette = new StackPanel(); colours.Children.Add(automaticPalette); colours.Children.Add(manualPalette);
            high = Colour(automaticPalette, "70–100% remaining", settings.HighRemainingColor, false); medium = Colour(automaticPalette, "30–69% remaining", settings.MediumRemainingColor, false); low = Colour(automaticPalette, "Below 30%", settings.LowRemainingColor, false);
            five = Colour(manualPalette, "Five-hour ring", settings.FiveHourColor, false); week = Colour(manualPalette, "Weekly ring", settings.WeeklyColor, false);
            Swatch(thresholds, high, "70–100%"); Swatch(thresholds, medium, "30–69%"); Swatch(thresholds, low, "Below 30%");
            Action updatePalette = delegate
            {
                bool auto = automaticColours.IsChecked == true;
                thresholds.Visibility = automaticPalette.Visibility = auto ? Visibility.Visible : Visibility.Collapsed;
                fixedColours.Visibility = manualPalette.Visibility = auto ? Visibility.Collapsed : Visibility.Visible;
                UpdateSample();
            };
            automaticColours.Checked += delegate { updatePalette(); }; automaticColours.Unchecked += delegate { updatePalette(); }; updatePalette();
            background = Colour(colours, "Background", settings.BackgroundColor, true); text = Colour(colours, "Text", settings.TextColor, true);
            appearance.Children.Add(new Expander { Header = "Custom colours", Content = colours, Margin = new Thickness(0, 4, 0, 0) });
            Divider(appearance);
            startup = Switch(appearance, "Start at Windows sign-in", false);
            startupStatus = Hint(""); appearance.Children.Add(startupStatus);

            var imagePage = Page("Image");
            imageMode = Choice(imagePage, "Widget image", new[] { "Cat", "Custom", "Built-in", "None" }, settings.ImageMode);
            Divider(imagePage);
            previewImage = new Image { Width = 96, Height = 72, Stretch = Stretch.Uniform };
            previewSymbol = new TextBlock { Text = "✦", FontSize = 38, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
            var imageTile = new Grid(); imageTile.Children.Add(previewImage); imageTile.Children.Add(previewSymbol);
            var imageHeader = new Grid { Margin = new Thickness(0, 6, 0, 5) };
            imageHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); imageHeader.ColumnDefinitions.Add(new ColumnDefinition());
            var imageBackdrop = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(10, 9, 10, 9), Child = imageTile, Margin = new Thickness(0, 0, 18, 0) };
            imageBackdrop.SetResourceReference(Border.BackgroundProperty, "Hover"); imageHeader.Children.Add(imageBackdrop);
            var imageActions = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            imageName = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            imageActions.Children.Add(imageName);
            var choose = Button("Choose an image…"); choose.HorizontalAlignment = HorizontalAlignment.Left; choose.Margin = new Thickness(0, 9, 0, 0);
            AutomationProperties.SetAutomationId(choose, "ChooseImageButton"); imageActions.Children.Add(choose);
            Grid.SetColumn(imageActions, 1); imageHeader.Children.Add(imageActions); imagePage.Children.Add(imageHeader);
            imageNote = Hint(""); imagePage.Children.Add(imageNote);
            Divider(imagePage);
            imagePage.Children.Add(new TextBlock { Text = "300 × 200 px recommended", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
            imagePage.Children.Add(Hint("Use a transparent PNG for a clean edge. JPEG and ICO also work.\nUp to 4096 × 4096 px and 10 MB. Images scale to fit."));
            choose.Click += delegate
            {
                var dialog = new OpenFileDialog { Title = "Choose your card image", Filter = "Images|*.png;*.jpg;*.jpeg;*.ico", CheckFileExists = true };
                if (dialog.ShowDialog(this) != true) return;
                try
                {
                    imagePath = SettingsStore.ImportImage(project, dialog.FileName); chosenName = Path.GetFileName(dialog.FileName);
                    if ((string)imageMode.SelectedItem == "Custom") UpdateImage(); else imageMode.SelectedItem = "Custom";
                    Status("Image selected. Save to keep it.", false);
                }
                catch { Status("Choose a valid image up to 10 MB and 4096 × 4096 pixels.", true); }
            };

            var position = Page("Position");
            placement = Choice(position, "Position", new[] { "Title bar", "Floating card" }, settings.Position);
            var titleOptions = new StackPanel(); var floating = new StackPanel();
            position.Children.Add(titleOptions); position.Children.Add(floating);
            displayMode = Choice(titleOptions, "Title bar display", new[] { "Automatic", "Always expanded", "Always compact" }, settings.DisplayMode);
            var guidance = Hint(""); titleOptions.Children.Add(guidance);
            Divider(titleOptions);
            titleOptions.Children.Add(new TextBlock { Text = "When space gets tight", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
            titleOptions.Children.Add(Hint("Click the compact icon to see both allowances. Open Settings with the gear in the details panel."));
            preset = Choice(floating, "Floating card size", new[] { "Slim", "Readable", "Custom" }, settings.SizePreset);
            dimensions = new StackPanel(); width = Field(dimensions, "Width", settings.WidthDip); height = Field(dimensions, "Height", settings.HeightDip); floating.Children.Add(dimensions);
            dimensions.Children.Add(Hint("Width 36–120   ·   Height 128–320   ·   Logical pixels"));
            floating.Children.Add(Hint("Save and move to drag the card. Release to keep its new position."));
            var offsets = new StackPanel(); x = Field(offsets, "From left", settings.OffsetXDip); bottom = Field(offsets, "Gap from bottom", settings.OffsetBottomDip);
            var fine = new Expander { Header = "Exact position", Content = offsets, Margin = new Thickness(0, 4, 0, 4) };
            floating.Children.Add(fine);
            Divider(floating);
            var commands = new WrapPanel { Margin = new Thickness(0, 4, 0, 2) };
            var move = Button("Save & move card"); move.Margin = new Thickness(0, 0, 8, 0); commands.Children.Add(move);
            var reset = Button("Reset position"); commands.Children.Add(reset); floating.Children.Add(commands);
            floating.Children.Add(Hint("Reset returns the widget to the title bar."));
            move.Click += delegate { if (Commit() && RepositionRequested != null) RepositionRequested(); };
            reset.Click += delegate { placement.SelectedItem = "Title bar"; Preview(); };
            Action describe = delegate
            {
                bool title = (string)placement.SelectedItem == "Title bar";
                titleOptions.Visibility = title ? Visibility.Visible : Visibility.Collapsed;
                floating.Visibility = title ? Visibility.Collapsed : Visibility.Visible;
                guidance.Text = (string)displayMode.SelectedItem == "Always compact" ? "Show only your image or the built-in icon, even on wide windows." :
                    (string)displayMode.SelectedItem == "Always expanded" ? "Show both rings whenever they fit between the menus and window buttons." :
                    "The widget stays centred and switches to a single icon when the window gets narrow.";
                UpdateSample();
            };
            placement.SelectionChanged += delegate { describe(); }; displayMode.SelectionChanged += delegate { describe(); }; describe();

            message = Hint(""); message.Margin = new Thickness(2, 10, 2, 0); message.Visibility = Visibility.Collapsed;
            AutomationProperties.SetAutomationId(message, "SettingsStatus");
            Grid.SetRow(message, 2); layout.Children.Add(message);
            var footer = new Grid(); footer.ColumnDefinitions.Add(new ColumnDefinition()); footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.Margin = new Thickness(0, 16, 0, 0);
            var preview = Button("Preview on card"); preview.HorizontalAlignment = HorizontalAlignment.Left; preview.Click += delegate { Preview(); }; footer.Children.Add(preview);
            var actions = new StackPanel { Orientation = Orientation.Horizontal }; Grid.SetColumn(actions, 1); footer.Children.Add(actions);
            var cancel = Button("Cancel"); cancel.IsCancel = true; cancel.Click += delegate { Close(); }; actions.Children.Add(cancel);
            var save = Button("Save"); save.SetResourceReference(FrameworkElement.StyleProperty, "PrimaryButton"); save.IsDefault = true; save.FontWeight = FontWeights.SemiBold; save.Margin = new Thickness(8, 0, 0, 0); save.Click += delegate { Commit(); }; actions.Children.Add(save);
            System.Windows.Automation.AutomationProperties.SetAutomationId(save, "SaveSettingsButton"); Grid.SetRow(footer, 3); layout.Children.Add(footer);
            preset.SelectionChanged += delegate { UpdateSize(); }; imageMode.SelectionChanged += delegate { UpdateImage(); };
            startup.Click += delegate { try { StartupShortcut.SetEnabled(project, startup.IsChecked == true); } catch { Status("Startup could not be changed. Check the existing shortcut or folder permissions.", true); } UpdateStartup(); };
            Closed += delegate { if (!saved && PreviewRequested != null) PreviewRequested(original.Copy()); };
            foreach (TextBox input in new[] { five, week, high, medium, low, background, text, width, height })
                input.TextChanged += delegate { UpdateSample(); };
            UpdateStartup(); SelectSection(section);
            ready = true; UpdateSize(); UpdateImage();
            backdrop = WindowBackdrop.Attach(this, delegate { ApplyTheme(Palette.Resolve(new OverlaySettings { Theme = (string)theme.SelectedItem })); });
            ApplyTheme(Palette.Resolve(new OverlaySettings { Theme = settings.Theme }));
        }
        void ApplyTheme(Palette colors)
        {
            WidgetAppearance.Apply(this, colors);
            if (backdrop != null) backdrop.Apply(colors.Dark, colors.Background);
            Resources["GlassSurface"] = colors.WindowSurface(backdrop != null && backdrop.IsActive);
            UpdateSample();
        }
        void UpdateSample()
        {
            if (!ready) return;
            var options = ReadFields(true);
            // While a field is being edited, keep rendering the other changes.
            if (options.ImageMode == "Custom" && string.IsNullOrEmpty(options.ImagePath)) options.ImageMode = "Built-in";
            var target = new TargetState { Verified = true, MainWindow = true, Foreground = true, Visible = true, ClientPixels = new Rect(0, 0, 1200, 700) };
            var layout = PlacementPolicy.Calculate(target, options, false);
            sample.Width = layout.WidthDip; sample.Height = layout.HeightDip;
            sampleLabel.Text = layout.Compact ? "Compact icon" : layout.TitleBar ? "Sample values" : "Sample values · Scaled";
            sample.Update(sampleUsage, options, layout, Palette.Resolve(options), backdrop != null && backdrop.IsActive);
        }
        public void SelectSection(string section) { foreach (TabItem tab in tabs.Items) if ((string)tab.Tag == section) { tabs.SelectedItem = tab; return; } tabs.SelectedIndex = 0; }
        void UpdateSize()
        {
            if (!ready) return; string value = (string)preset.SelectedItem;
            if (value == "Slim") { width.Text = "44"; height.Text = "152"; } else if (value == "Readable") { width.Text = "52"; height.Text = "176"; }
            dimensions.Visibility = value == "Custom" ? Visibility.Visible : Visibility.Collapsed;
            UpdateSample();
        }
        void UpdateImage()
        {
            if (!ready) return; string mode = (string)imageMode.SelectedItem;
            string path = mode == "Cat" ? Path.Combine(project, "assets", "sleeping-cat.png") : mode == "Custom" ? SettingsStore.ImageFullPath(project, imagePath) : "";
            previewImage.Source = null;
            previewSymbol.Visibility = mode == "Built-in" || mode == "None" || string.IsNullOrEmpty(path) ? Visibility.Visible : Visibility.Collapsed;
            imageName.Text = mode == "Cat" ? "Sleeping cat" : mode == "Custom" ? chosenName ?? (path.Length == 0 ? "Choose a file" : "Your image") : mode == "None" ? "Image hidden" : "Built-in icon";
            imageNote.Text = mode == "None" ? "Compact mode still uses the built-in icon. Right-click the widget for Settings." :
                mode == "Custom" && path.Length == 0 ? "Choose a file to use a custom image." : "";
            imageNote.Visibility = imageNote.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            UpdateSample();
            if (path.Length == 0) return;
            try
            {
                var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 300; bitmap.UriSource = new Uri(path); bitmap.EndInit(); bitmap.Freeze(); previewImage.Source = bitmap;
            }
            catch { previewSymbol.Visibility = Visibility.Visible; Status("This image could not be previewed. Choose another image.", true); }
        }
        void UpdateStartup()
        {
            try
            {
                var status = StartupShortcut.Inspect(project);
                startup.IsChecked = status.Kind == StartupKind.Enabled;
                startup.IsEnabled = status.Kind != StartupKind.Foreign;
                startupStatus.Text = status.Kind == StartupKind.Foreign ? "Another installation manages the startup shortcut." :
                    status.Kind == StartupKind.Broken ? "Turn on to repair the startup shortcut." : "Changes apply immediately, even if you cancel.";
            }
            catch { startup.IsChecked = false; startupStatus.Text = "Startup status unavailable"; }
        }
        static double Number(TextBox field, double previous, double min, double max, bool sampleOnly)
        {
            double n;
            if (double.TryParse(field.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && n >= min && n <= max) return n;
            if (sampleOnly) return previous;
            throw new ArgumentException(AutomationProperties.GetName(field) + " must be between " + min + " and " + max + ".");
        }
        static string ColourValue(TextBox field, string previous, bool auto, bool sampleOnly)
        {
            string value = field.Text.Trim();
            if (SettingsStore.Color(value, auto)) return value;
            if (sampleOnly) return previous;
            throw new ArgumentException("Enter a hex colour such as #15875E for " + AutomationProperties.GetName(field) + (auto ? " or choose Auto." : "."));
        }
        OverlaySettings ReadFields(bool sampleOnly)
        {
            var value = original.Copy(); value.Theme = (string)theme.SelectedItem; value.SizePreset = (string)preset.SelectedItem;
            value.Position = (string)placement.SelectedItem; value.DisplayMode = (string)displayMode.SelectedItem;
            bool floating = value.Position == "Floating card";
            bool sizeFallback = sampleOnly || !floating;
            value.WidthDip = Number(width, original.WidthDip, 36, 120, sizeFallback);
            value.HeightDip = Number(height, original.HeightDip, 128, 320, sizeFallback);
            // Offset edits only affect the real floating window, never the miniature.
            value.OffsetXDip = sampleOnly ? 0 : Number(x, original.OffsetXDip, 0, 10000, !floating);
            value.OffsetBottomDip = sampleOnly ? 0 : Number(bottom, original.OffsetBottomDip, 0, 10000, !floating);
            bool auto = value.AutomaticRingColours = automaticColours.IsChecked == true;
            value.FiveHourColor = ColourValue(five, original.FiveHourColor, false, sampleOnly || auto);
            value.WeeklyColor = ColourValue(week, original.WeeklyColor, false, sampleOnly || auto);
            value.HighRemainingColor = ColourValue(high, original.HighRemainingColor, false, sampleOnly || !auto);
            value.MediumRemainingColor = ColourValue(medium, original.MediumRemainingColor, false, sampleOnly || !auto);
            value.LowRemainingColor = ColourValue(low, original.LowRemainingColor, false, sampleOnly || !auto);
            value.BackgroundColor = ColourValue(background, original.BackgroundColor, true, sampleOnly);
            value.TextColor = ColourValue(text, original.TextColor, true, sampleOnly);
            value.ImageMode = (string)imageMode.SelectedItem; value.ImagePath = imagePath;
            return value;
        }
        OverlaySettings Candidate()
        {
            var value = ReadFields(false);
            if (value.ImageMode == "Custom" && !File.Exists(SettingsStore.ImageFullPath(project, value.ImagePath)))
                throw new ArgumentException("Choose a file on the Image tab or select another image option.");
            if (!SettingsStore.Validate(value)) throw new ArgumentException("Check the values in Settings.");
            return value;
        }
        void Preview()
        {
            try
            {
                var value = Candidate(); if (PreviewRequested != null) PreviewRequested(value);
                Status("Preview applied. Save to keep it or Cancel to restore it.", false);
            }
            catch (ArgumentException error) { Status(error.Message, true); }
        }
        bool Commit()
        {
            try
            {
                var value = Candidate(); SettingsStore.Save(project, value); saved = true;
                if (Saved != null) Saved(value); Close(); return true;
            }
            catch (ArgumentException error) { Status(error.Message, true); }
            catch { Status("Could not save. Check your folder permissions.", true); }
            return false;
        }
        void Status(string value, bool error)
        {
            message.Visibility = Visibility.Visible; message.Text = value;
            message.SetResourceReference(TextBlock.ForegroundProperty, error ? "Error" : "Muted");
        }
        static void Divider(Panel page)
        {
            var line = new Border { Height = 1, Margin = new Thickness(0, 9, 0, 9) };
            line.SetResourceReference(Border.BackgroundProperty, "Outline"); page.Children.Add(line);
        }
        static CheckBox Switch(Panel page, string label, bool initial)
        {
            var option = new CheckBox { Content = label, IsChecked = initial, MinHeight = 32 };
            page.Children.Add(option); return option;
        }
        static void Swatch(Panel row, TextBox field, string label)
        {
            var dot = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 6, 0) };
            Action paint = delegate
            {
                var code = field.Text.Trim();
                if (SettingsStore.Color(code, false)) dot.Background = Palette.Color(code);
            };
            paint(); field.TextChanged += delegate { paint(); }; row.Children.Add(dot);
            var caption = Hint(label); caption.Margin = new Thickness(0, 0, 20, 0); row.Children.Add(caption);
        }
        StackPanel Page(string name)
        {
            var panel = new StackPanel();
            var scroll = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(0, 0, 5, 0) };
            // Scope the vertical track to the page. Keep native editing and dropdown scrollbars.
            scroll.Resources[typeof(ScrollBar)] = FindResource("PageScrollBar");
            panel.Resources[typeof(ScrollBar)] = new Style(typeof(ScrollBar));
            tabs.Items.Add(new TabItem { Header = name, Tag = name, Padding = new Thickness(10, 8, 10, 8), Content = scroll });
            return panel;
        }
        static TextBlock Hint(string value) { var hint = new TextBlock { Text = value, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 6) }; hint.SetResourceReference(TextBlock.ForegroundProperty, "Muted"); return hint; }
        static Button Button(string label) { var button = new Button { Content = label, MinWidth = 68, Padding = new Thickness(12, 7, 12, 7) }; WidgetMotion.PressFeedback(button); return button; }
        static TextBox Field(Panel parent, string label, double value)
        {
            var row = Row(parent, label); var input = new TextBox { Text = value.ToString(CultureInfo.InvariantCulture), Padding = new Thickness(6), VerticalContentAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(input, label); Grid.SetColumn(input, 1); row.Children.Add(input); return input;
        }
        static ComboBox Choice(Panel parent, string label, string[] choices, string selected) { var row = Row(parent, label); var choice = new ComboBox { ItemsSource = choices, SelectedItem = selected, Padding = new Thickness(6) }; System.Windows.Automation.AutomationProperties.SetName(choice, label); Grid.SetColumn(choice, 1); row.Children.Add(choice); return choice; }
        static Grid Row(Panel parent, string label) { var row = new Grid { Margin = new Thickness(0, 7, 0, 7) }; row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) }); row.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }); parent.Children.Add(row); return row; }
        static TextBox Colour(Panel parent, string label, string value, bool auto)
        {
            var row = Row(parent, label); var controls = new StackPanel { Orientation = Orientation.Horizontal }; Grid.SetColumn(controls, 1); row.Children.Add(controls);
            var field = new TextBox { Text = value, Width = 80, Padding = new Thickness(5), VerticalContentAlignment = VerticalAlignment.Center }; controls.Children.Add(field);
            AutomationProperties.SetName(field, label);
            var pick = Button("Pick"); pick.MinWidth = 0; pick.Padding = new Thickness(7, 5, 7, 5); pick.Margin = new Thickness(5, 0, 0, 0); controls.Children.Add(pick);
            AutomationProperties.SetName(pick, "Choose colour for " + label);
            pick.Click += delegate { using (var dialog = new System.Windows.Forms.ColorDialog { FullOpen = true }) { try { dialog.Color = System.Drawing.ColorTranslator.FromHtml(field.Text); } catch { } if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) field.Text = "#" + dialog.Color.R.ToString("X2") + dialog.Color.G.ToString("X2") + dialog.Color.B.ToString("X2"); } };
            if (auto) { var reset = Button("Auto"); reset.MinWidth = 0; reset.Padding = new Thickness(5, 5, 5, 5); reset.Margin = new Thickness(4, 0, 0, 0); reset.Click += delegate { field.Text = "Auto"; }; controls.Children.Add(reset); }
            return field;
        }
    }
}
