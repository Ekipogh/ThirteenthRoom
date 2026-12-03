using UnityEngine;

// Animator callbacks must live on the Animator's GameObject.
public class PlayerHandIK : MonoBehaviour
{
    public PlayerHandController Owner;
    void OnAnimatorIK(int layer) { if (Owner != null && Owner.isActiveAndEnabled) Owner.ApplyIK(layer); }
}
