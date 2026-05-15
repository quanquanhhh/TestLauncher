using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.Storage;
using GameConfig;
using GamePlay.Activity;
using GamePlay.Storage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace GamePlay.UIMain.Widget
{
    
    public class LimitedEntrance : UIWidget
    {
        public static string currentTag;
        [UIBinder("Btn")] private Button openBtn;
        [UIBinder("iconA")] private GameObject iconA;
        [UIBinder("iconB")] private GameObject iconB;
        
        [UIBinder("timer")] private TextMeshProUGUI _timer;
        
        
        private EntranceCommon _entrance; 
        private CancellationTokenSource cts; 
        private bool hasPhotos = true;
        private static bool isShow = false;
        private int showTimer = 0;
        private static bool noPic = false;

        public static bool IsShow
        {
            get => isShow; 
        }

        private LimitPackInfo storage = StorageManager.Instance.GetStorage<ActivityInfo>().LimitPackInfo;
        public override void OnCreate()
        {
            base.OnCreate();
              
            
            showTimer = GameConfigSys.LimitGiftTimer();
            openBtn.onClick.AddListener(() =>
            {
                UIModule.Instance.ShowAsync<LimitedGift>();
                
                var dic = new Dictionary<string, object>();
                dic.Add("pos", "LimitedGiftEntrance");
                TBAMgr.Instance.SendLogEvent("guide", dic);        
                UIModule.Instance.Close<UIGuide>();
            });
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.LimitedGift);
            
            SubScribeEvent<BuyLimitedTimeGift>(OnBuyLimitedTime);
            
            SubScribeEvent<UpdateActivityIcon>(OnUpdateActivityIcon);
            
        }
        
        public static void RemoveCurrentTag()
        {
            GameConfigSys.limitedGroup.Remove(currentTag);
            CheckNextCurrentTag();
            
        }
        public static void CheckNextCurrentTag()
        {
            if (noPic)
            {
                return;
            }
            if (GameConfigSys.limitedGroup.Count == 0)
            {
                currentTag = "";
                CheckDataInfo();// 无图tba上报
                return ;
            }
            var keys = GameConfigSys.limitedGroup.Keys.ToList();
            int index = Random.Range(0, keys.Count);
            currentTag = keys[index];
            var photo = GameConfigSys.limitedGroup[currentTag][0];
            var bundle = GameConfigSys.GetPhotoBundleTag(photo);
            DownloadUtility.Instance.DownloadTagsAsync(new List<string>() {bundle}, PhotoType.LimitedGift).Forget();
            
        }
        
        private static void CheckDataInfo()
        {
            var info = GameConfigSys.GetNoShowPhotos(PhotoType.LimitedGift); 
            
            if (info.Count == 0 && UserUtility.UserType == "B")
            {
                var dic = new Dictionary<string, object>();
                dic["from"] = "limitedGift";
                TBAMgr.Instance.SendLogEvent("nopic", dic);
            }
        }

        public override void ChangeActive()
        {
            base.ChangeActive();
            ControlShow();
        }

        private void ControlShow()
        { 
            if (cts != null || GameConfigSys.limitedGroup.Count == 0 || string.IsNullOrEmpty(currentTag))
            {
                gameObject.SetActive(false);
                isShow = false;
                return;
            }
            var photo = GameConfigSys.limitedGroup[currentTag][0];
            var bundle = GameConfigSys.GetPhotoBundleTag(photo); 
            bool isshow = _entrance.DealActive(bundle);
            if (isshow)
            {
                gameObject.SetActive(true);
                isShow = true;
                CheckTimer();
                EnableUpdate();
            }
            else
            {
                isShow = false;
                gameObject.SetActive(false);
            }
        }
        
        private void OnUpdateActivityIcon(UpdateActivityIcon obj)
        {
            ChangeActive();
        }
        
        private void OnBuyLimitedTime(BuyLimitedTimeGift obj)
        {
            isShow = false; 
            gameObject.SetActive(false);
            RemoveCurrentTag();
            DisableUpdate();
            if (cts != null)
            {
                cts.Cancel();
            }
        }
 
        private void CheckTimer()
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            storage.LastOpenTime = timestamp;
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            if (isShow)
            {
                long endTime = storage.LastOpenTime + showTimer;   // 结束时间戳
                long nowTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                long remainSeconds = endTime - nowTime;
                string str = GUtility.GetRemainTimeText(remainSeconds);
                _timer.text = str;
                if (remainSeconds == 0)
                {
                    isShow = false;
                    cts = new CancellationTokenSource();
                    UniTaskMgr.Instance.WaitForSecond(GameConfigSys.LimitGiftInterval(), ControlShow,cts).Forget();
                    gameObject.SetActive(false);
                    isShow = false;
                    CheckNextCurrentTag();
                    DisableUpdate();
                }
            }
        }
    }
}