using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public static class Patio
{
    static byte[] raw;
    static float[] Data(JToken t) {
        if(t==null)return null;
        var a=new float[(int)t[1]];
        Buffer.BlockCopy(raw,(int)t[0],a,0,a.Length*4);
        return a;
    }
    static Vector3 V(JToken t)=>new Vector3((float)t[0],(float)t[1],-(float)t[2]);
    static Color C(JToken t)=>t==null||t.Type==JTokenType.Null?Color.white:new Color((float)t[0],(float)t[1],(float)t[2]);
    static Matrix4x4 Read(float[] m,int o=0){
        var r=new Matrix4x4();
        for(int i=0;i<16;i++)r[i]=m[o+i]*((i%4==2)^(i/4==2)?-1:1);
        return r;
    }
    static Mesh LoadMesh(JToken g)
    {
        var a=g["attrs"];
        var p=Data(a["position"]["data"]);
        var n=Data(a["normal"]?["data"]);
        var uv=Data(a["uv"]?["data"]);
        var c=Data(a["color"]?["data"]);
        var part=Data(a["aPart"]?["data"]);
        int count=p.Length/3;
        var m=new Mesh{name=(string)g["id"],indexFormat=count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
        var pos=new Vector3[count];var norm=new Vector3[count];var tex=new Vector2[count];var col=new Color[count];
        for(int i=0;i<count;i++){
            pos[i]=new Vector3(p[i*3],p[i*3+1],-p[i*3+2]);
            if(n!=null)norm[i]=new Vector3(n[i*3],n[i*3+1],-n[i*3+2]);
            if(uv!=null)tex[i]=new Vector2(uv[i*2],1-uv[i*2+1]);
            if(part!=null)tex[i].x=part[i];
            int stride=c==null?0:c.Length/count,j=i*stride;
            col[i]=stride<3?Color.white:new Color(c[j],c[j+1],c[j+2],stride==4?c[j+3]:1);
        }
        var it=g["index"];int[] idx;
        if(it!=null){idx=new int[(int)it[1]];Buffer.BlockCopy(raw,(int)it[0],idx,0,idx.Length*4);}
        else idx=Enumerable.Range(0,count).ToArray();
        // The original is Three.js CCW. Mirroring Z changes it to Unity's CW.
        m.vertices=pos;m.uv=tex;m.colors=col;m.triangles=idx;
        if(n!=null)m.normals=norm;else m.RecalculateNormals();
        AssetDatabase.CreateAsset(m,"Assets/PuertoGen/"+m.name+".asset");
        return m;
    }
    static Texture2D Tex(string id)=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Yard/"+id+".png");
    static readonly Vector3[] doors={new Vector3(50.696f,0,-.845f),new Vector3(25.096f,0,-14.295f),new Vector3(37.896f,0,-28.345f)};
    public static void Create(Tifon game)
    {
        var w=JObject.Parse(File.ReadAllText("Import/world.json"));
        raw=File.ReadAllBytes("Import/world.bin");
        var geos=w["geos"].ToDictionary(g=>(string)g["id"],g=>g);
        var mesh=new Dictionary<string,Mesh>();
        var pivots=new Dictionary<int,Transform>();
        var parent=new GameObject("Puerto").transform;
        var rgb=new List<Pintura>();
        var shader=Shader.Find("Tifon/Patio");
        if(!shader)throw new InvalidOperationException("Falta shader Patio");
        int serial=0;
        foreach(var d in w["meshes"]){
            var mat=d["mats"][0];string k=(string)mat["key"],id=(string)d["geo"];
            if(k==""&&mat["uniforms"]?["uColor"]==null) continue;
            if(!mesh.TryGetValue(id,out var geo))mesh[id]=geo=LoadMesh(geos[id]);
            var material=new Material(shader){enableInstancing=true};
            int kind=k.StartsWith("tt-box")?1:k=="tt-ground"?2:k=="tt-sea"?3:k==""?4:0;
            material.SetFloat("_Kind",kind);
            var color=C(kind==4?mat["uniforms"]["uColor"]:mat["color"]);
            if(kind==4)color/=Mathf.Max(color.maxColorComponent,1);
            material.SetVector("_Tint",new Vector4(color.r,color.g,color.b,1));
            material.SetFloat("_Rough",(float?)mat["rough"]??.6f);
            material.SetFloat("_Metal",(float?)mat["metal"]??0);
            if((string)mat["map"]!=null) material.SetTexture("_MainTex",Tex((string)mat["map"]));
            if(kind==1){material.SetTexture("_MainTex",Tex("tex4"));material.SetTexture("_A",Tex("wear_a"));material.SetTexture("_B",Tex("wear_b"));}
            if(kind==2){material.SetTexture("_A",Tex("tex11"));material.SetTexture("_B",Tex("tex12"));material.SetTexture("_MainTex",Tex("tex10"));}
            AssetDatabase.CreateAsset(material,"Assets/PuertoGen/Surface"+serial+++".mat");
            var model=Read(d["matrix"].ToObject<float[]>());
            var mats=Data(d["inst"]);var cols=Data(d["icolor"]);var info=Data(d["iattrs"]?["aInfo"]?["data"]);
            for(int i=0;i<((int?)d["count"]??1);i++){
                var matrix=mats==null?model:model*Read(mats,i*16);
                var go=new GameObject(k+" "+id+" "+i);
                var t=go.transform;t.SetParent(parent,false);
                t.localPosition=matrix.GetColumn(3); t.localRotation=matrix.rotation;t.localScale=matrix.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh=geo;
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;
                if(!(bool)d["cast"])r.shadowCastingMode=ShadowCastingMode.Off;
                if(cols!=null)rgb.Add(new Pintura {render=r,paint=new Vector4(cols[i*3],cols[i*3+1],cols[i*3+2],1),info=info==null?Vector4.zero:new Vector4(info[i*4],info[i*4+1],info[i*4+2],info[i*4+3])});
                for(int j=0;j<3;j++){
                    Vector3 q=t.position-doors[j];
                    if(Mathf.Abs(q.x)>.03f||Mathf.Abs(q.y)>.01f||Mathf.Abs(Mathf.Abs(q.z)-1.2f)>.03f)continue;
                    int key=2*j+(q.z>0?1:0);
                    if(!pivots.TryGetValue(key,out var pivot)){
                        pivots[key]=pivot=new GameObject("Puerta "+j).transform;
                        pivot.SetParent(parent);pivot.position=t.position;
                        var box=pivot.gameObject.AddComponent<BoxCollider>();
                        box.center=new Vector3(0,1.29f,-Mathf.Sign(q.z)*.59f);box.size=new Vector3(.08f,2.17f,1.18f);
                        var gate=pivot.gameObject.AddComponent<Hoja>();gate.direction=Mathf.Sign(q.z);gate.group=j;
                    }
                    t.SetParent(pivot,true);
                }
            }
        }
        game.colors=rgb.ToArray();
        foreach(var s in w["solids"]){
            float h=(float)s["h"]-(float)s["y0"];if(h<=0)continue;
            var p=new Vector3((float)s["cx"],(float)s["y0"]+h/2,-(float)s["cz"]);
            if(doors.Any(q=>Mathf.Abs(q.x-p.x)<.04f&&Mathf.Abs(q.z-p.z)<.04f))continue;
            var c=new GameObject("Colisión "+(string)s["name"]).AddComponent<BoxCollider>();
            c.transform.SetParent(parent);c.transform.position=p;c.transform.rotation=Quaternion.Euler(0,-(float)s["ry"]*Mathf.Rad2Deg,0);
            c.size=new Vector3(2*(float)s["hx"],h,2*(float)s["hz"]);
        }
        var floor=parent.gameObject.AddComponent<BoxCollider>();floor.center=new Vector3(0,-.5f,0);floor.size=new Vector3(420,1,150);
        var lamps=new List<Light>();
        foreach(var d in w["lights"]){
            var type=(string)d["type"];if(type=="HemisphereLight")continue;
            var l=new GameObject(type).AddComponent<Light>();l.transform.SetParent(parent);l.transform.position=V(d["pos"]);
            l.color=C(d["color"]).gamma;
            l.range=((float?)d["distance"]??0)>0?(float)d["distance"]:100;
            if(type=="DirectionalLight"){game.sun=l;l.type=LightType.Directional;l.shadows=LightShadows.Soft;RenderSettings.sun=l;}
            else {lamps.Add(l);l.type=type=="SpotLight"?LightType.Spot:LightType.Point;l.intensity=(float)d["intensity"]/60;}
            if(type=="SpotLight"){l.spotAngle=2*(float)d["angle"]*Mathf.Rad2Deg;l.innerSpotAngle=l.spotAngle*(1-(float)d["penumbra"]);}
            if(type!="PointLight")l.transform.LookAt(V(d["target"]));
        }
        game.lamps=lamps.ToArray();game.start=V(w["spawn"]["pos"]);game.yaw=-(float)w["spawn"]["yaw"]*Mathf.Rad2Deg;
        raw=null;
    }
}
