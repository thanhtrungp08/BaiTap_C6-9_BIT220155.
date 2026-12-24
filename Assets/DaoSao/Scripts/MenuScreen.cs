using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;

namespace DaoSao
{
    public class MenuScreen : MonoBehaviour
    {
        public Button play, resume, volume, quit;
        public Text best, last, notice, volumeLabel;
        public Text[] rows;
        public AudioClip sample;
        void Start()
        {
            Time.timeScale = 1;
            AudioListener.volume = Session.Volume;
            RefreshVolume();
            best.text = "KỶ LỤC     " + Session.Best;
            last.text = Session.Last < 0 ? "12 sao   /   60 giây" : "Ván trước     " + Session.Last + " điểm";
            var scores = SaveStore.Top().scores;
            for (int i=0;i<rows.Length;i++)
                rows[i].text = "0"+(i+1)+"          "+(i < scores.Count ? scores[i].ToString("000")+" đ" : "—");
            var slot = SaveStore.Load();
            resume.interactable = slot != null;
            notice.text = slot != null ? "Đã lưu  •  "+slot.score+" điểm  /  "+Mathf.CeilToInt(slot.remaining)+" giây"
                : (File.Exists(SaveStore.Slot) ? "Bản lưu không hợp lệ" : "Chưa có ván đã lưu");
            play.onClick.AddListener(()=>Open(null));
            resume.onClick.AddListener(()=> {
                var restored = SaveStore.Load();
                if (restored != null) Open(restored);
                else { notice.text = "Không đọc được bản lưu"; resume.interactable = false; }
            });
            volume.onClick.AddListener(()=> {
                float next = Session.Volume < .01f ? .35f : Session.Volume < .5f ? .7f : Session.Volume < .9f ? 1f : 0;
                Session.ChangeVolume(next);
                RefreshVolume();
                GetComponent<AudioSource>().PlayOneShot(sample,.6f);
            });
            quit.onClick.AddListener(Quit);
        }
        void RefreshVolume() => volumeLabel.text = "Âm thanh    "+Mathf.RoundToInt(Session.Volume*100)+"%";
        void Open(SaveData data)
        {
            Session.Pending = data;
            SceneManager.LoadScene("Game");
        }
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
