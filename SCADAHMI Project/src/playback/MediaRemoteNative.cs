using System.Runtime.InteropServices;

namespace SCADAHMI_Project;

/// <summary>
/// P/Invoke declarations for libSCADAHMI_macOS.dylib, which is built from
/// "SCADAHMI Integrations/native/macos/MediaRemote.mm" and copied next to this
/// assembly by the build. Nothing here posts keyboard or media-key events.
/// </summary>
internal static unsafe partial class MediaRemoteNative
{
    private const string Library = "SCADAHMI_macOS";

    [LibraryImport(Library, EntryPoint = "scadahmi_mr_status")]
    internal static partial int Status();

    [LibraryImport(Library, EntryPoint = "scadahmi_mr_send_command")]
    internal static partial int SendCommand(int command);

    [LibraryImport(Library, EntryPoint = "scadahmi_mr_set_elapsed")]
    internal static partial int SetElapsed(double seconds);

    [LibraryImport(Library, EntryPoint = "scadahmi_mr_get_state_json")]
    internal static partial int GetStateJson(byte* buffer, int length);
}
