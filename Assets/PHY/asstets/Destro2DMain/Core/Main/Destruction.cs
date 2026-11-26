using System;
using System.Collections.Generic;
using UnityEngine;
namespace KD.Destro2D{
[Serializable]
public abstract class Destruction
{
    protected Color burnColor = Color.white;
    public static List<GameObject> chunks = new();
    public abstract void Setup(GameObject gobj);
    public abstract void SetupWithColor(GameObject gobj, Color color);
    public abstract void ApplyDestruction(int cx, int cy, bool[,] mask, float stepX, float stepY,int maskW, int mmaskH,Color32[] burnage, float burntime);
    public static (int cx, int cy) LocToPixel(Vector2 loc, SpriteRenderer sprend)
    {
        Sprite s = sprend.sprite;
        Bounds b = s.bounds;
        float spw = s.rect.width;
        float sph = s.rect.height;

        float uvx = (loc.x - b.min.x)/b.size.x;
        float uvy = (loc.y - b.min.y)/b.size.y;

        int cx = Mathf.FloorToInt(uvx * spw);
        int cy = Mathf.FloorToInt(uvy * sph);

        return (cx,cy);

    }
    protected void BurnEdge(List<int> destroyed, int width, int height, bool[,] mask, Color32[] burnage, float burntime)
    {
        foreach (int i in destroyed)
        {
            int x = i % width;
            int y = i / width;

            TryBurn(x + 1, y);
            TryBurn(x - 1, y);
            TryBurn(x, y + 1);
            TryBurn(x, y - 1);
        }

        void TryBurn(int nx, int ny)
        {
            if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                return;

            if (mask[nx, ny])
            {
                int nidx = ny * width + nx;
                burnage[nidx] = burnColor;
            }
        }
    }

}
}
