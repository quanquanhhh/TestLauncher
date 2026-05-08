using Foundation.FSM;

namespace GamePlay.LauncherFsmTest
{
    public class LauncherBaseTest : FsmState<LauncherFsmTest>
    {
        public  float stepDeltaProgress = 0f;
        protected internal override void OnEnter(IFsm<LauncherFsmTest> fsm)
        { 
            base.OnEnter(fsm);

            fsm.Owner.accumulateProgress = stepDeltaProgress;
        }
 

    }
}