using System;
using System.Collections.Generic;
using UnityEngine;
namespace KD.Destro2D{
[Serializable]
public class EllipseDestruction : Destruction
{
    public float rx = 0.3f;
    public float ry = 0.3f;
    Sprite sprite;
    float normalX;
    float normalY;
    List<int> destroyed = new();
    public override void Setup(GameObject gobj)
    {
        SpriteRenderer sprend = gobj.GetComponent<SpriteRenderer>();
        sprite = sprend.sprite;
        normalX=gobj.transform.localScale.x;
        normalY=gobj.transform.localScale.y;
        
    }
    public override void SetupWithColor(GameObject gobj, Color color)
    {
        Setup(gobj);
        burnColor = color;
    }
    public override void ApplyDestruction(int cx, int cy, bool[,] mask, float stepX, float stepY,int maskW,int maskH,Color32[] burnage, float burntime)
    {
        destroyed.Clear();
        float rpx = rx * sprite.pixelsPerUnit/normalX;
        float rpy = ry * sprite.pixelsPerUnit/normalY;
        int cmx = Mathf.FloorToInt(cx/stepX);
        int cmy = Mathf.FloorToInt(cy/stepY);
        int rmx = (int)(rpx/stepX);
        int rmy = (int)(rpy/stepY);
        for (int i = cmx - rmx; i <= cmx + rmx; i++){
            if(i >= maskW || i < 0) continue;

            float dx = i - cmx;
            float nx = dx/rmx;
            for (int j = cmy - rmy; j <= cmy + rmy; j++)
            {
                if (j < 0 ||j >= maskH) continue;
               
                float dy = j - cmy;
                float ny = dy/rmy;

                if (nx * nx + ny * ny <= 1f){
                    mask[i, j] = false;
                    destroyed.Add(j * maskW + i);
                }
            }
        }
        BurnEdge(destroyed,maskW,maskH,mask,burnage,burntime);

        
    }
}
}
