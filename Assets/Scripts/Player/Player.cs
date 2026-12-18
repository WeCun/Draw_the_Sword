using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>驱动玩家移动、攻击与冲刺状态，死亡和暂停期间不接收战斗输入。</summary>
public class Player : Entity
{
    public float moveSpeed;
    
    [Header("Jump")]
    public float initialJumpForce;
    public float jumpForce;
    
    [Header("DoubleJump")]
    public float doubleJumpForce;
    public float maxJumpTime;
    public int jumpCount = 1;
    
    [Header("Dash")]
    public float dashSpeed;
    public float dashTime;
    public float dashCooldown;
    public float DashRemaining { get; private set; }
    public TrailRenderer swordTrail;
    public SwordArts Arts { get; internal set; }
    public CombatFeedback Feedback { get; private set; }
    public float DashCooldown => dashCooldown * Arts.DashRecovery;
    public Vector2 Feet => groundCheck.position;
    // 第九层的枝台只承接落脚，不能用作滑墙、挡住火羽或卡住苦无。
    private const int BoughMask = 1 << 9;
    private Collider2D _body;
    private Collider2D _droppingThrough;
    
    [Header("Wall Jump")]
    public Vector2 wallJumpForce;
    public float wallJumpDuration;
    
    [Header("TimeCooldown")]
    public float cooldownFactor;
    public float timeTransitionSpeed;
    
    public PlayerAttackController attackController;
    public bool isAttacking = false;

    
    #region State
    
    public PlayerStateMachine stateMachine { get; private set; }
    public PlayerIdleState idleState { get; private set; }
    public PlayerMoveState moveState { get; private set; }
    public PlayerJumpState jumpState { get; private set; }
    public PlayerFallState fallState { get; private set; }
    public PlayerAirAttackState AirAttack { get; private set; }
    public PlayerThunderState Thunder { get; private set; }
    public PlayerDashState dashState { get; private set; }
    public PlayerWallSlide wallSlide { get; private set; }
    public PlayerWallJunpState wallJump { get; private set; }
    public PlayerPrimaryAttackState primaryAttack { get; private set; }
    public PlayerAimState aimState { get; private set; }
    public PlayerDoubleJumpState doubleJump { get; private set; }
    public PlayerDieState dieState { get; private set; }
    #endregion
    public float dashDir { get; private set; }
    public Transform attackCheck;
    public Vector2 groundCheckSize;
    
    protected  override void Awake()
    {
        base.Awake();
        _body = GetComponent<Collider2D>();
        Feedback = GetComponent<CombatFeedback>();
        stateMachine = new PlayerStateMachine();
        Thunder = new PlayerThunderState(this, stateMachine);
        idleState = new PlayerIdleState(this, stateMachine, "Idle");
        moveState = new PlayerMoveState(this, stateMachine, "Move");
        jumpState = new PlayerJumpState(this, stateMachine, "Jump");
        fallState = new PlayerFallState(this, stateMachine, "Jump");
        AirAttack = new PlayerAirAttackState(this, stateMachine);
        dashState = new PlayerDashState(this, stateMachine, "Dash");
        wallSlide = new PlayerWallSlide(this, stateMachine, "WallSlide");
        wallJump = new PlayerWallJunpState(this, stateMachine, "WallJump");
        primaryAttack = new PlayerPrimaryAttackState(this, stateMachine, "Attack");
        aimState = new PlayerAimState(this, stateMachine, "Aim");
        doubleJump = new PlayerDoubleJumpState(this, stateMachine, "Jump");
        dieState = new PlayerDieState(this, stateMachine, "Die");
    }

    protected  override void Start()
    {
        base.Start();
        stateMachine.Initialize(idleState);
        attackController = new PlayerAttackController();
    }

    
    protected  override void Update()
    {
        base.Update();
        if (stats.IsDead || Time.timeScale == 0) return;
        if (_droppingThrough != null)
        {
            // 接触面有物理间隙，下一帧可能还没执行物理步。用落地探针的余量判定是否已完全离开。
            Bounds body = _body.bounds;
            body.Expand(groundCheckSize.y * 2);
            if (!body.Intersects(_droppingThrough.bounds))
            {
                Physics2D.IgnoreCollision(_body, _droppingThrough, false);
                _droppingThrough = null;
            }
        }
        DashRemaining = Mathf.Max(0, DashRemaining - Time.deltaTime);
        // 落雷可以衔接普攻及冲刺，瞄准时保留原有的松键投掷操作。
        bool canAct = stateMachine.currentState != Thunder && stateMachine.currentState != aimState;
        if (canAct && Input.GetKeyDown(KeyCode.Q) && Arts.Focus == Arts.Cost)
            stateMachine.ChangeState(Thunder);
        else if (canAct && Input.GetKeyDown(KeyCode.LeftShift) && DashRemaining == 0)
        {
            DashRemaining = DashCooldown;
            dashDir = Input.GetAxisRaw("Horizontal");

            if (dashDir == 0)
                dashDir = facingDir;
            
            stateMachine.ChangeState(dashState);
        }
        stateMachine.currentState.Update();
    }
    
    /// <summary>空中释放落雷时先寻找招式范围内的地表，跨越深沟时保留空中释放位置。</summary>
    public Vector2 ThunderOrigin()
    {
        var ground = Physics2D.Raycast(Feet + Vector2.up * 0.15f, Vector2.down, 4.8f, whatIsGround | BoughMask);
        return ground.collider != null ? ground.point : Feet;
    }

    public void AnimationTrigger() => stateMachine.currentState.AnimationFinish();

    /// <summary>实体地面和枝台均可落脚，穿越中的枝台不恢复跳跃次数。</summary>
    public override bool GroundDetected()
    {
        var floor = Physics2D.OverlapBox(Feet, groundCheckSize, 0, whatIsGround | BoughMask);
        return floor != null && floor != _droppingThrough && (!floor.usedByEffector || Feet.y >= floor.bounds.max.y);
    }

    /// <summary>只放行脚下的单向枝台，下一层仍然能正常接住玩家。</summary>
    internal bool TryDropThrough()
    {
        var branch = Physics2D.OverlapBox(Feet, groundCheckSize, 0, BoughMask);
        if (branch == null) return false;
        _droppingThrough = branch;
        Physics2D.IgnoreCollision(_body, branch);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, -5f);
        return true;
    }
    
    public IEnumerator DeadCanvas()
    {
        yield return new WaitForSeconds(1f);
        GameObject.Find("Canvas").GetComponent<UI>().GameOverOfDead();
    }
    
    protected override void OnDrawGizmos()
    {
        Gizmos.DrawLine(wallCheck.position, new Vector3(wallCheck.position.x + wallCheckDis * facingDir, wallCheck.position.y));
        
        //地面检测
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        
        
        if (isAttacking)
        {
            Gizmos.color = Color.red;
            Vector2 position = new Vector2(attackCheck.position.x + attackController.attackConfig.offsetX, attackCheck.position.y + attackController.attackConfig.offsetY);
            switch (attackController.attackConfig.shape)
            {
                case AttackShape.Circle:
                    Gizmos.DrawWireSphere(position, attackController.attackConfig.range);
                    break;
                case AttackShape.Rectangle:
                    Gizmos.DrawWireCube(position, attackController.attackConfig.size);
                    break;
            }
        }

    }
}
