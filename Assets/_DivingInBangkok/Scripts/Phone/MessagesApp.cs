using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// แอปข้อความ: รายชื่อคน, ห้องแชต, ปุ่มตอบกลับสำเร็จรูป
    /// เขียนข้อความและเวลาที่ส่งมาได้ใน Inspector (รายการ "ข้อความตามเวลา")
    /// ระบบอื่นส่งข้อความเข้ามาได้ด้วย Receive(contactId, ไทย, อังกฤษ)
    /// </summary>
    public sealed class MessagesApp : PhoneApp
    {
        [System.Serializable]
        public sealed class Contact
        {
            [Tooltip("รหัสสั้น ๆ ใช้อ้างอิง เช่น mom")] public string id = "mom";
            public string nameThai = "แม่";
            public string nameEnglish = "Mom";
            public Sprite avatar;
            public Color color = new Color(.95f, .68f, .14f);
        }

        [System.Serializable]
        public sealed class Reply
        {
            public string thai;
            public string english;
        }

        public enum Trigger { AtGameTime, AfterSeconds }

        [System.Serializable]
        public sealed class ScriptedMessage
        {
            public string contactId = "mom";
            [TextArea(2, 4)] public string thai;
            [TextArea(2, 4)] public string english;
            [Tooltip("AtGameTime = ส่งเมื่อนาฬิกาในเกมถึงเวลา, AfterSeconds = ส่งหลังเริ่มเกมกี่วินาที")] public Trigger trigger = Trigger.AfterSeconds;
            [Range(0, 23)] public int hour = 8;
            [Range(0, 59)] public int minute;
            [Min(0f)] public float afterSeconds = 30f;
            [Tooltip("ปุ่มตอบกลับให้ผู้เล่นเลือก (ไม่ใส่ก็ได้)")] public List<Reply> replies = new List<Reply>();
        }

        private sealed class Line
        {
            public bool mine;
            public string thai, english;
            public int minute;
            public string Text => Loc.IsThai || string.IsNullOrEmpty(english) ? thai : english;
        }

        private sealed class Thread
        {
            public Contact contact;
            public readonly List<Line> lines = new List<Line>();
            public List<Reply> replies;
            public int unread;
        }

        [Header("รายชื่อ")]
        [SerializeField] private List<Contact> contacts = new List<Contact>
        {
            new Contact { id = "mom", nameThai = "แม่", nameEnglish = "Mom", color = new Color(.95f, .68f, .14f) },
            new Contact { id = "nok", nameThai = "นก (เพื่อนไรเดอร์)", nameEnglish = "Nok (rider friend)", color = new Color(.18f, .51f, .45f) },
            new Contact { id = "jaiyen", nameThai = "Jaiyen ทีมงาน", nameEnglish = "Jaiyen Team", color = new Color(.94f, .42f, .25f) }
        };

        [Header("ข้อความตามเวลา")]
        [SerializeField] private List<ScriptedMessage> scripted = new List<ScriptedMessage>
        {
            new ScriptedMessage { contactId = "jaiyen", trigger = Trigger.AfterSeconds, afterSeconds = 5f,
                thai = "ยินดีต้อนรับสู่ Jaiyen! เปิดแอป Jaiyen เพื่อรับงานแรกของคุณ", english = "Welcome to Jaiyen! Open the Jaiyen app to take your first job." },
            new ScriptedMessage { contactId = "mom", trigger = Trigger.AfterSeconds, afterSeconds = 60f,
                thai = "ลูก วันนี้ขับรถระวังด้วยนะ กินข้าวหรือยัง", english = "Drive safe today, dear. Have you eaten?",
                replies = new List<Reply> { new Reply { thai = "กินแล้วครับแม่", english = "Yes, Mom." }, new Reply { thai = "เดี๋ยวกินครับ", english = "Soon, Mom." } } },
            new ScriptedMessage { contactId = "nok", trigger = Trigger.AfterSeconds, afterSeconds = 180f,
                thai = "แถวสยามงานเยอะนะช่วงนี้ อย่าลืมเติมน้ำมันล่ะ", english = "Lots of jobs around Siam. Don't forget to refuel!",
                replies = new List<Reply> { new Reply { thai = "ขอบใจมาก", english = "Thanks!" } } }
        };

        [Header("ชิ้นส่วน UI")]
        [SerializeField] private GameObject listPanel;
        [SerializeField] private PhoneList contactList;
        [SerializeField] private GameObject threadPanel;
        [SerializeField] private TMP_Text threadName;
        [SerializeField] private PhoneList bubbles;
        [SerializeField, Tooltip("แถวต้นแบบข้อความของอีกฝ่าย")] private PhoneRow bubbleIn;
        [SerializeField, Tooltip("แถวต้นแบบข้อความของเรา")] private PhoneRow bubbleOut;
        [SerializeField] private ScrollRect bubbleScroll;
        [SerializeField] private PhoneList replyButtons;

        private readonly Dictionary<string, Thread> threads = new Dictionary<string, Thread>();
        private readonly List<Thread> order = new List<Thread>();
        private readonly HashSet<ScriptedMessage> sent = new HashSet<ScriptedMessage>();
        private Thread open;
        private float elapsed;
        private int lastMinute = -1;

        protected override void OnBound()
        {
            ShowList();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            var clock = Phone ? Phone.WorldClock : null;
            int minute = clock ? clock.MinuteOfDay : -1;
            foreach (var message in scripted)
            {
                if (message == null || sent.Contains(message)) continue;
                bool due = message.trigger == Trigger.AfterSeconds
                    ? elapsed >= message.afterSeconds
                    : lastMinute >= 0 && minute >= 0 && Crossed(lastMinute, minute, message.hour * 60 + message.minute);
                if (!due) continue;
                sent.Add(message);
                Receive(message.contactId, message.thai, message.english, message.replies);
            }
            if (minute >= 0) lastMinute = minute;
        }

        private static bool Crossed(int from, int to, int target)
        {
            if (from == to) return false;
            return from < to ? target > from && target <= to : target > from || target <= to;
        }

        /// <summary>รับข้อความเข้า (เรียกจากระบบอื่นได้)</summary>
        public void Receive(string contactId, string thai, string english, List<Reply> replies = null)
        {
            var thread = GetThread(contactId);
            if (thread == null) return;
            thread.lines.Add(new Line { mine = false, thai = thai, english = english, minute = Minute() });
            thread.replies = replies != null && replies.Count > 0 ? replies : null;
            order.Remove(thread);
            order.Insert(0, thread);
            bool reading = IsVisible && open == thread;
            if (!reading) thread.unread++;
            Notify(Name(thread.contact), Loc.IsThai || string.IsNullOrEmpty(english) ? thai : english, false);
            RecountBadge();
            if (IsVisible) Refresh();
        }

        private Thread GetThread(string id)
        {
            if (threads.TryGetValue(id ?? "", out var thread)) return thread;
            var contact = contacts.Find(c => c != null && c.id == id);
            if (contact == null) return null;
            thread = new Thread { contact = contact };
            threads[id] = thread;
            return thread;
        }

        private int Minute() => Phone && Phone.WorldClock ? Phone.WorldClock.MinuteOfDay : -1;

        private static string Name(Contact c) => Loc.IsThai || string.IsNullOrEmpty(c.nameEnglish) ? c.nameThai : c.nameEnglish;

        public override bool Back()
        {
            if (open == null) return false;
            ShowList();
            return true;
        }

        public override void OnOpened()
        {
            base.OnOpened();
            RecountBadge();
        }

        private void ShowList()
        {
            open = null;
            if (listPanel) listPanel.SetActive(true);
            if (threadPanel) threadPanel.SetActive(false);
            Refresh();
        }

        private void OpenThread(Thread thread)
        {
            open = thread;
            thread.unread = 0;
            RecountBadge();
            if (listPanel) listPanel.SetActive(false);
            if (threadPanel) threadPanel.SetActive(true);
            Refresh();
            if (bubbleScroll)
            {
                Canvas.ForceUpdateCanvases();
                bubbleScroll.verticalNormalizedPosition = 0f;
            }
        }

        private void SendReply(Reply reply)
        {
            if (open == null || reply == null) return;
            open.lines.Add(new Line { mine = true, thai = reply.thai, english = reply.english, minute = Minute() });
            open.replies = null;
            Refresh();
            if (bubbleScroll)
            {
                Canvas.ForceUpdateCanvases();
                bubbleScroll.verticalNormalizedPosition = 0f;
            }
        }

        private void RecountBadge()
        {
            int total = 0;
            foreach (var t in order) total += t.unread;
            Badge = total;
        }

        public override void Refresh()
        {
            if (open == null) RefreshList();
            else RefreshThread();
        }

        private void RefreshList()
        {
            if (!contactList) return;
            contactList.Begin();
            foreach (var thread in order)
            {
                var last = thread.lines.Count > 0 ? thread.lines[thread.lines.Count - 1] : null;
                var row = contactList.Next();
                if (!row) break;
                var target = thread;
                row.Set(Name(thread.contact), last != null ? (last.mine ? L("คุณ: ", "You: ") : "") + last.Text : "",
                        thread.unread > 0 ? thread.unread.ToString() : (last != null && last.minute >= 0 ? Clock(last.minute) : ""))
                   .SetIcon(thread.contact.avatar ? thread.contact.avatar : row.Icon ? row.Icon.sprite : null, thread.contact.color)
                   .OnClick(() => OpenThread(target));
            }
            contactList.End();
        }

        private void RefreshThread()
        {
            if (threadName) threadName.text = Name(open.contact);
            if (bubbles)
            {
                bubbles.Begin();
                foreach (var line in open.lines)
                    bubbles.Next(line.mine ? bubbleOut : bubbleIn)?.Set(line.Text, line.minute >= 0 ? Clock(line.minute) : null);
                bubbles.End();
            }
            if (replyButtons)
            {
                replyButtons.Begin();
                if (open.replies != null)
                    foreach (var reply in open.replies)
                    {
                        var r = reply;
                        replyButtons.Next()?.Set(Loc.IsThai || string.IsNullOrEmpty(r.english) ? r.thai : r.english).OnClick(() => SendReply(r));
                    }
                replyButtons.End();
            }
        }
    }
}
