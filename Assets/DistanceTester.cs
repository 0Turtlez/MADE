using UnityEngine;

public class DistanceTester : MonoBehaviour
{
    [SerializeField] private GameObject player;
    [SerializeField] private Vector3 startPos;

    [ContextMenu("Set Start Pos")]
    public void SetStartPos()
    {
        if (player != null)
        {
            startPos = player.transform.position;
            Debug.Log($"Start position set to: {startPos}", this);
        }
        else
        {
            Debug.LogWarning("Cannot set start position: Player reference is missing.", this);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;

        // Zero-allocation contact retrieval
        Vector3 hitPoint = collision.contactCount > 0 
            ? collision.GetContact(0).point 
            : collision.transform.position;

        // 3D displacement
        float distanceTraveled = Vector3.Distance(startPos, hitPoint);
        
        // Optional horizontal distance (ignoring height differences):
        // float horizontalDist = Vector2.Distance(new Vector2(startPos.x, startPos.z), new Vector2(hitPoint.x, hitPoint.z));

        Debug.Log($"Distance Traveled: {distanceTraveled:F2}m");

        ResetPlayer(collision.gameObject);
    }

    private void ResetPlayer(GameObject targetPlayer)
    {
        if (targetPlayer.TryGetComponent<Rigidbody>(out var rb))
        {
            // Halt momentum so the player doesn't carry velocity into the next test
            // Note: Use rb.linearVelocity in Unity 6+ (rb.velocity in 2022 and earlier)
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = startPos;
        }
        else
        {
            targetPlayer.transform.position = startPos;
        }
    }
}