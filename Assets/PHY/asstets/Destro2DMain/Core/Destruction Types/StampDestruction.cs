using System;
using System.Collections.Generic;
using UnityEngine;
namespace KD.Destro2D{
[Serializable]
public class StampDestruction : Destruction
{
    public Texture2D stampTexture;
    public float scaleFactor;
    public float rotationAngle;
    private int stampWidth;
    private int stampHeight;
    private Color[] stampPixels;
    float normalX;
    float normalY;
    List<int> destroyed = new();
    public override void Setup(GameObject gobj)
    {   
        stampWidth = stampTexture.width;
        stampHeight = stampTexture.height;
        stampPixels = stampTexture.GetPixels();
        normalX = gobj.transform.localScale.x;
        normalY = gobj.transform.localScale.y;
    }
    public override void SetupWithColor(GameObject gobj, Color color)
    {
        Setup(gobj);
        burnColor = color;
    }
    public override void ApplyDestruction(int cx, int cy, bool [,] mask, float stepX, float stepY,int maskW,int maskH,Color32[] burnage, float burntime)
    {
        destroyed.Clear();
        float rotRad = rotationAngle * Mathf.Deg2Rad;
        int cmx = Mathf.FloorToInt(cx / stepX);
        int cmy = Mathf.FloorToInt(cy / stepY);
        int sw = Mathf.FloorToInt(stampWidth /(scaleFactor*normalX * stepX));
        int sh = Mathf.FloorToInt(stampHeight /(scaleFactor*normalY * stepY));
        float c = Mathf.Cos(rotRad);
        float s = Mathf.Sin(rotRad);
        
        for(int i = 0; i< sw; i++)
        {
            int x = cmx + i - sw/2; //offsetting to centre (-sw/2)
        
            if(x < 0 || x >= maskW) continue;
            for(int j = 0; j < sh; j++)
            {
                int y = cmy + j - sh/2;
                if(y < 0 || y>=maskH) continue;
                float dx = i - 0.5f * sw;//make x and y centred(-ve and +ve around midpoint)
                float dy = j - 0.5f * sh;
                float ux = dx * stepX * scaleFactor * normalX;
                float uy = dy * stepY * scaleFactor * normalY;
                float rx = ux * c - uy * s;
                float ry = ux * s + uy * c;

                int px = Mathf.FloorToInt(rx + stampWidth * 0.5f);
                int py = Mathf.FloorToInt(ry + stampHeight * 0.5f);

                if(px < 0|| py < 0 || px >= stampWidth|| py >= stampHeight) continue;

                int indx = py * stampWidth + px;


                if(stampPixels[indx].a > 0.1f)
                {
                    mask[x,y] = false;
                    destroyed.Add(y * maskW + x);
                }
            }
        }
        BurnEdge(destroyed,maskW,maskH,mask,burnage,burntime);

        
    }
}
}
