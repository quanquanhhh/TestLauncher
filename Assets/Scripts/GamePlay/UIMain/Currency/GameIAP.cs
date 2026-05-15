using System;
using Foundation;
using GameConfig;
using UnityEngine.Purchasing;
using XGame.Scripts.IAP;

namespace GamePlay.UIMain.Widget
{
    public class GameIAP
    {
        public static void Purchase(string key, Action act, string from, Action<Product> productAct = null)
        {
            var info = GameConfigSys.iap.Find(x => x.productId == key);
            Action<Product> finished = product =>
            {
                productAct?.Invoke(product);

                Event.Instance.SendEvent(new ShowTips("Purchase Sucess"));
            };
            Action<Product, PurchaseFailureReason, string> failed = (product, failureReason, finalMessage) =>
            {
                Event.Instance.SendEvent(new ShowTips("Purchase Failed \n " + finalMessage));
            };
            IAPManager.Instance.Purchase(key, act, finished,failed, info.AdjustKey, info.price, info.name, from);
        }
    }
}