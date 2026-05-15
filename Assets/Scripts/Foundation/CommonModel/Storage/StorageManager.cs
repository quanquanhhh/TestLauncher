using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Foundation.Storage
{
    public class StorageManager : SingletonComponent<StorageManager>
    {
        private const string MainFileName = "storage_main.dat";
        private const string TempFileName = "storage_temp.dat";

        public bool ForceSave = false;
        public int ChangeTimes = 0;
        public bool isInit = false;

        private readonly Dictionary<string, StorageBase> smap = new();
        private readonly Dictionary<Type, string> sdata = new();

        private float tempSaveTimer = 0f;
        private float mainSaveTimer = 0f;

        private const float TempSaveInterval = 1f;
        private const float MainSaveInterval = 600f; // 10分钟

        private string lastTempJson = "";
        private string lastMainJson = "";

        private string MainPath => Path.Combine(Application.persistentDataPath, MainFileName);
        private string TempPath => Path.Combine(Application.persistentDataPath, TempFileName);

        public override void OnInit()
        {
            base.OnInit();
            ScheduleModule.Instance.RegisterUpdate(UpdateSave);
            
        }

        public void Init(List<StorageBase> storages)
        {
            if (isInit) return;

            foreach (var storage in storages)
            {
                smap[storage.GetType().Name] = storage;
            }

            LoadLocalData();
            isInit = true;
        }

        private void LoadLocalData()
        {
            Debug.Log($"[Storage] TempPath = {TempPath}");
            Debug.Log($"[Storage] MainPath = {MainPath}");

            // 1. 优先读 temp
            if (TryLoadFile(TempPath, out string tempJson))
            {
                lastTempJson = tempJson;
                lastMainJson = "";

                Debug.Log("[Storage] Load temp success.");

                // temp 可读，则用 temp 覆盖 main，temp 保留
                CommitTempToMain(true);
                return;
            }

            // 2. temp 不可读/没有，再读 main
            if (TryLoadFile(MainPath, out string mainJson))
            {
                lastTempJson = mainJson;
                lastMainJson = mainJson;

                Debug.Log("[Storage] Load main success.");

                // 用 main 修复 temp，让运行时继续写 temp
                WriteJsonToFile(TempPath, mainJson);
                return;
            }

            // 3. main 也没有，第一次进入
            string defaultJson = SerializeCurrentData();
            lastTempJson = defaultJson;
            lastMainJson = defaultJson;

            Debug.Log("[Storage] No save found. First launch.");
        }

        private void UpdateSave()
        {
            if (!isInit) return;

            tempSaveTimer += Time.deltaTime;
            mainSaveTimer += Time.deltaTime;

            // 运行中只写 temp
            if (ForceSave || (ChangeTimes > 0 && tempSaveTimer >= TempSaveInterval))
            {
                SaveTemp();

                ForceSave = false;
                tempSaveTimer = 0f;
            }

            // 每10分钟检查一次 temp 是否需要同步到 main
            if (mainSaveTimer >= MainSaveInterval)
            {
                mainSaveTimer = 0f;
                CommitTempToMain(false);
            }
        }

        public void SaveDataAppExit()
        {
            if (!isInit) return;

            SaveTemp(true);
            CommitTempToMain(false);
        }
   
        /// <summary>
        /// 游戏运行时保存，只写 temp。
        /// </summary>
        private void SaveTemp(bool force = false)
        {
            string json = SerializeCurrentData();

            if (!force && lastTempJson == json && File.Exists(TempPath))
            {
                return;
            }

            WriteJsonToFile(TempPath, json);

            lastTempJson = json;
            ChangeTimes = 0;

            Debug.Log("[Storage] Save temp success.");
        }

        /// <summary>
        /// 退出 / 失焦 / 每10分钟，把 temp 同步到 main。
        /// temp 保留，不删除。
        /// </summary>
        private void CommitTempToMain(bool force)
        {
            if (!File.Exists(TempPath))
            {
                return;
            }

            if (!TryReadJsonFromFile(TempPath, out string tempJson))
            {
                Debug.LogError("[Storage] Commit failed, temp unreadable.");
                return;
            }

            if (!force && lastMainJson == tempJson && File.Exists(MainPath))
            {
                return;
            }

            File.Copy(TempPath, MainPath, true);

            lastMainJson = tempJson;

            Debug.Log("[Storage] Commit temp to main success.");
        }

        private bool TryLoadFile(string path, out string json)
        {
            json = null;

            if (!TryReadJsonFromFile(path, out json))
            {
                return false;
            }

            return ApplyJson(json);
        }

        private bool TryReadJsonFromFile(string path, out string json)
        {
            json = null;

            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }

                byte[] bytes = File.ReadAllBytes(path);

                if (bytes == null || bytes.Length <= 0)
                {
                    return false;
                }

                json = AesEncryptManager.Instance.DecryptToString(bytes);

                if (string.IsNullOrEmpty(json))
                {
                    return false;
                }

                // 检查 json 是否完整
                JObject.Parse(json);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Storage] Read file failed. path = {path}, error = {e}");
                return false;
            }
        }

        private void WriteJsonToFile(string path, string json)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);

                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                byte[] bytes = AesEncryptManager.Instance.EncryptString(json);

                using FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Storage] Write file failed. path = {path}, error = {e}");
            }
        } 

        private bool ApplyJson(string json)
        {
            try
            {
                JObject jObj = JObject.Parse(json);

                foreach (string type in smap.Keys)
                {
                    JToken token = jObj[type];

                    if (token == null)
                    {
                        continue;
                    }

                    JsonSerializerSettings setting = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };

                    JsonConvert.PopulateObject(token.ToString(), smap[type], setting);
                }

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Storage] Apply json failed. error = {e}");
                return false;
            }
        }

        private string SerializeCurrentData()
        {
            JsonSerializerSettings setting = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            return JsonConvert.SerializeObject(smap, setting);
        }

        public T GetStorage<T>() where T : StorageBase
        {
            Type stype = typeof(T);

            if (!sdata.TryGetValue(stype, out string name))
            {
                name = stype.Name;
                sdata[stype] = name;
            }

            return (T)smap[name];
        }
        public void DeleteSave()
        {
            try
            {
                if (File.Exists(TempPath))
                    File.Delete(TempPath);

                if (File.Exists(MainPath))
                    File.Delete(MainPath);

                lastTempJson = "";
                lastMainJson = "";
                ChangeTimes = 0;
                ForceSave = false;
                smap.Clear();
                Debug.Log("[Storage] Delete save success.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Storage] Delete save failed. error = {e}");
            }
        }
    }
}