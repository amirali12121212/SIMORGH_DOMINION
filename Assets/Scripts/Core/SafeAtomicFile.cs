using System;
using System.IO;

namespace SimorghDominion.Core
{
    /// <summary>
    /// Atomic-save helper for local JSON files on Android (and editors).
    ///
    /// Strategy (in order of preference):
    ///   1. Write to <c>&lt;path&gt;.tmp</c>, then <c>File.Move(tmp, path, overwrite:true)</c>.
    ///      A rename on the same filesystem is an atomic, crash-safe operation.
    ///   2. Fallback (platforms without overwrite-capable Move): <c>File.Copy(tmp, path, true)</c>.
    ///      NOT GUARANTEED ATOMIC — a crash mid-copy can leave a partial file. The
    ///      resulting file is still validated by the loader (corrupt → fresh start).
    ///
    /// Never leaves a half-written "live" file without validation; corrupt-file
    /// recovery happens at load time.
    /// </summary>
    public static class SafeAtomicFile
    {
        public static void ReplaceAtomic(string path, string content)
        {
            var tmp = path + ".tmp";
            try
            {
                File.WriteAllText(tmp, content);
                try
                {
                    File.Move(tmp, path, true); // best-effort atomic rename
                    return;
                }
                catch
                {
                    // Fallback — best-effort, NOT guaranteed atomic. See class docs.
                    File.Copy(tmp, path, true);
                    try { File.Delete(tmp); } catch { }
                }
            }
            catch
            {
                // Best-effort cleanup of the temp file; original file is untouched.
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }
    }
}
