using System.Collections.Generic;
using Foundation;
using Foundation.Storage;
using GameConfig;
using GamePlay.Activity.Pass;
using GamePlay.Storage;
using UnityEngine;
using UnityEngine.UI;

namespace GamePlay.UIMain.Widget
{
    public class PassEntrance : UIWidget
    {
        [UIBinder("Btn")] private Button btn; 
        
        private EntranceCommon _entrance; 
        public static bool IsShow = false;
        
        public override void OnCreate()
        {
            base.OnCreate();
            
            btn.onClick.AddListener(() =>
            {
                UIModule.Instance.ShowAsync<PassView>();
                
                var dic = new Dictionary<string, object>();
                dic.Add("pos", "PassEntrance");
                TBAMgr.Instance.SendLogEvent("guide", dic);   
                UIModule.Instance.Close<UIGuide>();
            });
             
            
            
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.Pass);
            SubScribeEvent<UpdateActivityIcon>(OnUpdateActivityIcon);  
        } 
        public override void ChangeActive()
        {
            base.ChangeActive();

            bool show = _entrance.DealActive();
            if (show)
            {
                GameConfigSys.DealPassImage(); 
            }

            IsShow = show;
        }

        
        private void OnUpdateActivityIcon(UpdateActivityIcon obj)
        {
            ChangeActive();
        }
    }
}