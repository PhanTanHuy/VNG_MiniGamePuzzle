
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LevelVisualEffect : MonoBehaviour
{
    public static LevelVisualEffect Instance { get; private set; }

    public enum EffectType
    {
        MatXich,
        SecretPlanet,
        Parked,
        Matched,
    }

    [System.Serializable]
    public class ParticlePool
    {
        public EffectType effectType;
        public ParticleSystem prefab;
        public int poolSize = 5;

        [HideInInspector] public Queue<ParticleSystem> pool = new Queue<ParticleSystem>();
    }

    [Header("Particle Pools")]
    [SerializeField] private ParticlePool[] particlePools;

    [Header("Result Panel Animation")]
    [SerializeField] private float resultPanelScaleDuration = 0.35f;

    [Header("Scale Animation")]
    [SerializeField] private float rockAnimationDuration = 3f;
    [SerializeField] private float planetAnimationDuration = 2f;
    [SerializeField] private float bounceScale = 1.15f;

    [Header("Domino Spawn Animation")]
    [SerializeField] private float totalSpawnDuration = 3f;
    [SerializeField] private float individualAnimationDuration = 0.45f;

    private ParkingPlanet parkingPlanet;

    // Lưu scale gốc của các ô trước khi đặt về 0.
    private readonly Dictionary<Transform, Vector3> originalScales = new Dictionary<Transform, Vector3>();

    private class SpawnTarget
    {
        public Transform target;
        public Vector3 originalScale;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeParticlePools();
    }

    private void Start()
    {
        if (LevelManager.Instance != null && LevelManager.Instance.currentLevelDesign != null)
            parkingPlanet = LevelManager.Instance.currentLevelDesign.ParkingPlanet;
    }

    private void InitializeParticlePools()
    {
        foreach (ParticlePool particlePool in particlePools)
        {
            if (particlePool.prefab == null)
            {
                Debug.LogWarning("LevelVisualEffect: Chưa gán Prefab cho " + particlePool.effectType);
                continue;
            }

            for (int i = 0; i < particlePool.poolSize; i++)
            {
                ParticleSystem particle = Instantiate(particlePool.prefab);
                particlePool.pool.Enqueue(particle);
            }
        }
    }

    // =====================================================
    // SCALE ANIMATION
    // =====================================================

    public IEnumerator PlayRockSpawnAnimation(Transform target)
    {
        if (target == null) yield break;

        yield return PlayScaleAnimation(target, rockAnimationDuration);
    }

    public IEnumerator PlayPlanetSpawnAnimation(Transform target)
    {
        if (target == null) yield break;

        yield return PlayScaleAnimation(target, planetAnimationDuration);
    }

    private IEnumerator PlayScaleAnimation(Transform target, float duration)
    {
        if (target == null) yield break;

        Vector3 originalScale = target.localScale;
        float bounceDuration = duration * 0.2f;
        float growDuration = duration * 0.4f;
        float shrinkDuration = duration * 0.4f;

        target.localScale = Vector3.zero;

        yield return ScaleTo(target, Vector3.zero, originalScale, growDuration);
        yield return ScaleTo(target, originalScale, originalScale * bounceScale, bounceDuration / 2f);
        yield return ScaleTo(target, originalScale * bounceScale, originalScale, bounceDuration / 2f + shrinkDuration);
    }

    private IEnumerator ScaleTo(Transform target, Vector3 startScale, Vector3 endScale, float duration)
    {
        if (target == null) yield break;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (target == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            target.localScale = Vector3.LerpUnclamped(startScale, endScale, smoothT);

            yield return null;
        }

        if (target != null)
            target.localScale = endScale;
    }

    // =====================================================
    // PARKING PLANET
    // =====================================================

    public void AddForceSpinParkingPlanet(Vector2 incoming, Vector2 point)
    {
        if (parkingPlanet != null)
            parkingPlanet.AddSpinForce(incoming, point);
    }

    public void SetParkingPlanet(ParkingPlanet target)
    {
        parkingPlanet = target;
    }

    // =====================================================
    // PARTICLE POOL
    // =====================================================

    public void PlayParticle(EffectType effectType, Vector2 position)
    {
        foreach (ParticlePool particlePool in particlePools)
        {
            if (particlePool.effectType != effectType || particlePool.pool.Count == 0)
                continue;

            ParticleSystem particle = particlePool.pool.Dequeue();

            particle.transform.position = position;
            particle.transform.rotation = Quaternion.identity;
            particle.Play();

            StartCoroutine(ReturnParticleToPool(particle, particlePool));
            return;
        }
    }

    private IEnumerator ReturnParticleToPool(ParticleSystem particle, ParticlePool particlePool)
    {
        yield return new WaitForSeconds(2f);

        if (particle != null)
        {
            particlePool.pool.Enqueue(particle);
        }
    }

    // =====================================================
    // DOMINO SPAWN ANIMATION
    // =====================================================

    public void BeginSpawnPreparation()
    {
        // Xóa dữ liệu của map trước, tránh giữ Transform cũ.
        originalScales.Clear();
    }

    public void SetSpawnScaleZero(Transform target)
    {
        if (target == null) return;

        // Chỉ lưu scale lần đầu, trước khi đặt về 0.
        if (!originalScales.ContainsKey(target))
            originalScales.Add(target, target.localScale);

        target.localScale = Vector3.zero;
    }

    public IEnumerator PlayDominoSpawnAnimations(List<Transform> targets)
    {
        if (targets == null || targets.Count == 0) yield break;

        List<SpawnTarget> validTargets = new List<SpawnTarget>();

        foreach (Transform target in targets)
        {
            if (target == null) continue;

            if (!originalScales.TryGetValue(target, out Vector3 originalScale))
            {
                Debug.LogWarning("LevelVisualEffect: Không tìm thấy scale gốc của " + target.name);
                continue;
            }

            validTargets.Add(new SpawnTarget
            {
                target = target,
                originalScale = originalScale
            });
        }

        if (validTargets.Count == 0) yield break;

        int count = validTargets.Count;

        float animationDuration = count == 1
            ? totalSpawnDuration
            : Mathf.Min(individualAnimationDuration, totalSpawnDuration);

        float startInterval = count > 1
            ? (totalSpawnDuration - animationDuration) / (count - 1)
            : 0f;

        // Đảm bảo toàn bộ mục tiêu bắt đầu từ scale 0.
        foreach (SpawnTarget item in validTargets)
        {
            if (item.target != null)
                item.target.localScale = Vector3.zero;
        }

        // Gọi animation lần lượt, không chờ animation trước kết thúc.
        for (int i = 0; i < count; i++)
        {
            SpawnTarget item = validTargets[i];
            StartCoroutine(PlayDelayedScaleAnimation(item, i * startInterval, animationDuration));
        }

        // Chờ animation cuối cùng hoàn tất.
        yield return new WaitForSeconds(totalSpawnDuration);
    }

    private IEnumerator PlayDelayedScaleAnimation(SpawnTarget item, float delay, float duration)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (item.target == null) yield break;

        yield return StartCoroutine(PlayDominoScaleAnimation(item.target, item.originalScale, duration));
    }

    private IEnumerator PlayDominoScaleAnimation(Transform target, Vector3 originalScale, float duration)
    {
        if (target == null) yield break;

        float growDuration = duration * 0.55f;
        float bounceUpDuration = duration * 0.2f;
        float bounceDownDuration = duration * 0.25f;

        yield return ScaleTo(target, Vector3.zero, originalScale, growDuration);
        yield return ScaleTo(target, originalScale, originalScale * bounceScale, bounceUpDuration);
        yield return ScaleTo(target, originalScale * bounceScale, originalScale, bounceDownDuration);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
    public IEnumerator PlayResultPanelAnimation(Transform target)
    {
        if (target == null) yield break;

        Vector3 originalScale = target.localScale;
        target.localScale = Vector3.zero;

        float elapsed = 0f;

        while (elapsed < resultPanelScaleDuration)
        {
            if (target == null) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / resultPanelScaleDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            target.localScale = Vector3.LerpUnclamped(Vector3.zero, originalScale, smoothT);

            yield return null;
        }

        if (target != null)
            target.localScale = originalScale;
    }
}
