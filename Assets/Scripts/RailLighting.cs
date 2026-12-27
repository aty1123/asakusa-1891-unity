using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class RailLighting : MonoBehaviour
{
    public int Beam { get; private set; }
    public bool Tail { get; private set; }
    public bool Cabin { get; private set; }
    public bool Desk { get; private set; }
    readonly List<Light> cabinLights=new List<Light>();
    readonly Light[] headlights=new Light[2];
    readonly Dictionary<Material,Material> interiorMaterials=new Dictionary<Material,Material>();
    struct EmissiveProperty {public Material mat;public int id;public Vector4 value;}
    readonly List<EmissiveProperty> emissions=new List<EmissiveProperty>();
    Light deskLight;
    ReflectionProbe stationProbe;
    bool applied;
    float warmup,inside,tailLevel,deskLevel;
    readonly static int Levels=Shader.PropertyToID("_RailLightLevels");
    string prefix;

    public void Install(Transform[] cars,bool modern,RailAssets assets)
    {
        var firstCar=cars[0];
        prefix=modern?"Rail1891Lights.":"Rail1001Lights.";
        Beam=Mathf.Clamp(PlayerPrefs.GetInt(prefix+"beam",1),0,2);
        Tail=PlayerPrefs.GetInt(prefix+"tail",1)!=0;
        Cabin=PlayerPrefs.GetInt(prefix+"cabin",1)!=0;
        Desk=PlayerPrefs.GetInt(prefix+"desk",0)!=0;
        // Analytic spot falloff. Keep the projector in front of the outer nose skin.
        for(int j=0;j<2;j++){
            var position=modern?new Vector3(1.06f,3.08f,-.241f):new Vector3(1.055f,3.242f,.18f);
            position.x*=j==0?-1:1;
            var light=Fixture(firstCar,position,"Forward headlamp",LightType.Spot,modern?5650:3900);
            light.shadows=LightShadows.Soft;
            light.shadowNearPlane=.16f;light.shadowBias=.035f;light.shadowNormalBias=.12f;
            light.shadowResolution=LightShadowResolution.High;
            headlights[j]=light;
        }
        foreach(var car in cars){
            foreach(float z in new[]{-5.3f,-12.9f}){
                var light=Fixture(car,new Vector3(0,modern?3.04f:3.10f,z),"Saloon ceiling",LightType.Point,modern?5250:4750);
                light.range=5.1f;cabinLights.Add(light);
            }
        }
        deskLight=Fixture(firstCar,new Vector3(-.58f,3.02f,-1.70f),"Driver reading lamp",LightType.Spot,3500);
        deskLight.range=2.7f;deskLight.spotAngle=76;deskLight.innerSpotAngle=34;
        deskLight.transform.localRotation=Quaternion.Euler(64,0,0);
        if(modern)BindRailSim(cars,assets);
        var tunnel=Resources.Load<Cubemap>("Optics/Tunnel");
        var station=Resources.Load<Cubemap>("Optics/Station");
        if(tunnel){
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture=tunnel;RenderSettings.reflectionIntensity=.84f;
        }
        if(station){
            stationProbe=new GameObject("Platform reflections").AddComponent<ReflectionProbe>();
            stationProbe.transform.SetParent(transform,false);
            stationProbe.mode=ReflectionProbeMode.Custom;stationProbe.customBakedTexture=station;
            stationProbe.size=new Vector3(25,16,176);stationProbe.blendDistance=6;
            stationProbe.intensity=.46f;stationProbe.boxProjection=false;
        }
        UpdateLights(5);
    }

    static Light Fixture(Transform parent,Vector3 position,string name,LightType type,float kelvin)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
        var light=obj.AddComponent<Light>();light.type=type;
        light.useColorTemperature=true;light.color=Color.white;light.colorTemperature=kelvin;
        light.renderMode=LightRenderMode.ForcePixel;
        return light;
    }

    void BindRailSim(Transform[] cars,RailAssets assets)
    {
        foreach(var car in cars){
            foreach(var renderer in car.GetComponentsInChildren<MeshRenderer>(true)){
                var slots=renderer.sharedMaterials;bool edited=false;
                for(int j=0;j<slots.Length;j++){
                    var original=slots[j];
                    if(!original || !RailSimStock.TryMaterialIndex(original.name,out int id))continue;
                    if(id==38){
                        slots[j]=assets.materials["glass"];edited=true;
                    }else if(id==0||id==2||id==3||id==5){
                        if(!interiorMaterials.TryGetValue(original,out var lacquer)){
                            lacquer=new Material(assets.materials["lacquer"]);
                            lacquer.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));
                            lacquer.SetColor("_Tint",original.GetColor("_BaseColor"));
                            lacquer.SetFloat("_MaskCut",original.GetFloat("_AlphaClip")>.5f?original.GetFloat("_Cutoff"):0);
                            interiorMaterials.Add(original,lacquer);
                        }
                        slots[j]=lacquer;edited=true;
                    }else if(id==33||id==65||id==66){
                        slots[j]=assets.materials[id==33?"circuit4":id==66?"circuit7":"circuit5"];edited=true;
                    }else if((id>=6&&id<=11)||id==49||id==55||id==58){
                        if(!interiorMaterials.TryGetValue(original,out var copy)){
                            copy=new Material(original);interiorMaterials.Add(original,copy);
                            var shader=copy.shader;
                            for(int p=0;p<shader.GetPropertyCount();p++){
                                var type=shader.GetPropertyType(p);
                                if(type!=ShaderPropertyType.Color && type!=ShaderPropertyType.Vector)continue;
                                string key=shader.GetPropertyName(p);
                                if(key.IndexOf("emiss",System.StringComparison.OrdinalIgnoreCase)<0)continue;
                                int keyId=Shader.PropertyToID(key);
                                emissions.Add(new EmissiveProperty{mat=copy,id=keyId,value=copy.GetVector(keyId)});
                            }
                        }
                        slots[j]=copy;edited=true;
                    }
                }
                if(edited)renderer.sharedMaterials=slots;
            }
        }
    }

    public void SetOptics(Material mat)
    {
        var l=headlights[0];var r=headlights[1];
        Vector3 at=(l.transform.position+r.transform.position)*.5f;
        Vector3 axis=(l.transform.forward+r.transform.forward).normalized;
        mat.SetVector("_LampOrigin",new Vector4(at.x,at.y,at.z,warmup));
        mat.SetVector("_LampVector",new Vector4(axis.x,axis.y,axis.z,Mathf.Tan(l.spotAngle*Mathf.Deg2Rad*.42f)));
        mat.SetVector("_LampRight",l.transform.parent.right);
    }

    public void SetStation(RailAssets route,float marker){
        if(!stationProbe)return;
        var mid=route.SouthPoint(marker-72);
        var span=route.SouthPoint(marker+6)-route.SouthPoint(marker-150);
        stationProbe.transform.position=mid+Vector3.up*2;
        stationProbe.size=new Vector3(Mathf.Abs(span.x)+22,16,Mathf.Abs(span.z)+22);
    }

    public void NextBeam(){Beam=(Beam+1)%3;PlayerPrefs.SetInt(prefix+"beam",Beam);}
    public void ToggleTail(){Tail=!Tail;PlayerPrefs.SetInt(prefix+"tail",Tail?1:0);}
    public void ToggleCabin(){Cabin=!Cabin;PlayerPrefs.SetInt(prefix+"cabin",Cabin?1:0);}
    public void ToggleDesk(){Desk=!Desk;PlayerPrefs.SetInt(prefix+"desk",Desk?1:0);}
    void Update(){UpdateLights(Time.deltaTime);}

    void UpdateLights(float dt)
    {
        if(!deskLight)return;
        float a=1-Mathf.Exp(-dt*16);
        float headTarget=Beam==0?0:Beam==1?.48f:1;
        float tailTarget=Tail?1:0, cabinTarget=Cabin?1:0, deskTarget=Desk?1:0;
        if(applied && warmup==headTarget && tailLevel==tailTarget && inside==cabinTarget && deskLevel==deskTarget)return;
        applied=true;
        float oldInside=inside;
        warmup=Fade(warmup,headTarget,a); tailLevel=Fade(tailLevel,tailTarget,a);
        inside=Fade(inside,cabinTarget,a); deskLevel=Fade(deskLevel,deskTarget,a);
        float focus=Mathf.InverseLerp(.48f,1,warmup);
        for(int j=0;j<2;j++){
            var l=headlights[j];
            l.enabled=warmup>.001f;
            l.range=Mathf.Lerp(68,108,focus);l.spotAngle=Mathf.Lerp(48,33,focus);
            l.innerSpotAngle=l.spotAngle*.60f;l.intensity=warmup*Mathf.Lerp(260,610,focus);
            l.transform.localRotation=Quaternion.Euler(Mathf.Lerp(4.4f,1.9f,focus),j==0?-1.3f:1.3f,0);
        }
        foreach(var l in cabinLights){l.enabled=inside>.002f;l.intensity=3.1f*inside;}
        deskLight.enabled=deskLevel>.002f;deskLight.intensity=2.7f*deskLevel;
        Shader.SetGlobalVector(Levels,new Vector4(warmup*1.6f,tailLevel,inside,deskLevel));
        if(!Mathf.Approximately(oldInside,inside) || dt>1){
            foreach(var prop in emissions)prop.mat.SetVector(prop.id,prop.value*inside);
        }
    }

    static float Fade(float value,float target,float t){
        float result=Mathf.Lerp(value,target,t);
        return Mathf.Abs(result-target)<.001f?target:result;
    }

    void OnApplicationPause(bool paused){if(paused)PlayerPrefs.Save();}

    void OnDestroy(){
        foreach(var mat in interiorMaterials.Values)Destroy(mat);
    }
}
