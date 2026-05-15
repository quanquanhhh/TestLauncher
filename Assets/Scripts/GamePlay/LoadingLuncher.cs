 
using Cysharp.Threading.Tasks; 
using Foundation; 
using System;
using System.IO;
using UnityEngine; 
using YooAsset; 

namespace GamePlay
{
    public class LoadingLuncher : MonoBehaviour
    {
        private const string LastPauseUtcKey = "Diag_LastPauseUtc";
        private const string LastQuitUtcKey = "Diag_LastQuitUtc";
        private const string LastFocusLostUtcKey = "Diag_LastFocusLostUtc";
        private const string LastFocusEnterUtcKey = "Diag_LastFocusEnterUtc";
        private const string LastLaunchUtcKey = "Diag_LastLaunchUtc";
 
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
            LogLaunchReason();
            StartLauncher();
        }

        private void LogLaunchReason()
        {
            string reason = "Unknown";
            var now = DateTimeOffset.UtcNow;

            long pauseTs = ReadUnixTs(LastPauseUtcKey);
            long quitTs = ReadUnixTs(LastQuitUtcKey);
            long focusLostTs = ReadUnixTs(LastFocusLostUtcKey);
            long focusEnterTs = ReadUnixTs(LastFocusEnterUtcKey);
            long lastLaunchTs = ReadUnixTs(LastLaunchUtcKey);

            if (lastLaunchTs <= 0)
            {
                reason = "FirstLaunchOrNoHistory";
            }
            else
            {
                var sinceLastLaunch = now.ToUnixTimeSeconds() - lastLaunchTs;
                var sincePause = pauseTs > 0 ? now.ToUnixTimeSeconds() - pauseTs : long.MaxValue;
                var sinceQuit = quitTs > 0 ? now.ToUnixTimeSeconds() - quitTs : long.MaxValue;
                var sinceFocusLost = focusLostTs > 0 ? now.ToUnixTimeSeconds() - focusLostTs : long.MaxValue;
                var focusRecovered = focusEnterTs >= focusLostTs && focusLostTs > 0;

                if (sinceQuit <= 20)
                    reason = "NormalRelaunchAfterQuit";
                else if (sincePause <= 60 && sinceLastLaunch <= 120 && !focusRecovered)
                    reason = "LikelyProcessRecreatedAfterBackground";
                else if (sinceFocusLost <= 60 && !focusRecovered)
                    reason = "LikelyKilledInBackgroundBeforeFocusResume";
                else
                    reason = "ColdStartOrSystemLaunch";
            }

            PlayerPrefs.SetString(LastLaunchUtcKey, now.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();

            var line =
                $"[{now:O}] launchReason={reason}, " +
                $"pauseTs={pauseTs}, quitTs={quitTs}, focusLostTs={focusLostTs}, focusEnterTs={focusEnterTs}, " +
                $"persistentDataPath={Application.persistentDataPath}";
            Debug.Log("[LaunchDiag] " + line);
            AppendDiagLog(line);
        }

        private static long ReadUnixTs(string key)
        {
            string raw = PlayerPrefs.GetString(key, "0");
            return long.TryParse(raw, out var ts) ? ts : 0;
        }

        private static void AppendDiagLog(string line)
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "LaunchDiagnostics");
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "launch_diag.log");
                File.AppendAllText(file, line + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LaunchDiag] write file failed: " + e.Message);
            }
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
