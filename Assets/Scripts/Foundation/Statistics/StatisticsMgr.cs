using Foundation.Statistics.Facebook;
using UnityEngine;

namespace Foundation.Statistics
{
    public class StatisticsMgr : SingletonScript<StatisticsMgr>
    {
        public void StatisticsGameOpen(bool first)
        {
            FacebookMgr.Instance.StatrPlayGame();
            if (first)
            {
                TBAMgr.Instance.SendLogEvent("first_play");
            }
        }

        public void StatisticsAdRevenue(  MaxSdkBase.AdInfo adInfo)
        {
            Debug.Log("[AD Send]");
            TBAMgr.Instance.SendAdGetReward(adInfo);
            FirebaseMgr.FirebaseMgr.Instance.ReportAdRevenue(adInfo);
            AdjustManager.Instance.LogAdjustRevenue(adInfo,"USD"); 
        }
        
    }
}