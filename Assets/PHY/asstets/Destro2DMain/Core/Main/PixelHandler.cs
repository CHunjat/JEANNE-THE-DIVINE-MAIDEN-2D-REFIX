using System;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace KD.Destro2D{
public class PixelHandler : MonoBehaviour
{
    public Material maskerMaterial;
    public int maskWidth = 128, maskHeight = 128;
    public bool HasInit() => init;
    public bool IsDirty() => isDirty;
    public int burnDecay = 1;
    public float burnTime = 5f;
    
    SpriteRenderer sprend;
    public Texture2D runtimeTex{get; private set;}
    bool[,] visualMask; 
    int width, height;
    float stepX, stepY;
    public Color[] rectPixels{get; private set;}
    Texture2D maskTex;
    bool isDirty = false;
    bool init = false;
    public Action DoStuffOnVisualUpdate;
    Color32[] burnAge;
    Color32[] maskPixels;

    void Update()
    {
        
    }


    public void Initialise(Color[] cachedRectPixels = null, Texture2D cachedRunTimeTex = null,bool isChunk = false)
    {
        if(HasInit()) return;
        sprend = GetComponent<SpriteRenderer>();
        Texture2D src = sprend.sprite.texture;
        Rect srcRect = sprend.sprite.rect;
        width = (int)srcRect.width;
        height = (int)srcRect.height;
        if(cachedRectPixels == null)
            rectPixels = src.GetPixels((int)srcRect.x, (int)srcRect.y,width,height);
        else
            rectPixels = cachedRectPixels;
        
        if(cachedRunTimeTex == null){
            runtimeTex = new Texture2D(width,height,TextureFormat.RGBA32,false);
            runtimeTex.SetPixels(rectPixels);
            runtimeTex.Apply();
        }
        else
        {
            runtimeTex = cachedRunTimeTex; 
        }
        if(!isChunk)
            sprend.sprite = Sprite.Create(runtimeTex, new Rect(0,0,width,height),new Vector2(0.5f,0.5f),sprend.sprite.pixelsPerUnit);
        stepX = (float)width/maskWidth;
        stepY = (float)height/maskHeight;
        
        maskTex = new Texture2D(maskWidth, maskHeight, TextureFormat.RGBA32,false);
        maskTex.filterMode = FilterMode.Point;
        sprend.sharedMaterial = maskerMaterial;

        var block = new MaterialPropertyBlock();
        sprend.GetPropertyBlock(block);
        block.SetTexture("_MainTex", runtimeTex);
        block.SetTexture("_MaskTex", maskTex);
        block.SetVector("_MaskTexelSize",new Vector2(1f / maskTex.width, 1f / maskTex.height));
        sprend.SetPropertyBlock(block);

        InitialiseMask();
        ApplyMaskToTexture();
        init = true;
        
    }

    private void InitialiseMask()
    {
        maskPixels = new Color32[maskWidth * maskHeight];
        burnAge = new Color32[maskWidth * maskHeight];
        visualMask = new bool[maskWidth,maskHeight];
        for(int i = 0; i< maskWidth; i++)
        {
            for(int j = 0; j< maskHeight; j++)
            {
                    int px = (int)(i * stepX);
                    int py = (int)(j * stepY);
                    if(px < 0||py<0||px>=width||py>=height) continue;
                    visualMask[i,j] = rectPixels[py * width + px].a > 0.1f;
            }
        }

    }
   
    public void ImmediateMaskUpdate(SplitHandler split)
    {
        if(split)
        ApplyMaskToTexture();
    }

    void OnEnable()
    {
        StartCoroutine(CheckDirty());
    }
    private void SetDirty()
    {
        isDirty = true;
    }
    IEnumerator CheckDirty()
    {
        while (true)
        {
            if(isDirty) {
                
                ApplyMaskToTexture();   
                      
                isDirty = false;
            }
            yield return new WaitForSeconds(0.01f);

        }
    }
    private void ApplyMaskToTexture()
    {
        for(int i = 0; i < maskWidth; i++)
        {
            for(int j = 0; j < maskHeight; j++)
            {
                int idx = j * maskWidth + i;
                byte solid = visualMask[i,j] ? (byte)255: (byte)0;
                maskPixels[idx].r = burnAge[idx].r;
                maskPixels[idx].g = burnAge[idx].g;
                maskPixels[idx].b = burnAge[idx].b;
                maskPixels[idx].a = solid;
                float step = burnDecay * Time.deltaTime;
                burnAge[idx].r = (byte)(burnAge[idx].r > step ? burnAge[idx].r - step : 0);
                burnAge[idx].g = (byte)(burnAge[idx].g > step ? burnAge[idx].g - step : 0);
                burnAge[idx].b = (byte)(burnAge[idx].b > step ? burnAge[idx].b - step : 0);

        
            }
        }
       
            
        maskTex.SetPixels32(maskPixels);
        maskTex.Apply(false);
        DoStuffOnVisualUpdate?.Invoke();   
        
    }
    //fucntions for changing mask:

    public void DestroyMask(Destruction d, int cx, int cy)
    {
        d.ApplyDestruction(cx,cy,visualMask,stepX,stepY,maskWidth,maskHeight,burnAge,burnTime);
        SetDirty();
    }
    public void SyncToVisual(bool[,] mask, int mWidth, int mHeight)
    {
        float stepX = (float)maskWidth/mWidth;
        float stepY = (float)maskHeight/mHeight;

        for(int i = 0; i < mWidth; i++)
        {
            for(int j = 0; j< mHeight; j++)
            {
                int x = (int)(i * stepX);
                int y = (int)(j * stepY);
                if(x < 0||y<0||x>=maskWidth||y>=maskHeight) continue;
                mask[i,j] = visualMask[x,y];
            }
        }


    }
    public void Split(bool[,]mask, int mWidth, int mHeight, bool chunk = false)
    {
        float stepX = (float)maskWidth/mWidth;
        float stepY = (float)maskHeight/mHeight;

        for(int i = 0; i< maskWidth; i++)
        {
            for(int j = 0; j < maskHeight; j++)
            {
                int x = (int)(i / stepX);
                int y = (int)(j / stepY);
                
                if(x < 0||y<0||x>=mWidth||y>=mHeight) continue;
                if(!chunk){
                    if (!visualMask[i, j])
                    continue;
                    bool keep = false;

                
                    for (int dy = -1; dy <= 1 && !keep; dy++)
                    {
                        for (int dx = -1; dx <= 1 && !keep; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;

                            if (nx < 0 || ny < 0 || nx >= mWidth || ny >= mHeight)
                                continue;

                            if (mask[nx, ny])
                                keep = true;
                        }
                    }

                    visualMask[i, j] = keep;
                }
                else
                {
                    visualMask[i,j] = mask[x,y];
                }

            }
        }
        SetDirty();
        ApplyMaskToTexture();
    }
    public void InheritBurn(PixelHandler pother)
    {
        pother.burnAge = burnAge.ToArray();
    }
    
}
}
