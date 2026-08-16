using HidSharp;
using System.Diagnostics;
using System.Windows.Forms;
using static Black_Magic_Keyboard_To_Vmix_Replay.HidEvents;

namespace BlackmagicHidAuth;

public sealed class HidAuthenticator : IDisposable
{
    public event EventHandler<KeyPressedEventArgs>? KeyPressed;
    public event EventHandler<JogMovedEventArgs>? JogMoved;

    private const int VID = 0x1EDB;
    private const int PID = 0xDA0B;


    private const int AUTH_REFRESH_SECONDS = 60;

    private static readonly ulong[] AUTH_EVEN_TBL =
    {
        0x3AE1206F97C10BC8,
        0x2A9AB32BEBF244C6,
        0x20A6F8B8DF9ADF0A,
        0xAF80ECE52CFC1719,
        0xEC2EE2F7414FD151,
        0xB055ADFD73344A15,
        0xA63D2E3059001187,
        0x751BF623F42E0DDE,
    };

    private static readonly ulong[] AUTH_ODD_TBL =
    {
        0x3E22B34F502E7FDE,
        0x24656B981875AB1C,
        0xA17F3456DF7BF8C3,
        0x6DF72E1941AEF698,
        0x72226F011E66AB94,
        0x3831A3C606296B42,
        0xFD7FF81881332C89,
        0x61A3F6474FF236C6,
    };
    public void ResetAuthentication()
    {
        if (_stream == null)
            return;

        try
        {
            byte[] resetReport =
            {
            0x06,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00,
            0x00
        };

            _stream.SetFeature(resetReport);
        }
        catch
        {
            // The device may already be disconnected.
            // Nothing to do during shutdown.
        }
    }
    private const ulong MASK = 0xA79A63F585D37BF0;

    private HidDevice? _device;
    private HidStream? _stream;

    public bool IsOpen => _stream != null;

    public string? DeviceDescription =>_device?.GetProductName();

    // ---------------------------------------------------------
    // Authentication algorithm
    // ---------------------------------------------------------

    private static ulong Rol8(ulong v)
    {
        return (v << 56) | (v >> 8);
    }

    private static ulong Rol8N(ulong v, int n)
    {
        for (int i = 0; i < n; i++)
            v = Rol8(v);

        return v;
    }

    private static ulong BmdKbdAuth(ulong challenge)
    {
        int n = (int)(challenge & 7);

        ulong v = Rol8N(challenge, n);

        bool condition =
            (v & 1UL) ==
            ((0x78UL >> n) & 1UL);

        ulong k;

        if (condition)
        {
            k = AUTH_EVEN_TBL[n];
        }
        else
        {
            v ^= Rol8(v);
            k = AUTH_ODD_TBL[n];
        }

        return v ^ (Rol8(v) & MASK) ^ k;
    }

    // ---------------------------------------------------------
    // Find and open Blackmagic vendor interface
    // ---------------------------------------------------------

    public bool OpenVendorInterface(Action<string> log)
    {
        Close();


        log("Searching for Blackmagic HID device...");


        var devices = DeviceList.Local
            .GetHidDevices(VID, PID)
            .ToList();

        log($"Found {devices.Count} HID interface(s).");

        if (devices.Count == 0)
        {
            log(
                $"No Blackmagic device found. " 
            );

            return false;
        }

        foreach (var device in devices)
        {

            log($"Trying To Connect To Device: {device}");


            try
            {
                if (!device.TryOpen(out HidStream? stream))
                {
                    log("Could not open interface.");
                    continue;
                }

                log("Interface opened.");

                // ------------------------------------------------
                // IMPORTANT:
                //
                // Instead of using UsagePage, test whether this
                // interface responds to the Blackmagic feature
                // report.
                // ------------------------------------------------

                byte[] report = new byte[10];
                report[0] = 0x06;

                try
                {
                    stream.GetFeature(report);


                    // The Blackmagic keyboard should respond with:
                    //
                    // 06 00 xx xx xx xx xx xx xx xx
                    //
                    if (report.Length >= 2 &&
                        report[0] == 0x06 &&
                        report[1] == 0x00)
                    {
                        log( "Found Auth Interface");

                        _device = device;
                        _stream = stream;

                        _stream.ReadTimeout = 10;

                        log("Device connected successfully.");

                        return true;
                    }

                    

                    stream.Dispose();
                }
                catch (Exception ex)
                {
                    log(
                        $"GetFeature failed: {ex.Message}"
                    );

                    stream.Dispose();
                }
            }
            catch (Exception ex)
            {
                log($"Open failed: {ex.Message}");
            }
        }

        log("");
        log(
            "Could not find the Authentication Blackmagic Interface"
        );

        return false;
    }

    // ---------------------------------------------------------
    // Authentication
    // ---------------------------------------------------------

    public bool Authenticate(Action<string> log)
    {
        if (_stream == null)
        {
            log("HID device is not open.");
            return false;
        }

        try
        {
            log("Starting Blackmagic authentication...");


            byte[] resetReport =
            {
                0x06,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00
            };

            _stream.SetFeature(resetReport);

            // -------------------------------------------------
            // Read keyboard challenge
            // -------------------------------------------------

            log("Reading keyboard challenge...");

            byte[] data = GetFeatureReport(6, 10);

            log($"Challenge report: {Hex(data)}");

            if (data.Length < 10)
            {
                log("Challenge report is too short.");
                return false;
            }

            if (data[0] != 0x06 || data[1] != 0x00)
            {
                log("Unexpected challenge report header.");
                return false;
            }

            ulong challenge = ReadUInt64LittleEndian(data, 2);

            log($"Challenge: 0x{challenge:X16}");

            // -------------------------------------------------
            // Send application challenge
            // -------------------------------------------------

            log("Sending application challenge...");

            byte[] applicationChallenge =
            {
                0x06,
                0x01,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00,
                0x00
            };

            _stream.SetFeature(applicationChallenge);

            // -------------------------------------------------
            // Read keyboard response
            // -------------------------------------------------

            log("Reading keyboard response...");

            data = GetFeatureReport(6, 10);

            log($"Response report: {Hex(data)}");

            if (data.Length < 10)
            {
                log(" Response report is too short.");
                return false;
            }

            if (data[0] != 0x06 || data[1] != 0x02)
            {
                log("Unexpected response report header.");
                return false;
            }

            // -------------------------------------------------
            // Calculate response
            // -------------------------------------------------

            ulong response = BmdKbdAuth(challenge);

            log($"Calculated response: 0x{response:X16}");

            // -------------------------------------------------
            // Send response
            // -------------------------------------------------

            log("Sending authentication response...");

            byte[] responseReport = new byte[10];

            responseReport[0] = 0x06;
            responseReport[1] = 0x03;

            WriteUInt64LittleEndian(
                responseReport,
                2,
                response
            );

            log($"TX: {Hex(responseReport)}");

            _stream.SetFeature(responseReport);

            // -------------------------------------------------
            // Read status
            // -------------------------------------------------

            log("Reading authentication status...");

            data = GetFeatureReport(6, 10);

            log($"Status report: {Hex(data)}");

            if (data.Length >= 2 &&
                data[0] == 0x06 &&
                data[1] == 0x04)
            {
                ushort timeout = (ushort)(
                    data[2] |
                    (data[3] << 8)
                );

                log("Authentication status received!");
                log($"Authentication timeout: {timeout}");
            }
            else
            {
                log("Unexpected authentication status.");
            }

            log("Authentication complete.");

            return true;
        }
        catch (Exception ex)
        {
            log($"Authentication error: {ex.Message}");
            return false;
        }
    }

    private byte[] GetFeatureReport(byte reportId, int length)
    {
        if (_stream == null)
            throw new InvalidOperationException(
                "HID device is not open."
            );

        byte[] buffer = new byte[length];

        // HIDSharp expects the report ID in byte 0.
        buffer[0] = reportId;

        // GetFeature() fills the supplied buffer.
        // It returns void.
        _stream.GetFeature(buffer);

        return buffer;
    }

    // ---------------------------------------------------------
    // Input reports
    // ---------------------------------------------------------

    public async Task ListenAsync(
        Action<string> log,
        CancellationToken cancellationToken)
    {
        if (_stream == null)
            throw new InvalidOperationException("HID device is not open.");

        var stopwatch = Stopwatch.StartNew();

        double lastTime = stopwatch.Elapsed.TotalSeconds;

        int? lastPosition = null;

        double lastAuthTime = stopwatch.Elapsed.TotalSeconds;

        byte[] buffer = new byte[1024];

        log("Connected To Blackmagic HDI Device");


        while (!cancellationToken.IsCancellationRequested)
        {
            double now = stopwatch.Elapsed.TotalSeconds;

            // -------------------------------------------------
            // Refresh authentication
            // -------------------------------------------------

            if (now - lastAuthTime >= AUTH_REFRESH_SECONDS)
            {

                bool success = Authenticate(log);



                lastAuthTime = stopwatch.Elapsed.TotalSeconds;

                // Reset timing after authentication.
                lastTime = lastAuthTime;
            }

            // -------------------------------------------------
            // Read HID input
            // -------------------------------------------------

            try
            {
                int length = _stream.Read(
                    buffer,
                    0,
                    buffer.Length
                );

                if (length > 0)
                {
                    now = stopwatch.Elapsed.TotalSeconds;

                    double dt = now - lastTime;

                    lastTime = now;

                    byte[] data = buffer[..length];

                    // Jog wheel report
                    if (data.Length >= 6 && data[0] == 0x03)
                    {
                        int position = BitConverter.ToInt32(
                            data,
                            2
                        );

                        if (lastPosition == null)
                        {
                            lastPosition = position;


                        }
                        else
                        {
                            int delta =
                                position - lastPosition.Value;

                            double speed =
                                dt > 0
                                    ? delta / dt
                                    : 0.0;



                            // ---------------------------------------------
                            // Notify application
                            // ---------------------------------------------

                            JogMoved?.Invoke(
                                this,
                                new JogMovedEventArgs(
                                    position,
                                    delta,
                                    speed
                                )
                            );

                            lastPosition = position;
                        }
                    }
                    else
                    {
                        log(Hex(data));

                        KeyPressed?.Invoke(
                            this,
                            new KeyPressedEventArgs(
                                data.ToArray()
                            )
                        );
                    }
                }
            }
            catch (TimeoutException)
            {
                // No HID report available right now.
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            await Task.Delay(1, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    // ---------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------

    private static ulong ReadUInt64LittleEndian(
        byte[] data,
        int offset)
    {
        return
            ((ulong)data[offset + 0]) |
            ((ulong)data[offset + 1] << 8) |
            ((ulong)data[offset + 2] << 16) |
            ((ulong)data[offset + 3] << 24) |
            ((ulong)data[offset + 4] << 32) |
            ((ulong)data[offset + 5] << 40) |
            ((ulong)data[offset + 6] << 48) |
            ((ulong)data[offset + 7] << 56);
    }

    private static void WriteUInt64LittleEndian(
        byte[] data,
        int offset,
        ulong value)
    {
        data[offset + 0] = (byte)value;
        data[offset + 1] = (byte)(value >> 8);
        data[offset + 2] = (byte)(value >> 16);
        data[offset + 3] = (byte)(value >> 24);
        data[offset + 4] = (byte)(value >> 32);
        data[offset + 5] = (byte)(value >> 40);
        data[offset + 6] = (byte)(value >> 48);
        data[offset + 7] = (byte)(value >> 56);
    }

    private static string Hex(byte[] data)
    {
        return string.Join(
            " ",
            data.Select(x => x.ToString("X2"))
        );
    }

    public void Close()
    {
        try
        {
            ResetAuthentication();
        }
        catch
        {
            // Ignore shutdown errors.
        }

        try
        {
            _stream?.Dispose();
        }
        catch
        {
            // Ignore shutdown errors.
        }

        _stream = null;
        _device = null;
    }

    public void Dispose()
    {
        Close();
    }
}