# LauncherFSM 流程图

```mermaid
flowchart TD
    A[LauncherFsmTest.Initialize\n- InitRoot\n- CreateFsm\n- Subscribe GameUIFinished] --> B[LauncherFsmTest.Start\n- MarkLaunchBegin\n- Start LauncherSetUpViewTest]

    B --> C[State: LauncherSetUpViewTest\nOnEnter]
    C --> C1[CheckStorage\n初始化 Base/Photo/Daily/Activity/Statistics]
    C --> C2[ViewUtility.SetUpViewSize\nScreenSecurity.EnableAndroidSecureFlag]
    C --> C3[ShowLoading\n加载 Loading 预制体\n初始化轮播图 UICoverFlow]
    C3 --> D[ChangeState -> LauncherBootstrapTest]

    D --> E[State: LauncherBootstrapTest\nOnEnter 并行初始化]
    E --> E1[InitSdkAsync\nConfigManager/GetUseConfig\nPushNotification 请求\nInitSDKsByPlatform]
    E --> E2[InitYooAssetAsync\n解析版本/初始化包]
    E1 --> E3[LoadConfigAsync\n优先Web，失败回退Resources]
    E2 --> E4{离线或超时?}
    E4 -->|是| E5[StartWarmupDownloadIfPossible\n跳过前台下载]
    E4 -->|否| E6[UpdateManifestWithFallback\nCollectMustDownloadTags\nCreateDownloader]
    E6 --> E7{需要下载?}
    E7 -->|否| E8[OnCheckLauncherGameTestAssets]
    E7 -->|是| E9[DownloadMissingBundlesWithDeadline\n到时后后台继续]
    E3 --> E10[accumulateProgress >= 70]
    E9 --> E11[accumulateProgress 到 80]
    E5 --> E12[accumulateProgress >= 85]
    E8 --> E12
    E11 --> E12
    E10 --> E12
    E12 --> F[ChangeState -> LauncherGameTest]

    F --> G[State: LauncherGameTest\nOnEnter]
    G --> G1[InitGameFsm\nEnterGameDeal + 各系统初始化]
    G1 --> G2[GameFsm.ToState<GameStateLobby>]
    G --> G3[accumulateProgress = 80]

    H[LauncherFsmTest.Update 每帧]
    H --> H1[平滑显示进度\n自动推进至95%]
    H1 --> H2[ShowInitializeText/ShowDebugInfo]
    H2 --> H3{displayProgress==100 且 accumulateProgress==100?}
    H3 -->|是| H4[淡出并销毁Loading\n记录统计/FirstPlay=false\nScheduleProcess.LoadingFinished=true]

    I[Event: GameUIFinished]
    I --> I1[延迟0.25s后\naccumulateProgress = 100]
    I1 --> H
```
