using System;
using System.Collections.Generic;
using UnityEngine;
namespace KD.Destro2D{
[RequireComponent(typeof(PixelHandler))]
[RequireComponent(typeof(CollisionHandler))]
[RequireComponent(typeof(SplitHandler))]
public class Destro2DMain : MonoBehaviour
{
    [SerializeReference]
    public List<Destruction> destructionList = new();
    
    PixelHandler pHandler;
    SpriteRenderer sprend;
    CollisionHandler cHandler;
    SplitHandler sHandler;
    CircleDestruction fracture;
    public Action<Vector2> OnDestruction;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable()
    {
        Initialise();
        fracture = new();
        fracture.Setup(this.gameObject);
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    public void DynamicDestroyWorld(Vector2 world)
    {
        Vector2 loc = transform.InverseTransformPoint(world);
        (int cx, int cy) = Destruction.LocToPixel(loc,sprend);
        foreach(Destruction d in destructionList)
        {
            pHandler.DestroyMask(d,cx,cy);
        }
        OnDestruction?.Invoke(world);

    }
    public void DynamicDestroyLocal(Vector2 loc)
    {
        (int cx, int cy) = Destruction.LocToPixel(loc,sprend);
        foreach(Destruction d in destructionList)
        {
            pHandler.DestroyMask(d,cx,cy);
        }
        OnDestruction?.Invoke(loc);

    }

    public void DynamicDestroyLocal(Vector2 loc, List<Destruction> dlist)
    {
        (int cx, int cy) = Destruction.LocToPixel(loc,sprend);
        foreach(Destruction d in dlist)
        {
            pHandler.DestroyMask(d,cx,cy);
        }
        OnDestruction?.Invoke(loc);

    }

    public void DynamicDestroyWorld(Vector2 world, List<Destruction> dlist)
    {
        Vector2 loc = transform.InverseTransformPoint(world);
        (int cx, int cy) = Destruction.LocToPixel(loc,sprend);
        foreach(Destruction d in dlist)
        {
            pHandler.DestroyMask(d,cx,cy);
        }
        OnDestruction?.Invoke(world);
    }

    public void DynamicFracture(Vector2 world, float Rcore, float Router, float noiseScale,float thickness, int lines)
    {
        Vector2 loc = transform.InverseTransformPoint(world);
        (int cx, int cy) = Destruction.LocToPixel(loc,sprend);
        fracture.radius = thickness;
        float seed = UnityEngine.Random.Range(10,100);
        float step = 0.1f;
        float[] angles = new float[lines];
        for (int i = 0; i < lines; i++)
        {
            angles[i] = i * Mathf.PI * 2f / lines
                    + UnityEngine.Random.Range(-20, 20) * Mathf.Deg2Rad;
        }
       

        float bendStrength = 1.5f * Mathf.Deg2Rad;

        foreach (float baseAngle in angles)
        {
            float angle = baseAngle;

            for (float r = Rcore; r <= Router; r += step)
            {
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 p = world + dir * r;

                float wobble = Mathf.PerlinNoise(
                    (p.x * noiseScale) + seed,
                    (p.y * noiseScale) + seed
                ) * 2f - 1f;

                angle += wobble * bendStrength;

                FractureHelper(p,thickness);
            }
        }
        OnDestruction?.Invoke(world);

    }
    public void Initialise()
    {
        pHandler = GetComponent<PixelHandler>();
        sprend = GetComponent<SpriteRenderer>();
        cHandler = GetComponent<CollisionHandler>();
        sHandler = GetComponent<SplitHandler>();
        pHandler.Initialise();
        cHandler.InitialiseCollision();
        sHandler.InitialiseSplit();
        foreach(Destruction d in destructionList)
        {
            d.Setup(this.gameObject);
        }
    }

    public void AddStampDestruction(Texture2D stampTex, float scale, float rot)
    {
        StampDestruction stmp = new StampDestruction();
        stmp.stampTexture = stampTex;
        stmp.scaleFactor = scale;
        stmp.rotationAngle = rot;
        stmp.Setup(this.gameObject);
        destructionList.Add(stmp);
    }
    public void AddCircleDestruction(float radius)
    {
        CircleDestruction cd = new CircleDestruction();
        cd.radius = radius;
        cd.Setup(this.gameObject);
        destructionList.Add(cd);
    }
    public void AddEllipseDestruction(float radiusX, float radiusY)
    {
        EllipseDestruction ed = new EllipseDestruction();
        ed.rx = radiusX;
        ed.ry = radiusY;
        ed.Setup(this.gameObject);
        destructionList.Add(ed);
    }
    public void AddRectDestruction(float l, float b)
    {
        RectDestruction rd = new RectDestruction();
        rd.l = l;
        rd.b = b;
        rd.Setup(this.gameObject);
        destructionList.Add(rd);
    }
    public void InheritDestruction(GameObject src)
    {
        if(src.TryGetComponent<Destro2DMain>(out var d))
        {
            destructionList = d.destructionList;
        }
    }
    void FractureHelper(Vector2 world, float radius)
    {
        Vector2 loc = transform.InverseTransformPoint(world);
        (int cx, int cy) = Destruction.LocToPixel(loc,sprend);
        pHandler.DestroyMask(fracture,cx,cy);
    }
}
}
