 
using Cysharp.Threading.Tasks; 
using Foundation; 
using UnityEngine; 
using YooAsset; 

namespace GamePlay
{
    public class LoadingLuncher : MonoBehaviour
    {
 
        public bool LoadS3 = true;
        public bool RunAccountCheck = true;
        private int FrameRate = 60; 
        
        
        public static EPlayMode RunPlayMode = EPlayMode.EditorSimulateMode;
        
        private LauncherFsm.LauncherFsm launcherFsm;
        // private LauncherFsmTest launcherFsm2;
        private void Start()
        {
            
#if UNITY_ANDROID 
            MonitorManager.Instance.CheckLimited();
#endif
            StartAsync().Forget();
            StartLauncher();
        }


        public void Finish()
        {
            GameObject.Destroy(gameObject);
        }

        private void StartLauncher()
        {
            launcherFsm = new LauncherFsm.LauncherFsm();
            launcherFsm.Initialize();
            launcherFsm.Start();
            
        }

        private EPlayMode ResolvePlayMode()
        {
#if UNITY_EDITOR
            return RunPlayMode;
#else
            return EPlayMode.HostPlayMode;
#endif
        }

        private void Update()
        {
            if (launcherFsm != null)
            {
                // launcherFsm.Update();
                launcherFsm.Update();
            }
        }

        private async UniTask StartAsync()
        { 
            RunPlayMode = ResolvePlayMode();
            GlobalSetting.Configure(new YooAssetRuntimeConfig
            {
                PackageName =  GlobalSetting.PackageName, 
                PlayMode = RunPlayMode
            });
            Application.targetFrameRate = FrameRate;
            Application.runInBackground = true;
            
            GameCommon.GameName = GlobalSetting.PackageName;
             
            
            await UniTask.NextFrame();
            
             
        }
  
  
  
        
    }
}