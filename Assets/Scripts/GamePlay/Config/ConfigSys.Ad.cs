using System;
using Foundation.Storage;
using GamePlay;
using GamePlay.Storage;

namespace GameConfig
{
    public partial class GameConfigSys
    {
        private static int protectCount
        {
            get
            {
                return StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo.ProtectCount;
            }
            set
            {
                StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo.ProtectCount = value;
            }
        }
        private static int days = 0;
        public static void CheckAdSaveInfo()
        {
            var adinfo = StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo;
             
            bool isToday = DateTimeOffset
                .FromUnixTimeSeconds(adinfo.LastTimeStamp)
                .ToLocalTime()
                .Date == DateTime.Now.Date;
            if (!isToday)
            {
                adinfo.AdCheckIndex++;
                adinfo.ProtectCount = adConfig.ivProtectNum[adinfo.AdCheckIndex];
                adinfo.LastTimeStamp = DateTimeOffset.Now.ToUnixTimeSeconds();
            }
            days = adinfo.AdCheckIndex; 
            
        }
        public static bool CheckIv()
        {
            if (UserUtility.IsRemoveAd || !adConfig.ivOpen)
            {
                return false;
            }

            CheckIvProtectIv();
            if (CheckProtectIv())//每日保护
            {
                protectCount = protectCount - 1;
                return false;
            }

            if (CheckRvProtectIv())//被rv保护了
            {
                return false;
            }
            if (CheckIvProtectIv())//iv间隔
            {
                return false;
            }
            if (!CheckRateIv())//rate没触发
            {
                return false;
            }

            return true;

        }

        private static bool CheckIvProtectIv()
        {
            int need = adConfig.ivInterval[0];
            int hasLeft = StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo.LeftIvProtectIvCount;
            if (hasLeft >= need)
            { 
                StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo.LeftIvProtectIvCount = 0;
                return true;
            }

            return false;
        }
        private static bool CheckRvProtectIv()
        {
            int needRv = adConfig.rvProtectIv[0];
            int hasLeft = StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo.LeftRvProtectIvCount;
            if (hasLeft >= needRv)
            { 
                StorageManager.Instance.GetStorage<BaseInfo>().UserAdInfo.LeftRvProtectIvCount = 0;
                return true;
            }

            return false;
        }
        private static bool CheckProtectIv()
        { 
            return protectCount > 0;
        }
        private static bool CheckRateIv()
        {
            var index = Math.Min(adConfig.ivRate.Count - 1, days);
            var rate = adConfig.ivRate[index];
            var a = UnityEngine.Random.Range(0, 100);
            return a < rate;
        }

        public static int GetVIPPhotoNeedCount(int level)
        {
            for (int i = levelPhoto.Count - 1; i >= 0; i--)
            {
                if (levelPhoto[i].level <= level)
                {
                    return levelPhoto[i].AdCount;
                }
            }

            return 1;
        }
        
    }
}