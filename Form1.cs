using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using FontAwesome.Sharp;
using System.Threading.Tasks;


namespace Charge
{
    public partial class Form1 : Form
    {
        private Panel? titleBar;

        private Color titleBarColor = Color.FromArgb(245,245,245);
        private ToolTip? toolTip;

        private Label? titleLabel;
        private PictureBox? logoBox;
        private IconButton? backBtn, forwardBtn, refreshBtn;
        private IconButton? minBtn, maxBtn, closeBtn;
        private WebView2? webView;
        private System.Windows.Forms.Timer? logoTimer;
        private float logoAngle = 0f;
        private Bitmap? originalLogo;  // Keep original for animation
        private const string InitialUrl = "https://charge19.tarcin.in";

        // P/Invoke
        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        public Form1()
        {
            InitializeComponent();
            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", "logo.png");
            if (File.Exists(iconPath))
            {
                try
                {
                    this.Icon = System.Drawing.Icon.FromHandle(new Bitmap(iconPath).GetHicon());
                }
                catch { /* ignore invalid icon file */ }
            }

            this.Load += Form1_Load;
            this.SizeChanged += Form1_SizeChanged;
        }
        
        

        // private async void Form1_Load(object? sender, EventArgs e)
        // {
        //     ApplyRoundedCorners();
        //     LoadAndPrepareLogo();
        //     StartLogoAnimation();

        //     await InitializeWebViewSettingsAsync();

        // }

        


private async void Form1_Load(object? sender, EventArgs e)
{
    ApplyRoundedCorners();
    LoadAndPrepareLogo();
    StartLogoAnimation();

    // await InitializeWebViewAsync();
    await InitializeWebViewWhenReadyAsync();

}

private async Task InitializeWebViewWhenReadyAsync()
{
    if (webView == null)
        return;

    // Wait until the handle exists (fixes 0x8007139F)
    while (!webView.IsHandleCreated)
    {
        await Task.Delay(10);
    }

    try
    {
        var env = await CoreWebView2Environment.CreateAsync();

        await webView.EnsureCoreWebView2Async(env);

        var settings = webView.CoreWebView2.Settings;
        settings.AreDefaultContextMenusEnabled = false;
        settings.AreDevToolsEnabled = false;

        webView.Source = new Uri(InitialUrl);

        webView.NavigationCompleted += (_, e) =>
        {
            backBtn.Enabled = webView.CanGoBack;
            forwardBtn.Enabled = webView.CanGoForward;

            if (!e.IsSuccess)
                MessageBox.Show($"Navigation failed: {e.WebErrorStatus}");
        };
    }
    catch (Exception ex)
    {
        MessageBox.Show("WebView2 failed to initialize:\n" + ex.Message,
                        "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

        private async Task InitializeWebViewAsync()
        {
            if (webView == null)
                return;

            try
            {
                // Create environment (optional, but safer)
                var env = await CoreWebView2Environment.CreateAsync();

                // Initialize WebView2
                await webView.EnsureCoreWebView2Async(env);

                // Set up settings
                var settings = webView.CoreWebView2.Settings;
                settings.AreDefaultContextMenusEnabled = false;
                settings.AreDevToolsEnabled = false;

                // Now navigate
                webView.Source = new Uri(InitialUrl);

                // Optional: event handlers
                webView.NavigationCompleted += (_, e) =>
                {
                    backBtn.Enabled = webView.CanGoBack;
                    forwardBtn.Enabled = webView.CanGoForward;
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show("WebView2 failed to initialize:\n" + ex.Message,
                                "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeComponent()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(1000, 700);
            this.BackColor = Color.WhiteSmoke;
            this.DoubleBuffered = true;

            const int barH = 30, btnW = 45;

            toolTip = new ToolTip
            {
                AutoPopDelay = 3000,
                InitialDelay = 300,
                ReshowDelay = 100,
                ShowAlways = true
            };


            // Title bar
            titleBar = new Panel
            {
                Height = 40,
                Dock = DockStyle.Top,
                // BackColor = Color.FromArgb(30, 30, 30)
                BackColor = titleBarColor,
                // Width = 15

            };
            titleBar.MouseDown += TitleBar_MouseDown;
            titleBar.DoubleClick += (_, __) => ToggleMaximize();

            // Left: nav + logo
            var left = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = btnW * 3 + 70,
                Height = barH,
                BackColor = Color.Transparent
            };

            backBtn = IconBtn(IconChar.ArrowLeft);
            forwardBtn = IconBtn(IconChar.ArrowRight);
            refreshBtn = IconBtn(IconChar.Redo);

            // Make icons larger
            backBtn.IconSize = 20;
            forwardBtn.IconSize = 20;
            refreshBtn.IconSize = 20;

            toolTip.SetToolTip(backBtn, "Go Backward");
            toolTip.SetToolTip(forwardBtn, "Go Forward");
            toolTip.SetToolTip(refreshBtn, "Sync");


            // Optional: slightly increase width for spacing
            backBtn.Width = forwardBtn.Width = refreshBtn.Width = 50;


            backBtn.Click += (_, __) => webView?.GoBack();
            forwardBtn.Click += (_, __) => webView?.GoForward();
            refreshBtn.Click += (_, __) => webView?.Reload();

            logoBox = new PictureBox
            {
                Width = btnW,
                Height = barH,
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand
            };
            logoBox.MouseDown += TitleBar_MouseDown;

            left.Controls.AddRange(new Control[] { backBtn, forwardBtn, refreshBtn });

            // Right: window controls
            var right = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = btnW * 3,
                Height = barH,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = Color.Transparent
            };

            closeBtn = IconBtn(IconChar.Xmark);
            maxBtn = IconBtn(IconChar.Square);
            minBtn = IconBtn(IconChar.Minus);

            toolTip.SetToolTip(minBtn, "Minimize");
            toolTip.SetToolTip(maxBtn, "Maximize / Restore");
            toolTip.SetToolTip(closeBtn, "Close");


            closeBtn.IconSize = 20;
            maxBtn.IconSize = 20;
            minBtn.IconSize = 20;


            closeBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(192, 0, 0);
            minBtn.Click += (_, __) => WindowState = FormWindowState.Minimized;
            maxBtn.Click += (_, __) => ToggleMaximize();
            closeBtn.Click += (_, __) => Close();



            right.Controls.AddRange(new Control[] { closeBtn, maxBtn, minBtn });

            // Title (center) with logo + text
            // var centerPanel = new FlowLayoutPanel
            // {
            //     Dock = DockStyle.Fill,
            //     FlowDirection = FlowDirection.LeftToRight,
            //     BackColor = Color.Transparent,
            //     WrapContents = false,
            //     AutoSize = false,
            //     Padding = new Padding(0),
            //     Margin = new Padding(0),
            //     Anchor = AnchorStyles.None
            // };

            var centerPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.None, // do NOT fill
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0),
                Margin = new Padding(0),
                Anchor = AnchorStyles.None // ensures it stays centered
            };


            // Logo next to title text
            var titleLogo = new PictureBox
            {
                Width = 22,
                Height = 22,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 4, 6, 0),
                BackColor = Color.Transparent

            };
            string titleLogoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", "logo.png");
            if (File.Exists(titleLogoPath))
            {
                try { titleLogo.Image = new Bitmap(titleLogoPath); } catch { /* ignore */ }
            }

            titleLabel = new Label
            {
                Text = "Charge",
                // ForeColor = Color.White,
                ForeColor = Color.FromArgb(32, 27, 95),

                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 2)
            };
            titleLabel.MouseDown += TitleBar_MouseDown;

            centerPanel.Controls.Add(titleLogo);
            centerPanel.Controls.Add(titleLabel);

            centerPanel.Anchor = AnchorStyles.None; // stay centered in cell
            centerPanel.AutoSize = true;
            centerPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;


            // Add left, center, right panels
            // titleBar.Controls.Add(right);
            // titleBar.Controls.Add(centerPanel);
            // titleBar.Controls.Add(left);
            // this.Controls.Add(titleBar);

            // Use TableLayoutPanel for perfect centering
            var titleLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent
            };

            // Columns: Left (auto), Center (fill), Right (auto)
            titleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));       // left nav
            titleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));  // center (fills)
            titleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));       // right window controls


            // Center the contents of the middle cell
            titleLayout.CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
            titleLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            titleLayout.SetCellPosition(centerPanel, new TableLayoutPanelCellPosition(1, 0));
            titleLayout.SetColumnSpan(centerPanel, 1);
            titleLayout.Controls.Add(left, 0, 0);
            titleLayout.Controls.Add(centerPanel, 1, 0);
            titleLayout.Controls.Add(right, 2, 0);

            // Important for true centering:
            var centerCtrl = titleLayout.GetControlFromPosition(1, 0);
            if (centerCtrl != null)
            {
                centerCtrl.Anchor = AnchorStyles.None;
                // ensure it's at the right z-order if needed
                try { titleLayout.Controls.SetChildIndex(centerPanel, 1); } catch { /* ignore */ }
            }
            else
            {
                // fallback: try index-based access safely
                if (titleLayout.Controls.Count > 1 && titleLayout.Controls[1] != null)
                {
                    titleLayout.Controls[1].Anchor = AnchorStyles.None;
                }
            }

            // Add controls (avoid duplicate adds if already present)
            if (!titleLayout.Controls.Contains(left)) titleLayout.Controls.Add(left, 0, 0);
            if (!titleLayout.Controls.Contains(centerPanel)) titleLayout.Controls.Add(centerPanel, 1, 0);
            if (!titleLayout.Controls.Contains(right)) titleLayout.Controls.Add(right, 2, 0);

            titleBar.Controls.Add(titleLayout);
            this.Controls.Add(titleBar);



            // WebView
            var wrapper = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 35, 0, 0),
                BackColor = Color.FromArgb(200, 200, 200)
            };
            webView = new WebView2
            {
                Dock = DockStyle.Fill,
                // Source = new Uri(InitialUrl)
            };
            webView.NavigationCompleted += (_, e) =>
            {
                backBtn.Enabled = webView.CanGoBack;
                forwardBtn.Enabled = webView.CanGoForward;
            };
            wrapper.Controls.Add(webView);
            this.Controls.Add(wrapper);
            titleBar.BringToFront();
        }


// private async Task InitializeWebViewSettingsAsync()
// {
//     if (webView == null)
//         return;

//     try
//     {
//         // ✅ Create environment first
//         var env = await CoreWebView2Environment.CreateAsync();

//         // ✅ Initialize WebView2 explicitly
//         await webView.EnsureCoreWebView2Async(env);

//         // ✅ NOW you can safely navigate or set Source
//         webView.Source = new Uri(InitialUrl);

//         var settings = webView.CoreWebView2.Settings;
//         settings.AreDefaultContextMenusEnabled = false;
//         settings.AreDevToolsEnabled = false;
//         settings.AreBrowserAcceleratorKeysEnabled = false;

//         webView.PreviewKeyDown += (s, e) =>
//         {
//             if (e.KeyCode == Keys.F12 ||
//                 (e.Control && e.Shift && e.KeyCode == Keys.I) ||
//                 (e.Control && e.KeyCode == Keys.U))
//             {
//                 e.IsInputKey = true;
//             }
//         };

//         webView.KeyDown += (s, e) =>
//         {
//             if (e.KeyCode == Keys.F12 ||
//                 (e.Control && e.Shift && e.KeyCode == Keys.I) ||
//                 (e.Control && e.KeyCode == Keys.U))
//             {
//                 e.SuppressKeyPress = true;
//             }
//         };

//         await webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(@"
//             document.addEventListener('contextmenu', event => event.preventDefault());
//             document.addEventListener('keydown', e => {
//                 if ((e.ctrlKey && e.shiftKey && e.key === 'I') || 
//                     (e.key === 'F12') || 
//                     (e.ctrlKey && e.key === 'u')) {
//                     e.preventDefault();
//                 }
//             });
//         ");
//     }
//     catch (Exception ex)
//     {
//         MessageBox.Show("WebView2 failed to initialize:\n" + ex.Message,
//                         "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
//     }
// }

        // ---------- Load Logo Safely ----------
private void LoadAndPrepareLogo()
{
    var logoFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", "logo.png");
    if (File.Exists(logoFilePath))
    {
        try
        {
            originalLogo = new Bitmap(logoFilePath);
            logoBox!.Image = new Bitmap(originalLogo);
            return;
        }
        catch { /* fallback below */ }
    }

    // Fallback: Draw lightning bolt
    originalLogo = new Bitmap(32, 32);
    using (var g = Graphics.FromImage(originalLogo))
    {
        g.Clear(Color.Transparent);
        var boltPath = new GraphicsPath();  // Renamed from 'path' to 'boltPath'
        boltPath.AddLines(new Point[] {
            new Point(10, 5), new Point(14, 12), new Point(10, 18),
            new Point(18, 12), new Point(14, 18), new Point(18, 25)
        });
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPath(Brushes.Cyan, boltPath);
    }
    logoBox!.Image = new Bitmap(originalLogo);
}

        // ---------- Rounded Corners ----------
        private void ApplyRoundedCorners()
        {
            int radius = 20;
            var region = CreateRoundRectRgn(0, 0, this.Width, this.Height, radius, radius);
            SetWindowRgn(this.Handle, region, true);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (this.WindowState != FormWindowState.Minimized)
                ApplyRoundedCorners();
        }

        // ---------- Logo Animation ----------
        private void StartLogoAnimation()
        {
            if (originalLogo == null) return;

            logoTimer = new System.Windows.Forms.Timer { Interval = 50 };
            logoTimer.Tick += LogoTimer_Tick;
            logoTimer.Start();
        }

        // private void LogoTimer_Tick(object? sender, EventArgs e)
        // {
        //     if (originalLogo == null || logoBox?.Image == null) return;

        //     logoAngle += 2f;
        //     if (logoAngle >= 360f) logoAngle = 0f;

        //     // Pulsing glow
        //     float pulse = (float)(Math.Sin(logoAngle * Math.PI / 180f) * 0.3 + 0.7);
        //     int alpha = (int)(pulse * 255);

        //     using var bmp = new Bitmap(originalLogo.Width, originalLogo.Height);
        //     using var g = Graphics.FromImage(bmp);
        //     g.Clear(Color.Transparent);

        //     var matrix = new ColorMatrix { Matrix33 = alpha / 255f };
        //     var attributes = new ImageAttributes();
        //     attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

        //     g.DrawImage(originalLogo, new Rectangle(0, 0, bmp.Width, bmp.Height),
        //         0, 0, originalLogo.Width, originalLogo.Height, GraphicsUnit.Pixel, attributes);

        //     // Dispose old image
        //     var old = logoBox.Image;
        //     logoBox.Image = bmp;
        //     old?.Dispose();

        //     logoBox.Invalidate();
        // }

        private void LogoTimer_Tick(object? sender, EventArgs e)
{
    if (logoBox?.Image == null) return;

    logoAngle += 2f;
    if (logoAngle >= 360f) logoAngle = 0f;

    logoBox.Refresh();
}


        // ---------- IconButton ----------
private IconButton IconBtn(IconChar icon)
{
    var b = new IconButton
    {
        IconChar = icon,
        IconColor = Color.FromArgb(32, 27, 95), // your purple
        IconSize = 14,
        Width = 45,
        Height = 30,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.Transparent,
        Margin = new Padding(0)
    };

    b.FlatAppearance.BorderSize = 0;
    b.FlatAppearance.MouseOverBackColor = Color.FromArgb(230, 225, 250); // 💜 soft purple hover
    b.FlatAppearance.MouseDownBackColor = Color.FromArgb(210, 200, 240); // 💜 pressed color
    b.Cursor = Cursors.Hand;
b.MouseEnter += (s, e) => b.IconColor = Color.FromArgb(50, 40, 120);  // darker purple
b.MouseLeave += (s, e) => b.IconColor = Color.FromArgb(32, 27, 95);   // restore

    return b;
}


        // ---------- Maximize / Restore ----------
        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Normal)
            {
                WindowState = FormWindowState.Maximized;
                maxBtn!.IconChar = IconChar.WindowRestore;
            }
            else
            {
                WindowState = FormWindowState.Normal;
                maxBtn!.IconChar = IconChar.Square;
            }
        }

        private void Form1_SizeChanged(object? s, EventArgs e)
        {
            maxBtn!.IconChar = WindowState == FormWindowState.Maximized
                ? IconChar.WindowRestore
                : IconChar.Square;
        }

        // ---------- Drag ----------
        private void TitleBar_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            logoTimer?.Stop();
            logoTimer?.Dispose();
            originalLogo?.Dispose();
            base.OnFormClosed(e);
        }
    }
}