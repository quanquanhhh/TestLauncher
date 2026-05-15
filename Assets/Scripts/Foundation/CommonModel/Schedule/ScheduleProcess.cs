using Foundation.Storage;
using UnityEngine;

namespace Foundation
{
    public class ScheduleProcess: MonoBehaviour
    {
        public static bool LoadingFinished = false; 
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (AdMgr.Instance.isPlayAd || !LoadingFinished)
            {
                return;
            }

            if (pauseStatus)
            {
                Event.Instance.SendEvent(new FocusLeft());
                StorageManager.Instance.SaveDataAppExit();
            }
            else
            {
                Event.Instance.SendEvent(new FocusEnter());
            }
        }
        
        private void OnApplicationQuit()
        {
            StorageManager.Instance.SaveDataAppExit();
        }
    }
}