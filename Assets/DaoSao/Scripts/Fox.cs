using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DaoSao
{
    [RequireComponent(typeof(Animator),typeof(SpriteRenderer),typeof(AudioSource))]
    public class Fox : MonoBehaviour
    {
        public AudioClip step;
        Animator animator;
        SpriteRenderer body;
        AudioSource sound;
        void Awake()
        {
            animator = GetComponent<Animator>();
            body = GetComponent<SpriteRenderer>();
            sound = GetComponent<AudioSource>();
        }
        // B. Hai Animation Event trong Run.anim gọi hàm này.
        public void Footstep() { if (step && Time.timeScale > 0) sound.PlayOneShot(step,.22f); }
        public static bool PauseKey()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
        Vector2 Direction()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            bool left = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
            bool right = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            bool down = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            bool up = kb.wKey.isPressed || kb.upArrowKey.isPressed;
#else
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
#endif
            return new Vector2((right?1:0)-(left?1:0), (up?1:0)-(down?1:0)).normalized;
        }
        public void Move(SaveData data)
        {
            Vector2 before = data.position;
            Vector2 pos = before + Direction() * (5.4f * Time.deltaTime);
            pos.x = Mathf.Clamp(pos.x,-8,8);
            pos.y = Mathf.Clamp(pos.y,-4,2.65f);
            data.position = pos;
            transform.position = pos;
            if (pos.x != before.x) body.flipX = pos.x < before.x;
            animator.SetBool("Running",pos != before); // A4
            body.color = data.shield > 0 && Mathf.Repeat(data.shield,.18f) < .09f
                ? new Color(1,1,1,.35f) : Color.white;
        }
    }
}
