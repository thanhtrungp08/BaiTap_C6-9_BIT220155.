using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DaoSao
{
    public class GameScreen : MonoBehaviour
    {
        public Fox fox;
        public Spawner spawner;
        public AudioClip pickup, hurt, victory;
        public Text score, timer, health, toast, heading, detail, feedback;
        public Image bar;
        public Button pause, resume, save, load, retry, home;
        public GameObject modal;
        SaveData data;
        AudioSource sound;
        bool paused, finished;
        float messageEnd;

        void Start()
        {
            Time.timeScale = 1;
            AudioListener.volume = Session.Volume;
            sound = GetComponent<AudioSource>();
            data = Session.Pending ?? SaveData.NewRun();
            Session.Pending = null;
            fox.transform.position = data.position;
            spawner.Populate(data);
            pause.onClick.AddListener(()=>SetPause(true));
            resume.onClick.AddListener(()=>SetPause(false));
            save.onClick.AddListener(Save);
            load.onClick.AddListener(Load);
            retry.onClick.AddListener(()=>Switch("Game",null));
            home.onClick.AddListener(()=>Switch("Menu",null));
            modal.SetActive(false);
            Refresh();
            Show(data.collected.Count > 0 ? "Tiếp tục hành trình!" : "Nhặt đủ 12 sao và tránh quái!",2.5f);
        }

        void Update()
        {
            if (finished) return;
            if (Fox.PauseKey()) { SetPause(!paused); return; }
            if (paused) return;
            if (Time.time >= messageEnd) toast.text = "";
            data.remaining = Mathf.Max(0,data.remaining-Time.deltaTime);
            data.shield = Mathf.Max(0,data.shield-Time.deltaTime);
            if (data.remaining <= 0) { Refresh(); End(false); return; }
            fox.Move(data);
            if (spawner.Hit(data) && data.shield <= 0)
            {
                data.hp--;
                data.shield = 1.5f;
                sound.PlayOneShot(hurt);
                Show("Mất 1 máu!",.8f);
            }
            if (data.hp > 0 && spawner.Pickup(data))
            {
                sound.PlayOneShot(pickup);
                Show("+10 điểm",.55f);
            }
            Refresh();
            if (data.hp <= 0) End(false);
            else if (data.collected.Count == Spawner.Total) End(true);
        }
        void Show(string text,float duration)
        {
            toast.text = text;
            messageEnd = Time.time+duration;
        }
        void Refresh()
        {
            score.text = data.collected.Count+" / "+Spawner.Total+"    •    "+data.score+" đ";
            timer.text = "00 : "+Mathf.CeilToInt(data.remaining).ToString("00");
            if (data.remaining > 59) timer.text = "01 : 00";
            timer.color = data.remaining <= 10 ? new Color(1,.48f,.39f) : Color.white;
            health.text = "MÁU     "+data.hp+" / 3";
            bar.fillAmount = data.hp/3f;
        }
        void SetPause(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0 : 1;
            modal.SetActive(value);
            pause.interactable = !value;
            if (!value) return;
            heading.text = "Tạm dừng";
            detail.text = data.score+" điểm   •   "+Mathf.CeilToInt(data.remaining)+" giây còn lại";
            feedback.text = "Lưu trước khi về menu để chơi tiếp.";
            load.interactable = SaveStore.Load() != null;
        }
        void Save()
        {
            bool ok = SaveStore.Save(data);
            feedback.text = ok ? "Đã lưu "+data.score+" điểm và vị trí hiện tại." : "Lưu thất bại. Xem Console.";
            load.interactable = SaveStore.Load() != null;
        }
        void Load()
        {
            var saved = SaveStore.Load();
            if (saved == null) { feedback.text = "Bản lưu không hợp lệ."; load.interactable = false; }
            else Switch("Game",saved);
        }
        void End(bool win)
        {
            finished = true;
            SetPause(true);
            int bonus = win ? Mathf.CeilToInt(data.remaining) : 0;
            if (win) sound.PlayOneShot(victory);
            heading.text = win ? "Đủ 12 sao!" : data.hp <= 0 ? "Hết máu!" : "Hết giờ!";
            detail.text = (data.score+bonus)+" điểm   •   Thưởng thời gian +"+bonus;
            resume.gameObject.SetActive(false);
            save.gameObject.SetActive(false);
            load.gameObject.SetActive(false);
            bool ok = SaveStore.Finish(data,data.score+bonus);
            feedback.text = ok ? "Kỷ lục của bạn    "+Session.Best+" điểm" : "Có lỗi lưu dữ liệu. Xem Console.";
            retry.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,12);
            home.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,-60);
        }
        void Switch(string scene,SaveData next)
        {
            Time.timeScale = 1;
            Session.Pending = next;
            SceneManager.LoadScene(scene);
        }
        void OnDestroy() { Time.timeScale = 1; }
    }
}
