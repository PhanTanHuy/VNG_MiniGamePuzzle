
using UnityEngine;

public class SecretPlanet : MonoBehaviour
{
    private GameObject hiddenPlanet;

    public bool IsBroken { get; private set; }

    public void SetHiddenPlanet(GameObject planet)
    {
        hiddenPlanet = planet;

        if (hiddenPlanet != null)
            hiddenPlanet.SetActive(false);
        IsBroken = false;
        gameObject.SetActive(true);
    }

    public void BreakSecretPlanet()
    {
        if (IsBroken) return;

        IsBroken = true;

        gameObject.SetActive(false);

        if (hiddenPlanet != null)
            hiddenPlanet.SetActive(true);

        Debug.Log("Secret Planet Broken!");
    }

    public void ResetSecretPlanet()
    {
        IsBroken = false;

        if (hiddenPlanet != null)
            hiddenPlanet.SetActive(false);

        gameObject.SetActive(true);
    }
}
