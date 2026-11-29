using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>
    /// 世界地图（十域总览）界面视图。只持有节点引用，
    /// 章节解锁与进度由控制器按真实存档填入。
    /// </summary>
    public sealed class WorldMapView : UiModule
    {
        public override string ModuleId => "WorldMapView";

        [Header("顶栏")]
        [SerializeField] Button backButton;
        [SerializeField] Text progressText;

        [Header("章节卡片")]
        [SerializeField] ChapterItemView chapterPrefab;
        [SerializeField] ChapterItemView.Art[] chapterArt;
        readonly List<ChapterItemView> items = new List<ChapterItemView>();
        Action<int> chapterHandler;

        public Button Back => backButton;

        public bool CanDisplay(int count)
        {
            if (!chapterPrefab || !chapterPrefab.IsComplete || chapterArt == null || count > chapterArt.Length) return false;
            for (var i = 0; i < count; i++) if (!chapterArt[i].Sprite) return false;
            return true;
        }

        /// <summary>给十张章节卡片挂统一回调，索引即章节序号。</summary>
        public void BindChapterCallbacks(System.Action<int> handler)
        {
            chapterHandler = handler;
            for (var i = 0; i < items.Count; i++) items[i].Bind(i, handler);
        }

        /// <summary>按真实配置与存档刷新整页。</summary>
        public void Apply(MapSnapshot snapshot)
        {
            if (progressText != null) progressText.text = snapshot.ProgressLabel;

            var count = snapshot.Chapters == null ? 0 : snapshot.Chapters.Length;
            if (!CanDisplay(count))
                throw new InvalidOperationException("World map chapter template/art data is incomplete.");
            // Also recover existing instances after an editor domain reload.
            if (items.Count == 0) items.AddRange(GetComponentsInChildren<ChapterItemView>(true));
            while (items.Count < count)
            {
                var item = Instantiate(chapterPrefab, transform);
                item.name = "Chapter " + (items.Count + 1);
                items.Add(item);
            }
            for (var i = count; i < items.Count; i++) items[i].gameObject.SetActive(false);
            for (var i = 0; i < count; i++)
            {
                items[i].Bind(i, chapterHandler);
                items[i].Apply(snapshot.Chapters[i], chapterArt[i]);
                items[i].gameObject.SetActive(true);
            }

        }

        public struct ChapterCell
        {
            public string Name;
            public string Range;
            public string Progress;
            public string Entry;
            public string Index;
            public bool Unlocked;
        }

        public struct MapSnapshot
        {
            public string ProgressLabel;
            public ChapterCell[] Chapters;
        }

    }
}
