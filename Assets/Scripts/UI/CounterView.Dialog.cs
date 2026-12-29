using System.Collections.Generic;
using Pecunia.Core;
using Pecunia.Data;
using TMPro;
using UnityEngine;

namespace Pecunia.UI
{
    public sealed partial class CounterView
    {
        [Header("Діалоги")]
        [SerializeField] float lettersPerSecond = 55f;
        [SerializeField] float replyPause = 0.6f;
        [SerializeField, Range(0f, 1f)] float hurryAt = 0.35f;

        struct Speech
        {
            public bool seller;
            public string text;
        }

        readonly Queue<Speech> speeches = new Queue<Speech>();
        Dialog dialog;
        CanvasGroup sellerCloud;
        TextMeshProUGUI sellerText, requestText, typing;
        GameObject requestPanel;
        CustomerVisit talkVisit;
        float typed, pause;
        bool sellerSpeaking, ended, saidGoodbye, cancelled, saidHurry, saidHaggle, saidLoupe;

        bool Talking => speeches.Count > 0 || typing != null || pause > 0f;

        void SetupDialog()
        {
            TextAsset source = Resources.Load<TextAsset>("Dialogs/" + language);
            if (source == null)
                source = Resources.Load<TextAsset>("Dialogs/uk");
            dialog = new Dialog(source != null ? source.text : string.Empty, new SeededRng(System.Environment.TickCount));

            if (scene.ContainsKey("SellerCard"))
            {
                GameObject card = scene["SellerCard"].gameObject;
                sellerCloud = card.GetComponent<CanvasGroup>();
                if (sellerCloud == null)
                    sellerCloud = card.AddComponent<CanvasGroup>();
                sellerCloud.blocksRaycasts = false;
                sellerCloud.alpha = 0f;
                sellerText = Label("SellerText");
            }

            if (scene.ContainsKey("RequestText"))
            {
                requestText = Label("RequestText");
                requestPanel = scene["RequestPanel"].gameObject;
            }
            else
                Debug.LogWarning("Виконай меню Pecunia → Add dialog UI.");
        }

        Dictionary<string, string> Words(CustomerVisit visit)
        {
            ItemDef wanted = string.IsNullOrEmpty(visit.wantDefId) ? null : catalog.Find(visit.wantDefId);
            string item = wanted != null ? Loc.Or("item." + wanted.id, wanted.displayName)
                : visit.item != null ? ItemName(visit.item) : "";
            if (visit.intent == DealIntent.Sell && visit.shelf.Count > 1)
                item += " " + Loc.T("and.more");
            string want = visit.intent == DealIntent.Request ? Loc.T("want." + (int)visit.wantCategory) : "";
            int price = visit.counterTotal > 0 ? visit.counterTotal
                : visit.shelf.Count > 0 ? counter.AskTotal(visit.shelf) : visit.price;
            return new Dictionary<string, string>
            {
                { "hero", visit.hero.name }, { "item", item }, { "want", want },
                { "min", visit.levelMin.ToString() }, { "max", visit.levelMax.ToString() },
                { "budget", visit.budget.ToString() }, { "price", price.ToString() },
                { "count", Mathf.Max(1, visit.wantCount).ToString() }
            };
        }

        // Нова репліка одразу замінює ті, що ще не прозвучали.
        void React(string sellerKey, string heroKey, Dictionary<string, string> words = null)
        {
            CustomerVisit visit = talkVisit;
            if (visit == null || visit.hero == null)
                return;

            speeches.Clear();
            ShowAll();
            sellerSpeaking = false;
            pause = 0f;
            words = words ?? Words(visit);
            Enqueue(true, sellerKey, visit, words);
            Enqueue(false, heroKey, visit, words);
        }

        // Обірвана репліка не повинна залишити напис обрізаним.
        void ShowAll()
        {
            if (typing != null)
                typing.maxVisibleCharacters = 99999;
            typing = null;
        }

        void Enqueue(bool seller, string key, CustomerVisit visit, Dictionary<string, string> words)
        {
            if (key == null)
                return;

            string text = dialog.Line(key, visit.hero.typeId, words);
            if (text.Length > 0)
                speeches.Enqueue(new Speech { seller = seller, text = text });
        }

        void Greet(CustomerVisit visit)
        {
            string key = visit.intent == DealIntent.Request
                ? (string.IsNullOrEmpty(visit.wantDefId) ? "greet_gear" : "greet_item")
                : string.IsNullOrEmpty(visit.greeting) ? "greet_sell" : "greet_return";
            React(null, key);
            // Ставлення героя чути ще до запиту.
            HeroInstance hero = visit.hero;
            string mood = hero.jerk ? "mood_jerk" : hero.trust >= 70 ? "mood_high" : hero.trust <= 30 ? "mood_low" : null;
            if (mood != null)
            {
                var greeting = new List<Speech>(speeches);
                speeches.Clear();
                Enqueue(false, mood, visit, Words(visit));
                foreach (Speech speech in greeting)
                    speeches.Enqueue(speech);
            }
        }

        void TickDialog()
        {
            CustomerVisit visit = day.IsEvening ? null : counter.Visit;
            if (visit != talkVisit)
            {
                talkVisit = visit;
                ended = saidGoodbye = cancelled = saidHurry = saidHaggle = saidLoupe = sellerSpeaking = false;
                heroWant.text = "";
                if (sellerText != null)
                    sellerText.text = "";
                speeches.Clear();
                typing = null;
                pause = 0f;
                if (visit != null && visit.hero != null)
                    Greet(visit);
            }

            if (visit != null && !visit.fled && !visit.served && !saidHurry
                && visit.patience < visit.patienceMax * hurryAt && !Talking)
            {
                saidHurry = true;
                React(null, "hurry");
            }

            if (sellerCloud != null)
                sellerCloud.alpha = Mathf.MoveTowards(sellerCloud.alpha,
                    sellerSpeaking && visit != null && !banner.activeSelf ? 1f : 0f, Time.deltaTime * 4f);

            if (requestPanel != null)
                RefreshRequest(visit);

            if (typing != null)
            {
                typed += Time.deltaTime * lettersPerSecond;
                typing.maxVisibleCharacters = (int)typed;
                if (typed >= typing.text.Length)
                {
                    ShowAll();
                    pause = replyPause;
                }
            }
            else if (pause > 0f)
                pause -= Time.deltaTime;
            else if (speeches.Count > 0)
            {
                Speech speech = speeches.Dequeue();
                TextMeshProUGUI target = speech.seller ? sellerText : heroWant;
                // Поки хмаринки продавця немає, його репліка йде в рядок повідомлень.
                if (target == null)
                    target = statusLabel;
                sellerSpeaking |= speech.seller;
                target.text = speech.text;
                target.maxVisibleCharacters = 0;
                typing = target;
                typed = 0f;
            }
        }

        // Системний рядок: хто чого хоче, незалежно від того, що зараз сказано.
        void RefreshRequest(CustomerVisit visit)
        {
            bool show = visit != null && visit.hero != null && !visit.fled && !visit.served;
            requestPanel.SetActive(show);
            if (!show)
                return;

            string info = Info(visit);
            requestText.text = info.Length > 0 ? Request(visit) + "\n" + info : Request(visit);
        }

        // Прощальні репліки перед банером. Повертає true, коли все вже сказано.
        bool SayGoodbye(CustomerVisit visit)
        {
            if (!ended)
            {
                ended = true;
                if (visit.served)
                    React("seller.done", "thanks");
                else if (cancelled)
                    React("seller.cancel", "cancelled");
                else if (!saidGoodbye)
                    React(null, "leave");
            }

            return !Talking;
        }
    }
}
