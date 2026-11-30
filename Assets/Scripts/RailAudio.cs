using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class RailClip {public float kmh;public string path;}
[Serializable] public class RailBank {public RailClip[] power,brake,roll;public float[] launch;}
public class RailAudio : MonoBehaviour
{
    private class Voice {public RailClip row;public AudioSource source;public float level;}
    private List<Voice>[] voices=new List<Voice>[3];
    private AudioSource speech,doors,platform,joints;
    private Dictionary<Voice,AudioSource[]> fields=new Dictionary<Voice,AudioSource[]>();
    private float platformMix;
    private RailBank bank;float lastDistance;int previousJoint;
    public bool tractionEnabled=true,runningEnabled=true,announcements=true,platformEnabled=true,doorEnabled=true;
    static readonly float[] cuts={18.26f,20.17f,23.13f,27.62f,33.4f,42.38f,43.9f,61.09f};
    AudioSource VoiceSource(bool loop=false){
        var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=loop;a.spatialBlend=0;return a;
    }
    public void Init(){
        bank=JsonUtility.FromJson<RailBank>(RailAssets.Get<TextAsset>("Bank").text);
        var sets=new[]{bank.power,bank.brake,bank.roll};
        for(int g=0;g<3;g++){voices[g]=new List<Voice>();foreach(var row in sets[g]){
            var a=VoiceSource(true);a.clip=RailAssets.Get<AudioClip>("Audio/"+System.IO.Path.GetFileNameWithoutExtension(row.path));
            voices[g].Add(new Voice{row=row,source=a});
        }}
        speech=VoiceSource();doors=VoiceSource();platform=VoiceSource();joints=VoiceSource();
    }
    public void Announce(string code){if(announcements)One(speech,"south-"+code);}
    public void Door(bool opening){if(doorEnabled)One(doors,opening?"field-open":"field-close");}
    public void Platform(string clip){if(platformEnabled)One(platform,"platform-"+clip);}
    static void One(AudioSource a,string name){var clip=RailAssets.Get<AudioClip>("Audio/"+name);if(clip){a.clip=clip;a.Play();}}
    static int Band(float k){int i=0;while(i<cuts.Length && k>=cuts[i])i++;return i;}
    public void Mix(float kmh,float effort,int view,float m,float platformM,float nearestPlatform,bool moving,Transform[] cars){
        float outside=view==3?1f/(1f+Mathf.Max(0f,Mathf.Max(platformM-m,m-platformM-18*cars.Length))*.037f):1f;
        platformMix=Mathf.MoveTowards(platformMix,view==3?1:0,Time.deltaTime*7);
        doors.volume=(view<2?.58f:.9f)*outside;speech.volume=view<=1?.88f:.13f;
        platform.volume=view==3?.88f:(view==2?.43f:.18f)/(1f+.035f*nearestPlatform);
        if(!announcements)speech.Stop();if(!doorEnabled)doors.Stop();if(!platformEnabled)platform.Stop();
        for(int g=0;g<3;g++){
            var v=voices[g];int lo=-1,hi=-1;
            if(g==0 && kmh<4){int k=0;while(k<bank.launch.Length&&kmh>=bank.launch[k])k++;lo=hi=Mathf.Min(k,v.Count-1);}
            else for(int i=0;i<v.Count;i++){
                float speed=v[i].row.kmh;if(g!=2 && (Band(kmh)!=Band(speed)||(g==0&&kmh>=4&&speed<4)))continue;
                if(speed<=kmh)lo=i;if(speed>=kmh&&hi<0)hi=i;
            }
            if(lo<0)lo=hi;if(hi<0)hi=lo;
            if(lo<0){float best=float.MaxValue;for(int i=0;i<v.Count;i++){float d=Mathf.Abs(v[i].row.kmh-kmh);if(d<best){best=d;lo=hi=i;}}}
            float f=lo==hi?0:Mathf.InverseLerp(v[lo].row.kmh,v[hi].row.kmh,kmh);
            float layer=g==2?(runningEnabled&&moving?Mathf.Clamp01(kmh/2.4f)*.68f:0):(tractionEnabled&&cars.Length==8?Mathf.Sqrt(Mathf.Max(0,g==0?effort:-effort)):0);
            for(int i=0;i<v.Count;i++){
                var u=v[i];float w=i==lo?Mathf.Cos(f*Mathf.PI/2):i==hi?Mathf.Sin(f*Mathf.PI/2):0;
                u.level=Mathf.Lerp(u.level,w*layer,1-Mathf.Exp(-Time.deltaTime*22));u.source.volume=u.level*.77f*(1-platformMix);
                if(u.level<.001f){RemoveField(u);if(u.source.isPlaying)u.source.Stop();continue;}
                u.source.pitch=(g==0&&kmh<18.26f)?1:Mathf.Clamp(kmh/Mathf.Max(.35f,u.row.kmh),.77f,1.28f);
                if(!u.source.isPlaying)u.source.Play();
                if(platformMix>.001f)Field(u,g==2,cars);else RemoveField(u);
            }
        }
        if(runningEnabled&&kmh>2&&m>=lastDistance&&m-lastDistance<7){
            foreach(float axle in axleOffsets)if(Mathf.FloorToInt((m-axle)/83.7f)!=Mathf.FloorToInt((lastDistance-axle)/83.7f)){
                joints.PlayOneShot(RailAssets.Get<AudioClip>("Audio/joint"+((previousJoint++)%3)),.24f*outside);
            }
        }lastDistance=m;
    }
    static readonly int[] fourCars={0,1,2,3},motorCars={0,3,4,7},allCars={0,1,2,3,4,5,6,7};
    void Field(Voice voice,bool rolling,Transform[] cars){
        var slots=cars.Length==4?fourCars:(rolling?allCars:motorCars);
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
