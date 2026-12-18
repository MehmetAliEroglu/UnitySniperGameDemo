using UnityEngine;
using UnityEngine.AI;

public class navmeshagent : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, Attack } // Idle yerine Patrol dedik
    public EnemyState currentState;

    [Header("References")]
    public NavMeshAgent agent;
    public Transform player;
    public LayerMask playerLayer;

    [Header("Patrol Settings")]
    public Transform[] patrolPoints; // Devriye noktalarý listesi
    public float patrolSpeed = 3.5f; // Devriye hýzý (Yavaþ)
    private int currentPointIndex = 0; // Hangi noktaya gidiyor?
    public float waitTimeAtPoint = 2f; // Noktaya varýnca kaç saniye beklesin?
    private float waitTimer = 0f;      // Sayaç

    [Header("AI Settings")]
    public float chaseSpeed = 6f;   // Kovalama hýzý (Hýzlý)
    public float sightRange = 15f;
    public float attackRange = 3f;
    public float timeBetweenAttacks = 1.5f;

    bool alreadyAttacked;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // Player'ý tag ile bulma garantisi (Hata önleyici)
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        // Hata kontrolü: Nokta eklemeyi unutursan uyarsýn
        if (patrolPoints.Length == 0)
        {
            Debug.LogWarning("UYARI: EnemyAI scriptine Patrol Points (Noktalar) atanmadý!");
        }

        currentState = EnemyState.Patrol;

        // Ýlk noktaya doðru yola çýksýn (Eðer nokta varsa)
        if (patrolPoints.Length > 0)
            agent.SetDestination(patrolPoints[currentPointIndex].position);
    }

    private void Update()
    {
        if (player == null) return; // Player yoksa çalýþma
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return; // oldu veya NavMesh disinda: komut gonderme

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // --- DURUM KONTROLÜ ---
        if (distanceToPlayer > sightRange)
        {
            currentState = EnemyState.Patrol;
        }
        else if (distanceToPlayer <= sightRange && distanceToPlayer > attackRange)
        {
            currentState = EnemyState.Chase;
        }
        else if (distanceToPlayer <= attackRange)
        {
            currentState = EnemyState.Attack;
        }

        // --- HAREKET ---
        switch (currentState)
        {
            case EnemyState.Patrol:
                PatrolBehavior();
                break;
            case EnemyState.Chase:
                ChaseBehavior();
                break;
            case EnemyState.Attack:
                AttackBehavior();
                break;
        }
    }

    void PatrolBehavior()
    {
        if (patrolPoints.Length == 0) return;

        agent.speed = patrolSpeed;

        // Hedef noktanýn pozisyonu
        Vector3 targetPosition = patrolPoints[currentPointIndex].position;
        float distanceToTarget = Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z),
                                              new Vector3(targetPosition.x, 0, targetPosition.z));

        // --- MANTIÐI DEÐÝÞTÝRDÝK ---

        // 1. Hedefe vardýk mý? (1 metreden az kaldýysa)
        if (distanceToTarget < 1.0f)
        {
            // Vardýysak durdur (Dönmeyi engeller)
            agent.isStopped = true;

            // Sayacý çalýþtýr
            waitTimer += Time.deltaTime;

            // Bekleme süresi doldu mu?
            if (waitTimer >= waitTimeAtPoint)
            {
                // Bir sonraki noktaya geç
                GoToNextPoint();

                // Sayacý sýfýrla
                waitTimer = 0f;

                // Hareketi tekrar baþlat
                agent.isStopped = false;
            }
        }
        else
        {
            // 2. Hedefe varmadýysak yürümeye devam et
            agent.isStopped = false;

            // SADECE hedef deðiþtiyse veya durduysa komut gönder (Spam'i önler)
            if (agent.destination != targetPosition)
            {
                agent.SetDestination(targetPosition);
            }
        }
    }

    void GoToNextPoint()
    {
        // Bir sonraki noktaya geç (Index'i artýr)
        // % operatörü (Modulo) sayesinde liste bitince baþa (0'a) döner
        currentPointIndex = (currentPointIndex + 1) % patrolPoints.Length;

        agent.SetDestination(patrolPoints[currentPointIndex].position);
    }

    void ChaseBehavior()
    {
        agent.isStopped = false;
        agent.speed = chaseSpeed; // Hýzlanarak kovalasýn
        agent.SetDestination(player.position);
    }

    void AttackBehavior()
    {
        agent.SetDestination(transform.position); // Dur
        transform.LookAt(player); // Dön

        if (!alreadyAttacked)
        {
            Debug.Log("Düþman Vurdu!");
            // Hasar verme kodu buraya...

            alreadyAttacked = true;
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }
    }

    void ResetAttack()
    {
        alreadyAttacked = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Devriye noktalarýný da çizelim (Görmek kolay olsun)
        if (patrolPoints != null)
        {
            Gizmos.color = Color.blue;
            foreach (Transform point in patrolPoints)
            {
                if (point != null) 
                    Gizmos.DrawSphere(point.position, 0.5f);
            }
        }
    }
}