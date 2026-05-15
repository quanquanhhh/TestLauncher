using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.Storage;
using GamePlay.Component;
using GamePlay.Storage;
using Unity.VisualScripting;
using UnityEngine;

namespace GamePlay.UIMain
{
    public class ShowPhotosContent : UIWidget
    {
        [UIBinder("")] private GameObject _gameObject;
        [UIBinder("Photo")] private RectTransform PhotoModel;

        private int startIndex = 0;
        UICoverFlow2 flow;
        List<string> names = new List<string>();
        Dictionary<int, UguiMediaSource> medias = new ();

        private void UpdateActiveMedia(int activeIndex)
        {
            foreach (var pair in medias)
            {
                if (pair.Value == null)
                    continue;
                pair.Value.SetVideoActiveState(pair.Key == activeIndex);
            }
        }

        private void CreateCell()
        {
            flow.OnBindItem = (item, data, index) =>
            {
                string name = (string)data;

                var p1 = item.Find("p1");
                bool has = p1.GetComponent<UguiMediaSource>() != null;
                
                var media = p1.TryGetOrAddComponent<UguiMediaSource>();
                media.Init();
                bool isVideo = name.ToLower().Contains(".mp4");
                string sourceName = GUtility.GetPhotoName(name);
                media.SetSource(sourceName, isVideo, true).Forget();
                if (has)
                {
                    // p1.GetComponent<UguiMediaSource>().StopVideo();
                }
                if (!medias.ContainsKey(index))
                {
                    medias.Add(index, media);
                }
                media.SetVideoActiveState(index == flow.GetCenterIndex());
            };
            flow.OnMoveUpdate = (data, index) =>
            {
                string name = (string)data;
                if (UIModule.Instance.Get<ShowPhoto>() != null)
                {
                    UIModule.Instance.Get<ShowPhoto>().UpdatePhotoIndex(index,name); 
                }
                 
                bool isVideo = name.ToLower().Contains(".mp4");
                string sourceName = GUtility.GetPhotoName(name);
                medias[index].SetSource(sourceName, isVideo).Forget();
                UpdateActiveMedia(index);

            };
            flow.SideScale = 1.0f;
            flow.SideYOffset = 0f;
            flow.SideAlpha = 1.0f;
            flow.SetContain(1, 2);
            flow.SetLoop(true); 
            flow.SetData(names, PhotoModel, index:startIndex);
            UpdateActiveMedia(flow.GetCenterIndex());
            // flow.JumpTo(startIndex, true);   
        }

        public override void OnCreate()
        {
            base.OnCreate();
            names = (List<string>)userDatas[0];
            startIndex = (int)userDatas[1];
            flow = _gameObject.TryGetOrAddComponent<UICoverFlow2>();
            PhotoModel.anchorMin = new Vector2(0.5f, 0.5f);
            PhotoModel.anchorMax = new Vector2(0.5f, 0.5f);
            PhotoModel.sizeDelta = rectTransform.rect.size;
            
            PhotoModel.Find("p1").GetComponent<RectTransform>().sizeDelta =  rectTransform.rect.size;
            CreateCell();

        }

        private bool isplay = false;
        public void Play()
        { 
            isplay = true;
            flow.SetAutoScroll(true); 
        }

        public void Pause()
        {
            CancelPlay();
            
        }

        private void CancelPlay()
        {
            isplay = false;
            flow.SetAutoScroll(false);
        }
    }
}