using System;
using System.Collections.Generic;
using Foundation;
using Foundation.AudioModule;
using Foundation.Storage;
using GameConfig;
using GamePlay.Storage;
using GamePlay.UIMain;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GamePlay.Game
{
    [Window("GameChoosePhoto", WindowLayer.Popup)]
    public class ChoosePhoto : UIWindow
    { 
        [UIBinder("CloseBtn")] private Button closeBtn;
        [UIBinder("Normal")] private Transform  normal;
        [UIBinder("Ad")] private Transform  ad;
        [UIBinder("High")] private Transform  high;

        [UIBinder("Btn", "Normal")] private Button normalBtn;
        [UIBinder("Btn", "Ad")]     private Button  adBtn;
        [UIBinder("Btn", "High")]   private Button  highBtn;
        
        [UIBinder("refresh", "Normal")] private Button normalRefresh;
        [UIBinder("refresh", "Ad")]     private Button  adRefresh;
        [UIBinder("refresh", "High")]   private Button  highRefresh;


        [UIBinder("AdPlay")] private Button adPlay;
        [UIBinder("vipTimes")] private TextMeshProUGUI vipTimes;
        [UIBinder("text","AdPlay")] private TextMeshProUGUI adCnt;
        [UIBinder("CoinPlay")] private Button CoinPlay;
        [UIBinder("Play")] private Button Play;
        [UIBinder("Vip")] private Button vipPlay;
        [UIBinder("vipspine")] private SkeletonGraphic vipSpine;
        [UIBinder("text","Vip")] private TextMeshProUGUI vipText;
        
        
        CommonLoad normalLoad;
        CommonLoad secondLoad;
        CommonLoad thirdLoad;
        
        private string normalName = "";
        private string secondeName = "";
        private string thirdName = "";
        private string currentName;
        private int cost;
        private int finishedAd = 0;
        private int needAd = 0;

        private int vipLeftTime = 0;
        public override void OnCreate()
        {
            base.OnCreate();
            
            var dic = new Dictionary<string, object>();
            dic.Add("pos", "playEntrance");
            TBAMgr.Instance.SendLogEvent("guide", dic);       
            UIModule.Instance.Close<UIGuide>();
            closeBtn.onClick.AddListener(CloseFun);
            
            normalLoad = AddWidget<CommonLoad>(normal.Find("Download/Loading").gameObject,false);
            secondLoad = AddWidget<CommonLoad>(ad.Find("Download/Loading").gameObject,false);
            thirdLoad = AddWidget<CommonLoad>(high.Find("Download/Loading").gameObject,false);
            
            long stamp =  StorageManager.Instance.GetStorage<BaseInfo>().VipPhotoStamp;
            bool isToday = DateTimeOffset
                .FromUnixTimeSeconds(stamp)
                .LocalDateTime
                .Date == DateTime.Now.Date;
            if (!isToday)
            {
                StorageManager.Instance.GetStorage<BaseInfo>().VipPhotoStamp = DateTimeOffset.Now.ToUnixTimeSeconds();
                StorageManager.Instance.GetStorage<BaseInfo>().VipPhotoTimes = 0;
            }
            vipLeftTime = GameConfigSys.levelPhoto[0].vipLimit - StorageManager.Instance.GetStorage<BaseInfo>().VipPhotoTimes; 
            
            SetFirstPic();
            SetSecondPic();
            SetThirdPic();
            
            bool photocount = !string.IsNullOrEmpty(StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[0]) ;
            normalRefresh.gameObject.SetActive(photocount);
            normalRefresh.onClick.AddListener(() =>
            {
                normalRefresh.gameObject.SetActive(false);
                RefreshPhoto("first");
            });
            
            
            bool photocount2 = !string.IsNullOrEmpty(StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[1]) ; 
            adRefresh.gameObject.SetActive(photocount2);
            adRefresh.onClick.AddListener(() =>
            {
                adRefresh.gameObject.SetActive(false);
                RefreshPhoto("second");
            });
            
            
            bool photocount3 = !string.IsNullOrEmpty(StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[2]) ; 
            highRefresh.gameObject.SetActive(photocount3);
            highRefresh.onClick.AddListener(() =>
            {
                highRefresh.gameObject.SetActive(false);
                RefreshPhoto("third");
            });
            
             normalBtn.onClick.AddListener(()=>{Select(normalName);});
             adBtn.onClick.AddListener(()=>{Select(secondeName);});
             highBtn.onClick.AddListener(()=>{Select(thirdName);});
             
             adPlay.onClick.AddListener(OnAdPlayGame);
             Play.onClick.AddListener(OnPlayGame);
             CoinPlay.onClick.AddListener(OnCostPlayGame);
             vipPlay.onClick.AddListener(OnVipPlay);
             Select(normalName);
             ChangeVipSpine();
             
             CheckBoardShow();
             SubScribeEvent<VIPStateChange>(OnChangeVip);

        }

        private void CheckBoardShow()
        {
            normal.Find("CheckBoard").gameObject.SetActive(currentName == normalName);
            ad.Find("CheckBoard").gameObject.SetActive(currentName == secondeName);
            high.Find("CheckBoard").gameObject.SetActive(currentName == thirdName);
            
        }
        
        private void CloseFun()
        {
            Close();
            if (GameFsm.Instance.InGame())
            {
                GameFsm.Instance.ToState<GameStateLobby>();
            }
        }

        private void OnVipPlay()
        {
            AudioModule.Instance.ClickAudio();
            
            if (UserUtility.IsLifeVip)
            {
                PlayGame(currentName);
            }
            else
            {
                UIModule.Instance.ShowAsync<BuyVipPop>(1);
            }
        }

        private void OnChangeVip(VIPStateChange obj)
        {
            ChangeVipSpine();
        }
        

        public void ChangeVipSpine()
        {
            
            if (UserUtility.IsLifeVip)
            { 
                vipText.text = "Play";
            }
            else
            {
                vipText.text = "Only";
            }
            
             
            vipTimes.text =  GUtility.GetLocalizedString("LeftTimes", vipLeftTime);
            
        }
        private void OnCostPlayGame()
        {
            AudioModule.Instance.ClickAudio();
            if (GUtility.IsEnoughItem(ItemType.Coin, cost))
            {
                OnPlayGame();
            } 
        }

        private void OnPlayGame()
        {
            AudioModule.Instance.ClickAudio();
            PlayGame(currentName);
        }

        private void OnAdPlayGame()
        {
            AudioModule.Instance.ClickAudio();
            AdMgr.Instance.PlayRV(() =>
            {
                if (currentName == thirdName)
                {
                    finishedAd++;
                    if (finishedAd < needAd)
                    {
                        adCnt.text = finishedAd + " / " + needAd;
                        return;
                    }
                    else
                    {
                        StorageManager.Instance.GetStorage<BaseInfo>().VipPhotoTimes++;
                    }
                }
                PlayGame(currentName);
            },"levelchoose");
        }


        private void Select(string name)
        {
            currentName = name;
            normal.Find("select").gameObject.SetActive(name == normalName);
            ad.Find("select").gameObject.SetActive(name == secondeName);
            high.Find("select").gameObject.SetActive(name == thirdName);
            ShowButton(name);
            CheckBoardShow();
        }
        private void PlayGame(string pic)
        {
            StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.PhotoName = pic;
            StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.Level = StorageManager.Instance.GetStorage<BaseInfo>().Level + 1;
            GameFsm.Instance.ToState<GameStatePlay>();

            string text = pic == normalName ? "free" : pic == secondeName ? "rv" : pic == thirdName ? "vip" : "free";
            
            var dic = new Dictionary<string, object>();
            dic["chooseType"] = text;
            dic["choosePhoto"] = pic;
            TBAMgr.Instance.SendLogEvent("stage", dic);
            
            TileManager.Instance.RefreshLevelPic();
            Close();
            
        }

        private void RefreshPhoto(string photoType)
        {
            int index = 0;
            switch (photoType)
            {
                case "first":
                    index = 0;
                    StorageManager.Instance.GetStorage<PhotoInfo>().PhotoState[normalName].State = (int)PhotoState.Remove;
                    SetFirstPic(true);
                    break;
                case "second":
                    index = 1;
                    StorageManager.Instance.GetStorage<PhotoInfo>().PhotoState[secondeName].State = (int)PhotoState.Remove;
                    SetSecondPic(true);
                    break;
                case "third":
                    index = 2;
                    StorageManager.Instance.GetStorage<PhotoInfo>().PhotoState[thirdName].State = (int)PhotoState.Remove;
                    SetThirdPic(true);
                    break;
            }
            AudioModule.Instance.ClickAudio();
            StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[index] = StorageManager
                .Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[index];
            StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[index] = "";
        }

        private int GetAdCnt()
        {
            if (needAd > 0)
            {
                return needAd;
            }
            int level = StorageManager.Instance.GetStorage<BaseInfo>().Level + 1;
            needAd = GameConfigSys.GetVIPPhotoNeedCount(level);
            return needAd;
        }
        private void ShowButton(string name)
        {
            Play.gameObject.SetActive(name == normalName);
            int getadCnt = GetAdCnt();
            if (getadCnt == 1 || name == secondeName)
            {
                adCnt.text = "Free";
            }
            else
            { 
                adCnt.text = finishedAd + " / "+ needAd;
            }

            if (name == secondeName)
            {
                adPlay.gameObject.SetActive(true);
            }
            else if(name == thirdName)
            {
                bool show = vipLeftTime > 0 && !UserUtility.IsLifeVip;
                adPlay.gameObject.SetActive(show);
            }
            else
            {
                adPlay.gameObject.SetActive(false);
            }
            CoinPlay.gameObject.SetActive(name == secondeName);
            vipPlay.gameObject.SetActive(name == thirdName);
            
              if (name == secondeName)
            {
                cost = GameConfigSys.baseGame.LevelChooseCost;
                CoinPlay.transform.Find("text").GetComponent<TextMeshProUGUI>().text = cost.ToString();
            }
        }
 

        private async void SetFirstPic(bool isRefresh = false)
        {
            if (string.IsNullOrEmpty(StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[0]))
            {
                return;
            }
            var photo = StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[0];
            if (isRefresh)
            {
                photo = StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[0];
            }
            normal.Find("Mask").gameObject.SetActive(string.IsNullOrEmpty(photo));
            if (string.IsNullOrEmpty(photo))
            {
                return;
            }
            normalName = photo;
            
            bool has = ChangePhoto(photo, normal);
            
            if(!has)
            {
                var bundle = GameConfigSys.GetPhotoBundleTag(normalName);
                normalLoad.Bind(bundle, () => { ChangePhoto(photo, normal); });
            }
            AddStoragePhoto(photo, PhotoType.Level1);
        }

        private bool ChangePhoto(string name, Transform trans)
        {
            
            var str = GUtility.GetPhotoName(name); 
            string tagName = GameConfigSys.GetPhotoAtlasName(str);
            bool ismp4 = name.ToLower().Contains(".mp4");
            var texture =  AssetLoad.Instance.LoadSprite(str,tagName);
            trans.Find("VideoTag").gameObject.SetActive(ismp4);
            trans.Find("Download").gameObject.SetActive(texture == null);
            if (texture != null)
            {
                trans.Find("msk/image").GetComponent<Image>().sprite = texture;
                ApplyAspect(texture, trans.Find("msk/image").GetComponent<RectTransform>());
                return true;
            }
            return false;
        }
        private async void SetSecondPic(bool isRefresh = false)
        {
            if (string.IsNullOrEmpty(StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[1]))
            {
                return;
            }
            var photo = StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[1]; 
            if (isRefresh)
            {
                photo = StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[1];
            }
            ad.Find("Mask").gameObject.SetActive(photo == null);
            if (photo == null)
            {
                return;
            }

            secondeName = photo;
            
            
            bool has = ChangePhoto(photo, ad);
            
            if(!has)
            {
                var bundle = GameConfigSys.GetPhotoBundleTag(photo);
                secondLoad.Bind(bundle, () => { ChangePhoto(photo, ad); });
            }

            AddStoragePhoto(photo, PhotoType.Level2);
            
            
        }     
        private async void SetThirdPic(bool isRefresh = false)
        { 
            if (string.IsNullOrEmpty(StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[2]))
            {
                return;
            }
            var photo = StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelShowSelectPic[2]; 
            if (isRefresh)
            {
                photo = StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.LevelRefreshShowPic[2];
            }
            high.Find("Mask").gameObject.SetActive(photo == null);

            if (photo == null)
            {
                return;
            }
            thirdName = photo;
            
            
            bool has = ChangePhoto(photo, high);
            
            if(!has)
            {
                var bundle = GameConfigSys.GetPhotoBundleTag(photo);
                thirdLoad.Bind(bundle, () => { ChangePhoto(photo, high); });
            }
  
            AddStoragePhoto(photo, PhotoType.Level1, true);
            
            
        }        
        private void ApplyAspect( Sprite texture, RectTransform rt)
        { 
            float width = rt.rect.width;
            float height = rt.rect.height;
            float ratio = (float) width/texture.rect.width;
            float ratio2 = (float) height /texture.rect.height;
            float m = Math.Max(ratio, ratio2); 
            rt.sizeDelta = new Vector2(texture.rect.width * m , texture.rect.height * m);
        }
 

        private void AddStoragePhoto(string name, PhotoType from, bool highLevel = false)
        {
            GUtility.CheckPhotoState(name, (int)from, highLevel); 
        }
    }
}