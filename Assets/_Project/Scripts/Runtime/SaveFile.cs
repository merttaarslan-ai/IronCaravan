using System;
using System.IO;
using System.Threading;
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>The one saved game, as JSON in the player's own data folder.</summary>
    public static class SaveFile
    {
        /// <summary>Null is the normal place. Tests point it elsewhere to leave the player's game alone.</summary>
        public static string Folder;

        private static string FilePath => Path.Combine(Folder ?? Application.persistentDataPath, "save.json");

        public static void Write(SavedGame game)
        {
            try
            {
                // A crash halfway must not cost the old save: write beside it, then swap.
                string path = FilePath, fresh = path + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(game));
                Swap(fresh, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError("The game could not be saved: " + e.Message);
            }
        }

        /// <summary>
        /// A virus scanner may hold the old file for a moment, so a refused swap is tried again.
        /// At worst this waits a tenth of a second, and only when the train leaves, arrives or the game closes.
        /// </summary>
        private static void Swap(string fresh, string path)
        {
            for (int triesLeft = 5; ; triesLeft--)
            {
                try
                {
                    if (File.Exists(path)) File.Replace(fresh, path, null);
                    else File.Move(fresh, path);
                    return;
                }
                catch (Exception e) when (triesLeft > 0 && (e is IOException || e is UnauthorizedAccessException))
                {
                    Thread.Sleep(20);
                }
            }
        }

        /// <summary>Null when there is no save or it cannot be read.</summary>
        public static SavedGame Read()
        {
            try
            {
                return File.Exists(FilePath) ? JsonUtility.FromJson<SavedGame>(File.ReadAllText(FilePath)) : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning("The saved game could not be read: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
