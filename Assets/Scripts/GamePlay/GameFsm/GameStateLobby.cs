using Cysharp.Threading.Tasks;
using Foundation;
using Foundation.FSM; 
using GamePlay.UIMain; 

namespace GamePlay
{
    public class GameStateLobby : GameFsmBase
    {
        protected internal async override void OnEnter(IFsm<GameFsm> fsm)
        {
            base.OnEnter(fsm);
            // await DownloadPhoto();
            if (UIModule.Instance.Get<MainUI>() == null)
            {
                await UIModule.Instance.ShowAsync<MainUI>();
            }
            else
            {
                UniTaskCompletionSource ivTask = new UniTaskCompletionSource();
                GUtility.PlayIv("BackToLobby", () =>
                {
                    ivTask.TrySetResult();
                } );
                await UniTaskMgr.Instance.WaitForSecond(0.5f);//icon 收回0.5s
                await ivTask.Task;
            }
#if UNITY_EDITOR
            if (UIModule.Instance.Get<DebugPanel.DebugPanel>() == null)
            {
                await UIModule.Instance.ShowAsync<DebugPanel.DebugPanel>();
            }
#endif
 
            
            
            if (UIModule.Instance.Get<Tips>() == null)
            {
                await UIModule.Instance.ShowAsync<Tips>();
            }
            LobbySequence.Instance.OnStartLobbySequence();
        } 
        
    }
}