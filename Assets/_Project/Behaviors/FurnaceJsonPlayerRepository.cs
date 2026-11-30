using System;
using System.Collections.Generic;
using System.IO;
using FurnaceRhythm.Domain;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Stores the player account as one JSON file (JsonUtility; never BinaryFormatter, R-8.3). Writes go to a temp file
    /// that then replaces the save, keeping the previous save as a backup (R-8.5). A file that cannot be read is
    /// moved aside with a timestamp, never deleted or overwritten, so a bad load cannot silently erase progress (R-8.4).
    /// </summary>
    public sealed class FurnaceJsonPlayerRepository : IFurnacePlayerRepository
    {
        /// <summary>File name used under <see cref="Application.persistentDataPath"/>.</summary>
        public const string DefaultFileName = "furnace_player.json";

        // Generous for a few characters with inventories; anything larger is not a save this game wrote.
        private const long _maxBytes = 4L * 1024L * 1024L;

        private readonly string _path;

        /// <summary>Creates a repository for a save file.</summary>
        /// <param name="path">Full path of the save file.</param>
        /// <exception cref="ArgumentException">The path is empty.</exception>
        public FurnaceJsonPlayerRepository(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A save path is required.", nameof(path));
            _path = path;
        }

        /// <summary>Creates a repository for the standard save location.</summary>
        /// <returns>The repository.</returns>
        public static FurnaceJsonPlayerRepository CreateDefault()
        {
            return new FurnaceJsonPlayerRepository(Path.Combine(Application.persistentDataPath, DefaultFileName));
        }

        /// <summary>Gets the save file path.</summary>
        public string FilePath => _path;

        /// <inheritdoc />
        public FurnacePlayerAccount Load(out FurnacePlayerLoadStatus status)
        {
            if (!File.Exists(_path))
            {
                status = FurnacePlayerLoadStatus.NoSave;
                return null;
            }

            try
            {
                FileInfo info = new FileInfo(_path);
                if (info.Length > _maxBytes)
                    throw new FormatException("The save file is larger than any save this game writes.");

                string json = File.ReadAllText(_path);
                FurnaceSaveDocument document = JsonUtility.FromJson<FurnaceSaveDocument>(json);
                if (document == null)
                    throw new FormatException("The save file is empty.");

                FurnacePlayerAccount account = FurnaceSaveMapper.FromDocument(document, out IReadOnlyList<string> warnings);
                if (warnings.Count > 0)
                {
                    // Log what was repaired, never the player's data itself (R-8.8).
                    Debug.LogWarning("Furnace Rhythm repaired " + warnings.Count + " problem(s) in the save: " + string.Join(" ", warnings));
                    status = FurnacePlayerLoadStatus.Repaired;
                }
                else
                {
                    status = FurnacePlayerLoadStatus.Loaded;
                }

                return account;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                              exception is ArgumentException || exception is FormatException)
            {
                string aside = SetAside();
                Debug.LogError("Furnace Rhythm could not read the save (" + exception.GetType().Name + "). It was kept as '" +
                               Path.GetFileName(aside) + "' and a new profile was started.");
                status = FurnacePlayerLoadStatus.Unreadable;
                return null;
            }
        }

        /// <inheritdoc />
        public bool Save(FurnacePlayerAccount account)
        {
            if (account == null)
                throw new ArgumentNullException(nameof(account));

            string temp = _path + ".tmp";
            string backup = _path + ".bak";
            try
            {
                string directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(FurnaceSaveMapper.ToDocument(account), true);
                File.WriteAllText(temp, json);
                if (File.Exists(_path))
                    File.Replace(temp, _path, backup);
                else
                    File.Move(temp, _path);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError("Furnace Rhythm could not write the save (" + exception.GetType().Name + "). The previous save is unchanged.");
                return false;
            }
        }

        private string SetAside()
        {
            string aside = _path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            try
            {
                File.Move(_path, aside);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // If it cannot be moved, copying keeps the original bytes safe before the next save replaces it.
                try
                {
                    File.Copy(_path, aside, true);
                }
                catch (Exception inner) when (inner is IOException || inner is UnauthorizedAccessException)
                {
                    Debug.LogError("Furnace Rhythm could not preserve the unreadable save (" + inner.GetType().Name + ").");
                }
            }

            return aside;
        }
    }
}
