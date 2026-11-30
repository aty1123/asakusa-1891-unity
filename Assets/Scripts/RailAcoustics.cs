using UnityEngine;

// Attach to the moving listener so all source kinds share the same receiving space.
public sealed class RailAcoustics : MonoBehaviour
{
    volatile RailRoomKernel kernel;
    volatile float shell, platform, amount=1, door;
    public int Mode { get; private set; }
    void OnEnable()
    {
        Mode=Mathf.Clamp(PlayerPrefs.GetInt("RailRoomMix",2),0,2);
        Configure(false);
        AudioSettings.OnAudioConfigurationChanged+=Configure;
    }
    void OnDisable(){AudioSettings.OnAudioConfigurationChanged-=Configure;}
    void Configure(bool deviceChanged)
    {
        kernel=new RailRoomKernel(Mathf.Clamp(AudioSettings.outputSampleRate,8000,192000));
    }
    public void ChangeMix()
    {
        Mode=(Mode+1)%3;PlayerPrefs.SetInt("RailRoomMix",Mode);
    }
    public void Position(int view,float edgeDistance,float doorOpening)
    {
        shell=view==0?.91f:view==1?1:0;
        platform=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(edgeDistance/32f));
        amount=Mode==2?1:Mode==1?.58f:0;
        door=view<2?doorOpening:0;
    }
    void OnAudioFilterRead(float[] data,int channels)
    {
        var current=kernel;
        if(current!=null)current.Process(data,channels,shell,platform,amount,door);
    }
}
