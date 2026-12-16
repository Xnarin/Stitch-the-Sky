using UnityEngine;

namespace MagicalGirl2D
{
    public partial class NightmareBoss
    {
        // Tripo's FBX has the crown on +Z and the face towards -X.
        static readonly Quaternion ModelBasis = Quaternion.Euler(-90,-90,0);
        Transform puppet;
        Material porcelain;
        float castPose;
        float casting;
        static readonly int MoodID=Shader.PropertyToID("_Mood");
        static readonly int ClockID=Shader.PropertyToID("_Clock");
        static readonly int RageID=Shader.PropertyToID("_Rage");
        static readonly int PoseID=Shader.PropertyToID("_Pose");

        void DressQueen()
        {
            var asset=Resources.Load<GameObject>("Boss/Queen");
            var paint=Resources.Load<Texture2D>("Boss/QueenPaint");
            var shader=Resources.Load<Shader>("Boss/Porcelain");
            if (!asset || !paint || !shader) return;
            puppet=Instantiate(asset,transform,false).transform;
            puppet.name="Porcelain Empress";
            var meshes=puppet.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length==0) { Destroy(puppet.gameObject); return; }
            puppet.localRotation=ModelBasis;
            Bounds bounds=meshes[0].bounds;
            foreach(var r in meshes) bounds.Encapsulate(r.bounds);
            float ratio=3.24f/bounds.size.y;
            Vector3 offset=(bounds.center-puppet.position)*ratio;
            puppet.localScale*=ratio;
            puppet.localPosition=-offset;
            porcelain=new Material(shader);
            porcelain.SetTexture("_BaseMap",paint);
            foreach(var r in meshes)
            {
                r.sortingOrder=_sr.sortingOrder;
                r.sharedMaterial=porcelain;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _sr.forceRenderingOff=true;
        }

        void MoveQueen()
        {
            if (!puppet) return;
            puppet.gameObject.SetActive(_sr.enabled);
            if (!_sr.enabled) return;
            float t=Time.time;
            casting=Mathf.MoveTowards(casting,castPose,Time.deltaTime*6);
            castPose=Mathf.MoveTowards(castPose,0,Time.deltaTime*1.9f);
            float turn=directing || !_player ? 0 : Mathf.Clamp((_player.transform.position.x-transform.position.x)*-3,-24,24);
            var rotation=Quaternion.Euler(_staggerTimer>0 ? -18 : 4*casting,turn+5*Mathf.Sin(t*1.7f),2*Mathf.Sin(t*2));
            puppet.localRotation=Quaternion.Slerp(puppet.localRotation,rotation*ModelBasis,1-Mathf.Exp(-8*Time.deltaTime));
            porcelain.SetColor(MoodID,_sr.color);
            porcelain.SetFloat(ClockID,t);
            porcelain.SetFloat(PoseID,casting);
            porcelain.SetFloat(RageID,severed ? 1 : _phase2Triggered ? .42f : 0);
        }
    }
}
