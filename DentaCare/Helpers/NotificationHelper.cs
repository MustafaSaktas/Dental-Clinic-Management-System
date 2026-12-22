namespace DentaCare.Helpers;

public enum ToastType
{
    Success,
    Info,
    Warning,
    Error
}

/// <summary>
/// Modern non-blocking toast notifications and styled confirmation dialogs
/// matching the DentaCare color palette (replaces default Windows MessageBox popups).
/// </summary>
public static class NotificationHelper
{
    public static void ShowSuccess(Control? owner, string message, string title = "Success") =>
        ShowToast(owner, title, message, ToastType.Success);

    public static void ShowInfo(Control? owner, string message, string title = "Notice") =>
        ShowToast(owner, title, message, ToastType.Info);

    public static void ShowWarning(Control? owner, string message, string title = "Warning") =>
        ShowToast(owner, title, message, ToastType.Warning);

    public static void ShowError(Control? owner, string message, string title = "Error") =>
        ShowToast(owner, title, message, ToastType.Error);

    public static void ShowResult(Control? owner, bool success, string message, string successTitle = "Done", string errorTitle = "Action Failed")
    {
        if (success)
            ShowSuccess(owner, message, successTitle);
        else
            ShowWarning(owner, message, errorTitle);
    }

    public static bool Confirm(Control? owner, string title, string message, string confirmText = "Yes", bool isDanger = true)
    {
        var parentForm = owner?.FindForm();
        using var dialog = new Form
        {
            Text = Language.Text(title),
            ClientSize = new Size(420, 185),
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = parentForm != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
            BackColor = ThemeManager.Surface,
            ShowInTaskbar = false,
            Font = ThemeManager.FontBody
        };

        dialog.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeManager.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, dialog.Width - 1, dialog.Height - 1);
        };

        var topAccent = new Panel
        {
            Dock = DockStyle.Top,
            Height = 4,
            BackColor = isDanger ? ThemeManager.Danger : ThemeManager.Primary
        };

        var lblTitle = new Label
        {
            Text = Language.Text(title),
            Font = ThemeManager.FontHeading,
            ForeColor = ThemeManager.TextPrimary,
            Location = new Point(24, 22),
            AutoSize = true
        };

        var lblMsg = new Label
        {
            Text = Language.Text(message),
            Font = ThemeManager.FontBody,
            ForeColor = ThemeManager.TextMuted,
            Location = new Point(24, 58),
            Size = new Size(372, 56)
        };

        var btnConfirm = isDanger
            ? ThemeManager.CreateDangerButton(Language.Text(confirmText), 120, 36)
            : ThemeManager.CreatePrimaryButton(Language.Text(confirmText), 120, 36);
        btnConfirm.Location = new Point(276, 128);
        btnConfirm.DialogResult = DialogResult.Yes;

        var btnCancel = ThemeManager.CreateSecondaryButton(Language.Text("Cancel"), 104, 36);
        btnCancel.Location = new Point(160, 128);
        btnCancel.DialogResult = DialogResult.No;

        dialog.AcceptButton = btnConfirm;
        dialog.CancelButton = btnCancel;
        dialog.Controls.AddRange([topAccent, lblTitle, lblMsg, btnCancel, btnConfirm]);

        return dialog.ShowDialog(parentForm) == DialogResult.Yes;
    }

    private static void ShowToast(Control? owner, string title, string message, ToastType type)
    {
        var parentForm = owner?.FindForm();
        var activeForm = parentForm ?? Form.ActiveForm;

        var (accentColor, iconBg, iconSymbol) = type switch
        {
            ToastType.Success => (ThemeManager.Success, ColorTranslator.FromHtml("#DCFCE7"), "✓"),
            ToastType.Warning => (ThemeManager.Warning, ColorTranslator.FromHtml("#FEF3C7"), "!"),
            ToastType.Error => (ThemeManager.Danger, ColorTranslator.FromHtml("#FEE2E2"), "✕"),
            _ => (ThemeManager.Primary, ColorTranslator.FromHtml("#CCFBF1"), "i")
        };

        var toast = new ToastForm(title, message, accentColor, iconBg, iconSymbol);

        if (activeForm != null && activeForm.Visible)
        {
            var bottomRight = activeForm.PointToScreen(new Point(activeForm.ClientSize.Width, activeForm.ClientSize.Height));
            toast.Location = new Point(bottomRight.X - toast.Width - 22, bottomRight.Y - toast.Height - 22);
            toast.Show(activeForm);
        }
        else
        {
            var screen = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
            toast.Location = new Point(screen.Right - toast.Width - 24, screen.Bottom - toast.Height - 24);
            toast.Show();
        }
    }

    private sealed class ToastForm : Form
    {
        private readonly System.Windows.Forms.Timer _closeTimer;
        private readonly System.Windows.Forms.Timer _fadeTimer;
        private bool _closing;

        protected override bool ShowWithoutActivation => true;

        public ToastForm(string title, string message, Color accentColor, Color iconBg, string iconSymbol)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            Size = new Size(340, 78);
            BackColor = ThemeManager.Surface;
            Opacity = 0.0;

            Paint += (_, e) =>
            {
                using var pen = new Pen(ThemeManager.Border, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            var stripe = new Panel
            {
                Dock = DockStyle.Left,
                Width = 5,
                BackColor = accentColor
            };

            var iconCircle = new Panel
            {
                Size = new Size(34, 34),
                Location = new Point(18, 22),
                BackColor = iconBg
            };
            iconCircle.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var brush = new SolidBrush(iconBg);
                e.Graphics.FillEllipse(brush, 0, 0, iconCircle.Width - 1, iconCircle.Height - 1);
                using var textBrush = new SolidBrush(accentColor);
                using var iconFont = new Font("Segoe UI", 12F, FontStyle.Bold);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Graphics.DrawString(iconSymbol, iconFont, textBrush, iconCircle.ClientRectangle, sf);
            };

            var lblTitle = new Label
            {
                Text = Language.Text(title),
                Font = ThemeManager.FontBodyBold,
                ForeColor = ThemeManager.TextPrimary,
                Location = new Point(62, 16),
                Size = new Size(242, 20)
            };

            var lblMsg = new Label
            {
                Text = Language.Text(message),
                Font = ThemeManager.FontSmall,
                ForeColor = ThemeManager.TextMuted,
                Location = new Point(62, 37),
                Size = new Size(256, 38)
            };

            var btnClose = new Label
            {
                Text = "×",
                Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted,
                Location = new Point(Width - 26, 6),
                Size = new Size(20, 20),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnClose.Click += (_, _) => BeginFadeOut();

            Controls.AddRange([btnClose, lblTitle, lblMsg, iconCircle, stripe]);

            _fadeTimer = new System.Windows.Forms.Timer { Interval = 20 };
            _fadeTimer.Tick += (_, _) =>
            {
                if (!_closing)
                {
                    if (Opacity < 1.0)
                        Opacity = Math.Min(1.0, Opacity + 0.14);
                    else
                        _fadeTimer.Stop();
                }
                else
                {
                    if (Opacity > 0.0)
                        Opacity = Math.Max(0.0, Opacity - 0.14);
                    else
                    {
                        _fadeTimer.Stop();
                        Close();
                    }
                }
            };

            _closeTimer = new System.Windows.Forms.Timer { Interval = 3200 };
            _closeTimer.Tick += (_, _) =>
            {
                _closeTimer.Stop();
                BeginFadeOut();
            };

            Click += (_, _) => BeginFadeOut();
            Shown += (_, _) =>
            {
                _fadeTimer.Start();
                _closeTimer.Start();
            };
        }

        private void BeginFadeOut()
        {
            if (_closing) return;
            _closing = true;
            _closeTimer.Stop();
            _fadeTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _closeTimer.Dispose();
                _fadeTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
