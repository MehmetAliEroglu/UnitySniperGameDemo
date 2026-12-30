using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    [System.Serializable]
    public enum State { Idle, Patrol, Alert, Chase, Attack }

    [Header("AI Settings")]
    public State currentState = State.Patrol;
    public Transform[] patrolPoints;
    private int patrolIndex = 0;

    [Header("Detection Settings")]
    public float sightRange = 15f;
    public float attackRange = 8f;
    public float fieldOfView = 90f; // Görüþ açýsý
    public LayerMask obstacleLayer = -1; // Engeller için layer

    [Header("Timing Settings")]
    public float alertTime = 5f;
    public float attackCooldown = 1f;
    public float idleWaitTime = 2f;

    private float alertTimer = 0f;
    private float attackTimer = 0f;
    private float idleTimer = 0f;
    private Transform player;
    private NavMeshAgent agent;
    private Vector3 lastKnownPlayerPosition;
    private bool hasValidPatrolPoints = false;

    [SerializeField] private string patrolTag = "PatrolPoint"; // fallback tag

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // Player'ý bul
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
        else
            Debug.LogError("Player bulunamadý! 'Player' tag'ine sahip obje var mý?");

        // NavMeshAgent ayarlarý
        if (agent != null)
        {
            agent.stoppingDistance = attackRange * 0.8f; // Attack range'den biraz daha yakýn dur
            agent.autoBraking = true;
            agent.autoRepath = true;
        }

        // Patrol noktalarýný kontrol et
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            hasValidPatrolPoints = true;
            // Ýlk patrol noktasýna git
            if (currentState == State.Patrol || currentState == State.Idle)
            {
                agent.SetDestination(patrolPoints[0].position);
                currentState = State.Patrol;
            }
        }
        else
        {
            Debug.LogWarning($"{gameObject.name}: Patrol noktalarý atanmamýþ, Idle modda kalacak");
            currentState = State.Idle;
        }
    }

    void Update()
    {
        if (player == null || agent == null) return;

        // Timer'larý güncelle
        alertTimer += Time.deltaTime;
        attackTimer += Time.deltaTime;
        idleTimer += Time.deltaTime;

        switch (currentState)
        {
            case State.Idle:
                Idle();
                break;
            case State.Patrol:
                Patrol();
                break;
            case State.Alert:
                Alert();
                break;
            case State.Chase:
                Chase();
                break;
            case State.Attack:
                Attack();
                break;
        }
    }

    void Idle()
    {
        // Belirli süre bekle, sonra patrol'e geç
        agent.SetDestination(transform.position);

        if (CanSeePlayer())
        {
            ChangeState(State.Chase);
        }
        else if (idleTimer >= idleWaitTime && hasValidPatrolPoints)
        {
            ChangeState(State.Patrol);
        }
    }

    void Patrol()
    {
        if (!hasValidPatrolPoints)
        {
            ChangeState(State.Idle);
            return;
        }

        // Hedefe ulaþtý mý kontrol et
        if (!agent.pathPending && agent.remainingDistance < 1f)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            if (patrolPoints[patrolIndex] != null)
                agent.SetDestination(patrolPoints[patrolIndex].position);
        }

        // Player'ý görüyor mu?
        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = player.position;
            ChangeState(State.Chase);
        }
    }

    void Alert()
    {
        // Son bilinen pozisyona git
        if (Vector3.Distance(transform.position, lastKnownPlayerPosition) > 2f)
        {
            agent.SetDestination(lastKnownPlayerPosition);
        }
        else
        {
            agent.SetDestination(transform.position); // Yerinde dur ve ara
        }

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = player.position;
            ChangeState(State.Chase);
        }
        else if (alertTimer >= alertTime)
        {
            // Patrol'e geri dön ya da idle'a geç
            if (hasValidPatrolPoints)
                ChangeState(State.Patrol);
            else
                ChangeState(State.Idle);
        }
    }

    void Chase()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Player'ý takip et
        agent.SetDestination(player.position);
        lastKnownPlayerPosition = player.position;

        if (distanceToPlayer <= attackRange)
        {
            ChangeState(State.Attack);
        }
        else if (!CanSeePlayer())
        {
            ChangeState(State.Alert);
        }
    }

    void Attack()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Durma mesafesinde kal
        agent.SetDestination(transform.position);

        // Player'a bak
        Vector3 lookDirection = (player.position - transform.position).normalized;
        lookDirection.y = 0; // Y ekseninde dönmeyi engelle
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(lookDirection), Time.deltaTime * 5f);
        }

        // Saldýrý cooldown'u
        if (attackTimer >= attackCooldown)
        {
            PerformAttack();
            attackTimer = 0f;
        }

        // Mesafe kontrolü
        if (distanceToPlayer > attackRange)
        {
            ChangeState(State.Chase);
        }
        else if (!CanSeePlayer())
        {
            ChangeState(State.Alert);
        }
    }

    void PerformAttack()
    {
        // Saldýrý animasyonu ve hasar sistemi buraya
        Debug.Log($"{gameObject.name}: Player'a saldýrýyor!");

        // Raycast ile gerçekten isabet ediyor mu kontrol et
        Vector3 fireDirection = (player.position - transform.position).normalized;
        if (Physics.Raycast(transform.position + Vector3.up, fireDirection, out RaycastHit hit, attackRange))
        {
            if (hit.collider.CompareTag("Player"))
            {
                Debug.Log("Player vuruldu!");
                // Player'a hasar ver
                // hit.collider.GetComponent<PlayerHealth>()?.TakeDamage(damage);
            }
        }
    }

    bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Mesafe kontrolü
        if (distanceToPlayer > sightRange)
            return false;

        // Görüþ açýsý kontrolü
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);
        if (angleToPlayer > fieldOfView / 2f)
            return false;

        // Raycast ile engel kontrolü
        Vector3 rayOrigin = transform.position + Vector3.up * 1.5f; // Göz seviyesi
        Vector3 rayDirection = (player.position + Vector3.up - rayOrigin).normalized;

        if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit hit, distanceToPlayer, obstacleLayer))
        {
            // Eðer raycast player'a çarptýysa görebiliyor
            return hit.collider.CompareTag("Player");
        }

        return true; // Engel yoksa görebiliyor
    }

    void ChangeState(State newState)
    {
        if (currentState == newState) return;
        if (newState == State.Chase && currentState != State.Attack) GameEvents.RaiseDetection();

        // State deðiþimi sýrasýnda timer'larý sýfýrla
        switch (newState)
        {
            case State.Idle:
                idleTimer = 0f;
                break;
            case State.Alert:
                alertTimer = 0f;
                break;
        }

        currentState = newState;
        Debug.Log($"{gameObject.name}: State changed to {newState}");
    }

    // Debug için görselleþtirme
    void OnDrawGizmosSelected()
    {
        // Sight range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        // Attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Field of view
        Gizmos.color = Color.blue;
        Vector3 leftBoundary = Quaternion.AngleAxis(-fieldOfView / 2f, Vector3.up) * transform.forward * sightRange;
        Vector3 rightBoundary = Quaternion.AngleAxis(fieldOfView / 2f, Vector3.up) * transform.forward * sightRange;
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary);

        // Patrol points
        if (patrolPoints != null && patrolPoints.Length > 1)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] != null)
                {
                    Gizmos.DrawWireSphere(patrolPoints[i].position, 1f);
                    if (i < patrolPoints.Length - 1 && patrolPoints[i + 1] != null)
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[i + 1].position);
                    else if (i == patrolPoints.Length - 1 && patrolPoints[0] != null)
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[0].position);
                }
            }
        }
    }
}