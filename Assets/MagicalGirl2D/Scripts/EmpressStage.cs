using System.Collections;
using UnityEngine;
using Cue = MagicalGirl2D.MagicalGirl2DAudio.QueenCue;

namespace MagicalGirl2D
{
    public partial class NightmareBoss
    {
        static readonly Color Ruby = new Color(1,.075f,.21f);
        static readonly Color Brass = new Color(1,.68f,.31f);
        static readonly Color Ink = new Color(.065f,.025f,.13f);
        readonly Transform[] fans = new Transform[2];
        readonly Transform[] shears = new Transform[2];
        Transform stage, fracture, focus;
        bool directing, ownsLock, severed;
        float spread;
        MagicalGirl2DCamera lens;
        CityLights city;

        LineRenderer Stroke(Transform root, string label, Color color, int order, float width, params Vector3[] pts)
        {
            var line = CreateBeamLr(label,order);
            line.transform.SetParent(root,false);
            line.useWorldSpace = false;
            line.positionCount = pts.Length;
            line.SetPositions(pts);
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.enabled = true;
            return line;
        }

        Transform Group(Transform root,string label)
        {
            var tr = new GameObject(label).transform;
            tr.SetParent(root,false);
            return tr;
        }

        void BuildStage()
        {
            if (stage) return;
            lens = FindAnyObjectByType<MagicalGirl2DCamera>();
            city = FindAnyObjectByType<CityLights>();
            stage = Group(transform,"Theatre");
            BuildRegalia();
            BuildLoom();
            fracture = Group(stage,"Cracked porcelain");
            fracture.localPosition=new Vector3(.06f,.92f,-.38f);
            Stroke(fracture,"Fissure",new Color(.42f,.026f,.11f),13,.013f,
                new Vector3(.045f,.08f),new Vector3(.014f,-.014f),new Vector3(.054f,-.036f),new Vector3(.028f,-.12f));
        }

        void Rig(float drop,float open,float cut, float wings)
        {
            DrawStrings(drop,open,cut,wings);
            AnimateHalo();
            fracture.gameObject.SetActive(!puppet && wings>.1f && !severed);
        }

        void LateUpdate()
        {
            MoveQueen();
            if (!stage || directing || !_active) return;
            stage.gameObject.SetActive(_sr.enabled);
            spread = Mathf.MoveTowards(spread,_phase3Triggered ? 1 : _phase2Triggered ? .72f : 0,Time.deltaTime*2);
            Rig(1,bladeAngle,severed ? 1 : 0,spread);
        }

        void BeginScene()
        {
            BuildStage();
            directing = true;
            stage.gameObject.SetActive(true);
            EnemyAttackProjectile.ClearAll();
            ClearSummonedWisps();
            _isShielded = false;
            _staggerTimer = 0;
            if (_player && !_player.IsInputLocked) { ownsLock=true; _player.IsInputLocked=true; }
            if (lens) lens.EmpressFocus = transform;
            if(MagicalGirl2DHud.Instance) MagicalGirl2DHud.Instance.SetBossBar(false,bossDisplayName,0,false,false);
            if (MagicalGirl2DBgm.Instance) MagicalGirl2DBgm.Instance.CurtainClosed = true;
        }

        void EndScene()
        {
            directing=false;
            if (ownsLock && _player && _player.IsAlive) _player.IsInputLocked=false;
            ownsLock=false;
            if (lens) lens.EmpressFocus=null;
            if (MagicalGirl2DBgm.Instance) MagicalGirl2DBgm.Instance.CurtainClosed=false;
        }

        void ResetStage()
        {
            EndScene();
            ResetLoom();
            if (stage) stage.gameObject.SetActive(false);
            if (city) city.SetTheatre(0,0);
            if (MagicalGirl2DAudio.Instance) MagicalGirl2DAudio.Instance.StopQueen();
            castPose=casting=0;
            severed=false;
            spread=0;
            transform.localRotation=Quaternion.identity;
        }

        static void Sound(Cue cue)
        {
            if (MagicalGirl2DAudio.Instance) MagicalGirl2DAudio.Instance.Queen(cue);
        }

        void Snip()
        {
            Sound(Cue.Cut);
            if(lens) lens.AddShake(.34f);
            Vector3 at=transform.position+Vector3.up*1.44f;
            if (PuppeteerActionTrails.Instance)
                PuppeteerActionTrails.Instance.SpawnSpaceCut(at,4,9,Ruby,.31f,.21f);
            if (MagicalGirl2DVfx.Instance) MagicalGirl2DVfx.Instance.SpawnImpactStar(at,Brass,2.25f,.26f);
        }

        IEnumerator Entrance()
        {
            BeginScene();
            Sound(Cue.MusicBox);
            _sr.enabled=true;
            Vector3 anchor=transform.position;
            // Keep the lens on the stage while the puppet descends through the top of frame.
            if(!focus) focus=Group(transform,"Curtain mark");
            if(lens) lens.EmpressFocus=focus;
            for(float t=0;t<2.15f;t+=Time.deltaTime)
            {
                float u=Mathf.Clamp01((t-.18f)/1.52f);
                float settle=Mathf.Clamp01((t-1.7f)/.45f);
                float height=7.8f*(1-Mathf.SmoothStep(0,1,u))-.25f*Mathf.Sin(settle*Mathf.PI);
                transform.position=anchor+new Vector3(.36f*Mathf.Sin(u*Mathf.PI*2),height,0);
                focus.position=anchor;
                if(city) city.SetTheatre(Mathf.Clamp01(t*1.4f),0);
                _sr.color=Color.Lerp(new Color(.34f,.18f,.39f),Color.white,u);
                Rig(1,-1,0,0);
                yield return null;
            }
            if(lens) lens.EmpressFocus=transform;
            transform.position=anchor;
            _sr.color=Color.white;
            if(MagicalGirl2DVfx.Instance) MagicalGirl2DVfx.Instance.SpawnFlashLight(anchor,Brass,7f,4,.36f);
            Sound(Cue.Whisper);
            if(MagicalGirl2DHud.Instance)
                MagicalGirl2DHud.Instance.TriggerCutIn("악몽의 인형 여왕","「네 실도… 내가 쥐어 줄까?」",null,Brass,1.28f,260f);
            yield return new WaitForSeconds(1.48f);
            if(city) city.SetTheatre(.22f,0);
            EndScene();
        }

        IEnumerator BreakFree()
        {
            BeginScene();
            _sr.enabled=true;
            var hud=MagicalGirl2DHud.Instance;
            if(hud) hud.SetObjective("인형 여왕","「이제… 아무도 날 조종할 수 없어.」",Ruby);
            Sound(Cue.Whisper);
            Vector3 from=transform.position;
            Vector3 centre=new Vector3(Mathf.Clamp(from.x,117,131),8.15f,0);
            int snaps=0;
            for(float t=0;t<2.65f;t+=Time.deltaTime)
            {
                float cut=Mathf.Clamp01((t-1.24f)/.69f);
                float rush=Mathf.SmoothStep(0,1,(t-1.54f)/.62f);
                if(city) city.SetTheatre(Mathf.Lerp(1,.48f,Mathf.SmoothStep(0,1,(t-2.28f)/.37f)),rush);
                transform.position=Vector3.Lerp(from,centre,Mathf.SmoothStep(0,1,t*2))
                    +Vector3.down*(Mathf.Sin(cut*Mathf.PI)*.46f);
                castPose=t<1.24f ? 1 : 0;
                if (_frames!=null) _sr.sprite=_frames[t<1.24f ? 3 : 4];
                float angle=t<.46f || t>1.56f ? -1 : (1-Mathf.SmoothStep(0,1,(t-1.01f)/.23f))*42;
                spread=Mathf.Lerp(.72f,.34f,Mathf.Clamp01(t))+.8f*rush;
                Rig(1,angle,cut,spread);
                if(snaps==0 && t>=1.24f) { Snip(); snaps++; }
                if(snaps==1 && t>=1.45f) { Sound(Cue.Cut); snaps++; }
                if(snaps==2 && t>=1.65f)
                {
                    Sound(Cue.Cry);
                    snaps++;
                    if (MagicalGirl2DVfx.Instance) MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position,Ruby,6,.52f);
                }
                yield return null;
            }
            severed=true;
            Rig(1,-1,1,1);
            EndScene();
        }

        IEnumerator LastFall()
        {
            BeginScene();
            Sound(Cue.Fall);
            if(MagicalGirl2DHud.Instance) MagicalGirl2DHud.Instance.SetObjective("인형 여왕","「아… 이제야 조용하네.」",Brass);
            _sr.enabled=true;
            Vector3 start=transform.position;
            float initial=spread;
            for(float t=0;t<1.22f;t+=Time.deltaTime)
            {
                float fall=Mathf.SmoothStep(0,1,(t-.24f)/.97f);
                transform.position=Vector3.Lerp(start,new Vector3(start.x,helipadFloorY+.35f,start.z),fall*fall);
                transform.localRotation=Quaternion.Euler(0,0,-58*fall);
                _sr.color=Color.Lerp(Color.white,new Color(.23f,.05f,.22f,0),fall);
                Rig(1,-1,severed ? 1 : t*1.7f,initial*(1-fall));
                if (city) city.SetTheatre(.32f*(1-fall),1-fall);
                yield return null;
            }
            _sr.enabled=false;
            stage.gameObject.SetActive(false);
            EndScene();
            OnBossDefeated?.Invoke();
        }
    }
}
