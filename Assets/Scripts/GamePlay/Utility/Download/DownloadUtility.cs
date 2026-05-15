using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.FSM;
using Foundation.Storage;
using GameConfig;
using GamePlay.Activity;
using GamePlay.Storage;
using GamePlay.UIMain.Widget;
using UnityEngine;
using UnityEngine.U2D;
using YooAsset;
using Event = Foundation.Event;

namespace GamePlay
{
    public class DownloadUtility : SingletonComponent<DownloadUtility>
    {
        public Dictionary<PhotoType, List<string>> activityTags = new Dictionary<PhotoType, List<string>>();
        public Dictionary<string, bool> downloadState =  new Dictionary<string, bool>(); 
        public Dictionary<string, float> downloadProgress = new Dictionary<string, float>();
        public override void OnInit()
        {
            base.OnInit();
            Event.Instance.Subscribe<CheckDownloadByLevel>(OnCheckDownloadByLevel);
        }
 


        public void OnCheckLauncherGameAssets(List<string> tags) //for level
        {
            foreach (var tag in tags)
            {
                downloadState[tag] = true; 
            }
            PreloadAtlas(tags).Forget();
        }

        private async UniTaskVoid PreloadAtlas(List<string> tags)
        {
            await UniTaskMgr.Instance.Yield();
            foreach (var tag in tags)
            {
                try
                {
                    await PreloadAtlasIfExists(tag);
                    await UniTaskMgr.Instance.Yield();
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"PreloadAtlas failed tag { tag } error = {e.Message}"); 
                }
            }
        }

        public void OnCheckVipDownload()
        {
            var tags=   GameConfigSys.GetActivityBundleTag(PhotoType.VIP);  
            DownloadTagsAsync(tags, PhotoType.VIP).Forget();
        }

        public void CheckChallengeDownload(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return;
            }
            List<string> tags = new() { };
            tags.Add(tag); 
            DownloadTagsAsync(tags, PhotoType.DailyChallenge).Forget();
        }

        public void NeedDownLoad(string tag, PhotoType ptype)
        {
            
            List<string> tags = new List<string>(); 
            tags.Add(tag); 
            DownloadTagsAsync(tags, ptype).Forget();
        }

        public void OnCheckActivityDownLoad()
        {
            int level = StorageManager.Instance.GetStorage<BaseInfo>().Level;
            foreach (var activityType in activityDownloadOrder)
            {
                if (!GameConfigSys.activityPhotos.ContainsKey(activityType))
                {
                    continue;
                }
                // var activityPhoto = [activityType];
                if (GameConfigSys.activityOpenLevel[activityType] - 2 > level)
                {
                    continue;
                }

                List<string> tags = new List<string>();

                switch (activityType)
                {
                    case  PhotoType.LimitedGift:
                        break;
                    case PhotoType.DailyChallenge:
                        CheckChallengeDownload(DailyChallengeEntrance.GetDownloadTag());
                        break;
                    default:
                        var a=   GameConfigSys.GetActivityBundleTag(activityType);
                        foreach (var tag in a)
                        {
                            if (tags.Contains(tag))
                            {
                                continue;
                            }
                            tags.Add(tag);
                        }
                        break;
                }

                if (tags.Count > 0 )
                {
                    DownloadTagsAsync(tags, activityType).Forget();
                    
                }
            }
        }

        private List<PhotoType> activityDownloadOrder = new List<PhotoType>()
        {
            PhotoType.Sign,
            PhotoType.LimitedGift,
            PhotoType.DailyChallenge,
            PhotoType.Pass,
            PhotoType.LuckyWheel,
            PhotoType.Shop,
            PhotoType.VIP,
            PhotoType.BeautyDraft,
            PhotoType.SecretGift,
            PhotoType.DraftPackage,
        };

        private void OnCheckDownloadByLevel(CheckDownloadByLevel obj)
        {
            OnCheckActivityDownLoad();
        }
        public bool CheckPackageState()
        {
            if (GlobalSetting.RuntimeConfig.PlayMode == EPlayMode.EditorSimulateMode ||
                GlobalSetting.RuntimeConfig.PlayMode == EPlayMode.OfflinePlayMode ||
                Application.internetReachability == NetworkReachability.NotReachable  )
            {
                return false;
            }

            return true;
        }

        public float GetDownloadProgress(string tag)
        {
            if (downloadProgress.TryGetValue(tag, out float progress))
            {
                return progress;
            }
            return 0;
        }
        public async UniTaskVoid DownloadTagsAsync(List<string> tags, PhotoType photoType, bool priority = false)
        {
            if (tags == null || tags.Count == 0 )
            {
                return;
            }

            if (!activityTags.ContainsKey(photoType))
            {
                activityTags.Add(photoType, new List<string>());
            } 
            foreach (var tag in tags)
            {
                if (string.IsNullOrEmpty(tag))
                    continue; 
                if (downloadState.TryGetValue(tag, out bool isDownloaded) && isDownloaded)
                    continue;
                downloadState[tag] = false;
                downloadProgress[tag] = 0;
                BundleDownloader.Instance.Download(tag,priority, async () =>
                {
                    OnActivityTagDownloadSuccess(tag, photoType).Forget();
                }, (e) =>
                {
                    downloadProgress[tag] = e.Progress;
                });
                await UniTaskMgr.Instance.Yield();
            } 
        }
        private async UniTaskVoid OnActivityTagDownloadSuccess(string tag, PhotoType photoType)
        {
            try
            {
                await PreloadAtlasIfExists(tag);
                downloadState[tag] = true;

                if (!activityTags.ContainsKey(photoType))
                    activityTags.Add(photoType, new List<string>());

                if (!activityTags[photoType].Contains(tag))
                    activityTags[photoType].Add(tag);


                CheckActivityOpen(photoType, tag);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"OnActivityTagDownloadSuccess failed. tag={tag}, error={e}");
            }
        }
        
        private void CheckActivityOpen(PhotoType photoType, string bundle)
        {
            Event.Instance.SendEvent(new DownloadBundleFinish((int)photoType, bundle)); 
        }

        public bool CheckDownLoadState(string tag)
        {
            return downloadState.ContainsKey(tag) && downloadState[tag];
        }
       
        public async UniTask PreloadAtlasIfExists(string atlasLocation)
        {
            var package =
                ResourceModule.Instance.GetPackage();
            if (package == null)
                return; 

            if (string.IsNullOrEmpty(atlasLocation))
                return;
            atlasLocation += "_asset";
            // 不存在就什么都不做
            if (!package.CheckLocationValid(atlasLocation))
                return;

            
            var handle = package.LoadAssetAsync<SpriteAtlas>(atlasLocation);
            // yield return handle;
            await handle.Task;
            if (handle.Status == EOperationStatus.Succeed)
            {
                SpriteAtlas atlas = handle.GetAssetObject<SpriteAtlas>();
                if (atlas != null)
                {
                    // _atlasHandles[atlasLocation] = handle;
                    AssetLoad.Instance.PreLoadAtlas(atlasLocation); 
                }
                else
                {
                    handle.Release();
                    Debug.LogWarning($"[AtlasPreload] loaded but atlas is null : {atlasLocation}");
                }
            }
            else
            {
                handle.Release();
                Debug.LogWarning($"[AtlasPreload] preload failed : {atlasLocation}, error = {handle.LastError}");
            }
        }
 
    }
}