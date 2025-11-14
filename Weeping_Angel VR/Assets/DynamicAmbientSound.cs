using UnityEngine;

public class DynamicAmbientSound : MonoBehaviour
{
    [Header("Audio Sources")]
    [Tooltip("Background ambient sound (wind, drones, etc.)")]
    public AudioSource ambientLoop;

    [Tooltip("Tension sound that increases when entities are close")]
    public AudioSource tensionLoop;

    [Tooltip("Optional: Heartbeat sound when very close")]
    public AudioSource heartbeatSound;

    [Header("Volume Settings")]
    public float baseAmbientVolume = 0.3f;
    public float maxTensionVolume = 0.6f;
    public float maxHeartbeatVolume = 0.4f;

    [Header("Threat Detection")]
    public Transform player; // VR Camera
    public WeepingAngelCube[] threatEntities; // All your scary entities

    [Tooltip("Distance at which tension starts building")]
    public float tensionStartDistance = 10f;

    [Tooltip("Distance at which tension is maximum")]
    public float tensionMaxDistance = 3f;

    [Tooltip("Distance at which heartbeat starts")]
    public float heartbeatDistance = 4f;

    [Header("Audio Transition")]
    public float volumeFadeSpeed = 2f;
    public float pitchChangeSpeed = 1f;
    public float minPitch = 0.8f;
    public float maxPitch = 1.2f;

    private float currentThreatLevel = 0f;
    private float targetAmbientVolume;
    private float targetTensionVolume;
    private float targetHeartbeatVolume;

    void Start()
    {
        // Auto-find player if not assigned
        if (player == null)
        {
            GameObject vrCamera = GameObject.FindGameObjectWithTag("MainCamera");
            if (vrCamera != null)
                player = vrCamera.transform;
        }

        // Setup ambient loop
        if (ambientLoop != null)
        {
            ambientLoop.loop = true;
            ambientLoop.volume = baseAmbientVolume;
            if (!ambientLoop.isPlaying)
                ambientLoop.Play();
        }

        // Setup tension loop
        if (tensionLoop != null)
        {
            tensionLoop.loop = true;
            tensionLoop.volume = 0f;
            if (!tensionLoop.isPlaying)
                tensionLoop.Play();
        }

        // Setup heartbeat
        if (heartbeatSound != null)
        {
            heartbeatSound.loop = true;
            heartbeatSound.volume = 0f;
            if (!heartbeatSound.isPlaying)
                heartbeatSound.Play();
        }
    }

    void Update()
    {
        if (player == null) return;

        // Calculate threat level based on closest entity
        currentThreatLevel = CalculateThreatLevel();

        // Update target volumes based on threat
        targetAmbientVolume = baseAmbientVolume;
        targetTensionVolume = Mathf.Lerp(0f, maxTensionVolume, currentThreatLevel);

        // Heartbeat only when very close
        float closestDistance = GetClosestEntityDistance();
        targetHeartbeatVolume = closestDistance < heartbeatDistance ?
            Mathf.Lerp(0f, maxHeartbeatVolume, 1f - (closestDistance / heartbeatDistance)) : 0f;

        // Smoothly transition volumes
        if (ambientLoop != null)
        {
            ambientLoop.volume = Mathf.Lerp(ambientLoop.volume, targetAmbientVolume,
                volumeFadeSpeed * Time.deltaTime);
        }

        if (tensionLoop != null)
        {
            tensionLoop.volume = Mathf.Lerp(tensionLoop.volume, targetTensionVolume,
                volumeFadeSpeed * Time.deltaTime);

            // Increase pitch as tension builds
            float targetPitch = Mathf.Lerp(minPitch, maxPitch, currentThreatLevel);
            tensionLoop.pitch = Mathf.Lerp(tensionLoop.pitch, targetPitch,
                pitchChangeSpeed * Time.deltaTime);
        }

        if (heartbeatSound != null)
        {
            heartbeatSound.volume = Mathf.Lerp(heartbeatSound.volume, targetHeartbeatVolume,
                volumeFadeSpeed * 2f * Time.deltaTime);

            // Speed up heartbeat when closer
            if (closestDistance < heartbeatDistance)
            {
                float heartbeatSpeed = Mathf.Lerp(1f, 1.5f, 1f - (closestDistance / heartbeatDistance));
                heartbeatSound.pitch = heartbeatSpeed;
            }
        }
    }

    float CalculateThreatLevel()
    {
        if (threatEntities == null || threatEntities.Length == 0)
            return 0f;

        float maxThreat = 0f;

        foreach (WeepingAngelCube entity in threatEntities)
        {
            if (entity == null) continue;

            float distance = Vector3.Distance(player.position, entity.transform.position);

            // Calculate threat: 0 at tensionStartDistance, 1 at tensionMaxDistance
            if (distance < tensionStartDistance)
            {
                float threat = 1f - Mathf.Clamp01((distance - tensionMaxDistance) /
                    (tensionStartDistance - tensionMaxDistance));
                maxThreat = Mathf.Max(maxThreat, threat);
            }
        }

        return maxThreat;
    }

    float GetClosestEntityDistance()
    {
        if (threatEntities == null || threatEntities.Length == 0)
            return float.MaxValue;

        float closestDist = float.MaxValue;

        foreach (WeepingAngelCube entity in threatEntities)
        {
            if (entity == null) continue;

            float distance = Vector3.Distance(player.position, entity.transform.position);
            closestDist = Mathf.Min(closestDist, distance);
        }

        return closestDist;
    }

    // Public method to manually trigger a sound effect
    public void PlayJumpScare(AudioClip clip)
    {
        if (ambientLoop != null)
        {
            ambientLoop.PlayOneShot(clip);
        }
    }

    // Reset all audio to calm state
    public void ResetAudio()
    {
        if (ambientLoop != null)
            ambientLoop.volume = baseAmbientVolume;

        if (tensionLoop != null)
        {
            tensionLoop.volume = 0f;
            tensionLoop.pitch = minPitch;
        }

        if (heartbeatSound != null)
        {
            heartbeatSound.volume = 0f;
            heartbeatSound.pitch = 1f;
        }
    }
}