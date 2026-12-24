using UnityEngine;

namespace DaoSao
{
    public class Patrol : MonoBehaviour
    {
        [Range(.1f,8)] public float speed = 2.1f;
        Vector2 from,to;
        float offset;
        public void Route(Vector2 a, Vector2 b, float phase)
        {
            from = a; to = b; offset = phase;
        }
        // Tính vị trí từ thời gian đã chơi để khôi phục đúng khi Load.
        public bool Touch(float elapsed, Vector2 player)
        {
            float length = Vector2.Distance(from,to);
            float u = Mathf.PingPong(offset+elapsed*speed/length,1);
            Vector2 p = Vector2.Lerp(from,to,u);
            transform.position = p;
            return (player-p).sqrMagnitude < .68f*.68f;
        }
    }
}
