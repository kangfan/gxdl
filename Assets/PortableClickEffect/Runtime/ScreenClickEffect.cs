using UnityEngine;

namespace PortableClickEffect
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class ScreenClickEffect : MonoBehaviour
    {
        [SerializeField] private Camera effectCamera;
        [SerializeField] private bool autoPlayInput = true;

        private const float Duration = 0.52f;
        private static readonly int AnimationState = Animator.StringToHash("Base Layer.New Animation");
        private RectTransform canvasRect;
        private Transform effect;
        private Animator animator;
        private ParticleSystem[] particles;
        private float hideAt;
        private bool initialized;

        private void Awake()
        {
            if (transform.childCount == 0)
            {
                Debug.LogError("ScreenClickEffect requires its effect prefab as the first child.", this);
                enabled = false;
                return;
            }

            effect = transform.GetChild(0);
            effect.gameObject.SetActive(false);
            Canvas canvas = GetComponent<Canvas>();
            canvasRect = (RectTransform)canvas.transform;
            if (effectCamera == null)
                effectCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

            animator = effect.GetComponent<Animator>();
            if (effectCamera == null || animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError("ScreenClickEffect requires a rendering camera and an Animator controller on its first child.", this);
                enabled = false;
                return;
            }

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = effectCamera;
            canvas.planeDistance = Mathf.Min(
                Mathf.Max(1f, effectCamera.nearClipPlane + 0.01f),
                Mathf.Lerp(effectCamera.nearClipPlane, effectCamera.farClipPlane, 0.99f));
            foreach (Transform child in effect.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = gameObject.layer;

            if ((effectCamera.cullingMask & (1 << gameObject.layer)) == 0)
                Debug.LogWarning("ScreenClickEffect camera does not render this object's layer; enable it in the camera Culling Mask.", this);

            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            particles = effect.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem particle in particles)
            {
                ParticleSystem.MainModule main = particle.main;
                main.useUnscaledTime = true;
            }
            initialized = true;
        }

        private void Update()
        {
            if (effect.gameObject.activeSelf && Time.unscaledTime >= hideAt)
                effect.gameObject.SetActive(false);

#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (!autoPlayInput)
                return;

            // Touch input also synthesizes mouse events; consume only one path.
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase != TouchPhase.Began)
                        continue;
                    Play(touch.position);
                    break;
                }
                return;
            }

            if (Input.GetMouseButtonDown(0))
                Play(Input.mousePosition);
#endif
        }

        public void Play(Vector2 screenPosition)
        {
            if (!initialized || !isActiveAndEnabled || effectCamera == null)
                return;

            Canvas.ForceUpdateCanvases();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPosition, effectCamera, out Vector2 localPosition))
                return;

            effect.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            effect.gameObject.SetActive(true);
            animator.Play(AnimationState, 0, 0f);
            animator.Update(0f);
            foreach (ParticleSystem particle in particles)
            {
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                particle.Play(false);
            }
            hideAt = Time.unscaledTime + Duration;
        }

        private void OnDisable()
        {
            if (effect != null)
                effect.gameObject.SetActive(false);
        }
    }
}
