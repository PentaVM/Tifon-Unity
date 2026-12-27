using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
public static class HordaImport
{
    static Vector4 Bytes(BinaryReader f,float k)=>new Vector4(f.ReadByte()*k,f.ReadByte()*k,f.ReadByte()*k,f.ReadByte()*k);
    static Vector3 V(BinaryReader f)=>new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
    public static void Create()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Horda"))AssetDatabase.CreateFolder("Assets/Resources","Horda");
        foreach(var file in Directory.GetFiles("Import","*.vat")){
            using var f=new BinaryReader(File.OpenRead(file));
            string name=Path.GetFileNameWithoutExtension(file),dir="Assets/PuertoGen/"+name;
            var root=new GameObject(name);
            root.AddComponent<Animado>().clips=Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32()));
            int width=f.ReadInt32(),height=f.ReadInt32();
            var poses=new Texture2D(width,height,TextureFormat.RGBAHalf,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            poses.LoadRawTextureData(f.ReadBytes(width*height*8));poses.Apply(false,true);
            AssetDatabase.CreateAsset(poses,dir+"Anim.asset");
            int count=f.ReadInt32();
            for(int s=0;s<count;s++){
                int n=f.ReadInt32();
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
                var p=new Vector3[n];var normal=new Vector3[n];var t=new Vector4[n];var u=new Vector2[n];
                var bone=new Vector4[n];var weight=new Vector4[n];var layer=new int[n];
                for(int i=0;i<n;i++)p[i]=V(f);
                for(int i=0;i<n;i++)normal[i]=V(f);
                for(int i=0;i<n;i++){var v=V(f);t[i]=new Vector4(v.x,v.y,v.z,f.ReadSingle());}
                for(int i=0;i<n;i++)u[i]=new Vector2(f.ReadSingle(),1-f.ReadSingle());
                for(int i=0;i<n;i++)bone[i]=Bytes(f,1);
                for(int i=0;i<n;i++)weight[i]=Bytes(f,1f/255);
                for(int i=0;i<n;i++)layer[i]=(int)Bytes(f,1).x;
                var tris=new Dictionary<int,List<int>>();
                int len=f.ReadInt32();
                for(int i=0;i<len;i+=3){
                    int a=f.ReadInt32(),b=f.ReadInt32(),c=f.ReadInt32();
                    if(!tris.TryGetValue(layer[a],out var list))tris[layer[a]]=list=new List<int>();
                    list.Add(a);list.Add(c);list.Add(b);
                }
                mesh.vertices=p;mesh.normals=normal;mesh.tangents=t;mesh.uv=u;mesh.SetUVs(1,bone);mesh.SetUVs(2,weight);
                mesh.subMeshCount=tris.Count;
                var materials=new List<Material>();
                foreach(var pair in tris){
                    mesh.SetTriangles(pair.Value,materials.Count,false);
                    var mat=new Material(Shader.Find("Tifon/Horda")){enableInstancing=true};
                    mat.SetTexture("_Poses",poses);
                    mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Skins/albedo"+pair.Key+".png"));
                    mat.SetTexture("_Normal",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Skins/normal"+pair.Key+".png"));
                    mat.SetFloat("_Cutoff",s==0?0:.4f);
                    AssetDatabase.CreateAsset(mat,dir+"_"+s+"_"+pair.Key+".mat");
                    materials.Add(mat);
                }
                mesh.bounds=new Bounds(Vector3.up,new Vector3(4,4,4));
                AssetDatabase.CreateAsset(mesh,dir+s+".asset");
                var child=new GameObject("Cuerpo"+s);child.transform.SetParent(root.transform,false);
                child.AddComponent<MeshFilter>().sharedMesh=mesh;
                child.AddComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
            }
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Horda/"+name+".prefab");
            Object.DestroyImmediate(root);
        }
    }
}
