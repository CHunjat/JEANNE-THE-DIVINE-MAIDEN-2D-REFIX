using System;
using UnityEngine;
namespace KD.Destro2D{
[Serializable]
public class CircleDestruction : Destruction
{
    public float radius = 0.3f;
    EllipseDestruction e;
    public override void Setup(GameObject gobj)
    {
        e.Setup(gobj);
    }
    public override void SetupWithColor(GameObject gobj, Color color)
    {
        Setup(gobj);
        burnColor = color;
    }
    public override void ApplyDestruction(int cx, int cy, bool[,] mask, float stepX, float stepY,int maskW,int maskH,Color32[]burnage, float burntime)
    {
        e.rx = radius;
        e.ry = radius;
        e.ApplyDestruction(cx,cy,mask,stepX,stepY,maskW,maskH,burnage,burntime);
    }
    public CircleDestruction()
    {
        e = new EllipseDestruction();
    }

}
}
