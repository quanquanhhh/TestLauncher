/************************************************
 * Config class : Level-LevelPhoto
 * This file is can not be modify !!!
 ************************************************/

using System;
using System.Collections.Generic;

namespace GameConfig
{
    public class LevelPhoto
    {
        /// <summary>
        /// level
        /// </summary>
        public int level { get; set; }

        /// <summary>
        /// vip选图ad个数
        /// </summary>
        public int AdCount { get; set; }

        /// <summary>
        /// 每天vip可以看广告获得的次数
        /// </summary>
        public int vipLimit { get; set; }
    }
}
