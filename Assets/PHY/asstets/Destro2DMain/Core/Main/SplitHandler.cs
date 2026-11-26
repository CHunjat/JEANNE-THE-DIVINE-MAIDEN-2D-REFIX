using System;
using System.Collections.Generic;
using UnityEngine;
namespace KD.Destro2D{
[RequireComponent(typeof(PixelHandler))]
    public class SplitHandler : MonoBehaviour
    {

        public int maskWidth = 64;
        public int maskHeight = 64;
        public int minCount = 8;
        public float splitMass = 1;
        public GameObject anchor;
        public Vector2 chunkCentre{get; private set;}
        public bool HasInit()=>init;
        public int MaxChunkCount = 4; 
        bool[,] splitMask;
        PixelHandler pHandler;
        SpriteRenderer sprend;
        Color[] rectPixels;
        float stepX;
        float stepY;
        List<List<(int,int)>> regions = new();
        bool init = false;
        bool generatingChunks = false;
        public Action OnAnchorBroken;
        bool flag = true;
        Texture2D runtimeTex;
        public Queue<GameObject> splitChunks{get; private set;} = new();
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            
        }

        // Update is called once per frame
        void Update()
        {
            
        }
        public void InitialiseSplit()//initialise only after pixel handler initialises
        {
            if(HasInit()) return;
            pHandler = GetComponent<PixelHandler>();
            sprend = GetComponent<SpriteRenderer>();
            if (!pHandler.HasInit())
            {
                Debug.LogWarning("Has not initialised visuals before splitter! Quitting.");
                return;
            }
            rectPixels = pHandler.rectPixels;
            runtimeTex = pHandler.runtimeTex;
            int texWidth = sprend.sprite.texture.width;
            int texHeight = sprend.sprite.texture.height;
            stepX = (float)texWidth/maskWidth;
            stepY = (float)texHeight/maskHeight;
            BuildSplitMask(texWidth,texHeight);
            pHandler.SyncToVisual(splitMask,maskWidth,maskHeight);
            GetRegions();
            pHandler.DoStuffOnVisualUpdate+=CheckDisconnected;
            init = true;
        }

        void CheckDisconnected()
        {
            if(generatingChunks) return;
            pHandler.SyncToVisual(splitMask,maskWidth,maskHeight);
            GetRegions();
            
        }
        void GetRegions()
        {
            regions.Clear();
            bool[,] visited = new bool[maskWidth,maskHeight];
            var (ax, ay) = PlaceAnchor();
            FloodFill(ax,ay,visited);//get anchored base to get relative split chunks(object doesn't have to be anchored, though)

            for(int i = 0; i < maskWidth; i++)
            {
                for(int j = 0; j < maskHeight; j++)
                {
                    if(!splitMask[i,j] || visited[i,j])
                        continue;
                    List<(int,int)> splitRegion = new();
                    FloodFill(i, j, visited, splitRegion);
                    if(splitRegion.Count >= minCount)
                        regions.Add(splitRegion);
                }
            }
            GenerateChunks();

        }
        void BuildSplitMask(int texwidth, int texheight)
        {
            splitMask = new bool[maskWidth, maskHeight];

            for(int i = 0; i < maskWidth; i++)
            {
                for(int j = 0; j < maskHeight; j++)
                {
                    int px = (int)(i * stepX);
                    int py = (int)(j * stepY);
                    if(px < 0||py<0||px>=texwidth||py>=texheight) continue;
                    splitMask[i,j] = rectPixels[py * texwidth + px].a > 0.1f;
                }
            }

        }
        void FloodFill(int startX, int startY, bool[,] visited, List<(int,int)> region = null)
        {
            Stack<(int x, int y)> stack = new();
            stack.Push((startX, startY));

            while (stack.Count > 0)
            {
                var (x,y) = stack.Pop();
                if(x < 0 || y < 0|| x >= maskWidth || y >= maskHeight)
                    continue;

                if(!splitMask[x,y]) continue;
                if(visited[x,y]) continue;

                visited[x,y] = true;
                region?.Add((x,y));

                stack.Push((x+1,y));
                stack.Push((x-1,y));
                stack.Push((x,y+1));
                stack.Push((x,y-1));
            }
        }

        (int,int) PlaceAnchor()
        {
                
            if (anchor)
            {
                Vector2 locPos = transform.InverseTransformPoint(anchor.transform.position);
                var (ax, ay) = Destruction.LocToPixel(locPos,sprend);

                ax = Mathf.FloorToInt(ax/stepX);
                ay = Mathf.FloorToInt(ay/stepY);

                if(ax >= 0 && ay >= 0 && ax < maskWidth && ay < maskHeight)
                {
                    if(splitMask[ax,ay])
                        return (ax,ay);
                }
                    
            }
            //if no anchor, call event ONCE, then default to first visible pixel
            if (flag)
            {
                OnAnchorBroken?.Invoke();
                flag = false;
            }
            
            for (int i = 0; i < maskWidth; i++)
            {
                for (int j = 0; j < maskHeight; j++)
                {
                    if (splitMask[i, j])
                    {
                        return (i,j);
                    }
                }
            }
            //if no visible pixel, Destroy and remove from list
            if (Destruction.chunks.Contains(this.gameObject))
            {
                Destruction.chunks.Remove(this.gameObject);
            }
            Destroy(this.gameObject);
            return (-1,-1);
        }

        void GenerateChunks()
        {
            generatingChunks = true;
            foreach(var region in regions)
            {
                int minLX = int.MaxValue, minLY = int.MaxValue;
                int maxLX = int.MinValue, maxLY = int.MinValue;
                bool[,] regMask = new bool[maskWidth,maskHeight];
                foreach(var r in region)
                {
                    int x = r.Item1;
                    int y = r.Item2;
                    regMask[x,y] = true;
                    splitMask[x,y] = false;
                    minLX = Mathf.Min(minLX, x);
                    minLY = Mathf.Min(minLY, y);
                    maxLX = Mathf.Max(maxLX, x);
                    maxLY = Mathf.Max(maxLY, y);
                }
                //Updating Parent visual
                pHandler.Split(splitMask,maskWidth,maskHeight);

                //Chunk stuff, here u can make it inherit stuff as u want (by default it doesnt inherit mask details)
                GameObject chunk = new GameObject("Split Chunk");

                //if queue count is greater than max, cycle
                if(splitChunks.Count >= MaxChunkCount)
                {
                    if(splitChunks.TryDequeue(out GameObject g)){
                        Destruction.chunks.Remove(g);
                        Destroy(g);
                    }
                    
                }
                splitChunks.Enqueue(chunk);
                Destruction.chunks.Add(chunk);
                SpriteRenderer sr = chunk.AddComponent<SpriteRenderer>();
                sr.sprite = sprend.sprite;
                sr.color = sprend.color;
                chunk.transform.position = transform.position;
                chunk.transform.localScale = transform.localScale;
                chunk.transform.rotation = transform.rotation;
                Rigidbody2D rb = chunk.AddComponent<Rigidbody2D>(); 
                rb.mass = splitMass;
                chunk.AddComponent<PolygonCollider2D>(); 
                PixelHandler p = chunk.AddComponent<PixelHandler>();
                p.maskerMaterial = pHandler.maskerMaterial;
                p.Initialise(rectPixels,runtimeTex,true);
                p.Split(regMask,maskWidth,maskHeight,true);
                pHandler.InheritBurn(p);
                var c = chunk.AddComponent<CollisionHandler>();
                c.InitialiseCollision();
                Vector2 minPos = c.GetPosOnDifferent(minLX,minLY,maskWidth,maskHeight);
                Vector2 maxPos = c.GetPosOnDifferent(maxLX,maxLY,maskWidth,maskHeight);
                
                var s = chunk.AddComponent<SplitHandler>();
                s.splitMass = splitMass;
                s.InitialiseSplit();
                s.chunkCentre = (minPos + maxPos)/2f;
                Destro2DMain d = chunk.AddComponent<Destro2DMain>();

                //This part decides what destruction the chunk is susceptible to
                d.InheritDestruction(this.gameObject);
                
            }
            generatingChunks = false;
        }
    }
}
