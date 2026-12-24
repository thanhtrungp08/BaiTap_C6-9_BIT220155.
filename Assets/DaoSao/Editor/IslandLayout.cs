using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DaoSao.EditorTools
{
    public static partial class IslandBuilder
    {
        static readonly Color Ink = new Color32(21,31,61,255);
        static readonly Color Navy = new Color32(34,51,85,255);
        static readonly Color Water = new Color32(46,74,110,255);
        static readonly Color Mint = new Color32(99,238,201,255);
        static readonly Color Gold = new Color32(255,209,90,255);
        static readonly Color Pale = new Color32(187,219,232,255);
        static readonly Color Snow = new Color32(255,251,231,255);
        static readonly Vector2 TopLeft = new Vector2(0,1);
        static readonly Vector2 Top = new Vector2(.5f,1);
        static readonly Vector2 TopRight = new Vector2(1,1);
        static readonly Vector2 Bottom = new Vector2(.5f,0);
        static readonly Vector2 Mid = new Vector2(.5f,.5f);
        static Font font;
        static RectTransform StartScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(IslandView));
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0,0,-10);
            var lens = cam.GetComponent<Camera>();
            ConfigureCamera(lens);
            lens.orthographic = true;
            lens.orthographicSize = 5.625f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color32(24,88,134,255);
            Draw("Island",Art("Island"),-20);
            var events = new GameObject("EventSystem",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
            var ui = new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = ui.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280,720);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            font = Asset<Font>(Root+"Fonts/DejaVuSans-Bold.ttf");
            return (RectTransform)ui.transform;
        }
        static RectTransform RectUI(Transform parent,string name,float x,float y,float w,float h,Vector2? anchor=null)
        {
            var rt = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.SetParent(parent,false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor ?? Mid;
            rt.sizeDelta = new Vector2(w,h);
            rt.anchoredPosition = new Vector2(x,y);
            return rt;
        }
        static Image Panel(Transform parent,string name,float x,float y,float w,float h,Color color,
            Vector2? anchor=null,string sprite="Box")
        {
            var img = RectUI(parent,name,x,y,w,h,anchor).gameObject.AddComponent<Image>();
            img.sprite = Art(sprite);
            img.type = sprite=="Box" ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1.5f;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
        static RectTransform Veil(Transform parent,string name,float opacity)
        {
            var img = Panel(parent,name,0,0,0,0,new Color(.025f,.07f,.18f,opacity),null,"Square");
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
        static Text Label(Transform parent,string name,string value,float x,float y,float w,float h,
            int size,Color color,Vector2? anchor=null)
        {
            var label = RectUI(parent,name,x,y,w,h,anchor).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(size,13);
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }
        static Button ActionButton(Transform parent,string name,string title,float x,float y,float w,
            Color surface,Color text,Vector2? anchor=null)
        {
            var img = Panel(parent,name,x,y,w,54,surface,anchor);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f,1.15f,1.15f);
            colors.pressedColor = new Color(.72f,.85f,.91f);
            colors.disabledColor = new Color(.5f,.55f,.6f,.65f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(img.transform,"Label",title,0,1,w-12,45,21,text);
            return button;
        }
        static void MakeMenu()
        {
            var canvas = StartScene();
            var menu = new GameObject("MenuScreen",typeof(AudioSource)).AddComponent<MenuScreen>();
            menu.sample = Clip("Catch");
            var bg = Veil(canvas,"Menu backdrop",.65f);
            var logo = Label(bg,"Title","ĐẢO SAO",0,244,500,121,83,Gold);
            var outline = logo.gameObject.AddComponent<Shadow>();
            outline.effectDistance = new Vector2(0,-5);
            outline.effectColor = Ink;
            Panel(bg,"Star L",-258,244,68,68,Color.white,null,"Star");
            Panel(bg,"Star R",258,244,68,68,Color.white,null,"Star");
            Label(bg,"Goal","Giúp cáo nhặt đủ 12 sao trước khi hết giờ!",0,169,820,42,23,Snow);
            var left = Panel(bg,"Actions",-174,-55,402,374,Ink).rectTransform;
            menu.play = ActionButton(left,"Play","Chơi mới",0,126,338,Gold,Ink);
            menu.resume = ActionButton(left,"Continue","Chơi tiếp",0,58,338,Mint,Ink);
            menu.notice = Label(left,"Save status","Chưa có ván đã lưu",0,7,364,36,16,Pale);
            menu.volume = ActionButton(left,"Volume","Âm thanh    70%",0,-49,338,Water,Snow);
            menu.volumeLabel = menu.volume.GetComponentInChildren<Text>();
            menu.quit = ActionButton(left,"Quit","Thoát",0,-117,338,Navy,Snow);
            var right = Panel(bg,"Scores",217,-55,318,374,Ink).rectTransform;
            Label(right,"Heading","TOP 5",0,145,260,58,32,Mint);
            menu.rows = new Text[5];
            for(int i=0;i<5;i++)
            {
                var row = Panel(right,"Rank "+(i+1),0,92-40*i,250,36,i%2==0?Navy:Ink).rectTransform;
                menu.rows[i] = Label(row,"Points","0"+(i+1)+"          —",0,0,224,34,19,i==0?Gold:Snow);
            }
            menu.best = Label(right,"Best","KỶ LỤC     0",0,-116,295,33,19,Gold);
            menu.last = Label(right,"Last","12 sao   /   60 giây",0,-150,290,33,17,Pale);
            Label(bg,"Controls","WASD hoặc phím mũi tên để di chuyển     •     Esc để tạm dừng",0,-288,1024,48,19,Snow);
            if (!EditorSceneManager.SaveScene(canvas.gameObject.scene,PathMenu)) throw new System.IO.IOException(PathMenu);
        }

        static void MakeGame(Sprite first)
        {
            var canvas = StartScene();
            var screen = new GameObject("GameScreen",typeof(AudioSource)).AddComponent<GameScreen>();
            screen.pickup = Clip("Catch"); screen.hurt = Clip("Hurt"); screen.victory = Clip("Win");
            screen.spawner = new GameObject("Spawner").AddComponent<Spawner>();
            screen.spawner.Setup(Prefab("Star"),Prefab("Enemy"),Prefab("EnemyFast"));
            var fox = Draw("Fox",first,20);
            Animate(fox,"Fox");
            fox.transform.position = Vector3.down*.5f;
            var shade = Draw("Shadow",Art("Shade"),2,fox.transform);
            shade.transform.localPosition = Vector3.up*.06f;
            screen.fox = fox.AddComponent<Fox>();
            screen.fox.step = Clip("Step");
            var score = Panel(canvas,"Score panel",22,-16,245,63,Ink,TopLeft).rectTransform;
            Panel(score,"Star",-86,0,43,43,Color.white,null,"Star");
            screen.score = Label(score,"Score","0 / 12    •    0 đ",24,0,185,45,21,Gold);
            var clock = Panel(canvas,"Clock",0,-16,158,63,Ink,Top).rectTransform;
            screen.timer = Label(clock,"Time","01 : 00",0,0,144,50,28,Snow);
            var hp = Panel(canvas,"Health",-195,-16,188,63,Ink,TopRight).rectTransform;
            screen.health = Label(hp,"Health text","MÁU     3 / 3",0,11,168,31,18,Snow);
            var track = Panel(hp,"Track",0,-13,145,12,Water,null,"Square").rectTransform;
            screen.bar = Panel(track,"Health fill",0,0,145,12,Mint,null,"Square");
            screen.bar.type = Image.Type.Filled;
            screen.bar.fillMethod = Image.FillMethod.Horizontal;
            screen.bar.fillOrigin = (int)Image.OriginHorizontal.Left;
            screen.pause = ActionButton(canvas,"Pause","Tạm dừng",-22,-20,157,Navy,Snow,TopRight);
            var help = Panel(canvas,"Controls",0,7,625,38,Ink,Bottom).rectTransform;
            Label(help,"Hint","WASD  /  Mũi tên     •     Esc  Tạm dừng, lưu hoặc tải ván",0,0,592,31,17,Pale);
            screen.toast = Label(canvas,"Feedback","",0,48,612,44,23,Gold,Bottom);
            var edge = screen.toast.gameObject.AddComponent<Outline>();
            edge.effectColor = Ink; edge.effectDistance = new Vector2(2,-2);

            var modal = Veil(canvas,"Pause and Results",.74f);
            screen.modal = modal.gameObject;
            var card = Panel(modal,"Card",0,0,516,514,Ink).rectTransform;
            screen.heading = Label(card,"Title","Tạm dừng",0,185,480,75,43,Gold);
            screen.detail = Label(card,"Details","",0,129,476,48,20,Snow);
            screen.resume = ActionButton(card,"Resume","Tiếp tục",0,62,416,Mint,Ink);
            screen.save = ActionButton(card,"Save","Lưu ván",-108,-7,200,Water,Snow);
            screen.load = ActionButton(card,"Load","Tải lại",108,-7,200,Water,Snow);
            screen.retry = ActionButton(card,"Restart","Chơi lại",0,-76,416,Gold,Ink);
            screen.home = ActionButton(card,"Menu","Về menu",0,-145,416,Navy,Snow);
            screen.feedback = Label(card,"Status","",0,-208,474,40,17,Pale);
            modal.gameObject.SetActive(false);
            if (!EditorSceneManager.SaveScene(canvas.gameObject.scene,PathGame)) throw new System.IO.IOException(PathGame);
        }
    }
}
