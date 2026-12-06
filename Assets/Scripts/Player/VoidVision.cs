using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using System.Collections.Generic;

namespace PulseDuel
{
    [DefaultExecutionOrder(220)]
    public sealed class VoidVision : MonoBehaviour
    {
        RoundManager game;
        Material vision, purple, depth;
        readonly List<Renderer> depthProxies=new List<Renderer>();
        readonly List<Renderer> depthSources=new List<Renderer>();
        Renderer[] models;
        Material[][] originals, phased;
        Canvas overlay;
        RawImage screen;
        bool wasPhased;
        float strength;
        public float Strength => strength;
        public bool PurpleModel => wasPhased;
        public void Initialize(RoundManager manager)
        {
            game=manager;
            var view=game.Player.View;
            view.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            vision=new Material(Resources.Load<Shader>("VoidVision"));
            purple=new Material(Shader.Find("Universal Render Pipeline/Lit")) { color=new Color(.5f,.08f,.85f) };
            purple.EnableKeyword("_EMISSION"); purple.SetColor("_EmissionColor",new Color(.16f,.012f,.28f));
            depth=new Material(Resources.Load<Shader>("VoidDepth"));
            models=view.GetComponentsInChildren<Renderer>(true); originals=new Material[models.Length][]; phased=new Material[models.Length][];
            for(int i=0;i<models.Length;i++)
            {
                originals[i]=models[i].sharedMaterials; phased[i]=new Material[originals[i].Length];
                for(int j=0;j<phased[i].Length;j++)phased[i][j]=purple;
            }
            if(game.EnemyHealth!=null)AddDepthProxies(game.EnemyHealth.transform);
            var root=new GameObject("Void Outline Vision",typeof(RectTransform),typeof(Canvas)); root.transform.SetParent(transform,false);
            overlay=root.GetComponent<Canvas>(); overlay.renderMode=RenderMode.ScreenSpaceCamera;
            overlay.worldCamera=view; overlay.planeDistance=.08f; overlay.sortingOrder=10;
            var image=new GameObject("Depth Edge Screen",typeof(RectTransform),typeof(RawImage)); image.transform.SetParent(root.transform,false);
            screen=image.GetComponent<RawImage>(); screen.material=vision; screen.raycastTarget=false;
            var rect=screen.rectTransform; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero;
            overlay.enabled=false;
        }
        void AddDepthProxies(Transform actor)
        {
            // 仅在紫色视野启用。透明虚化角色也需写深度，才能形成轮廓；无碰撞、无颜色、无投影。
            foreach(var source in actor.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=source.GetComponent<MeshRenderer>(); if(renderer==null || source.sharedMesh==null)continue;
                var go=new GameObject("Void depth proxy",typeof(MeshFilter),typeof(MeshRenderer));go.layer=source.gameObject.layer;
                go.transform.SetParent(source.transform,false);go.GetComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                var proxy=go.GetComponent<MeshRenderer>(); var materials=new Material[source.sharedMesh.subMeshCount];
                for(int i=0;i<materials.Length;i++)materials[i]=depth;
                proxy.sharedMaterials=materials; proxy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                proxy.receiveShadows=false;proxy.enabled=false;depthProxies.Add(proxy);depthSources.Add(renderer);
            }
        }
        void LateUpdate()
        {
            if(game==null)return;
            bool active=game.PlayerHealth!=null && !game.PlayerHealth.IsDead &&
                (game.Passage.IsTransiting || game.Passage.IsExitPhased) &&
                (game.State==GameState.Playing || game.State==GameState.Paused);
            strength=Mathf.MoveTowards(strength,active?1:0,Time.deltaTime*10);
            vision.SetFloat("_Strength",strength); overlay.enabled=strength>.001f;
            for(int i=0;i<depthProxies.Count;i++)if(depthProxies[i]!=null)
                depthProxies[i].enabled=strength>.001f && depthSources[i]!=null && depthSources[i].enabled;
            if(active==wasPhased)return;
            wasPhased=active;
            for(int i=0;i<models.Length;i++)if(models[i]!=null)
            { models[i].SetPropertyBlock(null); models[i].sharedMaterials=active?phased[i]:originals[i]; }
        }
        void OnDisable()
        {
            if(overlay!=null)overlay.enabled=false;
            if(models!=null) for(int i=0;i<models.Length;i++) if(models[i]!=null)models[i].sharedMaterials=originals[i];
            foreach(var proxy in depthProxies)if(proxy!=null)proxy.enabled=false;
            wasPhased=false; strength=0;
        }
        void OnDestroy()
        {
            foreach(var proxy in depthProxies)if(proxy!=null)Destroy(proxy.gameObject);
            if(vision!=null)Destroy(vision); if(purple!=null)Destroy(purple);if(depth!=null)Destroy(depth);
        }
    }
}
