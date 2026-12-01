using UnityEngine;

namespace Project.Scripts.Combat.Projectiles
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WindSlashImpactEffect : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private Sprite[] frames;
        private float frameDuration;
        private float frameTimer;
        private int currentFrame;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = 5;
        }

        public static void Play(
            Sprite[] frames,
            Vector2 position,
            Quaternion rotation,
            Vector3 scale,
            float frameDuration)
        {
            if (frames == null || frames.Length == 0)
                return;

            GameObject effectObject = new("WindSlashImpact");
            effectObject.transform.SetPositionAndRotation(position, rotation);
            effectObject.transform.localScale = scale;

            WindSlashImpactEffect effect =
                effectObject.AddComponent<WindSlashImpactEffect>();
            effect.Initialize(frames, frameDuration);
        }

        private void Initialize(Sprite[] frames, float frameDuration)
        {
            this.frames = frames;
            this.frameDuration = Mathf.Max(0.01f, frameDuration);
            spriteRenderer.sprite = frames[0];
        }

        private void Update()
        {
            frameTimer += Time.deltaTime;
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                currentFrame++;
                if (currentFrame >= frames.Length)
                {
                    Destroy(gameObject);
                    return;
                }

                spriteRenderer.sprite = frames[currentFrame];
            }
        }
    }
}
