using UnityEngine;

// Per-car body impulse sensor. Only visual children change shape. Collider and coupler anchors stay stable.
public sealed class RailDamage : MonoBehaviour
{
    public float Severity {get;private set;}
    Transform shell;
    Vector3 original,baseline;
    float yieldImpulse;
    public void Monitor(Transform car,float threshold)
    {
        shell=car;baseline=car.localScale;original=car.localPosition;yieldImpulse=threshold;
    }
    void OnCollisionEnter(Collision collision)
    {
        if(!shell||collision.contactCount<1)return;
        float impulse=collision.impulse.magnitude;
        float added=Mathf.Max(0,impulse-yieldImpulse*.08f)/yieldImpulse;
        if(added<=.001f)return;
        Severity=Mathf.Clamp01(Severity+added);
        float end=Mathf.Sign(transform.InverseTransformPoint(collision.GetContact(0).point).z);
        float loss=.052f*Severity;
        shell.localScale=Vector3.Scale(baseline,new Vector3(1+.009f*Severity,1-loss*.32f,1-loss));
        shell.localPosition=original-new Vector3(0,.015f*Severity,loss*(9*end+original.z));
    }
}
