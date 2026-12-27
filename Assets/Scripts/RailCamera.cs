using UnityEngine;

// All offsets are applied in train or track space, including after a floating-origin shift.
public sealed partial class RailDrive
{
    static readonly string[] viewNames = { "운전석", "객실", "차외 궤도", "승강장", "자유 카메라", "후방 확인" };
    static readonly float[] baseFov = { 54, 57, 51, 52, 58, 61 };
    Vector2 angles, smoothAngles, interiorShift;
    float lens, orbitDistance = 11, orbitPivot = -5, freeAlong, lateral = 3.4f, height = 2.6f, platformSide = 1;
    bool cameraTouch, pairTouch;
    int singleId = -1, pairA = -1, pairB = -1;

    void ChangeView() => SelectView((view + 1) % viewNames.Length);
    void SelectView(int mode)
    {
        view = mode;
        ResetView();
    }
    void ResetView()
    {
        if(view==1){cabinAlong=3.72f;walkAcross=0;}
        if(view==3)platformAcross=2.78f;
        walkInput=Vector2.zero;
        int closest = Nearest(); platformStation = closest;
        platformSide = Left(closest) ? -1 : 1;
        stationEye = Marker(closest) - 27;
        freeAlong = m - 9;
        lateral = platformSide * 3.4f;
        height = 2.6f;
        interiorShift = Vector2.zero;
        orbitDistance = 9;
        orbitPivot = -2.5f;
        angles = view == 2 ? new Vector2(180-platformSide * 19f, -4.5f) :
            view == 4 ? new Vector2(-platformSide * 28f, 0) : Vector2.zero;
        smoothAngles = angles;
        lens = 0;
        cameraTouch = pairTouch = false;
    }

    void ReadCameraInput()
    {
        if (settings || completed) { cameraTouch = pairTouch = false; singleId = -1; return; }
        if (Input.touchCount >= 2)
        {
            var a = Input.GetTouch(0);
            var b = Input.GetTouch(1);
            if (a.fingerId != pairA || b.fingerId != pairB || a.phase == TouchPhase.Began || b.phase == TouchPhase.Began)
            {
                pairTouch = !HudCaptures(a.position) && !HudCaptures(b.position) &&
                    (singleId < 0 || cameraTouch);
                pairA = a.fingerId; pairB = b.fingerId;
            }
            singleId = -1; cameraTouch = false;
            if (pairTouch)
            {
                float before = ((a.position - a.deltaPosition) - (b.position - b.deltaPosition)).magnitude;
                float after = (a.position - b.position).magnitude;
                if (before > 8 && after > 8) Zoom(Mathf.Log(after / before));
                Pan((a.deltaPosition + b.deltaPosition) * (.5f / Screen.height));
            }
            return;
        }
        pairA = pairB = -1;
        if (Input.touchCount == 1)
        {
            var t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began)
            {
                singleId = t.fingerId;
                cameraTouch = !HudCaptures(t.position);
            }
            if (cameraTouch && t.fingerId == singleId && t.phase == TouchPhase.Moved) Rotate(t.deltaPosition / Screen.height);
            return;
        }
        singleId = -1;
        if (!Input.mousePresent || Input.touchSupported && Application.isMobilePlatform) return;
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) cameraTouch = !HudCaptures(Input.mousePosition);
        if (cameraTouch && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
        {
            var delta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * .015f;
            if (Input.GetMouseButton(1)) Pan(delta);
            else Rotate(delta);
        }
        if (!HudCaptures(Input.mousePosition)) Zoom(Input.mouseScrollDelta.y * .12f);
    }
    void Rotate(Vector2 delta)
    {
        angles.x += delta.x * 118;
        if (view == 0 || view == 5) angles.x = Mathf.Clamp(angles.x, -92, 92);
        angles.y = Mathf.Clamp(angles.y + delta.y * 88, view == 2 ? -72 : -66, view == 2 ? 6 : 66);
    }
    void Zoom(float amount)
    {
        if (view == 2) orbitDistance = Mathf.Clamp(orbitDistance * Mathf.Exp(-amount), 3.4f, 32);
        else lens = Mathf.Clamp(lens - amount * 32, -23, 22);
    }
    void Pan(Vector2 delta)
    {
        if (view == 4)
        {
            float yaw = angles.x * Mathf.Deg2Rad;
            float across = -delta.x * 18, forward = delta.y * 38;
            lateral = Mathf.Clamp(lateral + across * Mathf.Cos(yaw) + forward * Mathf.Sin(yaw), -18, 18);
            freeAlong += forward * Mathf.Cos(yaw) - across * Mathf.Sin(yaw);
        }
        else if (view == 2)
        {
            orbitPivot = Mathf.Clamp(orbitPivot + delta.x * 28, 3 - 18 * cars.Length, 2);
            height = Mathf.Clamp(height - delta.y * 8, 1.5f, 8.16f);
        }
        else if (view == 3) stationEye = Mathf.Clamp(stationEye - delta.x * 65, Marker(platformStation) - 140, Marker(platformStation) - 2);
        else interiorShift = Vector2.Min(Vector2.Max(interiorShift + new Vector2(-delta.x, delta.y) * .7f, new Vector2(-.30f, -.30f)), new Vector2(.30f, .30f));
    }
    int platformStation;
    void PlaceCamera()
    {
        var head = cars[0];
        float blend = 1 - Mathf.Exp(-19 * Mathf.Min(Time.unscaledDeltaTime, .08f));
        smoothAngles.x += Mathf.DeltaAngle(smoothAngles.x, angles.x) * blend;
        smoothAngles.y = Mathf.Lerp(smoothAngles.y, angles.y, blend);
        Quaternion tilt = Quaternion.Euler(-smoothAngles.y, smoothAngles.x, 0);
        Vector3 pos; Quaternion facing;
        if (view < 2)
        {
            var seat = view == 0 ? new Vector3(-.55f, 2.66f, -1.96f) : new Vector3(-.15f, 2.47f, -2.98f);
            var forward = view == 0 ? new Vector3(.02f, -.33f, 3.74f) : new Vector3(.17f, -.28f, -10.36f);
            if(view==1){
                int car=Mathf.Clamp(Mathf.FloorToInt(cabinAlong/18),0,cars.Length-1);
                head=cars[car];
                seat=new Vector3(walkAcross,(stock==null?2.715f:2.61f)+Mathf.Sin(footPhase)*.026f,-cabinAlong+18*car);
            }
            float inertia=Mathf.Clamp((traction-regen-air)*.022f,-.025f,.025f)*Mathf.Clamp01(v);
            pos = head.TransformPoint(seat + new Vector3(view==0?interiorShift.x:0, interiorShift.y, -inertia));
            facing = head.rotation * Quaternion.LookRotation(forward) * tilt * Quaternion.Euler(0,0,-sway*.18f);
        }
        else if (view == 2)
        {
            float along = m + orbitPivot;
            var pivot = rail.SouthPoint(along) + Vector3.up * height;
            facing = rail.SouthFacing(along) * tilt;
            pos = pivot - facing * Vector3.forward * orbitDistance;
            if(DistanceFromPlatform(along)>3){
                var axes=rail.SouthFacing(along);
                Vector3 local=Quaternion.Inverse(axes)*(pos-pivot);
                local.x=Mathf.Clamp(local.x,-2.22f,2.25f);local.y=Mathf.Min(local.y,4.25f-height);
                pos=pivot+axes*local;
            }
            pos.y = Mathf.Max(pos.y, rail.SouthPoint(along).y + .85f);
            facing = Quaternion.LookRotation(pivot - pos);
        }
        else if (view == 3)
        {
            pos = rail.SouthPoint(stationEye) + rail.SouthFacing(stationEye) * new Vector3(platformSide * platformAcross, 2.69f+Mathf.Sin(footPhase)*.026f, 0);

            facing=rail.SouthFacing(stationEye)*Quaternion.Euler(0,-90*platformSide,0)*tilt;
        }
        else if(view==5)
        {
            float tail=m-18*cars.Length;
            var rear=rail.SouthFacing(tail)*Quaternion.Euler(0,180,0);
            pos=rail.SouthPoint(tail)+rear*new Vector3(interiorShift.x,2.72f+interiorShift.y,.52f);
            facing=rear*Quaternion.Euler(5,0,0)*tilt;
        }
        else
        {
            freeAlong = Mathf.Clamp(freeAlong, m - 164, m + 142);
            pos = rail.SouthPoint(freeAlong) + rail.SouthFacing(freeAlong) * new Vector3(lateral, height, 0);
            facing = rail.SouthFacing(freeAlong) * tilt;
        }
        eye.fieldOfView = baseFov[view] + lens;
        eye.transform.SetPositionAndRotation(pos, facing);
    }
}
