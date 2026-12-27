using System;
using System.Collections.Generic;
using UnityEngine;

// Node names are stable in the converted 1891-1 to 1891-4 assembly.
public sealed class RailSimStock
{
    public readonly Transform[] Cars = new Transform[4];
    public Transform Truck(int car,int index)=>trucks[car,index];
    readonly Transform[,] axles = new Transform[4,4];
    readonly Transform[,] doors = new Transform[4,4];
    readonly Transform[,] trucks = new Transform[4,2];
    public static bool TryMaterialIndex(string name,out int index)
    {
        index=-1;
        if(name.Length<8 || !name.StartsWith("K1891_",StringComparison.Ordinal))return false;
        int a=name[6]-'0', b=name[7]-'0';
        if((uint)a>9 || (uint)b>9)return false;
        index=a*10+b;return true;
    }
    public RailSimStock(Transform root)
    {
        var named = new Dictionary<string,Transform>();
        foreach (var child in root.GetComponentsInChildren<Transform>(true)) named[child.name]=child;
        // The duty simulation owns the door, wheel and car transforms while driving.
        foreach (var clip in root.GetComponentsInChildren<Animation>(true)) clip.enabled=false;
        foreach (var controller in root.GetComponentsInChildren<Animator>(true)) controller.enabled=false;
        for (int i=0;i<Cars.Length;i++)
        {
            Cars[i]=named["Car"+(i+1)];
            for (int j=0;j<4;j++)
            {
                axles[i,j]=named[$"Axle{i+1}_{j+1}"];
                doors[i,j]=named[$"Door{j+1}_{i+1}"];
            }
            for (int j=0;j<2;j++) trucks[i,j]=named[$"Bogie{i+1}_{j+1}"];
        }
    }
    public void Pose(RailAssets route,float distance,bool left,float opened,float[] roll,float[] pitch,float[] slack)
    {
        for (int i=0;i<Cars.Length;i++)
        {
            bool reversed=i==3;
            float front=distance-18*i-slack[i]-3, rear=front-12;
            var direction=(route.SouthPoint(front)-route.SouthPoint(rear)).normalized;
            Cars[i].SetPositionAndRotation(route.SouthPoint(front)+direction*3,Quaternion.LookRotation(direction)*Quaternion.Euler(pitch[i],0,roll[i]));
            for (int j=0;j<2;j++)
            {
                float s=((j==0)!=reversed)?front:rear;
                var facing=route.SouthFacing(s);
                trucks[i,j].SetPositionAndRotation(route.SouthPoint(s)+Vector3.up*.28f,reversed?facing*Quaternion.Euler(0,180,0):facing);
            }
            for (int j=0;j<4;j++)
            {
                bool isLeft=(j<2)!=reversed;
                var pos=doors[i,j].localPosition;
                pos.z=(isLeft==left ? opened:0)*((j%2==0)?.75f:-.75f);
                doors[i,j].localPosition=pos;
                axles[i,j].localRotation=Quaternion.Euler(Mathf.Repeat(distance/.4f,2*Mathf.PI)*Mathf.Rad2Deg*(reversed?-1:1),0,0);
            }
        }
    }
}
