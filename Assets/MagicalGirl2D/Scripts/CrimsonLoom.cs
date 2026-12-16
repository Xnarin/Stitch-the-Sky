using System.Collections;
using UnityEngine;

namespace MagicalGirl2D
{
    public partial class NightmareBoss
    {
        float bladeAngle=-1, bladeHeading, bladeDraw;
        Transform halo;
        readonly LineRenderer[] seams=new LineRenderer[4];

        void BuildLoom()
        {
            halo=Group(stage,"Lace aureole");
            halo.localPosition=new Vector3(0,.38f,.87f);
            for(int ring=0;ring<3;ring++)
            {
                var path=new Vector3[121];
                for(int j=0;j<path.Length;j++)
                {
                    float a=j*Mathf.PI/60;
                    float radius=ring==0 ? 1.58f : 1.49f+.21f*Mathf.Cos(a*10+ring*Mathf.PI);
                    path[j]=new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius;
                }
                Stroke(halo,"Lace",ring==0 ? new Color(1,.62f,.21f,.82f) : new Color(1,.045f,.21f,.69f),6,ring==0?.032f:.021f,path);
            }
            for(int j=0;j<10;j++)
            {
                var gem=Group(halo,"Spindle");
                gem.localRotation=Quaternion.Euler(0,0,j*36);
                gem.localPosition=gem.up*1.73f;
                gem.localScale=Vector3.one*1.55f;
                AddMetal(gem,knotMesh,wingMetal,7);
            }
            for(int i=0;i<4;i++)
            {
                var line=seams[i]=CreateBeamLr("Cross stitch",18+i);
                line.positionCount=33;
                line.numCapVertices=4;
                line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.2f,.67f),
                    new Keyframe(.5f,1),new Keyframe(.8f,.67f),new Keyframe(1,0));
            }
        }

        void AnimateHalo()
        {
            float scale=.84f+.2f*casting+(severed?.24f:0);
            halo.localScale=Vector3.one*scale;
            halo.localRotation=Quaternion.Euler(0,0,Time.time*(severed?-26:11)+casting*15);
        }

        void ResetLoom()
        {
            bladeAngle=-1;
            foreach(var line in seams) if(line) line.enabled=false;
        }

        void AimShears(Vector3 direction,float charge)
        {
            bladeHeading=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
            bladeDraw=Mathf.SmoothStep(0,1,charge);
            bladeAngle=12+26*bladeDraw;
            castPose=1;
        }

        void QueenBurst(Vector3 at)
        {
            var fx=MagicalGirl2DVfx.Instance;
            if(!fx) return;
            fx.SpawnMagicCircle(at,Ruby,3.65f,.38f,-160);
            fx.SpawnFlashLight(at,Ruby,9,5,.16f);
            for(int j=0;j<8;j++)
            {
                float a=j*Mathf.PI/4+Time.time;
                fx.SpawnOrbTrailSpark(at+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*1.37f,j%2==0?Brass:Ruby);
            }
        }

        const float Reach=6f;
        void DrawSeams(Vector3 centre,float angle,float charge,float burst)
        {
            for(int i=0;i<4;i++)
            {
                var beam=seams[i];
                bool core=i>=2;
                var turn=Quaternion.Euler(0,0,i%2==0?angle:-angle);
                beam.enabled=true;
                float power=charge*charge;
                float width=core?.035f+.035f*power:.12f+.19f*power;
                beam.widthMultiplier=width*(1+burst*2);
                Color c=core ? Color.Lerp(Brass,Color.white,power):Ruby;
                c.a=core?1:.28f+.24f*power;
                beam.startColor=beam.endColor=c;
                for(int j=0;j<=32;j++)
                {
                    float v=j/16f-1;
                    float wave=Mathf.Sin(v*14+charge*9)*.16f*(1-power)*(1-v*v);
                    beam.SetPosition(j,centre+turn*new Vector3(v*Reach,wave,core?-.1f:0));
                }
            }
        }

        IEnumerator CrossStitch()
        {
            _isExecutingPattern=true;
            int repeats=_phase3Triggered?3:_phase2Triggered?2:1;
            for(int j=0;j<repeats && _player && _player.IsAlive;j++)
            {
                float angle=j%2==0?35:56;
                float delay=j==0?.94f:.72f;
                Vector3 mark=_player.transform.position+Vector3.up*.63f;
                Sound(MagicalGirl2DAudio.QueenCue.Curtain);
                for(float t=0;t<delay;t+=Time.deltaTime)
                {
                    float u=t/delay;
                    if(t<delay-.53f) mark=_player.transform.position+Vector3.up*.63f;
                    AimShears(mark-transform.position,u);
                    DrawSeams(mark,angle,Mathf.Min(1,u*1.65f),0);
                    yield return null;
                }
                Sound(MagicalGirl2DAudio.QueenCue.Cut);
                QueenBurst(mark);
                if(lens) lens.AddShake(.29f);
                bool resolved=false;
                for(int side=-1;side<=1;side+=2)
                {
                    if(PuppeteerActionTrails.Instance)
                        PuppeteerActionTrails.Instance.SpawnSpaceCut(mark,angle*side,2*Reach,Ruby,.29f,.37f);
                    var turn=Quaternion.Euler(0,0,angle*side);
                    if(MagicalGirl2DVfx.Instance)
                        MagicalGirl2DVfx.Instance.SpawnImpactStar(mark+turn*Vector3.right*(side*Reach),Brass,1.5f,.24f);
                    if(!_player || !_player.IsAlive || resolved) continue;
                    Vector3 delta=Quaternion.Inverse(turn)*(_player.transform.position+Vector3.up*.63f-mark);
                    if(Mathf.Abs(delta.z)>1.1f || Mathf.Abs(delta.x)>Reach || Mathf.Abs(delta.y)>.52f) continue;
                    resolved=true;
                    if(_player.IsEvading) _player.TriggerPerfectDodge(mark);
                    else _player.TakeDamage(1,delta.x>=0?1:-1,mark);
                }
                for(float t=0;t<.16f;t+=Time.deltaTime)
                {
                    bladeAngle=38*(1-Mathf.SmoothStep(0,1,t/.09f));
                    DrawSeams(mark,angle,1,1-t/.16f);
                    yield return null;
                }
                ResetLoom();
                yield return new WaitForSeconds(.16f);
            }
            _patternCooldown=.94f;
            _isExecutingPattern=false;
        }
    }
}
