using System.Collections.Generic;
using Foundation;
using Foundation.Storage;
using GameConfig;
using GamePlay.Activity;
using GamePlay.Storage;
using UnityEngine.UI;

namespace GamePlay.UIMain.Widget
{
    public class SignEntrance : UIWidget
    {
        [UIBinder("Btn")] private Button btn;
        private EntranceCommon _entrance; 
        public static bool IsShow = false;
        public override void OnCreate()
        {
            base.OnCreate();
            
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.Sign);
            btn.onClick.AddListener(() =>
            {
                UIModule.Instance.ShowAsync<SignView>();
                var dic = new Dictionary<string, object>();
                dic.Add("pos", "SignEntrance");
                TBAMgr.Instance.SendLogEvent("guide", dic); 
                UIModule.Instance.Close<UIGuide>();
            });
            SubScribeEvent<UpdateActivityIcon>(OnUpdateActivityIcon);
        }
        public override void ChangeActive()
        {
            base.ChangeActive();
            IsShow = _entrance.DealActive(); 
        }

        
        private void OnUpdateActivityIcon(UpdateActivityIcon obj)
        {
            ChangeActive();
        }
    }
}