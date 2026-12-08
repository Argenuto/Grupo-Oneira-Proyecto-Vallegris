using System.Collections;
using UnityEngine;

public enum MoveTarget
{
    ArenaLeft,
    ArenaRight,
    PlayerX,
    Offset
}

/// <summary>
/// Datos y utilidades compartidas que reciben las acciones al ejecutarse.
/// </summary>
public class BossContext
{
    public BossController boss;
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public Animator animator;
    public BossArena arena;
    public Transform player;
    public PlayerController playerController;
    public ContactDamage contact;
    public AudioSource audioSource;
    public float speedMultiplier = 1f;
    public float minimumTelegraphDuration = 0.25f;
    public bool LastMoveWasBlocked { get; private set; }
    public bool IsMoveOrdered { get; set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public string CurrentActionEndReason { get; private set; }
    private BossAction currentAction;
    private float currentActionStartTime;
    private float currentActionStartX;
    public string CurrentActionName => currentAction != null ? BossDebug.ActionName(currentAction) : "none";
    public float CurrentActionStartX => currentActionStartX;
#endif

    public Vector2 Position => rb != null ? rb.position : boss != null ? (Vector2)boss.transform.position : Vector2.zero;
    public bool HasLivingPlayer
    {
        get
        {
            if (player == null)
                return false;

            Health playerHealth = player.GetComponentInParent<Health>();
            return playerHealth == null || !playerHealth.IsDead;
        }
    }

    public float ResolveX(MoveTarget target, float offset)
    {
        switch (target)
        {
            case MoveTarget.ArenaLeft:
                return arena != null ? arena.LeftX : Position.x;
            case MoveTarget.ArenaRight:
                return arena != null ? arena.RightX : Position.x;
            case MoveTarget.PlayerX:
                return player != null ? player.position.x : Position.x;
            default:
                return Position.x + offset;
        }
    }

    public void FaceDirection(float dir)
    {
        if (sprite != null && Mathf.Abs(dir) > 0.01f)
        {
            sprite.flipX = dir > 0f;

            if (boss != null && boss.projectileSpawn != null)
            {
                Transform spawn = boss.projectileSpawn;
                Vector3 localPosition = spawn.localPosition;
                localPosition.x = Mathf.Abs(localPosition.x) * (sprite.flipX ? 1f : -1f);
                spawn.localPosition = localPosition;
            }
        }
    }

    /// <summary>
    /// Orienta al jefe hacia el jugador (si está vivo). Usa la misma convención de FaceDirection.
    /// </summary>
    public void FacePlayer()
    {
        if (!HasLivingPlayer)
            return;

        FaceDirection(player.position.x - Position.x);
    }

    public void SetContactDamage(bool on)
    {
        if (contact != null) contact.SetEnabled(on);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void BeginAction(BossAction action)
    {
        currentAction = action;
        CurrentActionEndReason = null;
        currentActionStartTime = Time.time;
        currentActionStartX = Position.x;
    }

    public void EndAction(BossAction action)
    {
        if (currentAction == action)
        {
            currentAction = null;
            CurrentActionEndReason = null;
        }
    }

    /// <summary>
    /// Fuerza el cierre y registro de la acción activa cuando la corrutina se cancela externamente.
    /// </summary>
    public void ForceEndActiveAction(string reason)
    {
        if (currentAction == null)
            return;

        BossAction ended = currentAction;
        string finalReason = !string.IsNullOrEmpty(CurrentActionEndReason) ? CurrentActionEndReason : reason;
        float velEnd = rb != null ? rb.linearVelocity.x : 0f;
        BossDebug.ActionEnded(ended, Time.time - currentActionStartTime, true, finalReason,
                              currentActionStartX, Position.x, velEnd);
        currentAction = null;
        CurrentActionEndReason = null;
    }

    public void SetActionEndReason(string reason)
    {
        if (currentAction != null && CurrentActionEndReason == null)
            CurrentActionEndReason = reason;
    }
#endif

    public void StopHorizontal()
    {
        IsMoveOrdered = false;
        if (rb != null)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    /// <summary>
    /// Camina en X hasta llegar (o hasta agotar el timeout o quedar bloqueado).
    /// </summary>
    public IEnumerator MoveToX(float x, float speed, float timeout = 8f, bool faceMovement = true)
    {
        LastMoveWasBlocked = false;
        if (rb == null)
            yield break;

        if (arena != null)
            x = Mathf.Clamp(x, arena.LeftX, arena.RightX);

        float t = 0f;
        float checkWindowStart = 0f;
        float checkWindowStartX = rb.position.x;
        IsMoveOrdered = true;

        try
        {
            while (t < timeout)
            {
                if (boss == null || !boss.FightActive)
                    break;

                float diff = x - rb.position.x;
                float velocity = speed * speedMultiplier;
                if (Mathf.Abs(diff) <= Mathf.Max(0.05f, velocity * Time.fixedDeltaTime))
                    break;

                float dir = Mathf.Sign(diff);
                if (faceMovement)
                    FaceDirection(dir);
                rb.linearVelocity = new Vector2(dir * velocity, rb.linearVelocity.y);

                t += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();

                if (velocity > 1f && t - checkWindowStart >= 1.0f)
                {
                    if (Mathf.Abs(rb.position.x - checkWindowStartX) < 0.15f)
                    {
                        LastMoveWasBlocked = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                        SetActionEndReason("blocked");
#endif
                        break;
                    }

                    checkWindowStart = t;
                    checkWindowStartX = rb.position.x;
                }
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!LastMoveWasBlocked && t >= timeout && Mathf.Abs(x - rb.position.x) > Mathf.Max(0.05f, speed * speedMultiplier * Time.fixedDeltaTime))
                SetActionEndReason("timeout");
#endif
        }
        finally
        {
            StopHorizontal();
        }
    }
}
