using System;

// Stereo early reflections and a four-line, damped, orthogonal feedback network.
// This class has no Unity dependency or allocations in Process.
public sealed class RailRoomKernel
{
    readonly int rate, mask;
    readonly float[] left, right, a, b, c, d;
    readonly int da, db, dc, dd, e1, e2, e3, e4;
    int cursor;
    float la, lb, lc, ld, dryL, dryR, bassL, bassR;
    float enclosure, station, amount, openness;
    float ramp;
    public RailRoomKernel(int sampleRate)
    {
        rate = sampleRate;
        int size=1;
        while (size < rate*.19) size*=2;
        mask=size-1;
        left=new float[size]; right=new float[size]; a=new float[size]; b=new float[size]; c=new float[size]; d=new float[size];
        da=Delay(.0413);db=Delay(.0537);dc=Delay(.0679);dd=Delay(.0791);
        e1=Delay(.0127);e2=Delay(.0211);e3=Delay(.0359);e4=Delay(.0577);
        ramp=(float)(1-Math.Exp(-1.0/(rate*.07)));
    }
    int Delay(double seconds) => Math.Max(1,(int)Math.Round(rate*seconds));
    static float Gain(int samples,int sr,float seconds) => (float)Math.Pow(.001,samples/(sr*seconds));
    static float Peak(float x)
    {
        float abs=Math.Abs(x);
        if(abs<=.85f)return x;
        float excess=abs-.85f;
        float shaped=.85f+.145f*excess/(.145f+excess);
        return x<0?-shaped:shaped;
    }
    public void Process(float[] samples,int channels,float cabin,float platform,float level,float door)
    {
        if (channels<1 || samples.Length<channels) return;
        float step=(float)(1-Math.Exp(-samples.Length/(double)(channels*rate)*7));
        enclosure+=(cabin-enclosure)*step;station+=(platform-station)*step;openness+=(door-openness)*step;
        float shell=enclosure*(1-.46f*openness);
        float decay=(1.68f+.53f*station)*(1-shell)+(.43f+.20f*openness)*shell;
        float ga=Gain(da,rate,decay),gb=Gain(db,rate,decay),gc=Gain(dc,rate,decay),gd=Gain(dd,rate,decay);
        float damp=(float)(1-Math.Exp(-6.283185*(4100-1700*shell+450*station)/rate));
        float tone=(float)(1-Math.Exp(-6.283185*(7500-4600*shell)/rate));
        float bass=(float)(1-Math.Exp(-6.283185*175/rate));
        float late=(.34f+.10f*station)*(1-.63f*shell), early=.39f*(1-.48f*shell);
        for(int i=0;i+channels<=samples.Length;i+=channels)
        {
            amount+=(level-amount)*ramp;
            float x=samples[i],y=channels>1?samples[i+1]:x;
            dryL+=tone*(x-dryL);dryR+=tone*(y-dryR);
            bassL+=bass*(x-bassL);bassR+=bass*(y-bassR);
            int p=cursor;
            left[p]=x;right[p]=y;
            float el=.37f*right[(p-e1)&mask]+.27f*left[(p-e3)&mask]-.16f*right[(p-e4)&mask];
            float er=.34f*left[(p-e2)&mask]+.29f*right[(p-e4)&mask]-.15f*left[(p-e3)&mask];
            la+=damp*(a[(p-da)&mask]-la);lb+=damp*(b[(p-db)&mask]-lb);
            lc+=damp*(c[(p-dc)&mask]-lc);ld+=damp*(d[(p-dd)&mask]-ld);
            a[p]=.30f*(el+x)+ga*.5f*(la+lb+lc+ld);
            b[p]=.30f*(er+y)+gb*.5f*(la-lb+lc-ld);
            c[p]=.20f*(x+y)+gc*.5f*(la+lb-lc-ld);
            d[p]=.18f*(x-y)+gd*.5f*(la-lb-lc+ld);
            float wl=(x+(dryL-x)*(.22f+.50f*shell)+.12f*shell*bassL)*.88f+el*early+(la+lc-ld)*late;
            float wr=(y+(dryR-y)*(.22f+.50f*shell)+.12f*shell*bassR)*.88f+er*early+(lb+ld-lc)*late;
            float l=x+(Peak(wl)-x)*amount, r=y+(Peak(wr)-y)*amount;
            samples[i]=channels>1?l:.5f*(l+r);
            if(channels>1)samples[i+1]=r;
            cursor=(p+1)&mask;
        }
    }
}
