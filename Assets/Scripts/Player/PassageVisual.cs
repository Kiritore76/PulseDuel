using UnityEngine;

namespace PulseDuel
{
    // 自定义极坐标 Shader 绘制椭圆旋涡，不需要贴图或第三方素材。
    public sealed class PassageVisual : MonoBehaviour
    {
        Material material;
        Mesh mesh, rimMesh;
        Material rimMaterial;
        Material glyphMaterial;
        LineRenderer[] arrows;
        public PassageDirection Mode {get;private set;}
        public int BoundarySegments => 48;
        static Vector3 Boundary(float a, float radius, float z)
        {
            float rough=1+.085f*Mathf.Sin(a*5+.7f)+.045f*Mathf.Sin(a*9+1.8f)+.025f*Mathf.Sin(a*13);
            return new Vector3(Mathf.Cos(a)*.7f*radius*rough,Mathf.Sin(a)*radius*rough,z);
        }
        public static PassageVisual Create(Transform parent, Vector3 position, Vector3 normal, bool preview = false,PassageDirection mode=PassageDirection.Through)
        {
            var go = new GameObject("Void Passage Surface");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, SurfaceRotation(normal));
            go.layer = 2;
            var visual = go.AddComponent<PassageVisual>();
            const int count=48;
            visual.mesh = new Mesh { name = "Irregular rift opening" };
            var vertices=new Vector3[count+1]; var uv=new Vector2[count+1]; var triangles=new int[count*3]; uv[0]=Vector2.one*.5f;
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count; vertices[i+1]=Boundary(a,1,0); uv[i+1]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.5f+Vector2.one*.5f;
                triangles[i*3]=0; triangles[i*3+1]=(i+1)%count+1; triangles[i*3+2]=i+1;
            }
            visual.mesh.vertices=vertices; visual.mesh.uv=uv; visual.mesh.triangles=triangles;
            visual.mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = visual.mesh;
            var shader=Resources.Load<Shader>("VoidPassage");
            if(shader==null) throw new System.InvalidOperationException("Missing Resources/VoidPassage.shader");
            visual.material = new Material(shader) { name="Rift surface (instance)" };
            var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = visual.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            visual.SetMode(mode);
            if (preview) { visual.SetPreview(true); return visual; }
            visual.BuildRim();
            var light = new GameObject("Rift Glow").AddComponent<Light>();
            light.transform.SetParent(go.transform, false); light.transform.localPosition = Vector3.forward * .3f;
            light.type = LightType.Point; light.color = new Color(.65f, .15f, 1); light.range = 3; light.intensity = 2;
            light.shadows = LightShadows.None;
            return visual;
        }
        void BuildRim()
        {
            const int count=48, rows=3;
            var v=new Vector3[count*rows]; var uv=new Vector2[v.Length]; var indices=new int[count*(rows-1)*6];
            for(int row=0;row<rows;row++) for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count;
                v[row*count+i]=Boundary(a,row==0?.91f:row==1?1.01f:1.12f,row==1?.13f:.015f);
                uv[row*count+i]=new Vector2((float)i/count,(float)row/(rows-1));
            }
            int cursor=0;
            for(int row=0;row<rows-1;row++) for(int i=0;i<count;i++)
            {
                int a=row*count+i,b=row*count+(i+1)%count,c=a+count,d=b+count;
                indices[cursor++]=a;indices[cursor++]=c;indices[cursor++]=b;
                indices[cursor++]=b;indices[cursor++]=c;indices[cursor++]=d;
            }
            rimMesh=new Mesh{name="Fractured rift lip",vertices=v,uv=uv,triangles=indices}; rimMesh.RecalculateNormals(); rimMesh.RecalculateBounds();
            var rim=new GameObject("Jagged dimensional lip",typeof(MeshFilter),typeof(MeshRenderer)); rim.layer=2; rim.transform.SetParent(transform,false);
            rim.GetComponent<MeshFilter>().sharedMesh=rimMesh;
            rimMaterial=new Material(Resources.Load<Shader>("RiftRim"));
            var r=rim.GetComponent<MeshRenderer>(); r.sharedMaterial=rimMaterial; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static Quaternion SurfaceRotation(Vector3 normal) => Quaternion.LookRotation(normal,
            Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > .95f ? Vector3.forward : Vector3.up);
        public void SetPose(Vector3 position, Vector3 normal)
        { transform.SetPositionAndRotation(position, SurfaceRotation(normal)); }
        public void SetMode(PassageDirection mode)
        {
            if(arrows!=null && Mode==mode)return;
            Mode=mode;
            bool upward=mode==PassageDirection.Up;
            material.SetColor("_Tint",upward?new Color(1,.55f,1,.95f):new Color(.6f,1,1,.95f));
            transform.localScale=upward?new Vector3(.85f,1.08f,1):Vector3.one;
            if(arrows==null)
            {
                glyphMaterial=RuntimeMaterial.Create("EnergyUnlit","Universal Render Pipeline/Unlit");arrows=new LineRenderer[2];
                for(int i=0;i<2;i++)
                {
                    var line=new GameObject("Rift form chevron").AddComponent<LineRenderer>();line.gameObject.layer=2;line.transform.SetParent(transform,false);
                    line.useWorldSpace=false;line.alignment=LineAlignment.TransformZ;line.positionCount=3;line.widthMultiplier=.032f;
                    line.numCornerVertices=2;line.numCapVertices=2;line.sharedMaterial=glyphMaterial;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;arrows[i]=line;
                }
            }
            glyphMaterial.SetColor("_BaseColor",upward?new Color(.95f,.45f,1):new Color(.1f,.85f,1));
            for(int i=0;i<2;i++)
            {
                float offset=(i-.5f)*.23f;
                arrows[i].SetPositions(upward?new[]{new Vector3(-.13f,offset-.08f,.16f),new Vector3(0,offset+.07f,.16f),new Vector3(.13f,offset-.08f,.16f)}:
                    new[]{new Vector3(offset-.08f,.13f,.16f),new Vector3(offset+.07f,0,.16f),new Vector3(offset-.08f,-.13f,.16f)});
            }
        }
        public void SetPreview(bool valid, bool throughWalls = false)
        {
            var tint=valid?(Mode==PassageDirection.Up?new Color(.8f,.4f,1,.8f):new Color(.25f,.9f,1,.8f)):new Color(1,.12f,.035f,.85f);
            material.SetColor("_Tint",tint);if(glyphMaterial!=null)glyphMaterial.SetColor("_BaseColor",tint);
            material.SetFloat("_Preview",1); material.SetFloat("_Ghost",throughWalls?1:0);
            material.SetInt("_ZTest", (int)(throughWalls?UnityEngine.Rendering.CompareFunction.Always:UnityEngine.Rendering.CompareFunction.LessEqual));
        }
        void OnDestroy()
        {
            if(glyphMaterial!=null){if(Application.isPlaying)Destroy(glyphMaterial);else DestroyImmediate(glyphMaterial);}
            if(Application.isPlaying) { if(material!=null) Destroy(material); if(mesh!=null) Destroy(mesh); }
            else { if(material!=null) DestroyImmediate(material); if(mesh!=null) DestroyImmediate(mesh); }
            if(Application.isPlaying) { if(rimMaterial!=null)Destroy(rimMaterial); if(rimMesh!=null)Destroy(rimMesh); }
            else { if(rimMaterial!=null)DestroyImmediate(rimMaterial); if(rimMesh!=null)DestroyImmediate(rimMesh); }
        }
    }
}
