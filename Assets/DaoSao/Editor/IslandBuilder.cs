using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DaoSao.EditorTools
{
    public static partial class IslandBuilder
    {
        const string Root = "Assets/DaoSao/";
        const string Output = Root+"Generated/";
        const string Sheet = Root+"Art/Fox.png";
        const string PathMenu = Output+"Scenes/Menu.unity";
        const string PathGame = Output+"Scenes/Game.unity";
        const string ToolsPath = "Tools/Đảo Sao/";
        static T Asset<T>(string path) where T:Object
        {
            T result = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!result) throw new InvalidOperationException("Thiếu tài nguyên: "+path);
            return result;
        }
        static Sprite Art(string name) => Asset<Sprite>(Root+"Art/"+name+".png");
        static AudioClip Clip(string name) => Asset<AudioClip>(Root+"Audio/"+name+".wav");
        static GameObject Prefab(string name) => Asset<GameObject>(Output+"Prefabs/"+name+".prefab");

        // A1. Dùng chung dữ liệu với Sprite Editor. Giữ ID khi đã cắt đúng bằng tay.
        static void Import(string name, bool sheet = false)
        {
            string path = Root+"Art/"+name+".png";
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            if (t == null) throw new FileNotFoundException(path);
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = sheet ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            t.spritePixelsPerUnit = 32;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.alphaIsTransparency = true;
            t.filterMode = FilterMode.Point;
            t.mipmapEnabled = false;
            t.wrapMode = TextureWrapMode.Clamp;
            if (name == "Box") t.spriteBorder = new Vector4(6,6,6,6);
            t.SaveAndReimport();
            if (!sheet) return;
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(AssetImporter.GetAtPath(path));
            dp.InitSpriteEditorDataProvider();
            var old = dp.GetSpriteRects();
            var rects = new List<SpriteRect>();
            for (int i=0;i<8;i++)
            {
                var r = new Rect(32*i,0,32,32);
                var existing = old.FirstOrDefault(s=>s.rect == r);
                var cell = existing ?? new SpriteRect {
                    name = "Fox_"+i, rect = r, spriteID = GUID.Generate()
                };
                cell.alignment = SpriteAlignment.BottomCenter;
                cell.pivot = new Vector2(.5f,0);
                rects.Add(cell);
            }
            dp.SetSpriteRects(rects.ToArray());
            var pairs = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            pairs.SetNameFileIdPairs(rects.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)).ToList());
            dp.Apply();
            AssetImporter.GetAtPath(path).SaveAndReimport();
        }
        static Sprite[] Frames()
        {
            var frames = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().OrderBy(s=>s.rect.x).ToArray();
            if (frames.Length != 8) throw new InvalidOperationException("Fox.png cần đúng 8 khung.");
            return frames;
        }
        static AnimationClip SpriteClip(string name,Sprite[] sprites,int first,int fps)
        {
            var clip = new AnimationClip { name = name, frameRate = fps };
            var binding = EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite");
            var keys = new ObjectReferenceKeyframe[5];
            for(int i=0;i<5;i++)
                keys[i] = new ObjectReferenceKeyframe { time = (float)i/fps, value = sprites[first+i%4] };
            AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);
            if (name=="Run")
                AnimationUtility.SetAnimationEvents(clip,new[] {
                    new AnimationEvent { time = 1f/fps, functionName = "Footstep" },
                    new AnimationEvent { time = 3f/fps, functionName = "Footstep" }
                });
            return SaveClip(clip);
        }
        static AnimationClip SaveClip(AnimationClip clip)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,Output+"Animation/"+clip.name+".anim");
            return clip;
        }
        static AnimatorController NewController(string name) =>
            AnimatorController.CreateAnimatorControllerAtPath(Output+"Animation/"+name+".controller");
        static void Link(AnimatorState a, AnimatorState b, AnimatorConditionMode mode)
        {
            var t = a.AddTransition(b);
            t.hasExitTime = false;
            t.duration = 0;
            t.AddCondition(mode,0,"Running");
        }
        static void Animations(Sprite[] frames)
        {
            var fox = NewController("Fox");
            fox.AddParameter("Running",AnimatorControllerParameterType.Bool);
            var sm = fox.layers[0].stateMachine;
            var idle = sm.AddState("Idle",new Vector3(300,100,0));
            idle.motion = SpriteClip("Idle",frames,0,4);
            var run = sm.AddState("Run",new Vector3(580,100,0));
            run.motion = SpriteClip("Run",frames,4,10);
            sm.defaultState = idle;
            Link(idle,run,AnimatorConditionMode.If);
            Link(run,idle,AnimatorConditionMode.IfNot);

            // A3. Bản mẫu có sẵn. Thực hành Record trên con Visual trong Star.prefab.
            var bob = new AnimationClip { name = "StarBob",frameRate = 30 };
            AnimationUtility.SetEditorCurve(bob,EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalPosition.y"),
                new AnimationCurve(new Keyframe(0,0),new Keyframe(.5f,.16f),new Keyframe(1,0)));
            var star = NewController("Star");
            var starSM = star.layers[0].stateMachine;
            var state = starSM.AddState("StarBob");
            state.motion = SaveClip(bob);
            starSM.defaultState = state;
            AssetDatabase.SaveAssets();
        }
        static GameObject Draw(string name,Sprite sprite,int order,Transform parent=null)
        {
            var obj = new GameObject(name,typeof(SpriteRenderer));
            if (parent) obj.transform.SetParent(parent,false);
            var render = obj.GetComponent<SpriteRenderer>();
            render.sprite = sprite;
            render.sharedMaterial = Asset<Material>(UnlitPath);
            render.sortingOrder = order;
            return obj;
        }
        static void Animate(GameObject obj,string name)
        {
            obj.AddComponent<Animator>().runtimeAnimatorController =
                Asset<AnimatorController>(Output+"Animation/"+name+".controller");
        }
        static void StorePrefab(GameObject obj, string name)
        {
            var asset = PrefabUtility.SaveAsPrefabAsset(obj,Output+"Prefabs/"+name+".prefab");
            if (!asset) throw new InvalidOperationException("Lỗi tạo "+name);
            Object.DestroyImmediate(obj);
        }
        static void Prefabs()
        {
            var star = new GameObject("Star");
            var child = Draw("Visual",Art("Star"),5,star.transform);
            Animate(child,"Star");
            var shadow = Draw("Shadow",Art("Shade"),1,star.transform);
            shadow.transform.localPosition = Vector3.down*.34f;
            shadow.transform.localScale = Vector3.one*.6f;
            StorePrefab(star,"Star");
            var enemy = Draw("Enemy",Art("Slime"),10);
            enemy.AddComponent<Patrol>();
            StorePrefab(enemy,"Enemy");
            var fast = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Enemy"));
            fast.name = "EnemyFast";
            var route = fast.GetComponent<Patrol>();
            route.speed = 3.65f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(route);
            var render = fast.GetComponent<SpriteRenderer>();
            render.color = new Color(.52f,.92f,1);
            PrefabUtility.RecordPrefabInstancePropertyModifications(render);
            StorePrefab(fast,"EnemyFast");
        }

        [MenuItem(ToolsPath+"1. Tạo game")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Hãy dừng Play trước."); return; }
            if (Directory.Exists(Output))
            {
                EditorUtility.DisplayDialog("Đảo Sao","Đã có thư mục Generated. Mở Scenes/Menu hoặc đổi tên thư mục Generated để giữ bản cũ trước khi tạo lại.","Đóng");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            if (!Use2DRenderer()) return;
            Import("Fox",true);
            foreach (string name in new[]{"Island","Shade","Slime","Star","Square","Box"}) Import(name);
            var frames = Frames();
            AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Generated");
            foreach (string dir in new[]{"Animation","Prefabs","Scenes"})
                AssetDatabase.CreateFolder(Output.TrimEnd('/'),dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Animations(frames);
            Prefabs();
            MakeMenu();
            MakeGame(frames[0]);
            var list = new List<EditorBuildSettingsScene> {
                new EditorBuildSettingsScene(PathMenu,true),new EditorBuildSettingsScene(PathGame,true)
            };
            list.AddRange(EditorBuildSettings.scenes.Where(s=>s.path!=PathMenu && s.path!=PathGame
                && (s.path==null || !s.path.StartsWith(Root))));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(PathMenu);
            Check();
        }
        [MenuItem(ToolsPath+"2. Kiểm tra game")]
        public static void Check()
        {
            var issues = new List<string>();
            if (!Has2DRenderer()) issues.Add("Chạy Tools → Đảo Sao → 0. Gán lại URP 2D");
            if (!Directory.Exists(Output))
            {
                Debug.LogWarning("Hãy chạy Tools → Đảo Sao → 1. Tạo game trước.");
                return;
            }
            if (Frames().Any(s=>s.rect.width!=32 || s.rect.height!=32 || s.pivot!=new Vector2(16,0))) issues.Add("Pivot hoặc kích thước khung");
            if (PrefabUtility.GetPrefabAssetType(Prefab("EnemyFast"))!=PrefabAssetType.Variant
                || Prefab("EnemyFast").GetComponent<Patrol>().speed<=Prefab("Enemy").GetComponent<Patrol>().speed) issues.Add("EnemyFast");
            if (!Prefab("Star").GetComponentInChildren<Animator>()) issues.Add("Star");
            var ctrl = Asset<AnimatorController>(Output+"Animation/Fox.controller");
            if (ctrl.layers[0].stateMachine.states.Length!=2 || ctrl.parameters.Length!=1) issues.Add("Fox.controller");
            if (AnimationUtility.GetAnimationEvents(Asset<AnimationClip>(Output+"Animation/Run.anim")).Length!=2) issues.Add("Footstep");
            foreach (string path in new[]{PathMenu,PathGame})
            {
                if (!EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==path)) issues.Add(path);
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                try
                {
                    var scripts = scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                    if (scripts.Any(s=>!s)) issues.Add("Missing Script / "+path);
                    if (path==PathMenu ? !scripts.OfType<MenuScreen>().Any() : !scripts.OfType<GameScreen>().Any()) issues.Add("Script quản lý / "+path);
                    foreach (var s in scripts.Where(s=>s && s.GetType().Namespace=="DaoSao"))
                    {
                        var it = new SerializedObject(s).GetIterator();
                        while (it.NextVisible(true))
                            if (it.propertyType==SerializedPropertyType.ObjectReference && !it.objectReferenceValue)
                                issues.Add(s.name+" / "+it.propertyPath);
                    }
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene,true); }
            }
            if (issues.Count==0) Debug.Log("Đảo Sao | Kiểm tra cấu trúc đạt. Mở Menu rồi nhấn Play để thử.");
            else Debug.LogError("Đảo Sao | Kiểm tra lại: "+string.Join(", ",issues));
        }
        [MenuItem(ToolsPath+"3. Mở thư mục lưu")]
        static void OpenSaves()
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            EditorUtility.RevealInFinder(Application.persistentDataPath);
            Debug.Log(Application.persistentDataPath);
        }
    }
}
