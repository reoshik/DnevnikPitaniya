using System.IO;
using System.Text;

namespace DnevnikPitaniya;

public static class AtomicFile
{
    public static Task WriteTextAsync(string path, string text, Encoding? encoding = null) =>
        WriteAsync(path, temporary => File.WriteAllTextAsync(temporary, text, encoding ?? new UTF8Encoding(false)));
    public static Task WriteBytesAsync(string path, byte[] bytes) =>
        WriteAsync(path, temporary => File.WriteAllBytesAsync(temporary, bytes));
    private static async Task WriteAsync(string path, Func<string, Task> write)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await write(temporary);
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
