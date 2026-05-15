using System;
using Foundation;
using TMPro;

namespace GamePlay.Game
{
    public class CommonLoad : UIWidget
    {
        [UIBinder("Text")] private TextMeshProUGUI text;

        private Action successAction;
        private string bundleStr;
        public override void OnCreate()
        {
            base.OnCreate(); 
        }

        public void Bind(string bundleStr, Action finishedAction)
        {
            this.bundleStr = bundleStr;
            successAction = finishedAction;
            EnableUpdate();
            gameObject.SetActive(true);
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            float progress = DownloadUtility.Instance.GetDownloadProgress(bundleStr);
            
            text.text =  $"{progress * 100f:F0}%";
            if (DownloadUtility.Instance.downloadState[bundleStr])
            {
                successAction?.Invoke();
                DisableUpdate();
            } 
        }
    }
}