using System.Diagnostics;

namespace TextEncoding;

/// <summary>Version, credits and the Velopack update check (behind the ⓘ button in the main window).</summary>
internal sealed class AboutDialog : Form
{
    public const string RepoUrl = "https://github.com/kreaton/TextEncoding";
    private const string AuthorUrl = "https://github.com/kreaton";
    private const string BuyMeACoffeeUrl = "https://www.buymeacoffee.com/phejndorf";

    private readonly Button _btnUpdate = new();
    private readonly Label _lblUpdate = new();

    public AboutDialog()
    {
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "About TextEncoding";
        Icon = Program.AppIcon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);

        var root = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var logo = new PictureBox
        {
            Image = new Icon(Program.AppIcon, 96, 96).ToBitmap(),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(96, 96),
            Margin = new Padding(0, 0, 16, 0),
        };

        var text = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = Padding.Empty,
        };

        text.Controls.Add(new Label
        {
            Text = "TextEncoding",
            AutoSize = true,
            Font = new Font(Font.FontFamily, Font.Size * 1.6f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        });
        text.Controls.Add(Line(BuildInfo.Display, SystemColors.GrayText));
        text.Controls.Add(Line("Detect, preview and convert the encoding of text files.", null, top: 10));
        text.Controls.Add(Line(
            "Made by Per Hejndorf, with Claude (Anthropic).\n" +
            "Installs and updates by Velopack (MIT).\n" +
            "The ß in the logo is from Cascadia Code (SIL Open Font License 1.1).", null, top: 10));
        var copyright = new LinkLabel { Text = BuildInfo.Copyright, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        copyright.LinkClicked += (_, _) => OpenUrl(AuthorUrl);
        text.Controls.Add(copyright);

        var link = new LinkLabel { Text = RepoUrl, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        link.LinkClicked += (_, _) => OpenUrl(RepoUrl);
        text.Controls.Add(link);

        // Buy Me a Coffee's own button, at the height their embed code uses for the small one.
        var coffee = new PictureBox
        {
            Image = LoadCoffeeButton(),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(128, 36),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 12, 0, 0),
            AccessibleName = "Buy me a coffee",
        };
        new ToolTip().SetToolTip(coffee, "buymeacoffee.com/phejndorf");
        coffee.Click += (_, _) => OpenUrl(BuyMeACoffeeUrl);
        text.Controls.Add(coffee);

        _lblUpdate.AutoSize = true;
        _lblUpdate.MaximumSize = new Size(420, 0);
        _lblUpdate.ForeColor = SystemColors.GrayText;
        _lblUpdate.Margin = new Padding(0, 10, 0, 0);
        text.Controls.Add(_lblUpdate);

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 16, 0, 0),
        };
        var btnClose = new Button { Text = "Close", AutoSize = true, DialogResult = DialogResult.OK };
        _btnUpdate.Text = "Check for updates";
        _btnUpdate.AutoSize = true;
        _btnUpdate.Click += async (_, _) => await CheckForUpdatesAsync();
        buttons.Controls.Add(btnClose);
        buttons.Controls.Add(_btnUpdate);
        AcceptButton = btnClose;
        CancelButton = btnClose;

        root.Controls.Add(logo, 0, 0);
        root.Controls.Add(text, 1, 0);
        root.Controls.Add(buttons, 0, 1);
        root.SetColumnSpan(buttons, 2);
        Controls.Add(root);

        ResumeLayout(false);
        PerformLayout();
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // No browser registered; nothing more to do.
        }
    }

    private static Image? LoadCoffeeButton()
    {
        using var stream = typeof(AboutDialog).Assembly.GetManifestResourceStream("TextEncoding.bmc-button.png");
        if (stream is null)
            return null;
        // Copy out of the stream, which Image.FromStream would otherwise need to keep open.
        using var loaded = Image.FromStream(stream);
        return new Bitmap(loaded);
    }

    private static Label Line(string text, Color? color, int top = 0) => new()
    {
        Text = text,
        AutoSize = true,
        MaximumSize = new Size(420, 0),
        ForeColor = color ?? SystemColors.ControlText,
        Margin = new Padding(0, top, 0, 0),
    };

    /// <summary>Downloads a newer version from GitHub, if there is one, and offers to install it now.</summary>
    private async Task CheckForUpdatesAsync()
    {
        if (!Updater.IsAvailable)
        {
            _lblUpdate.Text = "Updates are only available in the installed app (from the Setup.exe on GitHub).";
            return;
        }

        // This dialog can be closed while it waits for GitHub, so it holds on to the main form.
        var mainForm = Owner!;
        _btnUpdate.Enabled = false;
        UseWaitCursor = true;
        _lblUpdate.Text = "Checking for updates…";
        try
        {
            var update = await Updater.DownloadLatestAsync();
            if (IsDisposed)
                return; // closed in the meantime; the update installs when the app closes
            if (update is null)
            {
                _lblUpdate.Text = $"You have the latest version ({BuildInfo.Version}).";
                return;
            }

            if (Updater.IsAnotherCopyRunning())
            {
                _lblUpdate.Text = $"Version {update.Version} is ready. It installs when you close all open copies of TextEncoding.";
                return;
            }

            _lblUpdate.Text = $"Version {update.Version} is ready. It installs when you close TextEncoding.";
            var answer = MessageBox.Show(this,
                $"Version {update.Version} is ready (you have {BuildInfo.Version}). Do you want to restart TextEncoding and install it now?\n\n" +
                "If you choose No, it installs when you close TextEncoding.",
                "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            // Windows Forms also reports Yes when the app closes while the question is open
            if (answer == DialogResult.Yes && !mainForm.IsDisposed)
                Updater.CloseAndInstall(mainForm);
        }
        catch (Exception ex)
        {
            _lblUpdate.Text = $"Update failed: {ex.Message}";
        }
        finally
        {
            UseWaitCursor = false;
            _btnUpdate.Enabled = true;
        }
    }
}
