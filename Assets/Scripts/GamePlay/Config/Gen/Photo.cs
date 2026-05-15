/************************************************
 * Config class : Photo-Photo
 * This file is can not be modify !!!
 ************************************************/

using System;
using System.Collections.Generic;

namespace GameConfig
{
    public class Photo
    {
        /// <summary>
        /// 图片名字
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// 来源（
// 0 levelN 三选一 免费
// 1 levelR 三选一 RV
// 2 levelV 三选一 VIP
// 3 daily 签到       50
// 4 pack 限时礼包
// 5 store 商城
// 6 beautydraft 选秀       
// 7 VIP VIP获取
// 8 wheel 幸运转盘
// 9 secretgift 神秘礼包 
// 10 challenge 每日挑战
// 11 pass通行证
        /// </summary>
        public int sourceFrom { get; set; }

        /// <summary>
        /// BundleTag（文件夹名称）
        /// </summary>
        public string Tag { get; set; }

        /// <summary>
        /// （子文件夹名称，若无则不填）
        /// </summary>
        public string other { get; set; }
    }
}
