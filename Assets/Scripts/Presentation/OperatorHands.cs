using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        public Transform FiringHand { get; private set; }
        public Transform RightForearm { get; private set; }
        public Transform LeftForearm { get; private set; }
        public Transform RightUpperArm { get; private set; }
        public Transform LeftUpperArm { get; private set; }
        Transform rightElbow,leftElbow;
        Transform handCamera;
        public Transform DrawSheath { get; private set; }
        void BuildOperatorHands(WeaponDefinition weapon)
        {
            if(!FirstPerson)return;
            handCamera=GetComponentInParent<Camera>()?.transform;
            // 旧占位不参与新模型，保留其创建流程以兼容已有枪型构建工具。
            foreach(var renderer in GetComponentsInChildren<Renderer>())
                if(renderer.name=="Firing glove" || renderer.name=="Support glove" || renderer.name=="Katana firing glove" || renderer.name=="Wrist sleeve")
                    renderer.gameObject.SetActive(false);
            var fabric=Mat("Operator sleeve fabric",new Color(.105f,.125f,.12f),.02f,.24f);
            var leather=Mat("Operator glove leather",new Color(.055f,.062f,.065f),.02f,.35f);
            var protection=Mat("Operator knuckle armor",new Color(.12f,.14f,.15f),.08f,.28f);
            if(weapon.IsMelee)
            {
                var grip=transform.Find(CompactMelee?"Dagger grip assembly":"Katana grip assembly");
                FiringHand=Hand(grip,"Firing operator hand",new Vector3(.025f,-.025f,-.035f),false,leather,protection);
                SupportHand=CompactMelee?Hand(transform,"Support operator hand",new Vector3(-.5f,.02f,-.05f),true,leather,protection):Hand(grip,"Support operator hand",new Vector3(-.025f,-.025f,-.15f),true,leather,protection);
                DrawSheath=new GameObject("Katana draw sheath").transform;DrawSheath.SetParent(grip,false);
                Part("Scabbard body",DrawSheath,new Vector3(0,CompactMelee?.005f:.025f,CompactMelee?.15f:.51f),new Vector3(.04f,CompactMelee?.065f:.085f,CompactMelee?.19f:.78f),leather);
                Part("Scabbard mouth",DrawSheath,new Vector3(0,CompactMelee?.005f:.025f,CompactMelee?.058f:.125f),new Vector3(.048f,CompactMelee?.072f:.092f,.024f),protection);
                DrawSheath.gameObject.SetActive(false);
            }
            else
            {
                Vector3 support=SupportHand!=null?SupportHand.localPosition:new Vector3(-.025f,-.07f,.14f);
                FiringHand=Hand(transform,"Firing operator hand",new Vector3(.038f,weapon.Kind==WeaponKind.Pistol?-.108f:-.12f,weapon.Kind==WeaponKind.Pistol?-.083f:-.1f),false,leather,protection);
                SupportHand=Hand(transform,"Support operator hand",support+Vector3.down*.015f+Vector3.left*.035f,true,leather,protection);
                SupportHand.localRotation=Quaternion.Euler(0,0,weapon.Kind==WeaponKind.Pistol?-15:-65);
            }
            RightForearm=Arm("Right operator forearm",fabric);
            LeftForearm=Arm("Left operator forearm",fabric);
            RightUpperArm=Arm("Right upper sleeve",fabric);LeftUpperArm=Arm("Left upper sleeve",fabric);
            rightElbow=Part("Right sleeve elbow",transform,Vector3.zero,Vector3.one*.085f,fabric,PrimitiveType.Sphere).transform;
            leftElbow=Part("Left sleeve elbow",transform,Vector3.zero,Vector3.one*.085f,fabric,PrimitiveType.Sphere).transform;
            UpdateOperatorArms();
        }
        Transform Hand(Transform parent,string label,Vector3 at,bool left,Material glove,Material plate)
        {
            var hand=new GameObject(label).transform;hand.SetParent(parent,false);hand.localPosition=at;
            float side=left?-1:1;
            Part("Gloved palm",hand,Vector3.zero,new Vector3(.052f,.085f,.085f),glove,PrimitiveType.Capsule);
            Part("Metacarpal armor",hand,new Vector3(side*.026f,0,-.004f),new Vector3(.006f,.055f,.058f),plate);
            Part("Wrist cuff",hand,new Vector3(0,-.062f,-.015f),new Vector3(.072f,.035f,.07f),glove);
            for(int i=0;i<4;i++)
            {
                float y=.031f-i*.019f;
                Part("Finger proximal "+i,hand,new Vector3(-side*.022f,y,.043f),new Vector3(.043f,.016f,.024f),glove).transform.localRotation=Quaternion.Euler(0,side*15,0);
                Part("Finger curled tip "+i,hand,new Vector3(-side*.046f,y,.021f),new Vector3(.018f,.015f,.036f),glove);
                Part("Finger knuckle "+i,hand,new Vector3(side*.029f,y,.025f),new Vector3(.009f,.014f,.018f),plate);
            }
            Part("Opposing thumb",hand,new Vector3(-side*.018f,.04f,-.013f),new Vector3(.045f,.023f,.028f),glove).transform.localRotation=Quaternion.Euler(0,0,-side*30);
            return hand;
        }
        Transform Arm(string label,Material fabric)
        {
            var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));go.layer=2;go.transform.SetParent(transform,false);
            const int sides=16,rows=8;
            var v=new Vector3[sides*rows];var triangles=new int[sides*(rows-1)*6];int k=0;
            float[] radii={.046f,.051f,.053f,.05f,.044f,.038f,.033f,.032f};
            for(int row=0;row<rows;row++) for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides,r=radii[row],t=(float)row/(rows-1);
                v[row*sides+i]=new Vector3(Mathf.Cos(a)*r+.004f*Mathf.Sin(t*Mathf.PI),t-.5f,Mathf.Sin(a)*r*.84f);
            }
            for(int row=0;row<rows-1;row++)for(int i=0;i<sides;i++)
            { int a=row*sides+i,b=row*sides+(i+1)%sides,c=a+sides,d=b+sides;triangles[k++]=a;triangles[k++]=c;triangles[k++]=b;triangles[k++]=b;triangles[k++]=c;triangles[k++]=d; }
            var mesh=new Mesh{name="Anatomical rounded sleeve",vertices=v,triangles=triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=fabric;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }
        public void UpdateOperatorArms()
        {
            if(FiringHand==null || SupportHand==null)return;
            if(CompactMelee && handCamera!=null)
            {
                var loadout=GetComponentInParent<PlayerLoadout>();float t=1;
                if(loadout!=null && loadout.IsSwitching)t=loadout.Progress<.28f?1-loadout.Progress/.28f:(loadout.Progress-.28f)/.72f;
                var guard=Vector3.Lerp(new Vector3(-.4f,-.54f,.32f),new Vector3(-.27f,-.245f,.43f),Mathf.SmoothStep(0,1,t));
                SupportHand.SetPositionAndRotation(handCamera.TransformPoint(guard),handCamera.rotation*Quaternion.Euler(0,12,-15));
            }
            AlignArm(RightForearm,RightUpperArm,rightElbow,FiringHand,new Vector3(.35f,-.43f,.13f),new Vector3(.24f,-.25f,.02f));
            AlignArm(LeftForearm,LeftUpperArm,leftElbow,SupportHand,new Vector3(-.42f,-.38f,.18f),new Vector3(-.34f,-.24f,.015f));
        }
        void AlignArm(Transform arm,Transform upper,Transform elbowJoint,Transform hand,Vector3 restElbow,Vector3 shoulder)
        {
            var wrist=transform.InverseTransformPoint(hand.TransformPoint(new Vector3(0,-.066f,-.018f)));
            // 肩膀固定在视角/身体空间，避免整个手臂随枪根一起旋转或漂走。
            if(handCamera!=null)
            {
                shoulder=transform.InverseTransformPoint(handCamera.TransformPoint(shoulder));
                restElbow=transform.InverseTransformPoint(handCamera.TransformPoint(restElbow));
            }
            // 手腕精确相接；肘部跟随手臂伸展，避免换弹时袖管像固定机械杆。
            var neutral=handCamera!=null?transform.InverseTransformPoint(handCamera.TransformPoint(new Vector3(0,-.35f,.45f))):new Vector3(0,-.18f,.02f);
            var elbow=restElbow+Vector3.ClampMagnitude(wrist-neutral,.5f)*.3f;
            if(hand==SupportHand && handCamera!=null)
            {
                var cameraElbow=handCamera.InverseTransformPoint(transform.TransformPoint(elbow));cameraElbow.x=Mathf.Min(cameraElbow.x,-.35f);
                elbow=transform.InverseTransformPoint(handCamera.TransformPoint(cameraElbow));
            }
            var delta=wrist-elbow;arm.localPosition=(wrist+elbow)*.5f;
            arm.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);arm.localScale=new Vector3(1,delta.magnitude,1);
            var upperDelta=elbow-shoulder;upper.localPosition=(elbow+shoulder)*.5f;
            upper.localRotation=Quaternion.FromToRotation(Vector3.up,upperDelta.normalized);upper.localScale=new Vector3(1.15f,upperDelta.magnitude,1.15f);
            elbowJoint.localPosition=elbow;
        }
    }
}
