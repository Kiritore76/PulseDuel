using UnityEngine;

namespace PulseDuel
{
    public sealed partial class EquipmentModel
    {
        void SignatureDagger()
        {
            Silhouette="Compact combat dagger";signatureMuzzle=.24f;
            var grip=new GameObject("Dagger grip assembly").transform;grip.SetParent(transform,false);
            grip.localRotation=Quaternion.Euler(-24,-12,-12);
            Hull("Compact dagger handle",grip,rubber,S(-.095f,0,.018f,.02f),S(-.075f,0,.022f,.023f),S(.025f,0,.022f,.023f),S(.042f,0,.018f,.02f));
            for(int i=0;i<6;i++)Part("Dagger grip ridge",grip,new Vector3(0,0,-.077f+i*.018f),new Vector3(.047f,.049f,.005f),body);
            Part("Dagger pommel",grip,new Vector3(0,0,-.095f),new Vector3(.044f,.047f,.016f),steel);
            Part("Dagger guard",grip,new Vector3(0,0,.046f),new Vector3(.075f,.052f,.014f),steel);
            Hull("Compact dagger blade",grip,steel,S(.058f,0,.004f,.027f),S(.12f,.002f,.004f,.027f),S(.202f,.007f,.003f,.018f),S(.24f,.009f,.0005f,.0005f));
            Hull("Dagger energy bevel",grip,energyFlow,S(.062f,-.025f,.0045f,.0013f),S(.12f,-.023f,.0045f,.0013f),S(.201f,-.01f,.0035f,.001f),S(.238f,.008f,.0006f,.0006f));
        }
    }
}
