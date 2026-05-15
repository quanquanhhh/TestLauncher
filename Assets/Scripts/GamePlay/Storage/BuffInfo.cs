using System;
using Foundation.Storage;
using Newtonsoft.Json;

namespace GamePlay.Storage
{
    [Serializable]
    public class BuffInfo
    {
        [JsonProperty] private bool isMonthlyVip = false;
        [JsonIgnore]
        public bool IsMonthlyVip
        {
            get { return isMonthlyVip; }
            set
            {
                isMonthlyVip = value;
                StorageManager.Instance.ChangeTimes++;
                StorageManager.Instance.ForceSave = true;
                
            }
        }
        [JsonProperty] private long vipExpire;
        [JsonIgnore]
        public long VipExpire
        {
            get { return vipExpire; }
            set
            {
                vipExpire = value;
                StorageManager.Instance.ChangeTimes++;
                StorageManager.Instance.ForceSave = true;
            }
        }
        
        [JsonProperty]private bool isLifeVip = false;
        [JsonIgnore]
        public bool IsLifeVip
        {
            get { return isLifeVip; }
            set
            {
                isLifeVip = value;
                StorageManager.Instance.ChangeTimes++;
                StorageManager.Instance.ForceSave = true;
            }
        }
        
        
        [JsonProperty] private bool removeAds = false;
        [JsonIgnore]
        public bool RemoveAds
        {
            get { return removeAds; }
            set { removeAds = value; }
        }
    }
}