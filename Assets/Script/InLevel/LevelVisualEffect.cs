
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class LevelVisualEffect : MonoBehaviour
{
    public static LevelVisualEffect Instance { get; private set; }

    public enum EffectType
    {
        MatXich,
        SecretPlanet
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

    private ParkingPlanet parkingPlanet;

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

    public void AddForceSpinParkingPlanet(Vector2 incoming, Vector2 point)
    {
        if (parkingPlanet != null)
        {
            parkingPlanet.AddSpinForce(incoming, point);
        }
    }

    public void PlayParticle(EffectType effectType, Vector2 position)
    {
        foreach (ParticlePool particlePool in particlePools)
        {
            if (particlePool.effectType != effectType || particlePool.pool.Count == 0) continue;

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

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
