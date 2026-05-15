using System.Collections.Generic;
using Foundation;
using Foundation.Storage;
using GameConfig;
using GamePlay.Activity;
using GamePlay.Storage;
using UnityEngine.UI;

namespace GamePlay.UIMain.Widget
{
    public class BeautyEntrance : UIWidget
    {
        [UIBinder("Btn")] private Button btn;

        public static bool IsShow = false;
        private EntranceCommon _entrance; 
        public override void OnCreate()
        {
            base.OnCreate();
            
            btn.onClick.AddListener(() =>
            {
                UIModule.Instance.ShowAsync<BeautyDraft>();
                
                var dic = new Dictionary<string, object>();
                dic.Add("pos", "BeautyEntrance");
                TBAMgr.Instance.SendLogEvent("guide", dic);      
                UIModule.Instance.Close<UIGuide>();
            }); 
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.BeautyDraft);
            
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