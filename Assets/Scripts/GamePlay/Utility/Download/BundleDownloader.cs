using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GamePlay;
using UnityEngine;
using YooAsset;

namespace Foundation
{
    public enum EBundleDownloadState
    {
        Waiting,
        Downloading,
        Success,
        Failed
    }

    public class BundleDownloadTagProgress
    {
        public string Tag;

        public EBundleDownloadState State = EBundleDownloadState.Waiting;

        public int CurrentCount;
        public int TotalCount;

        public long CurrentBytes;
        public long TotalBytes;

        public string Error;

        public bool IsDone
        {
            get
            {
                return State == EBundleDownloadState.Success ||
                       State == EBundleDownloadState.Failed;
            }
        }

        public bool IsSuccess
        {
            get { return State == EBundleDownloadState.Success; }
        }

        public float Progress
        {
            get
            {
                if (State == EBundleDownloadState.Success)
                    return 1f;

                if (State == EBundleDownloadState.Failed)
                    return 0f;

                if (TotalBytes > 0)
                    return Mathf.Clamp01(CurrentBytes / (float)TotalBytes);

                if (TotalCount > 0)
                    return Mathf.Clamp01(CurrentCount / (float)TotalCount);

                return 0f;
            }
        }
    }

    public class BundleDownloadGroupProgress
    {
        public string GroupId;
        public bool Priority;

        public readonly Dictionary<string, BundleDownloadTagProgress> TagProgress =
            new Dictionary<string, BundleDownloadTagProgress>();

        public EBundleDownloadState State = EBundleDownloadState.Waiting;

        public string Error;

        public bool IsDone
        {
            get
            {
                return State == EBundleDownloadState.Success ||
                       State == EBundleDownloadState.Failed;
            }
        }

        public bool IsSuccess
        {
            get { return State == EBundleDownloadState.Success; }
        }

        /// <summary>
        /// Group 总进度。
        /// 这里按 tag 平均计算。
        /// 比如 5 个 tag，每个 tag 占 20%。
        /// </summary>
        public float Progress
        {
            get
            {
                if (TagProgress.Count <= 0)
                    return IsDone ? 1f : 0f;

                float total = 0f;

                foreach (var item in TagProgress.Values)
                {
                    total += item.Progress;
                }

                return Mathf.Clamp01(total / TagProgress.Count);
            }
        }

        public BundleDownloadTagProgress GetTagProgress(string tag)
        {
            if (string.IsNullOrEmpty(tag))
                return null;

            TagProgress.TryGetValue(tag, out var progress);
            return progress;
        }
    }

    public class BundleDownloadGroupHandle
    {
        private readonly UniTaskCompletionSource<bool> _tcs =
            new UniTaskCompletionSource<bool>();

        public string GroupId { get; private set; }
        public BundleDownloadGroupProgress Progress { get; private set; }

        public UniTask<bool> Task
        {
            get { return _tcs.Task; }
        }

        internal BundleDownloadGroupHandle(string groupId, BundleDownloadGroupProgress progress)
        {
            GroupId = groupId;
            Progress = progress;
        }

        internal void SetResult(bool success)
        {
            _tcs.TrySetResult(success);
        }

        internal void SetException(Exception exception)
        {
            _tcs.TrySetException(exception);
        }
    }

    internal class BundleDownloadGroupTask
    {
        public string GroupId;
        public bool Priority;
        public List<string> Tags;
        public BundleDownloadGroupHandle Handle;
        public Action<BundleDownloadGroupProgress> OnProgress;
    }

    /// <summary>
    /// Bundle 下载管理器
    ///
    /// 规则：
    /// 1. priority 队列按顺序下载，一个 group 一个 group 来
    /// 2. group 内部按 tag 一个一个下载
    /// 3. normal 队列只有在 priority 队列全部完成后，才开始下一个 tag
    /// 4. 如果 normal 正在下载时来了 priority：
    ///    - 当前 normal 的 tag 不会被打断
    ///    - priority 会立刻开始下载
    ///    - normal 当前 tag 完成后，会等待 priority 全部完成，再继续 normal 的下一个 tag
    /// </summary>
    public class BundleDownloader : SingletonComponent<BundleDownloader>
    {
        private int normalDownloadingMaxNum = 1;
        private int normalFailedTryAgain = 1;

        private int priorityDownloadingMaxNum = 3;
         private int priorityFailedTryAgain = 1;

        private readonly object _lock = new object();

        private readonly LinkedList<BundleDownloadGroupTask> _priorityQueue =
            new LinkedList<BundleDownloadGroupTask>();

        private readonly LinkedList<BundleDownloadGroupTask> _normalQueue =
            new LinkedList<BundleDownloadGroupTask>();

        private readonly Dictionary<string, BundleDownloadGroupHandle> _groups =
            new Dictionary<string, BundleDownloadGroupHandle>();

        private bool _priorityLoopRunning;
        private bool _normalLoopRunning;

        private int _priorityActiveGroupCount;
        private int _normalActiveGroupCount;

        private int _groupIndex;

        /// <summary>
        /// 单个 tag 下载。
        /// 不关心分体进度时，用这个。
        /// </summary>
        public BundleDownloadGroupHandle Download(string tag, bool priority = false, Action callback = null, Action<BundleDownloadGroupProgress> onprogress = null)
        {
            var handle = DownloadGroup(
                new List<string> { tag },
                priority,
                onprogress
            );
            if (callback != null)
            {
                WaitSingleDownloadResult(handle, callback).Forget();
            }
            return handle;
        }
        private async UniTaskVoid WaitSingleDownloadResult(
            BundleDownloadGroupHandle handle,
            Action successAction)
        {
            bool success = false;

            try
            {
                if (handle != null)
                {
                    success = await handle.Task;
                    if (success)
                    {
                        successAction?.Invoke();
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                success = false;
            }

        }

        /// <summary>
        /// 多个 tag 组成一个 group 下载。
        /// 想在外部获取 level1 / level2 / level3 这种分体进度时，用这个。
        /// </summary>
        public BundleDownloadGroupHandle DownloadGroup(
            List<string> tags,
            bool priority,
            Action<BundleDownloadGroupProgress> onProgress = null)
        {
            List<string> validTags = CreateValidTagList(tags);

            string groupId = CreateGroupId();

            var groupProgress = new BundleDownloadGroupProgress
            {
                GroupId = groupId,
                Priority = priority,
                State = EBundleDownloadState.Waiting
            };

            foreach (var tag in validTags)
            {
                groupProgress.TagProgress[tag] = new BundleDownloadTagProgress
                {
                    Tag = tag,
                    State = EBundleDownloadState.Waiting
                };
            }

            var handle = new BundleDownloadGroupHandle(groupId, groupProgress);

            var task = new BundleDownloadGroupTask
            {
                GroupId = groupId,
                Priority = priority,
                Tags = validTags,
                Handle = handle,
                OnProgress = onProgress
            };

            bool needStartPriorityLoop = false;
            bool needStartNormalLoop = false;

            lock (_lock)
            {
                _groups[groupId] = handle;

                if (priority)
                {
                    _priorityQueue.AddLast(task);

                    if (!_priorityLoopRunning)
                    {
                        _priorityLoopRunning = true;
                        needStartPriorityLoop = true;
                    }
                }
                else
                {
                    _normalQueue.AddLast(task);

                    if (!_normalLoopRunning)
                    {
                        _normalLoopRunning = true;
                        needStartNormalLoop = true;
                    }
                }
            }

            InvokeProgress(task);

            if (validTags.Count <= 0)
            {
                groupProgress.State = EBundleDownloadState.Success;
                handle.SetResult(true);
                InvokeProgress(task);
                return handle;
            }

            if (needStartPriorityLoop)
            {
                RunPriorityLoop().Forget();
            }

            if (needStartNormalLoop)
            {
                RunNormalLoop().Forget();
            }

            return handle;
        }

        /// <summary>
        /// 通过 groupId 获取 group 进度。
        /// 如果你不想只靠 callback，也可以外部轮询这个方法。
        /// </summary>
        public BundleDownloadGroupProgress GetGroupProgress(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;

            lock (_lock)
            {
                if (_groups.TryGetValue(groupId, out var handle))
                    return handle.Progress;
            }

            return null;
        }
        public List<BundleDownloadGroupProgress> GetAllGroupProgressSnapshot()
        {
            var result = new List<BundleDownloadGroupProgress>();

            lock (_lock)
            {
                foreach (var item in _groups)
                {
                    if (item.Value != null && item.Value.Progress != null)
                        result.Add(item.Value.Progress);
                }
            }

            return result;
        }
        private async UniTaskVoid RunPriorityLoop()
        {
            while (true)
            {
                BundleDownloadGroupTask task = null;

                lock (_lock)
                {
                    if (_priorityQueue.Count <= 0)
                    {
                        _priorityLoopRunning = false;
                        return;
                    }

                    task = _priorityQueue.First.Value;
                    _priorityQueue.RemoveFirst();

                    _priorityActiveGroupCount++;
                }

                bool success = false;

                try
                {
                    success = await ExecuteGroupTaskAsync(task, isPriorityLoop: true);
                    task.Handle.SetResult(success);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);

                    task.Handle.Progress.State = EBundleDownloadState.Failed;
                    task.Handle.Progress.Error = exception.Message;
                    task.Handle.SetResult(false);
                    InvokeProgress(task);
                }
                finally
                {
                    lock (_lock)
                    {
                        _priorityActiveGroupCount--;
                    }
                }
            }
        }

        private async UniTaskVoid RunNormalLoop()
        {
            while (true)
            {
                // normal 开始一个 group 前，先等 priority 全部清空
                while (HasPriorityWork())
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                BundleDownloadGroupTask task = null;

                lock (_lock)
                {
                    // 防止刚准备取 normal 时，priority 突然进来了
                    if (HasPriorityWorkUnsafe())
                    {
                        continue;
                    }

                    if (_normalQueue.Count <= 0)
                    {
                        _normalLoopRunning = false;
                        return;
                    }

                    task = _normalQueue.First.Value;
                    _normalQueue.RemoveFirst();

                    _normalActiveGroupCount++;
                }

                bool success = false;

                try
                {
                    success = await ExecuteGroupTaskAsync(task, isPriorityLoop: false);
                    task.Handle.SetResult(success);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);

                    task.Handle.Progress.State = EBundleDownloadState.Failed;
                    task.Handle.Progress.Error = exception.Message;
                    task.Handle.SetResult(false);
                    InvokeProgress(task);
                }
                finally
                {
                    lock (_lock)
                    {
                        _normalActiveGroupCount--;
                    }
                }
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
        }

        private async UniTask<bool> ExecuteGroupTaskAsync(
            BundleDownloadGroupTask task,
            bool isPriorityLoop)
        {
            var progress = task.Handle.Progress;
            progress.State = EBundleDownloadState.Downloading;
            InvokeProgress(task);

            bool allSuccess = true;

            foreach (var tag in task.Tags)
            {
                if (string.IsNullOrEmpty(tag))
                    continue;

                // normal group 内部，每开始下一个 tag 前，都要检查 priority。
                // 这样可以做到：
                // normal 当前 tag 继续下载；
                // 当前 tag 完成后，如果 priority 还没完成，就先等 priority。
                if (!isPriorityLoop)
                {
                    while (HasPriorityWork())
                    {
                        await UniTask.Yield(PlayerLoopTiming.Update);
                    }
                }

                bool tagSuccess = await DownloadOneTagAsync(task, tag);

                if (!tagSuccess)
                {
                    allSuccess = false;
                }
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            progress.State = allSuccess
                ? EBundleDownloadState.Success
                : EBundleDownloadState.Failed;

            if (!allSuccess && string.IsNullOrEmpty(progress.Error))
            {
                progress.Error = "One or more tags download failed.";
            }

            InvokeProgress(task);

            return allSuccess;
        }

        private async UniTask<bool> DownloadOneTagAsync(
            BundleDownloadGroupTask task,
            string tag)
        {
            var groupProgress = task.Handle.Progress;

            if (!groupProgress.TagProgress.TryGetValue(tag, out var tagProgress))
            {
                tagProgress = new BundleDownloadTagProgress
                {
                    Tag = tag,
                    State = EBundleDownloadState.Waiting
                };

                groupProgress.TagProgress[tag] = tagProgress;
            }

            var package = ResourceModule.Instance.GetPackage();
            if (package == null)
            {
                SetTagFailed(task, tag, "Package is null.");
                return false;
            }

            int maxNum = task.Priority
                ? priorityDownloadingMaxNum
                : normalDownloadingMaxNum;

            int tryAgain = task.Priority
                ? priorityFailedTryAgain
                : normalFailedTryAgain;

            ResourceDownloaderOperation downloader =
                package.CreateResourceDownloader(tag, maxNum, tryAgain);

            tagProgress.State = EBundleDownloadState.Downloading;
            tagProgress.TotalCount = downloader.TotalDownloadCount;
            tagProgress.TotalBytes = downloader.TotalDownloadBytes;
            tagProgress.CurrentCount = 0;
            tagProgress.CurrentBytes = 0;
            tagProgress.Error = null;

            InvokeProgress(task);

            if (downloader.TotalDownloadCount == 0)
            {
                tagProgress.State = EBundleDownloadState.Success;
                tagProgress.CurrentCount = tagProgress.TotalCount;
                tagProgress.CurrentBytes = tagProgress.TotalBytes;

                Debug.Log($"[BundleDownloader] No pending bundles. Group:{task.GroupId}, Tag:{tag}");

                InvokeProgress(task);
                return true;
            }

            if (!DownloadUtility.Instance.CheckPackageState())
            {
                return false;
            }

            Debug.Log(
                $"[BundleDownloader] Download start. " +
                $"Group:{task.GroupId}, " +
                $"Priority:{task.Priority}, " +
                $"Tag:{tag}, " +
                $"Count:{downloader.TotalDownloadCount}, " +
                $"Bytes:{downloader.TotalDownloadBytes}, " +
                $"MaxNum:{maxNum}, " +
                $"TryAgain:{tryAgain}"
            );

            downloader.DownloadUpdateCallback = data =>
            {
                tagProgress.CurrentCount = data.CurrentDownloadCount;
                tagProgress.TotalCount = data.TotalDownloadCount;
                tagProgress.CurrentBytes = data.CurrentDownloadBytes;
                tagProgress.TotalBytes = data.TotalDownloadBytes;

                InvokeProgress(task);
            };

            downloader.BeginDownload();
            await downloader.Task;

            if (downloader.Status != EOperationStatus.Succeed)
            {
                SetTagFailed(task, tag, downloader.Error);

                Debug.LogError(
                    $"[BundleDownloader] Download failed. " +
                    $"Group:{task.GroupId}, " +
                    $"Priority:{task.Priority}, " +
                    $"Tag:{tag}, " +
                    $"Error:{downloader.Error}"
                );

                return false;
            }

            tagProgress.State = EBundleDownloadState.Success;
            tagProgress.CurrentCount = tagProgress.TotalCount;
            tagProgress.CurrentBytes = tagProgress.TotalBytes;
            tagProgress.Error = null;

            Debug.Log(
                $"[BundleDownloader] Download finished. " +
                $"Group:{task.GroupId}, " +
                $"Priority:{task.Priority}, " +
                $"Tag:{tag}"
            );

            InvokeProgress(task);
            return true;
        }

        private void SetTagFailed(
            BundleDownloadGroupTask task,
            string tag,
            string error)
        {
            var groupProgress = task.Handle.Progress;

            if (!groupProgress.TagProgress.TryGetValue(tag, out var tagProgress))
            {
                tagProgress = new BundleDownloadTagProgress
                {
                    Tag = tag
                };

                groupProgress.TagProgress[tag] = tagProgress;
            }

            tagProgress.State = EBundleDownloadState.Failed;
            tagProgress.Error = error;

            if (string.IsNullOrEmpty(groupProgress.Error))
            {
                groupProgress.Error = $"Tag {tag} failed : {error}";
            }

            InvokeProgress(task);
        }

        private void InvokeProgress(BundleDownloadGroupTask task)
        {
            try
            {
                task.OnProgress?.Invoke(task.Handle.Progress);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private bool HasPriorityWork()
        {
            lock (_lock)
            {
                return HasPriorityWorkUnsafe();
            }
        }

        private bool HasPriorityWorkUnsafe()
        {
            return _priorityQueue.Count > 0 || _priorityActiveGroupCount > 0;
        }

        private string CreateGroupId()
        {
            lock (_lock)
            {
                _groupIndex++;
                return $"bundle_group_{_groupIndex}";
            }
        }

        private List<string> CreateValidTagList(List<string> tags)
        {
            var result = new List<string>();
            var set = new HashSet<string>();

            if (tags == null)
                return result;

            foreach (var tag in tags)
            {
                if (string.IsNullOrEmpty(tag))
                    continue;

                if (set.Contains(tag))
                    continue;

                set.Add(tag);
                result.Add(tag);
            }

            return result;
        }

        public void ClearNormalQueue()
        {
            lock (_lock)
            {
                _normalQueue.Clear();
            }

            Debug.Log("[BundleDownloader] Clear normal queue.");
        }

        public void ClearPriorityQueue()
        {
            lock (_lock)
            {
                _priorityQueue.Clear();
            }

            Debug.Log("[BundleDownloader] Clear priority queue.");
        }

        public void ClearFinishedGroups()
        {
            lock (_lock)
            {
                var removeList = new List<string>();

                foreach (var item in _groups)
                {
                    if (item.Value.Progress.IsDone)
                    {
                        removeList.Add(item.Key);
                    }
                }

                foreach (var groupId in removeList)
                {
                    _groups.Remove(groupId);
                }
            }

            Debug.Log("[BundleDownloader] Clear finished groups.");
        }

        public string GetDebugInfo()
        {
            lock (_lock)
            {
                return
                    $"PriorityQueue:{_priorityQueue.Count}, " +
                    $"NormalQueue:{_normalQueue.Count}, " +
                    $"PriorityActiveGroup:{_priorityActiveGroupCount}, " +
                    $"NormalActiveGroup:{_normalActiveGroupCount}, " +
                    $"PriorityLoop:{_priorityLoopRunning}, " +
                    $"NormalLoop:{_normalLoopRunning}, " +
                    $"Groups:{_groups.Count}";
            }
        }
    }
}