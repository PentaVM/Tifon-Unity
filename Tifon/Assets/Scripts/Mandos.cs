using System.Collections.Generic;
using UnityEngine;
public partial class Tifon
{
    Vector2 move,look,stick;
    float unit=>Mathf.Min(Screen.safeArea.width/1520f,Screen.safeArea.height/720f);
    float width=>Screen.safeArea.width/unit;
    float height=>Screen.safeArea.height/unit;
    readonly HashSet<string> pressed=new HashSet<string>(),held=new HashSet<string>();
    readonly Dictionary<int,string> fingers=new Dictionary<int,string>();
    readonly string[] labels={"Fuego","Mira","Recarga","Cambio","Saltar","Agachar","Correr","Golpe","Frag","Humo","Usar","Placa","Luz","Cam","Izq","Der","Pausa"};
    readonly KeyCode[] keys={KeyCode.Mouse0,KeyCode.Mouse1,KeyCode.R,KeyCode.Q,KeyCode.Space,KeyCode.C,KeyCode.X,KeyCode.V,KeyCode.G,KeyCode.H,KeyCode.E,KeyCode.T,KeyCode.F,KeyCode.Tab,KeyCode.Z,KeyCode.B,KeyCode.Escape};
    readonly Vector2[] centers={new Vector2(-185,-113),new Vector2(-81,-235),new Vector2(-195,-261),new Vector2(-79,-351),new Vector2(-77,-80),new Vector2(-306,-78),new Vector2(120,-312),new Vector2(-316,-196),new Vector2(-413,-93),new Vector2(-434,-215),new Vector2(-307,-310),new Vector2(-196,-376),new Vector2(-322,-421),new Vector2(-77,213),new Vector2(81,-419),new Vector2(192,-419),new Vector2(-225,63)};
    Vector2 CenterButton(int i){Vector2 v=centers[i];return new Vector2(v.x<0?width+v.x:v.x,v.y<0?height+v.y:v.y);}
    void ReadInput(){
        pressed.Clear();held.Clear();look=Vector2.zero;move=Vector2.zero;
        if(!playing)return;
        if(!Application.isMobilePlatform){
            for(int i=0;i<labels.Length;i++){
                if(Input.GetKeyDown(keys[i]))pressed.Add(labels[i]);
                if(Input.GetKey(keys[i]))held.Add(labels[i]);
            }
            move=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0)).normalized;
            look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2;
        }else if(Input.GetKeyDown(KeyCode.Escape))pressed.Add("Pausa");
        for(int j=0;j<Input.touchCount;j++){
            Touch t=Input.GetTouch(j);
            if(t.phase==TouchPhase.Canceled||t.phase==TouchPhase.Ended){fingers.Remove(t.fingerId);continue;}
            var p=new Vector2(t.position.x-Screen.safeArea.xMin,Screen.safeArea.yMax-t.position.y)/unit;
            if(t.phase==TouchPhase.Began){
                string k=null;
                for(int i=0;i<labels.Length;i++)if(Vector2.Distance(p,CenterButton(i))<(i==0?65:49)){k=labels[i];break;}
                if(k!=null)pressed.Add(k);
                else if(p.x<width*.39f&&p.y>height*.47f){k="Move";stick=p;}
                else k="Look";
                fingers[t.fingerId]=k;
            }
            if(!fingers.TryGetValue(t.fingerId,out string key))continue;
            if(key=="Move")move=Vector2.ClampMagnitude(new Vector2(p.x-stick.x,stick.y-p.y)/89,1);
            else if(key=="Look"||key=="Fuego")look+=t.deltaPosition*(sight?.077f:.127f)/unit;
            held.Add(key);
        }
        if(pressed.Contains("Pausa")&&hp>0){Pause(!paused);fingers.Clear();}
    }
    GUIStyle label,button;
    static readonly string[] modes={"Combate","Zombis","Zombis libre"};
    void RectFill(Rect rect,Color c){
        GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,float h,string text,int size=22){
        label.fontSize=size;GUI.Label(new Rect(x,y,w,h),text,label);
    }
    void OnGUI(){
        if(label==null){
            label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            label.normal.textColor=Color.white;
            button=new GUIStyle(GUI.skin.button){fontSize=22,fontStyle=FontStyle.Bold};
        }
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.safeArea.xMin,Screen.height-Screen.safeArea.yMax,0),Quaternion.identity,Vector3.one*unit);
        float x=width*.5f,y=height*.5f;
        Color gold=new Color(.92f,.67f,.25f);
        if(!playing||paused){
            RectFill(new Rect(0,0,width,height),new Color(.022f,.044f,.065f,.78f));
            Text(x-410,35,820,67,hp<=0?"OPERACIÓN FALLIDA":paused?"PAUSA":"OPERACIÓN TIFÓN",46);
            Text(x-280,104,560,39,"PUERTO   /   "+(playing?("BAJAS  "+kills):"TERMINAL DE CONTENEDORES"),19);
            RectFill(new Rect(x-52,151,104,4),gold);
            if(playing){
                if(hp>0&&GUI.Button(new Rect(x-220,250,440,65),"CONTINUAR",button))Pause(false);
                if(GUI.Button(new Rect(x-220,340,440,65),"VOLVER AL MENÚ",button))ResetScene();
                return;
            }
            for(int i=0;i<3;i++){
                GUI.backgroundColor=mode==i?gold:Color.white;
                if(GUI.Button(new Rect(x-420+282*i,193,274,64),modes[i],button))mode=i;
            }
            GUI.backgroundColor=Color.white;
            if(GUI.Button(new Rect(x-420,275,276,58),document["levels"][level]["name"].ToString(),button))level=(level+1)%4;
            if(GUI.Button(new Rect(x-137,275,274,58),night?"Noche":"Día",button)){night=!night;Weather();}
            if(GUI.Button(new Rect(x+144,275,274,58),raining?"Tormenta":"Despejado",button)){raining=!raining;Weather();}
            for(int i=0;i<2;i++){
                float row=360+i*74;
                if(mode==1){if(i==0)Text(x-390,row,780,80,"Empiezas con M9 y 500 puntos. Compra armas en el puerto.");break;}
                if(GUI.Button(new Rect(x-420,row,80,60),"<",button))selection[i]=(selection[i]+lists[i].Length-1)%lists[i].Length;
                if(GUI.Button(new Rect(x+338,row,80,60),">",button))selection[i]=(selection[i]+1)%lists[i].Length;
                Text(x-340,row,680,60,(i==0?"PRINCIPAL   /   ":"SECUNDARIA   /   ")+(string)arsenal[lists[i][selection[i]]]["def"]["name"]);
            }
            GUI.backgroundColor=gold;
            if(GUI.Button(new Rect(x-225,542,450,76),"DESPLEGAR",button))Play();
            GUI.backgroundColor=Color.white;return;
        }
        if(Event.current.type!=EventType.Repaint)return;
        if(red>Time.time)RectFill(new Rect(0,0,width,height),new Color(.7f,.03f,0,(red-Time.time)*.68f));
        RectFill(new Rect(38,37,275,12),Color.black);RectFill(new Rect(38,37,hp*2.75f,12),Color.green);
        RectFill(new Rect(38,21,armor*275/150,8),Color.cyan);
        Text(22,57,418,40,"VIDA "+(int)hp+"   /   OLEADA "+wave+"   /   HOSTILES "+(alive+remaining),18);
        if(mode==1)Text(30,97,260,32,points+" PUNTOS");
        Text(x-230,height-94,460,32,gunData.name,18);
        Text(x-230,height-63,460,48,reload>0?"RECARGANDO":gunData.mag+" / "+gunData.reserve,32);
        if(noticeUntil>Time.time)Text(x-350,92,700,42,notice,28);
        if(between>0)Text(x-250,145,500,36,"Siguiente oleada en "+Mathf.CeilToInt(between-Time.time));
        var shop=Nearest();if(shop!=null)Text(x-315,y+93,630,35,"USAR   /   "+shop.label+"   "+shop.price);
        if(!sight||third){RectFill(new Rect(x-9,y-1,18,2),Color.white);RectFill(new Rect(x-1,y-9,2,18),Color.white);}
        else RectFill(new Rect(x-2,y-2,4,4),Color.red);
        if(Time.time<hitMark)Text(x-23,y-23,46,46,"×",36);
        Vector2 radar=new Vector2(width-103,96);
        RectFill(new Rect(radar.x-79,radar.y-79,158,158),new Color(.025f,.053f,.072f,.7f));
        foreach(var e in enemy)if(e.hp>0){
            var p=player.InverseTransformPoint(e.t.position);
            var q=radar+Vector2.ClampMagnitude(new Vector2(p.x,-p.z)*2.2f,72);
            RectFill(new Rect(q.x-3,q.y-3,7,7),gold);
        }
        RectFill(new Rect(radar.x-3,radar.y-3,6,6),Color.white);
        if(Application.isMobilePlatform){
            for(int i=0;i<labels.Length;i++){
                var c=CenterButton(i);float r=i==0?58:43;
                string txt=labels[i]+(i==8?" "+frag:i==9?" "+smoke:i==11?" "+spares:"");
                GUI.color=held.Contains(labels[i])||i==0?gold:Color.white;
                GUI.Box(new Rect(c.x-r,c.y-r,r*2,r*2),"");Text(c.x-r,c.y-r,r*2,r*2,txt,17);GUI.color=Color.white;
            }
            var a=move.sqrMagnitude>0?stick:new Vector2(180,height-145);
            GUI.Box(new Rect(a.x-95,a.y-95,190,190),"");
            RectFill(new Rect(a.x+move.x*72-22,a.y-move.y*72-22,44,44),new Color(1,1,1,.42f));
        }
    }
}
