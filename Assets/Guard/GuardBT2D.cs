using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(Rigidbody2D))]
public class GuardBT2D : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform[] patrolPoints;
    public TMP_Text stateLabel;

    [Header("Speeds")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 3.5f;

    [Header("Distances")]
    public float standShootDistance = 2.5f;
    public float moveShootDistance = 5f;
    public float lockOnDistance = 8f;
    public float loseSightDistance = 12f;

    [Header("Vision")]
    public LayerMask visionMask = ~0; // by default, raycast against everything

    private enum GuardMode
    {
        Idle,
        Patrol,
        Chase,
        MoveShoot,
        StandShoot,
        Search,
        ReturnToPatrol
    }

    // Runtime state
    private Rigidbody2D rb;
    private BTNode root;

    private GuardMode currentMode = GuardMode.Idle;

    private int patrolIndex;
    private bool isReturningToPath;
    private Vector2 returnPoint;

    private bool hasLastSeen;
    private Vector2 lastSeenPosition;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        BuildBehaviorTree();
    }

    private void Update()
    {
        if (root == null)
            return;

        // Tick the root node each frame.
        root.Tick();

        // Update the visible state label above the guard.
        UpdateStateLabel();
    }

    // ------------------------------------------------------------------------
    // Behavior tree construction
    // ------------------------------------------------------------------------

    private void BuildBehaviorTree()
    {
        var canSeePlayer = new ConditionNode(CanSeePlayer);
        var hasLastSeenCondition = new ConditionNode(() => hasLastSeen);

        var standAndShoot = new SequenceNode(new List<BTNode>
        {
            new ConditionNode(() => DistanceToPlayer() <= standShootDistance),
            new ActionNode(StandShootAction)
        });

        var moveAndShoot = new SequenceNode(new List<BTNode>
        {
            new ConditionNode(() =>
                DistanceToPlayer() > standShootDistance &&
                DistanceToPlayer() <= moveShootDistance),
            new ActionNode(MoveShootAction)
        });

        var chasePlayer = new SequenceNode(new List<BTNode>
        {
            new ConditionNode(() =>
                DistanceToPlayer() > moveShootDistance &&
                DistanceToPlayer() <= lockOnDistance),
            new ActionNode(ChaseAction)
        });

        // Engage subtree: choose the most appropriate combat behavior
        var combatSelector = new SelectorNode(new List<BTNode>
        {
            standAndShoot,
            moveAndShoot,
            chasePlayer
        });

        var engagePlayer = new SequenceNode(new List<BTNode>
        {
            canSeePlayer,
            combatSelector
        });

        var searchLastSeen = new SequenceNode(new List<BTNode>
        {
            hasLastSeenCondition,
            new ActionNode(SearchLastSeenAction)
        });

        var patrol = new ActionNode(PatrolAction);

        // Root: select highest-priority branch that can run
        root = new SelectorNode(new List<BTNode>
        {
            engagePlayer,
            searchLastSeen,
            patrol
        });
    }

    // ------------------------------------------------------------------------
    // Sensing helpers
    // ------------------------------------------------------------------------

    private float DistanceToPlayer()
    {
        if (player == null)
            return Mathf.Infinity;

        return Vector2.Distance(transform.position, player.position);
    }

    /// <summary>
    /// Checks whether the guard has line of sight to the player.
    /// Uses Physics2D.RaycastAll to handle self-collisions and walls.
    /// </summary>
    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        float distance = DistanceToPlayer();
        if (distance > loseSightDistance)
            return false;

        Vector2 origin = transform.position;
        Vector2 direction = ((Vector2)player.position - origin).normalized;

        // Visualize the ray in the Scene view
        Debug.DrawLine(origin, player.position, Color.cyan);

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, distance, visionMask);

        Transform firstHit = null;

        foreach (var hit in hits)
        {
            if (!hit.collider)
                continue;

            // Ignore the guard's own collider
            if (hit.collider.transform == transform)
                continue;

            firstHit = hit.collider.transform;
            break;
        }

        if (firstHit == null)
            return false;

        // If the first thing we hit is not the player, line of sight is blocked
        if (firstHit != player)
            return false;

        // Player is visible; update last seen data
        hasLastSeen = true;
        lastSeenPosition = player.position;
        return true;
    }

    // ------------------------------------------------------------------------
    // Mode & label helpers
    // ------------------------------------------------------------------------

    private void SetMode(GuardMode mode)
    {
        if (mode == currentMode)
            return;

        currentMode = mode;
    }

    private void UpdateStateLabel()
    {
        if (stateLabel == null)
            return;

        string text = currentMode == GuardMode.ReturnToPatrol
            ? "RETURN"
            : currentMode.ToString().ToUpperInvariant();

        stateLabel.text = text;
    }

    // ------------------------------------------------------------------------
    // Return-to-patrol helpers
    // ------------------------------------------------------------------------

    /// <summary>
    /// Computes the closest point on the patrol path to the guard,
    /// and sets the internal state so the guard will move back to that point.
    /// </summary>
    private void StartReturnToPatrol()
    {
        if (patrolPoints == null || patrolPoints.Length < 2)
            return;

        Vector2 p = transform.position;
        float bestDistSqr = float.PositiveInfinity;
        Vector2 bestPoint = p;
        int bestSegmentEndIndex = 0;

        int count = patrolPoints.Length;

        for (int i = 0; i < count; i++)
        {
            Vector2 a = patrolPoints[i].position;
            Vector2 b = patrolPoints[(i + 1) % count].position; // closed loop

            Vector2 ab = b - a;
            float abSqr = ab.sqrMagnitude;
            if (abSqr < 0.0001f)
                continue;

            float t = Vector2.Dot(p - a, ab) / abSqr;
            t = Mathf.Clamp01(t);

            Vector2 proj = a + t * ab;
            float distSqr = (p - proj).sqrMagnitude;

            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                bestPoint = proj;
                bestSegmentEndIndex = t < 0.5f ? i : (i + 1) % count;
            }
        }

        returnPoint = bestPoint;
        patrolIndex = bestSegmentEndIndex;
        isReturningToPath = true;
    }

    // ------------------------------------------------------------------------
    // Action nodes
    // ------------------------------------------------------------------------

    /// <summary>
    /// Patrols between the configured patrol points.
    /// If coming from combat/search, first returns to the patrol path.
    /// </summary>
    private NodeState PatrolAction()
    {
        // Phase 0: coming back from other states to the patrol path
        if (!isReturningToPath && currentMode != GuardMode.Patrol)
        {
            StartReturnToPatrol();
        }

        // Phase 1: move back to the closest point on the patrol path
        if (isReturningToPath)
        {
            SetMode(GuardMode.ReturnToPatrol);

            Vector2 toTarget = returnPoint - (Vector2)transform.position;
            if (toTarget.magnitude < 0.05f)
            {
                isReturningToPath = false;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                rb.linearVelocity = toTarget.normalized * patrolSpeed;
                return NodeState.Running;
            }
        }

        // Phase 2: regular patrol between waypoints
        SetMode(GuardMode.Patrol);

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            rb.linearVelocity = Vector2.zero;
            return NodeState.Failure;
        }

        Vector2 waypoint = patrolPoints[patrolIndex].position;
        Vector2 dir = waypoint - (Vector2)transform.position;

        if (dir.magnitude < 0.1f)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
        }
        else
        {
            rb.linearVelocity = dir.normalized * patrolSpeed;
        }

        return NodeState.Running;
    }

    /// <summary>
    /// Stand still and "shoot" at the player when in close range.
    /// </summary>
    private NodeState StandShootAction()
    {
        SetMode(GuardMode.StandShoot);
        rb.linearVelocity = Vector2.zero;

        if (player != null)
        {
            Debug.DrawLine(transform.position, player.position, Color.red);
        }

        return NodeState.Running;
    }

    /// <summary>
    /// Move toward the player while "shooting" at mid range.
    /// </summary>
    private NodeState MoveShootAction()
    {
        if (player == null)
            return NodeState.Failure;

        SetMode(GuardMode.MoveShoot);

        Vector2 dir = player.position - transform.position;
        rb.linearVelocity = dir.normalized * chaseSpeed;

        Debug.DrawLine(transform.position, player.position, Color.yellow);

        return NodeState.Running;
    }

    /// <summary>
    /// Chase the player when out of shooting distance but still visible.
    /// </summary>
    private NodeState ChaseAction()
    {
        if (player == null)
            return NodeState.Failure;

        SetMode(GuardMode.Chase);

        Vector2 dir = player.position - transform.position;
        rb.linearVelocity = dir.normalized * chaseSpeed;

        return NodeState.Running;
    }

    /// <summary>
    /// Move toward the last seen player position when vision is lost.
    /// </summary>
    private NodeState SearchLastSeenAction()
    {
        if (!hasLastSeen)
            return NodeState.Failure;

        SetMode(GuardMode.Search);

        Vector2 toTarget = lastSeenPosition - (Vector2)transform.position;
        if (toTarget.magnitude < 0.1f)
        {
            hasLastSeen = false;
            rb.linearVelocity = Vector2.zero;
            return NodeState.Success;
        }

        rb.linearVelocity = toTarget.normalized * patrolSpeed;
        return NodeState.Running;
    }
}



// using System.Collections.Generic;
// using UnityEngine;
// using TMPro;

// [RequireComponent(typeof(Rigidbody2D))]
// public class GuardBT2D : MonoBehaviour
// {
//     [Header("References")]
//     public Transform player;
//     public Transform[] patrolPoints;
//     public TMP_Text stateLabel;

//     [Header("Speeds")]
//     public float patrolSpeed = 2f;
//     public float chaseSpeed = 3.5f;

//     [Header("Distances")]
//     public float standShootDistance = 2.5f;
//     public float moveShootDistance = 5f;
//     public float lockOnDistance = 8f;
//     public float loseSightDistance = 12f;

//     [Header("Vision")]
//     public LayerMask visionMask = ~0;

//     private enum GuardMode
//     {
//         Idle,
//         Patrol,
//         Chase,
//         MoveShoot,
//         StandShoot,
//         Search,
//         ReturnToPatrol
//     }

//     // Runtime state
//     private Rigidbody2D rb;
//     private BTNode root;

//     private GuardMode currentMode = GuardMode.Idle;

//     private int patrolIndex;
//     private bool isReturningToPath;
//     private Vector2 returnPoint;

//     private bool hasLastSeen;
//     private Vector2 lastSeenPosition;

//     private void Awake()
//     {
//         rb = GetComponent<Rigidbody2D>();
//     }

//     private void Start()
//     {
//         BuildBehaviorTree();
//     }

//     private void Update()
//     {
//         if (root == null)
//             return;

//         root.Tick();
//         UpdateStateLabel();
//     }

//     // ------------------------------------------------------------------------
//     // Behavior tree construction
//     // ------------------------------------------------------------------------

//     private void BuildBehaviorTree()
//     {
//         var canSeePlayer = new ConditionNode(CanSeePlayer);
//         var hasLastSeenCondition = new ConditionNode(() => hasLastSeen);

//         var standAndShoot = new SequenceNode(new List<BTNode>
//         {
//             new ConditionNode(() => DistanceToPlayer() <= standShootDistance),
//             new ActionNode(StandShootAction)
//         });

//         var moveAndShoot = new SequenceNode(new List<BTNode>
//         {
//             new ConditionNode(() =>
//                 DistanceToPlayer() > standShootDistance &&
//                 DistanceToPlayer() <= moveShootDistance),
//             new ActionNode(MoveShootAction)
//         });

//         var chasePlayer = new SequenceNode(new List<BTNode>
//         {
//             new ConditionNode(() =>
//                 DistanceToPlayer() > moveShootDistance &&
//                 DistanceToPlayer() <= lockOnDistance),
//             new ActionNode(ChaseAction)
//         });

//         var combatSelector = new SelectorNode(new List<BTNode>
//         {
//             standAndShoot,
//             moveAndShoot,
//             chasePlayer
//         });

//         var engagePlayer = new SequenceNode(new List<BTNode>
//         {
//             canSeePlayer,
//             combatSelector
//         });

//         var searchLastSeen = new SequenceNode(new List<BTNode>
//         {
//             hasLastSeenCondition,
//             new ActionNode(SearchLastSeenAction)
//         });

//         var patrol = new ActionNode(PatrolAction);

//         root = new SelectorNode(new List<BTNode>
//         {
//             engagePlayer,
//             searchLastSeen,
//             patrol
//         });
//     }

//     // ------------------------------------------------------------------------
//     // Sensing helpers
//     // ------------------------------------------------------------------------

//     private float DistanceToPlayer()
//     {
//         return player == null
//             ? Mathf.Infinity
//             : Vector2.Distance(transform.position, player.position);
//     }

//     private bool CanSeePlayer()
//     {
//         if (player == null)
//             return false;

//         float distance = DistanceToPlayer();
//         if (distance > loseSightDistance)
//             return false;

//         Vector2 origin = transform.position;
//         Vector2 direction = ((Vector2)player.position - origin).normalized;

//         // Visualize vision ray
//         Debug.DrawLine(origin, player.position, Color.cyan);

//         RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, distance, visionMask);

//         Transform firstHit = null;

//         foreach (var hit in hits)
//         {
//             if (!hit.collider)
//                 continue;

//             // Ignore the guard's own collider
//             if (hit.collider.transform == transform)
//                 continue;

//             firstHit = hit.collider.transform;
//             break;
//         }

//         if (firstHit == null)
//             return false;

//         // Line of sight is blocked by something else
//         if (firstHit != player)
//             return false;

//         hasLastSeen = true;
//         lastSeenPosition = player.position;
//         return true;
//     }

//     // ------------------------------------------------------------------------
//     // Mode & label helpers
//     // ------------------------------------------------------------------------

//     private void SetMode(GuardMode mode)
//     {
//         if (mode == currentMode)
//             return;

//         currentMode = mode;
//     }

//     private void UpdateStateLabel()
//     {
//         if (stateLabel == null)
//             return;

//         string text = currentMode == GuardMode.ReturnToPatrol
//             ? "RETURN"
//             : currentMode.ToString().ToUpperInvariant();

//         stateLabel.text = text;
//     }

//     // ------------------------------------------------------------------------
//     // Return-to-patrol helpers
//     // ------------------------------------------------------------------------

//     private void StartReturnToPatrol()
//     {
//         if (patrolPoints == null || patrolPoints.Length < 2)
//             return;

//         Vector2 p = transform.position;
//         float bestDistSqr = float.PositiveInfinity;
//         Vector2 bestPoint = p;
//         int bestSegmentEndIndex = 0;

//         int count = patrolPoints.Length;

//         for (int i = 0; i < count; i++)
//         {
//             Vector2 a = patrolPoints[i].position;
//             Vector2 b = patrolPoints[(i + 1) % count].position; // closed loop

//             Vector2 ab = b - a;
//             float abSqr = ab.sqrMagnitude;
//             if (abSqr < 0.0001f)
//                 continue;

//             float t = Vector2.Dot(p - a, ab) / abSqr;
//             t = Mathf.Clamp01(t);

//             Vector2 proj = a + t * ab;
//             float distSqr = (p - proj).sqrMagnitude;

//             if (distSqr < bestDistSqr)
//             {
//                 bestDistSqr = distSqr;
//                 bestPoint = proj;
//                 bestSegmentEndIndex = t < 0.5f ? i : (i + 1) % count;
//             }
//         }

//         returnPoint = bestPoint;
//         patrolIndex = bestSegmentEndIndex;
//         isReturningToPath = true;
//     }

//     // ------------------------------------------------------------------------
//     // Action nodes
//     // ------------------------------------------------------------------------

//     private NodeState PatrolAction()
//     {
//         // Phase 0: coming back from combat/search to the patrol path
//         if (!isReturningToPath && currentMode != GuardMode.Patrol)
//         {
//             StartReturnToPatrol();
//         }

//         // Phase 1: move back to the closest point on the patrol path
//         if (isReturningToPath)
//         {
//             SetMode(GuardMode.ReturnToPatrol);

//             Vector2 toTarget = returnPoint - (Vector2)transform.position;
//             if (toTarget.magnitude < 0.05f)
//             {
//                 isReturningToPath = false;
//                 rb.linearVelocity = Vector2.zero;
//             }
//             else
//             {
//                 rb.linearVelocity = toTarget.normalized * patrolSpeed;
//                 return NodeState.Running;
//             }
//         }

//         // Phase 2: regular patrol between waypoints
//         SetMode(GuardMode.Patrol);

//         if (patrolPoints == null || patrolPoints.Length == 0)
//         {
//             rb.linearVelocity = Vector2.zero;
//             return NodeState.Failure;
//         }

//         Vector2 waypoint = patrolPoints[patrolIndex].position;
//         Vector2 dir = waypoint - (Vector2)transform.position;

//         if (dir.magnitude < 0.1f)
//         {
//             patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
//         }
//         else
//         {
//             rb.linearVelocity = dir.normalized * patrolSpeed;
//         }

//         return NodeState.Running;
//     }

//     private NodeState StandShootAction()
//     {
//         SetMode(GuardMode.StandShoot);
//         rb.linearVelocity = Vector2.zero;

//         if (player != null)
//         {
//             Debug.DrawLine(transform.position, player.position, Color.red);
//         }

//         return NodeState.Running;
//     }

//     private NodeState MoveShootAction()
//     {
//         if (player == null)
//             return NodeState.Failure;

//         SetMode(GuardMode.MoveShoot);

//         Vector2 dir = player.position - transform.position;
//         rb.linearVelocity = dir.normalized * chaseSpeed;

//         Debug.DrawLine(transform.position, player.position, Color.yellow);

//         return NodeState.Running;
//     }

//     private NodeState ChaseAction()
//     {
//         if (player == null)
//             return NodeState.Failure;

//         SetMode(GuardMode.Chase);

//         Vector2 dir = player.position - transform.position;
//         rb.linearVelocity = dir.normalized * chaseSpeed;

//         return NodeState.Running;
//     }

//     private NodeState SearchLastSeenAction()
//     {
//         if (!hasLastSeen)
//             return NodeState.Failure;

//         SetMode(GuardMode.Search);

//         Vector2 toTarget = lastSeenPosition - (Vector2)transform.position;
//         if (toTarget.magnitude < 0.1f)
//         {
//             hasLastSeen = false;
//             rb.linearVelocity = Vector2.zero;
//             return NodeState.Success;
//         }

//         rb.linearVelocity = toTarget.normalized * patrolSpeed;
//         return NodeState.Running;
//     }
// }
