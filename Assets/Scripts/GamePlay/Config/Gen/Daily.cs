/************************************************
 * Config class : Activity-Daily
 * This file is can not be modify !!!
 ************************************************/

using System;
using System.Collections.Generic;

namespace GameConfig
{
    public class Daily
    {
        /// <summary>
        /// id
        /// </summary>
        public int id { get; set; }

        /// <summary>
        /// 奖励ID
        /// </summary>
        public int itemid { get; set; }

        /// <summary>
        /// 奖励数量
        /// </summary>
        public int itemAmount { get; set; }

        /// <summary>
        /// ShowLevel
        /// </summary>
        public int ShowLevel { get; set; }
    }
}
