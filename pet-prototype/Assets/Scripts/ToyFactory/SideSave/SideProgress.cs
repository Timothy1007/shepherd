using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 橫版的存檔資料。重生點和永久進度分開放：點燈只改重生點，機關、捷徑、餅乾盒只會增加、不會收回。
    /// 沒給路徑就只留在記憶體裡，測試和自動截圖才不會動到玩家的存檔。
    /// </summary>
    public sealed class SideProgress
    {
        public const string Lamp = "lamp";
        private const string FileName = "side-by-side-save.json";

        [Serializable]
        private sealed class Record
        {
            public int version = 1;
            public string respawn = "";
            public List<string> progress = new List<string>();
        }

        private readonly string path;
        private readonly Record record;

        /// <summary>最後點亮的燈；還沒點過是空字串。</summary>
        public string Respawn => record.respawn;
        public bool AtLamp => record.respawn != "";
        public bool Empty => !AtLamp && record.progress.Count == 0;

        /// <summary>玩家的存檔位置。批次模式是自動測試或截圖，不讀也不寫玩家的檔案。</summary>
        public static string DefaultPath => Application.isBatchMode ? null : Path.Combine(Application.persistentDataPath, FileName);

        public SideProgress(string path = null)
        {
            this.path = path;
            record = path == null ? new Record() : Read(path) ?? Read(path + ".bak") ?? new Record();
        }

        /// <returns>真的有新進度才是 true；重複回報不會再寫檔。</returns>
        // Only called after the menu confirms replacement. Keep a separate copy beyond the rotating .bak.
        public void StartOver()
        {
            if (Empty) return;
            if (path != null) Attempt(() => File.WriteAllText(path + ".previous", JsonUtility.ToJson(record, true)));
            record.progress.Clear();
            record.respawn = "";
            Write();
        }

        public bool Add(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (key == Lamp)
            {
                if (record.respawn == key) return false;
                record.respawn = key;
            }
            else
            {
                if (record.progress.Contains(key)) return false;
                record.progress.Add(key);
            }
            Write();
            return true;
        }

        /// <summary>還原場景用的旗標，包含已點亮的燈。每次給新的一份，外面改了也不影響存檔。</summary>
        public HashSet<string> Keys()
        {
            var keys = new HashSet<string>(record.progress);
            if (AtLamp) keys.Add(record.respawn);
            return keys;
        }

        private static Record Read(string file)
        {
            if (!File.Exists(file)) return null;
            try
            {
                var found = JsonUtility.FromJson<Record>(File.ReadAllText(file));
                if (found == null) throw new ArgumentException("empty file");
                found.respawn = found.respawn ?? "";
                found.progress = found.progress ?? new List<string>();
                return found;
            }
            catch (Exception error) when (error is ArgumentException || error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"存檔讀不出來，原檔另存為 .bad：{file}（{error.Message}）");
                Attempt(() => File.Copy(file, file + ".bad", true));
                return null;
            }
        }

        // 先寫暫存檔再換上去，寫到一半當機也不會只剩半個存檔；上一份留作 .bak
        private void Write()
        {
            if (path == null) return;
            Attempt(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string next = path + ".tmp";
                File.WriteAllText(next, JsonUtility.ToJson(record, true));
                if (File.Exists(path)) File.Replace(next, path, path + ".bak");
                else File.Move(next, path);
            });
        }

        // 磁碟滿了或檔案被鎖住時照樣能玩，只是這次沒存到
        private static void Attempt(Action work)
        {
            try { work(); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("存檔失敗：" + error.Message);
            }
        }
    }
}