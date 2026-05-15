using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.FSM;
using UnityEngine;
using YooAsset;
using Event = Foundation.Event;

namespace GamePlay.LauncherFsm
{
    /// <summary>
    /// FsmCreateDownloader
    /// </summary>
    public class LauncherDownload: LauncherBase
    {
        IFsm<LauncherFsm> _fsm;
        private int lastProgress = 0;
        float startTime;
        private float targetprogress = 50;
        private float initProgress = 0;
        private List<string> checkMust = new();
        
        protected internal override async void OnEnter(IFsm<LauncherFsm> fsm)
        { 
            base.OnEnter(fsm);
            _fsm = fsm; 
            initProgress = fsm.Owner.accumulateProgress;
            var str = fsm.Owner.GetCheckTags();

            UniTaskMgr.Instance.WaitForFrame(2, () =>
            {
                DownloadUtility.Instance.OnCheckActivityDownLoad();
                DownloadUtility.Instance.OnCheckVipDownload();
            }).Forget(); 
            if (str.ContainsKey("must") && str["must"].Count > 0)
            {
                str["must"].Add("BuildIn");
                
                checkMust = str["must"]; 
                BundleDownloadGroupHandle _levelGroupHandle;
                
                _levelGroupHandle = BundleDownloader.Instance.DownloadGroup(checkMust, true, onProgress: DownloadProgress);
                 
                bool success = await _levelGroupHandle.Task;


                if (!success)
                {
                    Debug.LogError(" download game assets failed back to buildIn version" );
                    string oldVersion = PlayerPrefs.GetString("ResourceVersionKey", "");
                    oldVersion = string.IsNullOrEmpty(oldVersion) ? GlobalSetting.ResourceVersion : oldVersion;
                   
                    
                    var package = ResourceModule.Instance.GetPackage();

                    Debug.LogWarning("Try fallback to old version: " + oldVersion);

                    var fallbackOp = package.UpdatePackageManifestAsync(oldVersion, 60);
                    await fallbackOp.Task;

                    if (fallbackOp.Status == EOperationStatus.Succeed)
                    {
                        Debug.LogWarning("Fallback success. Use old version: " + oldVersion);

                        // 这里不要保存新版本
                        // 直接继续进入游戏
                        DownloadUtility.Instance.OnCheckLauncherGameAssets(checkMust); 
                    }
                    else
                    {
                        
                        //todo 做个弹窗吧,游戏资源加载失败， 重试
                        Debug.LogError("Fallback old manifest failed: " + fallbackOp.Error);
                    
                        return;
                    }
                }
                else
                {
                    DownloadUtility.Instance.OnCheckLauncherGameAssets(checkMust);
                    var version = ResourceModule.Instance.GetPackage().GetPackageVersion();
                    if (!string.IsNullOrEmpty(version))
                    {
                        PlayerPrefs.SetString("ResourceVersionKey", version);
                        Debug.Log("Store Local Res Version:" + version);
                    }
                }
            }
            else
            {
                fsm.Owner.accumulateProgress += targetprogress;
                DownloadUtility.Instance.OnCheckLauncherGameAssets(checkMust);
            } 
            ChangeState<LauncherUpdateOver>(fsm);
        }


        private void DownloadProgress(BundleDownloadGroupProgress obj)
        {
            _fsm.Owner.accumulateProgress = initProgress + targetprogress * obj.Progress;
            // Debug.Log("now check this " + obj.Progress);
        }
        // private async UniTask BeginDownload(ResourceDownloaderOperation downloader, IFsm<LauncherFsm> fsm )
        // { 
        //     // 注册下载回调 
        //     downloader.DownloadErrorCallback = OnDownloadErrorCallback;
        //     downloader.DownloadUpdateCallback = OnDownloadProgressCallback;
        //     downloader.DownloadFinishCallback = OnDownloadFinishCallback;
        //     downloader.DownloadFileBeginCallback = OnDownloadFileBeginCallback;
        //     downloader.BeginDownload();
        //     await downloader.Task;
        //
        //     // 检测下载结果
        //     if (downloader.Status != EOperationStatus.Succeed)
        //         return; 
        //     DownloadUtility.Instance.OnCheckLauncherGameAssets(checkMust);
        // }

        // private void OnDownloadFileBeginCallback(DownloadFileData data)
        // {
        //     Debug.Log(data);
        // }
        //
        // private void OnDownloadFinishCallback(DownloaderFinishData data)
        // {
        //     float endTime = Time.realtimeSinceStartup;
        //     float cost = (endTime - startTime);
        //     _fsm.Owner.debugInfo = $"download spend {cost:F2}s";   
        // }
        //
        //
        // private void OnDownloadProgressCallback(DownloadUpdateData data)
        // {
        //     int add = (int)(data.Progress * 100 - lastProgress) / 2;
        //     if (add != 0)
        //     {
        //         lastProgress = (int)(data.Progress * 100);
        //     }
        //
        //     var final = _fsm.Owner.accumulateProgress + add;
        //     _fsm.Owner.accumulateProgress = Math.Max(_fsm.Owner.accumulateProgress, final);
        // }
        //
        // private void OnDownloadErrorCallback(DownloadErrorData   error)
        // {
        //     Debug.Log(" error :" + error.ErrorInfo);
        // }

    }
}