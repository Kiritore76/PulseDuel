using System.Collections.Generic;
using UnityEngine;

namespace PulseDuel
{
    // 无外部贴图：错缝砖块的颜色与法线由同一高度场生成，UV 按米映射，避免长墙拉伸。
    public sealed class TraversalScenery : MonoBehaviour
    {
        readonly List<Object> owned=new List<Object>();
        Material brick,cap,red,blue,metal;
        public void Initialize()
        {
            brick=Material("Warm industrial brick",new Color(.7f,.6f,.5f),.03f,.26f);
            cap=Material("Stone platform coping",new Color(.32f,.36f,.38f),.08f,.36f);
            red=Material("Container burnt orange",new Color(.58f,.18f,.065f),.36f,.34f);
            blue=Material("Container petrol blue",new Color(.055f,.26f,.34f),.4f,.36f);
            metal=Material("Container frame steel",new Color(.25f,.3f,.32f),.65f,.48f);
            const int n=256;var color=new Texture2D(n,n){name="Staggered brick albedo",wrapMode=TextureWrapMode.Repeat};
            var normal=new Texture2D(n,n,TextureFormat.RGBA32,false,true){name="Brick mortar normals",wrapMode=TextureWrapMode.Repeat};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                int row=y/32,bx=(x+(row%2)*32)%64;bool mortar=bx<4 || y%32<4;
                float grain=Mathf.PerlinNoise(x*.32f,y*.32f)*.08f;
                float variation=Mathf.PerlinNoise(((x+(row%2)*32)/64)*3.71f,row*4.13f)*.2f;
                color.SetPixel(x,y,mortar?new Color(.31f,.29f,.25f):new Color(.52f+variation+grain,.23f+variation*.55f+grain,.12f+variation*.35f+grain));
                float dx=Height(x+1,y)-Height(x-1,y),dy=Height(x,y+1)-Height(x,y-1);
                var v=new Vector3(-dx*2,-dy*2,1).normalized;normal.SetPixel(x,y,new Color(v.x*.5f+.5f,v.y*.5f+.5f,v.z*.5f+.5f,1));
            }
            color.Apply();normal.Apply();owned.Add(color);owned.Add(normal);brick.SetTexture("_BaseMap",color);brick.SetTexture("_BumpMap",normal);brick.SetFloat("_BumpScale",.65f);brick.EnableKeyword("_NORMALMAP");brick.color=Color.white;
        }
        static float Height(int x,int y)
        {x=(x+256)%256;y=(y+256)%256;int bx=(x+(y/32%2)*32)%64;return bx<4 || y%32<4?0:.35f;}
        Material Material(string n,Color c,float metallic,float smooth)
        {var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n,color=c};m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);owned.Add(m);return m;}
        public GameObject Brick(Transform parent,string name,Vector3 at,Vector3 size)
        {
            var b=ArenaBuilder.Box(name,parent,at,size,brick);var f=b.GetComponent<MeshFilter>();var mesh=Instantiate(f.sharedMesh);mesh.name="Brick world metre UV";
            b.AddComponent<ClimbableSurface>().Configure(size.y);
            var vertices=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[vertices.Length];
            for(int i=0;i<uv.Length;i++)
            {var p=Vector3.Scale(vertices[i],size);var n=normals[i];uv[i]=Mathf.Abs(n.y)>.5f?new Vector2(p.x,p.z)*.5f:Mathf.Abs(n.x)>.5f?new Vector2(p.z,p.y)*.5f:new Vector2(p.x,p.y)*.5f;}
            mesh.uv=uv;mesh.RecalculateTangents();owned.Add(mesh);f.sharedMesh=mesh;
            Visual(parent,"Stone top cap",at+Vector3.up*(size.y*.5f-.025f),new Vector3(size.x+.012f,.07f,size.z+.012f),cap);return b;
        }
        public void Cargo(Transform parent,Vector3 at,Vector3 size,bool warm)
        {
            var root=new GameObject("Climbable cargo container").transform;root.SetParent(parent,false);root.localPosition=at;
            ArenaBuilder.Box("Container collision shell",root,Vector3.zero,size,warm?red:blue).AddComponent<ClimbableSurface>().Configure(size.y);
            for(int side=-1;side<=1;side+=2)
            {
                for(float x=-size.x*.5f+.35f;x<size.x*.5f;x+=.65f)
                    Visual(root,"Corrugated container rib",new Vector3(x,0,side*(size.z*.5f+.025f)),new Vector3(.075f,size.y-.18f,.05f),warm?red:blue);
                for(int top=-1;top<=1;top+=2)
                    Visual(root,"Container long frame",new Vector3(0,top*(size.y*.5f-.07f),side*(size.z*.5f+.03f)),new Vector3(size.x,.14f,.09f),metal);
                Visual(root,"Door end frame",new Vector3(side*(size.x*.5f+.025f),0,0),new Vector3(.05f,size.y-.08f,size.z-.08f),metal);
                for(int half=-1;half<=1;half+=2)
                {
                    Visual(root,"Container door",new Vector3(side*(size.x*.5f+.06f),0,half*size.z*.245f),new Vector3(.04f,size.y-.32f,size.z*.47f),warm?red:blue);
                    Visual(root,"Container locking rod",new Vector3(side*(size.x*.5f+.095f),0,half*size.z*.31f),new Vector3(.055f,size.y-.4f,.055f),metal);
                }
            }
        }
        static void Visual(Transform root,string name,Vector3 at,Vector3 size,Material material)
        {ArenaBuilder.Box(name,root,at,size,material).GetComponent<Collider>().enabled=false;}
        void OnDestroy(){if(!Application.isPlaying)return;foreach(var o in owned)if(o!=null)Destroy(o);}
    }
}
