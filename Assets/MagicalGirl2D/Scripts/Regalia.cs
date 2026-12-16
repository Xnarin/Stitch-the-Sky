using UnityEngine;
using System.Collections.Generic;

namespace MagicalGirl2D
{
    // Local coordinates, in stage units. Each hinged half and each wing is one mesh.
    internal sealed class Regalia
    {
        readonly List<Vector3> points=new();
        readonly List<Color> colors=new();
        readonly List<int> triangles=new();
        static readonly Color Gold=new Color(.98f,.48f,.094f,0);
        static readonly Color LightGold=new Color(1,.77f,.35f,0);
        static readonly Color Wine=new Color(.22f,.006f,.025f,0);
        static readonly Color Gem=new Color(.84f,.013f,.051f,.34f);
        static readonly Color Black=new Color(.032f,.012f,.062f,0);
        static readonly Color Silver=new Color(.69f,.77f,.94f,0);

        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color col)
        {
            int start=points.Count;
            points.Add(a);points.Add(b);points.Add(c);
            for(int i=0;i<3;i++){colors.Add(col);triangles.Add(start+i);}
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col)
        {
            Triangle(a,b,c,col);
            Triangle(c,d,a,col);
        }

        // Sweep a faceted wire through a plane; depth provides a moving highlight.
        void Wire(Color col,float radius,params Vector3[] path)
        {
            const int faces=7;
            Vector3[] prev=new Vector3[faces], next=new Vector3[faces];
            for(int j=0;j<path.Length;j++)
            {
                Vector3 tangent=path[Mathf.Min(j+1,path.Length-1)]-path[Mathf.Max(j-1,0)];
                Vector3 up=Vector3.Cross(tangent,Vector3.forward).normalized;
                for(int k=0;k<faces;k++)
                {
                    float a=k*2*Mathf.PI/faces;
                    next[k]=path[j]+(up*Mathf.Cos(a)+Vector3.back*Mathf.Sin(a))*radius;
                }
                if(j>0) for(int k=0;k<faces;k++)
                {
                    int l=(k+1)%faces;
                    Quad(prev[k],prev[l],next[l],next[k],col);
                }
                (prev,next)=(next,prev);
            }
        }

        void Ring(Vector3 p,float rx,float ry,float thickness,Color col,float skew=0)
        {
            var curve=new Vector3[41];
            for(int i=0;i<curve.Length;i++)
            {
                float a=i*Mathf.PI/20;
                curve[i]=p+new Vector3(rx*Mathf.Cos(a),ry*Mathf.Sin(a)+skew*Mathf.Cos(a));
            }
            Wire(col,thickness,curve);
        }

        void Jewel(Vector3 p,float r)
        {
            Ring(p,r,r,r*.17f,Gold);
            for(int k=0;k<8;k++)
            {
                float a=k*Mathf.PI/4;
                Vector3 v=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                Vector3 w=new Vector3(Mathf.Cos(a+Mathf.PI/4),Mathf.Sin(a+Mathf.PI/4));
                Triangle(p+v*r,p+w*r,p+Vector3.back*r*.8f,k==2 ? new Color(1,.47f,.48f,.3f) : k<4 ? Gem : Wine);
            }
        }

        public Mesh Pendant()
        {
            Jewel(Vector3.back*.035f,.047f);
            Wire(LightGold,.011f,new Vector3(-.052f,0),new Vector3(0,-.135f),new Vector3(.052f,0));
            return Finish("Garnet drop");
        }

        // Raised enamel inset with a faceted gold rim.
        void Marquise(Vector3 center, Vector3 axis, float width)
        {
            Vector3 across=new Vector3(-axis.y,axis.x).normalized*width;
            Vector3[] rim={axis,across,-axis,-across};
            for(int j=0;j<4;j++)
            {
                Vector3 a=rim[j], b=rim[(j+1)%4];
                Vector3 inset=center+Vector3.back*.018f;
                Quad(center+a,center+b,inset+b*.72f,inset+a*.72f,j<2?LightGold:Gold);
                Triangle(inset+a*.72f,inset+b*.72f,inset+Vector3.back*.036f,j<2?Gem:Wine);
            }
        }

        public Mesh Scissor()
        {
            // Hollow-ground silver bevel, dark steel fuller and gilded shoulder.
            Vector3[] cross=null;
            for(int i=0;i<=36;i++)
            {
                float u=i/36f;
                float x=-.16f+3.12f*u;
                float h=.32f*(1-u*u)*(.84f+.25f*Mathf.Cos(7*u)+.32f*Mathf.Sin(11*u))+.003f;
                float y=.04f+.14f*Mathf.Sin(u*3.14f)-.055f*u;
                Vector3[] part={
                    new Vector3(x,y-h*.63f,.01f),new Vector3(x,y-h*.29f,-h*.27f),
                    new Vector3(x,y+h*.28f,-h*.32f),new Vector3(x,y+h*.71f,.01f),
                    new Vector3(x,y,.082f*(1-u))};
                if(cross!=null)
                {
                    for(int j=0;j<5;j++)
                    {
                        int k=(j+1)%5;
                        Quad(cross[j],part[j],part[k],cross[k],j==0?Silver:j==1?new Color(.095f,.081f,.18f,0):j==2?Gold:Black);
                    }
                }
                cross=part;
            }
            Marquise(new Vector3(.51f,.12f,-.17f),new Vector3(.45f,.057f),.126f);
            Marquise(new Vector3(1.66f,.145f,-.123f),new Vector3(.65f,-.018f),.067f);
            for(int j=0;j<3;j++)
            {
                float x=.25f+j*.195f;
                Marquise(new Vector3(x,.32f,-.048f),new Vector3(.14f,.28f-.06f*j),.086f);
            }
            Wire(LightGold,.021f,new Vector3(.12f,-.178f,-.09f),new Vector3(.65f,-.068f,-.12f),
                new Vector3(1.62f,.06f,-.084f),new Vector3(2.91f,-.006f,-.02f));
            Vector3 handle=new Vector3(-1.08f,-.36f,0);
            Ring(handle,.54f,.337f,.097f,Gold,.093f);
            Ring(handle+Vector3.back*.059f,.54f,.337f,.036f,Wine,.093f);
            Ring(handle+Vector3.back*.061f,.47f,.261f,.023f,LightGold,.093f);
            Wire(Gold,.075f,new Vector3(-1.02f,0),new Vector3(-.58f,.035f),new Vector3(-.35f,.068f),Vector3.zero);
            Wire(Gold,.056f,new Vector3(-.69f,-.42f),new Vector3(-.44f,-.21f),new Vector3(-.14f,-.11f),Vector3.zero);
            Ring(new Vector3(-.42f,-.075f,-.035f),.122f,.10f,.024f,LightGold);
            Jewel(new Vector3(-.4f,-.085f,-.065f),.069f);
            Wire(Gold,.031f,new Vector3(-1.34f,-.56f),new Vector3(-1.64f,-.61f),new Vector3(-1.92f,-.49f),
                new Vector3(-1.65f,-.48f),new Vector3(-1.53f,-.35f));
            Jewel(new Vector3(-1.6f,-.45f,-.066f),.084f);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Vector3 p=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                Vector3 tangent=new Vector3(-p.y,p.x);
                Vector3 root=Vector3.back*.112f;
                Triangle(root+p*.13f+tangent*.06f,root+p*(i%3==0?.315f:.217f),root+p*.13f-tangent*.06f,Gold);
            }
            Ring(Vector3.back*.12f,.15f,.15f,.034f,LightGold);
            Jewel(Vector3.back*.22f,.157f);
            Marquise(new Vector3(-1.29f,-.68f,-.045f),new Vector3(-.36f,-.015f),.107f);
            Ring(new Vector3(-.92f,-.05f,-.065f),.19f,.104f,.034f,LightGold,.046f);
            return Finish("Rose shears");
        }

        public Mesh Wing()
        {
            for(int j=0;j<9;j++)
            {
                float u=j/8f;
                Vector3 root=new Vector3(.22f,.13f,.34f+j*.025f);
                Vector3 end=new Vector3(3.17f-u*1.29f,1.84f-3.35f*u,.34f+j*.025f);
                Vector3 prev=root,upper=root,lower=root;
                var spine=new Vector3[21];
                for(int k=0;k<=20;k++)
                {
                    float t=k/20f;
                    Vector3 p=Vector3.Lerp(root,end,t)+Vector3.up*(Mathf.Sin(2*Mathf.PI*t)*.26f);
                    float w=.268f*Mathf.Sin(t*Mathf.PI)*(1.34f-t*.76f);
                    Vector3 a=p+Vector3.up*w, b=p-Vector3.up*w, ridge=p+Vector3.back*(.09f*w/.26f);
                    if(k>0)
                    {
                        Quad(upper,a,ridge,prev,Color.Lerp(new Color(.145f,.016f,.062f,0),Black,u));
                        Quad(prev,ridge,b,lower,Black);
                    }
                    spine[k]=ridge+Vector3.back*.014f;
                    prev=ridge;upper=a;lower=b;
                }
                Wire(j%2==0?Gold:Gem,.012f,spine);
                if(j%2==0) Jewel(spine[14]+Vector3.back*.02f,.058f);
            }
            return Finish("Nocturne wing");
        }

        Mesh Finish(string label)
        {
            var mesh=new Mesh{name=label};
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
