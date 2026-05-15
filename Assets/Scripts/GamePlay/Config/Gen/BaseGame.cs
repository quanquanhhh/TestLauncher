/************************************************
 * Config class : BaseGame-BaseGame
 * This file is can not be modify !!!
 ************************************************/

using System;
using System.Collections.Generic;

namespace GameConfig
{
    public class BaseGame
    {
        /// <summary>
        /// 好评关卡
        /// </summary>
        public int RateLevel { get; set; }

        /// <summary>
        /// 下载消耗
        /// </summary>
        public int DownloadCostType { get; set; }

        /// <summary>
        /// 下载消耗
        /// </summary>
        public int DownloadCostAmount { get; set; }

        /// <summary>
        /// 选关折扣
        /// </summary>
        public int ChoosePercent { get; set; }

        /// <summary>
        /// 选关刷新关卡数
        /// </summary>
        public int ChooseRefresh { get; set; }

        /// <summary>
        /// Loading进度条时间
        /// </summary>
        public int LoadingTime { get; set; }

        /// <summary>
        /// 通关获得金币奖励
        /// </summary>
        public int GameWinCoin { get; set; }

        /// <summary>
        /// 通关看广告奖励翻倍
        /// </summary>
        public int GameWinMul { get; set; }

        /// <summary>
        /// 永久vip翻倍
        /// </summary>
        public int LiftVipMul { get; set; }

        /// <summary>
        /// 选择第2个关卡图花费的金币
        /// </summary>
        public int LevelChooseCost { get; set; }

        /// <summary>
        /// 购买永久vip获得钻石
        /// </summary>
        public int LifeVipDiamond { get; set; }

        /// <summary>
        /// 购买月vip获得钻石
        /// </summary>
        public int MonthlyVipDiamond { get; set; }
    }
}
