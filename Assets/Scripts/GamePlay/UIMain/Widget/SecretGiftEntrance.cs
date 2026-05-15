using System.Collections.Generic;
using Foundation;
using Foundation.Statistics;
using Foundation.Storage;
using GameConfig;
using GamePlay.Activity;
using GamePlay.Storage;
using UnityEngine.UI;

namespace GamePlay.UIMain.Widget
{
    public class SecretGiftEntrance : UIWidget
    {
        [UIBinder("Btn")] private Button open; 
        private EntranceCommon _entrance;
        public static bool IsShow = false;
        public override void OnCreate()
        {
            base.OnCreate();
            open.onClick.AddListener(() =>
            {
                UIModule.Instance.ShowAsync<SecretView>();
                
                var dic = new Dictionary<string, object>();
                dic.Add("pos", "SecretGiftEntrance");
                TBAMgr.Instance.SendLogEvent("guide", dic);  
                UIModule.Instance.Close<UIGuide>();
            }); 
            
            _entrance = AddWidget<EntranceCommon>(rectTransform.gameObject, true, PhotoType.SecretGift);
            
            SubScribeEvent<BuySecret>(OnBuy);
            SubScribeEvent<UpdateActivityIcon>(OnUpdateActivityIcon); 
        }

 

        private void OnUpdateActivityIcon(UpdateActivityIcon obj)
        {
            ChangeActive();
        }
        private void OnBuy(BuySecret obj)
        {
            gameObject.SetActive(false);
        }
        public override void ChangeActive()
        {
            base.ChangeActive();
            
            IsShow = _entrance.DealActive(); 
        }
    }
}