using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace CrachaTidy
{
    internal static class BadgeCheckpointStore
    {
        internal static bool HasCheckpoint => File.Exists(BadgeCheckpointFiles.Current) || File.Exists(BadgeCheckpointFiles.Backup);

        internal static BadgeCheckpoint Read(string path)
        {
            var save = JsonUtility.FromJson<BadgeCheckpoint>(File.ReadAllText(path, Encoding.UTF8));
            return save ?? throw new InvalidDataException("Checkpoint is empty.");
        }

        internal static void Write(BadgeCheckpoint save, bool preserveBackup)
        {
            Directory.CreateDirectory(BadgeCheckpointFiles.DirectoryPath);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(save));
            using (var stream = new FileStream(BadgeCheckpointFiles.Temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(BadgeCheckpointFiles.Current))
                File.Replace(BadgeCheckpointFiles.Temporary, BadgeCheckpointFiles.Current,
                    preserveBackup ? null : BadgeCheckpointFiles.Backup);
            else
                File.Move(BadgeCheckpointFiles.Temporary, BadgeCheckpointFiles.Current);
        }
    }
}
