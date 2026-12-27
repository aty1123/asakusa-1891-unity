using UnityEngine;

public sealed partial class RailDrive
{
    readonly Renderer[] berthLights=new Renderer[24];
    Renderer stopLight;
    Texture2D display;
    Material lcdMat;
    readonly Color32[] pixels=new Color32[192*88];
    static readonly int[] glyph={119,36,93,109,46,107,123,37,127,111,63,122,83,91,56,8};
    Vector2 strap,velocityStrap;
    float lcdClock=-1,strapClock;
    void InitIndicators(){
        var desk=rail.named["lever"].parent;
        var frame=Prop("Train status display",desk,new Vector3(-.112f,2.176f,-.827f),new Vector3(.288f,.15f,.035f),signalDark,PrimitiveType.Cube);
        frame.transform.localRotation=Quaternion.Euler(21.2f,0,0);
        display=new Texture2D(192,88,TextureFormat.RGBA32,false){name="Cab status",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        lcdMat=new Material(rail.materials["lamp"]);lcdMat.SetFloat("_Kind",8);lcdMat.SetTexture("_BaseMap",display);
        Prop("LCD",frame.transform,new Vector3(0,0,-.527f),new Vector3(.92f,.86f,1),lcdMat,PrimitiveType.Quad);
        var box=Prop("Berth repeater",transform,Vector3.zero,new Vector3(.46f,.27f,.205f),signalDark,PrimitiveType.Cube);
        stopLight=Prop("Stop confirmation",box.transform,new Vector3(0,0,-.54f),new Vector3(.43f,.73f,.12f),signalDark,PrimitiveType.Sphere).GetComponent<Renderer>();
        Prop("Bracket",box.transform,new Vector3(0,1.96f,0),new Vector3(.12f,3.02f,.32f),signalDark,PrimitiveType.Cube);
    }
    void PixelRect(int x,int y,int width,int h,Color32 color){
        for(int j=y;j<y+h;j++)for(int i=x;i<x+width;i++)pixels[j*192+i]=color;
    }
    void Symbol(int value,int x,int y,int t,Color32 color){
        int a=glyph[value];
        if((a&1)!=0)PixelRect(x,y+t*8,t*5,t,color);
        if((a&2)!=0)PixelRect(x,y+t*4,t,t*5,color);
        if((a&4)!=0)PixelRect(x+t*4,y+t*4,t,t*5,color);
        if((a&8)!=0)PixelRect(x,y+t*4,t*5,t,color);
        if((a&16)!=0)PixelRect(x,y,t,t*5,color);
        if((a&32)!=0)PixelRect(x+t*4,y,t,t*5,color);
        if((a&64)!=0)PixelRect(x,y,t*5,t,color);
    }
    void UpdateIndicators(bool aligned,int near){
        var tr=stopLight.transform.parent;float at=Marker(near)+5.3f;
        var q=rail.SouthFacing(at);
        tr.SetPositionAndRotation(rail.SouthPoint(at)+q*new Vector3(Left(near)?-1.94f:1.94f,3.58f,0),q);
        stopLight.sharedMaterial=aligned?signalGreen:Mathf.Abs(m-Marker(near))<4?signalRed:signalDark;
        float dt=Mathf.Clamp(elapsed-strapClock,0,.0667f);strapClock=elapsed;
        var force=new Vector2((traction-regen-air)*motionSign*.092f,Mathf.Clamp(roll[0]*.016f,-.18f,.18f));
        if(v<.005f)force=Vector2.zero;
        velocityStrap+=((force-strap)*32f-velocityStrap*1.9f)*dt;
        strap=Vector2.ClampMagnitude(strap+velocityStrap*dt,.32f);
        Shader.SetGlobalVector("_StrapResponse",new Vector4(strap.x,strap.y,0,0));
        if(elapsed>=lcdClock&&elapsed-lcdClock<.065f)return;
        lcdClock=elapsed;
        PixelRect(0,0,192,88,new Color32(7,15,20,255));
        PixelRect(0,76,192,12,new Color32(23,46,55,255));
        for(int i=0;i<cars.Length;i++)PixelRect(5+23*i,79,19,6,leaf>.01f?Amber:Teal);
        int s=Mathf.Clamp(Mathf.RoundToInt(v*3.6f),0,999);
        if(s>=100)Symbol(s/100,7,31,4,Ink);
        if(s>=10)Symbol(s/10%10,32,31,4,Ink);
        Symbol(s%10,57,31,4,Ink);
        Symbol(notch==0?15:notch<0?11:12,92,36,3,HandleColor);
        Symbol(Mathf.Abs(notch),113,36,3,HandleColor);
        int dest=NextStop+1;
        Symbol(10,143,40,2,Teal);Symbol(dest/10,158,40,2,Teal);Symbol(dest%10,173,40,2,Teal);
        PixelRect(6,18,180,5,Edge);PixelRect(6,7,180,5,Edge);
        PixelRect(6,18,Mathf.RoundToInt(180*Mathf.Clamp01(air/1.28f)),5,Amber);
        PixelRect(6,7,Mathf.RoundToInt(180*Mathf.Clamp01(traction/.982f)),5,Teal);
        display.SetPixels32(pixels);display.Apply(false,false);
    }
    void ReleaseIndicators(){if(display)Destroy(display);if(lcdMat)Destroy(lcdMat);}
}
