using UnityEngine;

// 1.8.0. Statistics from both forward views. Rows follow file order, A01 to A20.
public sealed partial class RailDrive
{
    static readonly float[] platformLuma = { 0.9475f, 1.0927f, 1.0211f, 0.9789f, 1.0564f, 0.9863f, 0.9653f, 0.9846f, 0.9680f, 0.9423f, 1.0468f, 1.0445f, 0.9306f, 1.0693f, 1.0269f, 1.0303f, 1.0137f, 0.9114f, 0.9353f, 1.0643f };
    static readonly Color[] platformChroma = {
        new Color(0.9878f,1.0000f,0.9756f),
        new Color(1.0000f,0.9899f,0.9836f),
        new Color(1.0000f,0.9911f,0.9968f),
        new Color(0.9777f,0.9868f,1.0000f),
        new Color(1.0000f,0.9975f,0.9780f),
        new Color(0.9725f,0.9811f,1.0000f),
        new Color(1.0000f,0.9948f,0.9604f),
        new Color(0.9909f,1.0000f,0.9877f),
        new Color(0.9784f,1.0000f,1.0000f),
        new Color(0.9912f,1.0000f,0.9852f),
        new Color(0.9980f,0.9992f,1.0000f),
        new Color(1.0000f,0.9994f,0.9675f),
        new Color(0.9867f,0.9938f,1.0000f),
        new Color(0.9912f,1.0000f,0.9607f),
        new Color(0.9953f,1.0000f,0.9915f),
        new Color(0.9796f,1.0000f,0.9904f),
        new Color(0.9972f,1.0000f,0.9839f),
        new Color(1.0000f,0.9203f,0.9112f),
        new Color(0.9915f,0.9961f,1.0000f),
        new Color(1.0000f,0.9994f,0.9818f),
    };
    float PlatformGain(int index) => platformLuma[Mathf.Clamp(index,0,platformLuma.Length-1)];
    Color PlatformTint(int index) => Color.Lerp(Color.white,platformChroma[Mathf.Clamp(index,0,platformChroma.Length-1)],.12f);
}
