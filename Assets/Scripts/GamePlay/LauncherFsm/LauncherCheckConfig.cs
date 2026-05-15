using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.FSM;
using Foundation.Notification;
using Foundation.Storage;
using GameConfig;
using GamePlay.Game;
using GamePlay.Storage;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;
using YooAsset;

namespace GamePlay.LauncherFsm
{
    public class LauncherCheckConfig :  LauncherBase
    {
        private IFsm<LauncherFsm> _fsm;
 

        protected internal override void OnInit(IFsm<LauncherFsm> fsm)
        {
            base.OnInit(fsm);
            
            stepDeltaProgress = 10f;
        }

        protected internal override async void OnEnter(IFsm<LauncherFsm> fsm)
        {
            base.OnEnter(fsm);
            _fsm = fsm;
            fsm.Owner.BeginCheckConfigProgress();
            PushNotification.Instance.CheckRequestAndroidPush();
            var task2 = CheckManifest(); //yooasset更新
            var task1 = CheckGameConfig(); // config && config 相关的 sys设置
            
            await UniTask.WhenAll(task1, task2);
            fsm.Owner.EndCheckConfigProgress();
            GameCommon.InitIAP();
            
            await UniTaskMgr.Instance.WaitForFrame(3);
            ChangeState<LauncherDownload>(_fsm); 
        }

        #region CheckGameConfig

        private int checkGameConfigTimeLimit = 3;
        
        private async UniTask CheckGameConfig()
        { 
            await LoadConfig();
            CheckPreDealConfig();
            CheckDownLoadTag();
        }
        private void CheckPreDealConfig()
        {
            GameConfigSys.GetActivityIconShowLevel();
            
            GameConfigSys.PreDealPhoto();
            GameConfigSys.PreLoadActivittyOpenLevel(); 
        }

        private async void CheckDownLoadTag()
        {

            List<string> tags = new();
            var info = StorageManager.Instance.GetStorage<BaseInfo>();
            TileManager.Instance.CheckSelectPic();
            foreach (var str in info.CurrentLevel.LevelShowSelectPic)
            {
                var tag = GUtility.GetPhotoTag(str);
                if (tags.Contains(tag))
                {
                    continue;
                }
                tags.Add(tag);
            } 
            foreach (var str in info.CurrentLevel.LevelRefreshShowPic)
            {
                if (string.IsNullOrEmpty(str))
                {
                    continue;
                }
                var tag = GUtility.GetPhotoTag(str);

                if (tags.Contains(tag))
                {
                    continue;
                }
                tags.Add(tag);
            }
            _fsm.Owner.AddCheckTag("must", tags);
        }

        private async UniTask LoadConfig()
        {
         
            var done =  await LoadGamePlayJsonData();
            if (string.IsNullOrEmpty(done))
            {
                var textAsset = Resources.Load<TextAsset>("Config/gameconfigs"); 
                if (textAsset == null)
                {
                    return;
                }

                done = textAsset.text;
            }
            string json = ConfigCrypto.DecryptResourceText(done,"running123123");
            ConfigPackage data = JsonConvert.DeserializeObject<ConfigPackage>(json);

            GameConfigSys.InitConfig(data); 
        }
        

        private async UniTask<string> LoadGamePlayJsonData()
        {
            if (!GameViewComponent._loadingLuncher.LoadS3)
            {
                return string.Empty;
            }
            string result = "";
            
            string url = $"{GlobalSetting.HostUrl}{GlobalSetting.ResourceVersion}/Config/{UserUtility.UserType}/gameconfigs.txt";
            Debug.Log(url);
            UnityWebRequest request = null;

            try
            {
                request = UnityWebRequest.Get(url);
                request.SetRequestHeader("User-Agent", "Mozilla/5.0");
                request.timeout = checkGameConfigTimeLimit;
                await request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    result = request.downloadHandler.text;
                }
                else
                { 
                    Debug.LogWarning($"Web load failed: {request.result}, code: {request.responseCode}");
                }
            }
            catch (Exception ex)
            {  
                Debug.LogWarning($"Exception: {ex.Message}");
            }

            return result;
        }
        

        #endregion


        #region CheckManifest
        private int checkManifestTimeLimit = 5;
        private int checkRemoteVersion = 5;


        private bool CanCheckPackageManifest( )
        {
            if (
                Application.internetReachability == NetworkReachability.NotReachable )
            { 
                return false;
            }

            return true;
        }
        private async UniTask CheckManifest()
        {
            var package = YooAssets.GetPackage(GlobalSetting.PackageName);
            string checkVersion = GlobalSetting.ResourceVersion;
            
            
            string oldVersion = PlayerPrefs.GetString("ResourceVersionKey", "");
            oldVersion = string.IsNullOrEmpty(oldVersion) ? GlobalSetting.ResourceVersion : oldVersion;
            

            if (CanCheckPackageManifest())
            {
                var operation = package.RequestPackageVersionAsync(timeout: checkRemoteVersion);
                await operation.Task;
                checkVersion = operation.Status == EOperationStatus.Succeed ?  operation.PackageVersion :
                    oldVersion;
                
                Debug.Log( $" RequestPackageVersionAsync = {operation.Status} , operation error = {operation.Error}");
            }
            else
            {
                checkVersion = oldVersion;
            }
            
            var checkManifest = package.UpdatePackageManifestAsync(checkVersion,checkManifestTimeLimit);
            await checkManifest.Task;
            Debug.Log($"Menifest version = {checkVersion} Old version = {oldVersion}  Status = {checkManifest.Status} operation error = {checkManifest.Error}" );
        }

        #endregion
        
    }
}