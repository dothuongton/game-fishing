using System;
using System.IO;
using System.Text;

namespace VanCan
{
    internal sealed class AtomicSaveFile
    {
        private readonly string path;
        private readonly string backupPath;

        public AtomicSaveFile(string path)
        {
            this.path = Path.GetFullPath(path);
            backupPath = this.path + ".backup";
        }

        public string Read()
        {
            string content = ReadIfPresent(path);
            if (content == null && ReadIfPresent(backupPath) != null)
                throw new InvalidDataException("The primary profile is missing, but a backup exists.");

            return content;
        }

        public string ReadBackup() => ReadIfPresent(backupPath);

        public void Commit(string content)
        {
            Write(content, recovering: false);
        }

        public void Recover(string validatedBackup)
        {
            Write(validatedBackup, recovering: true);
        }

        private void Write(string content, bool recovering)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(content);
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(path))
                {
                    if (recovering)
                    {
                        // Keep the original for diagnosis and retain the known-good backup.
                        File.Copy(path, path + ".original-" + Guid.NewGuid().ToString("N"));
                        File.Replace(temporary, path, null);
                    }
                    else
                    {
                        File.Replace(temporary, path, backupPath);
                    }
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static string ReadIfPresent(string file)
        {
            try
            {
                return File.ReadAllText(file, new UTF8Encoding(false, true));
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }
    }
}
