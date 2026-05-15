using System;
using System.Collections.Generic;
using Foundation;
using Foundation.GridViewLoop;
using Foundation.Storage;
using GameConfig;
using GamePlay.Storage;
using GamePlay.UIMain.Widget;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using XGame.Scripts.IAP;
using System.Linq;
using GamePlay.UIMain;
using Event = Spine.Event;
using SecretGift = GameConfig.SecretGift;

namespace GamePlay.Activity
{
    [Window("SecretViewPhotos", WindowLayer.Popup)]
    public class SecretViewPhotos : UIWindow
    {
        [UIBinder("CloseBtn")] private Button CloseBtn;
        [UIBinder("Photos")] private GameObject photos;
        [UIBinder("Title")] private TextMeshProUGUI title;
        [UIBinder("BuyBtn")] private Button buyBtn;
        [UIBinder("price")] private  TextMeshProUGUI price;
        [UIBinder("Content")] private  RectTransform _content;
        private SecretGift config;
        private SecretViewPhotosLoop _loop;
        private bool isbuy;
        private string currentKey;
        private List<string> names;
        private SecretGiftCell fromCell;
        private bool rvGroup = false;
        public override void OnCreate()
        {
            base.OnCreate();
            names = (List<string>) userDatas[0];
            config = (SecretGift)userDatas[1];
            rvGroup = (bool)userDatas[2];
            fromCell = (SecretGiftCell)userDatas[3];
            title.text = config.name;
            
           _loop = AddWidget<SecretViewPhotosLoop>(photos, true,names, config.name, rvGroup, config.name);

            buyBtn.onClick.AddListener(BuyFun);
            price.text = IAPManager.Instance.GetLocalizedPrice(config.BuyKey);
            isbuy = StorageManager.Instance.GetStorage<ActivityInfo>().SecretGiftInfo.Buys.ContainsKey(config.name) &&
                    StorageManager.Instance.GetStorage<ActivityInfo>().SecretGiftInfo.Buys[config.name];
            
            
            
            CloseBtn.onClick.AddListener(CloseFun);
            currentKey = config.BuyKey;
            buyBtn.gameObject.SetActive(!isbuy && !rvGroup);
            _content.offsetMax -= new Vector2(0, ViewUtility.AdjustTopHeight);
            
            
            var dic = new Dictionary<string, object>();
            dic["name"] = config.name;
            TBAMgr.Instance.SendLogEvent("secretshow",dic);
        }


        private void CloseFun()
        {
            isbuy = StorageManager.Instance.GetStorage<ActivityInfo>().SecretGiftInfo.Buys.ContainsKey(config.name) &&
                    StorageManager.Instance.GetStorage<ActivityInfo>().SecretGiftInfo.Buys[config.name];
            if (isbuy || rvGroup)
            {
                Close();
                return;
            }
            else 
            {
                bool isToday =
                    DateTimeOffset.FromUnixTimeSeconds(StorageManager.Instance.GetStorage<ActivityInfo>().SecretGiftInfo.LastShowDiscountTime).LocalDateTime.Date
                    == DateTime.Now.Date;
                if (isToday)
                {
                    Close();
                    return;
                }
                UIModule.Instance.ShowAsync<SecretKeep>(config.DiscountKey, config.name);
            }
            
        }

        public void UpdateAllCell()
        { 
            fromCell.Isbuyed();
            buyBtn.gameObject.SetActive(false);
            _loop.RefreshAll();
        }

        private void BuyFun()
        {
            GameIAP.Purchase(config.BuyKey, () =>
            {
                var dic = new Dictionary<string, object>();
                dic["name"] = config.name;
                dic["type"] = "iap";
                TBAMgr.Instance.SendLogEvent("secretbuy",dic);
                UpdateAllCell(); 
            },"secret"); 
        }
    }

    public class SecretViewPhotosItem
    {
        private GameObject lockImg;
        private GameObject RvTag;
        private GameObject PlayBtn;
        private GameObject kuang;
        private GameObject videoTag;
        private GameObject InfoBtn;
        private Image img;
        private SecretGiftInfo _secretGiftInfo;
        private SecretViewPhotosLoop _loop;
        private Dictionary<string, PhotoItem> _photoInfo;
        bool rvGroup = false;
        private bool finished = false;
        private string currentName;
        private string groupName;
        
        public SecretViewPhotosItem(GameObject obj, bool rvGroup = false,
            SecretViewPhotosLoop secretViewPhotosLoop = null, string groupName = "")
        {
            this.rvGroup = rvGroup;
            _loop = secretViewPhotosLoop;
            this.groupName = groupName;
            lockImg = obj.transform.Find("Lock").gameObject;
            RvTag = obj.transform.Find("Rv").gameObject;
            PlayBtn = obj.transform.Find("Play").gameObject;
            
            kuang = obj.transform.Find("kuang").gameObject;
            videoTag = obj.transform.Find("Tag").gameObject;
            InfoBtn =obj.transform.Find("Info").gameObject;
            img = obj.transform.Find("mask/Img").GetComponent<Image>();

            _secretGiftInfo= StorageManager.Instance.GetStorage<ActivityInfo>().SecretGiftInfo;
            _photoInfo = StorageManager.Instance.GetStorage<PhotoInfo>().PhotoState;
            RvTag.SetActive(rvGroup);
            PlayBtn.SetActive(rvGroup);
            lockImg.SetActive(!rvGroup);
            
            RvTag.GetComponent<Button>().onClick.AddListener(GetPhotoFromRv);
            PlayBtn.GetComponent<Button>().onClick.AddListener(PlayPhoto);
            InfoBtn.GetComponent<Button>().onClick.AddListener(ShowPhotos);
        }

        private void ShowPhotos()
        {
            if (!finished)
            {
                return;
            }
            _loop.ShowPhotosFull(currentName);
        }

        private void PlayPhoto()
        {
            StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.Level =
                StorageManager.Instance.GetStorage<BaseInfo>().Level;
            StorageManager.Instance.GetStorage<BaseInfo>().CurrentLevel.PhotoName = currentName;
            GameFsm.Instance.ToState<GameStatePlay>(groupName); 
            
            UIModule.Instance.Close<SecretView>();
            UIModule.Instance.Close<SecretViewPhotos>();
        }
        
        
        

        private void GetPhotoFromRv()
        {
            AdMgr.Instance.PlayRV(() =>
            {
                Foundation.Event.Instance.SendEvent(new AddPhoto((int)PhotoType.SecretGift,1,new List<string>(){ currentName }, photoStatus: (int)PhotoState.Lock));
                // UpdateContent(1,currentName, "");
                _loop.RefreshOrder();
            },"secret");
        }
        

        public void UpdateContent(int index, string name, string tag)
        {
            if (rvGroup)
            {
                lockImg.SetActive(false);
                bool nohas = !_photoInfo.ContainsKey(name) || _photoInfo[name].State == (int) PhotoState.None;
                RvTag.gameObject.SetActive(nohas);
                bool noUnlock = _photoInfo.ContainsKey(name) && _photoInfo[name].State == (int) PhotoState.Lock;
                PlayBtn.SetActive(noUnlock);
                finished = _photoInfo.ContainsKey(name) && _photoInfo[name].State == (int) PhotoState.Unlock;
            }
            else
            {
                lockImg.SetActive(!_secretGiftInfo.Buys.ContainsKey(tag) || !_secretGiftInfo.Buys[tag]);
                finished = _secretGiftInfo.Buys.ContainsKey(tag) && _secretGiftInfo.Buys[tag];
            }

            if (name == currentName)
            {
                return;
            }
            currentName = name;
            var config = GameConfigSys.GetPhotoByName(name);
            bool isvideo = config.name.ToLower().Contains(".mp4");
            videoTag.SetActive(isvideo);
            kuang.SetActive(!isvideo);

            string atlas = GameConfigSys.GetPhotoAtlasName(config.name);
            img.sprite = AssetLoad.Instance.LoadSprite(GUtility.GetPhotoName(config.name), atlas);
            GUtility.ApplyAspect(img.sprite, img.transform.parent.GetComponent<RectTransform>(), img.GetComponent<RectTransform>() ); 
        }
    }
    public class SecretViewPhotosLoop : UIWidget
    {
        
        [UIBinder("")] private GridView mLoopGridView;

        // private List<PhotoItem> itemData;
        private List<string> itemData;
        public int mTotalDataCount = 100;//total item count in the GridView  
        int mCurrentSelectIndex = -1;

        private bool gridInit = false;
        private string tag = "";
        private bool rvgroup = false;
        private string groupName = "";
        private Dictionary<string, PhotoItem> photoInfo;
        public override void OnCreate()
        {
            base.OnCreate();
            photoInfo = StorageManager.Instance.GetStorage<PhotoInfo>().PhotoState;
            itemData = (List<string>)userDatas[0];
            UpdateOrder();
            
            tag = (string)userDatas[1];
            rvgroup = (bool)userDatas[2];
            groupName = (string)userDatas[3];
            mTotalDataCount = itemData.Count;
            var s = ViewUtility.GetEnoughXScale();
            mLoopGridView.ItemSclae = s;
            
            mLoopGridView.InitGridView(mTotalDataCount, OnGetItemByRowColumn);
        }
        
        private void UpdateOrder()
        { 
            
            itemData = itemData
                .Select(x => new
                {
                    id = x,
                    finished = CheckFinished(x),
                    unlocked = CheckUnlock(x)
                })
                // 1. finished = true 的在最上面
                .OrderByDescending(x => x.finished)

                // 2. unlocked = true 的在前面
                .ThenByDescending(x => x.unlocked)

                // 3. 最后按 id 排，保证顺序稳定
                .ThenBy(x => int.TryParse(x.id, out var id) ? id : int.MaxValue)

                .Select(x => x.id)
                .ToList(); 
        }

        public void RefreshOrder()
        {
            UpdateOrder();
            mLoopGridView.RefreshAllShownItem();
            // mLoopGridView.MovePanelToItemByIndex(0);
        }

        private bool CheckFinished(string name)
        {
            return photoInfo.ContainsKey(name) && photoInfo[name].State == (int)PhotoState.Unlock;
        }

        private bool CheckUnlock(string name)
        {
            return photoInfo.ContainsKey(name) && photoInfo[name].State == (int)PhotoState.Lock;
        }


        public void RefreshAll()
        {
            mLoopGridView.RefreshAllShownItem();
            
        }
        LoopGridViewItem OnGetItemByRowColumn(GridView gridView, int index, int row, int column)
        {
            if (index < 0)
            {
                return null;
            } 
            LoopGridViewItem item = gridView.NewListViewItem("Item");
            var proxy = item.TryGetOrAddComponent<MonoCustomDataProxy>();
            var pitem = proxy.GetCustomData<SecretViewPhotosItem>();
            if (pitem == null)
            {
                pitem = new SecretViewPhotosItem(item.gameObject,rvgroup, this,groupName);
                proxy.SetCustomData(pitem);
            }

            pitem.UpdateContent(index,itemData[index],tag);
            return item;
        }

        public void ShowPhotosFull(string currentName)
        {
            var p = StorageManager.Instance.GetStorage<PhotoInfo>().PhotoState[currentName];
            var l = itemData.FindAll(x => CheckFinished(x));
            UIModule.Instance.ShowAsync<ShowPhoto>(p, l);
            
        }
    }
}