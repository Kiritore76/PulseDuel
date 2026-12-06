using UnityEngine;
using UnityEngine.UI;

namespace PulseDuel
{
    public sealed class ApplicationMenu : MonoBehaviour
    {
        RoundManager game;GameObject root,normal,confirm;Text displayText;Font font;bool frontOpen;
        public bool QuitConfirmationVisible { get; private set; }
        public bool Visible => game!=null && (game.State==GameState.Paused || frontOpen || QuitConfirmationVisible);
        public void Initialize(RoundManager manager)
        {
            game=manager;ApplicationDisplay.Initialize();font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root=new GameObject("Application Pause Menu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);
            var shade=new GameObject("Menu Backdrop",typeof(RectTransform),typeof(Image));shade.transform.SetParent(root.transform,false);
            var r=shade.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            shade.GetComponent<Image>().color=new Color(.012f,.023f,.035f,.95f);
            normal=Panel("Pause Actions");Label(normal.transform,"PAUSED / PULSE DUEL",180,31);
            Button(normal.transform,"Resume","RESUME",100,Resume);
            displayText=Button(normal.transform,"Fullscreen","FULLSCREEN",35,ApplicationDisplay.Toggle);
            Button(normal.transform,"Weapon Selection","CHOOSE WEAPON",-30,()=>{frontOpen=false;game.ShowWeaponSelection();});
            Button(normal.transform,"Quit","EXIT GAME",-95,RequestQuit);
            Label(normal.transform,"ESC RETURN     F11 FULLSCREEN",-180,17);
            confirm=Panel("Confirm Exit");Label(confirm.transform,"EXIT PULSE DUEL?",120,32);
            Label(confirm.transform,"The current round will end.",-5,20);
            Button(confirm.transform,"Confirm Quit","EXIT GAME",-80,ConfirmQuit);
            Button(confirm.transform,"Cancel Quit","CANCEL",-145,()=>QuitConfirmationVisible=false);
            root.SetActive(false);
        }
        GameObject Panel(string name){var p=new GameObject(name,typeof(RectTransform));p.transform.SetParent(root.transform,false);var r=p.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(640,500);return p;}
        Text Label(Transform parent,string value,float y,int size)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var text=go.GetComponent<Text>();text.font=font;text.text=value;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;
            var r=text.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(0,y);r.sizeDelta=new Vector2(600,55);return text;
        }
        Text Button(Transform parent,string name,string value,float y,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(0,y);r.sizeDelta=new Vector2(380,52);
            go.GetComponent<Image>().color=new Color(.09f,.19f,.24f);go.GetComponent<Button>().onClick.AddListener(action);
            return Label(go.transform,value,0,22);
        }
        void LateUpdate()
        {
            if(root==null)return;root.SetActive(Visible);
            if(!Visible)return;normal.SetActive(!QuitConfirmationVisible);confirm.SetActive(QuitConfirmationVisible);
            displayText.text="FULLSCREEN: "+(ApplicationDisplay.IsFullscreen?"ON":"OFF")+" / F11";
        }
        public void HandleEscape()
        {
            if(QuitConfirmationVisible){QuitConfirmationVisible=false;return;}
            if(game.State==GameState.Playing || game.State==GameState.Paused)game.TogglePause();else frontOpen=!frontOpen;
        }
        public void Resume(){frontOpen=false;QuitConfirmationVisible=false;if(game.State==GameState.Paused)game.TogglePause();}
        public void RequestQuit(){QuitConfirmationVisible=true;}
        public void ConfirmQuit(){Application.Quit();}
    }
}
