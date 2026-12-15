using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace Punkim
{
    internal static class Program
    {
        private const BindingFlags AnyInstance =
            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        [STAThread]
        private static void Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
                {
                    Log.Write("UI", e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Log.Write("AppDomain", e.ExceptionObject as Exception);
                };

                Assembly original = LoadOriginalAssembly();
                Type panelType = original.GetType("Punkim.MainForm", true);
                Form panel = (Form)Activator.CreateInstance(panelType);
                panel.ClientSize = new Size(980, 620);
                ApplyBackground(panel);

                OverlayForm overlay = new OverlayForm();
                GameReader reader = new GameReader();
                TrackList trackList = new TrackList();

                object namesChip = null;
                object lightChip = null;
                object tabFunctions = null;
                object tabTracker = null;
                bool started = false;

                panel.Shown += delegate
                {
                    ApplyBackground(panel);

                    if (namesChip == null)
                    {
                        LayoutHorizontal(panel);

                        List<Control> functionControls = new List<Control>();
                        List<Control> trackerControls = new List<Control>();

                        tabFunctions = AddChip(panel, original, "FUN\u00c7\u00d5ES",
                            new Rectangle(24, 196, 220, 34), true, "Teal",
                            delegate(bool on) { });

                        tabTracker = AddChip(panel, original, "RASTREADOR",
                            new Rectangle(260, 196, 220, 34), false, "Amber",
                            delegate(bool on) { });

                        namesChip = AddChip(panel, original, "Nomes no jogo",
                            new Rectangle(24, 332, 220, 34), true, "Teal",
                            delegate(bool on) { overlay.NamesEnabled = on; });

                        lightChip = AddChip(panel, original, "Luz / ver atr\u00e1s",
                            new Rectangle(260, 332, 220, 34), true, "Accent",
                            delegate(bool on) { overlay.LightEnabled = on; });

                        functionControls.Add(FindToggle(panel, "S\u00f3 impostores"));
                        functionControls.Add(FindToggle(panel, "Mostrar mortos"));
                        functionControls.Add(FindToggle(panel, "Mostrar desconectados"));
                        functionControls.Add(FindToggle(panel, "Sempre no topo"));
                        functionControls.Add((Control)namesChip);
                        functionControls.Add((Control)lightChip);

                        Label functionsHint = MakeLabel(
                            "LUZ: caixas e setas por cima do jogo (nao muda o FOV real).\r\n" +
                            "Aperte INS para esconder o painel e ver o overlay.",
                            24, 380, 456);
                        functionsHint.Height = 34;
                        panel.Controls.Add(functionsHint);
                        functionsHint.BringToFront();
                        functionControls.Add(functionsHint);

                        trackList.Bounds = new Rectangle(24, 244, 456, 220);
                        panel.Controls.Add(trackList);
                        trackList.BringToFront();
                        trackerControls.Add(trackList);

                        Button all = MakeSmallButton("Todos", new Rectangle(24, 472, 120, 28));
                        all.Click += delegate { trackList.SelectAll(); };
                        panel.Controls.Add(all);
                        all.BringToFront();
                        trackerControls.Add(all);

                        Button none = MakeSmallButton("Ningu\u00e9m", new Rectangle(152, 472, 120, 28));
                        none.Click += delegate { trackList.SelectNone(); };
                        panel.Controls.Add(none);
                        none.BringToFront();
                        trackerControls.Add(none);

                        Label trackerHint = MakeLabel(
                            "Marque quem rastrear. O overlay destaca os escolhidos em amarelo.",
                            24, 508, 456);
                        panel.Controls.Add(trackerHint);
                        trackerHint.BringToFront();
                        trackerControls.Add(trackerHint);

                        SetTab(panel, true, tabFunctions, tabTracker,
                            functionControls, trackerControls);

                        ((Control)tabFunctions).MouseUp += delegate
                        {
                            SetTab(panel, true, tabFunctions, tabTracker,
                                functionControls, trackerControls);
                        };
                        ((Control)tabTracker).MouseUp += delegate
                        {
                            SetTab(panel, false, tabFunctions, tabTracker,
                                functionControls, trackerControls);
                        };
                    }
                    if (!started)
                    {
                        started = true;
                        reader.Start();
                        IntPtr unused = overlay.Handle;
                    }
                };

                Timer timer = new Timer();
                timer.Interval = 100;
                timer.Tick += delegate
                {
                    try
                    {
                        UpdateOverlay(panel, overlay, reader, namesChip, lightChip, trackList);
                    }
                    catch (Exception ex)
                    {
                        Log.Write("OverlayTick", ex);
                    }
                };
                timer.Start();

                panel.FormClosed += delegate
                {
                    timer.Stop();
                    timer.Dispose();
                    reader.Stop();
                    reader.Dispose();
                    overlay.Close();
                };

                Application.Run(panel);
            }
            catch (Exception ex)
            {
                Log.Write("Main", ex);
                MessageBox.Show("Falha ao iniciar: " + ex.Message, "Punkim",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Assembly LoadOriginalAssembly()
        {
            using (Stream stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("OrigPunkim.exe"))
            {
                if (stream == null)
                    throw new InvalidOperationException("OrigPunkim.exe nao foi embutido na build.");

                byte[] data = new byte[stream.Length];
                int read = 0;
                while (read < data.Length)
                {
                    int chunk = stream.Read(data, read, data.Length - read);
                    if (chunk <= 0)
                        break;
                    read += chunk;
                }
                return Assembly.Load(data);
            }
        }

        private static void ApplyBackground(Form panel)
        {
            try
            {
                FieldInfo timerField = panel.GetType().GetField("_backgroundTimer", AnyInstance);
                if (timerField != null)
                {
                    Timer backgroundTimer = timerField.GetValue(panel) as Timer;
                    if (backgroundTimer != null)
                        backgroundTimer.Stop();
                }

                Image photo = LoadPanelPhoto();
                if (photo == null)
                    return;

                FieldInfo sourceField = panel.GetType().GetField("_sourceImage", AnyInstance);
                if (sourceField != null)
                    sourceField.SetValue(panel, photo);

                Bitmap background = ComposeBackground(photo, panel.ClientSize);
                FieldInfo backgroundField = panel.GetType().GetField("_background", AnyInstance);
                if (backgroundField != null)
                    backgroundField.SetValue(panel, background);

                panel.Invalidate();
            }
            catch (Exception ex)
            {
                Log.Write("Background", ex);
            }
        }

        private static Image LoadPanelPhoto()
        {
            using (Stream stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("PanelPhoto.jpg"))
            {
                if (stream == null)
                    return null;
                using (Image loaded = Image.FromStream(stream))
                    return new Bitmap(loaded);
            }
        }

        private static Bitmap ComposeBackground(Image photo, Size size)
        {
            Bitmap bitmap = new Bitmap(size.Width, size.Height);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                float scale = Math.Max((float)size.Width / photo.Width,
                                      (float)size.Height / photo.Height);
                float width = photo.Width * scale;
                float height = photo.Height * scale;
                g.DrawImage(photo, (size.Width - width) * 0.5f,
                    (size.Height - height) * 0.5f, width, height);

                Rectangle rect = new Rectangle(0, 0, size.Width, size.Height);
                using (LinearGradientBrush shade = new LinearGradientBrush(rect,
                    Color.FromArgb(110, 0, 0, 0), Color.FromArgb(200, 0, 0, 0),
                    LinearGradientMode.Vertical))
                    g.FillRectangle(shade, rect);
            }
            return bitmap;
        }

        private static void LayoutHorizontal(Form panel)
        {
            Control status = FindByTypeName(panel, "StatusCard");
            if (status != null)
                status.Bounds = new Rectangle(24, 100, 456, 80);

            Control list = FindByTypeName(panel, "PlayerList");
            if (list != null)
                list.Bounds = new Rectangle(520, 100, 436, 470);

            PositionToggle(panel, "S\u00f3 impostores", new Rectangle(24, 244, 220, 34));
            PositionToggle(panel, "Mostrar mortos", new Rectangle(260, 244, 220, 34));
            PositionToggle(panel, "Mostrar desconectados", new Rectangle(24, 288, 220, 34));
            PositionToggle(panel, "Sempre no topo", new Rectangle(260, 288, 220, 34));

            PositionButton(panel, "Minimizar", new Rectangle(24, 540, 220, 32));
            PositionButton(panel, "Sair", new Rectangle(260, 540, 220, 32));

            int icon = 0;
            foreach (Control control in panel.Controls)
            {
                if (control.GetType().Name != "IconButton")
                    continue;
                control.Bounds = icon == 0
                    ? new Rectangle(916, 8, 24, 24)
                    : new Rectangle(946, 8, 24, 24);
                icon++;
            }
        }

        private static void SetTab(Form panel, bool functions,
            object tabFunctions, object tabTracker,
            List<Control> functionControls, List<Control> trackerControls)
        {
            SetChipChecked(tabFunctions, functions);
            SetChipChecked(tabTracker, !functions);

            for (int i = 0; i < functionControls.Count; i++)
            {
                Control control = functionControls[i];
                if (control != null)
                    control.Visible = functions;
            }
            for (int i = 0; i < trackerControls.Count; i++)
            {
                Control control = trackerControls[i];
                if (control != null)
                    control.Visible = !functions;
            }
            panel.Invalidate();
        }

        private static void SetChipChecked(object chip, bool value)
        {
            if (chip == null)
                return;
            FieldInfo field = chip.GetType().GetField("_checked", AnyInstance);
            if (field != null)
                field.SetValue(chip, value);
            Control control = chip as Control;
            if (control != null)
                control.Invalidate();
        }

        private static object AddChip(Form panel, Assembly original, string text,
            Rectangle bounds, bool isChecked, string accentName, Action<bool> changed)
        {
            Type chipType = original.GetType("Punkim.ToggleChip", true);
            Type themeType = original.GetType("Punkim.Theme", true);

            object chip = Activator.CreateInstance(chipType);
            Control chipControl = (Control)chip;
            chipControl.Text = text;
            chipControl.Bounds = bounds;

            chipType.GetField("_checked", AnyInstance).SetValue(chip, isChecked);

            FieldInfo changedField = chipType.GetField("CheckedChanged", AnyInstance);
            if (changedField != null)
            {
                EventHandler handler = delegate { changed(IsChipChecked(chip)); };
                changedField.SetValue(chip, handler);
            }

            PropertyInfo accent = chipType.GetProperty("AccentColor", AnyInstance);
            FieldInfo accentField = themeType.GetField(accentName,
                BindingFlags.Public | BindingFlags.Static);
            if (accent != null && accentField != null)
                accent.SetValue(chip, accentField.GetValue(null), null);

            panel.Controls.Add(chipControl);
            chipControl.BringToFront();
            return chip;
        }

        private static Control FindToggle(Form panel, string prefix)
        {
            foreach (Control control in panel.Controls)
            {
                if (control.GetType().Name != "ToggleChip" || control.Text == null)
                    continue;
                if (control.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return control;
            }
            return null;
        }

        private static void PositionToggle(Form panel, string prefix, Rectangle bounds)
        {
            Control control = FindToggle(panel, prefix);
            if (control != null)
                control.Bounds = bounds;
        }

        private static void PositionButton(Form panel, string text, Rectangle bounds)
        {
            foreach (Control control in panel.Controls)
            {
                if (control.GetType().Name != "PillButton" || control.Text == null)
                    continue;
                if (!string.Equals(control.Text, text, StringComparison.OrdinalIgnoreCase))
                    continue;
                control.Bounds = bounds;
                return;
            }
        }

        private static Label MakeLabel(string text, int x, int y, int width)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = false;
            label.Bounds = new Rectangle(x, y, width, 16);
            label.BackColor = Color.Transparent;
            label.ForeColor = Color.FromArgb(166, 172, 184);
            label.Font = new Font("Segoe UI", 7.5f, FontStyle.Regular);
            return label;
        }

        private static Button MakeSmallButton(string text, Rectangle bounds)
        {
            Button button = new Button();
            button.Text = text;
            button.Bounds = bounds;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(56, 60, 74);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 35, 48);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(40, 46, 62);
            button.BackColor = Color.FromArgb(18, 21, 30);
            button.ForeColor = Color.FromArgb(238, 240, 245);
            button.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            button.Cursor = Cursors.Hand;
            return button;
        }

        private static void UpdateOverlay(Form panel, OverlayForm overlay,
            GameReader reader, object namesChip, object lightChip, TrackList trackList)
        {
            Snapshot snapshot = reader.Latest;
            if (snapshot != null)
            {
                overlay.Snapshot = snapshot;
                trackList.SetPlayers(snapshot.Players);
            }

            overlay.GameProcessId = reader.ProcessId;
            overlay.ShowDead = ToggleChecked(panel, "Mostrar mortos", false);
            overlay.ShowDisconnected = ToggleChecked(panel, "Mostrar desconectados", true);
            overlay.OnlyImpostors = ToggleChecked(panel, "S\u00f3 impostores", false);
            overlay.TrackAll = trackList.TrackAll;
            overlay.TrackedIds = trackList.Tracked;

            bool names = namesChip == null || IsChipChecked(namesChip);
            bool light = lightChip == null || IsChipChecked(lightChip);
            overlay.NamesEnabled = names;
            overlay.LightEnabled = light;
            overlay.EspEnabled = names || light;
            overlay.Active = (names || light) &&
                            reader.ProcessId != 0 &&
                            snapshot != null &&
                            snapshot.EspReady &&
                            snapshot.HasLocal &&
                            (snapshot.Phase == GamePhase.Playing ||
                             snapshot.Phase == GamePhase.Meeting ||
                             snapshot.Phase == GamePhase.Lobby);
        }

        private static bool IsChipChecked(object chip)
        {
            FieldInfo field = chip.GetType().GetField("_checked", AnyInstance);
            return field != null && (bool)field.GetValue(chip);
        }

        private static bool ToggleChecked(Form panel, string prefix, bool fallback)
        {
            Control control = FindToggle(panel, prefix);
            if (control == null)
                return fallback;
            FieldInfo field = control.GetType().GetField("_checked", AnyInstance);
            return field != null && (bool)field.GetValue(control);
        }

        private static Control FindByTypeName(Control root, string typeName)
        {
            foreach (Control control in root.Controls)
            {
                if (control.GetType().Name == typeName)
                    return control;
                Control found = FindByTypeName(control, typeName);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
