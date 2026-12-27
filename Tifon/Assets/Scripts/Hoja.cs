using UnityEngine;
public class Hoja:MonoBehaviour
{
    public int group;
    public float direction;
    public bool open;
    void Update(){
        transform.localRotation=Quaternion.RotateTowards(transform.localRotation,Quaternion.Euler(0,open?direction*96:0,0),155*Time.deltaTime);
    }
}
