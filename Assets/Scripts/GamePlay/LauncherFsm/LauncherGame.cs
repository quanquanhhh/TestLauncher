using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.AudioModule;
using Foundation.FSM;
using Foundation.Notification;
using Foundation.Statistics.FirebaseMgr;
using Foundation.Storage;
using GameConfig;
using GamePlay.Component;
using GamePlay.Game;
using GamePlay.Storage;
using GamePlay.UIMain;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Networking;
using XGame.Scripts.IAP;
using YooAsset;

namespace GamePlay.LauncherFsm
{
    public class LauncherGame : LauncherBase
    {
        protected internal override async void OnEnter(IFsm<LauncherFsm> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.BeginEnterGameProgress();
            InitGameFsm();
            fsm.Owner.accumulateProgress = Mathf.Max(fsm.Owner.accumulateProgress, 80f);

        }


        private void EnterGameDeal()
        {
            var baseInfo = StorageManager.Instance.GetStorage<BaseInfo>();
            var statis = StorageManager.Instance.GetStorage<StatisticsInfo>();
            
            if (statis.FirstInstall)
            {
                TBAMgr.Instance.SendInstallEvent();
                statis.FirstInstall = false;
            }

            TBAMgr.Instance.SendSessionEvent();
            if (!baseInfo.Setting.ContainsKey("music"))
            {
                baseInfo.Setting.Add("music", true);
            }

            if (!baseInfo.Setting.ContainsKey("audio"))
            {
                baseInfo.Setting.Add("audio", true);
            }
            
            if (!baseInfo.Setting.ContainsKey("shake"))
            {
                baseInfo.Setting.Add("shake", true);
            }
            if (!baseInfo.Setting.ContainsKey("autosize"))
            {
                baseInfo.Setting.Add("autosize", false);
            }

            GameConfigSys.CheckAdSaveInfo();
            if (!baseInfo.Currency.ContainsKey((int)ItemType.RemoveProp))
            {
                var count = GameConfigSys.item.Find(x => x.id == (int)ItemType.RemoveProp).initCount;
                baseInfo.Currency[(int)ItemType.RemoveProp] = count;
            }
            if (!baseInfo.Currency.ContainsKey((int)ItemType.UndoProp))
            {
                var count = GameConfigSys.item.Find(x => x.id == (int)ItemType.UndoProp).initCount;
                baseInfo.Currency[(int)ItemType.UndoProp] = count;
            }
            if (!baseInfo.Currency.ContainsKey((int)ItemType.RandomProp))
            {
                var count = GameConfigSys.item.Find(x => x.id == (int)ItemType.RandomProp).initCount;
                baseInfo.Currency[(int)ItemType.RandomProp] = count;
            }
            if (string.IsNullOrEmpty(baseInfo.LocaleCode))
            {
                baseInfo.LocaleCode = LocalizationSettings.SelectedLocale.Identifier.Code;
            }
            else
            {
                var locale = LocalizationSettings.AvailableLocales.GetLocale(baseInfo.LocaleCode);
                LocalizationSettings.SelectedLocale = locale;
            }

            if (baseInfo.Buff.VipExpire > 0 && !baseInfo.Buff.IsLifeVip)
            {
                //monthly vip
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                
                if (baseInfo.Buff.VipExpire <= now)
                {
                    // monthly vip expired
                    baseInfo.Buff.VipExpire = 0;
                    baseInfo.Buff.IsMonthlyVip = false; 
                }
                else
                {// 还没到期
                    var left = baseInfo.Buff.VipExpire - now;
                    UniTaskMgr.Instance.WaitForSecond(left, () =>
                    {
                        baseInfo.Buff.VipExpire = 0;
                        baseInfo.Buff.IsMonthlyVip = false; 
                        Foundation.Event.Instance.SendEvent(new VIPStateChange());
                    }).Forget();
                }
                
            }
 
            bool audio=baseInfo.Setting["audio"];
            bool music=baseInfo.Setting["music"];
            AudioModule.Instance.SetPlayAudioOn(audio);
            AudioModule.Instance.SoundOpen(music);
        }

        private void InitGameFsm()
        {
            EnterGameDeal();
            ItemUtility.Instance.OnInit();
            TileManager.Instance.InitData();
            GameFsm.Instance.OnInit();
            PushNotification.Instance.AddNotifications();
            FirebaseMgr.Instance.OnInit();
            // FirebaseNotification.Instance.OnInit();
            GameFsm.Instance.ToState<GameStateLobby>();
            
            ClearUnusedCacheLater().Forget();
            
        }




        private async UniTaskVoid ClearUnusedCacheLater()
        {  

            try
            {
                var package = ResourceModule.Instance.GetPackage();
                if (package == null)
                    return;
                var clearBundleOp = package.ClearCacheFilesAsync(EFileClearMode.ClearUnusedBundleFiles);
                await clearBundleOp.Task;

                if (clearBundleOp.Status != EOperationStatus.Succeed)
                {
                    Debug.LogWarning("ClearUnusedBundleFiles failed: " + clearBundleOp.Error);
                }
                var clearManifestOp = package.ClearCacheFilesAsync(EFileClearMode.ClearUnusedManifestFiles);
                await clearManifestOp.Task;

                if (clearManifestOp.Status != EOperationStatus.Succeed)
                {
                    Debug.LogWarning("ClearUnusedManifestFiles failed: " + clearManifestOp.Error);
                }

                Debug.Log("Clear unused YooAsset cache finished.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Clear unused YooAsset cache exception: " + e);
            } 
        }
    }
}