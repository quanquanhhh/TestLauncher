using Foundation.Storage;
using GamePlay.Storage;

namespace GamePlay
{
    public class UserUtility
    {
        public static string UserType => StorageManager.Instance.GetStorage<BaseInfo>().UserType;

        public static bool IsVip => StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsLifeVip ||  StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsMonthlyVip;
        public static int ShowLevel => StorageManager.Instance.GetStorage<BaseInfo>().Level + 1;

        public static bool IsLifeVip => StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsLifeVip;
        public static bool IsMonthlyVip => StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsMonthlyVip && 
                                           !StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsLifeVip;
        
        public static bool IsRemoveAd => StorageManager.Instance.GetStorage<BaseInfo>().Buff.RemoveAds || StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsLifeVip||
                                         StorageManager.Instance.GetStorage<BaseInfo>().Buff.IsMonthlyVip;
    }
}