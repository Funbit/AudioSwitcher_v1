using System;
using System.Drawing;
using System.Windows.Forms;

namespace FortyOne.AudioSwitcher
{
    public sealed class CenterToast : Form
    {
        readonly Timer _timer;

        static CenterToast _displayedToast;

        const float DefaultFontSize = 16F;

        /// <summary>
        /// Shows a centered, non-activating toast message for the given duration.
        /// Safe to call from any thread.
        /// </summary>
        public static void Show(string message, int durationMs = 2000)
        {
            // check if we run from UI thread 
            if (Application.OpenForms.Count > 0)
            {
                var context = Application.OpenForms[0];
                if (context.InvokeRequired)
                {
                    context.BeginInvoke(new Action(() => Show(message, durationMs)));
                    return;
                }
            }

            if (_displayedToast != null)
            {
                // do not try to close previous window, just hide it
                _displayedToast.Visible = false;
            }

            var toast = _displayedToast = new CenterToast(message, durationMs);
            // Non-blocking show that doesn’t take focus
            toast.Show();
            
            // Optional: fade in/out (uncomment if desired)
            toast.FadeInOut(durationMs);
        }

        CenterToast(string message, int durationMs)
        {
            // Form chrome & behavior
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true; // float above other windows
            DoubleBuffered = true;
            AutoSize = true;
            AllowTransparency= true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.Black;
            Opacity = 0.65; // slight transparency
            Padding = new Padding((int)DefaultFontSize);

            // Message label
            var lbl = new Label
            {
                AutoSize = true,
                Text = message,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font((SystemFonts.GetFontByName("Consolas") ?? SystemFonts.MessageBoxFont).FontFamily, DefaultFontSize, FontStyle.Bold),
                MaximumSize = new Size(
                    (int)(Screen.FromPoint(Cursor.Position).WorkingArea.Width * 0.75),
                    0)
            };
            Controls.Add(lbl);

            Resize += (_, __) => CenterChild(lbl);

            // Simple drop shadow (works on most themes)
            // If you want rounded corners, set Region in OnShown.
            _timer = new Timer { Interval = Math.Max(1, durationMs) };
            _timer.Tick += (_, __) =>
            {
                _timer.Stop();
                Close();
            };
        }

        private void CenterChild(Control c)
        {
            if (c == null) return;
            c.Location = new Point(
                Math.Max(0, (ClientSize.Width - c.Width) / 2),
                Math.Max(0, (ClientSize.Height - c.Height) / 2));
        }

        // Prevent activation/focus steal

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOOLWINDOW = 0x00000080;
                const int WS_EX_TOPMOST = 0x00000008;
                const int WS_EX_NOACTIVATE = 0x08000000;
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // Center on the screen where the mouse cursor currently is
            var scr = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(
                scr.Left + (scr.Width - Width) / 2,
                scr.Top + (scr.Height - Height) / 2);

            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Dispose();
                
                if (_displayedToast == this)
                    _displayedToast = null;
            }
            base.Dispose(disposing);
        }

        // Optional fade helper (uncomment call above if you want this)

        private async void FadeInOut(int totalDurationMs)
        {
            try
            {
                double target = Opacity;
                Opacity = 0;
                const int steps = 10;
                int stepMs = 20;

                for (int i = 0; i < steps; i++)
                {
                    Opacity += target / steps;
                    await System.Threading.Tasks.Task.Delay(stepMs);
                }

                int remain = Math.Max(0, totalDurationMs - (steps * stepMs * 2));
                await System.Threading.Tasks.Task.Delay(remain);

                for (int i = 0; i < steps; i++)
                {
                    Opacity -= target / steps;
                    await System.Threading.Tasks.Task.Delay(stepMs);
                }
            }
            catch
            {
                /* ignore during app shutdown */
            }
        }
    }
}