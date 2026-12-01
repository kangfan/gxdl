using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>
    /// 开场动画控制器。节点来自 StoryOverlayView prefab，
    /// 这里只负责逐帧推进镜头、字幕、符文与氛围层，不再运行时搭界面。
    /// </summary>
    public sealed class StoryOverlayController : MonoBehaviour
    {
        public const string PrefabPath = "UI/StoryOverlayView";

        StoryOverlayView view;
        GuxuStoryData.Shot[] shots;
        Vector3 incomingPose;
        Vector3 outgoingPose;

        public bool IsPlaying { get; private set; }

        public StoryOverlayView View => view;

        /// <summary>从 Resources 实例化界面并挂到指定父节点下。</summary>
        public static StoryOverlayController Create(Transform parent)
        {
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[StoryOverlay] 找不到界面 prefab：" + PrefabPath);
                return null;
            }

            var instance = Instantiate(prefab, parent, false);
            instance.name = "Story Overlay";
            var controller = instance.GetComponent<StoryOverlayController>();
            if (controller == null) controller = instance.AddComponent<StoryOverlayController>();
            return controller;
        }

        void Awake()
        {
            view = GetComponent<StoryOverlayView>();
            if (view == null) Debug.LogError("[StoryOverlay] prefab 根节点缺少 StoryOverlayView");
        }

        /// <summary>绑定跳过回调并准备播放。</summary>
        public void Prepare(GuxuStoryData.Shot[] timeline, Action onSkip)
        {
            shots = timeline;
            if (view == null) return;

            var fade = view.RootFade;
            if (fade != null) fade.alpha = 1f;

            if (view.SkipButton != null)
            {
                if (view.SkipButton.targetGraphic is Image face)
                {
                    face.sprite = GuxuUiArt.SecondaryButton;
                    if (face.sprite && face.sprite.border.sqrMagnitude > 0) face.type = Image.Type.Sliced;
                }
                view.SkipButton.onClick.RemoveAllListeners();
                if (onSkip != null) GuxuUiAudio.AddButtonListener(view.SkipButton, () => onSkip());
            }

            if (view.Incoming != null) view.Incoming.color = Color.clear;
            if (view.Outgoing != null) view.Outgoing.color = Color.clear;
            if (view.Title != null) view.Title.gameObject.SetActive(false);
            IsPlaying = true;
        }

        /// <summary>逐帧推进整段镜头。调用方负责协程生命周期与跳过信号。</summary>
        public IEnumerator Play(Func<bool> skipped, bool openingTitle, bool holdForHome)
        {
            if (view == null || shots == null) yield break;

            var total = 0f;
            for (var i = 0; i < shots.Length; i++) total += shots[i].duration;

            var elapsedTotal = 0f;
            for (var index = 0; index < shots.Length; index++)
            {
                if (skipped != null && skipped()) yield break;
                var shot = shots[index];

                if (index > 0) CarryIncomingToOutgoing();
                FillIncoming(shot);
                view.SetTitleVisible(openingTitle && index == 0);

                for (var elapsed = 0f; elapsed < shot.duration; elapsed += Mathf.Max(Time.unscaledDeltaTime, 0.0001f))
                {
                    if (skipped != null && skipped()) yield break;
                    Sample(shot, index, elapsed, elapsedTotal, total, holdForHome);
                    yield return null;
                }

                elapsedTotal += shot.duration;
            }

            IsPlaying = false;
        }

        public void RevealHome(Func<bool> currentPage)
        {
            transform.SetAsLastSibling();
            if (view.SkipButton) view.SkipButton.gameObject.SetActive(false);
            StartCoroutine(FadeIntoHome(currentPage));
        }

        IEnumerator FadeIntoHome(Func<bool> currentPage)
        {
            const float duration = .46f;
            for (float t = 0; t < duration && currentPage(); t += Time.unscaledDeltaTime)
            {
                view.RootFade.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / duration);
                yield return null;
            }
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void CarryIncomingToOutgoing()
        {
            var outgoing = view.Outgoing;
            var incoming = view.Incoming;
            if (outgoing == null || incoming == null) return;

            outgoing.texture = incoming.texture;
            outgoing.uvRect = incoming.uvRect;
            outgoing.color = Color.white;
            outgoingPose = incomingPose;
            ApplyPose(outgoing, outgoingPose);
        }

        void FillIncoming(GuxuStoryData.Shot shot)
        {
            var incoming = view.Incoming;
            if (incoming == null) return;

            incoming.texture = GuxuStoryData.Texture(shot.atlas);
            incoming.uvRect = GuxuStoryData.ShotUv(shot, incoming.texture);
            view.ApplyShotText(shot.title, shot.speaker, shot.subtitle);

            if (view.Runes != null)
            {
                view.Runes.gameObject.SetActive(shot.motion == 1 || shot.motion == 2 || shot.motion == 4 || shot.motion == 6);
                view.Runes.Kind = shot.motion == 1 || shot.motion == 4 ? 0 : shot.motion == 2 ? 6 : 1;
            }
        }

        void Sample(GuxuStoryData.Shot shot, int index, float elapsed, float elapsedTotal, float total, bool holdForHome)
        {
            var incoming = view.Incoming;
            var p = Mathf.Clamp01(elapsed / shot.duration);
            var ease = Mathf.SmoothStep(0f, 1f, p);
            var transition = Mathf.Clamp01(elapsed / (index == 0 ? .56f : shot.dissolve));
            var blend = shot.motion == 1 ? transition * transition : shot.motion == 2 ? 1f - (1f - transition) * (1f - transition) : Mathf.SmoothStep(0f, 1f, transition);
            var life = elapsedTotal + elapsed;

            if (incoming != null)
            {
                incoming.color = new Color(1f, 1f, 1f, index == 0 && holdForHome ? Mathf.Lerp(.45f, 1f, blend) : blend);
                incomingPose = GuxuStoryData.CameraPose(shot, elapsed);
                ApplyPose(incoming, incomingPose);
                var focus = Vector2.Scale(shot.focus - Vector2.one * .5f, incoming.rectTransform.rect.size);
                if (view.Runes != null) view.Runes.rectTransform.anchoredPosition = focus;
                if (view.Glow != null) view.Glow.rectTransform.anchoredPosition = focus;
                if (view.GateTrace != null) view.GateTrace.rectTransform.anchoredPosition = focus;
                if (view.SealHaze != null) view.SealHaze.rectTransform.anchoredPosition = focus;
            }
            if (index > 0 && blend < 1f && view.Outgoing != null) ApplyPose(view.Outgoing, outgoingPose);

            if (view.RootFade != null) view.RootFade.alpha = holdForHome ? 1f : Mathf.SmoothStep(0f, 1f, (total - life) / .52f);

            if (view.Captions != null)
            {
                view.Captions.alpha = Mathf.SmoothStep(0f, 1f, (elapsed - .10f) / .34f)
                    * Mathf.SmoothStep(0f, 1f, (shot.duration - elapsed) / .28f);
            }

            if (view.Title != null)
            {
                view.Title.alpha = Mathf.SmoothStep(0f, 1f, (elapsed - .20f) / .54f)
                    * Mathf.SmoothStep(0f, 1f, (2.6f - elapsed) / .58f);
                if (view.TitleRect != null) view.TitleRect.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.02f, ease);
            }

            if (view.Runes != null)
            {
                var effectPhase = shot.motion == 2 ? Mathf.Clamp01(elapsed / 3.2f) : Mathf.Lerp(0.2f, 0.72f, p);
                view.Runes.Sample(effectPhase, elapsed * 0.35f);
                var spellScale = shot.motion == 1 ? 1.8f : shot.motion == 2 ? 2.6f : shot.motion == 4 ? .55f : .75f;
                view.Runes.rectTransform.localScale = new Vector3(spellScale, spellScale * (shot.motion == 6 ? 1.6f : 1f), 1f);
                view.Runes.canvasRenderer.SetAlpha(blend * (shot.motion == 4 ? .20f : shot.motion == 6 ? .12f : .14f));
            }

            if (view.Glow != null)
            {
                view.Glow.color = shot.motion == 1
                    ? new Color(0.59f, 0.32f, 1f, 0.20f * blend)
                    : new Color(1f, 0.76f, 0.26f, shot.motion == 4 || shot.motion == 5 || shot.motion == 6 ? (0.10f + 0.08f * Mathf.Sin(elapsed * 2f)) * blend : 0f);
            }

            SampleAtmosphere(shot, life, blend, elapsed);
            SampleEffects(shot, elapsed, p, blend);

            if (view.Bloom != null)
            {
                var pulse = shot.motion == 2 ? Mathf.Exp(-elapsed * 6f) * .35f
                    : shot.motion == 1 ? Mathf.Sin(Mathf.Clamp01(elapsed / .70f) * Mathf.PI) * .22f
                    : shot.motion == 3 ? Mathf.Exp(-elapsed * 2f) * .23f : 0f;
                view.Bloom.color = shot.motion == 1 ? new Color(0.66f, 0.4f, 1f, pulse)
                    : shot.motion == 3 ? new Color(0.42f, 0.85f, 1f, pulse)
                    : new Color(1f, 0.82f, 0.48f, pulse);
                view.Bloom.rectTransform.localScale = Vector3.one * (0.75f + p * 0.6f);
            }

            view.SetProgress(life / total);
        }

        void ApplyPose(RawImage art, Vector3 pose)
        {
            if (!art.texture || !view.Viewport) return;
            var viewport = view.Viewport.rect.size;
            float ratio = art.texture.width * art.uvRect.width / (art.texture.height * art.uvRect.height);
            var size = new Vector2(Mathf.Max(viewport.x, viewport.y * ratio), Mathf.Max(viewport.y, viewport.x / ratio));
            var room = (size * pose.z - viewport) * .5f;
            var rect = art.rectTransform;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * pose.z;
            rect.anchoredPosition = new Vector2(Mathf.Clamp(pose.x, -room.x, room.x), Mathf.Clamp(pose.y, -room.y, room.y));
        }

        void SampleAtmosphere(GuxuStoryData.Shot shot, float life, float blend, float elapsed)
        {
            var viewport = view.Viewport.rect.size;
            var mist = view.Mist;
            if (mist != null)
            {
                for (var i = 0; i < mist.Length; i++)
                {
                    if (mist[i] == null) continue;
                    float height = viewport.y * (shot.motion == 3 ? .34f : .45f);
                    mist[i].rectTransform.anchoredPosition = new Vector2(-240f + i * 170f + Mathf.Sin(life * 0.14f + i) * 75f, height + i % 2 * 72f + Mathf.Cos(life * 0.16f + i) * 18f);
                    mist[i].color = shot.motion == 1 ? new Color(0.34f, 0.20f, 0.50f, 0.13f) : new Color(0.70f, 0.86f, 0.91f, .11f);
                }
            }

            var dust = view.Dust;
            if (dust == null) return;
            for (var i = 0; i < dust.Length; i++)
            {
                if (dust[i] == null) continue;
                var x = Mathf.Repeat(i * 131.7f + Mathf.Sin(life * .27f + i) * 26f, viewport.x) - viewport.x * .5f;
                var direction = shot.motion == 2 ? -1f : 1f;
                var y = Mathf.Repeat(i * 79.3f + life * direction * (12f + i % 5 * 4f), viewport.y) - viewport.y * .5f;
                dust[i].rectTransform.anchoredPosition = new Vector2(x, y);
                var tint = shot.motion == 1 ? new Color(0.78f, 0.47f, 1f)
                    : shot.motion == 3 ? new Color(0.5f, 0.9f, 1f)
                    : new Color(1f, 0.84f, 0.48f);
                tint.a = Mathf.Lerp(.07f, .26f, Mathf.Pow(Mathf.Sin(life * 1.6f + i), 2f)) * (shot.motion == 4 ? .35f : 1f);
                dust[i].color = tint;
            }
        }

        void SampleEffects(GuxuStoryData.Shot shot, float elapsed, float progress, float blend)
        {
            var viewport = view.Viewport.rect.size;
            if (view.CloudVeil != null)
            {
                bool reveal = shot.motion == 3;
                view.CloudVeil.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-90f, 72f, progress), viewport.y * (reveal ? Mathf.Lerp(-.08f, -.42f, progress) : -.28f));
                view.CloudVeil.color = new Color(.80f, .94f, 1f, (reveal ? Mathf.Lerp(.52f, .07f, progress) : shot.motion == 0 ? .23f : .05f) * blend);
            }
            if (view.GateTrace != null)
            {
                float strength = shot.motion == 1 ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed - .18f) / 2.8f)) * .65f : 0f;
                view.GateTrace.color = new Color(1f, .87f, .92f, strength * blend);
                view.GateTrace.rectTransform.localScale = new Vector3(Mathf.Lerp(.5f, 1.25f, progress), Mathf.Lerp(.32f, 1.15f, progress), 1f);
            }
            if (view.SealHaze != null)
            {
                float strength = shot.motion == 6 ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((progress - .06f) / .88f)) * .44f : shot.motion == 4 ? .13f : 0f;
                view.SealHaze.color = new Color(1f, .93f, .71f, strength * blend);
                view.SealHaze.rectTransform.localScale = Vector3.one * (shot.motion == 4 ? .38f : Mathf.Lerp(.74f, 1.14f, progress));
            }
            if (view.Fragments == null) return;
            for (int i = 0; i < view.Fragments.Length; i++)
            {
                var fragment = view.Fragments[i];
                if (fragment == null) continue;
                float fall = Mathf.Max(0, elapsed - i * .11f);
                fragment.rectTransform.anchoredPosition = new Vector2((i % 4 - 1.5f) * 79f + (i % 2 == 0 ? -1f : 1f) * fall * 49f, viewport.y * (.41f - i % 3 * .09f) - fall * fall * 137f);
                fragment.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 41f + fall * 65f);
                fragment.color = new Color(1, .88f, .69f, shot.motion == 2 ? Mathf.SmoothStep(0f, .65f, fall * 8f) * (1f - Mathf.Clamp01((fall - .9f) / .95f)) * blend : 0f);
            }
        }

    }
}
