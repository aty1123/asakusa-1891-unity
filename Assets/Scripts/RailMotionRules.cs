using System;

public static class RailMotionRules
{
    // Magnitudes and travel direction are separate. Brake work is always dissipative.
    public static float Travel(float previous,float speed,float acceleration,float dt,int direction)
    {
        float movingTime=dt;
        if(acceleration<0 && speed==0 && previous>0)movingTime=Math.Min(dt,-previous/acceleration);
        return direction*(previous+speed)*.5f*movingTime;
    }
    public static bool SweptContact(float nextGap,float travel)
    {
        return travel>0 && nextGap<=0 && nextGap+travel>=-.002f;
    }
    public static float AutoBrake(bool enabled,bool locked,float speed,float available)
    {
        if(!enabled || !locked)return 0;
        float envelope=speed*.9f+speed*speed/(2*.83f);
        if(available>envelope+.3f)return 0;
        return available<.7f?1.28f:1.02f;
    }
    public static bool PassStation(bool enabled,float remaining,int target,int terminal)
    {
        return !enabled && remaining< -12 && target!=terminal;
    }
    public static int Ahead(float[] markers,int first,int last,int station,int dir,float position)
    {
        int choice=dir>0?first:last;
        float best=float.MaxValue;
        for(int i=first;i<=last;i++)
        {
            float gap=(markers[i]-position)*dir;
            if(i==station && Math.Abs(gap)<=4)continue;
            if(gap< -4 || gap>=best)continue;
            best=gap;choice=i;
        }
        return choice;
    }
}
