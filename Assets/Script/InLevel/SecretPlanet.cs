
using System.Collections;
using UnityEngine;

public class SecretPlanet : MonoBehaviour
{
    private Planet hiddenPlanet;
    private Coroutine breakCoroutine;

    [Header("Animation Settings")]
    [SerializeField] private float totalDuration = 0.5f;
    [SerializeField] private float secretBounceScale = 1.15f;
    [SerializeField] private float planetBounceScale = 1.1f;

    public bool IsBroken { get; private set; }

    public void SetHiddenPlanet(Planet planet)
    {
        hiddenPlanet = planet;

        if (hiddenPlanet != null)
        {
            planet.imageSpritePlanet.gameObject.SetActive(false);
            Destroy(hiddenPlanet.block);
            //hiddenPlanet.transform.localScale = Vector3.zero;
        }

        IsBroken = false;
        transform.localScale = Vector3.one;
        gameObject.SetActive(true);
    }

    public void BreakSecretPlanet()
    {
        if (IsBroken) return;

        IsBroken = true;

        if (breakCoroutine != null) StopCoroutine(breakCoroutine);
        breakCoroutine = StartCoroutine(BreakAnimation());
    }

    private IEnumerator BreakAnimation()
    {
        float secretBounceDuration = totalDuration * 0.15f;
        float secretShrinkDuration = totalDuration * 0.25f;
        float planetAppearDuration = totalDuration * 0.3f;
        float planetBounceDuration = totalDuration * 0.3f;

        Vector3 originalScale = Vector3.one;
        Vector3 secretBigScale = originalScale * secretBounceScale;

        yield return ScaleAnimation(transform, originalScale, secretBigScale, secretBounceDuration);

        yield return ScaleAnimation(transform, secretBigScale, Vector3.zero, secretShrinkDuration);

        if (hiddenPlanet != null)
        {
            hiddenPlanet.transform.localScale = Vector3.zero;
            hiddenPlanet.imageSpritePlanet.gameObject.SetActive(true);

            Transform planetTransform = hiddenPlanet.transform;

            yield return ScaleAnimation(planetTransform, Vector3.zero, originalScale, planetAppearDuration);

            yield return ScaleAnimation(planetTransform, originalScale, originalScale * planetBounceScale, planetBounceDuration * 0.5f);
            yield return ScaleAnimation(planetTransform, originalScale * planetBounceScale, originalScale, planetBounceDuration * 0.5f);
        }

        gameObject.SetActive(false);

        breakCoroutine = null;

        Debug.Log("Secret Planet Broken!");
    }

    private IEnumerator ScaleAnimation(Transform target, Vector3 startScale, Vector3 endScale, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            if (target != null)
            {
                target.localScale = Vector3.LerpUnclamped(startScale, endScale, t);
            }

            yield return null;
        }

        if (target != null) target.localScale = endScale;
    }

    public void ResetSecretPlanet()
    {
        if (breakCoroutine != null)
        {
            StopCoroutine(breakCoroutine);
            breakCoroutine = null;
        }

        IsBroken = false;

        if (hiddenPlanet != null)
        {
            hiddenPlanet.imageSpritePlanet.gameObject.SetActive(true);
        }

        transform.localScale = Vector3.one;
        gameObject.SetActive(true);
    }
}
