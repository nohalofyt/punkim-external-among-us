using System;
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

                OverlayForm overlay = new OverlayForm();
                RadarForm radar = new RadarForm();
                GameReader reader = new GameReader();

                object namesChip = null;
                object lightChip = null;
                bool started = false;
                bool backgroundApplied = false;

                panel.Shown += delegate
                {
                    if (!backgroundApplied)
                    {
                        backgroundApplied = true;
                        ApplyBackground(panel);
                    }
                    if (namesChip == null)
                    {
                        LayoutHorizontal(panel);

                        namesChip = AddChip(panel, original, "Nomes no jogo",
                            new Rectangle(24, 284, 220, 34), true, "Teal",
                            delegate(bool on) { overlay.NamesEnabled = on; });

                        lightChip = AddChip(panel, original, "Luz / ver atr\u00e1s",
                            new Rectangle(260, 284, 220, 34), true, "Accent",
                            delegate(bool on) { overlay.LightEnabled = on; });

                        AddMapButton(panel, original, delegate
                        {
                            ToggleRadar(panel, radar);
                        });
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
                        UpdateOverlay(panel, overlay, reader, namesChip, lightChip, radar);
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
                    radar.Close();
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
                list.Bounds = new Rectangle(520, 100, 436, 420);

            PositionToggle(panel, "S\u00f3 impostores", new Rectangle(24, 196, 220, 34));
            PositionToggle(panel, "Mostrar mortos", new Rectangle(260, 196, 220, 34));
            PositionToggle(panel, "Mostrar desconectados", new Rectangle(24, 240, 220, 34));
            PositionToggle(panel, "Sempre no topo", new Rectangle(260, 240, 220, 34));

            PositionButton(panel, "Minimizar", new Rectangle(180, 330, 140, 32));
            PositionButton(panel, "Sair", new Rectangle(336, 330, 144, 32));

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

        private static void AddMapButton(Form panel, Assembly original, EventHandler click)
        {
            Type pillType = original.GetType("Punkim.PillButton", true);
            object pill = Activator.CreateInstance(pillType, new object[] { "Mapa" });
            Control button = (Control)pill;
            button.Bounds = new Rectangle(24, 330, 140, 32);
            button.Click += click;
            panel.Controls.Add(button);
            button.BringToFront();
        }

        private static void ToggleRadar(Form panel, RadarForm radar)
        {
            if (radar.Visible)
            {
                radar.Hide();
                return;
            }

            Point origin = panel.PointToScreen(Point.Empty);
            int x = origin.X - radar.Width - 12;
            if (x < 0)
                x = origin.X + panel.Width + 12;
            if (x + radar.Width > Screen.PrimaryScreen.WorkingArea.Right)
                x = Screen.PrimaryScreen.WorkingArea.Right - radar.Width - 12;
            if (x < 0)
                x = 0;
            int y = Math.Max(0, origin.Y);
            if (y + radar.Height > Screen.PrimaryScreen.WorkingArea.Bottom)
                y = Screen.PrimaryScreen.WorkingArea.Bottom - radar.Height;
            radar.Location = new Point(x, y);
            radar.Show();
            radar.BringToFront();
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

        private static void PositionToggle(Form panel, string prefix, Rectangle bounds)
        {
            foreach (Control control in panel.Controls)
            {
                if (control.GetType().Name != "ToggleChip" || control.Text == null)
                    continue;
                if (!control.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                control.Bounds = bounds;
                return;
            }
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

        private static void UpdateOverlay(Form panel, OverlayForm overlay,
            GameReader reader, object namesChip, object lightChip, RadarForm radar)
        {
            Snapshot snapshot = reader.Latest;
            if (snapshot != null)
            {
                overlay.Snapshot = snapshot;
                if (radar.Visible)
                    radar.UpdateSnapshot(snapshot);
            }

            overlay.GameProcessId = reader.ProcessId;
            overlay.ShowDead = ToggleChecked(panel, "Mostrar mortos", false);
            overlay.ShowDisconnected = ToggleChecked(panel, "Mostrar desconectados", true);
            overlay.OnlyImpostors = ToggleChecked(panel, "S\u00f3 impostores", false);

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
            foreach (Control control in panel.Controls)
            {
                if (control.GetType().Name != "ToggleChip")
                    continue;
                if (control.Text == null ||
                    !control.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                FieldInfo field = control.GetType().GetField("_checked", AnyInstance);
                if (field != null)
                    return (bool)field.GetValue(control);
            }
            return fallback;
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
