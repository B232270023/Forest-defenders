using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(TowerArcher))]
public sealed class ArcherIdleAnimation : MonoBehaviour
{
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private static readonly int BlinkTrigger = Animator.StringToHash("Blink");

    private Animator animator;
    private TowerArcher tower;
    private bool hadTarget;
    private float nextBlinkTime;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        tower = GetComponent<TowerArcher>();
        ScheduleNextBlink();
    }

    private void Update()
    {
        bool hasTarget = tower != null && tower.IsAttacking;

        // Begin an attack pose as soon as a target enters range.
        if (hasTarget && !hadTarget)
            PlayAttack();

        hadTarget = hasTarget;

        // Blink only while relaxed; the dedicated one-shot clip returns to Idle.
        if (!hasTarget && animator != null &&
            animator.GetCurrentAnimatorStateInfo(0).IsName("Idle") &&
            Time.time >= nextBlinkTime)
        {
            animator.ResetTrigger(BlinkTrigger);
            animator.SetTrigger(BlinkTrigger);
            ScheduleNextBlink();
        }
    }

    public void PlayAttack()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(BlinkTrigger);
        animator.SetTrigger(AttackTrigger);
        ScheduleNextBlink();
    }

    private void ScheduleNextBlink()
    {
        nextBlinkTime = Time.time + Random.Range(3.5f, 6.0f);
    }
}
