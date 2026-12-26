using System.Collections;
using UnityEngine;

public class LightObject : MonoBehaviour
{
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Objects")]
    [SerializeField] GameObject lights;
    [SerializeField] GameObject model;

    [Header("Emission")]
    [SerializeField] Color onEmissionColor = Color.white;
    [SerializeField] Color offEmissionColor = Color.black;

    [Header("State")]
    public bool IsOn = true;
    public bool IsPowered = true;
    public bool IsBroken = false;

    private float recoveryTime = -1f;
    private Coroutine recovery;

    public bool IsLit => isActiveAndEnabled && IsOn && IsPowered && !IsBroken;

    public Vector3 BulbPosition
    {
        get
        {
            Light bulb = lights != null ? lights.GetComponentInChildren<Light>() : null;
            return bulb != null ? bulb.transform.position : transform.position;
        }
    }

    Renderer[] _modelRenderers;
    MaterialPropertyBlock _propertyBlock;

    void Awake()
    {
        _modelRenderers = model != null ? model.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();

        ApplyLightState();
    }

    public void ToggleLight(bool isOn)
    {
        IsOn = isOn;

        ApplyLightState();
    }

    public bool TryBreakLight(float delay)
    {
        if (!IsLit)
            return false;

        IsBroken = true;
        recoveryTime = Time.time + Mathf.Max(0f, delay);
        StartRecovery();
        ApplyLightState();
        return true;
    }

    void OnEnable()
    {
        if (recoveryTime >= 0f)
            StartRecovery();
    }

    void OnDisable()
    {
        if (recovery != null)
        {
            StopCoroutine(recovery);
            recovery = null;
        }
    }

    private void StartRecovery()
    {
        if (recoveryTime > Time.time)
            recovery = StartCoroutine(FixLightAfterDelay());
        else
            RestoreLight();
    }

    public void SetPower(bool isPowered)
    {
        IsPowered = isPowered;

        ApplyLightState();
    }

    void ApplyLightState()
    {
        bool lightIsOn = IsPowered && IsOn && !IsBroken;

        if (lights != null && lights.activeSelf != lightIsOn)
        {
            lights.SetActive(lightIsOn);
        }

        foreach (Renderer modelRenderer in _modelRenderers ?? System.Array.Empty<Renderer>())
        {
            _propertyBlock ??= new MaterialPropertyBlock();
            modelRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(EmissionColorId, lightIsOn ? onEmissionColor : offEmissionColor);
            modelRenderer.SetPropertyBlock(_propertyBlock);
        }
    }

    private IEnumerator FixLightAfterDelay()
    {
        yield return new WaitForSeconds(recoveryTime - Time.time);
        RestoreLight();
    }

    private void RestoreLight()
    {
        recovery = null;
        recoveryTime = -1f;
        IsBroken = false;
        ApplyLightState();
    }
}
