using UnityEngine;

namespace DaoSao
{
    [RequireComponent(typeof(Camera))]
    public class IslandView : MonoBehaviour
    {
        Camera cam;
        void Awake() { cam = GetComponent<Camera>(); LateUpdate(); }
        void LateUpdate()
        {
            // Giữ trọn vùng chơi 20 x 11.25 ở cả tỉ lệ 16:9 và 4:3.
            cam.orthographicSize = Mathf.Max(5.625f,10f/cam.aspect);
        }
    }
}
