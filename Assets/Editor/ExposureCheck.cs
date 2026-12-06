using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;

namespace PulseDuel.Editor
{
    [InitializeOnLoad]
    public static class ExposureCheck
    {
        static int phase,kind;static double until;static string report="";
        static ExposureCheck(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("ExposureCheck",false)){phase=0;kind=0;until=EditorApplication.timeSinceStartup+5;EditorApplication.update+=Tick;}};}
        public static void Run(){ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene("Assets/Scenes/PulseDuel_Riftworks.unity");SessionState.SetBool("ExposureCheck",true);EditorApplication.isPlaying=true;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<until)return;
            try
            {
                Directory.CreateDirectory(".codex-checks/exposure");var game=UnityEngine.Object.FindAnyObjectByType<RoundManager>();
                if(phase==0){game.ShowWeaponSelection();game.SelectWeapon((WeaponKind)kind);game.Player.CanControl=false;game.EnemyHealth.GetComponent<EnemyAI>().CombatEnabled=false;phase=1;until=EditorApplication.timeSinceStartup+.8;return;}
                var camera=game.Player.View;var data=camera.GetUniversalAdditionalCameraData();if(!data.renderPostProcessing)throw new Exception("Post processing disabled");
                // 使用浮点 HDR 目标，保留真实 HDR -> Bloom -> ACES 链路。
                var target=new RenderTexture(1280,800,24,RenderTextureFormat.ARGBHalf);var texture=new Texture2D(1280,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1280,800),0,0);texture.Apply();
                int white=0,total=0;var pixels=texture.GetPixels32();for(int y=0;y<600;y++)for(int x=640;x<1280;x++){var c=pixels[y*1280+x];total++;if(c.r>245 && c.g>245 && c.b>245)white++;}
                float ratio=(float)white/total;report+=((WeaponKind)kind)+" HDR white coverage="+ratio+"\n";
                File.WriteAllBytes(".codex-checks/exposure/"+((WeaponKind)kind)+".png",texture.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);
                if(ratio>.18f)throw new Exception("Weapon region overexposed: "+ratio);
                if(phase==1){game.Weapon.TryShoot();phase=2;until=EditorApplication.timeSinceStartup+.02;return;}
                if(++kind<5){phase=0;until=EditorApplication.timeSinceStartup+.1;return;}
                File.WriteAllText(".codex-checks/exposure/result.txt","PASS: HDR with post-processing, idle and post-shot white coverage for five weapons.\n"+report);End(0);
            }
            catch(Exception ex){File.WriteAllText(".codex-checks/exposure/result.txt",report+ex);Debug.LogException(ex);End(1);}
        }
        static void End(int c){EditorApplication.update-=Tick;SessionState.SetBool("ExposureCheck",false);EditorApplication.Exit(c);}
    }
}



