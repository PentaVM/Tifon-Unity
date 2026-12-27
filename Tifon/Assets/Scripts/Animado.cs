using UnityEngine;
using Newtonsoft.Json.Linq;
public class Animado:MonoBehaviour
{
    [HideInInspector]public string clips;
    JObject frames;
    Renderer[] rend;
    MaterialPropertyBlock block;
    string current;
    float start,first,length;
    bool loop;
    void Awake(){
        frames=JObject.Parse(clips);
        rend=GetComponentsInChildren<Renderer>();
        block=new MaterialPropertyBlock();
    }
    public void Pose(string name,float speed){
        if(current!=name){
            var v=frames[name]??frames["stand"];
            first=(float)v[0];length=(float)v[1];loop=(bool)v[2];
            start=Time.time;current=name;
        }
        float u=(Time.time-start)*30*speed;
        block.SetFloat("_Row",first+(loop?u%length:Mathf.Min(u,length-1)));
        foreach(var r in rend)r.SetPropertyBlock(block);
    }
}
