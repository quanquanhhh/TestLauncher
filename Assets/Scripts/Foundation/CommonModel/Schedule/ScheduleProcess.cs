using Foundation.Storage;
using System;
using UnityEngine;

namespace Foundation
{
    public class ScheduleProcess: MonoBehaviour
    {
        private const string LastPauseUtcKey = "Diag_LastPauseUtc";
        private const string LastQuitUtcKey = "Diag_LastQuitUtc";
        private const string LastFocusLostUtcKey = "Diag_LastFocusLostUtc";
        private const string LastFocusEnterUtcKey = "Diag_LastFocusEnterUtc";

        public static bool LoadingFinished = false; 
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (AdMgr.Instance.isPlayAd || !LoadingFinished)
            {
                return;
            }

            if (pauseStatus)
            {
                SaveTs(LastPauseUtcKey);
                SaveTs(LastFocusLostUtcKey);
                Event.Instance.SendEvent(new FocusLeft());
                StorageManager.Instance.SaveDataAppExit();
            }
            else
            {
                SaveTs(LastFocusEnterUtcKey);
                Event.Instance.SendEvent(new FocusEnter());
            }
        }
        
        private void OnApplicationQuit()
        {
            SaveTs(LastQuitUtcKey);
            StorageManager.Instance.SaveDataAppExit();
        }

        private static void SaveTs(string key)
        {
            PlayerPrefs.SetString(key, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();
        }
    }
}