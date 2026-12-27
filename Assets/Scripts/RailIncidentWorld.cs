using System.Collections.Generic;
using UnityEngine;

// Rail-constrained driving and off-rail PhysX use separate owners of the car transforms.
public sealed class RailIncidentWorld
{
    struct Binding { public Transform visual,parent;public int sibling;public Vector3 scale; }
    readonly List<Binding> saved=new List<Binding>();
    readonly List<Rigidbody> bodies=new List<Rigidbody>();
    readonly GameObject root;
    Rigidbody focus;
    readonly List<RailDamage> gauges=new List<RailDamage>();
    readonly float yieldForce; readonly bool canBreak;
    public float Damage {get{float result=0;foreach(var g in gauges)if(g)result=Mathf.Max(result,g.Severity);return result;}}
    float age;
    public Vector3 Focus => focus.worldCenterOfMass;
    public float Speed => focus.isKinematic?0:focus.linearVelocity.magnitude;

    public RailIncidentWorld(RailAssets rail,float at,Transform[] player,Transform[] waiting,
        Transform[] opposing,float opposingSpeed,float velocity,float slip,bool hitBuffer,float bumperAt,float strength,bool couplers)
    {
        yieldForce=strength;canBreak=couplers;
        root=new GameObject("Incident physics");
        float reach=Mathf.Clamp(Mathf.Abs(velocity)*10+90,180,760);
        float lo=at-player.Length*18-reach,hi=at+reach;
        for(float s=lo;s<hi;s+=18)
        {
            Vector3 a=rail.SouthPoint(s),b=rail.SouthPoint(s+18);
            Vector3 delta=b-a;if(delta.sqrMagnitude<1)continue;
            Quaternion rot=Quaternion.LookRotation(delta);
            Vector3 north=rail.NorthPoint(RailAssets.FileM(s+9));
            float offset=(Quaternion.Inverse(rot)*(north-(a+b)*.5f)).x;
            float left=Mathf.Min(-4.0f,offset-4),right=Mathf.Max(4.0f,offset+4);
            Slab((a+b)*.5f+rot*new Vector3((left+right)*.5f,-.27f,0),rot,new Vector3(right-left,.54f,delta.magnitude+.15f));
            // Side walls are coarse collision envelopes of the two-track corridor.
            Slab((a+b)*.5f+rot*new Vector3(left-.18f,1.9f,0),rot,new Vector3(.36f,4.1f,delta.magnitude+.15f));
            Slab((a+b)*.5f+rot*new Vector3(right+.18f,1.9f,0),rot,new Vector3(.36f,4.1f,delta.magnitude+.15f));
        }
        if(hitBuffer)Slab(rail.SouthPoint(bumperAt)+Vector3.up*.92f,rail.SouthFacing(bumperAt),new Vector3(2.4f,1.85f,.60f));
        var consist=Bind(player,false,velocity);
        focus=velocity<0?consist[consist.Count-1]:consist[0];
        if(waiting!=null && (waiting[0].position-focus.position).sqrMagnitude<300*300)Bind(waiting,true,0);
        if(opposing.Length>0 && opposing[0].gameObject.activeSelf &&
           (opposing[0].position-focus.position).sqrMagnitude<350*350)
            Bind(opposing,true,opposingSpeed);
        if(slip!=0)
        {
            var local=focus.transform;
            focus.AddForceAtPosition(-local.right*slip*Mathf.Min(3.1f,.065f*Mathf.Abs(velocity)),
                focus.worldCenterOfMass+local.up*.95f+local.forward*4,ForceMode.VelocityChange);
        }
        Physics.SyncTransforms();
    }
    void Slab(Vector3 pos,Quaternion rotation,Vector3 size)
    {
        var go=new GameObject("Track contact surface");go.layer=2;
        go.transform.SetParent(root.transform,false);go.transform.SetPositionAndRotation(pos,rotation);
        go.AddComponent<BoxCollider>().size=size;
    }
    List<Rigidbody> Bind(Transform[] cars,bool centered,float speed)
    {
        var result=new List<Rigidbody>();
        foreach(var visual in cars)
        {
            if(!visual.gameObject.activeSelf)continue;
            saved.Add(new Binding{visual=visual,parent=visual.parent,sibling=visual.GetSiblingIndex(),scale=visual.localScale});
            var obj=new GameObject("Car contact body");
            var t=obj.transform;t.SetParent(root.transform,false);
            t.SetPositionAndRotation(visual.TransformPoint(0,1.68f,centered?0:-9),visual.rotation);
            visual.SetParent(t,true);
            var sensor=obj.AddComponent<RailDamage>();
            sensor.Monitor(visual,yieldForce*.14f);gauges.Add(sensor);
            var shell=obj.AddComponent<BoxCollider>();shell.center=new Vector3(0,.28f,0);shell.size=new Vector3(2.70f,2.83f,17.84f);
            foreach(float z in new[]{-5.9f,5.9f})
            {
                var bogie=obj.AddComponent<BoxCollider>();bogie.center=new Vector3(0,-1.24f,z);bogie.size=new Vector3(2.03f,.84f,2.62f);
            }
            var rb=obj.AddComponent<Rigidbody>();
            rb.mass=(result.Count%2==0?32100:28000);
            rb.centerOfMass=new Vector3(0,-.23f,0);
            rb.linearDamping=.10f;rb.angularDamping=.95f;rb.maxAngularVelocity=3;
            rb.interpolation=RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rb.solverIterations=10;rb.solverVelocityIterations=5;
            rb.linearVelocity=t.forward*speed;
            if(result.Count>0)Couple(rb,result[result.Count-1]);
            result.Add(rb);bodies.Add(rb);
        }
        return result;
    }
    void Couple(Rigidbody car,Rigidbody previous)
    {
        var joint=car.gameObject.AddComponent<ConfigurableJoint>();
        Vector3 between=(car.position+previous.position)*.5f-Vector3.up*.72f;
        joint.connectedBody=previous;joint.autoConfigureConnectedAnchor=false;
        joint.anchor=car.transform.InverseTransformPoint(between);
        joint.connectedAnchor=previous.transform.InverseTransformPoint(between);
        joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Limited;
        joint.linearLimit=new SoftJointLimit{limit=.16f};
        joint.angularXMotion=joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Limited;
        joint.lowAngularXLimit=new SoftJointLimit{limit=-18};joint.highAngularXLimit=new SoftJointLimit{limit=18};
        joint.angularYLimit=new SoftJointLimit{limit=25};joint.angularZLimit=new SoftJointLimit{limit=17};
        if(canBreak){joint.breakForce=yieldForce;joint.breakTorque=yieldForce*.8f;}
        joint.linearLimitSpring=new SoftJointLimitSpring { spring=4800000,damper=285000 };
        joint.enableCollision=false;joint.projectionMode=JointProjectionMode.PositionAndRotation;
        joint.projectionDistance=.22f;joint.projectionAngle=15;
    }
    public void Step(float dt)
    {
        if(age>=15)return;
        age+=dt;
        if(age>=15)
            foreach(var body in bodies) {body.collisionDetectionMode=CollisionDetectionMode.Discrete;body.isKinematic=true;}
    }
    public void Restore()
    {
        root.SetActive(false);
        foreach(var item in saved){item.visual.SetParent(item.parent,true);item.visual.SetSiblingIndex(item.sibling);item.visual.localScale=item.scale;}
        Object.Destroy(root);
    }
}
