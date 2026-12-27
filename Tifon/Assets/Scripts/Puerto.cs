using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
public partial class Tifon
{
    class Shop {public string item,label;public Vector3 pos;public GameObject obj;public int price;}
    readonly List<Shop> shops=new List<Shop>();
    public Material gateMat;
    GameObject Block(Vector3 position,Vector3 size,Quaternion angle){
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.transform.SetPositionAndRotation(position,angle);
        obj.transform.localScale=size;
        obj.GetComponent<MeshRenderer>().sharedMaterial=gateMat;
        return obj;
    }
    void Market(){
        foreach(var wall in document["walls"]){
            Vector3 a=new Vector3((float)wall[0],0,(float)wall[1]),b=new Vector3((float)wall[2],0,(float)wall[3]);
            var dir=(b-a).normalized;
            Quaternion rot=Quaternion.LookRotation(dir);
            float length=Vector3.Distance(a,b),from=0;
            void Panel(float x,float z,JToken hole){
                if(z-x<.02f)return;
                var mid=a+dir*((x+z)*.5f);
                var obj=Block(mid+Vector3.up*1.16f,new Vector3(.11f,2.32f,z-x),rot);
                if(hole!=null){
                    shops.Add(new Shop {item="gate",pos=mid,label="Abrir "+(string)hole[4],obj=obj,price=(int)hole[2]});
                    for(int j=0;j<5;j++)Block(mid+dir*((j-2)*.39f)+Vector3.up*1.14f,new Vector3(.19f,2.28f,.05f),rot).transform.SetParent(obj.transform,true);
                }
            }
            foreach(var cut in wall[4]){
                if((string)cut[0]!="g")continue;
                float at=(float)cut[1];Panel(from,at-1.12f,null);Panel(at-1.12f,at+1.12f,cut);from=at+1.12f;
            }
            Panel(from,length,null);
        }
        foreach(var s in document["guns"]){
            string item=(string)s[0];var p=new Vector3((float)s[1],0,(float)s[2]);
            var dir=new Vector3((float)s[3],0,(float)s[4]);
            if(Physics.Raycast(p+Vector3.up,dir,out var hit,5,1))p=hit.point-dir*.16f-Vector3.up;
            var board=Block(p+Vector3.up*1.2f,new Vector3(1.28f,.56f,.075f),Quaternion.LookRotation(dir));
            board.GetComponent<Collider>().enabled=false;
            shops.Add(new Shop{pos=p,item=item,price=(int)s[5],obj=board,label=(string)arsenal[item]["def"]["name"]});
        }
        var chest=new Vector3(5.88f,0,-8);
        shops.Add(new Shop{pos=chest,item="ammo",price=750,label="Munición",obj=Block(chest+Vector3.up*.38f,new Vector3(.68f,.76f,1.05f),Quaternion.identity)});
    }
    Shop Nearest(){
        float best=2.7f;Shop match=null;
        foreach(var shop in shops){
            float d=Vector3.Distance(player.position,shop.pos);if(d>=best)continue;
            best=d;match=shop;
        }
        return match;
    }
    void Interact(){
        var near=Nearest();
        if(near!=null){
            if(near.price>points){Message("Necesitas "+near.price);return;}
            points-=near.price;Sound("buy");
            if(near.item=="gate"){
                near.obj.SetActive(false);shops.Remove(near);Physics.SyncTransforms();Navigate();Sound("unlock");
            }else if(near.item=="ammo"){
                foreach(var g in kit)if(g!=null)g.reserve=(int)arsenal[g.id]["def"]["reserve"];
            }else{
                int i=(string)arsenal[near.item]["def"]["slot"]=="primary"?0:1;
                kit[i]=new Gun(near.item,arsenal[near.item]);Switch(i);
            }
            return;
        }
        foreach(var d in doors)if(Vector3.Distance(player.position,d.transform.position)<2.65f){
            bool open=!d.open;foreach(var door in doors)if(d.group==door.group)door.open=open;
            Sound(open?"door_open":"door_close");return;
        }
    }
}
