namespace HarborGuard.Core
{
    /// <summary>Observe releases on both hands before choosing the hand that clicks.</summary>
    public sealed class DualPinchGesture
    {
        private readonly PinchGesture left=new PinchGesture(),right=new PinchGesture();
        private int active=-1;
        private PinchGesture Current => active==0?left:active==1?right:null;
        public bool Pressed => Current!=null&&Current.Pressed;
        public bool WantsFire => Current!=null&&Current.WantsFire;
        public void Block(){left.Block();right.Block();active=-1;}
        public void Sample(bool available,bool leftReady,float leftStrength,bool rightReady,float rightStrength,float delta)
        {
            left.Sample(0,leftStrength,available&&leftReady,delta);
            right.Sample(1,rightStrength,available&&rightReady,delta);
            if(right.Pressed)active=1;
            else if(left.Pressed)active=0;
            if(Current==null||!Current.Held)active=-1;
        }
    }
}
