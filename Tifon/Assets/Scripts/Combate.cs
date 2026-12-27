using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using R=UnityEngine.Random;

public partial class Tifon
{
    sealed class Rival{
        public Transform t;
        public CharacterController ctrl;
        public Humano rig;
        public Animado anim;
        public bool boss,runner;
        public float hp,next,phase,deadUntil,hit;
    }
    readonly List<Rival> enemy=new List<Rival>();
    readonly Dictionary<Collider,Rival> targets=new Dictionary<Collider,Rival>();
    readonly List<Vector3> fogs=new List<Vector3>();
    int remaining,bosses,alive;
    float spawnTime,between;
    const int Width=317,Rows=116,N=Width*Rows;
    const float cell=1.2f;
    readonly int[] nextCell=new int[N],queue=new int[N];
    readonly bool[] solid=new bool[N];
    readonly int[] offsets={-1,1,-Width,Width};
    int rootCell=-1,reachable;
    int Cell(Vector3 p)=>Mathf.Clamp(Mathf.RoundToInt(p.z/cell)+58,0,Rows-1)*Width+Mathf.Clamp(Mathf.RoundToInt(p.x/cell)+158,0,Width-1);
    Vector3 Center(int i)=>new Vector3((i%Width-158)*cell,0,(i/Width-58)*cell);
    void Navigate(){
        System.Array.Clear(solid,0,N);
        foreach(var b in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)){
            var a=b.bounds;
            if(a.max.y<=.35f||a.min.y>1.62f||b.isTrigger||b.gameObject.layer!=0)continue;
            int lo=Cell(a.min-Vector3.one*.8f),hi=Cell(a.max+Vector3.one*.8f);
            for(int z=lo/Width;z<=hi/Width;z++)for(int x=lo%Width;x<=hi%Width;x++){
                int i=z*Width+x;var q=Center(i);q.y=Mathf.Clamp(.83f,a.min.y,a.max.y);
                if((b.ClosestPoint(q)-q).sqrMagnitude<.105f)solid[i]=true;
            }
        }
        rootCell=-1;Flow();
    }
    void Flow(){
        int startCell=Cell(player.position);
        if(rootCell==startCell)return;
        rootCell=startCell;
        System.Array.Fill(nextCell,-1);
        nextCell[rootCell]=rootCell;queue[0]=rootCell;reachable=1;
        for(int r=0;r<reachable;r++){
            int i=queue[r];
            foreach(int offset in offsets){
                int j=i+offset;
                if(j<0||j>=N||solid[j]||nextCell[j]!=-1||Mathf.Abs(i%Width-j%Width)>1)continue;
                nextCell[j]=i;queue[reachable++]=j;
            }
        }
    }
    void NextWave(){
        wave++;between=0;
        remaining=Mathf.Min(mode==0?24:180,Mathf.RoundToInt((mode==0?3+2*(wave-1):5+wave*3+(int)(wave*wave*.35f))*(float)rules["crowd"]));
        bosses=mode!=0&&wave%5==0?1+wave/15:0;
        spawnTime=Time.time+.6f;Message((mode==0?"OLEADA ":"RONDA ")+wave);Sound("round");
    }
    static readonly string[] types={"office","clerk","docker","girl","fat","shirt","jacket","soldier"};
    void Spawn(){
        Vector3 p=Vector3.zero;
        float best=0;
        for(int i=0;i<70;i++){
            var candidate=Center(queue[R.Range(0,reachable)]);
            float d=Vector3.Distance(candidate,player.position);
            if(d>49||d<5||d<best||Physics.CheckCapsule(candidate+Vector3.up*.35f,candidate+Vector3.up*1.5f,.3f,1|1<<9))continue;
            p=candidate;best=d;if(d>18)break;
        }
        if(best<5)return;
        Rival e=enemy.Find(x=>x.hp<=0&&x.deadUntil<Time.time);
        if(e==null){
            var obj=new GameObject("Hostil");obj.layer=9;
            e=new Rival { t=obj.transform,ctrl=obj.AddComponent<CharacterController>() };
            e.ctrl.radius=.29f;e.ctrl.stepOffset=.36f;e.ctrl.skinWidth=.025f;
            if(mode==0){
                e.rig=new Humano(Model("soldier",e.t));
                var rifle=Model("ar15",e.t).transform;rifle.localPosition=new Vector3(.18f,1.32f,.42f);rifle.localRotation=Quaternion.Euler(0,180,0);
            }else{
                var pref=Resources.Load<GameObject>("Horda/"+types[enemy.Count%8]);
                e.anim=Instantiate(pref,e.t,false).GetComponent<Animado>();
            }
            enemy.Add(e);targets.Add(e.ctrl,e);
        }
        e.boss=bosses>0;if(e.boss)bosses--;
        e.runner=mode!=0&&!e.boss&&wave>1&&R.value<Mathf.Min(.68f,.1f*wave);
        e.ctrl.enabled=false;e.t.position=p;e.t.rotation=Quaternion.identity;e.t.gameObject.SetActive(true);
        e.ctrl.height=e.boss?2.36f:1.74f;e.ctrl.center=Vector3.up*e.ctrl.height*.5f;
        if(e.anim)e.anim.transform.localScale=Vector3.one*(e.boss?1.36f:1);
        e.ctrl.enabled=true;
        e.hp=mode==0?100:(e.boss?2600:e.runner?85:150)*(float)rules["tough"];
        e.next=Time.time+1.2f;e.hit=0;alive++;remaining--;
    }
    void Damage(Rival e,float amount,bool head){
        if(e.hp<=0)return;
        e.hp-=amount;e.hit=Time.time+.18f;hitMark=Time.time+.16f;
        Sound(head?"hit_head":"hit",.66f);
        if(mode==1)points+=10;
        if(e.hp>0)return;
        if(mode==1)points+=e.boss?1500:e.runner?80:60;
        kills++;alive--;e.ctrl.enabled=false;e.deadUntil=Time.time+2.5f;Sound(mode==0?"kill":"z_die"+R.Range(1,6),.55f);
    }
    void Hurt(float amount){
        float stop=Mathf.Min(armor,amount);armor-=stop;hp=Mathf.Max(0,hp-amount+stop);
        lastHit=Time.time;red=Time.time+.28f;Sound(stop>0?"plate_hit1":"hurt");
        if(hp<=0){Pause(true);Sound("body_fall1");}
    }
    void TickEnemies(float dt){
        Flow();
        if(remaining>0&&alive<(mode==0?6:40)&&Time.time>=spawnTime){Spawn();spawnTime=Time.time+(mode==0?.88f:.53f);}
        if(alive+remaining==0&&between==0){
            between=Time.time+(mode==0?8:9);Sound("round_end");Message("ZONA DESPEJADA");
            hp=Mathf.Min(100,hp+40);spares=Mathf.Min(5,spares+2);frag=Mathf.Min(3,frag+1);smoke=Mathf.Min(3,smoke+1);
            foreach(var g in kit)if(g!=null)g.reserve=(int)arsenal[g.id]["def"]["reserve"];
        }
        if(between>0&&Time.time>=between)NextWave();
        foreach(var e in enemy){
            if(e.hp<=0){
                if(e.t.gameObject.activeSelf){
                    e.t.rotation=Quaternion.RotateTowards(e.t.rotation,Quaternion.Euler(-89,e.t.eulerAngles.y,0),dt*235);
                    if(Time.time>e.deadUntil)e.t.gameObject.SetActive(false);
                }
                continue;
            }
            Vector3 delta=player.position-e.t.position;delta.y=0;
            float dist=delta.magnitude;
            Vector3 origin=e.t.position+Vector3.up*1.44f;
            bool visible=!Physics.Linecast(origin,eyes.position,1);
            if(visible&&mode==0)foreach(var p in fogs){
                float d=Mathf.Clamp(Vector3.Dot(p-origin,delta.normalized),0,dist);
                if((p-origin-delta.normalized*d).sqrMagnitude<21)visible=false;
            }
            bool attack=visible&&dist<(mode==0?26:e.boss?2:1.45f);
            int next=nextCell[Cell(e.t.position)];
            Vector3 dir=!visible&&next>=0&&next!=rootCell?Center(next)-e.t.position:delta;dir.y=0;
            if(dir.sqrMagnitude>.001f)e.t.rotation=Quaternion.RotateTowards(e.t.rotation,Quaternion.LookRotation(dir),dt*280);
            float speed=attack?0:mode==0?2.6f:e.runner?3.64f:e.boss?1.6f:1.12f;
            e.ctrl.Move((dir.normalized*speed+Vector3.down*2)*dt);
            e.phase+=dt*speed*4;
            if(e.anim)e.anim.Pose(attack?"clawL":e.hit>Time.time?"hurt":e.runner?"run":e.boss?"clumsy":"mummy",e.runner?1.1f:1);
            else{
                e.rig.Walk(speed,e.phase,false);
                e.rig.Hold(e.t.TransformPoint(.18f,1.21f,.34f),e.t.TransformPoint(.18f,1.27f,.69f));
            }
            if(attack&&Time.time>=e.next){
                if(mode==0){
                    float skill=(float)rules["skill"]+wave*.014f*(float)rules["grow"];
                    Sound(dist>15?"enemy_mid":"enemy_near1",.5f);
                    if(R.value<Mathf.Clamp(.59f*skill-dist*.01f,.08f,.87f))Hurt(23*(float)rules["dmg"]);
                    e.next=Time.time+R.Range(.44f,1.18f)/skill;
                }else{
                    Hurt((e.boss?45:e.runner?16:24)*(float)rules["claw"]);Sound("z_strike1");e.next=Time.time+1.16f;
                }
            }
        }
    }
    IEnumerator Throw(bool isSmoke){
        Sound("pin");yield return new WaitForSeconds(.22f);
        var obj=new GameObject(isSmoke?"Humo":"Fragmentación");
        var model=Model(isSmoke?"smoke":"frag",obj.transform);
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length>0){
            var bounds=renderers[0].bounds;foreach(var a in renderers)bounds.Encapsulate(a.bounds);
            model.transform.localScale*=(isSmoke?.145f:.1f)/Mathf.Max(bounds.size.y,.0001f);
            bounds=renderers[0].bounds;foreach(var a in renderers)bounds.Encapsulate(a.bounds);
            model.transform.localPosition-=bounds.center;
        }
        obj.transform.position=eyes.position+eyes.forward*.52f;
        obj.AddComponent<SphereCollider>().radius=isSmoke?.03f:.035f;
        var rb=obj.AddComponent<Rigidbody>();rb.mass=isSmoke?.5f:.4f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity=eyes.forward*16+Vector3.up*2.5f;rb.angularVelocity=R.onUnitSphere*10;
        yield return new WaitForSeconds(isSmoke?1.4f:2.9f);
        var p=obj.transform.position;Destroy(obj);
        Sound(isSmoke?"smoke_hiss":"explosion_near");
        if(!isSmoke){
            foreach(var e in enemy){
                var chest=e.t.position+Vector3.up;
                if(e.hp>0&&Vector3.Distance(chest,p)<8.57f&&!Physics.Linecast(p+Vector3.up*.2f,chest,1))Damage(e,Mathf.Max(0,360-Vector3.Distance(chest,p)*42),false);
            }
            float d=Vector3.Distance(player.position,p);
            if(d<6&&!Physics.Linecast(p+Vector3.up*.2f,eyes.position,1))Hurt(180-30*d);
            foreach(var door in doors)if(Vector3.Distance(door.transform.position,p)<4)door.open=true;
            var l=new GameObject("Explosión").AddComponent<Light>();l.transform.position=p+Vector3.up;l.intensity=80;l.range=12;l.color=new Color(1,.46f,.1f);
            Destroy(l.gameObject,.16f);
        }else{
            fogs.Add(p);var cloud=new GameObject("Humo").AddComponent<ParticleSystem>();
            cloud.transform.position=p;cloud.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=cloud.main;main.startSpeed=.46f;main.startSize=3;main.startLifetime=6;main.startColor=new Color(.54f,.57f,.58f,.41f);
            var shape=cloud.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=1.4f;
            cloud.GetComponent<ParticleSystemRenderer>().sharedMaterial=smokeMat;
            cloud.Play();yield return new WaitForSeconds(9);cloud.Stop();yield return new WaitForSeconds(5);fogs.Remove(p);Destroy(cloud.gameObject);
        }
    }
    public Material smokeMat;
}
