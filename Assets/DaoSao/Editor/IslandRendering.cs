using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DaoSao.EditorTools
{
    public static partial class IslandBuilder
    {
        const string PipelinePath = Root + "Settings/DaoSao-URP.asset";
        const string RendererPath = Root + "Settings/DaoSao-Renderer2D.asset";
        const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static void ConfigureCamera(Camera camera)
        {
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (!data) data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.SetRenderer(0);
            data.renderPostProcessing = false;
        }

        static bool Has2DRenderer()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var data = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (!pipeline || !data || GraphicsSettings.defaultRenderPipeline != pipeline) return false;
            if (QualitySettings.renderPipeline && QualitySettings.renderPipeline != pipeline) return false;
            var obj = new SerializedObject(pipeline);
            var list = obj.FindProperty("m_RendererDataList");
            var index = obj.FindProperty("m_DefaultRendererIndex");
            return list != null && list.arraySize > 0 && index != null && index.intValue == 0
                && list.GetArrayElementAtIndex(0).objectReferenceValue == data;
        }

        [MenuItem(ToolsPath+"0. Gán lại URP 2D")]
        static void Assign2DRenderer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Use2DRenderer()) Debug.Log("Đảo Sao | Đã gán DaoSao-URP và DaoSao-Renderer2D.");
        }

        static bool Use2DRenderer()
        {
            if (Has2DRenderer()) return true;
            var pipeline = Asset<UniversalRenderPipelineAsset>(PipelinePath);
            var renderer = Asset<Renderer2DData>(RendererPath);
            var obj = new SerializedObject(pipeline);
            var list = obj.FindProperty("m_RendererDataList");
            var index = obj.FindProperty("m_DefaultRendererIndex");
            if (list == null || index == null)
            {
                Debug.LogError("Không tìm thấy Renderer List. Kiểm tra phiên bản Universal RP trong Package Manager.");
                return false;
            }
            if (list.arraySize == 0) list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            index.intValue = 0;
            obj.ApplyModifiedProperties();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            if (QualitySettings.renderPipeline && QualitySettings.renderPipeline != pipeline)
                QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
            if (Has2DRenderer()) return true;
            Debug.LogError("Kiểm tra Default Render Pipeline trong Graphics và Render Pipeline Asset trong Quality.");
            return false;
        }
    }
}
