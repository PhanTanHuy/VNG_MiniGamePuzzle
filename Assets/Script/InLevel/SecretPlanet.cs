
using UnityEngine;

public class SecretPlanet : MonoBehaviour
{
    public void BreakSecretPlanet()
    {
        gameObject.SetActive(false);
    }

    public void ResetSecretPlanet()
    {
        gameObject.SetActive(true);
    }
}
