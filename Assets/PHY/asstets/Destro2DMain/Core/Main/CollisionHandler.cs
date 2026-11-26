using System;
using System.Collections.Generic;
using UnityEngine;


namespace KD.Destro2D{
[RequireComponent(typeof(PolygonCollider2D))]
[RequireComponent(typeof(PixelHandler))]
public class CollisionHandler : MonoBehaviour
{

    public int maskWidth = 64;
    public int maskHeight = 64;
    public bool HasInit()=>init;

    Color[] rectPixels;
    float stepX;
    float stepY;
    bool[,] collisionMask;
    PolygonCollider2D polyCollider;
    PixelHandler pHandler;
    SpriteRenderer sprend;
    public Vector2[,] posGrid{get;private set;}
    List<(Vector2,Vector2)> segments = new();
    float cellWidth,cellHeight;
    bool init = false;
    public bool collisionDebug = false;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void InitialiseCollision()//initialise only after pixel handler initialises
    {
        if(HasInit()) return;
        pHandler = GetComponent<PixelHandler>();
        sprend = GetComponent<SpriteRenderer>();
        polyCollider = GetComponent<PolygonCollider2D>();

        if (!pHandler.HasInit())
        {
            Debug.LogWarning("Has not initialised visuals before collisions! Quitting.");
            return;
        }
        rectPixels = pHandler.rectPixels;
        int texWidth = sprend.sprite.texture.width;
        int texHeight = sprend.sprite.texture.height;
        stepX = (float)texWidth/maskWidth;
        stepY = (float)texHeight/maskHeight;
        BuildCollisionMask(texWidth,texHeight);
        Make2DLocalGrid();
        segments.Clear();
        pHandler.SyncToVisual(collisionMask,maskWidth,maskHeight);
        MarchingSquares();
        pHandler.DoStuffOnVisualUpdate+=CollisionUpdater;
        init = true;
    }

    void BuildCollisionMask(int texwidth, int texheight)
    {
        collisionMask = new bool[maskWidth, maskHeight];
        posGrid = new Vector2[maskWidth,maskHeight];

        for(int i = 0; i < maskWidth; i++)
        {
            for(int j = 0; j < maskHeight; j++)
            {
                int px = (int)(i * stepX);
                int py = (int)(j * stepY);
                if(px < 0||py<0||px>=texwidth||py>=texheight) continue;
                collisionMask[i,j] = rectPixels[py * texwidth + px].a > 0.1f;
            }
        }

    }
    void Make2DLocalGrid()
    {
        Bounds b = sprend.sprite.bounds;

        Vector2 origin = b.min;
        cellWidth = b.size.x/maskWidth;
        cellHeight = b.size.y/maskHeight;

        for(int i = 0; i < maskWidth; i++)
        {
            for(int j = 0; j < maskHeight; j++)
            {
                Vector2 pos = origin + new Vector2(i * cellWidth, j * cellHeight);
                posGrid[i,j] = pos;
            }
        }
    }
    void CollisionUpdater()
    {   
        segments.Clear();
        pHandler.SyncToVisual(collisionMask,maskWidth,maskHeight);
        MarchingSquares(); 
    }
    
    void MarchingSquares() //determines collider edges and calls function to build collider
    {
        for(int i = -1; i <= maskWidth; i++)
        {
            for(int j = -1; j <= maskHeight; j++)
            {
                //anti clockwise
                bool c1 = GetMask(i,j);
                bool c2 = GetMask(i+1,j);
                bool c3 = GetMask(i+1,j+1);
                bool c4 = GetMask(i,j+1);

                int val = (c1 ? 1:0)+(c2 ? 2:0)+(c3 ? 4:0)+(c4 ? 8:0);

                if(val == 0 || val == 15) continue;

                Vector2 p00 = GetPos(i, j);
                Vector2 p10 = GetPos(i+1, j);
                Vector2 p11 = GetPos(i+1, j+1);
                Vector2 p01 = GetPos(i, j+1);

                Vector2 M(Vector2 a, Vector2 b) => (a + b) * 0.5f;
                switch (val)
                {
                    case 1:
                        segments.Add((M(p00, p01), M(p00, p10)));
                        break;

                    case 2:
                        segments.Add((M(p00, p10), M(p10, p11)));
                        break;

                    case 3:
                        segments.Add((M(p00, p01), M(p10, p11)));
                        break;

                    case 4:
                        segments.Add((M(p10, p11), M(p01, p11)));
                        break;

                    case 5:
                        segments.Add((M(p00, p10), M(p01, p11)));
                        break;

                    case 6:
                        segments.Add((M(p00, p10), M(p01, p11)));
                        break;

                    case 7:
                        segments.Add((M(p00, p01), M(p01, p11)));
                        break;

                    case 8:
                        segments.Add((M(p01, p11), M(p00, p01)));
                        break;

                    case 9:
                        segments.Add((M(p01, p11), M(p00, p10)));
                        break;

                    case 10:
                        segments.Add((M(p10, p11), M(p00, p01)));
                        break;

                    case 11:
                        segments.Add((M(p01, p11), M(p11, p10)));
                        break;

                    case 12:
                        segments.Add((M(p00, p01), M(p10, p11)));
                        break;

                    case 13:
                        segments.Add((M(p10, p11), M(p00, p10)));
                        break;

                    case 14:
                        segments.Add((M(p00, p10), M(p01, p00)));
                        break;
                    }
                }
            
            }
            BuildCollider();
        }

    bool GetMask(int x, int y)
    {
        if(x < 0 || y < 0 || x >= maskWidth || y >= maskHeight)
            return false;
        return collisionMask[x,y];
    }
    Vector2 GetPos(int x, int y)
    {
        int cx = Mathf.Clamp(x,0,maskWidth-1);
        int cy = Mathf.Clamp(y,0,maskHeight-1);

        Vector2 pos = posGrid[cx,cy];

        if(x < 0)
        {
            pos.x -= cellWidth;
        }else if(x >= maskWidth)
        {
            pos.x += cellWidth;
        }
        if(y < 0)
        {
            pos.y -= cellHeight;
        }else if(y >= maskHeight)
        {
            pos.y += cellHeight;
        }
        return pos;
    }
    void BuildCollider()
    {
        float snap = 0.001f;
        Vector2 Snap(Vector2 v)
        {
            return new Vector2(
                Mathf.Round(v.x / snap) * snap,
                Mathf.Round(v.y / snap) * snap
            );
        }
        Dictionary<Vector2, List<Vector2>> graph = new();
       
        foreach (var seg in segments)
        {
            Vector2 a = Snap(seg.Item1);
            Vector2 b = Snap(seg.Item2);

            if (!graph.ContainsKey(a)) graph[a] = new();
            if (!graph.ContainsKey(b)) graph[b] = new();

            graph[a].Add(b);
            graph[b].Add(a);
        }

        if (graph.Count == 0)
        {
            polyCollider.pathCount = 0;
            return;
        }
        HashSet<Vector2> vis = new();
        List<List<Vector2>> loops = new();
        foreach(var start in graph.Keys)
        {
            if(vis.Contains(start)) continue;
            var l = Looper(start,graph,vis);
            if(l.Count >= 3)
            loops.Add(l);
        }
        polyCollider.pathCount = loops.Count;

        for (int i = 0; i < loops.Count; i++)
        {
            Vector2[] local = new Vector2[loops[i].Count];
            for (int j = 0; j < loops[i].Count; j++)
            {
                local[j] = loops[i][j];
            }
            polyCollider.SetPath(i, local);
        }
    }
    List<Vector2> Looper(Vector2 start, Dictionary<Vector2, List<Vector2>> graph, HashSet<Vector2> visited)
    {
        List<Vector2> loop = new();
        Vector2 current = start;
        Vector2 prev = new(float.NaN, float.NaN);
        loop.Add(current);
        int count = 0;
        while (true)
        {
            visited.Add(current);
            bool moved = false;
            foreach(var n in graph[current])
            {
                
                if (prev != n && !visited.Contains(n))
                {
                    prev = current;
                    current = n;
                    loop.Add(current);
                    moved = true;
                    break;
                }
            }
            
            if(!moved)
            {
                break;
            }
            
            count ++;
            if(count > 1000) break;

        }

        return loop;
    }
    
    public Vector2 GetPosOnDifferent(int x, int y, int mWidth, int mHeight)
    {
        float stepX = maskWidth/mWidth;
        float stepY = maskHeight/mHeight;

        int mx = Mathf.FloorToInt(x * stepX);
        int my = Mathf.FloorToInt(y * stepY);
        if(mx < 0||my<0||mx>=maskWidth||my>=maskHeight){
            throw new IndexOutOfRangeException("Position out of bounds");
        }
        return posGrid[mx,my];
        
    }

    //only for visualising collision mask and edges
    void OnDrawGizmosSelected()
    {
       
        if(!sprend || !collisionDebug || !HasInit()) return;
        Bounds b = sprend.sprite.bounds;
        Vector2 origin = b.min;

        for (int x = 0; x < maskWidth; x++)
        {
            for (int y = 0; y < maskHeight; y++)
            {
                if (!collisionMask[x, y]) continue;

                Vector2 center = origin + new Vector2(
                    x * cellWidth + cellWidth * 0.5f,
                    y * cellHeight + cellHeight * 0.5f
                );
                Vector3 centerWorld = transform.TransformPoint(center);
                Gizmos.color = Color.green;
                Gizmos.DrawCube(centerWorld, new Vector3(cellWidth * 0.9f * transform.localScale.x, cellHeight * 0.9f * transform.localScale.y, 0.01f));
            }
        }
        if (segments == null)
            return;

        Gizmos.color = Color.blue;

        foreach (var seg in segments)
        {
            Vector3 A = transform.TransformPoint(seg.Item1);
            Vector3 B = transform.TransformPoint(seg.Item2);

            Gizmos.DrawLine(A, B);
            Gizmos.DrawSphere(A, 0.01f);
            Gizmos.DrawSphere(B, 0.01f);
        }
    }
}
}
