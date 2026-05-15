using System;
using System.Collections.Generic;
using Foundation;
using Foundation.Storage;
using GameConfig;
using GamePlay.Storage;
using UnityEngine;
using UnityEngine.UI;

namespace GamePlay.UIMain.Widget
{
    public class DailyChallengeEntrance : UIWidget
    {
        private static DailyInfo storage => StorageManager.Instance.GetStorage<DailyInfo>();
        [UIBinder("Btn")] private Button open;
        public static string currentBundle;
        public static List<string> useableImg = new();
        private static List<string> bundle = new List<string>(){ "first", "second","other"};
  
        private EntranceCommon _entrance; 
        
        public static bool IsShow = false;
        public override void OnCreate()
        {
            base.OnCreate();
            open.onClick.AddListener(OpenView);
             
            
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.DailyChallenge);
            
            
            SubScribeEvent<UpdateActivityIcon>(OnUpdateActivityIcon); 

            CheckUsableImg();
        }
 
        public static string GetDownloadTag()
        {
            if (string.IsNullOrEmpty(currentBundle))
            {
                currentBundle = "challenge_"+ bundle[storage.CurrentTag];
            }

            return currentBundle;
        }
        private static void CheckUsableImg()
        {
            currentBundle = "challenge_"+ bundle[storage.CurrentTag];
            var photos = GameConfigSys.activityPhotos[PhotoType.DailyChallenge];
            foreach (var photo in photos)
            {
                var p = GameConfigSys.GetPhotoByName(photo);
                if (p.other == bundle[storage.CurrentTag] &&
                    !storage.DailyImg.ContainsValue(p.name))
                {
                    useableImg.Add(p.name);
                }
            }

            for (int index = 0; index < useableImg.Count/2; index++)
            {
                (useableImg[index], useableImg[useableImg.Count - index - 1]) = (useableImg[useableImg.Count - index - 1], useableImg[index]);
            }
        }

        public static string GetOnePhoto()
        {
            string name =useableImg[^1];
            useableImg.Remove(name);
            if (useableImg.Count <= 5)
            {
                int download  = Math.Min(storage.CurrentTag + 1, bundle.Count - 1);
                string tag    = "challenge_"+ bundle[download];
                DownloadUtility.Instance.CheckChallengeDownload(tag);
            }
            else if (useableImg.Count == 0)
            {
                storage.CurrentTag =  Math.Min(storage.CurrentTag + 1, bundle.Count - 1);
                CheckUsableImg();
            }
            return name;

        }
        private void OpenView()
        {
            var dic = new Dictionary<string, object>();
            dic.Add("pos", "DailyEntrance");
            TBAMgr.Instance.SendLogEvent("guide", dic);     
            UIModule.Instance.Close<UIGuide>();
            UIModule.Instance.ShowAsync<DailyChallengeView>();
        }
        
        public override void ChangeActive()
        {
            base.ChangeActive();
            // if (useableImg.Count == 0)
            // {
            //     gameObject.SetActive(false);
            //     return;
            // }

            IsShow = _entrance.DealActive();
        }

        
        private void OnUpdateActivityIcon(UpdateActivityIcon obj)
        {
            ChangeActive();
        }
    }
}