using System;
namespace HarborGuard.Core
{
    public readonly struct MonsterOffset
    {
        public readonly float X,Y,Z;
        public MonsterOffset(float x,float y,float z){X=x;Y=y;Z=z;}
    }
    public static class MonsterMotion
    {
        public static MonsterOffset Evaluate(int type,float age,int seed,int wave,bool practice)
        {
            if(practice)return new MonsterOffset(0,0,0);
            float t=Math.Max(0,age-.45f),ramp=Math.Min(1,t/.65f),speed=.7f+.05f*Math.Max(1,Math.Min(8,wave));
            float p=seed*.91f,tick=t*speed;
            if(type==0)return new MonsterOffset((float)Math.Sin(tick*1.7+p)*1.1f*ramp,
                (.85f+(float)Math.Sin(tick*2.2+p)*.30f)*ramp,(float)Math.Sin(tick*.9+p)*.65f*ramp);
            if(type==1)
            {
                float dive=Math.Max(0,(float)Math.Sin(tick*1.5f+p));
                return new MonsterOffset((float)Math.Sin(tick*1.1+p)*.8f*ramp,(.9f-.5f*dive)*ramp,-1.1f*dive*ramp);
            }
            // The warden is four metres tall: a narrow sway keeps its slot readable.
            if(type==3)return new MonsterOffset((float)Math.Sin(tick*.5f+p)*.22f*ramp,(float)Math.Sin(tick*.75f+p)*.05f*ramp,
                (float)Math.Sin(tick*.35f+p)*.10f*ramp);
            // Sea fog never holds a straight line, so the wraith drifts wider but stays in its lane.
            if(type==4)return new MonsterOffset((float)Math.Sin(tick*1.35f+p)*.62f*ramp,(float)Math.Sin(tick*1.9f+p)*.12f*ramp,
                (float)Math.Sin(tick*.8f+p)*.34f*ramp);
            // The scrap colossus is heavy: it leans on its lane instead of weaving across it.
            if(type==5)return new MonsterOffset((float)Math.Sin(tick*.6f+p)*.38f*ramp,0,(float)Math.Sin(tick*.45f+p)*.12f*ramp);
            // The tide horror crawls four-limbed, so it scuttles side to side.
            if(type==6)return new MonsterOffset((float)Math.Sin(tick*1.5f+p)*.78f*ramp,0,(float)Math.Sin(tick*1.1f+p)*.3f*ramp);
            return new MonsterOffset((float)Math.Sin(tick*1.2+p)*.6f*ramp,0,(float)Math.Sin(tick*.7+p)*.22f*ramp);
        }
    }
}
