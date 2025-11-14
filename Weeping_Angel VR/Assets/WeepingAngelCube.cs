using UnityEngine;

public class WeepingAngelCube : MonoBehaviour
{
    [Header("References")]
    public Transform player; // Assign your VR camera/player
    public Transform playerHead; // If different from player (for VR rigs)
    public Animator characterAnimator; // Optional: for animation control

    [Header("Movement Settings")]
    public float maxSpeed = 5f;
    public float acceleration = 0.5f;
    public float detectionAngle = 45f; // Angle within which player is "looking" at cube
    public float stopDistance = 2f; // How close it can get
    public float minMoveSpeed = 0.1f; // Minimum speed when starting to move
    public float rotationSpeed = 5f; // How fast character rotates to face player

    [Header("Character Settings")]
    public bool keepUpright = true; // Keep character standing upright
    public bool facePlayerWhenFrozen = true; // Always face player, even when frozen
    public bool useAnimations = true; // Enable if you have walk/idle animations
    public string idleAnimationName = "Idle";
    public string walkAnimationName = "Walking"; // Mixamo usually names it "Walking"
    public float walkAnimationSpeedMultiplier = 1f; // Adjust if animation is too fast/slow

    [Header("Detection Settings")]
    public bool useRaycast = true; // Use raycast for line of sight
    public LayerMask obstacleLayer; // What blocks line of sight
    public float detectionDistance = 50f; // Max distance for detection

    [Header("Visual Effects")]
    public Light characterLight;
    public Color frozenLightColor = Color.red;
    public Color movingLightColor = new Color(1f, 0.2f, 0f); // Orange-red
    public float frozenLightIntensity = 0.5f;
    public float movingLightIntensity = 2f;

    [Header("Debug")]
    public bool showDebugInfo = true;
    public bool logStateChanges = true;

    private float currentSpeed = 0f;
    private bool isBeingWatched = false;
    private bool wasBeingWatched = false;
    private float timeSinceLookAway = 0f;
    private Vector3 lastPosition;
    private MaterialPropertyBlock propBlock;

    void Start()
    {
        propBlock = new MaterialPropertyBlock();
        lastPosition = transform.position;

        // Auto-find player if not assigned
        if (player == null)
        {
            GameObject vrCamera = GameObject.FindGameObjectWithTag("MainCamera");
            if (vrCamera != null)
            {
                player = vrCamera.transform;
                playerHead = vrCamera.transform;
            }
        }

        if (playerHead == null)
            playerHead = player;

        // Auto-find animator if not assigned
        if (characterAnimator == null && useAnimations)
        {
            characterAnimator = GetComponent<Animator>();
            if (characterAnimator == null)
                characterAnimator = GetComponentInChildren<Animator>();
        }

        // Create light if not assigned
        if (characterLight == null)
        {
            GameObject lightObj = new GameObject("CharacterLight");
            lightObj.transform.SetParent(transform);
            lightObj.transform.localPosition = new Vector3(0, 2f, 0); // Above character
            characterLight = lightObj.AddComponent<Light>();
            characterLight.type = LightType.Point;
            characterLight.range = 8f;
            characterLight.color = frozenLightColor;
            characterLight.intensity = frozenLightIntensity;
        }

        Debug.Log("WeepingAngel Character initialized. Player: " + (player != null ? player.name : "NULL"));
    }

    void Update()
    {
        if (player == null || playerHead == null)
        {
            Debug.LogWarning("Player or PlayerHead not assigned!");
            return;
        }

        // Check if player is looking at the character
        wasBeingWatched = isBeingWatched;
        isBeingWatched = IsPlayerLookingAtCube();

        // Log state changes
        if (logStateChanges && wasBeingWatched != isBeingWatched)
        {
            Debug.Log($"Character state changed: {(isBeingWatched ? "FROZEN" : "MOVING")}");
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (isBeingWatched)
        {
            // FROZEN - Player is watching
            currentSpeed = Mathf.Max(0, currentSpeed - acceleration * 2f * Time.deltaTime);
            timeSinceLookAway = 0f;

            // Play idle animation
            if (useAnimations && characterAnimator != null)
            {
                characterAnimator.Play(idleAnimationName);
                characterAnimator.speed = 1f;
            }

            // Still rotate to face player even when frozen (optional)
            if (facePlayerWhenFrozen)
            {
                RotateTowardsPlayer(rotationSpeed * 0.5f); // Slower rotation when frozen
            }

            // Visual feedback - frozen state
            UpdateVisuals(true);
        }
        else
        {
            // MOVING - Player is not watching
            timeSinceLookAway += Time.deltaTime;

            // Start with minimum speed, then accelerate
            if (currentSpeed < minMoveSpeed)
                currentSpeed = minMoveSpeed;

            // Accelerate over time (the longer you don't look, the faster it gets)
            float speedMultiplier = 1f + (timeSinceLookAway * acceleration);
            currentSpeed = Mathf.Min(currentSpeed + acceleration * speedMultiplier * Time.deltaTime, maxSpeed);

            // Only move if not too close
            if (distanceToPlayer > stopDistance)
            {
                // Move toward player on the horizontal plane
                Vector3 directionToPlayer = (player.position - transform.position);
                directionToPlayer.y = 0; // Keep on ground plane
                directionToPlayer.Normalize();

                Vector3 movement = directionToPlayer * currentSpeed * Time.deltaTime;
                transform.position += movement;

                // Keep character upright
                if (keepUpright)
                {
                    Vector3 currentRotation = transform.eulerAngles;
                    transform.eulerAngles = new Vector3(0, currentRotation.y, 0);
                }

                // Rotate to face player
                RotateTowardsPlayer(rotationSpeed);

                // Play walk animation
                if (useAnimations && characterAnimator != null)
                {
                    characterAnimator.Play(walkAnimationName);
                    // Speed up animation based on movement speed
                    characterAnimator.speed = Mathf.Clamp(currentSpeed / maxSpeed, 0.5f, 2f);
                }

                // Log movement for debugging
                if (showDebugInfo && Vector3.Distance(transform.position, lastPosition) > 0.01f)
                {
                    Debug.Log($"Moving! Speed: {currentSpeed:F2}, Distance: {distanceToPlayer:F2}");
                }
            }
            else
            {
                if (showDebugInfo)
                    Debug.Log($"Too close to player! Distance: {distanceToPlayer:F2}");

                // Play idle when too close
                if (useAnimations && characterAnimator != null)
                {
                    characterAnimator.Play(idleAnimationName);
                }
            }

            // Visual feedback - moving state
            UpdateVisuals(false);
        }

        lastPosition = transform.position;

        // Scary effects when very close
        if (distanceToPlayer < 3f)
        {
            float intensity = Mathf.Sin(Time.time * 10f) * 0.5f + 0.5f;
            if (characterLight != null)
                characterLight.intensity = movingLightIntensity + intensity;
        }
    }

    void RotateTowardsPlayer(float speed)
    {
        Vector3 directionToPlayer = (player.position - transform.position);
        directionToPlayer.y = 0; // Keep rotation on Y axis only

        if (directionToPlayer.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, speed * Time.deltaTime);
        }
    }

    bool IsPlayerLookingAtCube()
    {
        if (playerHead == null) return false;

        // Calculate direction from player to character
        Vector3 directionToCharacter = (transform.position - playerHead.position);
        float distanceToCharacter = directionToCharacter.magnitude;
        directionToCharacter.Normalize();

        // Get player's forward direction (where they're looking)
        Vector3 playerForward = playerHead.forward;

        // Calculate angle between player's view and character
        float angle = Vector3.Angle(playerForward, directionToCharacter);

        if (showDebugInfo)
        {
            Debug.DrawRay(playerHead.position, playerForward * 10f, Color.blue);
            Debug.DrawRay(playerHead.position, directionToCharacter * distanceToCharacter,
                angle < detectionAngle ? Color.green : Color.red);
        }

        // First check: Is character within view angle?
        if (angle < detectionAngle && distanceToCharacter < detectionDistance)
        {
            // Optional: Raycast to ensure line of sight (not blocked by walls)
            if (useRaycast)
            {
                RaycastHit hit;
                if (Physics.Raycast(playerHead.position, directionToCharacter, out hit, distanceToCharacter, ~obstacleLayer))
                {
                    // Check if the raycast hit this character or any of its children
                    bool hitCharacter = hit.collider.gameObject == gameObject ||
                                       hit.collider.transform.IsChildOf(transform);

                    if (showDebugInfo && hitCharacter)
                    {
                        Debug.DrawLine(playerHead.position, hit.point, Color.yellow);
                    }

                    return hitCharacter;
                }
                return false;
            }

            // If not using raycast, just check angle
            return true;
        }

        return false;
    }

    void UpdateVisuals(bool frozen)
    {
        if (characterLight == null) return;

        if (frozen)
        {
            // Frozen appearance
            characterLight.color = frozenLightColor;
            characterLight.intensity = frozenLightIntensity;
        }
        else
        {
            // Moving appearance - brighter, more menacing
            characterLight.color = movingLightColor;
            characterLight.intensity = movingLightIntensity + Mathf.Sin(Time.time * 5f) * 0.5f;
        }
    }

    // Debug visualization in Scene view
    void OnDrawGizmos()
    {
        if (player == null || playerHead == null) return;

        // Draw line to player
        Gizmos.color = isBeingWatched ? Color.green : Color.red;
        Gizmos.DrawLine(transform.position, player.position);

        // Draw detection sphere
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stopDistance);

        // Draw view cone from player
        if (playerHead != null)
        {
            Gizmos.color = Color.cyan;
            Vector3 forward = playerHead.forward;
            Vector3 right = Quaternion.Euler(0, detectionAngle, 0) * forward;
            Vector3 left = Quaternion.Euler(0, -detectionAngle, 0) * forward;

            Gizmos.DrawRay(playerHead.position, forward * 10f);
            Gizmos.DrawRay(playerHead.position, right * 10f);
            Gizmos.DrawRay(playerHead.position, left * 10f);
        }
    }

    // Call this from Inspector or another script to test
    [ContextMenu("Test Force Move")]
    public void TestForceMove()
    {
        isBeingWatched = false;
        currentSpeed = maxSpeed;
        Debug.Log("Forcing character to move!");
    }
}