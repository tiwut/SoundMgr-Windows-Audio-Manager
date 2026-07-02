using System.Diagnostics;
using System.Management;

namespace SoundMgr.Core;

public class BluetoothProfileService
{
    public record BluetoothDevice(string Name, string InstanceId, string HfpInstanceId, bool IsHfpEnabled);

    public event EventHandler<string>? StatusChanged;

    public List<BluetoothDevice> GetBluetoothAudioDevices()
    {
        var results = new List<BluetoothDevice>();

        try
        {
            
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_PnPEntity WHERE PNPClass = 'AudioEndpoint' OR PNPClass = 'Bluetooth'");

            var allDevices = searcher.Get().Cast<ManagementObject>().ToList();

            var hfpDevices = allDevices
                .Where(d => IsHfpDevice(d))
                .ToList();

            foreach (var hfp in hfpDevices)
            {
                var hfpName     = hfp["Name"]?.ToString() ?? "";
                var hfpId       = hfp["DeviceID"]?.ToString() ?? "";
                var hfpStatus   = hfp["ConfigManagerErrorCode"]?.ToString();
                bool isEnabled  = hfpStatus == "0"; 

                var baseName = ExtractBaseName(hfpName);
                var a2dpDevice = allDevices
                    .FirstOrDefault(d => !IsHfpDevice(d) &&
                                         (d["Name"]?.ToString() ?? "").Contains(baseName, StringComparison.OrdinalIgnoreCase));

                results.Add(new BluetoothDevice(
                    Name: baseName,
                    InstanceId: a2dpDevice?["DeviceID"]?.ToString() ?? hfpId,
                    HfpInstanceId: hfpId,
                    IsHfpEnabled: isEnabled
                ));
            }

            return results.DistinctBy(d => d.Name).ToList();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[BT] GetBluetoothAudioDevices error: {ex.Message}");
            return results;
        }
    }

    public bool DisableHfp(string hfpInstanceId)
    {
        return ToggleHfpDevice(hfpInstanceId, enable: false);
    }

    public bool EnableHfp(string hfpInstanceId)
    {
        return ToggleHfpDevice(hfpInstanceId, enable: true);
    }

    private bool ToggleHfpDevice(string instanceId, bool enable)
    {
        try
        {
            
            var action = enable ? "Enable-PnpDevice" : "Disable-PnpDevice";
            var script = $"{action} -InstanceId '{EscapeId(instanceId)}' -Confirm:$false";

            using var proc = new Process();
            proc.StartInfo = new ProcessStartInfo
            {
                FileName        = "powershell.exe",
                Arguments       = $"-NonInteractive -Command \"{script}\"",
                UseShellExecute = true,   
                Verb            = "RunAs",
                CreateNoWindow  = false,
                WindowStyle     = System.Diagnostics.ProcessWindowStyle.Hidden,
            };

            proc.Start();
            proc.WaitForExit(10000);

            bool success = proc.ExitCode == 0;
            var msg = success
                ? $"HFP {(enable ? "enabled" : "disabled")} for device"
                : $"Failed to {(enable ? "enable" : "disable")} HFP (exit code {proc.ExitCode})";

            StatusChanged?.Invoke(this, msg);
            Debug.WriteLine($"[BT] {msg}: {instanceId}");
            return success;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[BT] ToggleHfpDevice error: {ex.Message}");
            StatusChanged?.Invoke(this, $"Error: {ex.Message}");
            return false;
        }
    }

    private static bool IsHfpDevice(ManagementObject d)
    {
        var name = d["Name"]?.ToString()?.ToLower() ?? "";
        return name.Contains("hands-free") || name.Contains("handsfree") ||
               name.Contains("hfp") || name.Contains("hsp") ||
               (name.Contains("headset") && !name.Contains("stereo"));
    }

    private static string ExtractBaseName(string hfpName)
    {
        
        return hfpName
            .Replace("Hands-Free", "", StringComparison.OrdinalIgnoreCase)
            .Replace("HandsFree", "", StringComparison.OrdinalIgnoreCase)
            .Replace("HFP", "", StringComparison.OrdinalIgnoreCase)
            .Replace("()", "")
            .Trim(' ', '-', '–', '(', ')');
    }

    private static string EscapeId(string id) =>
        id.Replace("'", "''").Replace("\\", "\\\\");
}
