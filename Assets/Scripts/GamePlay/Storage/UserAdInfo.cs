using System.Collections.Generic;
using Foundation.Storage;
using Newtonsoft.Json;

namespace GamePlay.Storage
{
    [System.Serializable]
    public class UserAdInfo : StorageBase 
    {
        
        [JsonProperty] private int adCheckIndex;
        [JsonIgnore]
        public int AdCheckIndex 
        {
            get { return adCheckIndex; }
            set { adCheckIndex = value; }
        }
        
        [JsonProperty] private long lastTimeStamp;
        [JsonIgnore]
        public long LastTimeStamp 
        {
            get { return lastTimeStamp; }
            set { lastTimeStamp = value; }
        }
        
        
        [JsonProperty] private int protectCount;
        [JsonIgnore]
        public int ProtectCount
        {
            get { return protectCount; }
            set { protectCount = value; }
        }
        [JsonProperty] private int leftRvProtectIvCount;
        [JsonIgnore]
        public int LeftRvProtectIvCount
        {
            get { return leftRvProtectIvCount; }
            set { leftRvProtectIvCount = value; }
        }
        [JsonProperty] private int leftIvProtectIvCount;
        [JsonIgnore]
        public int LeftIvProtectIvCount
        {
            get { return leftIvProtectIvCount; }
            set { leftIvProtectIvCount = value; }
        }

    }
}