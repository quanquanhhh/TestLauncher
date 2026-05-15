using Foundation;
using GameConfig;
using TMPro;
using UnityEngine;

namespace GamePlay.UIMain.Widget
{
    public class EntranceCommon : UIWidget
    {
        [UIBinder("Active")] private GameObject _active;
        [UIBinder("iconA")] private GameObject iconA;
        [UIBinder("iconB")] private GameObject iconB;
        [UIBinder("icon1")] private GameObject icon1;
        [UIBinder("icon2")] private GameObject icon2;
        [UIBinder("InActive")] private GameObject _inactive;
        [UIBinder("ShowLevel")] private TextMeshProUGUI _unlockText;
        [UIBinder("Downloading")] private GameObject _download;

        private int openLevel;
        private int showLevel;
        private PhotoType _photoType;

        private bool isOpen = false;
        public override void OnCreate()
        {
            base.OnCreate();

            _photoType = (PhotoType)userDatas[0];
            openLevel = GameConfigSys.activityOpenLevel[_photoType];
            if (GameConfigSys.activityShowLevel.ContainsKey(_photoType))
            {
                
                showLevel = GameConfigSys.activityShowLevel[_photoType];
            }
            else
            {
                showLevel = 1;
            }
            SubScribeEvent<ChangeUserType>(OnChangeUserType);
            SubScribeEvent<DownloadBundleFinish>(OnDownloadBundleFinish);
            
            OnChangeUserType();
        }

        private void OnDownloadBundleFinish(DownloadBundleFinish obj)
        {
            if (isOpen || obj.activityId != (int)_photoType)
            {
                return;
            }
            
            DealActive();
        }

        private void OnChangeUserType(ChangeUserType obj = default)
        {
            if (iconA != null)
            {
                iconA.SetActive(UserUtility.UserType != "B");
            }
            
            if (icon1 != null)
            {
                icon1.SetActive(UserUtility.UserType != "B");
            }
            
            if (iconB != null)
            {
                iconB.SetActive(UserUtility.UserType == "B");
            }
            
            if (icon2 != null)
            {
                icon2.SetActive(UserUtility.UserType == "B");
            }
            
        }

        private bool ResFinished(string currentTag = "")
        { 
            if (!DownloadUtility.Instance.activityTags.ContainsKey(_photoType) ||
                DownloadUtility.Instance.activityTags[_photoType].Count == 0)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(currentTag) && DownloadUtility.Instance.CheckDownLoadState(currentTag))
            { 
                DownloadUtility.Instance.NeedDownLoad(currentTag, _photoType);
                return false;
            }

            return true;

        }

        public bool DealActive(string tag = "")
        {
            if (isOpen)
            {
                return false;
            }
            isOpen = false; 
            bool open = openLevel <= UserUtility.ShowLevel;
            bool show = showLevel <= UserUtility.ShowLevel
                        && openLevel > UserUtility.ShowLevel;
            
            _active.SetActive(open);
            _inactive.SetActive(show);
            if (show)
            {
                _unlockText.text = "Unlock Lv. " + openLevel;
                _download.SetActive(false);
            }
            else if(!ResFinished(tag))
            {
                _active.SetActive(false);
                _inactive.SetActive(true);
                _download.SetActive(true);
                _unlockText.gameObject.SetActive(false);
            }
            else
            {
                isOpen = open;
            }

            return open;
        }
    }
}