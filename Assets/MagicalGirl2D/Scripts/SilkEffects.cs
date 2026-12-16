using UnityEngine;
using System.Collections;

namespace MagicalGirl2D
{
    public partial class MagicalGirl2DVfx
    {
        static readonly Color Ice = new Color(.3f,.96f,1);
        static readonly Color Rose = new Color(1,.34f,.77f);
        static readonly Color Honey = new Color(1,.86f,.35f);
        Sprite heart, glint;
        Sprite[] lightning;

        Sprite Motif(string[] rows)
        {
            int w=rows[0].Length;
            var tex=new Texture2D(w,rows.Length,TextureFormat.RGBA32,false);
            tex.filterMode=FilterMode.Point;
            for(int y=0;y<rows.Length;y++)
                for(int x=0;x<w;x++) tex.SetPixel(x,rows.Length-y-1,rows[y][x]=='#' ? Color.white : Color.clear);
            tex.Apply();
            return Sprite.Create(tex,new Rect(0,0,w,rows.Length),Vector2.one*.5f,w);
        }

        void BuildMotifs()
        {
            heart=Motif(new[]{".##...##.","####.####","#.#######","#########",".#######.","..#####..","...###...","....#...."});
            glint=Motif(new[]{"....#....","....#....","...###...","..#####..","#########","..#####..","...###...","....#....","....#...."});
            var sheet=Resources.Load<Texture2D>("VFX/ParryLightning");
            if(!sheet) return;
            sheet.filterMode=FilterMode.Point;
            lightning=new Sprite[6];
            for(int i=0;i<6;i++)
                lightning[i]=Sprite.Create(sheet,new Rect(64*(i%4),64*(1-i/4),64,64),Vector2.one*.5f,42);
        }

        void Star(Vector3 pos,Color color,float size,float time,Vector3 velocity=default,Sprite sprite=null)
        {
            SpawnOne(sprite ? sprite : glint,pos,velocity,0,0,size,.01f,0,sprite ? 0 : 93,
                color,new Color(color.r,color.g,color.b,0),time,false,false,6,false);
        }

        public IEnumerator ThreadLight(Transform hero,Vector3 goal,float duration)
        {
            if (!hero) yield break;
            Vector3 from=hero.position+Vector3.up*.68f;
            for(float t=0;t<duration && hero;t+=Time.deltaTime)
            {
                if (Time.deltaTime>0) Star(Vector3.Lerp(from,goal,t/duration),Ice,.24f,.12f);
                yield return null;
            }
            Star(goal,Honey,.68f,.23f);
        }

        public void SpeedLines(Vector3 hero,Vector3 goal)
        {
            var trail=PuppeteerActionTrails.Instance;
            if(!trail) return;
            trail.PulseRibbon(.47f,Ice);
            Vector3 axis=(goal-hero).normalized;
            float angle=Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg;
            for(int i=-1;i<=1;i+=2)
                trail.SpawnSpaceCut(hero+axis*1.25f+new Vector3(-axis.y,axis.x)*(.42f*i),
                    angle,2.8f,i==1 ? Ice : Rose,.17f,.035f);
        }

        public void Crescent(Vector3 center,float sign,Color color,bool finish)
        {
            for(int i=0;i<=10;i++)
            {
                float a=(i-5)*.237f;
                Vector3 v=new Vector3(sign*Mathf.Cos(a),Mathf.Sin(a));
                Star(center+v*(finish ? 1.3f : .98f),color,i%3==0 ? .19f : .08f,.16f+i*.009f,v*.8f);
            }
        }

        public void StarBreak(Vector3 at,bool parry)
        {
            if (parry)
            {
                PlayAnimatedSheet(lightning,at,27,1.18f);
                if(PuppeteerActionTrails.Instance)
                    for(int i=0;i<2;i++) PuppeteerActionTrails.Instance.SpawnSpaceCut(at,18+90*i,2.75f,Ice,.22f,.085f);
            }
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                Vector3 v=new Vector3(Mathf.Sin(a),Mathf.Cos(a))*(i%2==0 ? 5 : 2.4f);
                Star(at,i%2==1 ? Color.white : parry ? Ice : Honey,.26f,.28f,v);
            }
        }

        public IEnumerator WindSilk(WireDummyTarget target,bool thrown)
        {
            float duration=thrown ? .52f : .42f;
            float last=-1;
            for(float t=0;t<duration && target && target.IsAlive;t+=Time.deltaTime)
            {
                if(thrown && !target.IsThrownPuppet) break;
                if(t-last>.014f)
                {
                    last=t;
                    float u=t/duration;
                    for(int i=0;i<2;i++)
                    {
                        float a=u*18.85f+i*Mathf.PI;
                        Vector3 orbit=thrown ? new Vector3(Mathf.Cos(a)*.32f,Mathf.Sin(a)*.43f) :
                            new Vector3(Mathf.Cos(a)*(.7f-u*.38f),u-.5f+Mathf.Sin(a)*.18f);
                        Star(target.AttachCenterWorld+orbit,i==0 ? Rose : Ice,.17f,.16f);
                    }
                }
                yield return null;
            }
        }

        public void Restore(Vector3 center)
        {
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Vector3 v=new Vector3(Mathf.Cos(a),Mathf.Sin(a))*1.24f;
                bool love=i%3==0;
                Star(center+v,love ? Rose : Honey,love ? .34f : .2f,.5f,-2*v,love ? heart : null);
            }
        }

        public void Constellation(Vector3 center)
        {
            var trails=PuppeteerActionTrails.Instance;
            if(!trails) return;
            for(int i=0;i<5;i++)
            {
                float a=i*4*Mathf.PI/5;
                Vector3 p=center+new Vector3(Mathf.Sin(a),Mathf.Cos(a))*3.5f;
                Vector3 q=center+new Vector3(Mathf.Sin(a+4*Mathf.PI/5),Mathf.Cos(a+4*Mathf.PI/5))*3.5f;
                Star(p,Honey,.86f,.65f);
                trails.SpawnSpaceCut((p+q)*.5f,Mathf.Atan2(q.y-p.y,q.x-p.x)*Mathf.Rad2Deg,
                    Vector3.Distance(p,q),Honey,.6f,.064f);
            }
        }
    }
}
