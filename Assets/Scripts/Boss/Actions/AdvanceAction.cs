using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Acción de movimiento que acerca al jefe hacia Val hasta la distancia de confort sin hacer daño por contacto.
/// </summary>
[Serializable]
public class AdvanceAction : BossAction
{
    [Min(0.1f)] public float speed = 4f;
    [Min(0.2f)] public float maxDuration = 2.5f;

    public override string Title => "Avanzar hacia jugador";
    protected override float BodyDuration => maxDuration;
    public override Color TimelineColor => new Color(0.25f, 0.72f, 0.55f);

    protected override IEnumerator Run(BossContext ctx)
    {
        if (ctx == null || ctx.rb == null || !ctx.HasLivingPlayer)
            yield break;

        float comfortDistance = ctx.boss != null ? ctx.boss.ComfortDistance : 8f;
        float elapsed = 0f;
        float checkWindowStart = 0f;
        float checkWindowStartX = ctx.rb.position.x;

        ctx.SetContactDamage(false);
        SetWalking(ctx, true);
        ctx.IsMoveOrdered = true;

        try
        {
            while (elapsed < maxDuration)
            {
                if (ctx.boss == null || !ctx.boss.FightActive || !ctx.HasLivingPlayer)
                    break;

                float bossX = ctx.rb.position.x;
                float playerX = ctx.player.position.x;
                float diff = playerX - bossX;
                float absDiff = Mathf.Abs(diff);
                if (absDiff <= comfortDistance)
                    break;

                float dir = Mathf.Sign(diff);
                if (ctx.arena != null)
                {
                    if ((dir < 0f && bossX <= ctx.arena.LeftX + 0.05f) ||
                        (dir > 0f && bossX >= ctx.arena.RightX - 0.05f))
                        break;
                }

                ctx.FaceDirection(dir);
                float velocity = speed * Mathf.Max(0.1f, ctx.speedMultiplier);
                ctx.rb.linearVelocity = new Vector2(dir * velocity, ctx.rb.linearVelocity.y);

                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();

                if (velocity > 1f && elapsed - checkWindowStart >= 1.0f)
                {
                    if (Mathf.Abs(ctx.rb.position.x - checkWindowStartX) < 0.15f)
                    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                        ctx.SetActionEndReason("blocked");
#endif
                        break;
                    }

                    checkWindowStart = elapsed;
                    checkWindowStartX = ctx.rb.position.x;
                }
            }
        }
        finally
        {
            ctx.StopHorizontal();
            ctx.SetContactDamage(false);
            SetWalking(ctx, false);
        }
    }
}
