using System.Collections.Generic;
using Pecunia.Core;
using Pecunia.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pecunia.UI
{
    public sealed partial class CounterView
    {
        [Header("Майстри")]
        [SerializeField] float masterPriceFactor = 0.8f;
        [SerializeField] float repPerItem = 2f;
        [SerializeField] float repPerStack = 3f;
        [Tooltip("Знижка за кожні 10% репутації майстра. 0 = вимкнено.")]
        [SerializeField] float discountPerTier;

        RectTransform openShop;
        Shop shopKind;
        Discipline shopFilter = Discipline.Warrior;

        void SetupMasters()
        {
            int found = 0;
            foreach (Shop shop in (Shop[])System.Enum.GetValues(typeof(Shop)))
            {
                if (!scene.ContainsKey("Master_" + shop) || !scene.ContainsKey("Go_" + shop))
                    continue;

                found++;
                Shop kind = shop;
                RectTransform screen = scene["Master_" + shop];
                screen.gameObject.SetActive(false);
                Label("Go_" + shop + "_Text").text = Loc.T("shop." + (int)shop);
                Click("Go_" + shop, Sfx.Chest, () => OpenShop(kind, screen));
                Press(screen.Find("Back"), CloseShop);
                for (int i = 1; i <= 3; i++)
                {
                    Transform flag = screen.Find("Tab" + i);
                    if (flag == null)
                        continue;

                    Discipline filter = (Discipline)i;
                    flag.GetComponentInChildren<TextMeshProUGUI>().text = Loc.T("discipline." + i + "." + (int)Counter.Sells(shop));
                    Press(flag, () => { shopFilter = filter; RefreshShop(); });
                }
            }

            if (found == 0)
                Debug.LogWarning("Виконай меню Pecunia → Add masters.");
        }

        void Press(Transform target, UnityEngine.Events.UnityAction action)
        {
            if (target == null)
                return;

            var button = target.GetComponent<Button>();
            if (button == null)
                button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target.GetComponent<Graphic>();
            button.onClick.AddListener(action);
        }

        void OpenShop(Shop shop, RectTransform screen)
        {
            if (day.IsEvening || banner.activeSelf)
                return;

            openShop = screen;
            shopKind = shop;
            screen.gameObject.SetActive(true);
            screen.Find("Info").GetComponent<TextMeshProUGUI>().text = Loc.T("shop.hint");
            RefreshShop();
        }

        void CloseShop()
        {
            tooltip.gameObject.SetActive(false);
            openShop.gameObject.SetActive(false);
            openShop = null;
            Rebuild();
        }

        void RefreshShop()
        {
            tooltip.gameObject.SetActive(false);
            int rating = counter.ShopRating(shopKind);
            openShop.Find("Title").GetComponent<TextMeshProUGUI>().text = Loc.T("shop." + (int)shopKind);
            openShop.Find("RatingText").GetComponent<TextMeshProUGUI>().text = Loc.T("shop.rating", rating);
            openShop.Find("Money").GetComponent<TextMeshProUGUI>().text = Loc.T("shop.money", counter.Money);
            var fill = (RectTransform)openShop.Find("RatingBar").Find("Fill");
            fill.anchorMax = new Vector2(rating / 100f, 1f);

            bool tabs = shopKind == Shop.Smith || shopKind == Shop.Armorer;
            for (int i = 1; i <= 3; i++)
            {
                Transform flag = openShop.Find("Tab" + i);
                if (flag != null)
                    flag.GetComponent<Image>().color = (int)shopFilter == i
                        ? new Color(0.7f, 0.12f, 0.1f) : new Color(0.35f, 0.1f, 0.08f);
            }

            var goods = (RectTransform)openShop.Find("Goods");
            Clear(goods);
            foreach (ItemDef def in counter.Goods(shopKind, tabs ? shopFilter : Discipline.Any))
                AddGood(goods, def);
        }

        void AddGood(RectTransform parent, ItemDef def)
        {
            var card = CreateRect("Good", parent);
            var back = card.gameObject.AddComponent<Image>();
            back.color = RarityColor(def);
            if (def.sprite != null)
            {
                var icon = CreateRect("Icon", card);
                Stretch(icon);
                var image = icon.gameObject.AddComponent<Image>();
                image.sprite = def.sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            string name = Loc.Or("item." + def.id, def.displayName);
            int total = counter.UnitCost(shopKind, def) * Counter.LotSize(def);
            string caption = (def.sprite == null ? name + "\n" : "") + Loc.T("shop.price", total, Counter.LotSize(def));
            var label = CreateText(caption, card, 15, TextAnchor.MiddleCenter);
            label.alignment = def.sprite == null ? TextAlignmentOptions.Center : TextAlignmentOptions.Bottom;
            label.raycastTarget = false;
            Stretch(label.rectTransform);

            Press(card, () => BuyGood(def));
            var hover = card.gameObject.AddComponent<SlotHover>();
            hover.enter = position => ShowHint(Describe(def, name), position);
            hover.exit = () => tooltip.gameObject.SetActive(false);
        }

        string Describe(ItemDef def, string name)
        {
            string text = "<b>" + name + "</b>\n" + Loc.T("category." + (int)def.category) + "\n" + Loc.T("tip.level", def.level);
            if (Appraisal.IsGear(def))
            {
                if (def.discipline != Discipline.Any)
                    text += "\n" + Loc.T("discipline." + (int)def.discipline + "." + (int)def.category);
                string key = def.category == ItemCategory.Weapon ? "tip.damage"
                    : def.category == ItemCategory.Armor ? "tip.defense" : "tip.bonus";
                text += "\n" + Loc.T(key, def.baseStat, Mathf.RoundToInt(def.baseStat * 1.2f));
            }

            text += "\n<i>" + Loc.Or("desc." + def.id, def.description) + "</i>";
            return text + "\n" + Loc.T("tip.market", Appraisal.Value(def, 100, 0));
        }

        void BuyGood(ItemDef def)
        {
            bool bought = counter.BuyFromMaster(shopKind, def);
            Sound(bought ? Sfx.DealDone : Sfx.DealFail);
            RefreshShop();
            openShop.Find("Info").GetComponent<TextMeshProUGUI>().text = bought
                ? Loc.T("shop.bought", Loc.Or("item." + def.id, def.displayName), Counter.LotSize(def))
                : Loc.T("deal.nomoney");
        }
    }
}
