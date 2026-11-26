using System;
using System.Collections.Generic;
using UnityEngine;
namespace KD.Destro2D{
[Serializable]
public class RectDestruction : Destruction
{
    public float l = 0.3f;
    public float b = 0.3f;
    Sprite sprite;
    List<int> destroyed = new();
    float normalX;
    float normalY;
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
        float lp = l * sprite.pixelsPerUnit/normalX;
        float bp = b * sprite.pixelsPerUnit/normalY;
        int cmx = Mathf.FloorToInt(cx/stepX);
        int cmy = Mathf.FloorToInt(cy/stepY);
        int lm = (int)(lp/stepX);
        int bm = (int)(bp/stepY);

        for (int i = cmx - lm; i <= cmx + lm; i++){
            if(i >= maskW || i < 0) continue;
            for (int j = cmy - bm; j <= cmy + bm; j++)
            {
                if (j < 0 ||j >= maskH) continue;
                mask[i, j] = false;
                destroyed.Add(j * maskW + i);
            }
        }
        BurnEdge(destroyed,maskW,maskH,mask,burnage,burntime);
    }
}
}
