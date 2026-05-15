using System;
using System.Collections.Generic;
using Foundation.Storage;
using Newtonsoft.Json;

namespace GamePlay.Storage
{
    [Serializable]
    public class LimitPackInfo : StorageBase
    {
        [JsonProperty] private long lastOpenTime;
        [JsonIgnore]
        public long LastOpenTime
        {
            get { return lastOpenTime; } 
            set { lastOpenTime = value; }
        }

        // [JsonProperty] private int leftPhotos;
        // [JsonIgnore]
        // public int LeftPhotos
        // {
        //     get { return leftPhotos; }
        //     set { leftPhotos = value; }
        // }

        [JsonProperty] private List<string> bought = new();

        [JsonIgnore]
        public List<string> Bought
        {
            get { return bought; }
            set
            {
                bought = value;
                StorageManager.Instance.ChangeTimes++;
            }
        }
        [JsonProperty] private bool guideFinished;
        [JsonIgnore]
        public bool GuideFinished
        {
            get { return guideFinished; }
            set { guideFinished = value; }
        }

    }
}