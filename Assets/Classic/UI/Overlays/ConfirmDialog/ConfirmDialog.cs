using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public sealed class ConfirmDialog : ClassicDialog
    {
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button back;
        [SerializeField] private Button accept;

        static void Style(Button button,string key)
        {
            var graphic = button.image;
            if (!graphic) return;
            graphic.type = Image.Type.Sliced;
            graphic.sprite = YuzuUI.Asset(key);
            var colors = ColorBlock.defaultColorBlock;
            colors.selectedColor = colors.highlightedColor = YuzuUI.Hex("C7F5FF");
            button.colors = colors;
            button.GetComponentInChildren<TMP_Text>().color = key == "pearl" ? YuzuUI.Ink : Color.white;
        }

        internal void Present(string message, string caption, Action cancel, Action confirm)
        {
            if (body.transform.parent.TryGetComponent<Image>(out var card))
            {
                card.sprite = YuzuUI.Asset("panel");
                card.type = Image.Type.Sliced;
                card.color = Color.white;
                foreach (var item in card.GetComponentsInChildren<TMP_Text>(true))
                    item.color = YuzuUI.Ink;
            }
            body.text = message;
            Bind(back, T("취소", "Cancel"), () => cancel());
            Bind(accept, caption, () => confirm());
            Style(back, "pearl");
            Style(accept, "coral");
            back.Select();
        }
    }
}
