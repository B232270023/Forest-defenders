using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Enemy))]
public sealed class EnemyAnimationDriver : MonoBehaviour
{
    private const string DirectionParameter = "Direction";
    private const string MovingParameter = "Moving";
    private const string DeadParameter = "Dead";

    private static readonly string[] WalkStates =
    {
        "Base Layer.Walk_Down",
        "Base Layer.Walk_Up",
        "Base Layer.Walk_Left",
        "Base Layer.Walk_Right"
    };

    [SerializeField, Min(0f)] private float referenceWalkSpeed;

    private Animator animator;
    private int lastWalkDirection = -1;
    private Enemy enemy;
    private Vector3 lastPosition;
    private int directionHash;
    private int movingHash;
    private int deadHash;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        enemy = GetComponent<Enemy>();
        directionHash = Animator.StringToHash(DirectionParameter);
        movingHash = Animator.StringToHash(MovingParameter);
        deadHash = Animator.StringToHash(DeadParameter);
        ResetForReuse();
    }

    private void LateUpdate()
    {
        Vector3 currentPosition = transform.position;
        Vector3 movement = currentPosition - lastPosition;
        lastPosition = currentPosition;

        if (animator == null || Time.timeScale <= 0f)
            return;

        if (enemy == null || enemy.IsDead)
        {
            animator.SetBool(movingHash, false);
            animator.SetBool(deadHash, true);
            lastWalkDirection = -1;
            KeepState("Base Layer.Idle");
            return;
        }

        animator.SetBool(deadHash, false);
        if (movement.sqrMagnitude <= 0.00000001f)
        {
            animator.SetBool(movingHash, false);
            lastWalkDirection = -1;
            KeepState("Base Layer.Idle");
            return;
        }

        float x = Mathf.Abs(movement.x);
        float y = Mathf.Abs(movement.y);
        bool steadyWalk = referenceWalkSpeed > 0f;
        bool horizontal = x > y;
        if (steadyWalk && lastWalkDirection >= 0)
        {
            // Stay on the current axis near a diagonal so tiny heading changes
            // around a curve don't flip the Guardian's pose back and forth.
            horizontal = lastWalkDirection >= 2 ? x * 1.12f > y : x > y * 1.12f;
        }

        int direction = horizontal ? (movement.x < 0f ? 2 : 3) : (movement.y < 0f ? 0 : 1);
        bool wasWalking = lastWalkDirection >= 0;
        lastWalkDirection = direction;
        if (steadyWalk)
            animator.speed = Mathf.Clamp(enemy.MoveSpeed / referenceWalkSpeed, .5f, 2f);

        animator.SetInteger(directionHash, direction);
        animator.SetBool(movingHash, true);
        KeepState(WalkStates[direction], steadyWalk && wasWalking);
    }

    public void ResetForReuse()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (enemy == null)
            enemy = GetComponent<Enemy>();

        lastPosition = transform.position;
        lastWalkDirection = -1;
        if (animator == null)
            return;

        if (!animator.enabled)
            animator.enabled = true;
        animator.Rebind();
        animator.speed = 1f;
        animator.SetInteger(directionHash, 0);
        animator.SetBool(movingHash, false);
        animator.SetBool(deadHash, false);
        if (animator.gameObject.activeInHierarchy)
        {
            animator.Play("Base Layer.Idle", 0, 0f);
            animator.Update(0f);
        }
    }

    private void KeepState(string fullPath, bool preservePhase = false)
    {
        var state = animator.GetCurrentAnimatorStateInfo(0);
        int stateHash = Animator.StringToHash(fullPath);
        if (state.fullPathHash == stateHash) return;

        float phase = preservePhase && state.loop ? Mathf.Repeat(state.normalizedTime, 1f) : 0f;
        animator.Play(stateHash, 0, phase);
    }

    private void OnDisable()
    {
        // The Animator is already disabled during this callback. Avoid state writes that log warnings.
        if (animator == null || !animator.isActiveAndEnabled)
            return;

        animator.SetBool(movingHash, false);
        animator.SetBool(deadHash, true);
    }
}
