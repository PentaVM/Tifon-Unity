using UnityEngine;
using System.Linq;
using Newtonsoft.Json.Linq;

public sealed class Humano
{
    public Transform root;
    struct Limb{
        public Transform a,b,end;
        public Limb(Transform[] bones,string side,bool leg){
            string prefix="CC_Base_"+side+"_";
            a=bones.FirstOrDefault(t=>t.name.Contains(prefix+(leg?"Thigh_":"Upperarm_")));
            b=bones.FirstOrDefault(t=>t.name.Contains(prefix+(leg?"Calf_":"Forearm_")));
            end=bones.FirstOrDefault(t=>t.name.Contains(prefix+(leg?"Foot_":"Hand_")));
        }
        public void Solve(Vector3 target,Vector3 bend){
            if(!a||!b||!end)return;
            var d=target-a.position;var n=d.normalized;
            float l=(a.position-b.position).magnitude,r=(end.position-b.position).magnitude;
            float len=Mathf.Clamp(d.magnitude,Mathf.Abs(l-r)+.001f,l+r-.001f);
            float x=(l*l-r*r+len*len)/(2*len);
            Vector3 mid=n*x+Vector3.ProjectOnPlane(bend,n).normalized*Mathf.Sqrt(Mathf.Max(0,l*l-x*x));
            a.rotation=Quaternion.FromToRotation(b.position-a.position,mid)*a.rotation;
            b.rotation=Quaternion.FromToRotation(end.position-b.position,target-b.position)*b.rotation;
        }
    }
    Limb l,r,ll,rr;
    static float[][][] clips;
    public Humano(GameObject obj){
        root=obj.transform;
        foreach(var a in obj.GetComponentsInChildren<Animator>())a.enabled=false;
        foreach(var a in obj.GetComponentsInChildren<Animation>())a.enabled=false;
        var bones=obj.GetComponentsInChildren<Transform>(true);
        l=new Limb(bones,"L",false);r=new Limb(bones,"R",false);ll=new Limb(bones,"L",true);rr=new Limb(bones,"R",true);
        if(clips==null){
            var json=JObject.Parse(Resources.Load<TextAsset>("Data/locomotion").text)["clips"];
            clips=new[]{"idle","walk","jog","cidle","cwalk"}.Select(k=>new[]{"aL","aR"}.Select(field=>json[k][field].ToObject<float[]>()).ToArray()).ToArray();
        }
    }
    public void Shoulders(Vector3 p){if(l.a&&r.a)root.position+=p-(l.a.position+r.a.position)/2;}
    public void Hold(Vector3 grip,Vector3 support){
        r.Solve(grip,-root.up+root.right*.55f);
        l.Solve(support,-root.up-root.right*.55f);
    }
    public void Walk(float speed,float phase,bool low){
        root.localPosition=new Vector3(0,(low?-.35f:0)+Mathf.Sin(phase*2)*.022f*Mathf.Min(speed,1),0);
        var data=clips[low?(speed>.1f?4:3):speed>3?2:speed>.1f?1:0];
        float u=Mathf.Repeat(phase/(Mathf.PI*2),1)*32;
        for(int i=0;i<2;i++){
            float[] a=data[i];
            Vector3 Point(int j)=>new Vector3(-a[j*3],a[j*3+1]+.092f,a[j*3+2]);
            var p=Vector3.Lerp(Point((int)u),Point(((int)u+1)%32),u%1);
            (i==0?ll:rr).Solve(root.parent.TransformPoint(p),root.forward);
        }
    }
}
