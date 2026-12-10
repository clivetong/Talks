using System.Runtime.InteropServices;
using System.Threading.Tasks;

public class C
{
    public static unsafe string PtrToStringAnsi(IntPtr ptr, int len) => "soo";

    // Safe caller: discharges the obligation itself, so its signature stays safe
    public unsafe static string DecodeAnsi(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)                 // check part of the obligation
            return string.Empty;

        // "I have met the obligations of the call below"
        //unsafe
        {
            fixed (byte* ptr = bytes)      // pointer is valid and pinned
            {
                return PtrToStringAnsi((IntPtr)ptr, bytes.Length); // length is bounded by the span
            }
        }
    }

}