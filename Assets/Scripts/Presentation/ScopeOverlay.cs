using UnityEngine;
using UnityEngine.UI;

namespace PulseDuel
{
    // 圆形镜片按实际屏幕比例生成，中心与摄像机射线严格重合。
    public sealed class ScopeOverlay : MonoBehaviour
    {
        Texture2D texture;
        RawImage image;
        int width, height;
        void Awake()
        {
            foreach(Transform child in transform) child.gameObject.SetActive(false);
            var go=new GameObject("Precision optic",typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(transform,false); image=go.GetComponent<RawImage>(); image.raycastTarget=false;
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        void OnEnable() { Canvas.willRenderCanvases += Refresh; }
        void OnDisable() { Canvas.willRenderCanvases -= Refresh; }
        void Update() => Refresh();
        void Refresh()
        {
            var bounds=GetComponent<RectTransform>().rect;
            int actualWidth=Mathf.RoundToInt(bounds.width), actualHeight=Mathf.RoundToInt(bounds.height);
            if(image==null || actualWidth<=0 || actualHeight<=0 || width==actualWidth && height==actualHeight) return;
            width=actualWidth; height=actualHeight;
            if(texture!=null) Destroy(texture);
            const int h=768; int w=Mathf.Clamp(Mathf.RoundToInt(h*(float)width/Mathf.Max(1,height)),256,4096);
            texture=new Texture2D(w,h,TextureFormat.RGBA32,false); var pixels=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                float dx=x-w*.5f, dy=y-h*.5f, r=Mathf.Sqrt(dx*dx+dy*dy), radius=h*.445f;
                Color c=new Color(.02f,.09f,.12f,.025f);
                if(r>radius) c=new Color(.005f,.009f,.015f,1);
                else if(r>radius-7) c=new Color(.12f,.21f,.24f,.95f);
                else if(r>radius-20) c=new Color(0,0,0,Mathf.InverseLerp(radius-20,radius-7,r)*.6f);
                else if((Mathf.Abs(dx)<.8f && Mathf.Abs(dy)>5) || (Mathf.Abs(dy)<.8f && Mathf.Abs(dx)>5)) c=new Color(0,0,0,.95f);
                if(r<2) c=new Color(.9f,.17f,.045f,1);
                for(int tick=1;tick<=5;tick++)
                    if(Mathf.Abs(Mathf.Abs(dx)-tick*38)<.8f && Mathf.Abs(dy)<(tick%2==0?8:5) ||
                       Mathf.Abs(Mathf.Abs(dy)-tick*38)<.8f && Mathf.Abs(dx)<(tick%2==0?8:5)) c=new Color(0,0,0,.9f);
                pixels[y*w+x]=c;
            }
            texture.SetPixels(pixels); texture.Apply(false,true); image.texture=texture;
        }
        void OnDestroy() { if(texture!=null) Destroy(texture); }
    }
}
