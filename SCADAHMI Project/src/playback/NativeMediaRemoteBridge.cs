using System.Text;

namespace SCADAHMI_Project;

/// <summary>
/// Calls the native MediaRemote library. A missing library or symbol is
/// reported as a code instead of an exception, so the API can say what is
/// wrong rather than crash.
/// </summary>
public sealed class NativeMediaRemoteBridge : IMediaRemoteBridge
{
    private const int StateBufferSize = 8192;

    public int GetStatus() => Call(MediaRemoteNative.Status);

    public int SendCommand(int command) => Call(() => MediaRemoteNative.SendCommand(command));

    public int SetElapsed(double seconds) => Call(() => MediaRemoteNative.SetElapsed(seconds));

    public int GetStateJson(out string? json)
    {
        json = null;

        if (!OperatingSystem.IsMacOS())
        {
            return MediaRemoteCodes.UnsupportedOs;
        }

        try
        {
            byte[] buffer = new byte[StateBufferSize];
            int written;

            unsafe
            {
                fixed (byte* pointer = buffer)
                {
                    written = MediaRemoteNative.GetStateJson(pointer, StateBufferSize);
                }
            }

            if (written < 0)
            {
                return written;
            }

            json = Encoding.UTF8.GetString(buffer, 0, written);
            return MediaRemoteCodes.Ok;
        }
        catch (DllNotFoundException)
        {
            return MediaRemoteCodes.LoadFailed;
        }
        catch (EntryPointNotFoundException)
        {
            return MediaRemoteCodes.SymbolMissing;
        }
    }

    private static int Call(Func<int> native)
    {
        if (!OperatingSystem.IsMacOS())
        {
            return MediaRemoteCodes.UnsupportedOs;
        }

        try
        {
            return native();
        }
        catch (DllNotFoundException)
        {
            return MediaRemoteCodes.LoadFailed;
        }
        catch (EntryPointNotFoundException)
        {
            return MediaRemoteCodes.SymbolMissing;
        }
    }
}
