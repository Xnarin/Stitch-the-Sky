using UnityEngine;

namespace MagicalGirl2D
{
    public partial class NightmareBoss
    {
        Mesh bladeMesh, wingMesh, knotMesh;
        Material bladeMetal, wingMetal;
        readonly Filament[] cords=new Filament[5];
        const int Samples=33;
        sealed class Filament
        {
            public LineRenderer upper,lower,shine,braid;
            public Vector3[] twist=new Vector3[Samples];
            public Vector3[] points=new Vector3[Samples];
            public Vector3[] tail=new Vector3[Samples];
            public Transform clasp;
            public bool cut;
        }

        void AddMetal(Transform tr, Mesh mesh, Material material,int order)
        {
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=tr.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.sortingOrder=order;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildRegalia()
        {
            bladeMesh=new Regalia().Scissor();
            knotMesh=new Regalia().Pendant();
            wingMesh=new Regalia().Wing();
            bladeMetal=new Material(Resources.Load<Shader>("Boss/Regalia"));
            wingMetal=new Material(bladeMetal);
            for(int i=0;i<2;i++)
            {
                fans[i]=Group(stage,"Raven wing");
                AddMetal(fans[i],wingMesh,wingMetal,7);
                shears[i]=Group(stage,"Rose shears");
                AddMetal(shears[i],bladeMesh,bladeMetal,16+i);
            }
            for(int i=0;i<cords.Length;i++)
            {
                var s=cords[i]=new Filament();
                s.upper=Stroke(stage,"Crimson silk",Ruby,12,.022f,s.points);
                s.upper.endColor=new Color(.46f,.012f,.095f,.46f);
                s.upper.endWidth=.021f;
                s.braid=Stroke(stage,"Champagne twist",new Color(1,.65f,.32f),13,.017f,s.twist);
                s.braid.endColor=new Color(.85f,.12f,.26f,.45f);
                s.braid.endWidth=.009f;
                s.lower=Stroke(stage,"Loose end",new Color(1,.08f,.2f,.94f),12,.021f,s.tail);
                s.lower.endColor=new Color(1,.55f,.29f,.8f);
                s.shine=Stroke(stage,"Gold glint",new Color(1,.83f,.51f),13,.026f,Vector3.zero,Vector3.up,Vector3.up);
                s.shine.endWidth=.002f;
                s.clasp=Group(stage,"Thread jewel");
                AddMetal(s.clasp,knotMesh,wingMetal,14);
                Stroke(s.clasp,"Knot",Brass,14,.018f,new Vector3(0,-.045f),new Vector3(-.043f,.01f),
                    new Vector3(0,.096f),new Vector3(.043f,.01f),new Vector3(0,-.045f));
            }
        }

        void ReleaseRegalia()
        {
            if(bladeMesh) Destroy(bladeMesh);
            if(knotMesh) Destroy(knotMesh);
            if(wingMesh) Destroy(wingMesh);
            if(bladeMetal) Destroy(bladeMetal);
            if(wingMetal) Destroy(wingMetal);
        }

        void DrawStrings(float drop,float open,float cut,float wings)
        {
            float t=Time.time;
            float tension=open<0 ? .25f : Mathf.Clamp01((44-open)/36f);
            for(int i=0;i<cords.Length;i++)
            {
                var s=cords[i];
                float axis=(i-2)*.5f;
                float u=Mathf.Clamp01(cut*1.63f-i*.133f);
                bool visible=u<1 && drop>.001f;
                s.braid.enabled=s.upper.enabled=visible;
                s.lower.enabled=visible && u>0;
                s.shine.enabled=visible && u<=0;
                s.clasp.gameObject.SetActive(visible && u<=0 && drop>.94f);
                if(!visible) continue;
                int index=Mathf.Abs(i-2);
                Vector3 a=new Vector3(axis*(index==1?.8f:.765f),index==2?.39f:index==1?.53f:1.37f,-.26f);
                if(puppet)
                {
                    a=puppet.localRotation*Quaternion.Inverse(ModelBasis)*a;
                    if(index==2) a.y+=casting*.21f;
                }
                s.clasp.localPosition=a;
                Vector3 top=new Vector3(axis*2.62f+.22f*Mathf.Sin(t*1.6f+i),7,.19f);
                float split=Mathf.Clamp01((1.73f-a.y)/(top.y-a.y));
                float baseU=u<=0 ? 1-drop : Mathf.Lerp(split,1,u*u);
                float sway=Mathf.Sin(t*2.8f+i*1.3f);
                for(int k=0;k<Samples;k++)
                {
                    float v=k/(Samples-1f);
                    float f=Mathf.Lerp(baseU,1,v);
                    Vector3 q=Vector3.Lerp(a,top,f);
                    q.x+=Mathf.Sin(f*Mathf.PI)*(.12f*sway+.14f*Mathf.Sin(f*6+t*2+i))*(1-tension);
                    q.x+=Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*12-u*7+i)*.32f*(1-v);
                    s.points[k]=q;
                    float twist=f*29+i+1.75f*t;
                    s.twist[k]=q+new Vector3(Mathf.Cos(twist),0,Mathf.Sin(twist))*(.033f-.015f*v);
                    if(u>0)
                    {
                        Vector3 tail=Vector3.Lerp(a,top,split*v*(1-u));
                        tail.x+=Mathf.Sin(6*v-9*u+i)*v*.31f*Mathf.Sin(u*Mathf.PI);
                        tail.y-=v*u*u*1.68f;
                        s.tail[k]=tail;
                    }
                }
                s.upper.SetPositions(s.points);
                s.upper.startWidth=.033f+.012f*tension;
                s.braid.SetPositions(s.twist);
                s.clasp.localScale=Vector3.one*1.6f;
                if(u<=0)
                {
                    s.cut=false;
                    float travel=Mathf.Repeat(.21f*i+t*.46f,1)*29;
                    int k=(int)travel;
                    for(int j=0;j<3;j++) s.shine.SetPosition(j,Vector3.Lerp(s.points[k+j],s.points[k+j+1],travel-k));
                }
                else
                {
                    s.lower.SetPositions(s.tail);
                    s.lower.startWidth=.023f*(1-u);
                    s.lower.endWidth=.006f*(1-u);
                    if(!s.cut && MagicalGirl2DVfx.Instance)
                    {
                        s.cut=true;
                        MagicalGirl2DVfx.Instance.SpawnImpactStar(transform.TransformPoint(s.points[0]),Brass,.55f,.16f);
                    }
                }
            }

            bool showing=open>=0;
            if(showing) bladeMetal.SetFloat("_Flash",Mathf.Clamp01(1-open/42f+cut));
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                var arm=shears[i];
                arm.gameObject.SetActive(showing);
                if(showing)
                {
                    float ease=Mathf.SmoothStep(0,1,cut*2);
                    float lift = _phase3Triggered ? .26f + open*.004f : 0;
                    arm.localPosition=new Vector3(-.95f+ease*.55f,1.53f+lift+ease*.36f,-.75f-i*.135f);
                    arm.localScale=new Vector3(1,side,1)*(1-ease*.6f);
                    arm.localRotation=Quaternion.Euler(0,Mathf.Sin(t*3)*6,side*(open*.54f)+2-7*ease);
                    if(!directing)
                    {
                        Vector3 axis=Quaternion.Euler(0,0,bladeHeading)*Vector3.right;
                        arm.localPosition=axis*1.42f+Vector3.back*(1.04f+i*.15f);
                        arm.localRotation=Quaternion.Euler(0,0,bladeHeading+side*open*.54f);
                        arm.localScale=new Vector3(1,side,1)*Mathf.Lerp(.6f,.89f,bladeDraw);
                    }
                }
                fans[i].gameObject.SetActive(wings>.01f);
                fans[i].localScale=new Vector3(side,1,1)*wings;
                fans[i].localRotation=Quaternion.Euler(0,0,side*(7*Mathf.Sin(t*3.1f)-32*(1-wings)));
            }
        }
    }
}
