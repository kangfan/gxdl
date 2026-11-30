using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    public sealed class ChapterItemView : MonoBehaviour
    {
        [Serializable]
        public struct Art
        {
            public Sprite Sprite;
            public Vector2 Position;
            public Rect CardRect;
        }

        [SerializeField] Image card;
        [SerializeField] Image locked;
        [SerializeField] Text indexText;
        [SerializeField] Text nameText;
        [SerializeField] Text rangeText;
        [SerializeField] Text progressText;
        [SerializeField] Text entryText;
        [SerializeField] Button hit;
        int chapterIndex;
        Action<int> onClick;
        bool bound;

        public bool IsComplete => card && locked && indexText && nameText && rangeText && progressText && entryText && hit;

        public void Bind(int index, Action<int> handler)
        {
            if (bound && chapterIndex == index && onClick == handler) return;
            chapterIndex = index;
            onClick = handler;
            hit.onClick.RemoveListener(Click);
            hit.onClick.AddListener(Click);
            bound = true;
        }

        void Click() { GuxuUiAudio.Click(hit); onClick?.Invoke(chapterIndex); }

        public void Apply(WorldMapView.ChapterCell data, Art art)
        {
            ((RectTransform)transform).anchoredPosition = art.Position;
            card.sprite = art.Sprite;
            SetRect(card.rectTransform, art.CardRect);
            indexText.text = data.Index;
            nameText.text = data.Name;
            rangeText.text = data.Range;
            progressText.text = data.Progress;
            entryText.text = data.Entry;
            hit.interactable = data.Unlocked;
            locked.gameObject.SetActive(!data.Unlocked);
        }

        static void SetRect(RectTransform rect, Rect value)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(value.x, -value.y);
            rect.sizeDelta = value.size;
        }
    }
}
