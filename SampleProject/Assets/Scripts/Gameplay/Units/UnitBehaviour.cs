using UnityEngine;
using System;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))]
public class UnitBehaviour : MonoBehaviour
{
    public enum UnitState
    {
        Moving,
        Attacking,
        Idle
    }

    public enum Team
    {
        PlayerTeam,
        EnemyTeam
    }

    private string Name;
    private string Description;

    private float AttackRate;

    private float Range;

    private float MovementSpeed;

    private Team unitTeam;

    public int timesAttacked = 0;

    //Current player sate varibles
    public UnitState currentState;
    private NavMeshAgent agentComponent;

    //Variables for attacking
    private float timeOfLastAttack;
    private UnitBehaviour currentTarget = null;

    //Variables for movement
    private Vector3 targetPosition;

    private UnitBunddle bundle;

    //Unit data, kept for the attack sounds
    private UnitDataSO data;

    //Variables for animations

    private Animator animator;

    //Variables for effects

    public GameObject AttackEffect;
    public GameObject HitEffect;

    private const string k_isMoving = "IsWalking";
    private const string k_isIdle = "IsIdle";
    private const string k_isAttacking = "Attack";

    private int m_isMovingHash;
    private int m_isIdleHash;
    private int m_isAttackingHash;

    void Awake()
    {
        agentComponent = GetComponent<NavMeshAgent>();

        animator = GetComponentInChildren<Animator>();

        m_isMovingHash = Animator.StringToHash(k_isMoving);
        m_isIdleHash = Animator.StringToHash(k_isIdle);
        m_isAttackingHash = Animator.StringToHash(k_isAttacking);
    }
    void Update()
    {
        if (currentState == UnitState.Attacking)
        {
            if (Time.time - timeOfLastAttack >= AttackRate)
            {
                Attack();
            }
        }
    }

    public void Spawn(Vector3 Position, Team UnitTeam, UnitDataSO Data, UnitBunddle Bundle)
    {
        this.bundle = Bundle;
        data = Data;

        Name = Data.Name;
        Description = Data.Description;
        AttackRate = Data.AttackRate;
        Range = Data.Range;
        MovementSpeed = Data.MovementSpeed;

        this.transform.position = Position;
        unitTeam = UnitTeam;
        targetPosition = transform.position;

        currentState = UnitState.Idle;
    }

    public void Respawn(Vector3 Position)
    {
        agentComponent.Warp(Position);

        timesAttacked = 0;
        currentTarget = null;
        SetState(UnitState.Idle);
    }

    public void Damage(float Damage)
    {
        timesAttacked++;
        bundle.Hit(Damage);
        HitEffect.GetComponent<ParticleSystem>().Play();
    }

    public void SetTarget(UnitBehaviour target)
    {
        currentTarget = target;
    }

    public void Attack()
    {
        timeOfLastAttack = Time.time;

        if (currentTarget)
        {
            currentTarget.Damage(bundle.GetPercentDamage());

            animator.SetTrigger(m_isAttackingHash);
            animator.SetBool(m_isMovingHash, false);
            animator.SetBool(m_isIdleHash, false);
            AttackEffect.GetComponent<ParticleSystem>().Play();

            if (UnitAudioManager.Instance != null)
                UnitAudioManager.Instance.PlayAttack(data);
        }
    }

    public void SetState(UnitState NewState)
    {
        currentState = NewState;
        if (NewState == UnitState.Moving)
        {
            animator.SetBool(m_isMovingHash, true);
            animator.SetBool(m_isIdleHash, false);
        }
        else if (NewState == UnitState.Idle)
        {
            animator.SetBool(m_isIdleHash, true);
            animator.SetBool(m_isMovingHash, false);
        }
    }

    public void SetTargetPosition(Vector3 NewTargetPosition)
    {
        agentComponent.SetDestination(NewTargetPosition);
    }

    public Team GetTeam()
    {
        return unitTeam;
    }

    public float GetRange()
    {
        return Range;
    }

    public UnitBunddle GetBundle()
    {
        return bundle;
    }
}