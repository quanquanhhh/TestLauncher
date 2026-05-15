using System.Collections.Generic;
using Foundation;
using Foundation.Storage;
using GameConfig;
using GamePlay.Storage;
using UnityEngine.UI;

namespace GamePlay.UIMain.Widget
{
    public class LuckyWheelEntrance : UIWidget
    {
        [UIBinder("Btn")] private Button entrance; 
        
        private EntranceCommon _entrance; 
        public static bool IsShow = false;
        public override void OnCreate()
        {
            base.OnCreate();
            entrance.onClick.AddListener(OpenLuckyWheel);
            
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.LuckyWheel);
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
        private void OpenLuckyWheel()
        {
            var dic = new Dictionary<string, object>();
            dic.Add("pos", "LuckyWheelEntrance");
            TBAMgr.Instance.SendLogEvent("guide", dic);    
            UIModule.Instance.Close<UIGuide>();
            UIModule.Instance.ShowAsync<LuckyWheelView>();
        }
    }
}