using BlackmagicHidAuth;
using System.Text.Json;
using static Black_Magic_Keyboard_To_Vmix_Replay.HidEvents;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Black_Magic_Keyboard_To_Vmix_Replay
{



    public partial class Form1 : Form
    {


        private readonly Label lblPosition;
        private readonly Label lblDelta;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private bool reallyClosing = false;

        private readonly HttpClient httpClient = new HttpClient();
        private readonly HidAuthenticator authenticator;
        private CancellationTokenSource? applicationCts;
        private Task? connectionTask;

        private readonly Dictionary<string, string> buttonMap =
        new Dictionary<string, string>();
        private readonly string buttonMapFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "buttonmap.json");
        private bool learningButton = false;
        private string? lastHidReport = null;

        private readonly ComboBox cmbAction;


        private Form? learnDialog;
        private string? pendingHidReport;
        private bool closing;

        public double JogInputMin = 7420;
        public double JogInputMax = 104087.0;


        public bool ShowLogging = false;

        public Form1()
        {
            InitializeComponent();
            trayMenu = new ContextMenuStrip();


            trayMenu.Items.Add("Exit", null, TrayExit_Click);

            trayIcon = new NotifyIcon
            {
                Text = "Blackmagic Keyboard to vMix",
                Icon = this.Icon,
                ContextMenuStrip = trayMenu,
                Visible = true
            };

            trayIcon.MouseClick += TrayIcon_MouseClick;

            authenticator = new HidAuthenticator();
            authenticator.JogMoved += Authenticator_JogMoved;
            authenticator.KeyPressed += Authenticator_KeyPressed;
            lstMappings.KeyDown += LstMappings_KeyDown;
            FormClosing += MainForm_FormClosing;

            LoadButtonMap();

            Shown += MainForm_Shown;
        }
        private void LstMappings_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;

            if (lstMappings.SelectedItem == null)
                return;

            string selected =
                lstMappings.SelectedItem.ToString() ?? "";

            int separator =
                selected.IndexOf(" -> ");

            if (separator < 0)
                return;

            string report =
                selected[..separator].Trim();

            if (!buttonMap.TryGetValue(
                report,
                out string? endpoint))
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;

            AskForEndpoint(
                report,
                endpoint
            );
        }
        private void TrayIcon_MouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                TrayOpen_Click(sender, e);
            }
        }
        private async void Authenticator_JogMoved(object? sender, JogMovedEventArgs e)
        {
            try
            {
                double jogValue = e.Position;
                double magnitude = Math.Abs(jogValue);

                if (magnitude < JogInputMin)
                {
                    if (jogValue >= 0)
                    {
                        // FORWARD small jog
                        string url =
                            "http://localhost:8088/API/?Function=ReplayJumpFrames&Value=1";

                        using HttpResponseMessage response =
                            await httpClient.GetAsync(url);

                    }
                    else
                    {
                        // REVERSE small jog
                        string url =
                            "http://localhost:8088/API/?Function=ReplayJumpFrames&Value=-1";

                        using HttpResponseMessage response =
                            await httpClient.GetAsync(url);

                    }

                    return;
                }

                // -----------------------------------------------------
                // 3000+ = scaled jog
                // -----------------------------------------------------

                int scaled = (int)ScaleJogValue(jogValue);

                if (jogValue >= 0)
                {
                    // FORWARD
                    string url =
                        $"http://localhost:8088/API/?Function=ReplayFastForward&Value={scaled}";

                    using HttpResponseMessage response =
                        await httpClient.GetAsync(url);
                }
                else
                {
                    // REVERSE
                    string url =
                        $"http://localhost:8088/API/?Function=ReplayFastBackward&Value={scaled}";

                    using HttpResponseMessage response =
                        await httpClient.GetAsync(url);
                }


            }
            catch (Exception ex)
            {
                Log($"HTTP JOG ERROR: {ex.Message}");
            }
        }
        private void LstMappings_DoubleClick(object? sender, EventArgs e)
        {
            if (lstMappings.SelectedItem == null)
                return;

            string selected =
                lstMappings.SelectedItem.ToString() ?? "";

            int separator =
                selected.IndexOf(" -> ");

            if (separator < 0)
                return;

            string report =
                selected[..separator].Trim();

            if (!buttonMap.TryGetValue(
                report,
                out string? endpoint))
            {
                return;
            }

            AskForEndpoint(
                report,
                endpoint
            );
        }
        private double ScaleJogValue(double positionChange)
        {
            double magnitude = Math.Abs(positionChange);

            if (magnitude < JogInputMin)
                return 0;

            if (magnitude >= JogInputMax)
                return 30;

            double scaled =
                1 + ((magnitude - JogInputMin) / (JogInputMax - JogInputMin)) * (30 - 1);

            return scaled;
        }
        private void SelectMapping(string report)
        {
            if (InvokeRequired)
            {
                BeginInvoke(
                    new Action<string>(SelectMapping),
                    report
                );

                return;
            }

            for (int i = 0; i < lstMappings.Items.Count; i++)
            {
                string item =
                    lstMappings.Items[i]?.ToString() ?? "";

                int separator =
                    item.IndexOf(" -> ");

                if (separator < 0)
                    continue;

                string itemReport =
                    item[..separator].Trim();

                if (string.Equals(
                    itemReport,
                    report,
                    StringComparison.OrdinalIgnoreCase))
                {
                    lstMappings.SelectedIndex = i;
                    lstMappings.TopIndex = i;

                    return;
                }
            }

            // Unknown button:
            // Do NOT clear the current selection.
        }
        private void BtnLearn_Click(object? sender, EventArgs e)
        {
            if (learningButton)
                return;

            learningButton = true;
            pendingHidReport = null;

            learnDialog = new Form
            {
                Text = "Learn HID Button",
                Width = 450,
                Height = 170,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };

            Label label = new Label
            {
                Text = "Press the HID button you want to assign.",
                Left = 25,
                Top = 25,
                Width = 380,
                Height = 30,
                Font = new Font(FontFamily.GenericSansSerif, 10)
            };

            Button cancelButton = new Button
            {
                Text = "Cancel",
                Left = 325,
                Top = 75,
                Width = 80,
                Height = 30
            };

            cancelButton.Click += (s, args) =>
            {
                learningButton = false;
                pendingHidReport = null;

                learnDialog?.Close();
                learnDialog = null;



                Log("LEARN MODE: Cancelled.");
            };

            learnDialog.Controls.Add(label);
            learnDialog.Controls.Add(cancelButton);



            Log(
                "LEARN MODE: Waiting for next HID button."
            );

            learnDialog.Show(this);
        }
        private async void Authenticator_KeyPressed(object? sender, KeyPressedEventArgs e)
        {
            try
            {
                string report =
                    Convert.ToHexString(e.Report)
                        .ToUpperInvariant();
                SelectMapping(report);
                lastHidReport = report;



                Log($"HID BUTTON: {report}");

                // -------------------------------------------------
                // LEARNING MODE
                // -------------------------------------------------

                // -------------------------------------------------
                // LEARNING MODE
                // -------------------------------------------------

                if (learningButton)
                {
                    learningButton = false;

                    pendingHidReport = report;

                    Log(
                        $"LEARNED HID REPORT: {report}"
                    );

                    // Close "Press button" popup immediately
                    BeginInvoke(new Action(() =>
                    {
                        if (learnDialog != null)
                        {
                            learnDialog.Close();
                            learnDialog.Dispose();
                            learnDialog = null;
                        }



                        // Now ask for the endpoint
                        AskForEndpoint(report);
                    }));

                    return;
                }

                // -------------------------------------------------
                // NORMAL OPERATION
                // -------------------------------------------------

                if (buttonMap.TryGetValue(
                    report,
                    out string? endpoint))
                {
                    Log(
                        $"Sending: {"http://localhost:8088/API/?" + endpoint}"
                    );

                    using HttpResponseMessage response =
                        await httpClient.GetAsync("http://localhost:8088/API/?"+endpoint);

                    Log(
                        $"HTTP {(int)response.StatusCode}"
                    );

                    return;
                }

                Log(
                    $"Unknown HID button: {report}"
                );
            }
            catch (Exception ex)
            {
                Log(
                    $"HTTP KEY ERROR: {ex.Message}"
                );
            }
        }
        private void AskForEndpoint(string report, string? existingEndpoint = null)
        {
            bool isEditing =
                !string.IsNullOrWhiteSpace(existingEndpoint);

            using Form dialog = new Form
            {
                Text = isEditing
                    ? "Edit HID Button"
                    : "Assign HID Button",

                Width = 650,
                Height = 230,

                StartPosition =
                    FormStartPosition.CenterParent,

                FormBorderStyle =
                    FormBorderStyle.FixedDialog,

                MaximizeBox = false,
                MinimizeBox = false
            };

            Label reportLabel = new Label
            {
                Text = $"HID Button: {report}",
                Left = 20,
                Top = 20,
                Width = 590,
                Height = 25
            };

            Label endpointLabel = new Label
            {
                Text = "http://localhost:8088/API/?",
                Left = 20,
                Top = 65,
                Width = 190,
                Height = 25
            };

            TextBox endpointBox = new TextBox
            {
                Left = 210,
                Top = 62,
                Width = 395,
                Height = 25,
                Text = existingEndpoint ?? ""
            };

            Button saveButton = new Button
            {
                Text = "Save",
                Left = 350,
                Top = 110,
                Width = 80,
                Height = 30
            };

            Button deleteButton = new Button
            {
                Text = "Delete",
                Left = 440,
                Top = 110,
                Width = 80,
                Height = 30,
                Visible = isEditing
            };

            Button cancelButton = new Button
            {
                Text = "Cancel",
                Left = 530,
                Top = 110,
                Width = 80,
                Height = 30
            };

            // -------------------------------------------------
            // SAVE
            // -------------------------------------------------

            saveButton.Click += (s, e) =>
            {
                string endpoint =
                    endpointBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(endpoint))
                {
                    MessageBox.Show(
                        dialog,
                        "Please enter an HTTP endpoint.",
                        "Invalid Endpoint",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    return;
                }



                buttonMap[report] = endpoint;

                SaveButtonMap();

                RefreshMappingList();

                Log(
                    $"MAPPED: {report} -> {endpoint}"
                );



                dialog.Close();
            };

            // -------------------------------------------------
            // DELETE
            // -------------------------------------------------

            deleteButton.Click += (s, e) =>
            {
                DialogResult result =
                    MessageBox.Show(
                        dialog,
                        $"Delete the mapping for HID button {report}?",
                        "Delete Mapping",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning
                    );

                if (result != DialogResult.Yes)
                    return;

                if (buttonMap.Remove(report))
                {
                    SaveButtonMap();

                    RefreshMappingList();

                    Log(
                        $"DELETED MAPPING: {report}"
                    );


                }

                dialog.Close();
            };

            // -------------------------------------------------
            // CANCEL
            // -------------------------------------------------

            cancelButton.Click += (s, e) =>
            {
                dialog.Close();
            };

            dialog.Controls.Add(reportLabel);
            dialog.Controls.Add(endpointLabel);
            dialog.Controls.Add(endpointBox);
            dialog.Controls.Add(saveButton);
            dialog.Controls.Add(deleteButton);
            dialog.Controls.Add(cancelButton);

            dialog.AcceptButton = saveButton;
            dialog.CancelButton = cancelButton;

            dialog.ShowDialog(this);
        }
        private void SaveButtonMap()
        {
            try
            {
                string json =
                    JsonSerializer.Serialize(
                        buttonMap,
                        new JsonSerializerOptions
                        {
                            WriteIndented = true
                        });

                File.WriteAllText(
                    buttonMapFile,
                    json
                );

                Log(
                    $"Button map saved: {buttonMapFile}"
                );
            }
            catch (Exception ex)
            {
                Log(
                    $"ERROR saving button map: {ex.Message}"
                );
            }
        }
        private void LoadButtonMap()
        {
            try
            {
                if (!File.Exists(buttonMapFile))
                {
                    Log("No buttonmap.json found.");
                    return;
                }

                string json =
                    File.ReadAllText(buttonMapFile);

                Dictionary<string, string>? loaded =
                    JsonSerializer.Deserialize<
                        Dictionary<string, string>
                    >(json);

                if (loaded == null)
                    return;

                buttonMap.Clear();

                foreach (var item in loaded)
                {
                    buttonMap[item.Key] = item.Value;
                }

                Log(
                    $"Loaded {buttonMap.Count} button mappings."
                );

                RefreshMappingList();
            }
            catch (Exception ex)
            {
                Log(
                    $"ERROR loading button map: {ex.Message}"
                );
            }
        }
        private void RefreshMappingList()
        {
            if (InvokeRequired)
            {
                BeginInvoke(
                    new Action(RefreshMappingList)
                );

                return;
            }

            lstMappings.Items.Clear();

            foreach (var item in buttonMap)
            {
                lstMappings.Items.Add(
                    $"{item.Key}  ->  {item.Value}"
                );
            }
        }
        private void MainForm_Shown(object? sender, EventArgs e)
        {
            applicationCts =
                new CancellationTokenSource();

            connectionTask =
                Task.Run(() =>
                    ConnectionLoopAsync(
                        applicationCts.Token
                    )
                );
        }
        private async Task ConnectionLoopAsync(CancellationToken cancellationToken)
        {
            Log("Application started.");
            Log("Automatic HID connection enabled.");

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // -------------------------------------------------
                    // Already connected?
                    // -------------------------------------------------

                    if (!authenticator.IsOpen)
                    {
                        UpdateStatus("Searching for keyboard...");

                        Log("");
                        Log("Searching for Blackmagic keyboard...");

                        bool connected =
                            authenticator.OpenVendorInterface(Log);

                        if (!connected)
                        {
                            UpdateStatus(
                                "Keyboard not connected - retrying..."
                            );

                            await Task.Delay(
                                2000,
                                cancellationToken
                            );

                            continue;
                        }

                        UpdateStatus("Keyboard connected");

                        Log("Keyboard connected.");

                        // -------------------------------------------------
                        // Authenticate
                        // -------------------------------------------------

                        UpdateStatus(
                            "Authenticating keyboard..."
                        );

                        Log("Starting authentication...");

                        bool authenticated =
                            authenticator.Authenticate(Log);

                        if (!authenticated)
                        {
                            Log(
                                "Authentication failed."
                            );

                            UpdateStatus(
                                "Authentication failed - retrying..."
                            );

                            authenticator.Close();

                            await Task.Delay(
                                2000,
                                cancellationToken
                            );

                            continue;
                        }

                        UpdateStatus(
                            "Authenticated - listening"
                        );

                        Log(
                            "Authentication successful."
                        );

                        // -------------------------------------------------
                        // Listen
                        // -------------------------------------------------

                        await authenticator.ListenAsync(
                            Log,
                            cancellationToken
                        );

                        // If ListenAsync returns without cancellation,
                        // the HID device probably disconnected.

                        if (!cancellationToken.IsCancellationRequested)
                        {
                            Log(
                                "HID listener stopped."
                            );

                            authenticator.Close();

                            UpdateStatus(
                                "Keyboard disconnected - reconnecting..."
                            );

                            await Task.Delay(
                                1000,
                                cancellationToken
                            );
                        }
                    }
                    else
                    {
                        await Task.Delay(
                            250,
                            cancellationToken
                        );
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log(
                        $"Connection error: {ex.Message}"
                    );

                    authenticator.Close();

                    UpdateStatus(
                        "Connection lost - retrying..."
                    );

                    try
                    {
                        await Task.Delay(
                            2000,
                            cancellationToken
                        );
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }

            Log("Connection loop stopped.");
        }
        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            // If we're not actually exiting, cancel the close
            // and hide the window instead.
            if (!reallyClosing)
            {
                e.Cancel = true;
                Hide();


                return;
            }

            // This is a real application shutdown.
            closing = true;
            StopApplication();
        }
        private void TrayOpen_Click(object? sender, EventArgs e)
        {
            Show();

            WindowState = FormWindowState.Normal;
            BringToFront();
            Activate();
        }
        private void TrayExit_Click(object? sender, EventArgs e)
        {
            reallyClosing = true;

            trayIcon.Visible = false;
            trayIcon.Dispose();

            Close();
        }
        private void StopApplication()
        {
            if (closing)
            {
                applicationCts?.Cancel();

                authenticator.Close();

                return;
            }

            closing = true;

            Log("Stopping application...");

            applicationCts?.Cancel();

            // Immediately close the HID handle.
            authenticator.Close();

            Log("HID device closed.");

            UpdateStatus("Stopped");
        }
        private void UpdateStatus(string text)
        {
            if (IsDisposed)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(
                        new Action<string>(UpdateStatus),
                        text
                    );
                }
                catch
                {
                    // Form is shutting down.
                }

                return;
            }

            lblStatus.Text = text;
        }
        private void Log(string message)
        {
            if (!ShowLogging)
            {
                return;
            }
            if (IsDisposed || closing)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(
                        new Action<string>(Log),
                        message
                    );
                }
                catch
                {
                    // Form is shutting down.
                }

                return;
            }

            txtLog.AppendText(
                $"[{DateTime.Now:HH:mm:ss.fff}] " +
                message +
                Environment.NewLine
            );

            txtLog.SelectionStart =
                txtLog.TextLength;

            txtLog.ScrollToCaret();

            ParseJogData(message);
        }
        private void ParseJogData(string message)
        {
            if (!message.StartsWith("Position:"))
                return;

            try
            {
                string rest =
                    message["Position:".Length..]
                        .Trim();

                int deltaIndex =
                    rest.IndexOf("Delta:");

                if (deltaIndex < 0)
                    return;

                string positionText =
                    rest[..deltaIndex].Trim();

                rest =
                    rest[
                        (deltaIndex + "Delta:".Length)..
                    ].Trim();

                int speedIndex =
                    rest.IndexOf("Speed:");

                if (speedIndex < 0)
                    return;

                string deltaText =
                    rest[..speedIndex].Trim();

                string speedText =
                    rest[
                        (speedIndex + "Speed:".Length)..
                    ]
                    .Replace("counts/sec", "")
                    .Trim();

                if (int.TryParse(
                    positionText,
                    out int position))
                {
                    lblPosition.Text =
                        $"Position: {position}";
                }

                if (int.TryParse(
                    deltaText,
                    out int delta))
                {
                    lblDelta.Text =
                        $"Delta: {delta}";
                }

                if (double.TryParse(
                    speedText,
                    out double speed))
                {

                }
            }
            catch
            {
                // Ignore malformed log lines.
            }
        }
        private void turnDebuggingOnToolStripMenuItem_Click(object sender, EventArgs e)
        {
            txtLog.Visible = true;
            label2.Visible = true;
            ShowLogging = true;
            this.ClientSize = new Size(1320, 736);
        }
        private void turnDebuggingOFFToolStripMenuItem_Click(object sender, EventArgs e)
        {
            txtLog.Visible = false;
            label2.Visible = false;
            ShowLogging = false;
            this.ClientSize = new Size(1320, 444);
        }
        private void helpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show("To map a kay, click 'Map Key' then push the key. Then enter the HTTP get url you want sendt evey time the key is pushed. \n\n" +
                "To edit a mapping of a key double click the command you want to edit then in the box that appears you can edit or deleate it.");
        }
    }
}