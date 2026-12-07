
using UnityEngine;

public class FogToggle : MonoBehaviour
{
    [Header("Fog VFX")]
    public ParticleSystem[] fogEffects;

    private bool isFogOn = true;

    void Start()
    {
        SetFog(isFogOn);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            isFogOn = !isFogOn;
            SetFog(isFogOn);
        }
    }

    void SetFog(bool state)
    {
        foreach (ParticleSystem fog in fogEffects)
        {
            if (fog == null) continue;

            if (state)
                fog.Play();
            else
                fog.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
