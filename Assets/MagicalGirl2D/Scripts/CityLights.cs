using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    public sealed class CityLights : MonoBehaviour
    {
        readonly List<(Renderer face,Color glow,Color tint)> signs = new();
        readonly List<(Light lamp,float strength)> lamps = new();
        readonly Transform[] paper = new Transform[12];
        MaterialPropertyBlock props;
        Color oldMoon;
        SpriteRenderer moon, veil, eclipse;
        Transform meteor;
        Sprite pixel;
        float darkness, red;
        Camera cam;

        void Awake()
        {
            props=new MaterialPropertyBlock();
            cam=Camera.main;
            var obj=GameObject.Find("BossArena_GiantFullMoon");
            if(obj && obj.TryGetComponent(out moon)) oldMoon=moon.color;
            foreach(var r in FindObjectsByType<MeshRenderer>())
            {
                if(r.name!="SignFace" && r.name!="NeonEdgeTrim") continue;
                var m=r.sharedMaterial;
                if(m && m.HasProperty("_EmissionColor") && m.HasProperty("_BaseColor"))
                    signs.Add((r,m.GetColor("_EmissionColor"),m.GetColor("_BaseColor")));
            }
            foreach(var l in FindObjectsByType<Light>())
                if(l.name.StartsWith("HelipadLampLight")) lamps.Add((l,l.intensity));
            pixel=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1);
            veil=Flake("Night curtain",Color.clear).GetComponent<SpriteRenderer>();
            veil.sortingOrder=1;
            veil.transform.localScale=Vector3.one*60;
            eclipse=Flake("Blood moon",Color.clear).GetComponent<SpriteRenderer>();
            eclipse.sortingOrder=2;
            if(moon) eclipse.sprite=moon.sprite;
            for(int i=0;i<paper.Length;i++)
                paper[i]=Flake("Paper",new Color(.93f,.85f,1,.56f));
            meteor=Flake("Falling star",new Color(.73f,.9f,1,.85f));
            meteor.localScale=new Vector3(1.35f,.027f,1);
            meteor.localRotation=Quaternion.Euler(0,0,23);
        }

        Transform Flake(string label,Color tint)
        {
            var r=new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform,false);
            r.sprite=pixel;
            r.color=tint;
            r.sortingOrder=-2;
            return r.transform;
        }

        public void SetTheatre(float dim,float blood)
        {
            darkness=dim;
            red=blood;
        }

        void LateUpdate()
        {
            if(!cam) return;
            float t=Time.time;
            if(moon) moon.color=Color.Lerp(oldMoon,new Color(1,.085f,.15f,1),red);
            veil.enabled=darkness>0;
            eclipse.enabled=moon && darkness>.24f;
            if(veil.enabled)
            {
                float depth=Mathf.Abs(cam.transform.position.z)+.7f;
                veil.transform.SetPositionAndRotation(cam.ViewportToWorldPoint(new Vector3(.5f,.5f,depth)),cam.transform.rotation);
                veil.color=new Color(.014f,.007f,.046f,darkness*.81f);
                eclipse.transform.SetPositionAndRotation(cam.ViewportToWorldPoint(new Vector3(.5f,.57f,depth-.05f)),cam.transform.rotation);
                var c=Color.Lerp(new Color(1,.72f,.49f),new Color(1,.08f,.17f),red);
                c.a=Mathf.Clamp01((darkness-.24f)*2)*.76f;
                eclipse.color=c;
            }
            for(int i=0;i<lamps.Count;i++)
            {
                var (lamp,strength)=lamps[i];
                if(lamp) lamp.intensity=strength*(1-Mathf.Clamp01(darkness*4-i)*.95f);
            }
            for(int i=0;i<signs.Count;i++)
            {
                var (face,glow,tint)=signs[i];
                if(!face || !face.isVisible) continue;
                float pulse=.92f+.08f*Mathf.Sin(t*2+i);
                float value=pulse*(1-.93f*Mathf.Clamp01(darkness*3-i%3));
                face.GetPropertyBlock(props);
                props.SetColor("_EmissionColor",glow*value);
                props.SetColor("_BaseColor",tint*value);
                face.SetPropertyBlock(props);
            }
            float z=Mathf.Abs(cam.transform.position.z)+1.6f;
            for(int i=0;i<paper.Length;i++)
            {
                float phase=i*21.3f+t*(.75f+(i%3)*.19f);
                float x=Mathf.Repeat(.37f*i+t*(.024f+.012f*(i%3)),1.2f)-.1f;
                float y=.13f+Mathf.Repeat(.618f*i-.026f*t,.76f)+.055f*Mathf.Sin(phase);
                var tr=paper[i];
                tr.position=cam.ViewportToWorldPoint(new Vector3(x,y,z));
                tr.rotation=cam.transform.rotation*Quaternion.Euler(0,0,phase*56);
                tr.localScale=new Vector3(.082f,.044f*Mathf.Cos(phase*2.4f),1);
            }
            float u=Mathf.Repeat(t+3,11);
            meteor.gameObject.SetActive(u<1);
            if(u<1) meteor.position=cam.ViewportToWorldPoint(new Vector3(.94f-u*.57f,1.02f-u*.4f,z+1));
        }

        void OnDestroy()
        {
            if(moon) moon.color=oldMoon;
            foreach(var l in lamps) if(l.lamp) l.lamp.intensity=l.strength;
            foreach(var s in signs) if(s.face) s.face.SetPropertyBlock(null);
            if(pixel) Destroy(pixel);
        }
    }
}
