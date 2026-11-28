public class IdleState : EnemyState
{
    public IdleState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        enemy.Agent.isStopped = true;
        enemy.SetMovementState(0);
    }

    public override void Tick(float deltaTime)
    {
        if (enemy.CanSeePlayer())
        {
            enemy.TransitionTo(new ChaseState(enemy));
        }
    }
}