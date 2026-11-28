using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class TreeWindPhase : MonoBehaviour
{
    static readonly int WindState = Animator.StringToHash("Base Layer.WindSway");

    void Start()
    {
        var animator = GetComponent<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;

        Vector3 p = transform.position;
        float seed = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f) * 43758.5453f;
        float phase = Mathf.Repeat(seed, 1f);
        float speedVariation = Mathf.Repeat(seed * 1.618f, 1f);
        animator.speed = 0.92f + speedVariation * 0.16f;
        animator.Play(WindState, 0, phase);
    }
}
