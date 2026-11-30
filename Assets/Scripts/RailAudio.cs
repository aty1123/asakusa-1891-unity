using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class RailClip {public float kmh;public string path;}
[Serializable] public class RailBank {public RailClip[] power,brake,roll,switchPower,switchBrake;public float[] launch;}
public class RailAudio : MonoBehaviour
{
    private class Voice {public RailClip row;public AudioSource source;public float level;}
    private List<Voice>[] voices;
    private bool modernStock;
    private AudioSource speech,doors,platform,joints,gearLoad,release;
    AudioClip takeupClip,releaseClip;
    bool takeupArmed = true, releaseArmed;
    private Dictionary<Voice,AudioSource[]> fields=new Dictionary<Voice,AudioSource[]>();
    private float platformMix;
    private RailBank bank;float lastDistance;int previousJoint;
    public bool tractionEnabled=true,runningEnabled=true,announcements=true,platformEnabled=true,doorEnabled=true;
    static readonly float[] cuts={18.26f,20.17f,23.13f,27.62f,33.4f,42.38f,43.9f,61.09f};
    AudioSource VoiceSource(bool loop=false){
        var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=loop;a.spatialBlend=0;return a;
    }
    public void Init(bool is1891){
        modernStock = is1891;
        bank = JsonUtility.FromJson<RailBank>(RailAssets.Get<TextAsset>(is1891 ? "Bank1891" : "Bank").text);
        var sets = is1891 ? new[] {bank.power, bank.brake, bank.roll, bank.switchPower, bank.switchBrake}
                          : new[] {bank.power, bank.brake, bank.roll};
        voices = new List<Voice>[sets.Length];
        for (int g=0; g<sets.Length; g++){
            voices[g]=new List<Voice>();
            foreach (var row in sets[g]){
                var a=VoiceSource(true);
                a.clip=RailAssets.Get<AudioClip>("Audio/"+System.IO.Path.GetFileNameWithoutExtension(row.path));
                if(!a.clip) throw new InvalidOperationException("Missing sound bank clip: "+row.path);
                voices[g].Add(new Voice{row=row,source=a});
            }
        }
        speech=VoiceSource();doors=VoiceSource();platform=VoiceSource();joints=VoiceSource();
        gearLoad=VoiceSource();release=VoiceSource();
        takeupClip=RailAssets.Get<AudioClip>("Audio/takeup");
        releaseClip=RailAssets.Get<AudioClip>("Audio/airrelease");
        speech.priority=35; doors.priority=45; platform.priority=55;
    }
    public void Announce(string code){if(announcements)One(speech,"south-"+code);}
    public void Door(bool opening){if(doorEnabled)One(doors,opening?"field-open":"field-close");}
    public void Platform(string clip){if(platformEnabled)One(platform,"platform-"+clip);}
    static void One(AudioSource a,string name){var clip=RailAssets.Get<AudioClip>("Audio/"+name);if(clip){a.clip=clip;a.Play();}}
    static int Band(float k){int i=0;while(i<cuts.Length && k>=cuts[i])i++;return i;}
    public void Mix(float kmh,float effort,int view,float m,float platformM,float nearestPlatform,bool moving,Transform[] cars,float cylinder){
        float outside=view==3?1f/(1f+Mathf.Max(0f,Mathf.Max(platformM-m,m-platformM-18*cars.Length))*.037f):1f;
        platformMix=Mathf.MoveTowards(platformMix,view==3?1:0,Time.deltaTime*7);
        doors.volume=(view<2?.58f:.9f)*outside;speech.volume=view<=1?.88f:.13f;
        platform.volume=view==3?.88f:(view==2?.43f:.18f)/(1f+.035f*nearestPlatform);
        if(!announcements)speech.Stop();if(!doorEnabled)doors.Stop();if(!platformEnabled)platform.Stop();
        float eventGain=(view<2?.68f:.92f)*outside;
        gearLoad.volume=eventGain;release.volume=eventGain;
        if(cylinder>.38f)releaseArmed=true;
        if(releaseArmed && cylinder<.10f){
            if(runningEnabled && releaseClip)release.PlayOneShot(releaseClip,.50f);
            releaseArmed=false;
        }
        if(!moving && effort<.03f)takeupArmed=true;
        if(takeupArmed && effort>.07f){
            if(runningEnabled && takeupClip)gearLoad.PlayOneShot(takeupClip,.44f);
            takeupArmed=false;
        }
        if(!runningEnabled){gearLoad.Stop();release.Stop();joints.Stop();}
        for(int g=0;g<voices.Length;g++){
            var v=voices[g];int lo=-1,hi=-1;
            if(!modernStock && g==0 && kmh<4){int k=0;while(k<bank.launch.Length&&kmh>=bank.launch[k])k++;lo=hi=Mathf.Min(k,v.Count-1);}
            else for(int i=0;i<v.Count;i++){
                float speed=v[i].row.kmh;if(!modernStock && g!=2 && (Band(kmh)!=Band(speed)||(g==0&&kmh>=4&&speed<4)))continue;
                if(speed<=kmh)lo=i;if(speed>=kmh&&hi<0)hi=i;
            }
            if(lo<0)lo=hi;if(hi<0)hi=lo;
            if(lo<0){float best=float.MaxValue;for(int i=0;i<v.Count;i++){float d=Mathf.Abs(v[i].row.kmh-kmh);if(d<best){best=d;lo=hi=i;}}}
            float f=lo==hi?0:Mathf.InverseLerp(v[lo].row.kmh,v[hi].row.kmh,kmh);
            bool rolling=g==2, carrier=g>=3, powering=g==0 || g==3;
            float load=Mathf.Sqrt(Mathf.Max(0,powering?effort:-effort));
            float layer=rolling ? (runningEnabled && moving ? Mathf.Clamp01(kmh/2.4f)*.68f : 0)
                                : (tractionEnabled ? load : 0);
            if(modernStock && !rolling){
                layer *= carrier ? Mathf.Lerp(.95f,.38f,Mathf.InverseLerp(28,84,kmh))
                                 : Mathf.SmoothStep(0,1,Mathf.Clamp01(kmh/3.5f));
            }
            for(int i=0;i<v.Count;i++){
                var u=v[i];float w=i==lo?Mathf.Cos(f*Mathf.PI/2):i==hi?Mathf.Sin(f*Mathf.PI/2):0;
                u.level=Mathf.Lerp(u.level,w*layer,1-Mathf.Exp(-Time.deltaTime*22));u.source.volume=u.level*.77f*(1-platformMix);
                if(u.level<.001f){RemoveField(u);if(u.source.isPlaying)u.source.Stop();continue;}
                bool fixedPitch=carrier || (!modernStock && g==0 && kmh<18.26f);
                float ratio=kmh/Mathf.Max(.35f,u.row.kmh);
                u.source.pitch=fixedPitch ? 1 : modernStock && !rolling ? Mathf.Clamp(ratio,.15f,2f) : Mathf.Clamp(ratio,.77f,1.28f);
                if(!u.source.isPlaying)u.source.Play();
                if(platformMix>.001f)Field(u,g,cars);else RemoveField(u);
            }
        }
        if(runningEnabled&&kmh>2&&m>=lastDistance&&m-lastDistance<7){
            foreach(float axle in axleOffsets)if(Mathf.FloorToInt((m-axle)/83.7f)!=Mathf.FloorToInt((lastDistance-axle)/83.7f)){
                joints.PlayOneShot(RailAssets.Get<AudioClip>("Audio/joint"+((previousJoint++)%3)),.24f*outside);
            }
        }lastDistance=m;
    }
    static readonly int[] fourCars={0,1,2,3},ends={0,3},middle={1,2},motorCars={0,3,4,7},allCars={0,1,2,3,4,5,6,7};
    void Field(Voice voice,int group,Transform[] cars){
        bool rolling=group==2;
        var slots=modernStock ? (rolling?fourCars:group>=3?middle:ends) : (rolling?allCars:motorCars);
        if(!fields.TryGetValue(voice,out var array)){
            array=new AudioSource[slots.Length];fields.Add(voice,array);
            for(int j=0;j<slots.Length;j++){
                int id=slots[j];var go=new GameObject("Axle sound "+id);
                go.transform.SetParent(cars[id],false);go.transform.localPosition=new Vector3(0,.72f,-9);
                var src=go.AddComponent<AudioSource>();src.playOnAwake=false;src.clip=voice.source.clip;src.loop=true;
                src.spatialBlend=1;src.minDistance=6;src.maxDistance=230;src.dopplerLevel=1;
                src.rolloffMode=AudioRolloffMode.Logarithmic;src.velocityUpdateMode=AudioVelocityUpdateMode.Dynamic;
                src.timeSamples=(voice.source.timeSamples+Mathf.FloorToInt(src.clip.samples*Mathf.Repeat((id+1)*.381966f,1f)))%src.clip.samples;
                src.volume=0;src.Play();array[j]=src;
            }
        }
        foreach(var src in array){src.pitch=voice.source.pitch;src.volume=voice.level*platformMix*(rolling?.38f:.53f);}
    }
    void RemoveField(Voice voice){
        if(!fields.TryGetValue(voice,out var nodes))return;
        foreach(var source in nodes){source.Stop();Destroy(source.gameObject);}
        fields.Remove(voice);
    }
    static readonly float[] axleOffsets={1.6f,3.7f,14.3f,16.4f};
}
