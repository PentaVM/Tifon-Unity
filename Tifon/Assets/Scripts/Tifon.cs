using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Newtonsoft.Json.Linq;
using R=UnityEngine.Random;

[Serializable] public struct Pintura {public Renderer render;public Vector4 paint,info;}
public partial class Tifon:MonoBehaviour
{
    public Pintura[] colors;
    public Light sun;
    public Light[] lamps;
    public Vector3 start;
    public float yaw;
    Camera cam;
    Transform eyes,gun,player,flash;
    CharacterController body;
    Humano soldier,arms;
    Light torch;
    AudioSource speaker,storm;
    Dictionary<string,AudioClip> audioBank=new Dictionary<string,AudioClip>();
    JObject arsenal,document;
    JToken rules;
    class Gun
    {
        public string id,name,fire;
        public int mag,reserve,size,pellets;
        public float range,interval,recoil,scale,zoom;
        public float[] spread,dmg;
        public Vector3 grip,support,muzzle,aim;
        public Gun(string key,JToken v){
            id=key;var d=v["def"];name=(string)d["name"];fire=(string)d["fire"];
            size=mag=(int)d["mag"];reserve=(int)d["reserve"];pellets=(int?)d["pellets"]??1;
            interval=60f/(float)d["rpm"];range=(float)d["range"];recoil=(float)d["recoil"];
            spread=d["spread"].ToObject<float[]>();dmg=d["dmg"].ToObject<float[]>();
            scale=(float)v["scale"];zoom=(float?)v["fovAim"]??42;
            grip=Local(v["P"]["grip"]);muzzle=Local(v["P"]["muzzle"]);
            support=Local(v["P"]["support"]??v["P"]["grip"]);
            aim=v["aim"] is JObject ?Local(v["aim"]["pos"]):new Vector3(0,-.084f,.24f);
        }
        static Vector3 Local(JToken p)=>new Vector3((float)p[0],(float)p[1],-(float)p[2]);
    }
    Gun[] kit=new Gun[2];Gun gunData=>kit[slot];
    int slot,mode,level=1,wave,kills,points,burst,frag=2,smoke=2,spares,plates;
    float hp=100,armor,lastHit=-100,vertical,phase,pitch,slide,aim,kick,nextShot,reload,replace,step,hitMark,red,noticeUntil;
    bool playing,paused,raining=true,night,third,crouch,sprint,sight;
    string notice="";
    Vector3 velocity,sliding;
    string[][] lists;
    int[] selection={0,0};
    Hoja[] doors;
    public static GameObject Model(string id,Transform parent){
        var prefab=Resources.Load<GameObject>("Models/"+id);
        if(!prefab)throw new InvalidOperationException("Falta modelo "+id);
        return Instantiate(prefab,parent,false);
    }
    void Awake(){
        Time.timeScale=1;Application.targetFrameRate=120;Screen.sleepTimeout=SleepTimeout.NeverSleep;
        var block=new MaterialPropertyBlock();
        foreach(var c in colors){block.SetVector("_Paint",c.paint);block.SetVector("_Info",c.info);c.render.SetPropertyBlock(block);}
        arsenal=(JObject)JObject.Parse(Resources.Load<TextAsset>("Data/weapons").text)["weapons"];
        document=JObject.Parse(Resources.Load<TextAsset>("Reglas").text);
        lists=new[]{"primary","secondary"}.Select(k=>arsenal.Properties().Where(p=>(string)p.Value["def"]["slot"]==k).Select(p=>p.Name).ToArray()).ToArray();
        player=new GameObject("Jugador").transform;player.position=start;player.gameObject.layer=8;
        body=player.gameObject.AddComponent<CharacterController>();body.radius=.28f;body.height=1.72f;
        body.center=Vector3.up*.86f;body.stepOffset=.38f;body.slopeLimit=50;body.skinWidth=.026f;
        eyes=new GameObject("Vista").transform;eyes.SetParent(player,false);eyes.localPosition=Vector3.up*1.42f;
        cam=new GameObject("Cámara").AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.027f;cam.farClipPlane=490;
        cam.transform.SetParent(eyes,false);cam.fieldOfView=68;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.gameObject.AddComponent<AudioListener>();speaker=cam.gameObject.AddComponent<AudioSource>();
        storm=cam.gameObject.AddComponent<AudioSource>();storm.clip=Clip("storm");storm.loop=true;storm.volume=.34f;
        torch=new GameObject("Linterna").AddComponent<Light>();torch.type=LightType.Spot;torch.range=38;torch.intensity=45;torch.spotAngle=42;
        torch.transform.SetParent(eyes,false);torch.enabled=false;
        flash=new GameObject("Fogonazo").transform;flash.SetParent(eyes,false);var f=flash.gameObject.AddComponent<Light>();f.range=4;f.intensity=8;f.color=new Color(1,.62f,.24f);flash.gameObject.SetActive(false);
        doors=FindObjectsByType<Hoja>(FindObjectsSortMode.None);
        player.rotation=Quaternion.Euler(0,yaw,0);
        mode=PlayerPrefs.GetInt("Modo",0);level=PlayerPrefs.GetInt("Nivel",1);
        for(int i=0;i<2;i++)selection[i]=Mathf.Clamp(PlayerPrefs.GetInt("Kit"+i),0,lists[i].Length-1);
        Weather();
    }
    public Material sky;
    ParticleSystem rain;
    void Weather(){
        RenderSettings.skybox=sky;cam.clearFlags=CameraClearFlags.Skybox;
        sky.SetFloat("_Exposure",night?.055f:raining?.52f:1.04f);
        sky.SetColor("_SkyTint",raining?new Color(.63f,.61f,.59f):Color.gray);
        if(!rain){
            rain=new GameObject("Lluvia").AddComponent<ParticleSystem>();rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            rain.transform.SetParent(player,false);rain.transform.localPosition=Vector3.up*8;
            rain.transform.localRotation=Quaternion.Euler(84,0,0);
            var main=rain.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startSpeed=18;main.startLifetime=.44f;main.startSize=.023f;
            main.maxParticles=1800;main.startColor=new Color(.76f,.82f,.92f,.39f);
            var em=rain.emission;em.rateOverTime=3200;
            var sh=rain.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(19,19,.12f);
            var rr=rain.GetComponent<ParticleSystemRenderer>();rr.sharedMaterial=smokeMat;rr.renderMode=ParticleSystemRenderMode.Stretch;rr.velocityScale=.034f;
        }
        if(raining)rain.Play();else rain.Stop();
        sun.intensity=night?.18f:raining?1.05f:1.8f;
        foreach(var light in lamps)light.enabled=night||raining;
        cam.backgroundColor=night?new Color(.05f,.075f,.14f):raining?new Color(.48f,.56f,.63f):new Color(.47f,.71f,.93f);
        RenderSettings.ambientSkyColor=cam.backgroundColor;RenderSettings.ambientEquatorColor=cam.backgroundColor*.79f;
        RenderSettings.ambientGroundColor=cam.backgroundColor*.52f;RenderSettings.fogColor=cam.backgroundColor;
        Shader.SetGlobalFloat("_TifonWet",raining?1:0);
        if(raining)storm.Play();else storm.Stop();
    }
    void Play(){
        PlayerPrefs.SetInt("Modo",mode);PlayerPrefs.SetInt("Nivel",level);
        for(int i=0;i<2;i++){PlayerPrefs.SetInt("Kit"+i,selection[i]);var id=lists[i][selection[i]];kit[i]=new Gun(id,arsenal[id]);}
        PlayerPrefs.Save();rules=document["levels"][level];points=500;plates=(int)rules["plates"][0];spares=(int)rules["plates"][1];armor=50*plates;
        if(mode==1){body.enabled=false;player.position=new Vector3(31,0,5.5f);body.enabled=true;Market();kit[1]=new Gun("m9",arsenal["m9"]);kit[0]=null;slot=1;}
        soldier=new Humano(Model("soldier",player));arms=new Humano(Model("fp_arms",eyes));
        soldier.root.gameObject.SetActive(false);
        Switch(slot);playing=true;Weather();Physics.SyncTransforms();Navigate();NextWave();
        if(!Application.isMobilePlatform)Cursor.lockState=CursorLockMode.Locked;
    }
    AudioClip Clip(string key){
        if(!audioBank.TryGetValue(key,out var clip))audioBank[key]=clip=Resources.Load<AudioClip>("Audio/"+key);
        return clip;
    }
    void Sound(string key,float vol=1){var c=Clip(key);if(c)speaker.PlayOneShot(c,vol);}
    void Message(string text){notice=text;noticeUntil=Time.time+2;}
    void Switch(int index){
        if(kit[index]==null)return;
        if(gun)Destroy(gun.gameObject);
        slot=index;burst=0;reload=0;replace=0;nextShot=Time.time+.25f;
        gun=Model(gunData.id,eyes).transform;gun.localRotation=Quaternion.Euler(0,180,0);gun.localScale=Vector3.one*gunData.scale;
        Sound("gear");
    }
    void Update(){
        ReadInput();
        if(!playing||paused||hp<=0)return;
        float dt=Time.deltaTime;
        yaw+=look.x;pitch=Mathf.Clamp(pitch-look.y,-83,83);
        player.rotation=Quaternion.Euler(0,yaw,0);
        if(pressed.Contains("Cam")){third=!third;soldier.root.gameObject.SetActive(third);arms.root.gameObject.SetActive(!third);}
        if(pressed.Contains("Luz"))torch.enabled=!torch.enabled;
        if(pressed.Contains("Mira")){sight=!sight;Sound(sight?"aim_on":"aim_off");}
        if(pressed.Contains("Correr"))sprint=!sprint;
        if(pressed.Contains("Agachar")){
            if(velocity.magnitude>3.7f&&slide<=0){slide=.85f;sliding=velocity.normalized;Sound("slide");}
            crouch=!crouch;Sound(crouch?"crouch_down":"crouch_up");
        }
        bool low=crouch||slide>0;
        if(!low&&Physics.CheckSphere(player.position+Vector3.up*1.45f,.26f,1))low=true;
        float h=low?1.36f:1.72f;
        if(body.height!=h){body.height=h;body.center=Vector3.up*(h/2);}
        var wish=player.rotation*new Vector3(move.x,0,move.y);
        bool run=(sprint||Input.GetKey(KeyCode.LeftShift))&&!sight&&!low;
        float speed=low?1.25f:run?5:2.6f;
        velocity=Vector3.MoveTowards(velocity,wish*speed,dt*18);
        if(slide>0){velocity=sliding*Mathf.Lerp(1.25f,6.4f,slide/.85f);slide-=dt;}
        if(body.isGrounded)vertical=pressed.Contains("Saltar")?3.35f:-1;
        vertical-=9.81f*dt;body.Move((velocity+Vector3.up*vertical)*dt);
        var pos=player.position;pos.x=Mathf.Clamp(pos.x,-190,190);pos.z=Mathf.Clamp(pos.z,-70,68.8f);
        if(pos!=player.position)player.position=pos;
        float dist=velocity.magnitude*dt;phase+=dist*4;step+=dist;
        if(step>.84f&&body.isGrounded){step=0;Sound((run?"run_step":raining?"step":"step_dry")+R.Range(1,5),.37f);}
        aim=Mathf.MoveTowards(aim,sight?1:0,8*dt);
        var bob=new Vector3(Mathf.Cos(phase)*.014f,Mathf.Sin(phase*2)*.013f,0)*Mathf.Min(1,velocity.magnitude);
        float lean=held.Contains("Izq")?-1:held.Contains("Der")?1:0;
        eyes.localPosition=Vector3.Lerp(eyes.localPosition,Vector3.up*(low?1.06f:1.42f)+bob+Vector3.right*(lean*.23f),dt*18);
        eyes.localRotation=Quaternion.Euler(pitch,0,-lean*13);
        var offset=third?new Vector3(.43f,.18f,-Mathf.Lerp(2.3f,1.2f,aim)):Vector3.zero;
        if(third&&Physics.Linecast(eyes.position,eyes.TransformPoint(offset),out var wall,1))
            offset=eyes.InverseTransformPoint(wall.point+wall.normal*.15f);
        cam.transform.localPosition=offset;cam.fieldOfView=Mathf.Lerp(68,gunData.zoom,aim);
        if(pressed.Contains("Cambio"))Switch(1-slot);
        if(pressed.Contains("Placa")&&spares>0&&armor<=100&&replace==0&&reload==0){replace=Time.time+1.3f;Sound("plate_in");}
        if(replace>0&&Time.time>=replace){replace=0;spares--;armor+=50;}
        if(pressed.Contains("Usar"))Interact();
        if(pressed.Contains("Frag")&&frag>0){frag--;StartCoroutine(Throw(false));}
        if(pressed.Contains("Humo")&&smoke>0){smoke--;StartCoroutine(Throw(true));}
        if(pressed.Contains("Golpe")&&Time.time>=nextShot){Sound("stab1");nextShot=Time.time+.56f;Impact(eyes.forward,2,235);}
        WeaponFrame(dt,bob);
        if(Time.time-lastHit>(float)rules["rest"])hp=Mathf.Min(100,hp+dt*(float)rules["heal"]);
        TickEnemies(dt);
    }
    void WeaponFrame(float dt,Vector3 bob){
        var g=gunData;
        if(reload>0&&Time.time>=reload){
            int take=Mathf.Min(g.reserve,g.size-g.mag);g.mag+=take;g.reserve-=take;reload=0;Sound("reload_seat");
        }
        if((pressed.Contains("Recarga")||g.mag==0)&&reload==0&&replace==0&&g.reserve>0&&g.mag<g.size){
            reload=Time.time+2;burst=0;Sound("reload_draw");
        }
        if(pressed.Contains("Fuego")&&g.fire=="burst")burst=3;
        bool trigger=burst>0||pressed.Contains("Fuego")||(held.Contains("Fuego")&&g.fire=="auto");
        if(trigger&&nextShot<=Time.time&&reload==0&&replace==0){
            nextShot=Time.time+g.interval;
            if(g.mag>0){
                g.mag--;burst=Mathf.Max(0,burst-1);kick+=.031f*g.recoil;
                Sound((g.id=="ar15"?"own_shot":"shot_"+g.id)+R.Range(1,3),.78f);
                for(int i=0;i<g.pellets;i++){
                    var off=R.insideUnitCircle*Mathf.Lerp(g.spread[0],g.spread[1],aim)*(1+velocity.magnitude*.12f);
                    var dir=cam.transform.TransformDirection(new Vector3(off.x,off.y,1)).normalized;
                    if(third&&Physics.Raycast(cam.transform.position,dir,out var goal,g.range,1|1<<9))dir=(goal.point-eyes.position).normalized;
                    Impact(dir,g.range,0);
                }
                pitch=Mathf.Max(-83,pitch-g.recoil*.74f);yaw+=R.Range(-.27f,.27f)*g.recoil;
            }else{burst=0;Sound("empty");}
        }
        float lower=reload>0?Mathf.Sin((reload-Time.time)*Mathf.PI*.5f):replace>0?1:0;
        var carry=third?new Vector3(.18f,-.19f,.43f):Vector3.Lerp(new Vector3(.185f,-.165f,g.muzzle.z<.32f?.53f:.34f),g.aim,aim);
        gun.localPosition=carry-bob*(1-aim)+new Vector3(0,-lower*.19f,-kick);
        gun.localRotation=Quaternion.Euler(-kick*110+lower*19,180,-lower*43);
        flash.localPosition=gun.localPosition+g.muzzle*g.scale;
        flash.gameObject.SetActive(kick>.019f);
        kick=Mathf.MoveTowards(kick,0,dt*.55f);
        var rig=third?soldier:arms;
        if(!third)rig.Shoulders(eyes.TransformPoint(new Vector3(0,-.22f,-.12f)));
        else rig.Walk(velocity.magnitude,phase,crouch);
        rig.Hold(eyes.TransformPoint(gun.localPosition+g.grip*g.scale),eyes.TransformPoint(gun.localPosition+g.support*g.scale));
    }
    void Impact(Vector3 dir,float distance,float melee){
        if(!Physics.Raycast(eyes.position,dir,out var h,distance,1|1<<9))return;
        if(!targets.TryGetValue(h.collider,out var foe)){Sound("impact_metal",.13f);return;}
        float height=(h.point.y-foe.t.position.y)/foe.ctrl.height;
        Damage(foe,melee>0?melee:gunData.dmg[height>.82f?1:height<.39f?2:0],height>.82f);
    }
    void Pause(bool on){
        paused=on;Time.timeScale=on?0:1;
        if(!Application.isMobilePlatform)Cursor.lockState=on?CursorLockMode.None:CursorLockMode.Locked;
        if(on)storm.Pause();else storm.UnPause();
    }
    void OnApplicationPause(bool on){if(on&&playing)Pause(true);}
    void ResetScene(){Time.timeScale=1;Cursor.lockState=CursorLockMode.None;SceneManager.LoadScene(0);}
}
