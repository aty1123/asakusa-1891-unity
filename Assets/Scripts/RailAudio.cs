using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class RailClip {public float kmh;public string path;}
[Serializable] public class RailBank {public RailClip[] power,brake,roll,switchPower,switchBrake;public float[] launch;}
public class RailAudio : MonoBehaviour
{
    private class Voice {public RailClip row;public AudioSource source;public float level;}
    private List<Voice>[] voices;
    private bool fourCarStock;
    public bool ModernBank { get; private set; }
    public void ToggleBank()
    {
        if (!fourCarStock) return;
        foreach (var group in voices)
            foreach (var voice in group)
            {
                RemoveField(voice);
                voice.source.Stop();
                Destroy(voice.source);
            }
        LoadBank(!ModernBank);
        PlayerPrefs.SetInt("Rail1891NativeBank", ModernBank ? 1 : 0);
    }
    private AudioSource speech,doors,platform,joints,gearLoad,release,slide;
    bool filterExterior;
    AudioClip takeupClip,releaseClip;
    bool takeupArmed = true, releaseArmed;
    class FieldPoint { public AudioSource source;public AudioLowPassFilter filter; }
    readonly Dictionary<Voice,FieldPoint[]> fields=new Dictionary<Voice,FieldPoint[]>();
    readonly Stack<FieldPoint> idleField=new Stack<FieldPoint>();
    Vector3 listener;
    float listenerPlatform, trainPlatform;
    FieldPoint Rent(Transform car)
    {
        FieldPoint point;
        if(idleField.Count>0)point=idleField.Pop();
        else
        {
            var go=new GameObject("Bogie emitter");
            var src=go.AddComponent<AudioSource>();src.playOnAwake=false;src.loop=true;
            src.spatialBlend=1;src.minDistance=6;src.maxDistance=230;src.dopplerLevel=1;
            src.rolloffMode=AudioRolloffMode.Logarithmic;src.velocityUpdateMode=AudioVelocityUpdateMode.Dynamic;
            point=new FieldPoint{source=src,filter=go.AddComponent<AudioLowPassFilter>()};
            point.filter.lowpassResonanceQ=1f;
        }
        var t=point.source.transform;t.SetParent(car,false);t.localPosition=new Vector3(0,.72f,-9);
        t.gameObject.SetActive(true);return point;
    }
    private float platformMix;
    private RailBank bank;float lastDistance;int previousJoint;
    public bool tractionEnabled=true,runningEnabled=true,announcements=true,platformEnabled=true,doorEnabled=true;
    static readonly float[] cuts={18.26f,20.17f,23.13f,27.62f,33.4f,42.38f,43.9f,61.09f};
    AudioSource VoiceSource(bool loop=false){
        var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=loop;a.spatialBlend=0;return a;
    }
    AudioSource Emitter(string label)
    {
        var obj=new GameObject(label);obj.transform.SetParent(transform,false);
        var source=obj.AddComponent<AudioSource>();source.playOnAwake=false;
        source.minDistance=4;source.maxDistance=200;source.dopplerLevel=0;
        source.rolloffMode=AudioRolloffMode.Logarithmic;source.spread=55;
        return source;
    }
    public void PlaceSources(Vector3 ear,Vector3 platformAnchor,int view,Transform[] cars,bool leftDoor,float earEdge,float trainEdge,bool roomEffects)
    {
        listener=ear;filterExterior=roomEffects;
        listenerPlatform=1-Mathf.Clamp01(earEdge/32);
        trainPlatform=1-Mathf.Clamp01(trainEdge/32);
        float best=float.MaxValue;Transform nearby=cars[0];
        foreach(var car in cars)
        {
            float dist=(car.TransformPoint(0,1.4f,-9)-ear).sqrMagnitude;
            if(dist<best){best=dist;nearby=car;}
        }
        doors.transform.position=nearby.TransformPoint(leftDoor?-1.28f:1.28f,1.6f,-8);
        speech.transform.position=nearby.TransformPoint(0,2.73f,-8);
        joints.transform.position=nearby.TransformPoint(0,.48f,-3);
        gearLoad.transform.position=nearby.TransformPoint(0,.8f,-4);
        release.transform.position=nearby.TransformPoint(0,.72f,-10);
        platform.transform.position=platformAnchor;
        float space=view>=2?1f:.22f;
        doors.spatialBlend=speech.spatialBlend=joints.spatialBlend=gearLoad.spatialBlend=release.spatialBlend=space;
        platform.spatialBlend=.92f;
    }
    public void Init(bool is1891){
        fourCarStock = is1891;
        LoadBank(is1891 && PlayerPrefs.GetInt("Rail1891NativeBank", 0) != 0);
        speech=Emitter("Car PA");doors=Emitter("Door drive");platform=Emitter("Platform PA");joints=Emitter("Wheel joints");
        gearLoad=Emitter("Gear takeup");release=Emitter("Brake exhaust");
        slide=Emitter("Off-rail contact");slide.loop=true;slide.spatialBlend=1;
        slide.clip=RailAssets.Get<AudioClip>("Audio/scrape");
        takeupClip=RailAssets.Get<AudioClip>("Audio/takeup");
        releaseClip=RailAssets.Get<AudioClip>("Audio/airrelease");
        speech.priority=35; doors.priority=45; platform.priority=55;
    }
    void LoadBank(bool is1891)
    {
        ModernBank = is1891;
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
    }
    public bool Announce(string code, bool southbound=true)
    {
        if (!announcements || !southbound) return false;
        return One(speech,"south-"+code);
    }
    public void StopAnnouncement(){speech.Stop();}
    public void Incident(float strength,Vector3 point)
    {
        joints.transform.position=point;joints.spatialBlend=.76f;
        if (runningEnabled) One(joints,"impact",Mathf.Clamp(strength,.23f,.96f));
    }
    public void ContactSound(Vector3 at,float speed)
    {
        slide.transform.position=at;
        if(!runningEnabled || speed<.42f || !slide.clip){if(slide.isPlaying)slide.Stop();return;}
        slide.volume=.46f*Mathf.Clamp01(speed/15);
        slide.pitch=Mathf.Lerp(.60f,1.2f,Mathf.Clamp01(speed/22));
        if(!slide.isPlaying)slide.Play();
    }
    public void ResetMotion(float distance)
    {
        foreach (var group in voices)
            foreach (var voice in group) { voice.level=0;voice.source.Stop();RemoveField(voice); }
        speech.Stop();doors.Stop();platform.Stop();gearLoad.Stop();release.Stop();joints.Stop();slide.Stop();
        takeupArmed=true;releaseArmed=false;lastDistance=distance;
    }
    public void Door(bool opening){if(doorEnabled)One(doors,opening?"field-open":"field-close");}
    public void Platform(string clip){if(platformEnabled)One(platform,"platform-"+clip);}
    static bool One(AudioSource a,string name,float gain=1f)
    {
        var clip=RailAssets.Get<AudioClip>("Audio/"+name);
        if(!clip)return false;
        if(gain<1f)a.PlayOneShot(clip,gain);
        else {a.clip=clip;a.Play();}
        return true;
    }
    static int Band(float k){int i=0;while(i<cuts.Length && k>=cuts[i])i++;return i;}
    public void Mix(float kmh,float effort,int view,float m,float nearestPlatform,bool moving,Transform[] cars,float cylinder){
        platformMix=Mathf.MoveTowards(platformMix,view>=2?1:0,Time.deltaTime*7);
        doors.volume=(view<2?.58f:.9f);speech.volume=view<=1?.88f:.13f;
        platform.volume=view==3?.88f:(view==2?.43f:.18f)/(1f+.035f*nearestPlatform);
        if(!announcements)speech.Stop();if(!doorEnabled)doors.Stop();if(!platformEnabled)platform.Stop();
        float eventGain=view<2?.68f:.92f;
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
            if(!ModernBank && g==0 && kmh<4){int k=0;while(k<bank.launch.Length&&kmh>=bank.launch[k])k++;lo=hi=Mathf.Min(k,v.Count-1);}
            else for(int i=0;i<v.Count;i++){
                float speed=v[i].row.kmh;if(!ModernBank && g!=2 && (Band(kmh)!=Band(speed)||(g==0&&kmh>=4&&speed<4)))continue;
                if(speed<=kmh)lo=i;if(speed>=kmh&&hi<0)hi=i;
            }
            if(lo<0)lo=hi;if(hi<0)hi=lo;
            if(lo<0){float best=float.MaxValue;for(int i=0;i<v.Count;i++){float d=Mathf.Abs(v[i].row.kmh-kmh);if(d<best){best=d;lo=hi=i;}}}
            float f=lo==hi?0:Mathf.InverseLerp(v[lo].row.kmh,v[hi].row.kmh,kmh);
            bool rolling=g==2, carrier=g>=3, powering=g==0 || g==3;
            float load=Mathf.Sqrt(Mathf.Max(0,powering?effort:-effort));
            float layer=rolling ? (runningEnabled && moving ? Mathf.Clamp01(kmh/2.4f)*.68f : 0)
                                : (tractionEnabled ? load : 0);
            if(ModernBank && !rolling){
                layer *= carrier ? Mathf.Lerp(.95f,.38f,Mathf.InverseLerp(28,84,kmh))
                                 : Mathf.SmoothStep(0,1,Mathf.Clamp01(kmh/3.5f));
            }
            for(int i=0;i<v.Count;i++){
                var u=v[i];float w=i==lo?Mathf.Cos(f*Mathf.PI/2):i==hi?Mathf.Sin(f*Mathf.PI/2):0;
                u.level=Mathf.Lerp(u.level,w*layer,1-Mathf.Exp(-Time.deltaTime*22));u.source.volume=u.level*.77f*(1-platformMix);
                if(u.level<.001f){RemoveField(u);if(u.source.isPlaying)u.source.Stop();continue;}
                bool fixedPitch=carrier || (!ModernBank && g==0 && kmh<18.26f);
                float ratio=kmh/Mathf.Max(.35f,u.row.kmh);
                u.source.pitch=fixedPitch ? 1 : ModernBank && !rolling ? Mathf.Clamp(ratio,.15f,2f) : Mathf.Clamp(ratio,.77f,1.28f);
                if(!u.source.isPlaying)u.source.Play();
                if(platformMix>.001f)Field(u,g,cars);else RemoveField(u);
            }
        }
        if(runningEnabled&&kmh>2&&Mathf.Abs(m-lastDistance)<7){
            foreach(float axle in axleOffsets)if(Mathf.FloorToInt((m-axle)/83.7f)!=Mathf.FloorToInt((lastDistance-axle)/83.7f)){
                joints.PlayOneShot(RailAssets.Get<AudioClip>("Audio/joint"+((previousJoint++)%3)),.31f);
            }
        }lastDistance=m;
    }
    static readonly int[] fourCars={0,1,2,3},ends={0,3},middle={1,2},motorCars={0,3,4,7},allCars={0,1,2,3,4,5,6,7};
    void Field(Voice voice,int group,Transform[] cars){
        bool rolling=group==2;
        var slots=fourCarStock ? (rolling?fourCars:group>=3?middle:ends) : (rolling?allCars:motorCars);
        if(!fields.TryGetValue(voice,out var array)){
            array=new FieldPoint[slots.Length];fields.Add(voice,array);
            for(int j=0;j<slots.Length;j++)
            {
                int id=slots[j];var point=Rent(cars[id]);var src=point.source;
                src.clip=voice.source.clip;
                src.timeSamples=(voice.source.timeSamples+Mathf.FloorToInt(src.clip.samples*Mathf.Repeat((id+1)*.381966f,1f)))%src.clip.samples;
                src.volume=0;src.Play();array[j]=point;
            }
        }
        foreach(var point in array)
        {
            var src=point.source;src.pitch=voice.source.pitch;src.volume=voice.level*platformMix*(rolling?.38f:.53f);
            float distance=(src.transform.position-listener).magnitude;
            float cutoff=Mathf.Lerp(16500,3300,Mathf.Clamp01(distance/150))*Mathf.Lerp(1,.63f,Mathf.Abs(trainPlatform-listenerPlatform));
            point.filter.enabled=filterExterior;
            if(filterExterior)point.filter.cutoffFrequency=cutoff;
        }
    }
    void RemoveField(Voice voice)
    {
        if(!fields.TryGetValue(voice,out var nodes))return;
        foreach(var point in nodes)
        {
            var src=point.source;src.Stop();src.clip=null;src.gameObject.SetActive(false);
            src.transform.SetParent(transform,false);idleField.Push(point);
        }
        fields.Remove(voice);
    }
    static readonly float[] axleOffsets={1.6f,3.7f,14.3f,16.4f};
}
