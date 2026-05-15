using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using GamePlay.Utility;
using UnityEngine;
using UnityEngine.Networking;

namespace GamePlay.Component
{
    public class XResDownloadQueue : MonoBehaviour
    {
        private static XResDownloadQueue _instance;

        public static XResDownloadQueue Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject(nameof(XResDownloadQueue));
                    _instance = go.AddComponent<XResDownloadQueue>();
                    DontDestroyOnLoad(go);
                }

                return _instance;
            }
        }

        public static UniTask<byte[]> TryGetXRes(string photoname, Action<float> onProgress = null)
        {
            return Instance.TryGetXResInternal(photoname, onProgress);
        }

        [SerializeField] private string cacheFolderName = "XResCache";
        [SerializeField] private bool cancelCurrentWhenPause = true;
        [SerializeField] private int timeout = 10;

        private readonly Queue<DownloadTask> _queue = new Queue<DownloadTask>();
        private readonly HashSet<string> _queuedOrRunning = new HashSet<string>();
        private readonly Dictionary<string, List<RequestCallback>> _pendingCallbacks =
            new Dictionary<string, List<RequestCallback>>();
        private readonly Dictionary<string, float> _progressMap = new Dictionary<string, float>();

        private UnityWebRequest _currentRequest;
        private CancellationTokenSource _currentCts;
        private bool _isRunning;
        private bool _isPaused;

        private struct RequestCallback
        {
            public Action<string> OnSuccess;
            public Action<string> OnFail;
            public Action<float> OnProgress;
        }

        private class DownloadTask
        {
            public string Url;
        }

        public void DownloadImage(
            string url,
            Action<string> onSuccess = null,
            Action<string> onFail = null,
            Action<float> onProgress = null)
        {
            if (string.IsNullOrEmpty(url))
            {
                onFail?.Invoke("url is null or empty.");
                return;
            }

            if (TryGetCachedFilePath(url, out string cachePath))
            {
                onProgress?.Invoke(1f);
                onSuccess?.Invoke(cachePath);
                return;
            }

            AddCallback(url, onSuccess, onFail, onProgress);

            if (_queuedOrRunning.Contains(url))
                return;

            _queuedOrRunning.Add(url);
            _progressMap[url] = 0f;
            _queue.Enqueue(new DownloadTask { Url = url });

            StartQueue().Forget();
        }

        public UniTask<string> DownloadImageAsync(string url, Action<float> onProgress = null)
        {
            if (string.IsNullOrEmpty(url))
                return UniTask.FromResult("DownloadFailed: url is null or empty.");

            if (TryGetCachedFilePath(url, out string filePath))
            {
                onProgress?.Invoke(1f);
                return UniTask.FromResult(filePath);
            }

            var tcs = new UniTaskCompletionSource<string>();

            DownloadImage(
                url,
                cachePath => tcs.TrySetResult(cachePath),
                err => tcs.TrySetResult("DownloadFailed: " + err),
                onProgress
            );

            return tcs.Task;
        }

        public async UniTask<byte[]> TryGetXResInternal(string photoname, Action<float> onProgress = null)
        {
            if (string.IsNullOrEmpty(photoname))
                return null;

            string url = GetXResUrl(photoname);

            if (TryGetCachedBytes(url, out byte[] cachedBytes))
            {
                onProgress?.Invoke(1f);
                return cachedBytes;
            }

            string cachePath = await DownloadImageAsync(url, onProgress);

            if (cachePath.StartsWith("DownloadFailed"))
                return null;

            return TryReadFileBytes(cachePath, out byte[] bytes) ? bytes : null;
        }

        public bool ResourceInCache(string photoname)
        {
            if (string.IsNullOrEmpty(photoname))
                return false;

            return TryGetCachedBytes(GetXResUrl(photoname), out _);
        }

        public float GetXResProgress(string photoname)
        {
            if (string.IsNullOrEmpty(photoname))
                return 0f;

            return GetDownloadProgress(GetXResUrl(photoname));
        }

        public float GetDownloadProgress(string url)
        {
            if (TryGetCachedFilePath(url, out _))
                return 1f;

            return _progressMap.TryGetValue(url, out float progress) ? progress : 0f;
        }

        public bool IsQueuedOrDownloading(string photoname)
        {
            if (string.IsNullOrEmpty(photoname))
                return false;

            return _queuedOrRunning.Contains(GetXResUrl(photoname));
        }

        private async UniTaskVoid StartQueue()
        {
            if (_isPaused || _isRunning)
                return;

            _isRunning = true;

            while (!_isPaused && _queue.Count > 0)
            {
                DownloadTask task = _queue.Dequeue();

                _currentCts = new CancellationTokenSource();

                try
                {
                    string cachePath = await DownloadToCacheAsync(task.Url, _currentCts.Token);
                    CompleteSuccess(task.Url, cachePath);
                }
                catch (OperationCanceledException)
                {
                    Requeue(task.Url);
                }
                catch (Exception e)
                {
                    CompleteFail(task.Url, e.Message);
                }
                finally
                {
                    CleanupCurrent();
                }
            }

            _isRunning = false;
        }

        private async UniTask<string> DownloadToCacheAsync(string url, CancellationToken ct)
        {
            string cachePath = GetCachePath(url);

            if (TryGetCachedFilePath(url, out _))
            {
                UpdateProgress(url, 1f);
                return cachePath;
            }

            using var request = UnityWebRequest.Get(url);
            _currentRequest = request;
            request.timeout = timeout;

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();

            while (!operation.isDone)
            {
                ct.ThrowIfCancellationRequested();
                UpdateProgress(url, request.downloadProgress);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            ct.ThrowIfCancellationRequested();

#if UNITY_2020_1_OR_NEWER
            if (request.result != UnityWebRequest.Result.Success)
#else
            if (request.isNetworkError || request.isHttpError)
#endif
            {
                throw new Exception("Download failed: " + request.error + " url = " + url);
            }

            byte[] data = request.downloadHandler.data;

            if (data == null || data.Length == 0)
                throw new Exception("Downloaded data is empty. url = " + url);

            string dir = Path.GetDirectoryName(cachePath);
            string tempPath = cachePath + ".tmp";

            await UniTask.RunOnThreadPool(() =>
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (File.Exists(tempPath))
                    File.Delete(tempPath);

                File.WriteAllBytes(tempPath, data);

                if (File.Exists(cachePath))
                    File.Delete(cachePath);

                File.Move(tempPath, cachePath);
            }, cancellationToken: ct);

            await UniTask.SwitchToMainThread(ct);

            UpdateProgress(url, 1f);
            return cachePath;
        }

        private void AddCallback(
            string url,
            Action<string> onSuccess,
            Action<string> onFail,
            Action<float> onProgress)
        {
            if (!_pendingCallbacks.TryGetValue(url, out var list))
            {
                list = new List<RequestCallback>();
                _pendingCallbacks[url] = list;
            }

            list.Add(new RequestCallback
            {
                OnSuccess = onSuccess,
                OnFail = onFail,
                OnProgress = onProgress
            });

            if (_progressMap.TryGetValue(url, out float progress))
                onProgress?.Invoke(progress);
        }

        private void UpdateProgress(string url, float progress)
        {
            progress = Mathf.Clamp01(progress);
            _progressMap[url] = progress;

            if (!_pendingCallbacks.TryGetValue(url, out var callbacks))
                return;

            for (int i = 0; i < callbacks.Count; i++)
            {
                try
                {
                    callbacks[i].OnProgress?.Invoke(progress);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        private void CompleteSuccess(string url, string cachePath)
        {
            UpdateProgress(url, 1f);

            if (_pendingCallbacks.TryGetValue(url, out var callbacks))
            {
                for (int i = 0; i < callbacks.Count; i++)
                {
                    try
                    {
                        callbacks[i].OnSuccess?.Invoke(cachePath);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }

                _pendingCallbacks.Remove(url);
            }

            _queuedOrRunning.Remove(url);
            _progressMap.Remove(url);
        }

        private void CompleteFail(string url, string error)
        {
            if (_pendingCallbacks.TryGetValue(url, out var callbacks))
            {
                for (int i = 0; i < callbacks.Count; i++)
                {
                    try
                    {
                        callbacks[i].OnFail?.Invoke(error);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }

                _pendingCallbacks.Remove(url);
            }

            _queuedOrRunning.Remove(url);
            _progressMap.Remove(url);
        }

        private void Requeue(string url)
        {
            if (string.IsNullOrEmpty(url))
                return;

            _queuedOrRunning.Add(url);
            _queue.Enqueue(new DownloadTask { Url = url });
        }

        private void CleanupCurrent()
        {
            _currentRequest = null;

            try
            {
                _currentCts?.Dispose();
            }
            catch
            {
                // ignored
            }

            _currentCts = null;
        }

        private void OnApplicationPause(bool pause)
        {
            _isPaused = pause;

            if (pause)
            {
                if (cancelCurrentWhenPause)
                {
                    try { _currentCts?.Cancel(); } catch { }
                    try { _currentRequest?.Abort(); } catch { }
                }

                return;
            }

            StartQueue().Forget();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                return;

            _isPaused = false;
            StartQueue().Forget();
        }

        public bool TryGetCachedFilePath(string url, out string filePath)
        {
            filePath = GetCachePath(url);

            try
            {
                if (!File.Exists(filePath))
                    return false;

                FileInfo info = new FileInfo(filePath);
                return info.Exists && info.Length > 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("TryGetCachedFilePath failed: " + e.Message);
                filePath = null;
                return false;
            }
        }

        public bool TryGetCachedBytes(string url, out byte[] bytes)
        {
            bytes = null;

            try
            {
                string path = GetCachePath(url);

                if (!File.Exists(path))
                    return false;

                FileInfo info = new FileInfo(path);

                if (!info.Exists || info.Length <= 0)
                    return false;

                bytes = File.ReadAllBytes(path);
                return bytes.Length > 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("TryGetCachedBytes failed: " + e.Message);
                return false;
            }
        }

        public bool TryReadFileBytes(string filePath, out byte[] bytes)
        {
            bytes = null;

            try
            {
                if (!File.Exists(filePath))
                    return false;

                FileInfo info = new FileInfo(filePath);

                if (!info.Exists || info.Length <= 0)
                    return false;

                bytes = File.ReadAllBytes(filePath);
                return bytes.Length > 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("TryReadFileBytes failed: " + e.Message);
                return false;
            }
        }

        private string GetXResUrl(string photoname)
        {
            return GlobalSetting.GetPhotoUrl() + "/" + photoname + ".xres";
        }

        private string GetCacheDirectory()
        {
            return Path.Combine(Application.persistentDataPath, cacheFolderName);
        }

        private string GetCachePath(string url)
        {
            string fileName = GetStableFileName(url) + ".xres";
            return Path.Combine(GetCacheDirectory(), fileName);
        }

        private string GetStableFileName(string input)
        {
            using var md5 = MD5.Create();
            byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));

            StringBuilder sb = new StringBuilder(hash.Length * 2);

            for (int i = 0; i < hash.Length; i++)
                sb.Append(hash[i].ToString("x2"));

            return sb.ToString();
        }
    }
}